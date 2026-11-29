namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Facts read from the server after a successful connection.</summary>
    public sealed class ServerConnectionInfo
    {
        /// <summary>@@SERVERNAME (machine\instance as configured on the server).</summary>
        public string ServerName { get; set; }

        /// <summary>DB_NAME() of the connection.</summary>
        public string DatabaseName { get; set; }

        /// <summary>SERVERPROPERTY('ProductVersion'), e.g. 16.0.4135.4.</summary>
        public string ProductVersion { get; set; }

        /// <summary>SERVERPROPERTY('ProductLevel'), e.g. RTM or SP3.</summary>
        public string ProductLevel { get; set; }

        /// <summary>SERVERPROPERTY('ProductUpdateLevel'), e.g. CU12 (may be null).</summary>
        public string ProductUpdateLevel { get; set; }

        public string Edition { get; set; }

        /// <summary>SERVERPROPERTY('EngineEdition'): 2 Standard, 3 Enterprise/Developer, 4 Express, 5 Azure SQL DB, 8 Managed Instance.</summary>
        public int? EngineEdition { get; set; }

        /// <summary>SUSER_SNAME(): the login the server authenticated.</summary>
        public string LoginName { get; set; }

        /// <summary>CONNECTIONPROPERTY('auth_scheme'): SQL, NTLM or KERBEROS.</summary>
        public string AuthScheme { get; set; }

        /// <summary>CONNECTIONPROPERTY('net_transport'): TCP, Shared memory, Named pipe.</summary>
        public string NetTransport { get; set; }

        /// <summary>"TRUE"/"FALSE" from sys.dm_exec_connections, or null when the login cannot see it.</summary>
        public string EncryptOption { get; set; }

        public bool IsSysAdmin { get; set; }

        public bool IsDbOwner { get; set; }

        /// <summary>Member of sysadmin, db_owner or db_backupoperator (needed for backups in Phase 6).</summary>
        public bool CanBackupDatabase { get; set; }

        public bool IsReadOnlyDatabase { get; set; }

        /// <summary>Human-friendly version, e.g. "SQL Server 2022 (16.0.4135.4) RTM CU12".</summary>
        public string DisplayVersion
        {
            get
            {
                string major = MapMajorVersion(ProductVersion);
                string level = string.IsNullOrEmpty(ProductUpdateLevel) ? ProductLevel : ProductLevel + " " + ProductUpdateLevel;
                return (major ?? "SQL Server") + " (" + ProductVersion + ")" + (string.IsNullOrEmpty(level) ? string.Empty : " " + level);
            }
        }

        public static string MapMajorVersion(string productVersion)
        {
            if (string.IsNullOrEmpty(productVersion))
            {
                return null;
            }

            string major = productVersion.Split('.')[0];
            switch (major)
            {
                case "17": return "SQL Server 2025";
                case "16": return "SQL Server 2022";
                case "15": return "SQL Server 2019";
                case "14": return "SQL Server 2017";
                case "13": return "SQL Server 2016";
                case "12": return "SQL Server 2014";
                case "11": return "SQL Server 2012";
                default: return "SQL Server";
            }
        }
    }
}
