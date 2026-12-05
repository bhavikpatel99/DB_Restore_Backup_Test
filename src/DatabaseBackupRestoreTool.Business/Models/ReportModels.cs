using System;
using System.Collections.Generic;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>The two kinds of runs with reports: script executions and test runs.</summary>
    public enum HistoryKind
    {
        Execution,
        TestRun
    }

    /// <summary>Search of the execution or test history as entered on the Execution History page.</summary>
    public sealed class HistoryQuery
    {
        public HistoryKind Kind { get; set; }

        /// <summary>Exact server name, or null/empty for all.</summary>
        public string ServerName { get; set; }

        /// <summary>Exact database name, or null/empty for all.</summary>
        public string DatabaseName { get; set; }

        public ExecutionOverallStatus? Status { get; set; }

        /// <summary>First day (local date), inclusive.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Last day (local date), inclusive.</summary>
        public DateTime? ToDate { get; set; }

        /// <summary>Repository, branch, commit, user, id, message, script or test name.</summary>
        public string Text { get; set; }

        public int Top { get; set; } = HistorySearchCriteria.DefaultTop;
    }

    /// <summary>One execution session or test run in the history grid.</summary>
    public sealed class HistoryEntry
    {
        public HistoryKind Kind { get; set; }
        public Guid Id { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public TimeSpan? Duration { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsProduction { get; set; }
        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string CommitSha { get; set; }
        public int Total { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }

        /// <summary>Test runs only.</summary>
        public int Warnings { get; set; }

        public int Skipped { get; set; }

        /// <summary>Executions only: NotRequested, Succeeded or Failed.</summary>
        public string BackupStatus { get; set; }

        /// <summary>Executions only: NotApplicable, Succeeded or Failed.</summary>
        public string RestoreStatus { get; set; }

        public ExecutionOverallStatus OverallStatus { get; set; }
        public string ExecutedBy { get; set; }
        public string Message { get; set; }

        /// <summary>A run of this application session that is not in the application database (not configured or saving failed).</summary>
        public bool NotSaved { get; set; }

        public string ShortCommit => string.IsNullOrEmpty(CommitSha) ? string.Empty : CommitSha.Length > 7 ? CommitSha.Substring(0, 7) : CommitSha;
    }

    public sealed class HistorySearchResult
    {
        public IReadOnlyList<HistoryEntry> Entries { get; set; } = new HistoryEntry[0];

        /// <summary>The application database could be searched.</summary>
        public bool HistoryAvailable { get; set; }

        /// <summary>For example why only this session's runs are listed.</summary>
        public string Notice { get; set; }

        /// <summary>The number of rows reached the limit; narrow the search to see older runs.</summary>
        public bool Truncated { get; set; }
    }

    /// <summary>A report ready to view and export.</summary>
    public sealed class ExecutionReport
    {
        public HistoryEntry Entry { get; set; }
        public ReportDocument Document { get; set; }

        /// <summary>Read from the application database (false: built from this session's results).</summary>
        public bool FromHistory { get; set; }
    }
}
