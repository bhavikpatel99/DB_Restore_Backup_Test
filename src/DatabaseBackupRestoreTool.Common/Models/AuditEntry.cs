using System;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>An audit-trail record (who did what, when, from where, and with what outcome).</summary>
    public sealed class AuditEntry
    {
        public long AuditLogId { get; set; }

        public DateTime EventTimeUtc { get; set; }

        public string UserName { get; set; }

        public string MachineName { get; set; }

        /// <summary>Functional area, see <see cref="Constants.AuditCategories"/>.</summary>
        public string Category { get; set; }

        public string Action { get; set; }

        public string Details { get; set; }

        /// <summary>"Success", "Failure" or "Info".</summary>
        public string Outcome { get; set; }

        /// <summary>Correlates entries of the same application session or execution session.</summary>
        public Guid CorrelationId { get; set; }
    }
}
