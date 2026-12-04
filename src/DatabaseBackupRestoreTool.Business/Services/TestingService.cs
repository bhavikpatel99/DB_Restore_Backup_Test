using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>The Script Testing module (Phase 8). See <see cref="ITestingService"/>.</summary>
    public sealed class TestingService : ITestingService
    {
        public const int MaxOutputPerTest = 200;
        private const int HistoryRows = 200;
        private const int MaxIssuesListed = 3;

        private readonly IActiveConnectionContext _activeConnection;
        private readonly IScriptWorkspaceService _workspace;
        private readonly ILocalScriptStore _store;
        private readonly ISqlScriptAnalyzer _analyzer;
        private readonly ISqlScriptExecutor _executor;
        private readonly ISqlObjectInspector _inspector;
        private readonly ISqlBackupOperations _serverOperations;
        private readonly IRestoreHistoryRepository _restoreHistory;
        private readonly ITestRunRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IProductionDetector _productionDetector;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly AppSettings _settings;
        private readonly string _appVersion;
        private readonly List<string> _localScripts = new List<string>();
        private readonly HashSet<TestPlan> _usedPlans = new HashSet<TestPlan>();
        private int _running;
        private TestRunResult _lastResult;

        public TestingService(
            IActiveConnectionContext activeConnection,
            IScriptWorkspaceService workspace,
            ILocalScriptStore store,
            ISqlScriptAnalyzer analyzer,
            ISqlScriptExecutor executor,
            ISqlObjectInspector inspector,
            ISqlBackupOperations serverOperations,
            IRestoreHistoryRepository restoreHistory,
            ITestRunRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IProductionDetector productionDetector,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger,
            AppSettings settings,
            AppRuntimeInfo runtime = null)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _workspace = Guard.NotNull(workspace, nameof(workspace));
            _store = Guard.NotNull(store, nameof(store));
            _analyzer = Guard.NotNull(analyzer, nameof(analyzer));
            _executor = Guard.NotNull(executor, nameof(executor));
            _inspector = Guard.NotNull(inspector, nameof(inspector));
            _serverOperations = Guard.NotNull(serverOperations, nameof(serverOperations));
            _restoreHistory = Guard.NotNull(restoreHistory, nameof(restoreHistory));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<TestingService>();
            _settings = Guard.NotNull(settings, nameof(settings));
            _appVersion = runtime == null ? null : runtime.Version;
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        public TestRunResult LastResult => Volatile.Read(ref _lastResult);

        // ------------------------------------------------------------------ target

        public async Task<OperationResult<TestingTarget>> LoadAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<TestingTarget>.Failure("No database connection is active. Connect to the server in Database Connections first.");
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                BackupServerInfo server = await _serverOperations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
                IReadOnlyList<BackupDatabaseItem> databases = await _serverOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                var target = new TestingTarget { ServerName = server.ServerName };
                Dictionary<string, RestoreHistoryRecord> restores = await LastRestoresAsync(server.ServerName, target, cancellationToken).ConfigureAwait(false);
                SessionState session = _session.GetSnapshot();
                var items = new List<TestDatabaseItem>();
                foreach (BackupDatabaseItem database in databases.Where(d => !d.IsSystem && !IsRefused(d.Name)))
                {
                    ProductionAssessment production = _productionDetector.AssessDatabase(connection.Settings, database.Name);
                    RestoreHistoryRecord restore;
                    restores.TryGetValue(database.Name, out restore);
                    items.Add(new TestDatabaseItem
                    {
                        Name = database.Name,
                        State = database.State,
                        IsProduction = production.IsProduction,
                        ProductionReason = production.IsProduction ? production.Describe() : null,
                        IsConnected = string.Equals(database.Name, connection.DatabaseName, StringComparison.OrdinalIgnoreCase),
                        LastRestore = restore,
                        RestoredThisSession = session.LastRestoreStatus == RestoreStatus.Succeeded
                                              && string.Equals(session.LastRestoreDatabase, database.Name, StringComparison.OrdinalIgnoreCase)
                                              && string.Equals(session.LastRestoreServer, server.ServerName, StringComparison.OrdinalIgnoreCase)
                    });
                }

                target.Databases = items;
                TestDatabaseItem preferred = items.FirstOrDefault(d => d.RestoredThisSession && d.IsOnline)
                                             ?? items.Where(d => d.LastRestore != null && d.IsOnline && !d.IsProduction).OrderByDescending(d => d.LastRestore.StartedUtc).FirstOrDefault()
                                             ?? items.FirstOrDefault(d => d.IsConnected && d.IsOnline && !d.IsProduction)
                                             ?? items.FirstOrDefault(d => d.IsOnline && !d.IsProduction)
                                             ?? items.FirstOrDefault(d => d.IsConnected);
                target.DefaultDatabase = preferred == null ? null : preferred.Name;
                return OperationResult<TestingTarget>.Success(target);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the test databases failed");
                return OperationResult<TestingTarget>.Failure("The server could not be queried: " + FirstLine(ex.Message));
            }
        }

        private async Task<Dictionary<string, RestoreHistoryRecord>> LastRestoresAsync(string serverName, TestingTarget target, CancellationToken cancellationToken)
        {
            var restores = new Dictionary<string, RestoreHistoryRecord>(StringComparer.OrdinalIgnoreCase);
            if (!_appDatabase.IsConfigured)
            {
                target.RestoreHistoryNote = "Restores done with the tool are not known because the application database is not configured.";
                return restores;
            }

            try
            {
                foreach (RestoreHistoryRecord record in await _restoreHistory.ListAsync(serverName, null, HistoryRows, cancellationToken).ConfigureAwait(false))
                {
                    if (record.Status == RestoreStatus.Succeeded && record.WithRecovery && !restores.ContainsKey(record.TargetDatabaseName))
                    {
                        restores[record.TargetDatabaseName] = record;
                    }
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                target.RestoreHistoryNote = "The restore history could not be read: " + FirstLine(ex.Message);
                _logger.Warning(ex, "Reading the restore history failed");
            }

            return restores;
        }

        /// <summary>System databases and the tool's own application database are never tested.</summary>
        private bool IsRefused(string databaseName)
        {
            if (RestorePathRules.IsSystemDatabase(databaseName))
            {
                return true;
            }

            string server, appDatabase;
            _appDatabase.GetTarget(out server, out appDatabase);
            return !string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, databaseName, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------ scripts

        public async Task<IReadOnlyList<TestScriptItem>> ListScriptsAsync(CancellationToken cancellationToken)
        {
            ScriptWorkspace workspace = _workspace.Current;
            List<string> local;
            lock (_localScripts)
            {
                local = _localScripts.ToList();
            }

            return await Task.Run(() =>
            {
                var items = new List<TestScriptItem>();
                if (workspace != null && !workspace.ManifestMismatch)
                {
                    foreach (ScriptFileInfo file in workspace.Files.Where(f => f.LocalExists))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        items.Add(Describe(new TestScriptItem
                        {
                            Path = file.RelativePath,
                            FileName = file.FileName,
                            LocalPath = file.LocalFullPath ?? PathHelper.CombineWithinRoot(workspace.LocalRoot, file.RelativePath),
                            Source = TestScriptSource.Repository
                        }, workspace.LocalRoot, file.RelativePath));
                    }
                }

                foreach (string path in local)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    items.Add(Describe(new TestScriptItem { Path = path, FileName = Path.GetFileName(path), LocalPath = path, Source = TestScriptSource.Local },
                        Path.GetDirectoryName(path), Path.GetFileName(path)));
                }

                return (IReadOnlyList<TestScriptItem>)items;
            }, cancellationToken).ConfigureAwait(false);
        }

        private TestScriptItem Describe(TestScriptItem item, string root, string relativePath)
        {
            try
            {
                string text = ReadText(root, relativePath).Key;
                item.IsTestScript = item.Source == TestScriptSource.Local || TestScriptParser.IsTestScript(item.Path, text);
                foreach (string line in text.Split('\n'))
                {
                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("--", StringComparison.Ordinal))
                    {
                        string comment = trimmed.Substring(2).TrimStart();
                        if (comment.StartsWith("@test", StringComparison.OrdinalIgnoreCase))
                        {
                            item.CaseCount++;
                        }
                        else if (comment.StartsWith("@expect", StringComparison.OrdinalIgnoreCase))
                        {
                            item.ExpectationCount++;
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is InvalidDataException)
            {
                item.Problem = "Cannot be read: " + ex.Message;
            }

            return item;
        }

        public IReadOnlyList<string> AddLocalScripts(IEnumerable<string> filePaths)
        {
            var problems = new List<string>();
            foreach (string path in filePaths ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(path) || !string.Equals(Path.GetExtension(path), ".sql", StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add(path + ": only .sql files can be added.");
                    continue;
                }

                string full = Path.GetFullPath(path);
                if (!File.Exists(full))
                {
                    problems.Add(full + " does not exist.");
                    continue;
                }

                if (new FileInfo(full).Length > ScriptWorkspaceService.MaxScriptBytes)
                {
                    problems.Add(full + " is too large.");
                    continue;
                }

                lock (_localScripts)
                {
                    if (!_localScripts.Contains(full, StringComparer.OrdinalIgnoreCase))
                    {
                        _localScripts.Add(full);
                    }
                }
            }

            return problems;
        }

        public void RemoveLocalScript(string filePath)
        {
            lock (_localScripts)
            {
                _localScripts.RemoveAll(p => string.Equals(p, filePath, StringComparison.OrdinalIgnoreCase));
            }
        }

        private KeyValuePair<string, string> ReadText(string root, string relativePath)
        {
            byte[] content = _store.ReadFile(root, relativePath, ScriptWorkspaceService.MaxScriptBytes);
            return new KeyValuePair<string, string>(TextFileDecoder.Decode(content).Text, GitBlobHasher.ComputeSha256(content));
        }

        public async Task<OperationResult<IReadOnlyList<ProcedureInfo>>> ListProceduresAsync(string databaseName, CancellationToken cancellationToken)
        {
            if (_activeConnection.Current == null)
            {
                return OperationResult<IReadOnlyList<ProcedureInfo>>.Failure("No database connection is active.");
            }

            if (string.IsNullOrWhiteSpace(databaseName) || IsRefused(databaseName))
            {
                return OperationResult<IReadOnlyList<ProcedureInfo>>.Failure("Select a test database.");
            }

            try
            {
                IReadOnlyList<ProcedureInfo> procedures = await _inspector.ListProceduresAsync(DatabaseConnectionString(databaseName), cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<ProcedureInfo>>.Success(procedures);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the procedures of {Database} failed", databaseName);
                return OperationResult<IReadOnlyList<ProcedureInfo>>.Failure("The procedures of " + databaseName + " could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ prepare

        public async Task<OperationResult<TestPlan>> PrepareAsync(TestRunRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<TestPlan>.Failure("No database connection is active. Connect to the server in Database Connections first.");
            }

            string databaseName = (request.DatabaseName ?? string.Empty).Trim();
            if (databaseName.Length == 0)
            {
                return OperationResult<TestPlan>.Failure("Select the test database.");
            }

            if (IsRefused(databaseName))
            {
                return OperationResult<TestPlan>.Failure(databaseName + " is a system database or the tool's own application database. Tests never run there.");
            }

            OperationResult<TestingTarget> loaded = await LoadAsync(cancellationToken).ConfigureAwait(false);
            if (!loaded.Succeeded)
            {
                return OperationResult<TestPlan>.Failure(loaded.Message);
            }

            TestDatabaseItem database = loaded.Value.Databases.FirstOrDefault(d => string.Equals(d.Name, databaseName, StringComparison.OrdinalIgnoreCase));
            if (database == null)
            {
                return OperationResult<TestPlan>.Failure("The database " + databaseName + " does not exist on " + loaded.Value.ServerName + " or is not visible to this login.");
            }

            if (!database.IsOnline)
            {
                return OperationResult<TestPlan>.Failure(database.Name + " is " + (database.State ?? "not online").ToLowerInvariant() + ". Tests need an online database.");
            }

            string refusal = await AuthorizeAsync(database.IsProduction, database.Name, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<TestPlan>.Failure(refusal);
            }

            if (database.IsProduction && request.Isolation == TestIsolationMode.Commit)
            {
                return OperationResult<TestPlan>.Failure(database.Name + " is a production database: tests against it always roll back their changes. Choose \"Roll back all changes\".");
            }

            ScriptWorkspace workspace = _workspace.Current;
            var plan = new TestPlan
            {
                Request = request,
                ServerName = loaded.Value.ServerName,
                DatabaseName = database.Name,
                IsProduction = database.IsProduction,
                ProductionReason = database.ProductionReason,
                Isolation = request.Isolation,
                RestoreHistoryId = database.LastRestore == null ? (long?)null : database.LastRestore.RestoreHistoryId,
                RestoreDescription = database.LastRestore != null
                    ? string.Format(CultureInfo.CurrentCulture, "restored with the tool on {0:g} from {1}", database.LastRestore.StartedUtc.ToLocalTime(), database.LastRestore.SourceFilePath)
                    : database.RestoredThisSession ? "restored with the tool in this session" : null,
                RepositoryFullName = workspace == null || workspace.Repository == null ? null : workspace.Repository.FullName,
                BranchName = workspace == null || workspace.Repository == null ? null : workspace.Repository.Settings.BranchName,
                CommitSha = workspace == null || workspace.Repository == null ? null : workspace.Repository.CommitSha
            };

            var warnings = new List<string>();
            int? major = await ServerMajorVersionAsync(cancellationToken).ConfigureAwait(false);
            IReadOnlyList<TestScriptItem> items = await ListScriptsAsync(cancellationToken).ConfigureAwait(false);
            List<TestScriptItem> chosen = request.Mode == ExecutionRunMode.RunAll
                ? items.Where(i => i.IsTestScript).ToList()
                : items.Where(i => request.ScriptPaths.Contains(i.Path, StringComparer.OrdinalIgnoreCase)).ToList();
            try
            {
                plan.Scripts = await Task.Run(() => chosen.Select(i => PlanScript(i, plan, major, workspace)).ToList(), cancellationToken).ConfigureAwait(false);
                plan.ExpectedObjects = request.CheckObjects
                    ? await Task.Run(() => ExpectedObjects(workspace, items, major, warnings), cancellationToken).ConfigureAwait(false)
                    : new List<ScriptObjectChange>();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is InvalidDataException)
            {
                return OperationResult<TestPlan>.Failure("A script could not be read: " + ex.Message);
            }

            plan.ProcedureTests = request.ProcedureTests.Select(p => PlanProcedure(p, plan)).ToList();

            if (database.IsProduction)
            {
                warnings.Insert(0, "PRODUCTION database (" + database.ProductionReason + "). Test scripts and procedure tests that could change data are not run; "
                                   + "everything else is rolled back. Restore a test copy (Database Restore) to test freely.");
            }
            else if (request.Isolation == TestIsolationMode.Commit)
            {
                warnings.Insert(0, "Changes made by the test scripts are KEPT in " + database.Name + " (procedure tests are still rolled back).");
            }

            if (database.LastRestore == null && !database.RestoredThisSession && !database.IsProduction)
            {
                warnings.Add(database.Name + " was not restored with this tool. Testing a restored copy keeps the original database untouched.");
            }

            if (request.Mode == ExecutionRunMode.RunAll && chosen.Count == 0)
            {
                warnings.Add("No test scripts were found: scripts in a test/tests folder, with \"test\" in the name, or with -- @test / -- @expect lines. Add local files if your tests are elsewhere.");
            }

            plan.Warnings = warnings;
            if (plan.RunnableCount == 0)
            {
                List<string> reasons = plan.Scripts.Where(s => s.SkipReason != null).Select(s => s.Item.FileName + ": " + s.SkipReason)
                    .Concat(plan.ProcedureTests.Where(p => p.SkipReason != null).Select(p => (p.Definition.Procedure == null ? "?" : p.Definition.Procedure.FullName) + ": " + p.SkipReason))
                    .Take(MaxIssuesListed).ToList();
                return OperationResult<TestPlan>.Failure(reasons.Count == 0
                    ? "Nothing to test: select test scripts, object checks or procedures."
                    : "Nothing can run. " + string.Join(" ", reasons));
            }

            _logger.Information("Prepared a test run on {Server}/{Database}: {Scripts} script(s), {Objects} expected object(s), {Procedures} procedure test(s), isolation {Isolation}",
                plan.ServerName, plan.DatabaseName, plan.Scripts.Count, plan.ExpectedObjects.Count, plan.ProcedureTests.Count, plan.Isolation);
            return OperationResult<TestPlan>.Success(plan);
        }

        private PlannedTestScript PlanScript(TestScriptItem item, TestPlan plan, int? major, ScriptWorkspace workspace)
        {
            var planned = new PlannedTestScript { Item = item };
            KeyValuePair<string, string> content = item.Source == TestScriptSource.Repository
                ? ReadText(workspace.LocalRoot, item.Path)
                : ReadText(Path.GetDirectoryName(item.Path), Path.GetFileName(item.Path));
            planned.Text = content.Key;
            planned.Sha256 = content.Value;
            planned.Analysis = _analyzer.Analyze(planned.Text, major);
            planned.Definition = TestScriptParser.Parse(planned.Analysis.Batches, Path.GetFileNameWithoutExtension(item.FileName));

            var warnings = new List<string>();
            List<SqlScriptIssue> issues = planned.Analysis.Issues.ToList();
            List<SqlScriptIssue> use = issues.Where(i => i.Kind == SqlScriptIssueKind.DatabaseContextChange).ToList();
            List<SqlScriptIssue> destructive = issues.Where(i => i.Kind == SqlScriptIssueKind.Destructive).ToList();
            List<SqlScriptIssue> invalid = issues.Where(i => i.Kind == SqlScriptIssueKind.Syntax || i.Kind == SqlScriptIssueKind.Lexical
                                                             || i.Kind == SqlScriptIssueKind.SqlCmdCommand || i.Kind == SqlScriptIssueKind.InvalidSeparator).ToList();
            if (use.Count > 0)
            {
                planned.SkipReason = "The script switches to another database (" + List(use) + "). Test scripts must run in the selected test database.";
            }
            else if (plan.IsProduction && destructive.Count > 0)
            {
                planned.SkipReason = "Destructive statements are never run against a production database: " + List(destructive);
            }
            else if (invalid.Count > 0)
            {
                planned.FailReason = "The script is not valid T-SQL: " + List(invalid);
            }
            else if (planned.Analysis.Batches.Count == 0)
            {
                planned.FailReason = "The script contains no statements.";
            }
            else if (planned.Definition.Problems.Count > 0)
            {
                planned.FailReason = "Test annotations not understood: " + string.Join(" ", planned.Definition.Problems.Take(MaxIssuesListed));
            }

            if (planned.SkipReason == null && destructive.Count > 0)
            {
                warnings.Add("Destructive statements (" + List(destructive) + ")" + (plan.Isolation == TestIsolationMode.RollBack ? "; their changes are rolled back." : "; their changes are KEPT."));
            }

            planned.Warnings = warnings;
            return planned;
        }

        /// <summary>
        /// Objects created by the downloaded (non-test) scripts, in execution order; objects dropped by a later script are
        /// not expected. Test scripts are excluded: their changes are rolled back.
        /// </summary>
        private List<ScriptObjectChange> ExpectedObjects(ScriptWorkspace workspace, IReadOnlyList<TestScriptItem> items, int? major, List<string> warnings)
        {
            var expected = new List<ScriptObjectChange>();
            if (workspace == null || workspace.ManifestMismatch || items.All(i => i.Source != TestScriptSource.Repository))
            {
                warnings.Add("No downloaded scripts: the object checks have nothing to compare with.");
                return expected;
            }

            foreach (TestScriptItem item in items.Where(i => i.Source == TestScriptSource.Repository && !i.IsTestScript && i.Problem == null))
            {
                SqlScriptAnalysis analysis = _analyzer.Analyze(ReadText(workspace.LocalRoot, item.Path).Key, major);
                foreach (ScriptObjectChange change in analysis.Objects)
                {
                    expected.RemoveAll(e => SameObject(e, change));
                    if (!change.Dropped)
                    {
                        expected.Add(change);
                    }
                }
            }

            return expected;
        }

        internal static bool SameObject(ScriptObjectChange a, ScriptObjectChange b)
        {
            bool sameKind = a.Type == b.Type || (IsObjectType(a.Type) && IsObjectType(b.Type));
            return sameKind
                   && string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(a.Schema ?? "dbo", b.Schema ?? "dbo", StringComparison.OrdinalIgnoreCase)
                   && string.Equals(a.ParentName, b.ParentName, StringComparison.OrdinalIgnoreCase)
                   && (a.ParentName == null || string.Equals(a.ParentSchema ?? "dbo", b.ParentSchema ?? "dbo", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tables, views, procedures, functions, sequences and synonyms share one name space per schema.</summary>
        private static bool IsObjectType(SqlObjectType type)
        {
            return type == SqlObjectType.Table || type == SqlObjectType.View || type == SqlObjectType.Procedure || type == SqlObjectType.Function
                   || type == SqlObjectType.Sequence || type == SqlObjectType.Synonym;
        }

        private static PlannedProcedureTest PlanProcedure(ProcedureTestDefinition definition, TestPlan plan)
        {
            var planned = new PlannedProcedureTest { Definition = definition };
            ProcedureInfo procedure = definition.Procedure;
            if (procedure == null)
            {
                planned.SkipReason = "No procedure selected.";
                return planned;
            }

            if (plan.IsProduction)
            {
                planned.SkipReason = "Procedures can change data, so they are not run against a production database. Test them on a restored copy.";
                return planned;
            }

            string problem;
            IReadOnlyList<ProcedureArgument> arguments = TestScriptParser.ParseArguments(definition.Arguments, out problem);
            if (arguments == null)
            {
                planned.SkipReason = "Arguments: " + problem;
                return planned;
            }

            ProcedureArgument unknown = arguments.FirstOrDefault(a => !procedure.Parameters.Any(p => string.Equals(p.Name, a.Name, StringComparison.OrdinalIgnoreCase)));
            if (unknown != null)
            {
                planned.SkipReason = unknown.Name + " is not a parameter of " + procedure.FullName + ".";
                return planned;
            }

            ProcedureParameterInfo table = procedure.Parameters.FirstOrDefault(p => p.IsReadOnly && arguments.Any(a => string.Equals(a.Name, p.Name, StringComparison.OrdinalIgnoreCase)));
            if (table != null)
            {
                planned.SkipReason = table.Name + " is a table-valued parameter; test it with a test script.";
                return planned;
            }

            List<ProcedureParameterInfo> missing = procedure.Parameters
                .Where(p => p.IsRequired && !arguments.Any(a => string.Equals(a.Name, p.Name, StringComparison.OrdinalIgnoreCase))).ToList();
            if (missing.Count > 0)
            {
                planned.SkipReason = "Needs a value for " + string.Join(", ", missing.Select(p => p.Name + " " + p.TypeName))
                                     + (missing.Any(p => p.HasDefault == null) ? " (the definition is not readable, so defaults are unknown)" : string.Empty) + ".";
                return planned;
            }

            planned.Arguments = arguments;
            return planned;
        }

        // ------------------------------------------------------------------ run

        /// <summary>RunTests; a production database also needs DBA and the policy. Null when allowed.</summary>
        private async Task<string> AuthorizeAsync(bool production, string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.RunTests, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.Testing, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        public async Task<TestRunResult> RunAsync(TestPlan plan, TestConfirmation confirmation, IProgress<TestProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            var run = new TestRunState(this, plan, progress);
            if (_activeConnection.Current == null)
            {
                return run.Refuse("No database connection is active.");
            }

            if (plan.IsProduction && plan.Isolation != TestIsolationMode.RollBack)
            {
                return run.Refuse("Tests against a production database always roll back their changes.");
            }

            string refusal = await AuthorizeAsync(plan.IsProduction, plan.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return run.Refuse(refusal);
            }

            if (plan.RequiresCommitConfirmation && (confirmation == null || !confirmation.ConfirmCommit))
            {
                return run.Refuse("Not confirmed: tick \"Keep the changes made by the tests\" to run without rolling back.");
            }

            lock (_usedPlans)
            {
                if (!_usedPlans.Add(plan))
                {
                    return run.Refuse("This test run has already been started. Prepare a new run.");
                }
            }

            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return run.Refuse("Tests are already running. Wait until they have finished.");
            }

            RaiseRunningChanged();
            try
            {
                return await RunPlanAsync(run, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private async Task<TestRunResult> RunPlanAsync(TestRunState run, CancellationToken cancellationToken)
        {
            TestPlan plan = run.Plan;
            string connectionString = DatabaseConnectionString(plan.DatabaseName);

            // The execution lock of the database: tests never overlap with script execution or another test run there.
            IDisposable executionLock;
            try
            {
                executionLock = await _executor.TryAcquireExecutionLockAsync(connectionString, SqlScriptExecutor.DefaultLockResource, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                return run.Refuse("Could not connect to " + plan.ServerName + "/" + plan.DatabaseName + ": " + FirstLine(ex.Message));
            }

            if (executionLock == null)
            {
                return run.Refuse("Scripts are being executed or tested on " + plan.DatabaseName + " (from this or another computer). Try again when that run has finished.");
            }

            using (executionLock)
            {
                await run.StartHistoryAsync().ConfigureAwait(false);
                await _audit.RecordAsync(AuditCategories.Testing, "TestRun", AuditOutcomes.Info, string.Format(CultureInfo.InvariantCulture,
                    "TestRun={0}; Server={1}; Database={2}; Production={3}; Isolation={4}; Scripts={5}; Objects={6}; Procedures={7}",
                    run.Result.TestRunId, plan.ServerName, plan.DatabaseName, plan.IsProduction, plan.Isolation, plan.Scripts.Count, plan.ExpectedObjects.Count,
                    plan.ProcedureTests.Count)).ConfigureAwait(false);
                run.Log("Testing " + plan.ServerName + "/" + plan.DatabaseName + (plan.IsProduction ? " (PRODUCTION)" : string.Empty)
                        + (plan.Isolation == TestIsolationMode.RollBack ? ", all changes rolled back." : ", changes of test scripts kept."));

                if (plan.Request.CheckObjects && plan.ExpectedObjects.Count > 0)
                {
                    await RunStepAsync(run, "Checking the objects created by the scripts...", () => CheckObjectsAsync(run, connectionString, cancellationToken), cancellationToken).ConfigureAwait(false);
                }

                if (plan.Request.CheckModules)
                {
                    await RunStepAsync(run, "Checking that procedures, views, functions and triggers compile...", () => CheckModulesAsync(run, connectionString, cancellationToken), cancellationToken).ConfigureAwait(false);
                }

                if (plan.Request.CheckReferences)
                {
                    await RunStepAsync(run, "Looking for references to missing objects...", () => CheckReferencesAsync(run, connectionString, cancellationToken), cancellationToken).ConfigureAwait(false);
                }

                foreach (PlannedTestScript script in plan.Scripts)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        run.SkipScript(script, "Cancelled before it ran.");
                        continue;
                    }

                    run.Step("Running " + script.Item.Path + "...");
                    await RunScriptAsync(run, script, connectionString, cancellationToken).ConfigureAwait(false);
                    await run.SaveHistoryAsync().ConfigureAwait(false);
                }

                foreach (PlannedProcedureTest procedure in plan.ProcedureTests)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        run.Add(ProcedureOutcome(procedure, TestStatus.Skipped, "Cancelled before it ran."));
                        continue;
                    }

                    run.Step("Testing " + (procedure.Definition.Procedure == null ? "?" : procedure.Definition.Procedure.FullName) + "...");
                    await RunProcedureAsync(run, procedure, connectionString, cancellationToken).ConfigureAwait(false);
                }

                await run.SaveHistoryAsync().ConfigureAwait(false);
            }

            return await FinishAsync(run, cancellationToken.IsCancellationRequested).ConfigureAwait(false);
        }

        private async Task RunStepAsync(TestRunState run, string message, Func<Task> step, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            run.Step(message);
            try
            {
                await step().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                run.Log("Cancelled.");
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                run.Add(new TestCaseOutcome
                {
                    Category = TestCategory.Module,
                    Name = message.TrimEnd('.'),
                    Status = TestStatus.Failed,
                    Expected = "the check runs",
                    Actual = FirstLine(ex.Message),
                    Error = new SqlServerMessage { Severity = 16, Message = ex.Message, Number = ex is SqlException ? ((SqlException)ex).Number : 0 },
                    Details = "The check could not run. The login may lack VIEW DEFINITION permission on the test database."
                });
            }

            await run.SaveHistoryAsync().ConfigureAwait(false);
        }

        private async Task CheckObjectsAsync(TestRunState run, string connectionString, CancellationToken cancellationToken)
        {
            DateTime started = _clock.UtcNow;
            IReadOnlyList<ObjectCheckResult> checks = await _inspector.CheckObjectsAsync(connectionString, run.Plan.ExpectedObjects, cancellationToken).ConfigureAwait(false);
            foreach (ObjectCheckResult check in checks)
            {
                ScriptObjectChange item = check.Object;
                string name = (item.Schema == null && item.Type != SqlObjectType.Schema && item.Type != SqlObjectType.DatabaseTrigger && item.Type != SqlObjectType.Index ? "dbo." : string.Empty)
                              + item.DisplayName;
                run.Add(new TestCaseOutcome
                {
                    Category = TestCategory.Object,
                    Name = Describe(item.Type) + " exists: " + name,
                    ObjectName = name,
                    Status = check.Exists ? TestStatus.Passed : TestStatus.Failed,
                    Expected = Describe(item.Type).ToLowerInvariant() + " exists",
                    Actual = check.Exists ? "exists (" + check.ActualType + ")" : check.ActualType == null ? "not found" : "found as " + check.ActualType,
                    StartedUtc = started,
                    Details = "Created by the downloaded scripts (line " + item.Line + ")."
                }, false);
            }

            run.Log(string.Format(CultureInfo.CurrentCulture, "{0} of {1} expected object(s) found.", checks.Count(c => c.Exists), checks.Count));
            run.ReportStepDone();
        }

        private async Task CheckModulesAsync(TestRunState run, string connectionString, CancellationToken cancellationToken)
        {
            DateTime started = _clock.UtcNow;
            IReadOnlyList<ModuleCheckResult> modules = await _inspector.ValidateModulesAsync(connectionString, cancellationToken).ConfigureAwait(false);
            foreach (ModuleCheckResult module in modules.Where(m => m.ErrorNumber.HasValue))
            {
                run.Add(new TestCaseOutcome
                {
                    Category = TestCategory.Module,
                    Name = "Compiles: " + module.Schema + "." + module.Name,
                    ObjectName = module.Schema + "." + module.Name,
                    Status = TestStatus.Failed,
                    Expected = "compiles against the current schema",
                    Actual = "error " + module.ErrorNumber + ": " + module.ErrorMessage,
                    StartedUtc = started,
                    Error = new SqlServerMessage { Number = module.ErrorNumber.Value, Severity = 16, Message = module.ErrorMessage },
                    Details = module.TypeDescription + " " + module.Schema + "." + module.Name + " no longer compiles (sys.dm_sql_referenced_entities)."
                }, false);
            }

            int valid = modules.Count(m => !m.ErrorNumber.HasValue);
            run.Add(new TestCaseOutcome
            {
                Category = TestCategory.Module,
                Name = valid == modules.Count ? "All procedures, views, functions and triggers compile" : "Other procedures, views, functions and triggers compile",
                Status = TestStatus.Passed,
                Expected = "compile",
                Actual = string.Format(CultureInfo.InvariantCulture, "{0} of {1} compile", valid, modules.Count),
                StartedUtc = started,
                Duration = _clock.UtcNow - started
            }, false);
            run.Log(string.Format(CultureInfo.CurrentCulture, "{0} of {1} module(s) compile.", valid, modules.Count));
            run.ReportStepDone();
        }

        private async Task CheckReferencesAsync(TestRunState run, string connectionString, CancellationToken cancellationToken)
        {
            DateTime started = _clock.UtcNow;
            IReadOnlyList<UnresolvedReference> references = await _inspector.FindUnresolvedReferencesAsync(connectionString, cancellationToken).ConfigureAwait(false);
            foreach (UnresolvedReference reference in references)
            {
                string referencing = reference.ReferencingSchema + "." + reference.ReferencingName;
                string referenced = (reference.ReferencedSchema == null ? string.Empty : reference.ReferencedSchema + ".") + reference.ReferencedName;
                run.Add(new TestCaseOutcome
                {
                    Category = TestCategory.Reference,
                    Name = "Reference: " + referencing + " -> " + referenced,
                    ObjectName = referencing,
                    Status = TestStatus.Warning,
                    Expected = referenced + " exists",
                    Actual = "not found",
                    StartedUtc = started,
                    Details = (reference.ReferencingType ?? "The module") + " " + referencing + " refers to " + referenced + ", which does not exist in " + run.Plan.DatabaseName
                              + ". It fails when that statement runs, unless the object is created at run time."
                }, false);
            }

            if (references.Count == 0)
            {
                run.Add(new TestCaseOutcome
                {
                    Category = TestCategory.Reference,
                    Name = "All references of procedures, views, functions and triggers resolve",
                    Status = TestStatus.Passed,
                    Expected = "no references to missing objects",
                    Actual = "none found",
                    StartedUtc = started,
                    Duration = _clock.UtcNow - started
                }, false);
            }

            run.Log(references.Count == 0 ? "No references to missing objects." : references.Count + " reference(s) to missing objects.");
            run.ReportStepDone();
        }

        private async Task RunScriptAsync(TestRunState run, PlannedTestScript script, string connectionString, CancellationToken cancellationToken)
        {
            if (script.SkipReason != null)
            {
                run.SkipScript(script, script.SkipReason);
                return;
            }

            if (script.FailReason != null)
            {
                foreach (TestCaseDefinition definition in script.Definition.Cases)
                {
                    run.Add(ScriptOutcome(script, definition, TestStatus.Failed, script.FailReason), false);
                }

                run.ReportStepDone();
                return;
            }

            bool rollBack = run.Plan.Isolation == TestIsolationMode.RollBack;
            ISqlExecutionConnection connection;
            try
            {
                connection = await _executor.OpenAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is OperationCanceledException)
            {
                foreach (TestCaseDefinition definition in script.Definition.Cases)
                {
                    run.Add(ScriptOutcome(script, definition, TestStatus.Failed, "Could not connect: " + FirstLine(ex.Message)), false);
                }

                run.ReportStepDone();
                return;
            }

            var messages = new List<string>();
            EventHandler<SqlServerMessage> onMessage = (sender, message) =>
            {
                lock (messages)
                {
                    if (messages.Count < MaxOutputPerTest)
                    {
                        messages.Add(message.Message);
                    }
                }
            };
            connection.MessageReceived += onMessage;
            var scriptNotes = new List<string>();
            try
            {
                if (rollBack)
                {
                    await connection.BeginTransactionAsync().ConfigureAwait(false);
                }

                // Setup batches (before the first @test).
                string setupFailure = null;
                foreach (TestBatch batch in script.Definition.Setup)
                {
                    BatchRun setup = await RunBatchAsync(connection, batch, run.Plan.Request.CommandTimeoutSeconds, messages, cancellationToken).ConfigureAwait(false);
                    AssertionResult failed = setup.Assertions.FirstOrDefault(a => !a.Passed);
                    if (failed != null || setup.Observation.Error != null && cancellationToken.IsCancellationRequested)
                    {
                        setupFailure = "Setup (line " + batch.Batch.StartLine + ") failed: " + (failed == null ? "cancelled" : failed.Actual);
                        break;
                    }

                    await CheckTransactionAsync(connection, rollBack, setup.Observation.Succeeded, scriptNotes).ConfigureAwait(false);
                }

                foreach (TestCaseDefinition definition in script.Definition.Cases)
                {
                    if (setupFailure != null)
                    {
                        run.Add(ScriptOutcome(script, definition, TestStatus.Failed, setupFailure), false);
                        continue;
                    }

                    if (cancellationToken.IsCancellationRequested)
                    {
                        run.Add(ScriptOutcome(script, definition, TestStatus.Skipped, "Cancelled before it ran."), false);
                        continue;
                    }

                    run.Add(await RunCaseAsync(connection, script, definition, rollBack, run.Plan.Request.CommandTimeoutSeconds, messages, scriptNotes, cancellationToken).ConfigureAwait(false), false);
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                run.Log(script.Item.Path + ": " + FirstLine(ex.Message));
            }
            finally
            {
                connection.MessageReceived -= onMessage;
                if (rollBack)
                {
                    if (!await connection.RollbackAsync().ConfigureAwait(false))
                    {
                        run.Log(script.Item.Path + ": the connection broke; SQL Server rolls back the open transaction.");
                    }
                }
                else
                {
                    try
                    {
                        await connection.CommitAsync().ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                    {
                        run.Log(script.Item.Path + ": committing failed: " + FirstLine(ex.Message));
                    }
                }

                connection.Dispose();
            }

            foreach (string note in scriptNotes)
            {
                run.Log(script.Item.Path + ": " + note);
            }

            run.ReportStepDone();
        }

        private async Task<TestCaseOutcome> RunCaseAsync(ISqlExecutionConnection connection, PlannedTestScript script, TestCaseDefinition definition, bool rollBack,
            int timeoutSeconds, List<string> messages, List<string> scriptNotes, CancellationToken cancellationToken)
        {
            var outcome = ScriptOutcome(script, definition, TestStatus.Passed, null);
            outcome.StartedUtc = _clock.UtcNow;
            var assertions = new List<AssertionResult>();
            var notes = new List<string>();
            var output = new List<string>();
            DateTime started = _clock.UtcNow;
            for (int index = 0; index < definition.Batches.Count; index++)
            {
                TestBatch batch = definition.Batches[index];
                BatchRun result = await RunBatchAsync(connection, batch, timeoutSeconds, messages, cancellationToken).ConfigureAwait(false);
                assertions.AddRange(result.Assertions);
                output.AddRange(result.Observation.Messages);
                if (result.Observation.ResultSets.Count > 0)
                {
                    outcome.LastResultSet = result.Observation.ResultSets[result.Observation.ResultSets.Count - 1];
                }

                if (result.Observation.Error != null && result.Assertions.Any(a => !a.Passed))
                {
                    outcome.Error = result.Observation.Error;
                    outcome.ErrorLine = batch.Batch.ToScriptLine(result.Observation.Error.LineNumber);
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    notes.Add("Cancelled.");
                    break;
                }

                string transactionNote = await CheckTransactionAsync(connection, rollBack, result.Observation.Succeeded, scriptNotes).ConfigureAwait(false);
                if (transactionNote != null)
                {
                    notes.Add(transactionNote);
                }

                if (result.Assertions.Any(a => !a.Passed))
                {
                    int remaining = definition.Batches.Count - index - 1;
                    if (remaining > 0)
                    {
                        notes.Add(remaining + " later batch(es) of this test were not run.");
                    }

                    break;
                }
            }

            outcome.Duration = _clock.UtcNow - started;
            outcome.Assertions = assertions;
            outcome.Output = output;
            AssertionResult firstFailure = assertions.FirstOrDefault(a => !a.Passed);
            if (cancellationToken.IsCancellationRequested && firstFailure == null && assertions.Count == 0)
            {
                outcome.Status = TestStatus.Skipped;
                outcome.Expected = outcome.Actual = null;
                notes.Insert(0, "Cancelled before it ran.");
            }
            else if (firstFailure != null || cancellationToken.IsCancellationRequested)
            {
                outcome.Status = TestStatus.Failed;
                outcome.Expected = firstFailure == null ? "completes" : firstFailure.Expected;
                outcome.Actual = firstFailure == null ? "cancelled" : firstFailure.Actual;
                if (firstFailure != null && outcome.ErrorLine == null)
                {
                    outcome.ErrorLine = firstFailure.Line;
                }
            }
            else
            {
                outcome.Status = notes.Any(n => n.StartsWith("WARNING", StringComparison.Ordinal)) ? TestStatus.Warning : TestStatus.Passed;
                outcome.Expected = assertions.Count == 0 ? "no error" : assertions.Count == 1 ? assertions[0].Expected : assertions.Count + " expectations";
                outcome.Actual = assertions.Count == 0 ? "no error" : assertions.Count == 1 ? assertions[0].Actual : "all met";
            }

            outcome.Details = BuildDetails(outcome, notes);
            return outcome;
        }

        private sealed class BatchRun
        {
            public BatchObservation Observation { get; set; }
            public IReadOnlyList<AssertionResult> Assertions { get; set; }
        }

        private static async Task<BatchRun> RunBatchAsync(ISqlExecutionConnection connection, TestBatch batch, int timeoutSeconds, List<string> messages, CancellationToken cancellationToken)
        {
            lock (messages)
            {
                messages.Clear();
            }

            SqlBatchOutcome outcome = null;
            for (int repeat = 0; repeat < Math.Max(1, batch.Batch.RepeatCount); repeat++)
            {
                outcome = await connection.ExecuteBatchAsync(batch.Batch.Text, timeoutSeconds, cancellationToken).ConfigureAwait(false);
                if (!outcome.Succeeded)
                {
                    break;
                }
            }

            List<string> output;
            lock (messages)
            {
                output = messages.ToList();
            }

            var observation = new BatchObservation
            {
                Succeeded = outcome.Succeeded,
                Error = outcome.Error,
                Errors = outcome.Errors,
                ResultSets = outcome.ResultSetSamples,
                ResultSetCount = outcome.ResultSets,
                RowsAffected = outcome.RowsAffected,
                Messages = output
            };
            return new BatchRun { Observation = observation, Assertions = TestExpectationEvaluator.Evaluate(batch.Expectations, observation, batch.Batch.StartLine) };
        }

        /// <summary>
        /// In rollback mode the test transaction must stay open. A doomed transaction is rolled back and restarted; when the
        /// script itself committed or rolled back, a new transaction is started and a warning is returned.
        /// </summary>
        private static async Task<string> CheckTransactionAsync(ISqlExecutionConnection connection, bool rollBack, bool batchSucceeded, List<string> scriptNotes)
        {
            if (!rollBack)
            {
                return null;
            }

            SqlBatchOutcome state = await connection.ExecuteBatchAsync("SELECT XACT_STATE(), @@TRANCOUNT;", 30, CancellationToken.None).ConfigureAwait(false);
            if (!state.Succeeded || state.ResultSetSamples.Count == 0 || state.ResultSetSamples[0].Rows.Count == 0)
            {
                return null;
            }

            string[] row = state.ResultSetSamples[0].Rows[0];
            int xactState = int.Parse(row[0], CultureInfo.InvariantCulture);
            int tranCount = int.Parse(row[1], CultureInfo.InvariantCulture);
            if (xactState == -1)
            {
                await connection.RollbackAsync().ConfigureAwait(false);
                await connection.BeginTransactionAsync().ConfigureAwait(false);
                const string Doomed = "The error doomed the test transaction; it was rolled back and the following tests of this script start from a clean state.";
                scriptNotes.Add(Doomed);
                return Doomed;
            }

            if (tranCount == 0)
            {
                await connection.BeginTransactionAsync().ConfigureAwait(false);
                if (batchSucceeded)
                {
                    const string Ended = "WARNING: the script ended the test transaction itself (COMMIT or ROLLBACK). Changes made before that may have been kept.";
                    scriptNotes.Add(Ended);
                    return Ended;
                }

                const string RolledBack = "The error rolled back the test transaction; the following tests of this script start from a clean state.";
                scriptNotes.Add(RolledBack);
                return RolledBack;
            }

            return null;
        }

        private async Task RunProcedureAsync(TestRunState run, PlannedProcedureTest test, string connectionString, CancellationToken cancellationToken)
        {
            if (test.SkipReason != null)
            {
                run.Add(ProcedureOutcome(test, TestStatus.Skipped, test.SkipReason));
                return;
            }

            ProcedureTestDefinition definition = test.Definition;
            DateTime started = _clock.UtcNow;
            ProcedureCallResult call = await _inspector.ExecuteProcedureAsync(connectionString, definition.Procedure, test.Arguments, run.Plan.Request.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
            var assertions = new List<AssertionResult>();
            if (definition.ExpectedError.HasValue)
            {
                bool matches = !call.Succeeded && !call.Cancelled && (definition.ExpectedError.Value == 0 || call.Errors.Any(e => e.Number == definition.ExpectedError.Value));
                assertions.Add(new AssertionResult
                {
                    Passed = matches,
                    Description = "Fails with an error",
                    Expected = definition.ExpectedError.Value == 0 ? "an error" : "error " + definition.ExpectedError.Value.ToString(CultureInfo.InvariantCulture),
                    Actual = call.Succeeded ? "no error" : TestExpectationEvaluator.DescribeError(call.Error)
                });
            }
            else
            {
                assertions.Add(new AssertionResult
                {
                    Passed = call.Succeeded,
                    Description = "Completes without an error",
                    Expected = "no error",
                    Actual = call.Succeeded ? "no error" : TestExpectationEvaluator.DescribeError(call.Error)
                });
                if (call.Succeeded && definition.ExpectedRows.HasValue)
                {
                    SqlResultSetSample last = call.ResultSets.LastOrDefault();
                    assertions.Add(new AssertionResult
                    {
                        Passed = last != null && last.RowCount == definition.ExpectedRows.Value,
                        Description = "Rows of the last result set",
                        Expected = "rows = " + definition.ExpectedRows.Value.ToString(CultureInfo.InvariantCulture),
                        Actual = last == null ? "no result set" : "rows = " + last.RowCount.ToString(CultureInfo.InvariantCulture)
                    });
                }

                if (call.Succeeded && definition.ExpectedReturnValue.HasValue)
                {
                    assertions.Add(new AssertionResult
                    {
                        Passed = call.ReturnValue == definition.ExpectedReturnValue,
                        Description = "Return value",
                        Expected = "RETURN " + definition.ExpectedReturnValue.Value.ToString(CultureInfo.InvariantCulture),
                        Actual = "RETURN " + (call.ReturnValue.HasValue ? call.ReturnValue.Value.ToString(CultureInfo.InvariantCulture) : "NULL")
                    });
                }
            }

            AssertionResult failure = assertions.FirstOrDefault(a => !a.Passed);
            var notes = new List<string>();
            if (call.TransactionEndedByProcedure)
            {
                notes.Add("WARNING: the procedure committed or rolled back the test transaction itself; its changes may have been kept.");
            }

            var outcome = ProcedureOutcome(test, call.Cancelled ? TestStatus.Failed : failure != null ? TestStatus.Failed : notes.Count > 0 ? TestStatus.Warning : TestStatus.Passed, null);
            outcome.StartedUtc = started;
            outcome.Duration = call.Duration;
            outcome.Assertions = assertions;
            outcome.Error = call.Succeeded ? null : call.Error;
            outcome.Expected = failure != null ? failure.Expected : assertions.Count == 1 ? assertions[0].Expected : string.Join(", ", assertions.Select(a => a.Expected));
            outcome.Actual = failure != null ? failure.Actual : assertions.Count == 1 ? assertions[0].Actual : string.Join(", ", assertions.Select(a => a.Actual));
            outcome.Output = call.Messages.Select(m => m.Message).Take(MaxOutputPerTest).ToList();
            outcome.LastResultSet = call.ResultSets.LastOrDefault();
            if (call.OutputValues.Count > 0)
            {
                notes.Add("Output parameters: " + string.Join(", ", call.OutputValues.Select(o => o.Key + " = " + (o.Value ?? "NULL"))));
            }

            if (call.ReturnValue.HasValue && !definition.ExpectedReturnValue.HasValue)
            {
                notes.Add("RETURN " + call.ReturnValue.Value.ToString(CultureInfo.InvariantCulture));
            }

            notes.Add("Executed in a transaction that was rolled back.");
            outcome.Details = BuildDetails(outcome, notes);
            run.Add(outcome);
        }

        private TestCaseOutcome ScriptOutcome(PlannedTestScript script, TestCaseDefinition definition, TestStatus status, string reason)
        {
            var outcome = new TestCaseOutcome
            {
                Category = TestCategory.Script,
                Name = definition.Name,
                ObjectName = script.Item.FileName,
                ScriptPath = script.Item.Path,
                FileSha256 = script.Sha256,
                Status = status,
                ErrorLine = status == TestStatus.Failed && reason != null ? definition.Line : (int?)null
            };
            if (reason != null)
            {
                outcome.Expected = status == TestStatus.Skipped ? null : "runs";
                outcome.Actual = reason;
                outcome.Details = reason;
            }

            return outcome;
        }

        private static TestCaseOutcome ProcedureOutcome(PlannedProcedureTest test, TestStatus status, string reason)
        {
            ProcedureTestDefinition definition = test.Definition;
            string name = definition.Procedure == null ? "?" : definition.Procedure.FullName;
            var outcome = new TestCaseOutcome
            {
                Category = TestCategory.Procedure,
                Name = "EXEC " + name + (string.IsNullOrWhiteSpace(definition.Arguments) ? string.Empty : " " + definition.Arguments.Trim()),
                ObjectName = name,
                Status = status
            };
            if (reason != null)
            {
                outcome.Actual = reason;
                outcome.Details = reason;
            }

            return outcome;
        }

        internal static string BuildDetails(TestCaseOutcome outcome, IEnumerable<string> notes)
        {
            var text = new StringBuilder();
            foreach (AssertionResult assertion in outcome.Assertions)
            {
                text.Append(assertion.Passed ? "PASS  " : "FAIL  ")
                    .Append(assertion.Line > 0 ? "line " + assertion.Line.ToString(CultureInfo.InvariantCulture) + ": " : string.Empty)
                    .Append(assertion.Description).Append(" - expected ").Append(assertion.Expected).Append(", actual ").Append(assertion.Actual).AppendLine();
            }

            foreach (string note in notes)
            {
                text.AppendLine(note);
            }

            foreach (string line in outcome.Output.Take(20))
            {
                text.Append("Output: ").AppendLine(line);
            }

            return text.ToString().TrimEnd();
        }

        // ------------------------------------------------------------------ finish and history

        private async Task<TestRunResult> FinishAsync(TestRunState run, bool cancelled)
        {
            TestRunResult result = run.Result;
            result.Results = run.Outcomes;
            result.Duration = _clock.UtcNow - result.StartedUtc;
            result.Status = cancelled ? ExecutionOverallStatus.Cancelled
                : result.Results.Count == 0 || result.Results.All(r => r.Status == TestStatus.Skipped) ? ExecutionOverallStatus.NoScripts
                : result.Failed == 0 ? ExecutionOverallStatus.Success
                : result.Passed + result.Warnings == 0 ? ExecutionOverallStatus.Failed
                : ExecutionOverallStatus.PartialSuccess;
            result.Message = string.Format(CultureInfo.CurrentCulture, "{0}: {1} passed, {2} failed, {3} warning(s), {4} skipped in {5}.",
                Describe(result.Status), result.Passed, result.Failed, result.Warnings, result.Skipped, FormatHelper.FormatDuration(result.Duration));
            run.Log(result.Message);
            await run.CompleteHistoryAsync().ConfigureAwait(false);
            result.Log = run.LogLines;
            await _audit.RecordAsync(AuditCategories.Testing, "TestRun", result.Status == ExecutionOverallStatus.Success ? AuditOutcomes.Success : AuditOutcomes.Failure,
                string.Format(CultureInfo.InvariantCulture, "TestRun={0}; Server={1}; Database={2}; Status={3}; Passed={4}; Failed={5}; Warnings={6}; Skipped={7}",
                    result.TestRunId, result.ServerName, result.DatabaseName, result.Status, result.Passed, result.Failed, result.Warnings, result.Skipped)).ConfigureAwait(false);
            _logger.Information("Test run {TestRun} on {Server}/{Database}: {Status}, {Passed} passed, {Failed} failed, {Warnings} warnings, {Skipped} skipped",
                result.TestRunId, result.ServerName, result.DatabaseName, result.Status, result.Passed, result.Failed, result.Warnings, result.Skipped);
            _session.Update(s => s.LastTestRunStatus = result.Status);
            Volatile.Write(ref _lastResult, result);
            return result;
        }

        public static string Describe(ExecutionOverallStatus status)
        {
            switch (status)
            {
                case ExecutionOverallStatus.Success: return "SUCCESS";
                case ExecutionOverallStatus.Failed: return "FAILED";
                case ExecutionOverallStatus.PartialSuccess: return "PARTIAL SUCCESS";
                case ExecutionOverallStatus.Cancelled: return "CANCELLED";
                case ExecutionOverallStatus.NoScripts: return "NO TESTS";
                default: return status.ToString().ToUpperInvariant();
            }
        }

        public static string Describe(SqlObjectType type)
        {
            switch (type)
            {
                case SqlObjectType.DatabaseTrigger: return "Database trigger";
                case SqlObjectType.Type: return "User-defined type";
                default: return type.ToString();
            }
        }

        public async Task<OperationResult<IReadOnlyList<TestRunRecord>>> ListRunsAsync(string databaseName, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<TestRunRecord>>.Failure("Test runs are not recorded because the application database is not configured.");
            }

            if (_activeConnection.Current == null)
            {
                return OperationResult<IReadOnlyList<TestRunRecord>>.Success(new TestRunRecord[0]);
            }

            try
            {
                BackupServerInfo server = await _serverOperations.GetServerInfoAsync(_activeConnection.BuildConnectionString(ConnectionPurpose.Work), cancellationToken).ConfigureAwait(false);
                IReadOnlyList<TestRunRecord> runs = await _history.ListAsync(server.ServerName, string.IsNullOrWhiteSpace(databaseName) ? null : databaseName, HistoryRows, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<TestRunRecord>>.Success(runs);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Reading the test runs failed");
                return OperationResult<IReadOnlyList<TestRunRecord>>.Failure("The test runs could not be read: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<TestRunDetail>> GetRunAsync(Guid testRunId, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<TestRunDetail>.Failure("Test runs are not recorded because the application database is not configured.");
            }

            try
            {
                TestRunDetail detail = await _history.GetAsync(testRunId, cancellationToken).ConfigureAwait(false);
                return detail == null ? OperationResult<TestRunDetail>.Failure("The test run was not found.") : OperationResult<TestRunDetail>.Success(detail);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Reading test run {TestRun} failed", testRunId);
                return OperationResult<TestRunDetail>.Failure("The test run could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ helpers

        private string DatabaseConnectionString(string databaseName)
        {
            return new SqlConnectionStringBuilder(_activeConnection.BuildConnectionString(ConnectionPurpose.Work)) { InitialCatalog = databaseName }.ConnectionString;
        }

        private async Task<int?> ServerMajorVersionAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection != null && connection.ServerInfo != null)
            {
                int? major = RestorePathRules.MajorVersion(connection.ServerInfo.ProductVersion);
                if (major.HasValue)
                {
                    return major;
                }
            }

            try
            {
                BackupServerInfo server = await _serverOperations.GetServerInfoAsync(_activeConnection.BuildConnectionString(ConnectionPurpose.Work), cancellationToken).ConfigureAwait(false);
                return RestorePathRules.MajorVersion(server.ProductVersion);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                return null;
            }
        }

        private static string List(IEnumerable<SqlScriptIssue> issues)
        {
            List<SqlScriptIssue> all = issues.ToList();
            string text = string.Join("; ", all.Take(MaxIssuesListed).Select(i => i.ToString()));
            return all.Count > MaxIssuesListed ? text + "; ..." : text;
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

        /// <summary>State of one run: results, progress, log and history.</summary>
        private sealed class TestRunState
        {
            private readonly TestingService _owner;
            private readonly IProgress<TestProgress> _progress;
            private readonly List<TestCaseOutcome> _outcomes = new List<TestCaseOutcome>();
            private readonly List<string> _log = new List<string>();
            private int _saved;
            private int _stepsDone;
            private bool _historyStarted;

            public TestRunState(TestingService owner, TestPlan plan, IProgress<TestProgress> progress)
            {
                _owner = owner;
                _progress = progress;
                Plan = plan;
                TotalSteps = plan.Scripts.Count + plan.ProcedureTests.Count
                             + (plan.Request.CheckObjects && plan.ExpectedObjects.Count > 0 ? 1 : 0) + (plan.Request.CheckModules ? 1 : 0) + (plan.Request.CheckReferences ? 1 : 0);
                Result = new TestRunResult
                {
                    TestRunId = Guid.NewGuid(),
                    Plan = plan,
                    ServerName = plan.ServerName,
                    DatabaseName = plan.DatabaseName,
                    StartedUtc = owner._clock.UtcNow,
                    ExecutedBy = owner._currentUser.UserName,
                    MachineName = owner._currentUser.MachineName,
                    AppVersion = owner._appVersion
                };
            }

            public TestPlan Plan { get; }
            public TestRunResult Result { get; }
            public int TotalSteps { get; }
            public IReadOnlyList<TestCaseOutcome> Outcomes => _outcomes;
            public IReadOnlyList<string> LogLines => _log;

            public TestRunResult Refuse(string message)
            {
                Result.Status = ExecutionOverallStatus.NoScripts;
                Result.Message = message;
                Log(message);
                Result.Log = _log;
                _owner._logger.Warning("Test run on {Database} not started: {Reason}", Plan.DatabaseName, message);
                return Result;
            }

            public void Log(string message)
            {
                _log.Add(_owner._clock.UtcNow.ToLocalTime().ToString("HH:mm:ss  ", CultureInfo.CurrentCulture) + message);
            }

            public void Step(string message)
            {
                Log(message);
                Report(message, null);
            }

            public void ReportStepDone()
            {
                _stepsDone++;
                Report(null, null);
            }

            /// <summary>Adds a result; <paramref name="isStep"/> counts it as a completed step (procedure tests).</summary>
            public void Add(TestCaseOutcome outcome, bool isStep = true)
            {
                outcome.Sequence = _outcomes.Count + 1;
                if (outcome.Details == null)
                {
                    outcome.Details = BuildDetails(outcome, new string[0]);
                }

                _outcomes.Add(outcome);
                if (isStep)
                {
                    _stepsDone++;
                }

                Report(null, outcome);
            }

            public void SkipScript(PlannedTestScript script, string reason)
            {
                foreach (TestCaseDefinition definition in script.Definition == null ? new[] { new TestCaseDefinition { Name = script.Item.FileName } } : script.Definition.Cases.ToArray())
                {
                    Add(_owner.ScriptOutcome(script, definition, TestStatus.Skipped, reason), false);
                }

                ReportStepDone();
            }

            private void Report(string message, TestCaseOutcome outcome)
            {
                if (_progress != null)
                {
                    _progress.Report(new TestProgress { Completed = Math.Min(_stepsDone, TotalSteps), Total = TotalSteps, Message = message, Result = outcome });
                }
            }

            public async Task StartHistoryAsync()
            {
                if (!_owner._appDatabase.IsConfigured)
                {
                    Result.HistoryError = "The run is not recorded because the application database is not configured.";
                    return;
                }

                try
                {
                    await _owner._history.StartAsync(new TestRunRecord
                    {
                        TestRunId = Result.TestRunId,
                        ServerName = Plan.ServerName,
                        DatabaseName = Plan.DatabaseName,
                        IsProduction = Plan.IsProduction,
                        IsolationMode = Plan.Isolation,
                        RunMode = Plan.Request.Mode,
                        RepositoryFullName = Plan.RepositoryFullName,
                        BranchName = Plan.BranchName,
                        CommitSha = Plan.CommitSha,
                        RestoreHistoryId = Plan.RestoreHistoryId,
                        TotalTests = Plan.ScriptTestCount + Plan.ProcedureTests.Count,
                        ExecutedBy = _owner._currentUser.UserName,
                        MachineName = _owner._currentUser.MachineName,
                        AppVersion = _owner._appVersion,
                        StartedUtc = Result.StartedUtc
                    }, CancellationToken.None).ConfigureAwait(false);
                    _historyStarted = true;
                }
                catch (Exception ex)
                {
                    Result.HistoryError = "The run could not be recorded in the application database: " + FirstLine(ex.Message);
                    _owner._logger.Warning(ex, "Recording the test run failed");
                }
            }

            public async Task SaveHistoryAsync()
            {
                if (!_historyStarted || _saved >= _outcomes.Count)
                {
                    return;
                }

                List<TestCaseOutcome> pending = _outcomes.Skip(_saved).ToList();
                try
                {
                    await _owner._history.SaveResultsAsync(Result.TestRunId, pending.Select(ToTestCaseRecord), CancellationToken.None).ConfigureAwait(false);
                    _saved += pending.Count;
                }
                catch (Exception ex)
                {
                    Result.HistoryError = "Results could not be saved in the application database: " + FirstLine(ex.Message);
                    _owner._logger.Warning(ex, "Saving test results failed");
                }
            }

            public async Task CompleteHistoryAsync()
            {
                await SaveHistoryAsync().ConfigureAwait(false);
                if (!_historyStarted)
                {
                    return;
                }

                try
                {
                    await _owner._history.CompleteAsync(Result.TestRunId, Result.Status, Result.Message, _owner._clock.UtcNow, CancellationToken.None).ConfigureAwait(false);
                    Result.HistorySaved = Result.HistoryError == null;
                }
                catch (Exception ex)
                {
                    Result.HistoryError = "The run result could not be saved in the application database: " + FirstLine(ex.Message);
                    _owner._logger.Warning(ex, "Completing the test run failed");
                }
            }
        }

        /// <summary>The history record of a test result (also used for reports of a run that was not saved).</summary>
        internal static TestCaseRecord ToTestCaseRecord(TestCaseOutcome outcome)
        {
            return new TestCaseRecord
            {
                Sequence = outcome.Sequence,
                Category = outcome.Category,
                TestName = outcome.Name,
                ObjectName = outcome.ObjectName,
                ScriptPath = outcome.ScriptPath,
                FileSha256 = outcome.FileSha256,
                Status = outcome.Status,
                Expected = outcome.Expected,
                Actual = outcome.Actual,
                StartedUtc = outcome.StartedUtc,
                DurationMs = outcome.Duration == TimeSpan.Zero ? (long?)null : (long)outcome.Duration.TotalMilliseconds,
                ErrorNumber = outcome.Error == null || outcome.Error.Number == 0 ? (int?)null : outcome.Error.Number,
                ErrorLine = outcome.ErrorLine,
                ErrorMessage = outcome.Error == null ? null : outcome.Error.Message,
                Details = outcome.Details
            };
        }
    }
}
