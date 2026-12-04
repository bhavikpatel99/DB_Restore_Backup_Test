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
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The script execution engine (Run Selected / Run All).
    /// <list type="bullet">
    /// <item>Deterministic order: the execution order of the local scripts folder.</item>
    /// <item>Each script is split into batches at GO; each batch runs with the configured command timeout.</item>
    /// <item>A failing batch stops its script. Stop on First Failure skips the remaining scripts, Continue on Failure
    /// carries on with the next script.</item>
    /// <item>Optional transaction per script, rolled back on failure. Transactions left open by a script are rolled back
    /// and reported.</item>
    /// <item>Cancellation stops the running batch on the server and skips the remaining scripts.</item>
    /// <item>Duplicate protection: one execution at a time in the application, an exclusive application lock on the target
    /// database (other users and computers), a reviewed plan runs only once, and scripts already executed successfully on
    /// the database are detected by content hash.</item>
    /// <item>Results and the log are saved to the application database; secrets are never logged.</item>
    /// </list>
    /// </summary>
    public sealed class ScriptExecutionService : IScriptExecutionService
    {
        /// <summary>PRINT and other server messages kept per script; the rest is summarised.</summary>
        public const int MaxOutputMessagesPerScript = 1000;

        private const int MaxIssuesPerWarning = 8;

        private readonly IActiveConnectionContext _activeConnection;
        private readonly IScriptWorkspaceService _workspace;
        private readonly ILocalScriptStore _store;
        private readonly ISqlScriptAnalyzer _analyzer;
        private readonly ISqlScriptExecutor _executor;
        private readonly IExecutionHistoryRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly string _appVersion;
        private readonly IBackupService _backup;
        private readonly HashSet<Guid> _executedPlans = new HashSet<Guid>();
        private int _running;
        private ExecutionSessionResult _lastResult;

        public ScriptExecutionService(
            IActiveConnectionContext activeConnection,
            IScriptWorkspaceService workspace,
            ILocalScriptStore store,
            ISqlScriptAnalyzer analyzer,
            ISqlScriptExecutor executor,
            IExecutionHistoryRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger,
            AppRuntimeInfo runtime = null,
            IBackupService backup = null)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _workspace = Guard.NotNull(workspace, nameof(workspace));
            _store = Guard.NotNull(store, nameof(store));
            _analyzer = Guard.NotNull(analyzer, nameof(analyzer));
            _executor = Guard.NotNull(executor, nameof(executor));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<ScriptExecutionService>();
            _appVersion = runtime == null ? null : runtime.Version;
            _backup = backup;
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        public ExecutionSessionResult LastResult => Volatile.Read(ref _lastResult);

        // ------------------------------------------------------------------ prepare

        public async Task<OperationResult<ExecutionPlan>> PrepareAsync(ExecutionRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            if (IsRunning)
            {
                return OperationResult<ExecutionPlan>.Failure("Scripts are already being executed. Wait for the current execution to finish.");
            }

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<ExecutionPlan>.Failure("No database connection is active. Connect to the target database in Database Connections first.");
            }

            string refusal = await AuthorizeAsync(connection.IsProduction, connection.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ExecutionPlan>.Failure(refusal);
            }

            ScriptWorkspace workspace = _workspace.Current;
            if (workspace == null || workspace.ManifestMismatch || workspace.LocalCount == 0)
            {
                return OperationResult<ExecutionPlan>.Failure("No scripts are downloaded. Download the scripts on the SQL Scripts screen first.");
            }

            List<ScriptFileInfo> files = SelectFiles(workspace, request);
            if (files.Count == 0)
            {
                return OperationResult<ExecutionPlan>.Failure(request.Mode == ExecutionRunMode.RunAll
                    ? "There are no local scripts to run."
                    : "No scripts are selected. Tick the scripts to run, or use Run All.");
            }

            var plan = new ExecutionPlan
            {
                Request = request,
                PreparedUtc = _clock.UtcNow,
                ServerName = connection.ServerInfo != null && !string.IsNullOrEmpty(connection.ServerInfo.ServerName)
                    ? connection.ServerInfo.ServerName
                    : connection.Settings.DisplayServer,
                DataSource = TargetConnectionStringFactory.BuildDataSource(connection.Settings),
                DatabaseName = connection.DatabaseName,
                ProfileName = connection.ProfileName,
                Environment = connection.Settings.Environment,
                IsProduction = connection.IsProduction,
                ProductionReason = connection.Production == null ? null : connection.Production.Describe(),
                ServerVersion = connection.ServerInfo == null ? null : connection.ServerInfo.DisplayVersion,
                ServerMajorVersion = ParseMajorVersion(connection.ServerInfo == null ? null : connection.ServerInfo.ProductVersion),
                ConnectionFingerprint = connection.Settings.GetConnectionFingerprint(),
                RepositoryFullName = workspace.Repository == null ? null : workspace.Repository.FullName,
                BranchName = workspace.Repository == null ? null : workspace.Repository.Settings.BranchName,
                CommitSha = workspace.Repository == null ? null : workspace.Repository.CommitSha,
                ScriptFolderPath = workspace.Repository == null ? null : workspace.Repository.Settings.ScriptFolderPath,
                LocalRoot = workspace.LocalRoot,
                BackupRequired = connection.IsProduction && _authorization.Policy.RequireBackupBeforeProductionExecution
            };

            var scripts = new List<PlannedScript>();
            try
            {
                int sequence = 1;
                foreach (ScriptFileInfo file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ScriptFileInfo current = file;
                    PlannedScript planned = await Task.Run(() => ReadScript(workspace.LocalRoot, current, plan.ServerMajorVersion), cancellationToken).ConfigureAwait(false);
                    planned.Sequence = sequence++;
                    scripts.Add(planned);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is InvalidDataException)
            {
                _logger.Warning(ex, "Reading the scripts for execution failed");
                return OperationResult<ExecutionPlan>.Failure("A script could not be read: " + ex.Message);
            }

            plan.Scripts = scripts;
            var warnings = new List<ExecutionWarning>();
            plan.HistoryAvailable = await CheckHistoryAsync(plan, warnings, cancellationToken).ConfigureAwait(false);
            await PrepareBackupAsync(plan, connection, cancellationToken).ConfigureAwait(false);
            plan.Warnings = BuildWarnings(plan, connection, workspace, warnings);
            _logger.Information("Prepared {Mode} of {Count} script(s) ({Batches} batches) for {Server}/{Database}: {Warnings} warning(s), {Previous} previously executed",
                request.Mode, scripts.Count, plan.TotalBatches, plan.ServerName, plan.DatabaseName, plan.Warnings.Count, plan.PreviouslyExecutedCount);
            return OperationResult<ExecutionPlan>.Success(plan);
        }

        private static List<ScriptFileInfo> SelectFiles(ScriptWorkspace workspace, ExecutionRequest request)
        {
            IEnumerable<ScriptFileInfo> local = workspace.Files.Where(f => f.LocalExists);
            if (request.Mode == ExecutionRunMode.RunSelected)
            {
                var selected = new HashSet<string>(request.RelativePaths ?? new string[0], StringComparer.Ordinal);
                local = local.Where(f => selected.Contains(f.RelativePath));
            }

            return local.OrderBy(f => f.Order).ToList();
        }

        private PlannedScript ReadScript(string root, ScriptFileInfo file, int? serverMajorVersion)
        {
            byte[] content = _store.ReadFile(root, file.RelativePath, ScriptWorkspaceService.MaxScriptBytes);
            DecodedText decoded = TextFileDecoder.Decode(content);
            string blobSha = GitBlobHasher.ComputeBlobSha(content);
            ScriptSyncState state = file.State;
            if (file.InRepository)
            {
                state = string.Equals(blobSha, file.RepositoryBlobSha, StringComparison.OrdinalIgnoreCase)
                    ? ScriptSyncState.UpToDate
                    : (file.State == ScriptSyncState.UpToDate || file.State == ScriptSyncState.MissingLocally ? ScriptSyncState.ModifiedLocally : file.State);
            }

            return new PlannedScript
            {
                RelativePath = file.RelativePath,
                ScriptName = file.FileName,
                LocalPath = file.LocalFullPath ?? PathHelper.CombineWithinRoot(root, file.RelativePath),
                Text = decoded.Text,
                EncodingName = decoded.EncodingName,
                Size = content.LongLength,
                Sha256 = GitBlobHasher.ComputeSha256(content),
                GitBlobSha = blobSha,
                LocalState = state,
                Analysis = _analyzer.Analyze(decoded.Text, serverMajorVersion)
            };
        }

        private async Task<bool> CheckHistoryAsync(ExecutionPlan plan, List<ExecutionWarning> warnings, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                warnings.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Information,
                    Title = "Results will not be saved to the execution history",
                    Detail = "The application database is not configured. Results are written to the application log only, and earlier executions of these scripts cannot be detected."
                });
                return false;
            }

            try
            {
                IReadOnlyList<PreviousScriptExecution> previous = await _history.FindPreviousExecutionsAsync(
                    plan.ServerName, plan.DatabaseName, plan.Scripts.Select(s => s.Sha256), cancellationToken).ConfigureAwait(false);
                var byHash = previous.GroupBy(p => p.FileSha256, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                foreach (PlannedScript script in plan.Scripts)
                {
                    PreviousScriptExecution run;
                    if (byHash.TryGetValue(script.Sha256, out run))
                    {
                        script.PreviousRun = run;
                    }
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Checking the execution history failed");
                warnings.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Attention,
                    Title = "The execution history is unavailable",
                    Detail = "The application database could not be used (" + FirstLine(ex.Message) + "). Earlier executions cannot be detected and the results "
                             + "will be written to the application log only. Deploy schema version " + AppConstants.ExpectedAppDatabaseSchemaVersion + " if it is missing."
                });
                return false;
            }
        }

        /// <summary>Role check (ExecuteScripts; production: DBA and the policy). Null when allowed.</summary>
        private async Task<string> AuthorizeAsync(bool production, string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.ExecuteScripts, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.ScriptExecution, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        private List<ExecutionWarning> BuildWarnings(ExecutionPlan plan, ActiveConnection connection, ScriptWorkspace workspace, List<ExecutionWarning> warnings)
        {
            var result = new List<ExecutionWarning>();
            if (plan.IsProduction)
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Attention,
                    Title = "PRODUCTION database " + plan.DatabaseName + " on " + plan.ServerName,
                    Detail = (plan.ProductionReason ?? "The connection is marked as production.") + " Type the database name to confirm."
                });
            }

            if (connection.ServerInfo != null && connection.ServerInfo.IsReadOnlyDatabase
                || connection.Settings.ApplicationIntent == ConnectionApplicationIntent.ReadOnly)
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Attention,
                    Title = "The database is read-only",
                    Detail = "The database (or the connection's application intent) is read-only. Scripts that change data or objects will fail."
                });
            }

            List<PlannedScript> previous = plan.Scripts.Where(s => s.PreviousRun != null).ToList();
            if (previous.Count > 0)
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Attention,
                    Title = previous.Count + " script(s) already ran successfully on this database",
                    Detail = string.Join(Environment.NewLine, previous.Take(MaxIssuesPerWarning).Select(s => string.Format(CultureInfo.CurrentCulture,
                        "{0}: identical content executed {1:g} by {2}", s.RelativePath, s.PreviousRun.StartedUtc.ToLocalTime(), s.PreviousRun.ExecutedBy)))
                        + More(previous.Count) + Environment.NewLine + "They are skipped unless you choose to run them again."
                });
            }

            foreach (PlannedScript script in plan.Scripts)
            {
                AddIssueWarning(result, script, SqlScriptIssueKind.Destructive, "destructive statement(s)");
                AddIssueWarning(result, script, new[] { SqlScriptIssueKind.Syntax, SqlScriptIssueKind.Lexical, SqlScriptIssueKind.SqlCmdCommand, SqlScriptIssueKind.InvalidSeparator }, "validation error(s)");
                AddIssueWarning(result, script, SqlScriptIssueKind.DatabaseContextChange, "change(s) of the database context");
                if (script.BatchCount == 0)
                {
                    result.Add(new ExecutionWarning
                    {
                        Level = ExecutionWarningLevel.Information,
                        Title = script.RelativePath + ": no executable statements",
                        Detail = "The script contains only comments or whitespace and will be skipped.",
                        RelativePath = script.RelativePath
                    });
                }
            }

            List<PlannedScript> changed = plan.Scripts.Where(s => s.LocalState != ScriptSyncState.UpToDate).ToList();
            if (changed.Count > 0)
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Attention,
                    Title = changed.Count + " script(s) differ from " + (string.IsNullOrEmpty(plan.CommitSha) ? "the repository" : "commit " + FormatHelper.ShortSha(plan.CommitSha)),
                    Detail = string.Join(Environment.NewLine, changed.Take(MaxIssuesPerWarning).Select(s => s.RelativePath + ": " + DescribeState(s.LocalState)))
                             + More(changed.Count) + Environment.NewLine + "The local content shown in the review is what will be executed."
                });
            }

            if (workspace.Manifest != null && !string.IsNullOrEmpty(workspace.ManifestCommitSha) && !string.IsNullOrEmpty(plan.CommitSha)
                && !string.Equals(workspace.ManifestCommitSha, plan.CommitSha, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Information,
                    Title = "Newer commit available",
                    Detail = "The local scripts were downloaded from commit " + FormatHelper.ShortSha(workspace.ManifestCommitSha) + "; the branch is now at "
                             + FormatHelper.ShortSha(plan.CommitSha) + ". Download scripts to update them."
                });
            }

            SessionState session = _session.GetSnapshot();
            if (session.BackupOutcome != OperationOutcome.Succeeded)
            {
                result.Add(new ExecutionWarning
                {
                    Level = plan.IsProduction ? ExecutionWarningLevel.Attention : ExecutionWarningLevel.Information,
                    Title = "No backup was taken in this session",
                    Detail = plan.BackupAvailable
                        ? "Tick 'Back up the database before executing' below to take a full, copy-only backup of " + plan.DatabaseName + " first, or take a backup on the Database Backup page."
                        : "Take a full backup of " + plan.DatabaseName + " on the Database Backup page first, so the database can be restored if needed."
                          + (string.IsNullOrEmpty(plan.BackupUnavailableReason) ? string.Empty : " (" + plan.BackupUnavailableReason + ")")
                });
            }

            if (plan.Request.TransactionMode == ExecutionTransactionMode.None)
            {
                result.Add(new ExecutionWarning
                {
                    Level = ExecutionWarningLevel.Information,
                    Title = "No transaction per script",
                    Detail = "Each batch commits on its own. If a script fails, the batches before the failing one stay applied. Choose 'Transaction per script' to roll back a failing script completely."
                });
            }

            result.AddRange(warnings);
            return result;
        }

        private static void AddIssueWarning(List<ExecutionWarning> warnings, PlannedScript script, SqlScriptIssueKind kind, string description)
        {
            AddIssueWarning(warnings, script, new[] { kind }, description);
        }

        private static void AddIssueWarning(List<ExecutionWarning> warnings, PlannedScript script, SqlScriptIssueKind[] kinds, string description)
        {
            List<SqlScriptIssue> issues = script.Analysis.Issues.Where(i => kinds.Contains(i.Kind)).ToList();
            if (issues.Count == 0)
            {
                return;
            }

            warnings.Add(new ExecutionWarning
            {
                Level = ExecutionWarningLevel.Attention,
                Title = script.RelativePath + ": " + issues.Count + " " + description,
                Detail = string.Join(Environment.NewLine, issues.Take(MaxIssuesPerWarning).Select(i => i.ToString())) + More(issues.Count),
                RelativePath = script.RelativePath
            });
        }

        // ------------------------------------------------------------------ execute

        public async Task<ExecutionSessionResult> ExecuteAsync(ExecutionPlan plan, ExecutionConfirmation confirmation, IProgress<ExecutionProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            Guard.NotNull(confirmation, nameof(confirmation));

            string refusal = Validate(plan, confirmation)
                             ?? await AuthorizeAsync(plan.IsProduction, plan.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return NotStarted(plan, refusal);
            }

            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return NotStarted(plan, "Scripts are already being executed. Wait for the current execution to finish.");
            }

            lock (_executedPlans)
            {
                if (!_executedPlans.Add(plan.PlanId))
                {
                    Volatile.Write(ref _running, 0);
                    return NotStarted(plan, "This review has already been executed. Review the scripts again to run them another time.");
                }
            }

            RaiseRunningChanged();
            try
            {
                return await RunSessionAsync(plan, confirmation, progress, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private string Validate(ExecutionPlan plan, ExecutionConfirmation confirmation)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return "No database connection is active.";
            }

            if (!string.Equals(connection.Settings.GetConnectionFingerprint(), plan.ConnectionFingerprint, StringComparison.Ordinal))
            {
                return "The database connection changed after the review. Review the scripts again.";
            }

            if (plan.RequiresAcknowledgement && !confirmation.WarningsAcknowledged)
            {
                return "The warnings have not been acknowledged.";
            }

            if (plan.IsProduction && _authorization.Policy.RequireBackupBeforeProductionExecution && !confirmation.CreateBackup)
            {
                return plan.BackupAvailable
                    ? "The security policy requires a backup before scripts run on a production database. Tick the backup option."
                    : "The security policy requires a backup before scripts run on a production database, and no backup is possible: " + plan.BackupUnavailableReason;
            }

            if (confirmation.CreateBackup && !plan.BackupAvailable)
            {
                return "A backup before execution is not possible: " + plan.BackupUnavailableReason;
            }

            if (plan.IsProduction && !string.Equals((confirmation.TypedConfirmation ?? string.Empty).Trim(), plan.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                return "Type the database name '" + plan.DatabaseName + "' to confirm execution on a production database.";
            }

            return null;
        }

        private async Task<ExecutionSessionResult> RunSessionAsync(ExecutionPlan plan, ExecutionConfirmation confirmation, IProgress<ExecutionProgress> progress, CancellationToken cancellationToken)
        {
            var session = new SessionRun(this, plan, progress);
            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);

            // 1. Exclusive lock on the target database: prevents two executions at the same time, also from other computers.
            IDisposable executionLock;
            try
            {
                executionLock = await _executor.TryAcquireExecutionLockAsync(connectionString, SqlScriptExecutor.DefaultLockResource, cancellationToken).ConfigureAwait(false);
                if (executionLock == null)
                {
                    return NotStarted(plan, "Another script execution is running against " + plan.DatabaseName + " (possibly from another computer or user). Try again when it has finished.");
                }
            }
            catch (OperationCanceledException)
            {
                return NotStarted(plan, "Execution was cancelled before it started.");
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Connecting to {Server}/{Database} for execution failed", plan.ServerName, plan.DatabaseName);
                return NotStarted(plan, "Could not connect to " + plan.ServerName + "/" + plan.DatabaseName + ": " + FirstLine(ex.Message));
            }

            using (executionLock)
            {
                // 2. Record the session before anything runs, so every execution is in the history.
                if (plan.HistoryAvailable)
                {
                    try
                    {
                        await _history.StartSessionAsync(session.ToRecord(), cancellationToken).ConfigureAwait(false);
                        session.HistoryStarted = true;
                    }
                    catch (OperationCanceledException)
                    {
                        return NotStarted(plan, "Execution was cancelled before it started.");
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning(ex, "Recording the execution session failed");
                        return NotStarted(plan, "The execution could not be recorded in the application database, so nothing was executed: " + FirstLine(ex.Message));
                    }
                }

                session.Log(ExecutionLogLevel.Information, null, string.Format(CultureInfo.InvariantCulture,
                    "Execution session {0} started by {1} on {2}: {3} of {4} script(s) on {5}/{6}{7}; {8}; {9}; command timeout {10}.",
                    session.Id, _currentUser.UserName, _currentUser.MachineName, plan.Request.Mode, plan.Scripts.Count, plan.ServerName, plan.DatabaseName,
                    plan.IsProduction ? " (PRODUCTION)" : string.Empty, Describe(plan.Request.FailurePolicy), Describe(plan.Request.TransactionMode),
                    plan.Request.CommandTimeoutSeconds == 0 ? "none" : plan.Request.CommandTimeoutSeconds + " s"));
                if (!string.IsNullOrEmpty(plan.RepositoryFullName))
                {
                    session.Log(ExecutionLogLevel.Information, null, "Scripts from " + plan.RepositoryFullName + " @ " + plan.BranchName + " (commit "
                        + FormatHelper.ShortSha(plan.CommitSha) + "), local folder " + plan.LocalRoot + ".");
                }

                await _audit.RecordAsync(AuditCategories.Execution, "ExecuteScripts", AuditOutcomes.Info, string.Format(CultureInfo.InvariantCulture,
                    "Session={0}; Server={1}; Database={2}; Production={3}; Mode={4}; Scripts={5}; Repository={6}; Branch={7}; Commit={8}; Policy={9}; Transaction={10}",
                    session.Id, plan.ServerName, plan.DatabaseName, plan.IsProduction, plan.Request.Mode, plan.Scripts.Count, plan.RepositoryFullName, plan.BranchName,
                    plan.CommitSha, plan.Request.FailurePolicy, plan.Request.TransactionMode)).ConfigureAwait(false);
                session.Report(ExecutionProgressKind.SessionStarted, null);

                // 3. Optional backup before the first script; no script runs if it fails.
                bool backupFailed = confirmation.CreateBackup && !await RunBackupAsync(session, cancellationToken).ConfigureAwait(false);

                // 4. Run the scripts in order.
                bool stopAfterFailure = false;
                foreach (ScriptRunResult result in session.Results)
                {
                    PlannedScript script = plan.Scripts.First(s => s.Sequence == result.Sequence);
                    string skipReason = null;
                    if (cancellationToken.IsCancellationRequested)
                    {
                        skipReason = "Not executed: the execution was cancelled.";
                    }
                    else if (backupFailed)
                    {
                        skipReason = "Not executed: the backup before execution did not complete.";
                    }
                    else if (stopAfterFailure)
                    {
                        skipReason = "Not executed: a previous script failed (Stop on First Failure).";
                    }
                    else if (confirmation.SkipPreviouslyExecuted && script.PreviousRun != null)
                    {
                        skipReason = string.Format(CultureInfo.CurrentCulture, "Already executed successfully on {0:g} by {1}.",
                            script.PreviousRun.StartedUtc.ToLocalTime(), script.PreviousRun.ExecutedBy);
                    }
                    else if (script.BatchCount == 0)
                    {
                        skipReason = "The script contains no executable statements.";
                    }

                    if (skipReason != null)
                    {
                        result.Status = ScriptExecutionStatus.Skipped;
                        result.SkipReason = skipReason;
                        session.Log(ExecutionLogLevel.Information, result.Sequence, result.RelativePath + " skipped. " + skipReason);
                    }
                    else
                    {
                        await RunScriptAsync(session, script, result, connectionString, cancellationToken).ConfigureAwait(false);
                        if (result.Status == ScriptExecutionStatus.Failed && plan.Request.FailurePolicy == ExecutionFailurePolicy.StopOnFirstFailure)
                        {
                            stopAfterFailure = true;
                        }
                    }

                    session.CompletedScripts++;
                    session.Report(ExecutionProgressKind.ScriptCompleted, result);
                    await session.SaveScriptAsync(result, script).ConfigureAwait(false);
                }
            }

            // 5. Outcome.
            bool cancelled = cancellationToken.IsCancellationRequested;
            ExecutionSessionResult outcome = session.Complete(cancelled, _clock.UtcNow);
            session.Log(outcome.Failed > 0 ? ExecutionLogLevel.Error : ExecutionLogLevel.Information, null, outcome.Message);
            await session.FinishHistoryAsync(outcome).ConfigureAwait(false);
            outcome.Log = session.LogEntries.ToList();

            _logger.Information("Execution session {SessionId} on {Server}/{Database} finished: {Status}, {Passed} passed, {Failed} failed, {Skipped} skipped in {Duration}",
                outcome.ExecutionSessionId, plan.ServerName, plan.DatabaseName, outcome.OverallStatus, outcome.Passed, outcome.Failed, outcome.Skipped, FormatHelper.FormatDuration(outcome.Duration));
            await _audit.RecordAsync(AuditCategories.Execution, "ExecuteScripts",
                outcome.OverallStatus == ExecutionOverallStatus.Success ? AuditOutcomes.Success : AuditOutcomes.Failure,
                string.Format(CultureInfo.InvariantCulture, "Session={0}; Server={1}; Database={2}; Status={3}; Passed={4}; Failed={5}; Skipped={6}; Duration={7}",
                    outcome.ExecutionSessionId, plan.ServerName, plan.DatabaseName, outcome.OverallStatus, outcome.Passed, outcome.Failed, outcome.Skipped,
                    (long)outcome.Duration.TotalMilliseconds + " ms")).ConfigureAwait(false);

            _session.Update(s =>
            {
                s.LastExecutionStatus = outcome.OverallStatus;
                s.LastExecutionSessionId = outcome.ExecutionSessionId;
                s.LastExecutionUtc = outcome.CompletedUtc;
                s.LastExecutionPassed = outcome.Passed;
                s.LastExecutionFailed = outcome.Failed;
            });
            Volatile.Write(ref _lastResult, outcome);
            session.Report(ExecutionProgressKind.SessionCompleted, null);
            return outcome;
        }

        private async Task PrepareBackupAsync(ExecutionPlan plan, ActiveConnection connection, CancellationToken cancellationToken)
        {
            if (_backup == null)
            {
                plan.BackupUnavailableReason = "backups are not available in this configuration";
                return;
            }

            if (connection.ServerInfo != null && !connection.ServerInfo.CanBackupDatabase)
            {
                plan.BackupUnavailableReason = "the login has no BACKUP DATABASE permission on " + plan.DatabaseName;
                return;
            }

            plan.BackupFolder = await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(plan.BackupFolder))
            {
                plan.BackupUnavailableReason = "no backup folder is known for this server; set one on the Database Backup page";
                return;
            }

            plan.BackupAvailable = true;
            plan.BackupFileName = _backup.SuggestFileName(plan.DatabaseName, BackupType.Full, BackupPurpose.PreExecution);
            plan.BackupRecommended = plan.IsProduction || _backup.BackupBeforeExecution;
        }

        /// <summary>Full, copy-only, verified backup before the first script. Returns false when the scripts must not run.</summary>
        private async Task<bool> RunBackupAsync(SessionRun session, CancellationToken cancellationToken)
        {
            ExecutionPlan plan = session.Plan;
            session.Log(ExecutionLogLevel.Information, null, "Backing up " + plan.DatabaseName + " before execution (full, copy-only, with checksum) to " + plan.BackupFolder + "...");
            int lastLogged = -1;
            var progress = new InlineProgress<BackupProgress>(p =>
            {
                if (p.Percent.HasValue && p.Stage == "Backing up")
                {
                    if (p.Percent.Value >= lastLogged + 25 || p.Percent.Value == 100)
                    {
                        lastLogged = p.Percent.Value;
                        session.Log(ExecutionLogLevel.Information, null, "Backup " + p.Percent.Value + "% done.");
                    }
                }
            });

            BackupResult backup;
            try
            {
                backup = await _backup.BackupBeforeExecutionAsync(plan.DatabaseName, plan.BackupFolder, session.HistoryStarted ? session.Id : (Guid?)null, progress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                _logger.Warning(ex, "The backup before execution failed unexpectedly");
                backup = new BackupResult { Status = BackupStatus.Failed, DatabaseName = plan.DatabaseName, Message = "The backup FAILED: " + FirstLine(ex.Message) };
            }

            session.Backup = backup;
            if (session.BackupUsable)
            {
                session.Log(ExecutionLogLevel.Information, null, "Backup before execution completed: " + backup.FilePath
                    + (backup.SizeBytes.HasValue ? " (" + FormatHelper.FormatBytes(backup.SizeBytes.Value) + ")" : string.Empty) + ". " + backup.VerificationMessage);
                return true;
            }

            session.Log(ExecutionLogLevel.Error, null, (backup.Status == BackupStatus.Cancelled ? "The backup before execution was cancelled." : backup.Succeeded
                    ? "The backup before execution could not be verified: " + backup.VerificationMessage
                    : backup.Message + (string.IsNullOrEmpty(backup.Hint) ? string.Empty : " " + backup.Hint))
                + " No script was executed.");
            return false;
        }

        /// <summary>Reports synchronously on the calling thread (no synchronization context).</summary>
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

        private async Task RunScriptAsync(SessionRun session, PlannedScript script, ScriptRunResult result, string connectionString, CancellationToken cancellationToken)
        {
            ExecutionPlan plan = session.Plan;
            bool perScript = plan.Request.TransactionMode == ExecutionTransactionMode.PerScript;
            DateTime started = _clock.UtcNow;
            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            result.Status = ScriptExecutionStatus.Running;
            result.StartedUtc = started;
            session.Report(ExecutionProgressKind.ScriptStarted, result);
            session.Log(ExecutionLogLevel.Information, result.Sequence, string.Format(CultureInfo.InvariantCulture,
                "Executing {0}. {1} ({2} batch(es), {3}, SHA-256 {4}).", result.Sequence, result.RelativePath, script.BatchCount,
                FormatHelper.FormatBytes(script.Size), script.Sha256.Substring(0, 12)));

            ISqlExecutionConnection connection = null;
            int outputMessages = 0;
            EventHandler<SqlServerMessage> onMessage = (sender, message) =>
            {
                outputMessages++;
                if (outputMessages <= MaxOutputMessagesPerScript)
                {
                    session.Log(ExecutionLogLevel.Output, result.Sequence, message.Message);
                }
            };

            try
            {
                try
                {
                    connection = await _executor.OpenAsync(connectionString, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    Fail(result, new SqlServerMessage { Severity = 11, Message = "Execution was cancelled by the user." }, null);
                    return;
                }
                catch (Exception ex)
                {
                    Fail(result, new SqlServerMessage { Severity = 20, Message = "Could not connect: " + FirstLine(ex.Message) }, null);
                    session.Log(ExecutionLogLevel.Error, result.Sequence, result.ErrorSummary);
                    return;
                }

                connection.MessageReceived += onMessage;
                if (perScript)
                {
                    await connection.BeginTransactionAsync().ConfigureAwait(false);
                }

                SqlBatchOutcome failure = null;
                SqlBatch failedBatch = null;
                foreach (SqlBatch batch in script.Analysis.Batches)
                {
                    for (int repeat = 0; repeat < batch.RepeatCount && failure == null; repeat++)
                    {
                        SqlBatchOutcome outcome = await connection.ExecuteBatchAsync(batch.Text, plan.Request.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                        if (outcome.RowsAffected.HasValue)
                        {
                            result.RowsAffected = (result.RowsAffected ?? 0) + outcome.RowsAffected.Value;
                        }

                        if (!outcome.Succeeded)
                        {
                            failure = outcome;
                            failedBatch = batch;
                        }
                    }

                    if (failure != null)
                    {
                        break;
                    }

                    result.BatchesExecuted++;
                    session.CompletedBatches++;
                    session.Report(ExecutionProgressKind.BatchCompleted, result);
                }

                if (outputMessages > MaxOutputMessagesPerScript)
                {
                    session.Log(ExecutionLogLevel.Warning, result.Sequence, (outputMessages - MaxOutputMessagesPerScript) + " further server message(s) were not logged.");
                }

                if (failure != null)
                {
                    Fail(result, failure.Error ?? new SqlServerMessage { Severity = 16, Message = "The batch failed." }, failedBatch);
                    if (failure.Cancelled)
                    {
                        result.ErrorLine = null;
                        result.ErrorSummary = "Cancelled by the user in batch " + failedBatch.Number + " (line " + failedBatch.StartLine + ").";
                        session.Log(ExecutionLogLevel.Error, result.Sequence, result.RelativePath + ": " + result.ErrorSummary);
                    }
                    else
                    {
                        if (failure.TimedOut)
                        {
                            result.ErrorSummary = "Timeout after " + plan.Request.CommandTimeoutSeconds + " s in batch " + failedBatch.Number + " (line " + failedBatch.StartLine + ").";
                        }

                        session.Log(ExecutionLogLevel.Error, result.Sequence, DescribeFailure(result, failure));
                    }

                    result.TransactionOutcome = await RollBackAsync(session, connection, result, perScript).ConfigureAwait(false);
                    return;
                }

                // Success: check what the script left behind.
                int openTransactions = await connection.GetTransactionCountAsync().ConfigureAwait(false);
                if (perScript)
                {
                    if (openTransactions == 1)
                    {
                        await connection.CommitAsync().ConfigureAwait(false);
                        result.TransactionOutcome = ScriptTransactionOutcome.Committed;
                    }
                    else if (openTransactions == 0)
                    {
                        result.TransactionOutcome = ScriptTransactionOutcome.None;
                        session.Log(ExecutionLogLevel.Warning, result.Sequence, "The script committed or rolled back the transaction itself; its changes may not be atomic.");
                    }
                    else
                    {
                        Fail(result, new SqlServerMessage { Severity = 16, Message = "The script left " + (openTransactions - 1) + " transaction(s) open (BEGIN TRANSACTION without COMMIT)." }, null);
                        session.Log(ExecutionLogLevel.Error, result.Sequence, result.ErrorSummary);
                        result.TransactionOutcome = await RollBackAsync(session, connection, result, true).ConfigureAwait(false);
                        return;
                    }
                }
                else if (openTransactions > 0)
                {
                    Fail(result, new SqlServerMessage { Severity = 16, Message = "The script left " + openTransactions + " transaction(s) open (BEGIN TRANSACTION without COMMIT)." }, null);
                    session.Log(ExecutionLogLevel.Error, result.Sequence, result.ErrorSummary);
                    result.TransactionOutcome = await RollBackAsync(session, connection, result, false).ConfigureAwait(false);
                    return;
                }

                string database = connection.Database;
                if (!string.IsNullOrEmpty(database) && !string.Equals(database, plan.DatabaseName, StringComparison.OrdinalIgnoreCase))
                {
                    session.Log(ExecutionLogLevel.Warning, result.Sequence, "The script ended in database " + database + " (USE). The next script starts again in " + plan.DatabaseName + ".");
                }

                result.Status = ScriptExecutionStatus.Passed;
                session.Log(ExecutionLogLevel.Information, result.Sequence, string.Format(CultureInfo.InvariantCulture, "{0} passed in {1}: {2} batch(es){3}{4}.",
                    result.RelativePath, FormatHelper.FormatDuration(stopwatch.Elapsed), result.BatchesExecuted,
                    result.RowsAffected.HasValue ? ", " + result.RowsAffected.Value.ToString("N0", CultureInfo.InvariantCulture) + " row(s) affected" : string.Empty,
                    result.TransactionOutcome == ScriptTransactionOutcome.Committed ? ", committed" : string.Empty));
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                // Unexpected failure of the connection itself (for example while committing).
                _logger.Warning(ex, "Executing {Script} failed unexpectedly", result.RelativePath);
                Fail(result, new SqlServerMessage { Severity = 20, Message = FirstLine(ex.Message) }, null);
                session.Log(ExecutionLogLevel.Error, result.Sequence, result.RelativePath + " failed: " + result.ErrorSummary);
                if (connection != null)
                {
                    result.TransactionOutcome = await RollBackAsync(session, connection, result, perScript).ConfigureAwait(false);
                }
            }
            finally
            {
                stopwatch.Stop();
                result.CompletedUtc = _clock.UtcNow;
                result.Duration = stopwatch.Elapsed;
                if (connection != null)
                {
                    connection.MessageReceived -= onMessage;
                    connection.Dispose();
                }

                _logger.Information("Script {Sequence}. {Script}: {Status} in {Duration} ({Batches}/{BatchCount} batches){Error}", result.Sequence, result.RelativePath,
                    result.Status, FormatHelper.FormatDuration(stopwatch.Elapsed), result.BatchesExecuted, result.BatchCount,
                    result.Error == null ? string.Empty : " - error " + result.Error.Number + ": " + result.ErrorSummary);
            }
        }

        private static async Task<ScriptTransactionOutcome> RollBackAsync(SessionRun session, ISqlExecutionConnection connection, ScriptRunResult result, bool perScript)
        {
            int open = await connection.GetTransactionCountAsync().ConfigureAwait(false);
            if (open == 0)
            {
                if (!perScript && result.BatchesExecuted > 0)
                {
                    session.Log(ExecutionLogLevel.Warning, result.Sequence, "Batches 1-" + result.BatchesExecuted + " of this script were committed before the failure.");
                }

                return perScript ? ScriptTransactionOutcome.RolledBack : ScriptTransactionOutcome.None;
            }

            bool rolledBack = await connection.RollbackAsync().ConfigureAwait(false);
            if (rolledBack || open < 0)
            {
                // open < 0: the connection was lost; the server rolls back the open transaction when the session ends.
                session.Log(ExecutionLogLevel.Warning, result.Sequence, perScript
                    ? "The transaction of this script was rolled back; none of its changes were kept."
                    : "The transaction left open by the script was rolled back.");
                return ScriptTransactionOutcome.RolledBack;
            }

            session.Log(ExecutionLogLevel.Error, result.Sequence, "Rolling back the open transaction failed. The server rolls it back when the connection closes.");
            return ScriptTransactionOutcome.RolledBack;
        }

        private static void Fail(ScriptRunResult result, SqlServerMessage error, SqlBatch batch)
        {
            result.Status = ScriptExecutionStatus.Failed;
            result.Error = error;
            if (batch != null)
            {
                result.ErrorBatchNumber = batch.Number;
                bool errorInCalledProcedure = !string.IsNullOrEmpty(error.Procedure)
                                              && batch.Text.IndexOf(error.Procedure, StringComparison.OrdinalIgnoreCase) < 0;
                result.ErrorLine = errorInCalledProcedure ? (int?)null : batch.ToScriptLine(error.LineNumber);
            }

            string location = result.ErrorLine.HasValue
                ? "Line " + result.ErrorLine.Value.ToString(CultureInfo.InvariantCulture) + ": "
                : !string.IsNullOrEmpty(error.Procedure) ? "In " + error.Procedure + ", line " + error.LineNumber.ToString(CultureInfo.InvariantCulture) + ": " : string.Empty;
            result.ErrorSummary = (error.Number != 0 ? "Msg " + error.Number.ToString(CultureInfo.InvariantCulture) + ". " : string.Empty) + location + FirstLine(error.Message);
        }

        private static string DescribeFailure(ScriptRunResult result, SqlBatchOutcome outcome)
        {
            SqlServerMessage error = result.Error;
            string text = string.Format(CultureInfo.InvariantCulture, "{0} failed in batch {1}{2}: Msg {3}, Level {4}, State {5}{6}: {7}",
                result.RelativePath, result.ErrorBatchNumber, result.ErrorLine.HasValue ? " at line " + result.ErrorLine.Value : string.Empty,
                error.Number, error.Severity, error.State, string.IsNullOrEmpty(error.Procedure) ? string.Empty : ", Procedure " + error.Procedure, error.Message);
            if (outcome.Errors.Count > 1)
            {
                text += Environment.NewLine + string.Join(Environment.NewLine, outcome.Errors.Skip(1).Take(10).Select(e => "  Msg " + e.Number + ": " + e.Message));
            }

            if (outcome.TimedOut)
            {
                text += Environment.NewLine + "The command timeout was reached. Increase the command timeout for long-running scripts.";
            }

            return text;
        }

        private ExecutionSessionResult NotStarted(ExecutionPlan plan, string message)
        {
            _logger.Warning("Execution not started: {Reason}", message);
            DateTime now = _clock.UtcNow;
            return new ExecutionSessionResult
            {
                Plan = plan,
                Started = false,
                OverallStatus = ExecutionOverallStatus.NoScripts,
                StartedUtc = now,
                CompletedUtc = now,
                Message = message
            };
        }

        // ------------------------------------------------------------------ helpers

        internal static ExecutionOverallStatus DetermineOverallStatus(int passed, int failed, bool cancelled)
        {
            if (cancelled)
            {
                return ExecutionOverallStatus.Cancelled;
            }

            if (passed == 0 && failed == 0)
            {
                return ExecutionOverallStatus.NoScripts;
            }

            if (failed == 0)
            {
                return ExecutionOverallStatus.Success;
            }

            return passed == 0 ? ExecutionOverallStatus.Failed : ExecutionOverallStatus.PartialSuccess;
        }

        internal static int? ParseMajorVersion(string productVersion)
        {
            if (string.IsNullOrEmpty(productVersion))
            {
                return null;
            }

            int dot = productVersion.IndexOf('.');
            int major;
            return int.TryParse(dot > 0 ? productVersion.Substring(0, dot) : productVersion, NumberStyles.None, CultureInfo.InvariantCulture, out major) ? major : (int?)null;
        }

        private static string DescribeState(ScriptSyncState state)
        {
            switch (state)
            {
                case ScriptSyncState.ModifiedLocally: return "modified locally";
                case ScriptSyncState.Conflict: return "changed locally and in the repository";
                case ScriptSyncState.ChangedInRepository: return "the repository has a newer version";
                case ScriptSyncState.DeletedInRepository: return "removed from the repository";
                case ScriptSyncState.LocalOnly: return "local file, not in the repository";
                default: return state.ToString();
            }
        }

        private static string Describe(ExecutionFailurePolicy policy)
        {
            return policy == ExecutionFailurePolicy.StopOnFirstFailure ? "stop on first failure" : "continue on failure";
        }

        private static string Describe(ExecutionTransactionMode mode)
        {
            return mode == ExecutionTransactionMode.PerScript ? "transaction per script" : "no transaction";
        }

        private static string More(int count)
        {
            return count > MaxIssuesPerWarning ? Environment.NewLine + "...and " + (count - MaxIssuesPerWarning) + " more." : string.Empty;
        }

        private static string FirstLine(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            int newline = message.IndexOfAny(new[] { '\r', '\n' });
            return newline > 0 ? message.Substring(0, newline) : message;
        }

        private void RaiseRunningChanged()
        {
            EventHandler handler = RunningChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>The history record of a script result (also used for reports of a run that was not saved).</summary>
        internal static ScriptExecutionRecord ToScriptRecord(ScriptRunResult result)
        {
            return new ScriptExecutionRecord
            {
                Sequence = result.Sequence,
                ScriptName = result.ScriptName,
                RelativePath = result.RelativePath,
                LocalPath = result.LocalPath,
                FileSha256 = result.Sha256,
                GitBlobSha = result.GitBlobSha,
                LocalState = result.LocalState.ToString(),
                Status = result.Status,
                StartedUtc = result.StartedUtc,
                CompletedUtc = result.CompletedUtc,
                DurationMs = result.Duration.HasValue ? (long)result.Duration.Value.TotalMilliseconds : (long?)null,
                BatchCount = result.BatchCount,
                BatchesExecuted = result.BatchesExecuted,
                RowsAffected = result.RowsAffected,
                ErrorNumber = result.Error == null ? (int?)null : result.Error.Number,
                ErrorSeverity = result.Error == null ? (byte?)null : result.Error.Severity,
                ErrorState = result.Error == null ? (byte?)null : result.Error.State,
                ErrorLine = result.ErrorLine,
                ErrorBatchNumber = result.ErrorBatchNumber,
                ErrorProcedure = result.Error == null ? null : result.Error.Procedure,
                ErrorMessage = result.Error == null ? null : result.Error.Message,
                TransactionOutcome = result.TransactionOutcome,
                SkipReason = result.SkipReason
            };
        }

        /// <summary>
        /// Whether the scripts ran against a database restored with the tool in this application session (for example a
        /// test copy): Succeeded / Failed, else NotApplicable.
        /// </summary>
        internal static string RestoreStatusOf(SessionState session, ExecutionPlan plan)
        {
            if (session == null || plan == null || !session.LastRestoreStatus.HasValue
                || !string.Equals(session.LastRestoreDatabase, plan.DatabaseName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(session.LastRestoreServer, plan.ServerName, StringComparison.OrdinalIgnoreCase))
            {
                return "NotApplicable";
            }

            return session.LastRestoreStatus.Value == RestoreStatus.Succeeded ? "Succeeded" : "Failed";
        }

        /// <summary>State of one running session: results, log, progress and persistence.</summary>
        private sealed class SessionRun
        {
            private readonly ScriptExecutionService _owner;
            private readonly IProgress<ExecutionProgress> _progress;
            private readonly List<ExecutionLogRecord> _log = new List<ExecutionLogRecord>();
            private readonly object _logSync = new object();
            private int _flushedLogEntries;

            public SessionRun(ScriptExecutionService owner, ExecutionPlan plan, IProgress<ExecutionProgress> progress)
            {
                _owner = owner;
                _progress = progress;
                Plan = plan;
                Id = Guid.NewGuid();
                StartedUtc = owner._clock.UtcNow;
                Results = plan.Scripts.Select(s => new ScriptRunResult
                {
                    Sequence = s.Sequence,
                    RelativePath = s.RelativePath,
                    ScriptName = s.ScriptName,
                    LocalPath = s.LocalPath,
                    Sha256 = s.Sha256,
                    GitBlobSha = s.GitBlobSha,
                    LocalState = s.LocalState,
                    BatchCount = s.BatchCount
                }).ToList();
            }

            public Guid Id { get; }
            public ExecutionPlan Plan { get; }
            public DateTime StartedUtc { get; }
            public List<ScriptRunResult> Results { get; }
            public bool HistoryStarted { get; set; }

            /// <summary>The backup before execution (null when none was requested).</summary>
            public BackupResult Backup { get; set; }

            /// <summary>The backup completed and its verification did not fail.</summary>
            public bool BackupUsable => Backup != null && Backup.Succeeded && Backup.Verification != BackupVerificationStatus.Failed;
            public string HistoryError { get; private set; }
            public int CompletedScripts { get; set; }
            public int CompletedBatches { get; set; }

            public IReadOnlyList<ExecutionLogRecord> LogEntries
            {
                get
                {
                    lock (_logSync)
                    {
                        return _log.ToList();
                    }
                }
            }

            public void Log(ExecutionLogLevel level, int? sequence, string message)
            {
                var entry = new ExecutionLogRecord { LoggedUtc = _owner._clock.UtcNow, Level = level, ScriptSequence = sequence, Message = message };
                lock (_logSync)
                {
                    _log.Add(entry);
                }

                if (_progress != null)
                {
                    _progress.Report(new ExecutionProgress { Kind = ExecutionProgressKind.Log, Log = entry, ExecutionSessionId = Id, TotalScripts = Results.Count, CompletedScripts = CompletedScripts });
                }
            }

            public void Report(ExecutionProgressKind kind, ScriptRunResult script)
            {
                if (_progress == null)
                {
                    return;
                }

                _progress.Report(new ExecutionProgress
                {
                    Kind = kind,
                    Script = script == null ? null : script.Clone(),
                    ExecutionSessionId = Id,
                    CompletedScripts = CompletedScripts,
                    TotalScripts = Results.Count,
                    CompletedBatches = CompletedBatches,
                    TotalBatches = Plan.TotalBatches
                });
            }

            public ExecutionSessionRecord ToRecord()
            {
                return new ExecutionSessionRecord
                {
                    ExecutionSessionId = Id,
                    ServerName = Plan.ServerName,
                    DataSource = Plan.DataSource,
                    DatabaseName = Plan.DatabaseName,
                    ConnectionProfileName = Plan.ProfileName,
                    IsProduction = Plan.IsProduction,
                    Environment = Plan.Environment.ToString(),
                    RepositoryFullName = Plan.RepositoryFullName,
                    BranchName = Plan.BranchName,
                    CommitSha = Plan.CommitSha,
                    ScriptFolderPath = Plan.ScriptFolderPath,
                    LocalFolder = Plan.LocalRoot,
                    RunMode = Plan.Request.Mode,
                    FailurePolicy = Plan.Request.FailurePolicy,
                    TransactionMode = Plan.Request.TransactionMode,
                    CommandTimeoutSeconds = Plan.Request.CommandTimeoutSeconds,
                    TotalScripts = Results.Count,
                    OverallStatus = ExecutionOverallStatus.Running,
                    ExecutedBy = _owner._currentUser.UserName,
                    MachineName = _owner._currentUser.MachineName,
                    AppVersion = _owner._appVersion,
                    StartedUtc = StartedUtc
                };
            }

            /// <summary>Saves a script result and the log so far. History problems never stop the execution.</summary>
            public async Task SaveScriptAsync(ScriptRunResult result, PlannedScript script)
            {
                if (!HistoryStarted)
                {
                    return;
                }

                try
                {
                    await _owner._history.SaveScriptAsync(Id, ToRecord(result), CancellationToken.None).ConfigureAwait(false);
                    await FlushLogAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    RecordHistoryError(ex);
                }
            }

            public ExecutionSessionResult Complete(bool cancelled, DateTime completedUtc)
            {
                var outcome = new ExecutionSessionResult
                {
                    ExecutionSessionId = Id,
                    Plan = Plan,
                    Started = true,
                    StartedUtc = StartedUtc,
                    CompletedUtc = completedUtc,
                    Scripts = Results,
                    Backup = Backup
                };
                outcome.OverallStatus = DetermineOverallStatus(outcome.Passed, outcome.Failed, cancelled);
                if (Backup != null && !BackupUsable && outcome.OverallStatus == ExecutionOverallStatus.NoScripts)
                {
                    // Nothing ran because the backup before execution did not complete.
                    outcome.OverallStatus = ExecutionOverallStatus.Failed;
                }

                outcome.Message = string.Format(CultureInfo.CurrentCulture, "Execution {0}: {1} passed, {2} failed, {3} skipped of {4} script(s) in {5}.",
                    Describe(outcome.OverallStatus), outcome.Passed, outcome.Failed, outcome.Skipped, Results.Count, FormatHelper.FormatDuration(outcome.Duration));
                return outcome;
            }

            public async Task FinishHistoryAsync(ExecutionSessionResult outcome)
            {
                outcome.BackupStatus = Backup == null ? "NotRequested" : BackupUsable ? "Succeeded" : "Failed";
                outcome.RestoreStatus = RestoreStatusOf(_owner._session.GetSnapshot(), Plan);
                outcome.ExecutedBy = _owner._currentUser.UserName;
                outcome.MachineName = _owner._currentUser.MachineName;
                outcome.AppVersion = _owner._appVersion;
                if (HistoryStarted)
                {
                    try
                    {
                        await FlushLogAsync().ConfigureAwait(false);
                        await _owner._history.CompleteSessionAsync(new ExecutionSessionRecord
                        {
                            ExecutionSessionId = Id,
                            OverallStatus = outcome.OverallStatus,
                            PassedScripts = outcome.Passed,
                            FailedScripts = outcome.Failed,
                            SkippedScripts = outcome.Skipped,
                            StatusMessage = outcome.Message,
                            BackupStatus = outcome.BackupStatus,
                            BackupFile = Backup == null ? null : Backup.FilePath,
                            RestoreStatus = outcome.RestoreStatus,
                            CompletedUtc = outcome.CompletedUtc
                        }, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        RecordHistoryError(ex);
                    }
                }

                outcome.HistorySaved = HistoryStarted && HistoryError == null;
                outcome.HistoryError = HistoryError;
            }

            private async Task FlushLogAsync()
            {
                List<ExecutionLogRecord> pending;
                lock (_logSync)
                {
                    pending = _log.Skip(_flushedLogEntries).ToList();
                    _flushedLogEntries = _log.Count;
                }

                await _owner._history.AppendLogAsync(Id, pending, CancellationToken.None).ConfigureAwait(false);
            }

            private void RecordHistoryError(Exception ex)
            {
                if (HistoryError == null)
                {
                    HistoryError = "Saving the results to the application database failed: " + FirstLine(ex.Message);
                    _owner._logger.Warning(ex, "Saving execution results of session {SessionId} failed", Id);
                }
            }

            private static ScriptExecutionRecord ToRecord(ScriptRunResult result)
            {
                return ToScriptRecord(result);
            }

            private static string Describe(ExecutionOverallStatus status)
            {
                switch (status)
                {
                    case ExecutionOverallStatus.Success: return "succeeded";
                    case ExecutionOverallStatus.PartialSuccess: return "partially succeeded";
                    case ExecutionOverallStatus.Failed: return "failed";
                    case ExecutionOverallStatus.Cancelled: return "cancelled";
                    default: return "finished without executing scripts";
                }
            }
        }
    }
}
