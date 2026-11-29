namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>How the tool authenticates to the target SQL Server.</summary>
    public enum SqlAuthenticationType
    {
        /// <summary>Integrated security: the Windows account running the tool.</summary>
        Windows,

        /// <summary>SQL Server login (user name and password).</summary>
        SqlServer
    }

    /// <summary>Transport encryption requested for the connection (maps to the Encrypt keyword).</summary>
    public enum ConnectionEncryptMode
    {
        /// <summary>Encrypt only if the server requires it (the login packet is always encrypted).</summary>
        Optional,

        /// <summary>Always encrypt (TDS 7.x), validating the certificate unless Trust Server Certificate is set.</summary>
        Mandatory,

        /// <summary>TDS 8.0 strict encryption (SQL Server 2022+); the certificate is always validated.</summary>
        Strict
    }

    /// <summary>Workload type declared to the server (maps to ApplicationIntent).</summary>
    public enum ConnectionApplicationIntent
    {
        ReadWrite,
        ReadOnly
    }

    /// <summary>Environment a connection profile belongs to. Production enables extra safeguards.</summary>
    public enum DatabaseEnvironment
    {
        Development,
        Test,
        UAT,
        Production
    }
}
