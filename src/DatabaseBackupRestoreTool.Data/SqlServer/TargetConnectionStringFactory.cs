using System;
using System.Globalization;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>
    /// Uses <see cref="SqlConnectionStringBuilder"/>, which quotes every value correctly, so values typed
    /// by the user (server, database, login, password) can never inject extra connection-string keywords.
    /// </summary>
    public sealed class TargetConnectionStringFactory : ITargetConnectionStringFactory
    {
        public string Build(ConnectionSettings settings, string password, ConnectionPurpose purpose)
        {
            return CreateBuilder(settings, password, purpose).ConnectionString;
        }

        public string BuildForDisplay(ConnectionSettings settings, ConnectionPurpose purpose)
        {
            SqlConnectionStringBuilder builder = CreateBuilder(settings, null, purpose);
            if (settings.AuthenticationType == SqlAuthenticationType.SqlServer)
            {
                builder.Password = AppConstants.MaskedValue;
            }

            return builder.ConnectionString;
        }

        /// <summary>"Server", "Server\Instance" or "Server,Port".</summary>
        public static string BuildDataSource(ConnectionSettings settings)
        {
            string server = (settings.ServerName ?? string.Empty).Trim();
            if (settings.Port.HasValue)
            {
                return server + "," + settings.Port.Value.ToString(CultureInfo.InvariantCulture);
            }

            string instance = (settings.InstanceName ?? string.Empty).Trim();
            return instance.Length == 0 ? server : server + "\\" + instance;
        }

        private static SqlConnectionStringBuilder CreateBuilder(ConnectionSettings settings, string password, ConnectionPurpose purpose)
        {
            Guard.NotNull(settings, nameof(settings));

            var builder = new SqlConnectionStringBuilder
            {
                DataSource = BuildDataSource(settings),
                InitialCatalog = purpose == ConnectionPurpose.ServerBrowse || string.IsNullOrWhiteSpace(settings.DatabaseName)
                    ? "master"
                    : settings.DatabaseName.Trim(),
                ConnectTimeout = settings.ConnectTimeoutSeconds,
                ApplicationName = AppConstants.SqlApplicationName,
                Pooling = purpose == ConnectionPurpose.Work,
                PersistSecurityInfo = false,
                MultipleActiveResultSets = false,
                ApplicationIntent = settings.ApplicationIntent == ConnectionApplicationIntent.ReadOnly
                    ? ApplicationIntent.ReadOnly
                    : ApplicationIntent.ReadWrite,
                MultiSubnetFailover = settings.MultiSubnetFailover,
                Encrypt = MapEncrypt(settings.EncryptMode),
                TrustServerCertificate = settings.TrustServerCertificate && settings.EncryptMode != ConnectionEncryptMode.Strict
            };

            if (settings.AuthenticationType == SqlAuthenticationType.Windows)
            {
                builder.IntegratedSecurity = true;
            }
            else
            {
                builder.IntegratedSecurity = false;
                builder.UserID = (settings.UserName ?? string.Empty).Trim();
                builder.Password = password ?? string.Empty;
            }

            return builder;
        }

        private static SqlConnectionEncryptOption MapEncrypt(ConnectionEncryptMode mode)
        {
            switch (mode)
            {
                case ConnectionEncryptMode.Optional:
                    return SqlConnectionEncryptOption.Optional;
                case ConnectionEncryptMode.Strict:
                    return SqlConnectionEncryptOption.Strict;
                case ConnectionEncryptMode.Mandatory:
                    return SqlConnectionEncryptOption.Mandatory;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown encryption mode.");
            }
        }
    }
}
