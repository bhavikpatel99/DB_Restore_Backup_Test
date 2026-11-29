using System;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Outcome of a connection test. Contains no secrets.</summary>
    public sealed class ConnectionTestResult
    {
        public bool Succeeded { get; set; }

        public bool WasCancelled { get; set; }

        /// <summary>Server as requested by the user (Server\Instance or Server,Port).</summary>
        public string RequestedServer { get; set; }

        public string RequestedDatabase { get; set; }

        public SqlAuthenticationType AuthenticationType { get; set; }

        public ConnectionEncryptMode EncryptMode { get; set; }

        public TimeSpan Duration { get; set; }

        public DateTime TestedAtUtc { get; set; }

        /// <summary>Populated on success.</summary>
        public ServerConnectionInfo ServerInfo { get; set; }

        /// <summary>SQL Server error number (0 for non-SQL errors).</summary>
        public int ErrorNumber { get; set; }

        /// <summary>Error message, masked of secrets.</summary>
        public string ErrorMessage { get; set; }

        /// <summary>Plain-language explanation and suggested fix for the error.</summary>
        public string ErrorHint { get; set; }

        /// <summary>Full technical detail (exception type, inner messages), masked of secrets.</summary>
        public string ErrorDetails { get; set; }

        /// <summary>Messages of the exception and its inner exceptions (no stack traces), used to classify the error.</summary>
        public string ErrorMessages { get; set; }
    }
}
