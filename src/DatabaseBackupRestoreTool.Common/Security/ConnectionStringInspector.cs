using System;
using System.Data.Common;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>Security-relevant facts of a SQL Server connection string. Never exposes the password itself.</summary>
    public sealed class ConnectionStringFacts
    {
        public bool IsValid { get; set; }
        public string DataSource { get; set; }
        public string Database { get; set; }

        /// <summary>Integrated Security / Trusted_Connection (Windows authentication).</summary>
        public bool UsesIntegratedSecurity { get; set; }

        /// <summary>A non-empty Password / Pwd value is present.</summary>
        public bool HasPassword { get; set; }

        /// <summary>The Encrypt value as written (null when absent: Microsoft.Data.SqlClient 4+ then encrypts).</summary>
        public string Encrypt { get; set; }

        public bool TrustServerCertificate { get; set; }

        /// <summary>LocalDB, ".", "(local)", "localhost" or the computer name: traffic does not leave the computer.</summary>
        public bool IsLocalServer { get; set; }

        /// <summary>Traffic is encrypted: Encrypt absent (SqlClient 4+ default), True, Mandatory or Strict.</summary>
        public bool IsEncrypted
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Encrypt))
                {
                    return true;
                }

                string value = Encrypt.Trim();
                return value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("mandatory", StringComparison.OrdinalIgnoreCase) || value.Equals("strict", StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public static class ConnectionStringInspector
    {
        public static ConnectionStringFacts Inspect(string connectionString)
        {
            var facts = new ConnectionStringFacts();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return facts;
            }

            var builder = new DbConnectionStringBuilder();
            try
            {
                builder.ConnectionString = connectionString;
            }
            catch (ArgumentException)
            {
                return facts;
            }

            facts.IsValid = true;
            facts.DataSource = First(builder, "Data Source", "Server", "Address", "Addr", "Network Address");
            facts.Database = First(builder, "Initial Catalog", "Database");
            string integrated = First(builder, "Integrated Security", "Trusted_Connection");
            facts.UsesIntegratedSecurity = IsTrue(integrated) || string.Equals(integrated, "SSPI", StringComparison.OrdinalIgnoreCase);
            facts.HasPassword = !string.IsNullOrEmpty(First(builder, "Password", "Pwd"));
            facts.Encrypt = First(builder, "Encrypt");
            facts.TrustServerCertificate = IsTrue(First(builder, "TrustServerCertificate", "Trust Server Certificate"));
            facts.IsLocalServer = IsLocal(facts.DataSource);
            return facts;
        }

        public static bool IsLocal(string dataSource)
        {
            if (string.IsNullOrWhiteSpace(dataSource))
            {
                return false;
            }

            string server = dataSource.Trim();
            int colon = server.IndexOf(':');
            if (colon >= 0 && colon < 5)
            {
                server = server.Substring(colon + 1); // tcp:, np:, lpc:
            }

            if (server.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int cut = server.IndexOfAny(new[] { '\\', ',' });
            string host = (cut >= 0 ? server.Substring(0, cut) : server).Trim();
            return host == "." || host.Equals("(local)", StringComparison.OrdinalIgnoreCase) || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host == "127.0.0.1" || host == "::1" || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        }

        private static string First(DbConnectionStringBuilder builder, params string[] keys)
        {
            foreach (string key in keys)
            {
                object value;
                if (builder.TryGetValue(key, out value) && value != null)
                {
                    return Convert.ToString(value);
                }
            }

            return null;
        }

        private static bool IsTrue(string value)
        {
            return value != null && (value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) || value.Trim().Equals("yes", StringComparison.OrdinalIgnoreCase));
        }
    }
}
