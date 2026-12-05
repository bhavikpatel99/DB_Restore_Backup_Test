using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Criteria for searching the execution or test history (usp_ExecutionSession_Search, usp_TestRun_Search).</summary>
    public sealed class HistorySearchCriteria
    {
        public const int DefaultTop = 200;
        public const int MaxTop = 2000;

        /// <summary>Exact server name, or null for all.</summary>
        public string ServerName { get; set; }

        /// <summary>Exact database name, or null for all.</summary>
        public string DatabaseName { get; set; }

        public ExecutionOverallStatus? OverallStatus { get; set; }

        /// <summary>Started at or after (UTC).</summary>
        public DateTime? FromUtc { get; set; }

        /// <summary>Started before (UTC).</summary>
        public DateTime? ToUtc { get; set; }

        /// <summary>Text contained in the repository, branch, commit, user, id, message or a script or test name (wildcards are literal).</summary>
        public string Text { get; set; }

        public int Top { get; set; } = DefaultTop;
    }

    /// <summary>Servers and databases that appear in the history, for the search filters.</summary>
    public sealed class HistoryFilterValues
    {
        public IReadOnlyList<string> Servers { get; set; } = new string[0];
        public IReadOnlyList<string> Databases { get; set; } = new string[0];
    }
}
