using System;
using System.Globalization;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>
    /// Everything needed to connect to a target SQL Server, except the password.
    /// Passwords are never part of this type; they travel separately and are stored only DPAPI-protected.
    /// </summary>
    public sealed class ConnectionSettings
    {
        public string ProfileName { get; set; }

        /// <summary>Host name, FQDN or IP address. May also contain "\Instance" or ",Port" when those fields are empty.</summary>
        public string ServerName { get; set; }

        public string InstanceName { get; set; }

        public int? Port { get; set; }

        public string DatabaseName { get; set; }

        public SqlAuthenticationType AuthenticationType { get; set; }

        /// <summary>SQL login name (SQL Server authentication only).</summary>
        public string UserName { get; set; }

        public ConnectionEncryptMode EncryptMode { get; set; } = ConnectionEncryptMode.Mandatory;

        public bool TrustServerCertificate { get; set; }

        public int ConnectTimeoutSeconds { get; set; } = 15;

        public ConnectionApplicationIntent ApplicationIntent { get; set; }

        public bool MultiSubnetFailover { get; set; }

        public DatabaseEnvironment Environment { get; set; } = DatabaseEnvironment.Development;

        /// <summary>"Server\Instance" or "Server,Port" as it will be used in the connection.</summary>
        public string DisplayServer
        {
            get
            {
                string server = (ServerName ?? string.Empty).Trim();
                if (Port.HasValue)
                {
                    return server + "," + Port.Value.ToString(CultureInfo.InvariantCulture);
                }

                return string.IsNullOrWhiteSpace(InstanceName) ? server : server + "\\" + InstanceName.Trim();
            }
        }

        public ConnectionSettings Clone()
        {
            return (ConnectionSettings)MemberwiseClone();
        }

        /// <summary>
        /// Identifies the connection-relevant values (everything except profile name and environment).
        /// Used to know whether the current values have been tested successfully.
        /// </summary>
        public string GetConnectionFingerprint()
        {
            return string.Join("|",
                (ServerName ?? string.Empty).Trim().ToUpperInvariant(),
                (InstanceName ?? string.Empty).Trim().ToUpperInvariant(),
                Port.HasValue ? Port.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                (DatabaseName ?? string.Empty).Trim(),
                AuthenticationType,
                AuthenticationType == SqlAuthenticationType.SqlServer ? (UserName ?? string.Empty).Trim() : string.Empty,
                EncryptMode,
                TrustServerCertificate,
                ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture),
                ApplicationIntent,
                MultiSubnetFailover);
        }

        public static string FormatAuthentication(SqlAuthenticationType type)
        {
            return type == SqlAuthenticationType.Windows ? "Windows Authentication" : "SQL Server Authentication";
        }
    }
}
