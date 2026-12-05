using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Business.Validators
{
    /// <summary>Validates the application configuration at start-up.</summary>
    public sealed class AppSettingsValidator : IValidator<AppSettings>
    {
        private static readonly string[] LogLevels = { "Verbose", "Debug", "Information", "Warning", "Error", "Fatal" };

        public ValidationResult Validate(AppSettings settings)
        {
            var result = new ValidationResult();
            if (settings == null)
            {
                return result.AddError("Application settings could not be loaded.");
            }

            ValidateFolder(result, ConfigKeys.DataRootFolder, settings.DataRootFolder);
            ValidateFolder(result, ConfigKeys.ScriptsFolder, settings.ScriptsFolder);
            ValidateFolder(result, ConfigKeys.LogsFolder, settings.LogsFolder);
            ValidateFolder(result, ConfigKeys.ReportsFolder, settings.ReportsFolder);

            ValidateRange(result, ConfigKeys.DefaultCommandTimeoutSeconds, settings.DefaultCommandTimeoutSeconds,
                AppConstants.MinCommandTimeoutSeconds, AppConstants.MaxCommandTimeoutSeconds);
            ValidateRange(result, ConfigKeys.ConnectionTimeoutSeconds, settings.ConnectionTimeoutSeconds,
                AppConstants.MinConnectionTimeoutSeconds, AppConstants.MaxConnectionTimeoutSeconds);
            ValidateRange(result, ConfigKeys.LogRetentionDays, settings.LogRetentionDays,
                AppConstants.MinLogRetentionDays, AppConstants.MaxLogRetentionDays);

            if (!LogLevels.Contains(settings.MinimumLogLevel ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            {
                result.AddError(string.Format("{0} must be one of: {1}.", ConfigKeys.MinimumLogLevel, string.Join(", ", LogLevels)));
            }

            if (settings.ProductionNamePatterns == null || settings.ProductionNamePatterns.Count == 0)
            {
                result.AddWarning(ConfigKeys.ProductionNamePatterns + " is empty: databases will not be recognised as production by name.");
            }

            AppRole offlineRole;
            if (!AppRoleNames.TryParse(settings.OfflineRole, out offlineRole))
            {
                result.AddError(ConfigKeys.OfflineRole + " must be Viewer, Developer, DBA or Administrator.");
            }
            else if (offlineRole > AppRole.Developer)
            {
                result.AddWarning(ConfigKeys.OfflineRole + " is " + settings.OfflineRole + ": without the application database the tool uses Developer at most.");
            }

            ValidateAppDatabaseConnectionString(result, settings.AppDatabaseConnectionString, settings.AppDatabaseConnectionStringProtected);
            return result;
        }

        private static void ValidateFolder(ValidationResult result, string key, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                result.AddError(key + " is not set.");
                return;
            }

            if (System.Text.RegularExpressions.Regex.IsMatch(path, "%[^%]+%"))
            {
                result.AddError(string.Format("{0} uses an environment variable that is not defined on this computer: '{1}'.", key, path));
                return;
            }

            try
            {
                if (!Path.IsPathRooted(path))
                {
                    result.AddError(string.Format("{0} must resolve to an absolute path (current value: '{1}').", key, path));
                    return;
                }

                Path.GetFullPath(path);
                if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                {
                    result.AddError(string.Format("{0} contains invalid characters: '{1}'.", key, path));
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                result.AddError(string.Format("{0} is not a valid path ('{1}'): {2}", key, path, ex.Message));
            }
        }

        private static void ValidateRange(ValidationResult result, string key, int value, int min, int max)
        {
            if (value == int.MinValue)
            {
                result.AddError(key + " must be a whole number.");
            }
            else if (value < min || value > max)
            {
                result.AddError(string.Format("{0} must be between {1} and {2} (current value: {3}).", key, min, max, value));
            }
        }

        private static void ValidateAppDatabaseConnectionString(ValidationResult result, string connectionString, bool sectionProtected)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                result.AddWarning("The '" + AppConstants.AppDatabaseConnectionStringName + "' connection string is not configured. Connection profiles, execution history and audit records cannot be stored until it is.");
                return;
            }

            var builder = new DbConnectionStringBuilder();
            try
            {
                builder.ConnectionString = connectionString;
            }
            catch (ArgumentException)
            {
                // The exception message can contain the connection string, so it is not included.
                result.AddError("The '" + AppConstants.AppDatabaseConnectionStringName + "' connection string is malformed.");
                return;
            }

            if (!sectionProtected && ConnectionStringInspector.Inspect(connectionString).HasPassword)
            {
                result.AddWarning("The '" + AppConstants.AppDatabaseConnectionStringName + "' connection string contains a password in plain text. Prefer Integrated Security, or encrypt the <connectionStrings> section (see docs/Installation-and-Configuration.md).");
            }
        }
    }
}
