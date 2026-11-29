using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Everything the dashboard displays, gathered in one call.</summary>
    public sealed class DashboardSnapshot
    {
        public SessionState Session { get; set; }

        public IReadOnlyList<WorkflowStepStatus> Steps { get; set; }

        public AppDatabaseStatus AppDatabase { get; set; }

        public HostInformation Host { get; set; }

        public DateTime GeneratedAt { get; set; }

        public int CompletedStepCount => Steps == null ? 0 : Steps.Count(s => s.State == WorkflowStepState.Completed);

        public int TotalStepCount => Steps == null ? 0 : Steps.Count;

        public WorkflowStepStatus CurrentStep => Steps == null ? null : Steps.FirstOrDefault(s => s.IsCurrent);
    }

    /// <summary>Machine, user and folder information shown on the dashboard.</summary>
    public sealed class HostInformation
    {
        public string UserName { get; set; }
        public string DisplayName { get; set; }
        public string MachineName { get; set; }
        public string OperatingSystem { get; set; }
        public string DotNetVersion { get; set; }
        public string ProcessArchitecture { get; set; }
        public string ApplicationVersion { get; set; }
        public string ScriptsFolder { get; set; }
        public string LogsFolder { get; set; }
        public string ReportsFolder { get; set; }
        public DateTime ApplicationStartedUtc { get; set; }
    }
}
