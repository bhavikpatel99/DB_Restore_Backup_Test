using System;
using System.Linq;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Validators
{
    /// <summary>Field keys used in <see cref="ValidationResult.FieldErrors"/> for connection settings.</summary>
    public static class ConnectionFields
    {
        public const string ProfileName = "ProfileName";
        public const string ServerName = "ServerName";
        public const string InstanceName = "InstanceName";
        public const string Port = "Port";
        public const string DatabaseName = "DatabaseName";
        public const string UserName = "UserName";
        public const string Password = "Password";
        public const string Encryption = "Encryption";
        public const string ConnectTimeout = "ConnectTimeout";
    }

    /// <summary>Options that depend on the operation being validated.</summary>
    public sealed class ConnectionValidationOptions
    {
        /// <summary>Saving a profile requires a profile name; a plain test does not.</summary>
        public bool RequireProfileName { get; set; }

        /// <summary>A password was typed in this request.</summary>
        public bool PasswordProvided { get; set; }

        /// <summary>The profile being used already has a saved password.</summary>
        public bool HasSavedPassword { get; set; }
    }

    /// <summary>Validates connection settings before any network call is made.</summary>
    public sealed class ConnectionSettingsValidator
    {
        // Host names, IPv4/IPv6 addresses, "(localdb)\name", "tcp:" prefixes, "\instance" and ",port".
        private static readonly Regex ServerPattern = new Regex(@"^[A-Za-z0-9._\-\\,:()\[\]]+$", RegexOptions.Compiled);

        // SQL Server instance names: start with a letter or underscore; letters, digits, _ and $.
        private static readonly Regex InstancePattern = new Regex(@"^[A-Za-z_][A-Za-z0-9_$]*$", RegexOptions.Compiled);

        public ValidationResult Validate(ConnectionSettings settings, ConnectionValidationOptions options)
        {
            var result = new ValidationResult();
            if (settings == null)
            {
                return result.AddError("Connection settings are missing.");
            }

            options = options ?? new ConnectionValidationOptions();

            ValidateProfileName(result, settings.ProfileName, options.RequireProfileName);
            ValidateServer(result, settings);
            ValidateDatabase(result, settings.DatabaseName);
            ValidateAuthentication(result, settings, options);
            ValidateSecurityOptions(result, settings);
            return result;
        }

        private static void ValidateProfileName(ValidationResult result, string name, bool required)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                if (required)
                {
                    result.AddError(ConnectionFields.ProfileName, "Enter a profile name to save the connection.");
                }

                return;
            }

            if (name.Trim().Length > AppConstants.MaxProfileNameLength)
            {
                result.AddError(ConnectionFields.ProfileName, string.Format("The profile name can be at most {0} characters.", AppConstants.MaxProfileNameLength));
            }
            else if (name.Any(char.IsControl))
            {
                result.AddError(ConnectionFields.ProfileName, "The profile name contains invalid characters.");
            }
        }

        private static void ValidateServer(ValidationResult result, ConnectionSettings settings)
        {
            string server = (settings.ServerName ?? string.Empty).Trim();
            string instance = (settings.InstanceName ?? string.Empty).Trim();

            if (server.Length == 0)
            {
                result.AddError(ConnectionFields.ServerName, "Enter the server name or IP address.");
            }
            else if (server.Length > AppConstants.MaxServerNameLength)
            {
                result.AddError(ConnectionFields.ServerName, string.Format("The server name can be at most {0} characters.", AppConstants.MaxServerNameLength));
            }
            else if (!ServerPattern.IsMatch(server))
            {
                result.AddError(ConnectionFields.ServerName, "The server name contains invalid characters (spaces, ';' and '=' are not allowed).");
            }
            else
            {
                if (server.Contains("\\") && instance.Length > 0)
                {
                    result.AddError(ConnectionFields.InstanceName, "The server name already contains an instance (\\). Leave the instance field empty.");
                }

                if (server.Contains(",") && settings.Port.HasValue)
                {
                    result.AddError(ConnectionFields.Port, "The server name already contains a port (,). Leave the port field empty.");
                }
            }

            if (instance.Length > 0)
            {
                if (instance.Length > AppConstants.MaxInstanceNameLength || !InstancePattern.IsMatch(instance))
                {
                    result.AddError(ConnectionFields.InstanceName, "Instance names have at most 16 characters: letters, digits, '_' or '$', starting with a letter or '_'.");
                }
                else if (settings.Port.HasValue)
                {
                    result.AddWarning(ConnectionFields.InstanceName, "A port is specified, so the instance name is ignored (the port identifies the instance).");
                }
            }

            if (settings.Port.HasValue && (settings.Port.Value < 1 || settings.Port.Value > 65535))
            {
                result.AddError(ConnectionFields.Port, "The port must be between 1 and 65535.");
            }

            if (settings.ConnectTimeoutSeconds < AppConstants.MinConnectionTimeoutSeconds || settings.ConnectTimeoutSeconds > AppConstants.MaxConnectionTimeoutSeconds)
            {
                result.AddError(ConnectionFields.ConnectTimeout, string.Format("The connect timeout must be between {0} and {1} seconds.",
                    AppConstants.MinConnectionTimeoutSeconds, AppConstants.MaxConnectionTimeoutSeconds));
            }
        }

        private static void ValidateDatabase(ValidationResult result, string database)
        {
            string name = (database ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                result.AddError(ConnectionFields.DatabaseName, "Enter the database name.");
            }
            else if (name.Length > AppConstants.MaxSqlIdentifierLength)
            {
                result.AddError(ConnectionFields.DatabaseName, "Database names can be at most 128 characters.");
            }
            else if (name.Any(char.IsControl))
            {
                result.AddError(ConnectionFields.DatabaseName, "The database name contains invalid characters.");
            }
        }

        private static void ValidateAuthentication(ValidationResult result, ConnectionSettings settings, ConnectionValidationOptions options)
        {
            if (settings.AuthenticationType != SqlAuthenticationType.SqlServer)
            {
                return;
            }

            string user = (settings.UserName ?? string.Empty).Trim();
            if (user.Length == 0)
            {
                result.AddError(ConnectionFields.UserName, "Enter the SQL Server login name.");
            }
            else if (user.Length > AppConstants.MaxSqlIdentifierLength || user.Any(char.IsControl))
            {
                result.AddError(ConnectionFields.UserName, "The login name is invalid (at most 128 printable characters).");
            }

            if (!options.PasswordProvided && !options.HasSavedPassword)
            {
                result.AddError(ConnectionFields.Password, "Enter the password.");
            }
        }

        private static void ValidateSecurityOptions(ValidationResult result, ConnectionSettings settings)
        {
            if (settings.EncryptMode == ConnectionEncryptMode.Strict && settings.TrustServerCertificate)
            {
                result.AddWarning(ConnectionFields.Encryption, "Strict encryption always validates the server certificate; 'Trust server certificate' is ignored.");
            }
            else if (settings.TrustServerCertificate)
            {
                result.AddWarning(ConnectionFields.Encryption, "The server certificate will not be validated. Use this only for development servers with self-signed certificates.");
            }

            if (settings.EncryptMode == ConnectionEncryptMode.Optional)
            {
                result.AddWarning(ConnectionFields.Encryption, "Data will be sent unencrypted unless the server forces encryption. Prefer Mandatory or Strict.");
            }
        }
    }
}
