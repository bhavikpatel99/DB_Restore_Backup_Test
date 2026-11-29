using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>
    /// Helpers for building parameterised stored-procedure calls. All application-level SQL goes through
    /// typed parameters - values are never concatenated into SQL text (SQL-injection prevention).
    /// </summary>
    public static class SqlCommandExtensions
    {
        public const int DefaultTimeoutSeconds = 30;

        public static SqlCommand CreateStoredProcedureCommand(this SqlConnection connection, string procedureName, int timeoutSeconds = DefaultTimeoutSeconds)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (string.IsNullOrWhiteSpace(procedureName))
            {
                throw new ArgumentException("Procedure name is required.", nameof(procedureName));
            }

            SqlCommand command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = procedureName;
            command.CommandTimeout = timeoutSeconds;
            return command;
        }

        /// <summary>Adds a typed input parameter; null becomes DBNull.</summary>
        public static SqlParameter AddInput(this SqlCommand command, string name, SqlDbType type, object value, int size = 0)
        {
            SqlParameter parameter = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
            return parameter;
        }

        public static SqlParameter AddOutput(this SqlCommand command, string name, SqlDbType type, int size = 0)
        {
            SqlParameter parameter = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            parameter.Direction = ParameterDirection.Output;
            command.Parameters.Add(parameter);
            return parameter;
        }

        public static string GetNullableString(this SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal));
        }

        public static int? GetNullableInt32(this SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (int?)null : Convert.ToInt32(reader.GetValue(ordinal));
        }

        public static DateTime? GetNullableDateTime(this SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (DateTime?)null : reader.GetDateTime(ordinal);
        }
    }
}
