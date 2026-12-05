using System;
using System.Collections.Generic;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Common.Models
{
    public enum PrincipalType
    {
        /// <summary>A Windows account, DOMAIN\user.</summary>
        User,

        /// <summary>A Windows group, DOMAIN\group.</summary>
        Group
    }

    /// <summary>A role assigned to a Windows account or group (dbo.AppUserRole).</summary>
    public sealed class RoleAssignment
    {
        public int AppUserRoleId { get; set; }
        public string PrincipalName { get; set; }
        public PrincipalType PrincipalType { get; set; }
        public AppRole Role { get; set; }
        public string Notes { get; set; }
        public string GrantedBy { get; set; }
        public DateTime GrantedUtc { get; set; }

        /// <summary>SQL Server login that made the assignment.</summary>
        public string GrantedByLogin { get; set; }
    }

    /// <summary>What the application database knows about the caller's roles (usp_Security_ResolveRole).</summary>
    public sealed class RoleResolution
    {
        /// <summary>Assignments that apply to the caller, highest role first.</summary>
        public IReadOnlyList<RoleAssignment> Matches { get; set; } = new RoleAssignment[0];

        /// <summary>The user name the server used: the Windows login (verified) or the name reported by the application.</summary>
        public string EffectiveUserName { get; set; }

        /// <summary>True when the server took the identity and groups from the Windows authentication of the connection.</summary>
        public bool IsVerifiedIdentity { get; set; }

        public int AdministratorCount { get; set; }
        public int AssignmentCount { get; set; }

        /// <summary>Role of users without an assignment.</summary>
        public AppRole DefaultRole { get; set; } = AppRole.Viewer;
    }

    /// <summary>One row of dbo.AppSetting.</summary>
    public sealed class AppSettingRecord
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public string Description { get; set; }
        public DateTime UpdatedUtc { get; set; }
        public string UpdatedBy { get; set; }
    }

    /// <summary>Criteria of an audit log search; null values do not filter.</summary>
    public sealed class AuditQuery
    {
        public string Category { get; set; }
        public string Outcome { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
        public string Text { get; set; }
        public int Top { get; set; } = 500;
    }
}
