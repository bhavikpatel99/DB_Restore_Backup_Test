using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>Colour meaning of a status, row or log line.</summary>
    public enum ReportTone
    {
        Neutral,
        Success,
        Warning,
        Danger,
        Info,
        Muted
    }

    public enum ReportColumnKind
    {
        Text,

        /// <summary>Whole or decimal number (long, int, decimal, double).</summary>
        Number,

        /// <summary>A UTC <see cref="DateTime"/>; shown in the report's time zone.</summary>
        DateTime,

        /// <summary>A <see cref="TimeSpan"/>; seconds in Excel and CSV.</summary>
        Duration
    }

    public enum ReportFormat
    {
        Pdf,
        Excel,
        Csv,

        /// <summary>The whole report as plain text.</summary>
        Text,

        /// <summary>The detailed log only, as plain text.</summary>
        LogText
    }

    /// <summary>
    /// A report independent of its output format: a title, a status, and sections of fields, tables and log lines.
    /// The PDF, Excel, CSV and TXT writers render the same document.
    /// </summary>
    public sealed class ReportDocument
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Status { get; set; }
        public ReportTone StatusTone { get; set; }
        public DateTime GeneratedUtc { get; set; }
        public string GeneratedBy { get; set; }

        /// <summary>For example "Database Backup Restore Tool 1.0.0".</summary>
        public string Producer { get; set; }

        /// <summary>Suggested file name without extension.</summary>
        public string FileStem { get; set; }

        public IList<ReportSection> Sections { get; } = new List<ReportSection>();

        /// <summary>The table exported to CSV (one row per script or test).</summary>
        public ReportTableSection PrimaryTable { get; set; }

        /// <summary>Columns added in front of every CSV row (for example the session id, server and database).</summary>
        public IList<KeyValuePair<string, string>> CsvContext { get; } = new List<KeyValuePair<string, string>>();

        public ReportLogSection Log { get; set; }

        /// <summary>Times are shown in this zone (the local zone unless set).</summary>
        public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;
    }

    public abstract class ReportSection
    {
        public string Title { get; set; }
    }

    public sealed class ReportField
    {
        public ReportField(string label, object value, ReportTone tone = ReportTone.Neutral)
        {
            Label = label;
            Value = value;
            Tone = tone;
        }

        public string Label { get; }

        /// <summary>Text, number, UTC <see cref="DateTime"/> or <see cref="TimeSpan"/>.</summary>
        public object Value { get; }

        public ReportTone Tone { get; }
    }

    public sealed class ReportFieldsSection : ReportSection
    {
        public IList<ReportField> Fields { get; } = new List<ReportField>();

        public ReportFieldsSection Add(string label, object value, ReportTone tone = ReportTone.Neutral)
        {
            Fields.Add(new ReportField(label, value, tone));
            return this;
        }
    }

    public sealed class ReportColumn
    {
        public ReportColumn(string header, ReportColumnKind kind = ReportColumnKind.Text, float weight = 1f)
        {
            Header = header;
            Kind = kind;
            Weight = weight;
        }

        public string Header { get; }
        public ReportColumnKind Kind { get; }

        /// <summary>Relative width in the PDF and TXT layouts.</summary>
        public float Weight { get; }

        /// <summary>The row's tone colours this column (for example the Status column).</summary>
        public bool ShowsTone { get; set; }
    }

    public sealed class ReportRow
    {
        public ReportRow(ReportTone tone, params object[] values)
        {
            Tone = tone;
            Values = values;
        }

        public ReportTone Tone { get; }
        public object[] Values { get; }
    }

    public sealed class ReportTableSection : ReportSection
    {
        public IList<ReportColumn> Columns { get; } = new List<ReportColumn>();
        public IList<ReportRow> Rows { get; } = new List<ReportRow>();

        /// <summary>Text shown when there are no rows.</summary>
        public string EmptyText { get; set; } = "None.";

        public ReportTableSection Column(string header, ReportColumnKind kind = ReportColumnKind.Text, float weight = 1f, bool showsTone = false)
        {
            Columns.Add(new ReportColumn(header, kind, weight) { ShowsTone = showsTone });
            return this;
        }
    }

    public sealed class ReportLogLine
    {
        public DateTime TimeUtc { get; set; }
        public string Level { get; set; }

        /// <summary>For example the script number, or empty for session-level lines.</summary>
        public string Source { get; set; }

        public string Message { get; set; }
        public ReportTone Tone { get; set; }
    }

    public sealed class ReportLogSection : ReportSection
    {
        public IList<ReportLogLine> Lines { get; } = new List<ReportLogLine>();
    }
}
