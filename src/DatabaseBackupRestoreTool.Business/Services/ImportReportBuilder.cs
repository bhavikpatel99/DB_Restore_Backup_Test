using System;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Reports of the Data Import module. The validation report lists offending values (the user's own file, to fix it);
    /// the import report lists row numbers, columns and messages only, like the history.
    /// </summary>
    public static class ImportReportBuilder
    {
        public const string ValidationTitle = "Data Import Validation Report";
        public const string ResultTitle = "Data Import Report";

        public static ReportDocument BuildValidation(ImportValidationReport report, ReportContext context)
        {
            Guard.NotNull(report, nameof(report));
            Guard.NotNull(context, nameof(context));
            string reason = report.CannotImportReason;
            var document = NewDocument(ValidationTitle, context, report);
            document.Status = reason == null ? (report.WarningCount > 0 || report.InvalidRows > 0 ? "Ready, with warnings" : "Ready to import") : "Cannot import";
            document.StatusTone = reason == null ? (report.WarningCount > 0 || report.InvalidRows > 0 ? ReportTone.Warning : ReportTone.Success) : ReportTone.Danger;
            document.FileStem = ReportFormatting.SafeFileStem("ImportValidation_" + report.DatabaseName + "_" + report.Request.Table.Name + "_"
                                                              + ReportFormatting.ToZone(report.ValidatedUtc, context.TimeZone).ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture));

            document.Sections.Add(TargetSection(report));
            var counts = new ReportFieldsSection { Title = "Validation" };
            counts.Add("Validated", report.ValidatedUtc);
            counts.Add("Rows read", report.RowsRead);
            counts.Add("Valid rows", report.ValidRows, ReportTone.Success);
            counts.Add("Invalid rows", report.InvalidRows, report.InvalidRows > 0 ? ReportTone.Danger : ReportTone.Neutral);
            counts.Add("Duplicate keys in the file", report.DuplicateKeyRows, report.DuplicateKeyRows > 0 ? ReportTone.Danger : ReportTone.Neutral);
            counts.Add("Rows with warnings", report.RowsWithWarnings, report.RowsWithWarnings > 0 ? ReportTone.Warning : ReportTone.Neutral);
            if (report.KeysChecked)
            {
                counts.Add("Keys found in the table", report.KeysMatched);
                counts.Add("Keys not found", report.KeysNotMatched);
            }

            counts.Add("Expected inserts", report.ExpectedInserts);
            counts.Add("Expected updates", report.ExpectedUpdates);
            counts.Add("Expected skips", report.ExpectedSkips);
            if (report.Request.Mode == ImportMode.ReplaceData)
            {
                counts.Add("Rows deleted first", report.ExpectedDeletes, ReportTone.Warning);
            }

            counts.Add("Result", reason ?? "The import can run.", reason == null ? ReportTone.Success : ReportTone.Danger);
            document.Sections.Add(counts);

            AddMessages(document, "Problems that prevent the import", report.BlockingErrors, ReportTone.Danger);
            AddMessages(document, "Warnings", report.Warnings.Concat(report.FileWarnings).ToList(), ReportTone.Warning);
            document.Sections.Add(MappingSection(report));

            var summary = new ReportTableSection { Title = "Issues by column", EmptyText = "No issues." };
            summary.Column("Severity", ReportColumnKind.Text, 0.8f, true).Column("Column", ReportColumnKind.Text, 1.2f).Column("Problem", ReportColumnKind.Text, 3f)
                .Column("Rows", ReportColumnKind.Number, 0.6f).Column("First at", ReportColumnKind.Text, 1f);
            foreach (ImportIssueSummary item in report.IssueSummary)
            {
                summary.Rows.Add(new ReportRow(Tone(item.Severity), item.Severity.ToString(), item.Column ?? "(row)", item.Message, item.Count, item.FirstLocation));
            }

            document.Sections.Add(summary);

            var issues = new ReportTableSection
            {
                Title = "Issues (first " + ImportValidationReport.MaxListedIssues.ToString("N0", CultureInfo.InvariantCulture) + ")",
                EmptyText = "No issues."
            };
            issues.Column("Row", ReportColumnKind.Number, 0.5f).Column("Location", ReportColumnKind.Text, 0.9f).Column("Severity", ReportColumnKind.Text, 0.7f, true)
                .Column("Column", ReportColumnKind.Text, 1f).Column("Problem", ReportColumnKind.Text, 2.6f).Column("Value", ReportColumnKind.Text, 1.3f);
            foreach (ImportIssue issue in report.Issues)
            {
                issues.Rows.Add(new ReportRow(Tone(issue.Severity), issue.RowNumber, issue.Location, issue.Severity.ToString(), issue.Column, issue.Message, issue.Value));
            }

            document.Sections.Add(issues);
            document.PrimaryTable = issues;
            AddCsvContext(document, report);
            return document;
        }

        public static ReportDocument BuildResult(ImportResult result, ReportContext context)
        {
            Guard.NotNull(result, nameof(result));
            Guard.NotNull(context, nameof(context));
            ImportValidationReport plan = result.Plan;
            var document = NewDocument(ResultTitle, context, plan);
            document.Status = StatusLabel(result.Status);
            document.StatusTone = StatusTone(result.Status);
            document.FileStem = ReportFormatting.SafeFileStem("Import_" + (plan == null ? "Database" : plan.DatabaseName + "_" + plan.Request.Table.Name) + "_"
                                                              + ReportFormatting.ToZone(result.StartedUtc, context.TimeZone).ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                                                              + "_" + result.Id.ToString("N").Substring(0, 8));
            if (plan != null)
            {
                document.Sections.Add(TargetSection(plan));
            }

            var outcome = new ReportFieldsSection { Title = "Result" };
            outcome.Add("Status", StatusLabel(result.Status), StatusTone(result.Status));
            outcome.Add("Message", result.Message);
            if (!string.IsNullOrEmpty(result.Hint))
            {
                outcome.Add("Hint", result.Hint, ReportTone.Info);
            }

            outcome.Add("Started", result.StartedUtc);
            outcome.Add("Duration", result.Duration);
            outcome.Add("Executed by", result.ExecutedBy);
            outcome.Add("Rows read", result.RowsRead);
            outcome.Add("Rows sent", result.RowsSent);
            outcome.Add("Inserted", result.Inserted, result.Inserted > 0 ? ReportTone.Success : ReportTone.Neutral);
            outcome.Add("Updated", result.Updated, result.Updated > 0 ? ReportTone.Success : ReportTone.Neutral);
            outcome.Add("Deleted (replace)", result.Deleted, result.Deleted > 0 ? ReportTone.Warning : ReportTone.Neutral);
            outcome.Add("Skipped: key exists", result.SkippedExisting, result.SkippedExisting > 0 ? ReportTone.Warning : ReportTone.Neutral);
            outcome.Add("Skipped: no matching record", result.NotFound, result.NotFound > 0 ? ReportTone.Warning : ReportTone.Neutral);
            outcome.Add("Invalid rows left out", result.Rejected, result.Rejected > 0 ? ReportTone.Warning : ReportTone.Neutral);
            outcome.Add("Batches", result.BatchesCommitted + " of " + result.Batches + " committed");
            if (result.RolledBack)
            {
                outcome.Add("Rollback", result.BatchesCommitted > 0 ? "The failed batch was rolled back." : "Everything was rolled back.", ReportTone.Warning);
            }

            if (result.ErrorNumber.HasValue || !string.IsNullOrEmpty(result.ErrorMessage))
            {
                outcome.Add("Error", (result.ErrorNumber.HasValue ? "SQL error " + result.ErrorNumber.Value.ToString(CultureInfo.InvariantCulture) + ": " : string.Empty)
                                     + result.ErrorMessage, ReportTone.Danger);
            }

            if (result.FailedFirstRow.HasValue)
            {
                outcome.Add("Failed batch", "rows " + result.FailedFirstRow.Value.ToString(CultureInfo.InvariantCulture) + " to " + result.FailedLastRow.GetValueOrDefault().ToString(CultureInfo.InvariantCulture));
            }

            if (result.ConflictRowNumber.HasValue)
            {
                outcome.Add("First existing key", "row " + result.ConflictRowNumber.Value.ToString(CultureInfo.InvariantCulture), ReportTone.Danger);
            }

            if (result.Backup != null)
            {
                outcome.Add("Backup before import", result.Backup.Succeeded ? result.Backup.FilePath + " (" + result.Backup.Verification + ")" : result.Backup.Message,
                    result.Backup.Succeeded ? ReportTone.Success : ReportTone.Danger);
            }

            if (!string.IsNullOrEmpty(result.HistoryError))
            {
                outcome.Add("History", result.HistoryError, ReportTone.Warning);
            }

            document.Sections.Add(outcome);
            if (plan != null && plan.EnginePlan != null)
            {
                document.Sections.Add(MappingSection(plan));
                var issues = new ReportTableSection { Title = "Validation issues (row numbers and messages)", EmptyText = "No issues." };
                issues.Column("Row", ReportColumnKind.Number, 0.5f).Column("Location", ReportColumnKind.Text, 1f).Column("Severity", ReportColumnKind.Text, 0.8f, true)
                    .Column("Column", ReportColumnKind.Text, 1.2f).Column("Problem", ReportColumnKind.Text, 3f);
                foreach (ImportIssue issue in plan.Issues)
                {
                    issues.Rows.Add(new ReportRow(Tone(issue.Severity), issue.RowNumber, issue.Location, issue.Severity.ToString(), issue.Column, issue.Message));
                }

                document.Sections.Add(issues);
                document.PrimaryTable = issues.Rows.Count > 0 ? issues : CsvSummary(result);
                AddCsvContext(document, plan);
            }

            var log = new ReportLogSection { Title = "Log" };
            foreach (ImportLogLine line in result.Log)
            {
                log.Lines.Add(new ReportLogLine
                {
                    TimeUtc = line.TimeUtc,
                    Level = line.Level,
                    Source = "Import",
                    Message = line.Message,
                    Tone = line.Level == "Error" ? ReportTone.Danger : line.Level == "Warning" ? ReportTone.Warning : ReportTone.Neutral
                });
            }

            document.Log = log;
            document.CsvContext.Add(new System.Collections.Generic.KeyValuePair<string, string>("Status", StatusLabel(result.Status)));
            return document;
        }

        /// <summary>One row of counts: the CSV of an import without issues (the other formats show the Result section).</summary>
        private static ReportTableSection CsvSummary(ImportResult result)
        {
            var summary = new ReportTableSection { Title = "Result" };
            summary.Column("Rows read", ReportColumnKind.Number, 1f).Column("Inserted", ReportColumnKind.Number, 1f).Column("Updated", ReportColumnKind.Number, 1f)
                .Column("Deleted", ReportColumnKind.Number, 1f).Column("Skipped (key exists)", ReportColumnKind.Number, 1f).Column("Skipped (no match)", ReportColumnKind.Number, 1f)
                .Column("Invalid rows left out", ReportColumnKind.Number, 1f).Column("Batches committed", ReportColumnKind.Number, 1f).Column("Duration", ReportColumnKind.Duration, 1f)
                .Column("Message", ReportColumnKind.Text, 3f);
            summary.Rows.Add(new ReportRow(StatusTone(result.Status), result.RowsRead, result.Inserted, result.Updated, result.Deleted, result.SkippedExisting, result.NotFound,
                result.Rejected, result.BatchesCommitted, result.Duration, result.Message));
            return summary;
        }

        public static string StatusLabel(DataOperationStatus status)
        {
            switch (status)
            {
                case DataOperationStatus.Succeeded: return "Succeeded";
                case DataOperationStatus.CompletedWithWarnings: return "Completed with warnings";
                case DataOperationStatus.PartiallyCompleted: return "Partially completed";
                case DataOperationStatus.Failed: return "Failed";
                case DataOperationStatus.Cancelled: return "Cancelled";
                case DataOperationStatus.Interrupted: return "Interrupted";
                default: return "Running";
            }
        }

        public static ReportTone StatusTone(DataOperationStatus status)
        {
            switch (status)
            {
                case DataOperationStatus.Succeeded: return ReportTone.Success;
                case DataOperationStatus.CompletedWithWarnings:
                case DataOperationStatus.PartiallyCompleted:
                case DataOperationStatus.Cancelled:
                case DataOperationStatus.Interrupted: return ReportTone.Warning;
                case DataOperationStatus.Failed: return ReportTone.Danger;
                default: return ReportTone.Info;
            }
        }

        private static ReportDocument NewDocument(string title, ReportContext context, ImportValidationReport report)
        {
            return new ReportDocument
            {
                Title = title,
                Subtitle = report == null ? null : (report.ServerName ?? "?") + " / " + (report.DatabaseName ?? "?") + (report.IsProduction ? " (PRODUCTION)" : string.Empty)
                                                   + "  ·  " + report.TableName + "  ·  " + report.FileName,
                GeneratedUtc = context.GeneratedUtc,
                GeneratedBy = context.GeneratedBy,
                Producer = context.Producer,
                TimeZone = context.TimeZone ?? TimeZoneInfo.Local
            };
        }

        private static ReportFieldsSection TargetSection(ImportValidationReport report)
        {
            ImportRequest request = report.Request;
            var section = new ReportFieldsSection { Title = "Import" };
            section.Add("Server", report.ServerName);
            section.Add("Database", report.DatabaseName + (report.IsProduction ? " (PRODUCTION)" : string.Empty), report.IsProduction ? ReportTone.Danger : ReportTone.Neutral);
            section.Add("Table", report.TableName);
            section.Add("Rows in the table (before)", report.TableRowCount.HasValue ? (object)report.TableRowCount.Value : "unknown");
            section.Add("File", report.FileName);
            section.Add("Format", request.File.Format.ToString());
            section.Add("Size", FormatHelper.FormatBytes(report.FileSizeBytes));
            section.Add("SHA-256", report.FileSha256);
            section.Add("Mode", DataImportService.Describe(request.Mode), request.Mode == ImportMode.ReplaceData ? ReportTone.Warning : ReportTone.Neutral);
            section.Add("Transaction", report.EnginePlan == null ? DataImportService.Describe(request.TransactionMode) : DataImportService.Describe(report.EnginePlan.TransactionMode));
            section.Add("Batch size", request.BatchSize);
            section.Add("Invalid rows", request.InvalidRows == ImportInvalidRowHandling.SkipRow ? "left out" : "stop the import");
            if (request.Mode == ImportMode.InsertOnly)
            {
                section.Add("Existing keys", request.ExistingRows == ImportExistingRowHandling.Skip ? "skipped" : "stop the import");
            }

            section.Add("Identity values", request.Identity == ImportIdentityHandling.KeepSourceValues ? "kept from the file" : "generated by SQL Server");
            section.Add("Culture", string.IsNullOrEmpty(request.File.CultureName) ? "invariant (ISO)" : request.File.CultureName);
            return section;
        }

        private static ReportTableSection MappingSection(ImportValidationReport report)
        {
            var mapping = new ReportTableSection { Title = "Column mapping", EmptyText = "No columns are mapped." };
            mapping.Column("Table column", ReportColumnKind.Text, 1.3f).Column("Type", ReportColumnKind.Text, 1f).Column("File column", ReportColumnKind.Text, 1.3f)
                .Column("Key", ReportColumnKind.Text, 0.5f).Column("Empty values", ReportColumnKind.Text, 1.1f);
            foreach (TableColumnInfo column in report.Request.Table.Columns)
            {
                ImportColumnMapping map = report.Request.Mappings.FirstOrDefault(m => string.Equals(m.TargetColumn, column.Name, StringComparison.OrdinalIgnoreCase));
                bool mapped = map != null && map.IsMapped;
                string empty = !mapped ? string.Empty : map.EmptyValues == ImportEmptyValueHandling.Null ? "NULL"
                    : map.EmptyValues == ImportEmptyValueHandling.ColumnDefault ? (report.Request.Mode == ImportMode.UpdateExisting ? "keep current" : "column default") : "error";
                mapping.Rows.Add(new ReportRow(mapped ? ReportTone.Neutral : ReportTone.Muted,
                    column.Name, column.DisplayType, mapped ? map.SourceColumn : (column.CanImport ? "(not imported)" : "(" + column.NotImportableReason + ")"),
                    mapped && map.IsKey ? "yes" : string.Empty, empty));
            }

            return mapping;
        }

        private static void AddMessages(ReportDocument document, string title, System.Collections.Generic.IList<string> messages, ReportTone tone)
        {
            if (messages.Count == 0)
            {
                return;
            }

            var table = new ReportTableSection { Title = title };
            table.Column("Message", ReportColumnKind.Text, 1f, true);
            foreach (string message in messages)
            {
                table.Rows.Add(new ReportRow(tone, message));
            }

            document.Sections.Add(table);
        }

        private static void AddCsvContext(ReportDocument document, ImportValidationReport report)
        {
            document.CsvContext.Add(new System.Collections.Generic.KeyValuePair<string, string>("Server", report.ServerName));
            document.CsvContext.Add(new System.Collections.Generic.KeyValuePair<string, string>("Database", report.DatabaseName));
            document.CsvContext.Add(new System.Collections.Generic.KeyValuePair<string, string>("Table", report.TableName));
            document.CsvContext.Add(new System.Collections.Generic.KeyValuePair<string, string>("File", report.FileName));
        }

        private static ReportTone Tone(ImportIssueSeverity severity)
        {
            return severity == ImportIssueSeverity.Error ? ReportTone.Danger : ReportTone.Warning;
        }
    }
}
