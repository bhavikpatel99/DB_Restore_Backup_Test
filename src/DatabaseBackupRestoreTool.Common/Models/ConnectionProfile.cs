using System;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>A saved, reusable connection profile (dbo.ConnectionProfile). Owned by one Windows user.</summary>
    public sealed class ConnectionProfile
    {
        public int ConnectionProfileId { get; set; }

        public string OwnerUserName { get; set; }

        public ConnectionSettings Settings { get; set; } = new ConnectionSettings();

        /// <summary>DPAPI-protected password ("dpapi:v1:..."), or null when no password is saved.</summary>
        public string ProtectedPassword { get; set; }

        /// <summary>True when the profile stores a password (the value itself may not be loaded).</summary>
        public bool HasSavedPassword { get; set; }

        public DateTime CreatedUtc { get; set; }

        public DateTime UpdatedUtc { get; set; }

        public DateTime? LastUsedUtc { get; set; }

        public DateTime? LastTestSucceededUtc { get; set; }

        /// <summary>Optimistic-concurrency token (SQL Server rowversion).</summary>
        public byte[] RowVersion { get; set; }

        public string ProfileName => Settings == null ? null : Settings.ProfileName;
    }
}
