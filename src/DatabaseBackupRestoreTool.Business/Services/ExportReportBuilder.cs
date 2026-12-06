using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The completion report of a data export: options, one row per table (rows, filter by column and operator, files)
    /// and one row per file (size and SHA-256). It holds no row values and no filter values.
    /// </summary>
    public static class ExportReportBuilder
    {
        public const string Title = "Data Export Report";

        public static ReportDocument Build(ExportResult result, ReportContext context)
        {
            Guard.NotNull(result, nameof(result));
            Guard.NotNull(context, nameof(context));
            ExportFileOptions options = result.Options ?? new ExportFileOptions();
            var document = new ReportDocument
            {
                Title = Title,
                Subtitle = (result.ServerName ?? "?") + " / " + (result.DatabaseName ?? "?") + (result.IsProduction ? " (PRODUCTION)" : string.Empty)
                           + "  ·  " + result.Tables.Count.ToString(CultureInfo.InvariantCulture) + " table(s)  ·  " + ExportFileOptions.Describe(options.Format),
                GeneratedUtc = context.GeneratedUtc,
                GeneratedBy = context.GeneratedBy,
                Producer = context.Producer,
                TimeZone = context.TimeZone ?? TimeZoneInfo.Local,
                Status = ImportReportBuilder.StatusLabel(result.Status),
                StatusTone = ImportReportBuilder.StatusTone(result.Status),
                FileStem = ReportFormatting.SafeFileStem("Export_" + (result.DatabaseName ?? "Database") + "_"
                                                         + ReportFormatting.ToZone(result.StartedUtc, context.TimeZone ?? TimeZoneInfo.Local).ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                                                         + "_" + result.Id.ToString("N").Substring(0, 8))
            };

            var export = new ReportFieldsSection { Title = "Export" };
            export.Add("Server", result.ServerName);
            export.Add("Database", (result.DatabaseName ?? string.Empty) + (result.IsProduction ? " (PRODUCTION)" : string.Empty), result.IsProduction ? ReportTone.Danger : ReportTone.Neutral);
            export.Add("Format", ExportFileOptions.Describe(options.Format));
            export.Add("Content", ExportFileOptions.Describe(options.Content));
            export.Add("Destination folder", result.DestinationFolder);
            export.Add("Files", options.SingleFile ? "one file for all tables (where the format allows)" : "one file per table");
            export.Add("Existing files", options.OverwriteExisting ? "replaced" : "not replaced");
            if (options.Format == ExportFileFormat.Csv)
            {
                export.Add("Delimiter", options.Delimiter == '\t' ? "tab" : options.Delimiter.ToString());
                export.Add("Encoding", options.EncodingName);
                export.Add("Column headers", options.IncludeHeaders ? "yes" : "no");
                export.Add("NULL written as", string.IsNullOrEmpty(options.NullText) ? "(empty field)" : options.NullText);
                export.Add("Formula protection", options.ProtectFormulas ? "yes" : "no");
            }
            else if (options.Format == ExportFileFormat.Excel)
            {
                export.Add("Column headers", options.IncludeHeaders ? "yes" : "no");
            }
            else if (options.Format == ExportFileFormat.SqlInsert)
            {
                export.Add("Rows per INSERT", options.RowsPerInsert);
                export.Add("Statements per batch", options.StatementsPerBatch);
                export.Add("Identity values", options.KeepIdentityValues ? "kept (SET IDENTITY_INSERT)" : "left out (generated on insert)");
            }

            document.Sections.Add(export);

            var outcome = new ReportFieldsSection { Title = "Result" };
            outcome.Add("Status", ImportReportBuilder.StatusLabel(result.Status), ImportReportBuilder.StatusTone(result.Status));
            outcome.Add("Message", result.Message);
            outcome.Add("Started", result.StartedUtc);
            outcome.Add("Duration", result.Duration);
            outcome.Add("Executed by", result.ExecutedBy);
            outcome.Add("Tables exported", result.Tables.Count(t => t.Status == DataOperationStatus.Succeeded) + " of " + result.Tables.Count);
            outcome.Add("Total rows exported", result.TotalRows);
            outcome.Add("Files written", result.Files.Count);
            outcome.Add("Total size", FormatHelper.FormatBytes(result.Files.Sum(f => f.SizeBytes)));
            if (!string.IsNullOrEmpty(result.HistoryError))
            {
                outcome.Add("History", result.HistoryError, ReportTone.Warning);
            }

            document.Sections.Add(outcome);

            var tables = new ReportTableSection { Title = "Tables", EmptyText = "No tables." };
            tables.Column("Table", ReportColumnKind.Text, 1.4f).Column("Status", ReportColumnKind.Text, 0.9f, true).Column("Rows", ReportColumnKind.Number, 0.7f)
                .Column("Columns", ReportColumnKind.Number, 0.6f).Column("Filter", ReportColumnKind.Text, 1.6f).Column("Duration", ReportColumnKind.Duration, 0.6f)
                .Column("Files", ReportColumnKind.Text, 2f).Column("Message", ReportColumnKind.Text, 2f);
            foreach (ExportTableResult table in result.Tables)
            {
                tables.Rows.Add(new ReportRow(ImportReportBuilder.StatusTone(table.Status), table.Table, ImportReportBuilder.StatusLabel(table.Status), table.Rows, table.ColumnCount,
                    table.FilterDescription ?? "(all rows)", table.Duration, string.Join(", ", table.Files), table.Message));
            }

            document.Sections.Add(tables);
            document.PrimaryTable = tables;

            var files = new ReportTableSection { Title = "Files", EmptyText = "No file was completed." };
            files.Column("File", ReportColumnKind.Text, 2f).Column("Content", ReportColumnKind.Text, 1f).Column("Size", ReportColumnKind.Text, 0.7f)
                .Column("SHA-256", ReportColumnKind.Text, 3f).Column("Tables", ReportColumnKind.Text, 1.6f);
            foreach (ExportFileResult file in result.Files)
            {
                files.Rows.Add(new ReportRow(ReportTone.Neutral, file.FileName, DataExportService.DescribeKind(file.Kind), FormatHelper.FormatBytes(file.SizeBytes), file.Sha256,
                    string.Join(", ", file.Tables)));
            }

            document.Sections.Add(files);

            if (result.Warnings.Count > 0)
            {
                var warnings = new ReportTableSection { Title = "Warnings" };
                warnings.Column("Message", ReportColumnKind.Text, 1f, true);
                foreach (string warning in result.Warnings)
                {
                    warnings.Rows.Add(new ReportRow(ReportTone.Warning, warning));
                }

                document.Sections.Add(warnings);
            }

            var log = new ReportLogSection { Title = "Log" };
            foreach (ExportLogLine line in result.Log)
            {
                log.Lines.Add(new ReportLogLine
                {
                    TimeUtc = line.TimeUtc,
                    Level = line.Level,
                    Source = "Export",
                    Message = line.Message,
                    Tone = line.Level == "Error" ? ReportTone.Danger : line.Level == "Warning" ? ReportTone.Warning : ReportTone.Neutral
                });
            }

            document.Log = log;
            document.CsvContext.Add(new KeyValuePair<string, string>("Server", result.ServerName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Database", result.DatabaseName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Format", ExportFileOptions.Describe(options.Format)));
            document.CsvContext.Add(new KeyValuePair<string, string>("Status", ImportReportBuilder.StatusLabel(result.Status)));
            return document;
        }
    }
}
