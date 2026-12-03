using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>
    /// Inspects the objects of a test database and runs stored procedures for tests. The connection string must name the
    /// test database. Object, module and reference checks only read metadata; procedures always run in a transaction that
    /// is rolled back.
    /// </summary>
    public interface ISqlObjectInspector
    {
        /// <summary>Whether each expected object exists (unqualified names are looked up in dbo).</summary>
        Task<IReadOnlyList<ObjectCheckResult>> CheckObjectsAsync(string connectionString, IEnumerable<ScriptObjectChange> objects, CancellationToken cancellationToken);

        /// <summary>Every user procedure, view, function and DML trigger, with the error when it no longer compiles.</summary>
        Task<IReadOnlyList<ModuleCheckResult>> ValidateModulesAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>References from modules to tables, views, procedures and functions that do not exist.</summary>
        Task<IReadOnlyList<UnresolvedReference>> FindUnresolvedReferencesAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>User stored procedures with their parameters (defaults read from the definition).</summary>
        Task<IReadOnlyList<ProcedureInfo>> ListProceduresAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>
        /// Executes a stored procedure inside a transaction that is always rolled back. Argument values are sent as
        /// nvarchar parameters (SQL Server converts them to the parameter types). Never throws for SQL errors.
        /// </summary>
        Task<ProcedureCallResult> ExecuteProcedureAsync(string connectionString, ProcedureInfo procedure, IEnumerable<ProcedureArgument> arguments, int timeoutSeconds, CancellationToken cancellationToken);
    }

    public sealed class SqlObjectInspector : ISqlObjectInspector
    {
        private const int QueryTimeoutSeconds = 120;

        internal const string ObjectQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) o.type_desc FROM sys.objects AS o
WHERE o.name = @Name AND o.schema_id = SCHEMA_ID(@Schema) AND o.parent_object_id = 0;";

        internal const string IndexQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) i.type_desc FROM sys.indexes AS i
WHERE i.name = @Name AND i.object_id = OBJECT_ID(QUOTENAME(@ParentSchema) + N'.' + QUOTENAME(@ParentName));";

        internal const string TriggerQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) o.type_desc FROM sys.objects AS o
WHERE o.type = 'TR' AND o.name = @Name AND o.schema_id = SCHEMA_ID(@Schema);";

        internal const string DatabaseTriggerQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) N'DATABASE_DDL_TRIGGER' FROM sys.triggers WHERE parent_class = 0 AND name = @Name;";

        internal const string SchemaQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) N'SCHEMA' FROM sys.schemas WHERE name = @Name;";

        internal const string TypeQuery = @"
SET NOCOUNT ON;
SELECT TOP (1) CASE WHEN t.is_table_type = 1 THEN N'TABLE_TYPE' ELSE N'USER_DEFINED_TYPE' END FROM sys.types AS t
WHERE t.is_user_defined = 1 AND t.name = @Name AND t.schema_id = SCHEMA_ID(@Schema);";

        internal const string ModuleListQuery = @"
SET NOCOUNT ON;
SELECT SchemaName = SCHEMA_NAME(o.schema_id), o.name, o.type_desc
FROM sys.sql_modules AS m
JOIN sys.objects AS o ON o.object_id = m.object_id
WHERE o.is_ms_shipped = 0 AND o.type IN ('P', 'V', 'FN', 'IF', 'TF', 'TR')
ORDER BY 1, 2;";

        /// <summary>
        /// Binding the module's column references reports the errors a recompilation would raise (for example 207 Invalid
        /// column name). They arrive as messages, followed by 2020; inside TRY/CATCH they are swallowed, so they are read
        /// on the client.
        /// </summary>
        internal const string ModuleQuery = @"
SET NOCOUNT ON;
DECLARE @q nvarchar(600) = QUOTENAME(@Schema) + N'.' + QUOTENAME(@Name);
SELECT referenced_entity_name, referenced_minor_name, is_incomplete FROM sys.dm_sql_referenced_entities(@q, N'OBJECT');";

        /// <summary>"Dependencies might not include references to all columns": follows the real error, or means a missing object.</summary>
        internal const int IncompleteDependencies = 2020;

        internal const string UnresolvedQuery = @"
SET NOCOUNT ON;
SELECT DISTINCT
       ReferencingSchema = OBJECT_SCHEMA_NAME(d.referencing_id),
       ReferencingName   = OBJECT_NAME(d.referencing_id),
       ReferencingType   = o.type_desc,
       ReferencedSchema  = d.referenced_schema_name,
       ReferencedName    = d.referenced_entity_name
FROM sys.sql_expression_dependencies AS d
JOIN sys.objects AS o ON o.object_id = d.referencing_id
WHERE d.referenced_id IS NULL
  AND d.referenced_class = 1
  AND d.referenced_server_name IS NULL
  AND d.referenced_database_name IS NULL
  AND d.is_ambiguous = 0
  AND o.is_ms_shipped = 0
  AND d.referenced_entity_name NOT LIKE N'#%'
  AND d.referenced_entity_name NOT LIKE N'@%'
  AND OBJECT_ID(QUOTENAME(ISNULL(d.referenced_schema_name, N'dbo')) + N'.' + QUOTENAME(d.referenced_entity_name)) IS NULL
  AND OBJECT_ID(QUOTENAME(ISNULL(d.referenced_schema_name, OBJECT_SCHEMA_NAME(d.referencing_id))) + N'.' + QUOTENAME(d.referenced_entity_name)) IS NULL
  AND NOT EXISTS (SELECT 1 FROM sys.types AS t WHERE t.name = d.referenced_entity_name)
ORDER BY 1, 2, 5;";

        internal const string ProceduresQuery = @"
SET NOCOUNT ON;
SELECT p.object_id, SchemaName = SCHEMA_NAME(p.schema_id), p.name, p.modify_date, Definition = OBJECT_DEFINITION(p.object_id)
FROM sys.procedures AS p
WHERE p.is_ms_shipped = 0
ORDER BY 2, 3;
SELECT pr.object_id, pr.name, TypeName = TYPE_NAME(pr.user_type_id), BaseTypeName = TYPE_NAME(pr.system_type_id),
       pr.max_length, pr.precision, pr.scale, pr.is_output, pr.is_readonly
FROM sys.parameters AS pr
JOIN sys.procedures AS p ON p.object_id = pr.object_id
WHERE p.is_ms_shipped = 0 AND pr.parameter_id > 0
ORDER BY pr.object_id, pr.parameter_id;";

        public async Task<IReadOnlyList<ObjectCheckResult>> CheckObjectsAsync(string connectionString, IEnumerable<ScriptObjectChange> objects, CancellationToken cancellationToken)
        {
            var results = new List<ObjectCheckResult>();
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            {
                foreach (ScriptObjectChange item in objects)
                {
                    string sql;
                    switch (item.Type)
                    {
                        case SqlObjectType.Index: sql = IndexQuery; break;
                        case SqlObjectType.Trigger: sql = TriggerQuery; break;
                        case SqlObjectType.DatabaseTrigger: sql = DatabaseTriggerQuery; break;
                        case SqlObjectType.Schema: sql = SchemaQuery; break;
                        case SqlObjectType.Type: sql = TypeQuery; break;
                        default: sql = ObjectQuery; break;
                    }

                    using (SqlCommand command = Command(connection, sql, QueryTimeoutSeconds))
                    {
                        command.AddInput("@Name", SqlDbType.NVarChar, item.Name, 128);
                        command.AddInput("@Schema", SqlDbType.NVarChar, item.Schema ?? "dbo", 128);
                        command.AddInput("@ParentSchema", SqlDbType.NVarChar, item.ParentSchema ?? "dbo", 128);
                        command.AddInput("@ParentName", SqlDbType.NVarChar, item.ParentName ?? string.Empty, 128);
                        object type = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                        string actual = type == null || type is DBNull ? null : Convert.ToString(type, CultureInfo.InvariantCulture);
                        results.Add(new ObjectCheckResult { Object = item, Exists = actual != null && TypeMatches(item.Type, actual), ActualType = actual });
                    }
                }
            }

            return results;
        }

        /// <summary>The object found has the expected kind (a view named like an expected table does not count).</summary>
        internal static bool TypeMatches(SqlObjectType expected, string actual)
        {
            switch (expected)
            {
                case SqlObjectType.Table: return actual == "USER_TABLE";
                case SqlObjectType.View: return actual == "VIEW";
                case SqlObjectType.Procedure: return actual == "SQL_STORED_PROCEDURE" || actual == "CLR_STORED_PROCEDURE";
                case SqlObjectType.Function: return actual.EndsWith("_FUNCTION", StringComparison.Ordinal);
                case SqlObjectType.Trigger: return actual == "SQL_TRIGGER" || actual == "CLR_TRIGGER";
                case SqlObjectType.Sequence: return actual == "SEQUENCE_OBJECT";
                case SqlObjectType.Synonym: return actual == "SYNONYM";
                default: return true;
            }
        }

        public async Task<IReadOnlyList<ModuleCheckResult>> ValidateModulesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var results = new List<ModuleCheckResult>();
            var errors = new List<SqlError>();
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            {
                using (SqlCommand command = Command(connection, ModuleListQuery, QueryTimeoutSeconds))
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        results.Add(new ModuleCheckResult
                        {
                            Schema = reader.GetNullableString("SchemaName"),
                            Name = reader.GetNullableString("name"),
                            TypeDescription = reader.GetNullableString("type_desc")
                        });
                    }
                }

                connection.FireInfoMessageEventOnUserErrors = true;
                connection.InfoMessage += (sender, e) =>
                {
                    foreach (SqlError error in e.Errors)
                    {
                        if (error.Class > 10)
                        {
                            errors.Add(error);
                        }
                    }
                };

                foreach (ModuleCheckResult module in results)
                {
                    errors.Clear();
                    try
                    {
                        using (SqlCommand command = Command(connection, ModuleQuery, QueryTimeoutSeconds))
                        {
                            command.AddInput("@Schema", SqlDbType.NVarChar, module.Schema, 128);
                            command.AddInput("@Name", SqlDbType.NVarChar, module.Name, 128);
                            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                            {
                                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                                {
                                }
                            }
                        }
                    }
                    catch (SqlException ex)
                    {
                        foreach (SqlError error in ex.Errors)
                        {
                            errors.Add(error);
                        }
                    }

                    SqlError first = errors.FirstOrDefault(e => e.Number != IncompleteDependencies);
                    if (first != null)
                    {
                        module.ErrorNumber = first.Number;
                        module.ErrorMessage = first.Message;
                    }
                }
            }

            return results;
        }

        public async Task<IReadOnlyList<UnresolvedReference>> FindUnresolvedReferencesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var results = new List<UnresolvedReference>();
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, UnresolvedQuery, QueryTimeoutSeconds))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    results.Add(new UnresolvedReference
                    {
                        ReferencingSchema = reader.GetNullableString("ReferencingSchema"),
                        ReferencingName = reader.GetNullableString("ReferencingName"),
                        ReferencingType = reader.GetNullableString("ReferencingType"),
                        ReferencedSchema = reader.GetNullableString("ReferencedSchema"),
                        ReferencedName = reader.GetNullableString("ReferencedName")
                    });
                }
            }

            return results;
        }

        public async Task<IReadOnlyList<ProcedureInfo>> ListProceduresAsync(string connectionString, CancellationToken cancellationToken)
        {
            var procedures = new Dictionary<int, ProcedureInfo>();
            var definitions = new Dictionary<int, string>();
            var parameters = new Dictionary<int, List<ProcedureParameterInfo>>();
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, ProceduresQuery, QueryTimeoutSeconds))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    int id = reader.GetInt32(reader.GetOrdinal("object_id"));
                    string definition = reader.GetNullableString("Definition");
                    definitions[id] = definition;
                    procedures[id] = new ProcedureInfo
                    {
                        Schema = reader.GetNullableString("SchemaName"),
                        Name = reader.GetNullableString("name"),
                        ModifiedUtc = reader.GetNullableDateTime("modify_date"),
                        DefinitionHidden = definition == null
                    };
                }

                await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    int id = reader.GetInt32(reader.GetOrdinal("object_id"));
                    List<ProcedureParameterInfo> list;
                    if (!parameters.TryGetValue(id, out list))
                    {
                        parameters[id] = list = new List<ProcedureParameterInfo>();
                    }

                    string typeName = reader.GetNullableString("TypeName");
                    short maxLength = reader.GetInt16(reader.GetOrdinal("max_length"));
                    byte precision = reader.GetByte(reader.GetOrdinal("precision"));
                    byte scale = reader.GetByte(reader.GetOrdinal("scale"));
                    list.Add(new ProcedureParameterInfo
                    {
                        Name = reader.GetNullableString("name"),
                        BaseTypeName = reader.GetNullableString("BaseTypeName"),
                        TypeName = DescribeType(typeName, maxLength, precision, scale),
                        MaxLength = maxLength,
                        Precision = precision,
                        Scale = scale,
                        IsOutput = reader.GetBoolean(reader.GetOrdinal("is_output")),
                        IsReadOnly = reader.GetBoolean(reader.GetOrdinal("is_readonly"))
                    });
                }
            }

            foreach (KeyValuePair<int, ProcedureInfo> procedure in procedures)
            {
                List<ProcedureParameterInfo> list;
                if (!parameters.TryGetValue(procedure.Key, out list))
                {
                    continue;
                }

                IDictionary<string, bool> defaults = ReadParameterDefaults(definitions[procedure.Key]);
                foreach (ProcedureParameterInfo parameter in list)
                {
                    bool hasDefault;
                    parameter.HasDefault = defaults == null ? (bool?)null : defaults.TryGetValue(parameter.Name, out hasDefault) && hasDefault;
                }

                procedure.Value.Parameters = list;
            }

            return procedures.Values.ToList();
        }

        /// <summary>Parameter name → has a default value, parsed from CREATE/ALTER PROCEDURE; null when the definition cannot be parsed.</summary>
        internal static IDictionary<string, bool> ReadParameterDefaults(string definition)
        {
            if (string.IsNullOrEmpty(definition))
            {
                return null;
            }

            IList<ParseError> errors;
            TSqlFragment fragment;
            using (var reader = new StringReader(definition))
            {
                fragment = new TSql160Parser(true).Parse(reader, out errors);
            }

            var finder = new ProcedureFinder();
            if (fragment != null)
            {
                fragment.Accept(finder);
            }

            if (finder.Procedure == null)
            {
                return null;
            }

            var defaults = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (ProcedureParameter parameter in finder.Procedure.Parameters)
            {
                if (parameter.VariableName != null)
                {
                    defaults[parameter.VariableName.Value] = parameter.Value != null;
                }
            }

            return defaults;
        }

        public async Task<ProcedureCallResult> ExecuteProcedureAsync(string connectionString, ProcedureInfo procedure, IEnumerable<ProcedureArgument> arguments, int timeoutSeconds,
            CancellationToken cancellationToken)
        {
            Guard.NotNull(procedure, nameof(procedure));
            var result = new ProcedureCallResult();
            var messages = new List<SqlServerMessage>();
            List<ProcedureArgument> given = (arguments ?? Enumerable.Empty<ProcedureArgument>()).ToList();
            Stopwatch stopwatch = Stopwatch.StartNew();
            using (var connection = new SqlConnection(SqlScriptExecutor.PrepareConnectionString(connectionString)))
            {
                connection.InfoMessage += (sender, e) =>
                {
                    lock (messages)
                    {
                        foreach (SqlError error in e.Errors)
                        {
                            messages.Add(new SqlServerMessage { Number = error.Number, Severity = error.Class, State = error.State, LineNumber = error.LineNumber, Procedure = error.Procedure, Message = error.Message });
                        }
                    }
                };

                SqlTransaction transaction = null;
                try
                {
                    await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                    transaction = connection.BeginTransaction();
                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandText = Quote(procedure.Schema) + "." + Quote(procedure.Name);
                        command.CommandTimeout = Math.Max(0, timeoutSeconds);
                        var outputs = new List<SqlParameter>();
                        foreach (ProcedureParameterInfo parameter in procedure.Parameters)
                        {
                            ProcedureArgument argument = given.FirstOrDefault(a => string.Equals(a.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));
                            if (parameter.IsOutput)
                            {
                                SqlParameter output = OutputParameter(parameter);
                                output.Value = argument == null || argument.Value == null ? (object)DBNull.Value : argument.Value;
                                command.Parameters.Add(output);
                                outputs.Add(output);
                            }
                            else if (argument != null && !parameter.IsReadOnly)
                            {
                                command.Parameters.Add(new SqlParameter(parameter.Name, SqlDbType.NVarChar, -1) { Value = (object)argument.Value ?? DBNull.Value });
                            }
                        }

                        SqlParameter returnValue = command.Parameters.Add(new SqlParameter("@RETURN_VALUE", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });
                        using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                        {
                            result.ResultSets = await SqlResultCapture.ReadAsync(reader, cancellationToken, null).ConfigureAwait(false);
                            reader.Close();
                            result.RowsAffected = reader.RecordsAffected >= 0 ? reader.RecordsAffected : (long?)null;
                        }

                        result.ReturnValue = returnValue.Value == null || returnValue.Value is DBNull ? (int?)null : Convert.ToInt32(returnValue.Value, CultureInfo.InvariantCulture);
                        result.OutputValues = outputs.Select(o => new KeyValuePair<string, string>(o.ParameterName, SqlResultCapture.Format(o.Value))).ToList();
                    }

                    result.Succeeded = true;
                }
                catch (SqlException ex)
                {
                    var errors = new List<SqlServerMessage>();
                    foreach (SqlError error in ex.Errors)
                    {
                        errors.Add(new SqlServerMessage { Number = error.Number, Severity = error.Class, State = error.State, LineNumber = error.LineNumber, Procedure = error.Procedure, Message = error.Message });
                    }

                    result.Errors = errors;
                    result.Error = errors.FirstOrDefault(e => e.Severity > 10) ?? errors.FirstOrDefault();
                    result.Cancelled = cancellationToken.IsCancellationRequested;
                    if (errors.Any(e => e.Number == 266 || e.Number == 3902 || e.Number == 3903))
                    {
                        result.TransactionEndedByProcedure = true;
                    }
                }
                catch (OperationCanceledException)
                {
                    result.Cancelled = true;
                }
                catch (InvalidOperationException ex)
                {
                    result.Error = new SqlServerMessage { Severity = 20, Message = ex.Message };
                    result.Errors = new[] { result.Error };
                }
                finally
                {
                    result.TransactionEndedByProcedure |= !RollBack(transaction);
                    stopwatch.Stop();
                    result.Duration = stopwatch.Elapsed;
                }
            }

            if (result.Cancelled)
            {
                result.Succeeded = false;
                result.Error = new SqlServerMessage { Severity = 11, Message = "Cancelled by the user." };
                result.Errors = new[] { result.Error };
            }

            lock (messages)
            {
                result.Messages = messages.ToList();
            }

            return result;
        }

        /// <summary>Rolls the test transaction back. False when the procedure had already ended it (COMMIT or ROLLBACK inside).</summary>
        private static bool RollBack(SqlTransaction transaction)
        {
            if (transaction == null)
            {
                return true;
            }

            try
            {
                if (transaction.Connection == null)
                {
                    return false;
                }

                transaction.Rollback();
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (SqlException)
            {
                return false;
            }
            finally
            {
                transaction.Dispose();
            }
        }

        /// <summary>Output parameters need the declared type so that SQL Server can return their value.</summary>
        internal static SqlParameter OutputParameter(ProcedureParameterInfo parameter)
        {
            var output = new SqlParameter { ParameterName = parameter.Name, Direction = ParameterDirection.InputOutput };
            switch ((parameter.BaseTypeName ?? string.Empty).ToLowerInvariant())
            {
                case "int": output.SqlDbType = SqlDbType.Int; break;
                case "bigint": output.SqlDbType = SqlDbType.BigInt; break;
                case "smallint": output.SqlDbType = SqlDbType.SmallInt; break;
                case "tinyint": output.SqlDbType = SqlDbType.TinyInt; break;
                case "bit": output.SqlDbType = SqlDbType.Bit; break;
                case "decimal":
                case "numeric": output.SqlDbType = SqlDbType.Decimal; output.Precision = parameter.Precision; output.Scale = parameter.Scale; break;
                case "money": output.SqlDbType = SqlDbType.Money; break;
                case "smallmoney": output.SqlDbType = SqlDbType.SmallMoney; break;
                case "float": output.SqlDbType = SqlDbType.Float; break;
                case "real": output.SqlDbType = SqlDbType.Real; break;
                case "date": output.SqlDbType = SqlDbType.Date; break;
                case "datetime": output.SqlDbType = SqlDbType.DateTime; break;
                case "smalldatetime": output.SqlDbType = SqlDbType.SmallDateTime; break;
                case "datetime2": output.SqlDbType = SqlDbType.DateTime2; output.Scale = parameter.Scale; break;
                case "datetimeoffset": output.SqlDbType = SqlDbType.DateTimeOffset; output.Scale = parameter.Scale; break;
                case "time": output.SqlDbType = SqlDbType.Time; output.Scale = parameter.Scale; break;
                case "uniqueidentifier": output.SqlDbType = SqlDbType.UniqueIdentifier; break;
                case "varchar": output.SqlDbType = SqlDbType.VarChar; output.Size = parameter.MaxLength; break;
                case "char": output.SqlDbType = SqlDbType.Char; output.Size = parameter.MaxLength; break;
                case "nchar": output.SqlDbType = SqlDbType.NChar; output.Size = parameter.MaxLength < 0 ? -1 : parameter.MaxLength / 2; break;
                case "varbinary": output.SqlDbType = SqlDbType.VarBinary; output.Size = parameter.MaxLength; break;
                case "binary": output.SqlDbType = SqlDbType.Binary; output.Size = parameter.MaxLength; break;
                case "xml": output.SqlDbType = SqlDbType.Xml; output.Size = -1; break;
                default: output.SqlDbType = SqlDbType.NVarChar; output.Size = parameter.MaxLength < 0 ? -1 : Math.Max(1, parameter.MaxLength / 2); break;
            }

            return output;
        }

        internal static string DescribeType(string typeName, short maxLength, byte precision, byte scale)
        {
            switch ((typeName ?? string.Empty).ToLowerInvariant())
            {
                case "varchar":
                case "char":
                case "varbinary":
                case "binary":
                    return typeName + "(" + (maxLength < 0 ? "max" : maxLength.ToString(CultureInfo.InvariantCulture)) + ")";
                case "nvarchar":
                case "nchar":
                    return typeName + "(" + (maxLength < 0 ? "max" : (maxLength / 2).ToString(CultureInfo.InvariantCulture)) + ")";
                case "decimal":
                case "numeric":
                    return typeName + "(" + precision.ToString(CultureInfo.InvariantCulture) + "," + scale.ToString(CultureInfo.InvariantCulture) + ")";
                default:
                    return typeName;
            }
        }

        /// <summary>Bracket-quotes an identifier taken from the catalog (] doubled).</summary>
        internal static string Quote(string identifier)
        {
            return "[" + (identifier ?? string.Empty).Replace("]", "]]") + "]";
        }

        private static async Task<SqlConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            var connection = new SqlConnection(SqlScriptExecutor.PrepareConnectionString(connectionString));
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private static SqlCommand Command(SqlConnection connection, string sql, int timeout)
        {
            SqlCommand command = connection.CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText = sql;
            command.CommandTimeout = timeout;
            return command;
        }

        private sealed class ProcedureFinder : TSqlFragmentVisitor
        {
            public ProcedureStatementBody Procedure { get; private set; }

            public override void Visit(ProcedureStatementBody node)
            {
                if (Procedure == null)
                {
                    Procedure = node;
                }
            }
        }
    }
}
