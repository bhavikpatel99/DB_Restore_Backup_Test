using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.SqlText;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Preferences;
using DatabaseBackupRestoreTool.Data.QueryHistory;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The Custom SQL Query Editor. Rules:
    /// <list type="bullet">
    /// <item>Queries run only on the server of the active connection (its connection string from the connection manager),
    /// in the database of the tab: the connected database, unless the user explicitly picks another one or confirms a
    /// USE. When the active connection changes, tabs follow it (a tab with an open transaction must first commit or roll
    /// back).</item>
    /// <item>Each tab has its own non-pooled connection, kept open between executions so transactions work as in SSMS.</item>
    /// <item>Everything is checked before anything runs (<see cref="PlanAsync"/>): the parser classifies every statement;
    /// UPDATE or DELETE without WHERE, every DROP, TRUNCATE and other destructive statements, USE, text that cannot be
    /// parsed and a selection with several statements that change something need confirmation; SQLCMD commands and
    /// invalid GO lines are refused.</item>
    /// <item>Read-only mode allows only statements that read (see <see cref="SqlQueryAnalyzer"/>) and also runs them in a
    /// transaction that is always rolled back. System databases and the tool's own database are always read-only;
    /// production databases start read-only.</item>
    /// <item>The RunQueries permission (Developer); on production databases the DBA role for any query, and the script
    /// execution policy for queries that can change something (with the verified backup the policy may require).</item>
    /// <item>The history (dbo.DataOperation, type Query), the audit log and the application log get metadata only: the
    /// SHA-256 of the text, statement kinds, object names, counts, durations and redacted error messages - never the SQL
    /// text or values. The SQL text is kept only in the user's local history, with secrets masked, encrypted with DPAPI.</item>
    /// </list>
    /// </summary>
    public sealed class QueryEditorService : IQueryEditorService
    {
        internal const string OperationType = "Query";
        private const string NotConnected = "No database connection is active. Connect to the server in Database Connections first.";

        private readonly IActiveConnectionContext _activeConnection;
        private readonly ISqlQueryAnalyzer _analyzer;
        private readonly ISqlQuerySessionFactory _sessions;
        private readonly ISqlCatalogReader _catalogReader;
        private readonly ISqlBackupOperations _serverOperations;
        private readonly ILocalQueryHistoryStore _localHistory;
        private readonly IUserPreferencesStore _preferences;
        private readonly IDataOperationRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IProductionDetector _productionDetector;
        private readonly IAuthorizationService _authorization;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly IBackupService _backup;
        private readonly string _appVersion;
        private readonly DateTime? _instanceStartedUtc;
        private readonly object _sync = new object();
        private readonly List<QueryTab> _tabs = new List<QueryTab>();
        private readonly Dictionary<string, SqlCompletionCatalog> _catalogs = new Dictionary<string, SqlCompletionCatalog>(StringComparer.OrdinalIgnoreCase);
        private int _nextTabNumber = 1;

        public QueryEditorService(
            IActiveConnectionContext activeConnection,
            ISqlQueryAnalyzer analyzer,
            ISqlQuerySessionFactory sessions,
            ISqlCatalogReader catalogReader,
            ISqlBackupOperations serverOperations,
            ILocalQueryHistoryStore localHistory,
            IUserPreferencesStore preferences,
            IDataOperationRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IProductionDetector productionDetector,
            IAuthorizationService authorization,
            IAuditService audit,
            ICurrentUserService currentUser,
            IClock clock,
            IAppLogger logger,
            AppRuntimeInfo runtime = null,
            IBackupService backup = null)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _analyzer = Guard.NotNull(analyzer, nameof(analyzer));
            _sessions = Guard.NotNull(sessions, nameof(sessions));
            _catalogReader = Guard.NotNull(catalogReader, nameof(catalogReader));
            _serverOperations = Guard.NotNull(serverOperations, nameof(serverOperations));
            _localHistory = Guard.NotNull(localHistory, nameof(localHistory));
            _preferences = Guard.NotNull(preferences, nameof(preferences));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<QueryEditorService>();
            _appVersion = runtime == null ? null : runtime.Version;
            _instanceStartedUtc = runtime == null ? (DateTime?)null : runtime.StartedUtc;
            _backup = backup;
            _activeConnection.Changed += ActiveConnection_Changed;
        }

        public event EventHandler TabsChanged;

        public IReadOnlyList<QueryTab> Tabs
        {
            get
            {
                lock (_sync)
                {
                    return _tabs.ToArray();
                }
            }
        }

        // ------------------------------------------------------------------ settings and target

        public QueryEditorSettings LoadSettings()
        {
            UserPreferences preferences = _preferences.Load();
            return new QueryEditorSettings
            {
                TimeoutSeconds = ClampTimeout(preferences.QueryTimeoutSeconds),
                MaxRows = ClampMaxRows(preferences.QueryMaxRows),
                ReadOnly = preferences.QueryReadOnly
            };
        }

        public void SaveSettings(QueryEditorSettings settings)
        {
            Guard.NotNull(settings, nameof(settings));
            try
            {
                UserPreferences preferences = _preferences.Load();
                preferences.QueryTimeoutSeconds = ClampTimeout(settings.TimeoutSeconds);
                preferences.QueryMaxRows = ClampMaxRows(settings.MaxRows);
                preferences.QueryReadOnly = settings.ReadOnly;
                _preferences.Save(preferences);
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                _logger.Warning(ex, "Saving the query editor settings failed");
            }
        }

        public async Task<OperationResult<QueryEditorTarget>> LoadTargetAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<QueryEditorTarget>.Failure(NotConnected);
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                IReadOnlyList<BackupDatabaseItem> databases = await _serverOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                return OperationResult<QueryEditorTarget>.Success(new QueryEditorTarget
                {
                    ServerName = ServerNameOf(connection),
                    ProfileName = connection.ProfileName,
                    ConnectedDatabase = connection.DatabaseName,
                    Databases = databases
                        .Select(d => new QueryDatabaseItem
                        {
                            Name = d.Name,
                            State = d.State,
                            IsProduction = IsProduction(connection, d.Name),
                            ForcedReadOnlyReason = ForcedReadOnlyReason(d.Name)
                        })
                        .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray()
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the databases for the query editor failed");
                return OperationResult<QueryEditorTarget>.Failure("The databases could not be listed: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ tabs

        public QueryTab CreateTab()
        {
            ActiveConnection connection = _activeConnection.Current;
            QueryTab tab;
            lock (_sync)
            {
                tab = new QueryTab(_nextTabNumber++);
                _tabs.Add(tab);
            }

            Attach(tab, connection, connection == null ? null : connection.DatabaseName);
            return tab;
        }

        public async Task<OperationResult> ChangeDatabaseAsync(QueryTab tab, string databaseName, CancellationToken cancellationToken)
        {
            Guard.NotNull(tab, nameof(tab));
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                return OperationResult.Failure("Select a database.");
            }

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult.Failure(NotConnected);
            }

            if (tab.IsExecuting)
            {
                return OperationResult.Failure("A query is running in this tab. Wait for it to finish or cancel it first.");
            }

            if (tab.HasOpenTransaction)
            {
                return OperationResult.Failure("This tab has an open transaction. Commit or roll it back before switching to another database.");
            }

            if (string.Equals(tab.DatabaseName, databaseName, StringComparison.Ordinal) && !tab.ConnectionChangePending)
            {
                return OperationResult.Success();
            }

            if (tab.Session != null && tab.Session.IsOpen && ReferenceEquals(tab.Connection, connection))
            {
                try
                {
                    await tab.Session.ChangeDatabaseAsync(databaseName, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    return OperationResult.Failure("The tab could not switch to " + databaseName + ": " + DataValueRedactor.Redact(FirstLine(ex.Message)));
                }
            }

            Attach(tab, connection, databaseName);
            _logger.Information("Query tab {Tab} switched to database {Database}", tab.Number, databaseName);
            OnTabsChanged();
            return OperationResult.Success();
        }

        public async Task CloseTabAsync(QueryTab tab)
        {
            Guard.NotNull(tab, nameof(tab));
            lock (_sync)
            {
                _tabs.Remove(tab);
            }

            ISqlQuerySession session = tab.Session;
            tab.Session = null;
            if (session != null)
            {
                if (tab.HasOpenTransaction)
                {
                    bool rolledBack = await session.RollbackAsync().ConfigureAwait(false);
                    _logger.Information("Query tab {Tab} closed with an open transaction: {Outcome}", tab.Number, rolledBack ? "rolled back" : "connection closed");
                    await _audit.RecordAsync(AuditCategories.Query, "RollbackTransaction", AuditOutcomes.Info,
                        "Tab closed with an open transaction; Server=" + tab.ServerName + "; Database=" + tab.DatabaseName).ConfigureAwait(false);
                }

                session.Dispose();
            }

            tab.TransactionCount = 0;
        }

        // ------------------------------------------------------------------ plan

        public async Task<QueryExecutionPlan> PlanAsync(QueryTab tab, QueryExecutionRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(tab, nameof(tab));
            Guard.NotNull(request, nameof(request));
            var plan = new QueryExecutionPlan
            {
                Tab = tab,
                Scope = request.Scope,
                TimeoutSeconds = ClampTimeout(request.TimeoutSeconds),
                MaxRows = ClampMaxRows(request.MaxRows),
                FileName = FileNameOnly(request.FileName),
                ServerName = tab.ServerName,
                DatabaseName = tab.DatabaseName,
                IsProduction = tab.IsProduction,
                ForcedReadOnlyReason = tab.ForcedReadOnlyReason
            };
            tab.LastPlanId = plan.Id;

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                plan.BlockingErrors.Add(NotConnected);
                return plan;
            }

            if (tab.ConnectionChangePending)
            {
                plan.BlockingErrors.Add("The active connection changed while this tab had an open transaction. Commit or roll back the transaction first; "
                                        + "the tab then runs queries against the new connection.");
                return plan;
            }

            if (!ReferenceEquals(tab.Connection, connection))
            {
                Attach(tab, connection, connection.DatabaseName);
                plan.ServerName = tab.ServerName;
                plan.DatabaseName = tab.DatabaseName;
                plan.IsProduction = tab.IsProduction;
                plan.ForcedReadOnlyReason = tab.ForcedReadOnlyReason;
            }

            if (tab.IsExecuting)
            {
                plan.BlockingErrors.Add("A query is already running in this tab.");
                return plan;
            }

            if (string.IsNullOrEmpty(plan.DatabaseName))
            {
                plan.BlockingErrors.Add("The tab has no database. Select one in the database list.");
                return plan;
            }

            if (!SelectText(request, plan))
            {
                return plan;
            }

            plan.ReadOnly = request.ReadOnly || plan.ForcedReadOnlyReason != null;
            plan.TextSha256 = Sha256(plan.ExecutedText);
            plan.Analysis = _analyzer.Analyze(plan.ExecutedText, plan.FirstLine, tab.ServerMajorVersion ?? MajorVersion(connection));
            SqlQueryAnalysis analysis = plan.Analysis;

            foreach (QueryWarning error in analysis.Errors)
            {
                plan.BlockingErrors.Add(error.ToString());
            }

            if (plan.ReadOnly)
            {
                if (tab.HasOpenTransaction)
                {
                    plan.BlockingErrors.Add("Read-only mode cannot be used while this tab has an open transaction (read-only queries run in a transaction "
                                            + "that is rolled back, which would also roll back yours). Commit or roll back first.");
                }

                foreach (QueryWarning violation in analysis.ReadOnlyViolations)
                {
                    plan.BlockingErrors.Add(violation + (plan.ForcedReadOnlyReason != null
                        ? " " + plan.ForcedReadOnlyReason
                        : " Turn off read-only mode to run it."));
                }
            }

            // USE: every database it names must be one the user may change and is authorized for.
            foreach (string database in analysis.UseDatabases)
            {
                string forced = ForcedReadOnlyReason(database);
                if (database.StartsWith("(", StringComparison.Ordinal))
                {
                    plan.BlockingErrors.Add("USE " + database + " names its database with an expression; the query editor needs the database name. "
                                            + "Select the database in the database list instead.");
                }
                else if (forced != null)
                {
                    plan.BlockingErrors.Add("USE " + database + ": " + forced + " Select it in the database list to run read-only queries there.");
                }
                else if (!plan.ReadOnly)
                {
                    string refusal = await AuthorizeAsync(connection, database, analysis.CanModify, cancellationToken).ConfigureAwait(false);
                    if (refusal != null)
                    {
                        plan.BlockingErrors.Add("USE " + database + ": " + refusal);
                    }
                }
            }

            string authorization = await AuthorizeAsync(connection, plan.DatabaseName, analysis.CanModify && !plan.ReadOnly, cancellationToken).ConfigureAwait(false);
            if (authorization != null)
            {
                plan.BlockingErrors.Insert(0, authorization);
            }

            foreach (QueryWarning warning in analysis.Warnings)
            {
                plan.Confirmations.Add(warning);
            }

            bool selection = request.Scope == QueryExecutionScope.Selection || (request.Scope == QueryExecutionScope.Default && request.SelectionLength > 0);
            if (selection && analysis.Statements.Count > 1 && analysis.CanModify && !plan.ReadOnly)
            {
                plan.Confirmations.Insert(0, new QueryWarning
                {
                    Kind = QueryWarningKind.MultipleStatements,
                    Line = plan.FirstLine,
                    Message = "The selection contains " + analysis.Statements.Count + " statements (" + DescribeKinds(analysis.Statements)
                              + "), and some of them can change data or objects. All of them will run."
                });
            }

            bool changes = analysis.CanModify && !plan.ReadOnly;
            if (plan.IsProduction && changes)
            {
                plan.ConfirmationText = plan.DatabaseName;
                plan.BackupRequired = _authorization.Policy.RequireBackupBeforeProductionExecution;
                if (plan.BackupRequired)
                {
                    await PrepareBackupAsync(plan, connection, cancellationToken).ConfigureAwait(false);
                }
            }

            return plan;
        }

        private bool SelectText(QueryExecutionRequest request, QueryExecutionPlan plan)
        {
            string text = request.Text ?? string.Empty;
            int start = Math.Max(0, Math.Min(request.SelectionStart, text.Length));
            int length = Math.Max(0, Math.Min(request.SelectionLength, text.Length - start));
            switch (request.Scope)
            {
                case QueryExecutionScope.Selection:
                    if (length == 0)
                    {
                        plan.BlockingErrors.Add("Nothing is selected. Select the query to run, or use Execute Current Batch or Execute All.");
                        return false;
                    }

                    break;
                case QueryExecutionScope.CurrentBatch:
                {
                    SqlTextRange batch = SqlEditing.CurrentBatch(text, request.CaretPosition);
                    start = batch.Start;
                    length = batch.Length;
                    break;
                }

                case QueryExecutionScope.All:
                    start = 0;
                    length = text.Length;
                    break;
                default:
                    if (length == 0)
                    {
                        start = 0;
                        length = text.Length;
                    }

                    break;
            }

            plan.StartOffset = start;
            plan.ExecutedText = text.Substring(start, length);
            plan.FirstLine = SqlEditing.LineOf(text, start) + 1;
            if (plan.ExecutedText.Trim().Length == 0)
            {
                plan.BlockingErrors.Add(request.Scope == QueryExecutionScope.CurrentBatch ? "The batch at the cursor is empty." : "There is no query to run.");
                return false;
            }

            return true;
        }

        private async Task PrepareBackupAsync(QueryExecutionPlan plan, ActiveConnection connection, CancellationToken cancellationToken)
        {
            string unavailable = null;
            if (_backup == null)
            {
                unavailable = "backups are not available in this configuration";
            }
            else if (connection.ServerInfo != null && !connection.ServerInfo.CanBackupDatabase
                     && string.Equals(connection.DatabaseName, plan.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                unavailable = "the login has no BACKUP DATABASE permission on " + plan.DatabaseName;
            }
            else
            {
                try
                {
                    plan.BackupFolder = await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Reading the backup folder failed");
                }

                if (string.IsNullOrEmpty(plan.BackupFolder))
                {
                    unavailable = "no backup folder is known for this server; set one on the Database Backup page";
                }
            }

            if (unavailable != null)
            {
                plan.BlockingErrors.Add("The security policy requires a backup before changing a production database, but no backup is possible: " + unavailable + ".");
            }
        }

        // ------------------------------------------------------------------ execute

        public async Task<QueryExecutionResult> ExecuteAsync(QueryExecutionPlan plan, bool confirmed, IProgress<QueryExecutionProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            QueryTab tab = plan.Tab;
            var result = new QueryExecutionResult
            {
                Id = Guid.NewGuid(),
                ServerName = plan.ServerName,
                DatabaseName = plan.DatabaseName,
                ReadOnly = plan.ReadOnly,
                TimeoutSeconds = plan.TimeoutSeconds,
                StartedUtc = _clock.UtcNow,
                BatchCount = plan.Analysis == null ? 0 : plan.Analysis.Batches.Count,
                TransactionCount = tab == null ? 0 : tab.TransactionCount
            };

            string refusal = await CheckBeforeRunAsync(plan, confirmed, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                result.Status = QueryExecutionStatus.Refused;
                result.Message = refusal;
                return result;
            }

            tab.IsExecuting = true;
            DataOperationRecord record = NewRecord(plan, result);
            bool historyStarted = false;
            try
            {
                if (plan.BackupRequired && !await RunBackupAsync(plan, result, progress, cancellationToken).ConfigureAwait(false))
                {
                    result.Status = cancellationToken.IsCancellationRequested ? QueryExecutionStatus.Cancelled : QueryExecutionStatus.Refused;
                    result.Message = "Nothing was run: the backup the security policy requires did not complete.";
                    return result;
                }

                string sessionProblem = await EnsureSessionAsync(tab, result, cancellationToken).ConfigureAwait(false);
                if (sessionProblem != null)
                {
                    result.Status = QueryExecutionStatus.Failed;
                    result.Message = sessionProblem;
                    return result;
                }

                historyStarted = await StartHistoryAsync(record, result, cancellationToken).ConfigureAwait(false);
                await _audit.RecordAsync(AuditCategories.Query, "RunQuery", AuditOutcomes.Info, "Started; " + AuditDetails(plan)).ConfigureAwait(false);
                await RunBatchesAsync(plan, result, progress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                _logger.Error("Query {QueryId} failed unexpectedly: {ErrorType}: {Error}", result.Id, ex.GetType().Name, DataValueRedactor.Redact(FirstLine(ex.Message)));
                result.Status = QueryExecutionStatus.Failed;
                result.Message = "The query failed unexpectedly: " + DataValueRedactor.Redact(FirstLine(ex.Message));
                AddToolMessage(result, result.Message);
            }
            finally
            {
                await AfterRunAsync(tab, result).ConfigureAwait(false);
                tab.IsExecuting = false;
            }

            await FinishAsync(plan, result, record, historyStarted).ConfigureAwait(false);
            return result;
        }

        private async Task<string> CheckBeforeRunAsync(QueryExecutionPlan plan, bool confirmed, CancellationToken cancellationToken)
        {
            QueryTab tab = plan.Tab;
            if (tab == null || plan.Analysis == null)
            {
                return "The query was not checked. Run it again.";
            }

            if (!plan.CanExecute)
            {
                return string.Join(Environment.NewLine, plan.BlockingErrors);
            }

            if (tab.LastPlanId != plan.Id)
            {
                return "The query was changed or checked again since this check. Run it again.";
            }

            if (plan.RequiresConfirmation && !confirmed)
            {
                return "The query was not run because it was not confirmed.";
            }

            if (tab.IsExecuting)
            {
                return "A query is already running in this tab.";
            }

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return NotConnected;
            }

            if (!ReferenceEquals(tab.Connection, connection) || tab.ConnectionChangePending
                || !string.Equals(tab.DatabaseName, plan.DatabaseName, StringComparison.Ordinal))
            {
                return "The connection or the database of this tab changed since the query was checked. Run it again.";
            }

            // The role or the policy may have changed since the check.
            string refusal = await AuthorizeAsync(connection, plan.DatabaseName, plan.Analysis.CanModify && !plan.ReadOnly, cancellationToken).ConfigureAwait(false);
            if (refusal == null && !plan.ReadOnly)
            {
                foreach (string database in plan.Analysis.UseDatabases)
                {
                    refusal = await AuthorizeAsync(connection, database, plan.Analysis.CanModify, cancellationToken).ConfigureAwait(false);
                    if (refusal != null)
                    {
                        break;
                    }
                }
            }

            return refusal;
        }

        private async Task<string> EnsureSessionAsync(QueryTab tab, QueryExecutionResult result, CancellationToken cancellationToken)
        {
            if (tab.Session != null && !tab.Session.IsOpen)
            {
                tab.Session.Dispose();
                tab.Session = null;
                if (tab.HasOpenTransaction)
                {
                    AddToolMessage(result, "The connection of this tab was lost; SQL Server rolled back the open transaction.");
                }

                tab.TransactionCount = 0;
            }

            if (tab.Session == null)
            {
                try
                {
                    tab.Session = await _sessions.OpenAsync(ConnectionStringFor(tab.DatabaseName), cancellationToken).ConfigureAwait(false);
                    _logger.Information("Query tab {Tab} connected to {Server}/{Database} (session {Spid})", tab.Number, tab.ServerName, tab.DatabaseName, tab.Session.ServerProcessId);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is OperationCanceledException)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return "Cancelled before the connection was opened.";
                    }

                    _logger.Warning("Query tab {Tab} could not connect to {Server}/{Database}: {Error}", tab.Number, tab.ServerName, tab.DatabaseName,
                        DataValueRedactor.Redact(FirstLine(ex.Message)));
                    return "The connection to " + tab.DatabaseName + " could not be opened: " + DataValueRedactor.Redact(FirstLine(ex.Message));
                }
            }
            else if (!string.Equals(tab.Session.Database, tab.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    await tab.Session.ChangeDatabaseAsync(tab.DatabaseName, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    return "The tab could not switch to " + tab.DatabaseName + ": " + DataValueRedactor.Redact(FirstLine(ex.Message));
                }
            }

            return null;
        }

        private async Task RunBatchesAsync(QueryExecutionPlan plan, QueryExecutionResult result, IProgress<QueryExecutionProgress> progress, CancellationToken cancellationToken)
        {
            QueryTab tab = plan.Tab;
            ISqlQuerySession session = tab.Session;
            var allowedDatabases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { plan.DatabaseName };
            if (!plan.ReadOnly)
            {
                allowedDatabases.UnionWith(plan.Analysis.UseDatabases);
            }

            bool readOnlyTransaction = false;
            if (plan.ReadOnly)
            {
                await session.BeginTransactionAsync().ConfigureAwait(false);
                readOnlyTransaction = true;
            }

            result.Status = QueryExecutionStatus.Succeeded;
            try
            {
                IReadOnlyList<QueryBatch> batches = plan.Analysis.Batches;
                for (int b = 0; b < batches.Count; b++)
                {
                    QueryBatch batch = batches[b];
                    for (int repeat = 1; repeat <= Math.Max(1, batch.RepeatCount); repeat++)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            result.Status = QueryExecutionStatus.Cancelled;
                            break;
                        }

                        QueryBatchOutcome outcome = await session.ExecuteAsync(batch.Text, plan.TimeoutSeconds, plan.MaxRows, cancellationToken).ConfigureAwait(false);
                        Collect(result, batch, outcome, progress);
                        if (outcome.Cancelled)
                        {
                            result.Status = QueryExecutionStatus.Cancelled;
                        }
                        else if (!outcome.Succeeded)
                        {
                            result.Status = QueryExecutionStatus.Failed;
                            result.TimedOut = outcome.TimedOut;
                            result.ConnectionLost = outcome.ConnectionBroken;
                        }

                        if (result.Status != QueryExecutionStatus.Succeeded)
                        {
                            break;
                        }

                        string database = session.Database;
                        if (database != null && !allowedDatabases.Contains(database))
                        {
                            result.Status = QueryExecutionStatus.Failed;
                            AddToolMessage(result, "Batch " + batch.Number + " switched the session to database " + database
                                                   + ", which was not checked before the run. Execution stopped.");
                            break;
                        }
                    }

                    result.BatchesRun = b + 1;
                    if (result.Status != QueryExecutionStatus.Succeeded)
                    {
                        if (b + 1 < batches.Count)
                        {
                            AddToolMessage(result, "Execution stopped after batch " + batch.Number + " of " + batches.Count + "; the later batches were not run.");
                        }

                        break;
                    }
                }
            }
            finally
            {
                if (readOnlyTransaction)
                {
                    bool rolledBack = await session.RollbackAsync().ConfigureAwait(false);
                    AddToolMessage(result, rolledBack
                        ? "Read-only mode: the query ran in a transaction that was rolled back; nothing was changed."
                        : "Read-only mode: the connection was lost; SQL Server rolled back the transaction.");
                }
            }
        }

        private static void Collect(QueryExecutionResult result, QueryBatch batch, QueryBatchOutcome outcome, IProgress<QueryExecutionProgress> progress)
        {
            foreach (QueryMessage message in outcome.Messages)
            {
                message.BatchNumber = batch.Number;
                if (message.ServerLine > 0 && string.IsNullOrEmpty(message.Procedure))
                {
                    message.Line = batch.StartLine + message.ServerLine - 1;
                }

                result.Messages.Add(message);
            }

            foreach (QueryResultSet set in outcome.ResultSets)
            {
                set.BatchNumber = batch.Number;
                set.Number = result.ResultSets.Count + 1;
                if (result.ResultSets.Count < SqlQueryLimits.MaxResultSets)
                {
                    result.ResultSets.Add(set);
                }
            }

            result.RowsReturned += outcome.RowsReturned;
            if (outcome.RowsAffected.HasValue)
            {
                result.RowsAffected = (result.RowsAffected ?? 0) + outcome.RowsAffected.Value;
            }

            if (result.FirstError == null && outcome.FirstError != null)
            {
                result.FirstError = outcome.FirstError;
            }

            progress?.Report(new QueryExecutionProgress
            {
                BatchNumber = batch.Number,
                BatchCount = result.BatchCount,
                ResultSets = outcome.ResultSets,
                Messages = outcome.Messages,
                Message = "Batch " + batch.Number + " of " + result.BatchCount + " done"
            });
        }

        private async Task AfterRunAsync(QueryTab tab, QueryExecutionResult result)
        {
            ISqlQuerySession session = tab.Session;
            if (session == null)
            {
                return;
            }

            if (!session.IsOpen)
            {
                session.Dispose();
                tab.Session = null;
                if (tab.HasOpenTransaction || result.Status != QueryExecutionStatus.Succeeded)
                {
                    AddToolMessage(result, "The connection was closed by the server; any open transaction was rolled back. The next run opens a new connection.");
                }

                tab.TransactionCount = 0;
            }
            else
            {
                int count = await session.GetTransactionCountAsync().ConfigureAwait(false);
                tab.TransactionCount = Math.Max(0, count);
                string database = session.Database;
                if (!string.IsNullOrEmpty(database) && !string.Equals(database, tab.DatabaseName, StringComparison.Ordinal))
                {
                    AddToolMessage(result, "The tab is now in database " + database + " (changed by USE).");
                    Attach(tab, tab.Connection, database);
                }
            }

            result.TransactionCount = tab.TransactionCount;
            result.DatabaseName = tab.DatabaseName;
            if (tab.HasOpenTransaction)
            {
                AddToolMessage(result, "A transaction is open in this tab (@@TRANCOUNT = " + tab.TransactionCount
                                       + "). Its changes are not committed: use Commit or Rollback. Other sessions may wait on its locks.");
            }

            // The active connection changed while the query ran.
            if (!ReferenceEquals(tab.Connection, _activeConnection.Current))
            {
                HandleConnectionChange(tab);
            }
        }

        private async Task<bool> RunBackupAsync(QueryExecutionPlan plan, QueryExecutionResult result, IProgress<QueryExecutionProgress> progress, CancellationToken cancellationToken)
        {
            progress?.Report(new QueryExecutionProgress { Message = "Backing up " + plan.DatabaseName + " before the query (full, copy-only, verified)..." });
            var backupProgress = new InlineProgress<BackupProgress>(p => progress?.Report(new QueryExecutionProgress
            {
                Message = "Backup: " + (p.Stage ?? string.Empty) + (p.Percent.HasValue ? " " + p.Percent.Value + "%" : string.Empty)
            }));
            BackupResult backup;
            try
            {
                backup = await _backup.BackupBeforeExecutionAsync(plan.DatabaseName, plan.BackupFolder, null, backupProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                _logger.Warning(ex, "The backup before the query failed unexpectedly");
                backup = new BackupResult { Status = BackupStatus.Failed, DatabaseName = plan.DatabaseName, Message = "The backup FAILED: " + FirstLine(ex.Message) };
            }

            result.Backup = backup;
            bool usable = backup.Succeeded && backup.Verification != BackupVerificationStatus.Failed;
            AddToolMessage(result, usable
                ? "Backup completed: " + backup.FilePath + ". " + backup.VerificationMessage
                : (backup.Status == BackupStatus.Cancelled ? "The backup was cancelled." : backup.Succeeded
                      ? "The backup could not be verified: " + backup.VerificationMessage
                      : backup.Message) + " The query was not run.");
            return usable;
        }

        private async Task FinishAsync(QueryExecutionPlan plan, QueryExecutionResult result, DataOperationRecord record, bool historyStarted)
        {
            result.Duration = _clock.UtcNow - result.StartedUtc;
            if (result.Message == null)
            {
                result.Message = Describe(result);
            }

            if (historyStarted)
            {
                record.Status = result.Status == QueryExecutionStatus.Succeeded ? DataOperationStatus.Succeeded
                    : result.Status == QueryExecutionStatus.Cancelled ? DataOperationStatus.Cancelled
                    : DataOperationStatus.Failed;
                record.StatusMessage = Truncate(result.Message, 2000);
                record.RowsReturned = result.RowsReturned;
                record.RowsAffected = result.RowsAffected;
                record.ErrorNumber = result.FirstError == null ? (int?)null : result.FirstError.Number;
                record.ErrorMessage = result.FirstError == null ? null : Truncate(DataValueRedactor.Redact(SensitiveDataMasker.Instance.Mask(result.FirstError.Text)), 2000);
                record.BackupHistoryId = result.Backup == null ? null : result.Backup.HistoryId;
                record.CompletedUtc = result.StartedUtc + result.Duration;
                record.DurationMs = (long)result.Duration.TotalMilliseconds;
                try
                {
                    await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Saving the result of query {QueryId} failed", result.Id);
                    result.HistoryError = "The result could not be saved in the application database: " + FirstLine(ex.Message);
                }
            }

            try
            {
                _localHistory.Add(new LocalQueryHistoryEntry
                {
                    ExecutedUtc = result.StartedUtc,
                    ServerName = plan.ServerName,
                    DatabaseName = plan.DatabaseName,
                    Text = SqlSecretMasker.Mask(plan.ExecutedText),
                    FileName = plan.FileName,
                    ReadOnly = plan.ReadOnly,
                    Status = result.Status.ToString(),
                    DurationMs = (long)result.Duration.TotalMilliseconds,
                    RowsReturned = result.RowsReturned,
                    RowsAffected = result.RowsAffected,
                    ErrorNumber = result.FirstError == null ? (int?)null : result.FirstError.Number
                });
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is CryptographicException)
            {
                _logger.Warning(ex, "Saving query {QueryId} in the local history failed", result.Id);
            }

            string outcome = result.Status == QueryExecutionStatus.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure;
            await _audit.RecordAsync(AuditCategories.Query, "RunQuery", outcome, string.Format(CultureInfo.InvariantCulture,
                "{0}; {1}; Batches={2}/{3}; RowsReturned={4}; RowsAffected={5}; Error={6}; DurationMs={7}",
                result.Status, AuditDetails(plan), result.BatchesRun, result.BatchCount, result.RowsReturned,
                result.RowsAffected.HasValue ? result.RowsAffected.Value.ToString(CultureInfo.InvariantCulture) : "-",
                result.FirstError == null ? "-" : result.FirstError.Number.ToString(CultureInfo.InvariantCulture),
                (long)result.Duration.TotalMilliseconds)).ConfigureAwait(false);
            _logger.Information("Query {QueryId} on {Server}/{Database} ({Mode}, {Statements}): {Status}, {Batches}/{BatchCount} batch(es), {Rows} row(s) returned, {Affected} affected, error {Error}, {Duration}",
                result.Id, plan.ServerName, plan.DatabaseName, plan.ReadOnly ? "read-only" : "read-write", DescribeKinds(plan.Analysis.Statements), result.Status,
                result.BatchesRun, result.BatchCount, result.RowsReturned, result.RowsAffected, result.FirstError == null ? (int?)null : result.FirstError.Number, result.Duration);
        }

        private static string Describe(QueryExecutionResult result)
        {
            string counts = result.RowsReturned.ToString("N0", CultureInfo.InvariantCulture) + " row(s) returned"
                            + (result.RowsAffected.HasValue ? ", " + result.RowsAffected.Value.ToString("N0", CultureInfo.InvariantCulture) + " row(s) affected" : string.Empty);
            switch (result.Status)
            {
                case QueryExecutionStatus.Succeeded:
                    return "Query completed successfully: " + counts + ".";
                case QueryExecutionStatus.Cancelled:
                    return "Query cancelled: " + counts + " before it stopped.";
                default:
                    if (result.TimedOut)
                    {
                        return "Query timed out after " + result.TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " s: " + counts + " before it stopped.";
                    }

                    if (result.ConnectionLost)
                    {
                        return "The connection to the server was lost: " + counts + ". Check the server; the tab reconnects on the next run.";
                    }

                    return "Query completed with errors" + (result.FirstError == null ? string.Empty : " (Msg " + result.FirstError.Number + ")") + ": " + counts + ".";
            }
        }

        private async Task<bool> StartHistoryAsync(DataOperationRecord record, QueryExecutionResult result, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                result.HistoryError = "The query is not recorded because the application database is not configured.";
                return false;
            }

            try
            {
                await _history.StartAsync(record, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Recording query {QueryId} in the history failed", result.Id);
                result.HistoryError = "The query could not be recorded in the application database: " + FirstLine(ex.Message);
                return false;
            }
        }

        private DataOperationRecord NewRecord(QueryExecutionPlan plan, QueryExecutionResult result)
        {
            return new DataOperationRecord
            {
                DataOperationId = result.Id,
                OperationType = OperationType,
                ServerName = plan.ServerName,
                DatabaseName = plan.DatabaseName,
                ObjectName = Truncate(string.Join(", ", plan.Analysis.ModifiedObjects), 1000),
                IsProduction = plan.IsProduction,
                SourceName = plan.FileName,
                SourceFormat = "SQL",
                FileSha256 = plan.TextSha256,
                FileSizeBytes = Encoding.UTF8.GetByteCount(plan.ExecutedText),
                Mode = Truncate(ScopeName(plan.Scope), 30),
                TransactionMode = plan.ReadOnly ? "ReadOnly" : "ReadWrite",
                Details = Truncate(Details(plan), 4000),
                Status = DataOperationStatus.Running,
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                AppVersion = _appVersion,
                StartedUtc = result.StartedUtc,
                InterruptRunningBeforeUtc = _instanceStartedUtc ?? result.StartedUtc
            };
        }

        /// <summary>Metadata only: never the SQL text or values.</summary>
        internal static string Details(QueryExecutionPlan plan)
        {
            SqlQueryAnalysis analysis = plan.Analysis;
            var builder = new StringBuilder();
            builder.Append("Scope=").Append(ScopeName(plan.Scope));
            builder.Append("; ReadOnly=").Append(plan.ReadOnly ? "yes" : "no");
            builder.Append("; Lines=").Append(plan.FirstLine.ToString(CultureInfo.InvariantCulture)).Append('-')
                .Append((plan.FirstLine + SqlEditing.LineOf(plan.ExecutedText, plan.ExecutedText.Length)).ToString(CultureInfo.InvariantCulture));
            builder.Append("; Batches=").Append(analysis.Batches.Count.ToString(CultureInfo.InvariantCulture));
            builder.Append("; Statements=").Append(analysis.Parsed ? DescribeKinds(analysis.Statements) : "not parsed");
            if (analysis.UseDatabases.Count > 0)
            {
                builder.Append("; USE=").Append(string.Join(",", analysis.UseDatabases));
            }

            if (plan.Confirmations.Count > 0)
            {
                builder.Append("; Confirmed=").Append(string.Join(",", plan.Confirmations.Select(c => c.Kind.ToString()).Distinct()));
            }

            builder.Append("; Timeout=").Append(plan.TimeoutSeconds.ToString(CultureInfo.InvariantCulture));
            builder.Append("; MaxRows=").Append(plan.MaxRows.ToString(CultureInfo.InvariantCulture));
            return builder.ToString();
        }

        private static string AuditDetails(QueryExecutionPlan plan)
        {
            return "Server=" + plan.ServerName + "; Database=" + plan.DatabaseName + (plan.IsProduction ? " (production)" : string.Empty)
                   + "; " + Details(plan) + "; Sha256=" + plan.TextSha256
                   + (plan.Analysis.ModifiedObjects.Count > 0 ? "; Objects=" + Truncate(string.Join(",", plan.Analysis.ModifiedObjects), 500) : string.Empty);
        }

        /// <summary>"SELECT x3, UPDATE" in statement order.</summary>
        public static string DescribeKinds(IEnumerable<QueryStatementInfo> statements)
        {
            var counts = new List<KeyValuePair<string, int>>();
            foreach (QueryStatementInfo statement in statements)
            {
                int index = counts.FindIndex(c => c.Key == statement.Kind);
                if (index < 0)
                {
                    counts.Add(new KeyValuePair<string, int>(statement.Kind, 1));
                }
                else
                {
                    counts[index] = new KeyValuePair<string, int>(statement.Kind, counts[index].Value + 1);
                }
            }

            return counts.Count == 0 ? "none" : string.Join(", ", counts.Select(c => c.Value > 1 ? c.Key + " x" + c.Value : c.Key));
        }

        private static string ScopeName(QueryExecutionScope scope)
        {
            switch (scope)
            {
                case QueryExecutionScope.Selection:
                    return "Selection";
                case QueryExecutionScope.CurrentBatch:
                    return "CurrentBatch";
                case QueryExecutionScope.All:
                    return "All";
                default:
                    return "Execute";
            }
        }

        // ------------------------------------------------------------------ transactions

        public async Task<int> RefreshTransactionStateAsync(QueryTab tab)
        {
            Guard.NotNull(tab, nameof(tab));
            if (tab.Session == null || tab.IsExecuting)
            {
                return tab.TransactionCount;
            }

            int count = await tab.Session.GetTransactionCountAsync().ConfigureAwait(false);
            if (count < 0)
            {
                tab.Session.Dispose();
                tab.Session = null;
                count = 0;
            }

            tab.TransactionCount = count;
            if (count == 0 && tab.ConnectionChangePending)
            {
                HandleConnectionChange(tab);
            }

            return count;
        }

        public Task<OperationResult> CommitAsync(QueryTab tab)
        {
            return EndTransactionAsync(tab, true);
        }

        public Task<OperationResult> RollbackAsync(QueryTab tab)
        {
            return EndTransactionAsync(tab, false);
        }

        private async Task<OperationResult> EndTransactionAsync(QueryTab tab, bool commit)
        {
            Guard.NotNull(tab, nameof(tab));
            string action = commit ? "CommitTransaction" : "RollbackTransaction";
            if (tab.IsExecuting)
            {
                return OperationResult.Failure("A query is running in this tab. Wait for it to finish or cancel it first.");
            }

            if (tab.Session == null || !tab.Session.IsOpen)
            {
                tab.TransactionCount = 0;
                return OperationResult.Failure("This tab has no open connection, so it has no open transaction.");
            }

            if (commit && tab.ConnectionChangePending)
            {
                // Committing after the user switched connections is still a change to the old database: check it again.
                ActiveConnection old = tab.Connection;
                string refusal = old == null ? null : await AuthorizeAsync(old, tab.DatabaseName, true, CancellationToken.None).ConfigureAwait(false);
                if (refusal != null)
                {
                    return OperationResult.Failure(refusal);
                }
            }

            try
            {
                if (commit)
                {
                    await tab.Session.CommitAsync().ConfigureAwait(false);
                }
                else if (!await tab.Session.RollbackAsync().ConfigureAwait(false))
                {
                    tab.Session.Dispose();
                    tab.Session = null;
                    tab.TransactionCount = 0;
                    return OperationResult.Failure("The connection was lost; SQL Server rolled back the transaction.");
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                await _audit.RecordAsync(AuditCategories.Query, action, AuditOutcomes.Failure, "Server=" + tab.ServerName + "; Database=" + tab.DatabaseName
                                                                                            + "; Error=" + DataValueRedactor.Redact(FirstLine(ex.Message))).ConfigureAwait(false);
                await RefreshTransactionStateAsync(tab).ConfigureAwait(false);
                return OperationResult.Failure((commit ? "The commit failed: " : "The rollback failed: ") + DataValueRedactor.Redact(FirstLine(ex.Message)));
            }

            int before = tab.TransactionCount;
            await RefreshTransactionStateAsync(tab).ConfigureAwait(false);
            await _audit.RecordAsync(AuditCategories.Query, action, AuditOutcomes.Success, "Server=" + tab.ServerName + "; Database=" + tab.DatabaseName
                                                                                        + (tab.IsProduction ? " (production)" : string.Empty)).ConfigureAwait(false);
            _logger.Information("Query tab {Tab}: transaction {Action} on {Server}/{Database} (@@TRANCOUNT {Before} -> {After})", tab.Number,
                commit ? "committed" : "rolled back", tab.ServerName, tab.DatabaseName, before, tab.TransactionCount);
            OnTabsChanged();
            return OperationResult.Success(commit ? "The transaction was committed." : "The transaction was rolled back.");
        }

        // ------------------------------------------------------------------ connection changes

        private void ActiveConnection_Changed(object sender, EventArgs e)
        {
            foreach (QueryTab tab in Tabs)
            {
                if (!tab.IsExecuting)
                {
                    HandleConnectionChange(tab);
                }
            }

            lock (_sync)
            {
                _catalogs.Clear();
            }

            OnTabsChanged();
        }

        /// <summary>
        /// Moves a tab to the active connection. A tab with an open transaction keeps its old session (so the user can
        /// commit or roll back) and is marked; it moves once the transaction has ended.
        /// </summary>
        private void HandleConnectionChange(QueryTab tab)
        {
            ActiveConnection current = _activeConnection.Current;
            if (ReferenceEquals(tab.Connection, current) && !tab.ConnectionChangePending)
            {
                return;
            }

            if (tab.HasOpenTransaction && tab.Session != null && tab.Session.IsOpen)
            {
                tab.ConnectionChangePending = true;
                return;
            }

            if (tab.Session != null)
            {
                tab.Session.Dispose();
                tab.Session = null;
            }

            tab.TransactionCount = 0;
            tab.ConnectionChangePending = false;
            Attach(tab, current, current == null ? null : current.DatabaseName);
        }

        private void Attach(QueryTab tab, ActiveConnection connection, string databaseName)
        {
            tab.Connection = connection;
            tab.ServerName = connection == null ? null : ServerNameOf(connection);
            tab.DatabaseName = databaseName;
            tab.IsProduction = connection != null && !string.IsNullOrEmpty(databaseName) && IsProduction(connection, databaseName);
            tab.ForcedReadOnlyReason = string.IsNullOrEmpty(databaseName) ? null : ForcedReadOnlyReason(databaseName);
            tab.ServerMajorVersion = MajorVersion(connection);
        }

        private void OnTabsChanged()
        {
            TabsChanged?.Invoke(this, EventArgs.Empty);
        }

        // ------------------------------------------------------------------ completion and history

        public async Task<OperationResult<SqlCompletionCatalog>> GetCatalogAsync(QueryTab tab, bool refresh, CancellationToken cancellationToken)
        {
            Guard.NotNull(tab, nameof(tab));
            if (_activeConnection.Current == null || string.IsNullOrEmpty(tab.DatabaseName))
            {
                return OperationResult<SqlCompletionCatalog>.Failure(NotConnected);
            }

            string key = tab.ServerName + "|" + tab.DatabaseName;
            SqlCompletionCatalog catalog;
            lock (_sync)
            {
                if (!refresh && _catalogs.TryGetValue(key, out catalog))
                {
                    return OperationResult<SqlCompletionCatalog>.Success(catalog);
                }
            }

            try
            {
                catalog = await _catalogReader.ReadAsync(ConnectionStringFor(tab.DatabaseName), cancellationToken).ConfigureAwait(false);
                lock (_sync)
                {
                    _catalogs[key] = catalog;
                }

                return OperationResult<SqlCompletionCatalog>.Success(catalog);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning("Reading the names of {Database} for code completion failed: {Error}", tab.DatabaseName, DataValueRedactor.Redact(FirstLine(ex.Message)));
                return OperationResult<SqlCompletionCatalog>.Failure("The names for code completion could not be read: " + DataValueRedactor.Redact(FirstLine(ex.Message)));
            }
        }

        public IReadOnlyList<LocalQueryHistoryEntry> GetLocalHistory()
        {
            return _localHistory.Load();
        }

        public void ClearLocalHistory()
        {
            _localHistory.Clear();
            _logger.Information("The local query history was cleared");
        }

        public async Task<OperationResult<IReadOnlyList<DataOperationRecord>>> GetHistoryAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("The application database is not configured, so no query history is available.");
            }

            try
            {
                IReadOnlyList<DataOperationRecord> records = await _history.SearchAsync(new DataOperationSearchCriteria
                {
                    OperationType = OperationType,
                    ServerName = connection == null ? null : ServerNameOf(connection),
                    Top = 200
                }, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Success(records);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the query history failed");
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("The query history could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ helpers

        private async Task<string> AuthorizeAsync(ActiveConnection connection, string databaseName, bool changes, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.RunQueries, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && IsProduction(connection, databaseName))
            {
                refusal = await _authorization.AuthorizeProductionAsync(changes ? ProductionOperation.QueryChange : ProductionOperation.Query, databaseName, cancellationToken)
                    .ConfigureAwait(false);
            }

            return refusal;
        }

        private bool IsProduction(ActiveConnection connection, string databaseName)
        {
            return connection != null && _productionDetector.AssessDatabase(connection.Settings, databaseName).IsProduction;
        }

        /// <summary>Why a database allows only read-only queries, or null.</summary>
        internal string ForcedReadOnlyReason(string databaseName)
        {
            if (RestorePathRules.IsSystemDatabase(databaseName))
            {
                return databaseName + " is a system database: the query editor runs only read-only queries there.";
            }

            string appServer, appDatabase;
            _appDatabase.GetTarget(out appServer, out appDatabase);
            if (!string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, databaseName, StringComparison.OrdinalIgnoreCase))
            {
                return databaseName + " is the tool's own application database (history and audit log): the query editor runs only read-only queries there.";
            }

            return null;
        }

        /// <summary>A connection string for a database of the active server (never logged or displayed).</summary>
        private string ConnectionStringFor(string databaseName)
        {
            var builder = new SqlConnectionStringBuilder(_activeConnection.BuildConnectionString(ConnectionPurpose.Work)) { InitialCatalog = databaseName };
            return builder.ConnectionString;
        }

        private static int? MajorVersion(ActiveConnection connection)
        {
            return connection == null || connection.ServerInfo == null ? (int?)null : RestorePathRules.MajorVersion(connection.ServerInfo.ProductVersion);
        }

        private static string ServerNameOf(ActiveConnection connection)
        {
            return connection.ServerInfo != null && !string.IsNullOrEmpty(connection.ServerInfo.ServerName)
                ? connection.ServerInfo.ServerName
                : connection.Settings.DisplayServer;
        }

        private static void AddToolMessage(QueryExecutionResult result, string text)
        {
            result.Messages.Add(new QueryMessage { Kind = QueryMessageKind.Tool, Text = text });
        }

        internal static int ClampTimeout(int seconds)
        {
            return seconds < 0 ? SqlQueryLimits.DefaultTimeoutSeconds : Math.Min(seconds, SqlQueryLimits.MaxTimeoutSeconds);
        }

        internal static int ClampMaxRows(int rows)
        {
            return rows <= 0 ? SqlQueryLimits.DefaultMaxRows : Math.Max(SqlQueryLimits.MinMaxRows, Math.Min(rows, SqlQueryLimits.MaxMaxRows));
        }

        internal static string Sha256(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? string.Empty));
                var builder = new StringBuilder(64);
                foreach (byte b in hash)
                {
                    builder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        private static string FileNameOnly(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            int slash = Math.Max(name.LastIndexOf('\\'), name.LastIndexOf('/'));
            return slash >= 0 ? name.Substring(slash + 1) : name;
        }

        private static string FirstLine(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            int newline = message.IndexOfAny(new[] { '\r', '\n' });
            return newline < 0 ? message : message.Substring(0, newline);
        }

        private static string Truncate(string value, int length)
        {
            return value == null || value.Length <= length ? value : value.Substring(0, length);
        }

        private sealed class InlineProgress<T> : IProgress<T>
        {
            private readonly Action<T> _handler;

            public InlineProgress(Action<T> handler)
            {
                _handler = handler;
            }

            public void Report(T value)
            {
                _handler(value);
            }
        }
    }
}
