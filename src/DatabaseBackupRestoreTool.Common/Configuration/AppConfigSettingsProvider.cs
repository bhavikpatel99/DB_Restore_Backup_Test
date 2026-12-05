using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Constants;

namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>
    /// Reads <see cref="AppSettings"/> from App.config (&lt;appSettings&gt; and &lt;connectionStrings&gt;).
    /// Missing values fall back to safe defaults. Environment variables such as %LOCALAPPDATA% are
    /// expanded and relative folders are resolved against <see cref="AppSettings.DataRootFolder"/>.
    /// Values that are present but malformed (for example a non-numeric timeout) are kept as-is
    /// where possible so that the validator can report them, instead of silently using a default.
    /// </summary>
    public sealed class AppConfigSettingsProvider : IAppSettingsProvider
    {
        private readonly NameValueCollection _appSettings;
        private readonly string _appDatabaseConnectionString;
        private readonly bool _connectionStringsProtected;

        public AppConfigSettingsProvider(NameValueCollection appSettings, string appDatabaseConnectionString, bool connectionStringsProtected = false)
        {
            _appSettings = appSettings ?? new NameValueCollection();
            _appDatabaseConnectionString = appDatabaseConnectionString;
            _connectionStringsProtected = connectionStringsProtected;
        }

        /// <summary>Creates a provider bound to the running application's configuration file.</summary>
        public static AppConfigSettingsProvider FromConfigurationFile()
        {
            ConnectionStringSettings appDb = ConfigurationManager.ConnectionStrings[AppConstants.AppDatabaseConnectionStringName];
            return new AppConfigSettingsProvider(ConfigurationManager.AppSettings, appDb == null ? null : appDb.ConnectionString,
                ConfigurationProtection.IsConnectionStringsSectionProtected());
        }

        public AppSettings Load()
        {
            var defaultRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppConstants.DataFolderName);

            string root = ResolveFolder(Get(ConfigKeys.DataRootFolder), null) ?? defaultRoot;

            var settings = new AppSettings
            {
                DataRootFolder = root,
                ScriptsFolder = ResolveFolder(Get(ConfigKeys.ScriptsFolder), root) ?? Path.Combine(root, AppConstants.DefaultScriptsFolderName),
                LogsFolder = ResolveFolder(Get(ConfigKeys.LogsFolder), root) ?? Path.Combine(root, AppConstants.DefaultLogsFolderName),
                ReportsFolder = ResolveFolder(Get(ConfigKeys.ReportsFolder), root) ?? Path.Combine(root, AppConstants.DefaultReportsFolderName),
                DefaultCommandTimeoutSeconds = GetInt(ConfigKeys.DefaultCommandTimeoutSeconds, 300),
                ConnectionTimeoutSeconds = GetInt(ConfigKeys.ConnectionTimeoutSeconds, 15),
                LogRetentionDays = GetInt(ConfigKeys.LogRetentionDays, 30),
                MinimumLogLevel = Get(ConfigKeys.MinimumLogLevel) ?? "Information",
                AllowMultipleInstances = GetBool(ConfigKeys.AllowMultipleInstances, false),
                ProductionNamePatterns = (Get(ConfigKeys.ProductionNamePatterns) ?? "prod,prd,live,production")
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => p.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                AppDatabaseConnectionString = string.IsNullOrWhiteSpace(_appDatabaseConnectionString) ? null : _appDatabaseConnectionString.Trim(),
                AppDatabaseConnectionStringProtected = _connectionStringsProtected,
                OfflineRole = Get(ConfigKeys.OfflineRole) ?? "Developer"
            };

            return settings;
        }

        private string Get(string key)
        {
            string value = _appSettings[key];
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private int GetInt(string key, int defaultValue)
        {
            string raw = Get(key);
            if (raw == null)
            {
                return defaultValue;
            }

            int parsed;
            // An unparsable value becomes int.MinValue so the validator reports it explicitly.
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : int.MinValue;
        }

        private bool GetBool(string key, bool defaultValue)
        {
            string raw = Get(key);
            bool parsed;
            return raw != null && bool.TryParse(raw, out parsed) ? parsed : defaultValue;
        }

        /// <summary>
        /// Expands environment variables and makes the path absolute. Returns null for empty input.
        /// Invalid paths are returned unchanged (after expansion) so that the validator can report them.
        /// </summary>
        private static string ResolveFolder(string configured, string root)
        {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return null;
            }

            string expanded = Environment.ExpandEnvironmentVariables(configured);
            try
            {
                if (!Path.IsPathRooted(expanded) && root != null)
                {
                    expanded = Path.Combine(root, expanded);
                }

                return Path.IsPathRooted(expanded) ? Path.GetFullPath(expanded) : expanded;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return expanded;
            }
        }
    }
}
