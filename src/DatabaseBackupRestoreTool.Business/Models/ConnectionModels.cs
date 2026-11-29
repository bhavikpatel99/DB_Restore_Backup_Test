using System;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Input for testing or establishing a connection.</summary>
    public sealed class ConnectionRequest
    {
        public ConnectionSettings Settings { get; set; }

        /// <summary>
        /// Password typed by the user (SQL Server authentication). Null or empty means "use the saved
        /// password of <see cref="ExistingProfile"/>". Never logged, never stored in plain text.
        /// </summary>
        public string Password { get; set; }

        /// <summary>The saved profile being edited or used, or null for a new connection.</summary>
        public ConnectionProfile ExistingProfile { get; set; }

        /// <summary>Store the password (DPAPI-protected) in the profile.</summary>
        public bool RememberPassword { get; set; } = true;

        public bool HasTypedPassword => !string.IsNullOrEmpty(Password);
    }

    /// <summary>Result of Make Connection or of connecting with a saved profile.</summary>
    public sealed class MakeConnectionResult
    {
        public bool Succeeded { get; set; }

        /// <summary>Validation problems that prevented the attempt (null when validation passed).</summary>
        public ValidationResult Validation { get; set; }

        public ConnectionTestResult Test { get; set; }

        public ActiveConnection Connection { get; set; }

        /// <summary>The saved (or used) profile, when the application database is available.</summary>
        public ConnectionProfile Profile { get; set; }

        public bool ProfileSaved { get; set; }

        /// <summary>Why the profile could not be saved, while the connection itself succeeded.</summary>
        public string ProfileWarning { get; set; }

        /// <summary>The saved profile uses SQL authentication without a stored password: ask the user.</summary>
        public bool PasswordRequired { get; set; }

        /// <summary>User-facing summary for failures.</summary>
        public string Message { get; set; }
    }

    /// <summary>Production classification of a connection.</summary>
    public sealed class ProductionAssessment
    {
        public bool IsProduction => DeclaredProduction || MatchedPattern != null;

        /// <summary>The profile's environment is set to Production.</summary>
        public bool DeclaredProduction { get; set; }

        /// <summary>Configured pattern found in a server, instance, database or profile name (null when none).</summary>
        public string MatchedPattern { get; set; }

        /// <summary>The name in which the pattern was found.</summary>
        public string MatchedValue { get; set; }

        public string Describe()
        {
            if (DeclaredProduction)
            {
                return "The environment is set to Production.";
            }

            return MatchedPattern == null
                ? "Not a production database."
                : string.Format("'{0}' contains '{1}', a configured production name pattern.", MatchedValue, MatchedPattern);
        }
    }

    /// <summary>
    /// The connection the user established. Holds the password only DPAPI-protected; the plain value
    /// exists only briefly while a connection string is built.
    /// </summary>
    public sealed class ActiveConnection
    {
        public int? ConnectionProfileId { get; set; }

        public ConnectionSettings Settings { get; set; }

        /// <summary>DPAPI-protected password (SQL Server authentication), never plain text.</summary>
        public string ProtectedPassword { get; set; }

        public ServerConnectionInfo ServerInfo { get; set; }

        public ProductionAssessment Production { get; set; }

        public DateTime ConnectedAtUtc { get; set; }

        public string ProfileName => Settings == null ? null : Settings.ProfileName;

        public string DatabaseName => ServerInfo != null && !string.IsNullOrEmpty(ServerInfo.DatabaseName)
            ? ServerInfo.DatabaseName
            : (Settings == null ? null : Settings.DatabaseName);

        public bool IsProduction => Production != null && Production.IsProduction;
    }
}
