using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public sealed class ReportService : IReportService
    {
        internal const string ProductName = "Database Backup Restore Tool";

        private readonly IExecutionHistoryRepository _executions;
        private readonly ITestRunRepository _testRuns;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IScriptExecutionService _executionService;
        private readonly ITestingService _testingService;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly AppSettings _settings;
        private readonly string _appVersion;

        public ReportService(
            IExecutionHistoryRepository executions,
            ITestRunRepository testRuns,
            IAppDatabaseConnectionFactory appDatabase,
            IScriptExecutionService executionService,
            ITestingService testingService,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger,
            AppSettings settings,
            AppRuntimeInfo runtime = null)
        {
            _executions = Guard.NotNull(executions, nameof(executions));
            _testRuns = Guard.NotNull(testRuns, nameof(testRuns));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _executionService = Guard.NotNull(executionService, nameof(executionService));
            _testingService = Guard.NotNull(testingService, nameof(testingService));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<ReportService>();
            _settings = Guard.NotNull(settings, nameof(settings));
            _appVersion = runtime == null ? null : runtime.Version;
        }

        /// <summary>Zone of the dates in queries and reports (tests set a fixed zone).</summary>
        internal TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;

        public bool HistoryAvailable => _appDatabase.IsConfigured;

        public string ReportsFolder => _settings.ReportsFolder;

        // ------------------------------------------------------------------ history

        public async Task<OperationResult<HistoryFilterValues>> GetFilterValuesAsync(CancellationToken cancellationToken)
        {
            var servers = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var databases = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (HistoryEntry entry in UnsavedEntries())
            {
                Add(servers, entry.ServerName);
                Add(databases, entry.DatabaseName);
            }

            if (HistoryAvailable)
            {
                try
                {
                    HistoryFilterValues stored = await _executions.GetFilterValuesAsync(cancellationToken).ConfigureAwait(false);
                    foreach (string server in stored.Servers)
                    {
                        Add(servers, server);
                    }

                    foreach (string database in stored.Databases)
                    {
                        Add(databases, database);
                    }
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _logger.Warning(ex, "Reading the history filter values failed");
                    return OperationResult<HistoryFilterValues>.Failure(HistoryProblem(ex), ex.Message);
                }
            }

            return OperationResult<HistoryFilterValues>.Success(new HistoryFilterValues { Servers = servers.ToList(), Databases = databases.ToList() });
        }

        public async Task<OperationResult<HistorySearchResult>> SearchAsync(HistoryQuery query, CancellationToken cancellationToken)
        {
            Guard.NotNull(query, nameof(query));
            string problem = Validate(query);
            if (problem != null)
            {
                return OperationResult<HistorySearchResult>.Failure(problem);
            }

            HistorySearchCriteria criteria = ToCriteria(query);
            var result = new HistorySearchResult { HistoryAvailable = HistoryAvailable };
            var entries = new List<HistoryEntry>(UnsavedEntries().Where(e => e.Kind == query.Kind && Matches(e, criteria)));
            if (HistoryAvailable)
            {
                try
                {
                    IEnumerable<HistoryEntry> stored = query.Kind == HistoryKind.Execution
                        ? (await _executions.SearchSessionsAsync(criteria, cancellationToken).ConfigureAwait(false)).Select(ReportBuilder.ToEntry)
                        : (await _testRuns.SearchAsync(criteria, cancellationToken).ConfigureAwait(false)).Select(ReportBuilder.ToEntry);
                    List<HistoryEntry> storedList = stored.ToList();
                    result.Truncated = storedList.Count >= criteria.Top;
                    entries.AddRange(storedList.Where(s => entries.All(e => e.Id != s.Id)));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _logger.Warning(ex, "Searching the {Kind} history failed", query.Kind);
                    return OperationResult<HistorySearchResult>.Failure(HistoryProblem(ex), ex.Message);
                }
            }
            else
            {
                result.Notice = "The application database is not configured, so only the runs of this session are listed. "
                                + "Configure it in Settings to keep and search the history.";
            }

            result.Entries = entries.OrderByDescending(e => e.StartedUtc).ToList();
            return OperationResult<HistorySearchResult>.Success(result);
        }

        public async Task<OperationResult<ExecutionReport>> GetReportAsync(HistoryKind kind, Guid id, CancellationToken cancellationToken)
        {
            ExecutionReport inMemory = FromSession(kind, id, !HistoryAvailable);
            if (inMemory != null)
            {
                return OperationResult<ExecutionReport>.Success(inMemory);
            }

            if (!HistoryAvailable)
            {
                return OperationResult<ExecutionReport>.Failure("The application database is not configured; only reports of this session's runs are available.");
            }

            try
            {
                if (kind == HistoryKind.Execution)
                {
                    ExecutionSessionDetail detail = await _executions.GetSessionAsync(id, cancellationToken).ConfigureAwait(false);
                    if (detail != null)
                    {
                        return OperationResult<ExecutionReport>.Success(new ExecutionReport
                        {
                            Entry = ReportBuilder.ToEntry(detail.Session),
                            Document = ReportBuilder.BuildExecution(detail, Context()),
                            FromHistory = true
                        });
                    }
                }
                else
                {
                    TestRunDetail detail = await _testRuns.GetAsync(id, cancellationToken).ConfigureAwait(false);
                    if (detail != null)
                    {
                        return OperationResult<ExecutionReport>.Success(new ExecutionReport
                        {
                            Entry = ReportBuilder.ToEntry(detail.Run),
                            Document = ReportBuilder.BuildTestRun(detail, Context()),
                            FromHistory = true
                        });
                    }
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Reading the report of {Kind} {Id} failed", kind, id);
                return OperationResult<ExecutionReport>.Failure(HistoryProblem(ex), ex.Message);
            }

            // Saved partly (for example the session started but its results were not saved): use this session's copy.
            inMemory = FromSession(kind, id, true);
            return inMemory != null
                ? OperationResult<ExecutionReport>.Success(inMemory)
                : OperationResult<ExecutionReport>.Failure((kind == HistoryKind.Execution ? "Execution session " : "Test run ") + id.ToString("D") + " was not found in the history.");
        }

        public async Task<OperationResult<ExecutionReport>> GetLatestAsync(HistoryKind? kind, CancellationToken cancellationToken)
        {
            HistoryEntry latest = SessionEntries().Where(e => !kind.HasValue || e.Kind == kind.Value).OrderByDescending(e => e.CompletedUtc ?? e.StartedUtc).FirstOrDefault();
            if (latest != null)
            {
                ExecutionReport report = FromSession(latest.Kind, latest.Id, true);
                if (report != null)
                {
                    return OperationResult<ExecutionReport>.Success(report);
                }
            }

            if (!HistoryAvailable)
            {
                return OperationResult<ExecutionReport>.Failure("No scripts have been executed or tested in this session, and the application database is not configured.");
            }

            try
            {
                var criteria = new HistorySearchCriteria { Top = 1 };
                HistoryEntry newest = null;
                if (kind != HistoryKind.TestRun)
                {
                    newest = (await _executions.SearchSessionsAsync(criteria, cancellationToken).ConfigureAwait(false)).Select(ReportBuilder.ToEntry).FirstOrDefault();
                }

                if (kind != HistoryKind.Execution)
                {
                    HistoryEntry test = (await _testRuns.SearchAsync(criteria, cancellationToken).ConfigureAwait(false)).Select(ReportBuilder.ToEntry).FirstOrDefault();
                    if (test != null && (newest == null || test.StartedUtc > newest.StartedUtc))
                    {
                        newest = test;
                    }
                }

                if (newest == null)
                {
                    return OperationResult<ExecutionReport>.Failure("There are no executions or test runs in the history yet.");
                }

                return await GetReportAsync(newest.Kind, newest.Id, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Reading the latest report failed");
                return OperationResult<ExecutionReport>.Failure(HistoryProblem(ex), ex.Message);
            }
        }

        // ------------------------------------------------------------------ export

        public string DefaultExportPath(ExecutionReport report, ReportFormat format)
        {
            Guard.NotNull(report, nameof(report));
            string stem = ReportFormatting.SafeFileStem(report.Document.FileStem) + (format == ReportFormat.LogText ? "_Log" : string.Empty);
            string folder = string.IsNullOrWhiteSpace(_settings.ReportsFolder) ? Path.GetTempPath() : _settings.ReportsFolder;
            return Path.Combine(folder, stem + ReportFormatting.Extension(format));
        }

        public async Task<OperationResult<string>> ExportAsync(ExecutionReport report, ReportFormat format, string filePath, CancellationToken cancellationToken)
        {
            Guard.NotNull(report, nameof(report));
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return OperationResult<string>.Failure("Choose a file to export to.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ExportReports, Path.GetFileName(filePath), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<string>.Failure(refusal);
            }

            string path;
            try
            {
                path = Path.GetFullPath(filePath);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return OperationResult<string>.Failure("The file name is not valid: " + ex.Message);
            }

            string details = string.Format(CultureInfo.InvariantCulture, "Kind={0}; Id={1}; Format={2}; File={3}", report.Entry.Kind, report.Entry.Id, format, Path.GetFileName(path));
            try
            {
                // The whole file is produced in memory first, so a failure never leaves a half-written report behind.
                byte[] content = await Task.Run(() => Render(report.Document, format), cancellationToken).ConfigureAwait(false);
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    await stream.WriteAsync(content, 0, content.Length, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                _logger.Warning(ex, "Exporting the report to {File} failed", Path.GetFileName(path));
                await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Failure, details).ConfigureAwait(false);
                string hint = ex is IOException && !(ex is FileNotFoundException) && !(ex is DirectoryNotFoundException)
                    ? " If the file is open in another program (for example Excel), close it and try again."
                    : string.Empty;
                return OperationResult<string>.Failure("The report could not be written to " + path + ": " + ex.Message + hint);
            }

            _logger.Information("Report of {Kind} {Id} exported as {Format} to {File}", report.Entry.Kind, report.Entry.Id, format, Path.GetFileName(path));
            await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Success, details).ConfigureAwait(false);
            _session.Update(s => s.ReportViewed = true);
            return OperationResult<string>.Success(path, (format == ReportFormat.LogText ? "Log exported to " : "Report exported to ") + path + ".");
        }

        public async Task MarkViewedAsync(ExecutionReport report)
        {
            Guard.NotNull(report, nameof(report));
            _session.Update(s => s.ReportViewed = true);
            await _audit.RecordAsync(AuditCategories.Report, "View", AuditOutcomes.Info,
                string.Format(CultureInfo.InvariantCulture, "Kind={0}; Id={1}; Status={2}", report.Entry.Kind, report.Entry.Id, report.Entry.OverallStatus)).ConfigureAwait(false);
        }

        /// <summary>The report in a format, as bytes.</summary>
        public static byte[] Render(ReportDocument document, ReportFormat format)
        {
            using (var stream = new MemoryStream())
            {
                switch (format)
                {
                    case ReportFormat.Pdf:
                        new PdfReportWriter().Write(document, stream);
                        break;
                    case ReportFormat.Excel:
                        new XlsxReportWriter().Write(document, stream);
                        break;
                    case ReportFormat.Csv:
                        new CsvReportWriter().Write(document, stream);
                        break;
                    case ReportFormat.Text:
                        new TextReportWriter().Write(document, stream);
                        break;
                    case ReportFormat.LogText:
                        new TextReportWriter(true).Write(document, stream);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(format));
                }

                return stream.ToArray();
            }
        }

        // ------------------------------------------------------------------ this session's runs

        private IEnumerable<HistoryEntry> SessionEntries()
        {
            ExecutionSessionResult execution = _executionService.LastResult;
            if (execution != null && execution.Started)
            {
                HistoryEntry entry = ReportBuilder.ToEntry(ReportBuilder.ToDetail(execution).Session);
                entry.NotSaved = !execution.HistorySaved;
                yield return entry;
            }

            TestRunResult test = _testingService.LastResult;
            if (test != null)
            {
                HistoryEntry entry = ReportBuilder.ToEntry(ReportBuilder.ToDetail(test).Run);
                entry.NotSaved = !test.HistorySaved;
                yield return entry;
            }
        }

        private IEnumerable<HistoryEntry> UnsavedEntries()
        {
            return SessionEntries().Where(e => e.NotSaved);
        }

        /// <summary>The report of this session's last run with the id, or null. <paramref name="evenIfSaved"/> also uses saved runs.</summary>
        private ExecutionReport FromSession(HistoryKind kind, Guid id, bool evenIfSaved)
        {
            if (kind == HistoryKind.Execution)
            {
                ExecutionSessionResult execution = _executionService.LastResult;
                if (execution != null && execution.Started && execution.ExecutionSessionId == id && (evenIfSaved || !execution.HistorySaved))
                {
                    ExecutionSessionDetail detail = ReportBuilder.ToDetail(execution);
                    HistoryEntry entry = ReportBuilder.ToEntry(detail.Session);
                    entry.NotSaved = !execution.HistorySaved;
                    return new ExecutionReport { Entry = entry, Document = ReportBuilder.BuildExecution(detail, Context()) };
                }
            }
            else
            {
                TestRunResult test = _testingService.LastResult;
                if (test != null && test.TestRunId == id && (evenIfSaved || !test.HistorySaved))
                {
                    TestRunDetail detail = ReportBuilder.ToDetail(test);
                    HistoryEntry entry = ReportBuilder.ToEntry(detail.Run);
                    entry.NotSaved = !test.HistorySaved;
                    return new ExecutionReport { Entry = entry, Document = ReportBuilder.BuildTestRun(detail, Context()) };
                }
            }

            return null;
        }

        // ------------------------------------------------------------------ helpers

        private ReportContext Context()
        {
            return new ReportContext
            {
                GeneratedUtc = _clock.UtcNow,
                GeneratedBy = _currentUser.UserName,
                Producer = ProductName + (string.IsNullOrEmpty(_appVersion) ? string.Empty : " " + _appVersion),
                TimeZone = TimeZone
            };
        }

        internal static string Validate(HistoryQuery query)
        {
            if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate.Value.Date > query.ToDate.Value.Date)
            {
                return "The 'from' date is after the 'to' date.";
            }

            if (query.Text != null && query.Text.Trim().Length > 200)
            {
                return "The search text is too long (at most 200 characters).";
            }

            return null;
        }

        /// <summary>Local dates become a UTC range: from the start of the first day to the start of the day after the last.</summary>
        internal HistorySearchCriteria ToCriteria(HistoryQuery query)
        {
            return new HistorySearchCriteria
            {
                ServerName = Blank(query.ServerName),
                DatabaseName = Blank(query.DatabaseName),
                OverallStatus = query.Status,
                FromUtc = query.FromDate.HasValue ? StartOfDayUtc(query.FromDate.Value) : (DateTime?)null,
                ToUtc = query.ToDate.HasValue ? StartOfDayUtc(query.ToDate.Value.AddDays(1)) : (DateTime?)null,
                Text = Blank(query.Text),
                Top = Math.Max(1, Math.Min(HistorySearchCriteria.MaxTop, query.Top <= 0 ? HistorySearchCriteria.DefaultTop : query.Top))
            };
        }

        private DateTime StartOfDayUtc(DateTime localDate)
        {
            DateTime start = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified);
            if (TimeZone.IsInvalidTime(start))
            {
                start = start.AddHours(1);
            }

            return TimeZoneInfo.ConvertTimeToUtc(start, TimeZone);
        }

        /// <summary>The same filters as the stored procedures, for runs that exist only in this session.</summary>
        internal static bool Matches(HistoryEntry entry, HistorySearchCriteria criteria)
        {
            if (criteria.ServerName != null && !string.Equals(entry.ServerName, criteria.ServerName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (criteria.DatabaseName != null && !string.Equals(entry.DatabaseName, criteria.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if ((criteria.OverallStatus.HasValue && entry.OverallStatus != criteria.OverallStatus.Value)
                || (criteria.FromUtc.HasValue && entry.StartedUtc < criteria.FromUtc.Value)
                || (criteria.ToUtc.HasValue && entry.StartedUtc >= criteria.ToUtc.Value))
            {
                return false;
            }

            if (criteria.Text == null)
            {
                return true;
            }

            string text = criteria.Text.Trim();
            return new[] { entry.RepositoryFullName, entry.BranchName, entry.CommitSha, entry.ExecutedBy, entry.Message, entry.Id.ToString("D") }
                .Any(v => v != null && v.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string HistoryProblem(Exception ex)
        {
            string message = ex.Message ?? string.Empty;
            if (message.IndexOf("usp_ExecutionSession_Search", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("usp_TestRun_Search", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("usp_History_GetFilterValues", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The application database is not up to date (schema version 8 is required). Run 008_Phase9_Reporting.sql, then try again.";
            }

            int newLine = message.IndexOfAny(new[] { '\r', '\n' });
            return "The history could not be read from the application database: " + (newLine > 0 ? message.Substring(0, newLine) : message);
        }

        private static string Blank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static void Add(ISet<string> set, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                set.Add(value);
            }
        }
    }
}
