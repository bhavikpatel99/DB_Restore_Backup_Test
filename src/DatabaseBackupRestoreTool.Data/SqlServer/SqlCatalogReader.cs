using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Reads the names of a database for code completion.</summary>
    public interface ISqlCatalogReader
    {
        /// <summary>Schemas, user objects (tables, views, procedures, functions, synonyms) and their columns, plus the
        /// sys and INFORMATION_SCHEMA views. Only metadata the login can see (SQL Server filters the catalog views).</summary>
        Task<SqlCompletionCatalog> ReadAsync(string connectionString, CancellationToken cancellationToken);
    }

    public sealed class SqlCatalogReader : ISqlCatalogReader
    {
        /// <summary>Objects kept per database; larger databases offer only the first ones (by schema and name).</summary>
        public const int MaxObjects = 5000;

        /// <summary>Columns kept per database.</summary>
        public const int MaxColumns = 200000;

        private const string Query = @"
SET NOCOUNT ON;
SELECT DB_NAME();
SELECT s.name FROM sys.schemas AS s WHERE s.schema_id < 16384 ORDER BY s.name;

DECLARE @objects TABLE (object_id int PRIMARY KEY, schema_name sysname, name sysname, type char(2));
INSERT INTO @objects (object_id, schema_name, name, type)
SELECT TOP (@MaxObjects) o.object_id, SCHEMA_NAME(o.schema_id), o.name, o.type
FROM sys.objects AS o
WHERE o.type IN ('U', 'V', 'P', 'PC', 'FN', 'FS', 'IF', 'TF', 'FT', 'SN') AND o.is_ms_shipped = 0
ORDER BY SCHEMA_NAME(o.schema_id), o.name;

INSERT INTO @objects (object_id, schema_name, name, type)
SELECT o.object_id, SCHEMA_NAME(o.schema_id), o.name, o.type
FROM sys.all_objects AS o
WHERE o.type = 'V' AND o.schema_id IN (SCHEMA_ID('sys'), SCHEMA_ID('INFORMATION_SCHEMA'))
  AND NOT EXISTS (SELECT 1 FROM @objects AS x WHERE x.object_id = o.object_id);

SELECT object_id, schema_name, name, type FROM @objects ORDER BY schema_name, name;

SELECT TOP (@MaxColumns) c.object_id, c.name
FROM sys.all_columns AS c
JOIN @objects AS o ON o.object_id = c.object_id
WHERE o.type IN ('U', 'V', 'IF', 'TF', 'FT')
ORDER BY c.object_id, c.column_id;

SELECT CAST(CASE WHEN (SELECT COUNT(*) FROM sys.objects AS o WHERE o.type IN ('U', 'V', 'P', 'PC', 'FN', 'FS', 'IF', 'TF', 'FT', 'SN') AND o.is_ms_shipped = 0) > @MaxObjects THEN 1 ELSE 0 END AS bit);";

        public async Task<SqlCompletionCatalog> ReadAsync(string connectionString, CancellationToken cancellationToken)
        {
            var catalog = new SqlCompletionCatalog { LoadedUtc = DateTime.UtcNow };
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = Query;
                    command.CommandTimeout = 60;
                    command.Parameters.Add(new SqlParameter("@MaxObjects", System.Data.SqlDbType.Int) { Value = MaxObjects });
                    command.Parameters.Add(new SqlParameter("@MaxColumns", System.Data.SqlDbType.Int) { Value = MaxColumns });
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            catalog.DatabaseName = reader.IsDBNull(0) ? null : reader.GetString(0);
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            catalog.Schemas.Add(reader.GetString(0));
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        var byId = new Dictionary<int, SqlCatalogObject>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            var item = new SqlCatalogObject
                            {
                                Schema = reader.GetString(1),
                                Name = reader.GetString(2),
                                Kind = KindOf(reader.GetString(3).Trim())
                            };
                            byId[reader.GetInt32(0)] = item;
                            catalog.Objects.Add(item);
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            SqlCatalogObject item;
                            if (byId.TryGetValue(reader.GetInt32(0), out item))
                            {
                                item.Columns.Add(reader.GetString(1));
                            }
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            catalog.Truncated = reader.GetBoolean(0);
                        }
                    }
                }
            }

            return catalog;
        }

        internal static SqlCatalogObjectKind KindOf(string type)
        {
            switch (type)
            {
                case "V":
                    return SqlCatalogObjectKind.View;
                case "P":
                case "PC":
                    return SqlCatalogObjectKind.Procedure;
                case "FN":
                case "FS":
                    return SqlCatalogObjectKind.Function;
                case "IF":
                case "TF":
                case "FT":
                    return SqlCatalogObjectKind.TableFunction;
                case "SN":
                    return SqlCatalogObjectKind.Synonym;
                default:
                    return SqlCatalogObjectKind.Table;
            }
        }
    }
}
