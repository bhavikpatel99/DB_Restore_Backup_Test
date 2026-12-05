using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Workspace with a fixed <see cref="Current"/>; only what the execution service uses.</summary>
    internal sealed class FakeWorkspaceService : IScriptWorkspaceService
    {
        public event EventHandler WorkspaceChanged { add { } remove { } }

        public ScriptWorkspace Current { get; set; }

        public IReadOnlyList<string> SelectedPaths => new string[0];

        public string GetLocalRoot() { return Current == null ? null : Current.LocalRoot; }

        public Task<OperationResult<ScriptWorkspace>> ScanAsync(CancellationToken cancellationToken) { return Task.FromResult(OperationResult<ScriptWorkspace>.Success(Current)); }

        public SyncPlan BuildPlan(ScriptWorkspace workspace) { throw new NotSupportedException(); }

        public Task<SyncResult> DownloadAsync(SyncPlan plan, SyncDecisions decisions, IProgress<SyncProgress> progress, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<OperationResult<ScriptPreview>> PreviewAsync(ScriptFileInfo file, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<OperationResult<ScriptComparison>> CompareAsync(ScriptFileInfo file, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public IReadOnlyList<string> SetSelection(IEnumerable<string> relativePaths) { throw new NotSupportedException(); }

        public Task<OperationResult<ScriptWorkspace>> SetExecutionOrderAsync(IReadOnlyList<string> orderedPaths, CancellationToken cancellationToken) { throw new NotSupportedException(); }
    }

    /// <summary>
    /// Records executed batches and simulates transactions. <see cref="Behavior"/> decides the outcome of each batch
    /// (default: success, one row affected).
    /// </summary>
    internal sealed class FakeSqlExecutor : ISqlScriptExecutor
    {
        public Func<string, FakeExecutionConnection, CancellationToken, SqlBatchOutcome> Behavior { get; set; }
        public bool LockAvailable { get; set; } = true;
        public Exception OpenFailure { get; set; }
        public int LocksAcquired { get; private set; }
        public int LocksReleased { get; private set; }
        public List<string> Batches { get; } = new List<string>();
        public List<string> Events { get; } = new List<string>();
        public List<FakeExecutionConnection> Connections { get; } = new List<FakeExecutionConnection>();
        public List<string> ConnectionStrings { get; } = new List<string>();

        public Task<ISqlExecutionConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            if (OpenFailure != null)
            {
                throw OpenFailure;
            }

            ConnectionStrings.Add(connectionString);
            var connection = new FakeExecutionConnection(this);
            Connections.Add(connection);
            Events.Add("OPEN");
            return Task.FromResult<ISqlExecutionConnection>(connection);
        }

        public Task<IDisposable> TryAcquireExecutionLockAsync(string connectionString, string resource, CancellationToken cancellationToken)
        {
            if (!LockAvailable)
            {
                return Task.FromResult<IDisposable>(null);
            }

            LocksAcquired++;
            Events.Add("LOCK");
            return Task.FromResult<IDisposable>(new Release(() => { LocksReleased++; Events.Add("UNLOCK"); }));
        }

        public static SqlBatchOutcome Success(long? rows = 1)
        {
            return new SqlBatchOutcome { Succeeded = true, RowsAffected = rows };
        }

        public static SqlBatchOutcome Error(int number, string message, int line = 1, byte severity = 16, string procedure = null)
        {
            var error = new SqlServerMessage { Number = number, Severity = severity, State = 1, LineNumber = line, Message = message, Procedure = procedure };
            return new SqlBatchOutcome { Succeeded = false, Error = error, Errors = new[] { error } };
        }

        private sealed class Release : IDisposable
        {
            private Action _action;

            public Release(Action action) { _action = action; }

            public void Dispose()
            {
                Action action = Interlocked.Exchange(ref _action, null);
                if (action != null)
                {
                    action();
                }
            }
        }
    }

    internal sealed class FakeExecutionConnection : ISqlExecutionConnection
    {
        private readonly FakeSqlExecutor _owner;

        public FakeExecutionConnection(FakeSqlExecutor owner)
        {
            _owner = owner;
            Database = "TargetDb";
        }

        public event EventHandler<SqlServerMessage> MessageReceived;

        public string Database { get; set; }
        public int OpenTransactions { get; set; }
        public bool Disposed { get; private set; }

        public void Print(string text)
        {
            EventHandler<SqlServerMessage> handler = MessageReceived;
            if (handler != null)
            {
                handler(this, new SqlServerMessage { Message = text });
            }
        }

        public Task<SqlBatchOutcome> ExecuteBatchAsync(string sql, int timeoutSeconds, CancellationToken cancellationToken)
        {
            _owner.Batches.Add(sql);
            _owner.Events.Add("BATCH " + sql.Trim());
            if (cancellationToken.IsCancellationRequested)
            {
                var cancelled = new SqlServerMessage { Severity = 11, Message = "Execution was cancelled by the user." };
                return Task.FromResult(new SqlBatchOutcome { Cancelled = true, Error = cancelled, Errors = new[] { cancelled } });
            }

            SqlBatchOutcome outcome = _owner.Behavior != null ? _owner.Behavior(sql, this, cancellationToken) : FakeSqlExecutor.Success();
            return Task.FromResult(outcome);
        }

        public Task<int> GetTransactionCountAsync() { return Task.FromResult(OpenTransactions); }

        public Task BeginTransactionAsync()
        {
            _owner.Events.Add("BEGIN");
            OpenTransactions++;
            return Task.FromResult(0);
        }

        public Task CommitAsync()
        {
            _owner.Events.Add("COMMIT");
            OpenTransactions = 0;
            return Task.FromResult(0);
        }

        public Task<bool> RollbackAsync()
        {
            _owner.Events.Add("ROLLBACK");
            OpenTransactions = 0;
            return Task.FromResult(true);
        }

        public void Dispose()
        {
            Disposed = true;
            _owner.Events.Add("CLOSE");
        }
    }

    internal sealed class FakeExecutionHistory : IExecutionHistoryRepository
    {
        public bool FailStart { get; set; }
        public bool FailSaves { get; set; }
        public bool FailFind { get; set; }
        public List<ExecutionSessionRecord> Started { get; } = new List<ExecutionSessionRecord>();
        public List<ExecutionSessionRecord> Completed { get; } = new List<ExecutionSessionRecord>();
        public List<ScriptExecutionRecord> Scripts { get; } = new List<ScriptExecutionRecord>();
        public List<ExecutionLogRecord> Log { get; } = new List<ExecutionLogRecord>();
        public List<PreviousScriptExecution> Previous { get; } = new List<PreviousScriptExecution>();

        public Task StartSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken)
        {
            if (FailStart)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_ExecutionSession_Start'.");
            }

            Started.Add(session);
            return Task.FromResult(0);
        }

        public Task SaveScriptAsync(Guid executionSessionId, ScriptExecutionRecord script, CancellationToken cancellationToken)
        {
            if (FailSaves)
            {
                throw new InvalidOperationException("The application database is unavailable.");
            }

            Scripts.RemoveAll(s => s.Sequence == script.Sequence);
            Scripts.Add(script);
            return Task.FromResult(0);
        }

        public Task AppendLogAsync(Guid executionSessionId, IReadOnlyList<ExecutionLogRecord> entries, CancellationToken cancellationToken)
        {
            Log.AddRange(entries);
            return Task.FromResult(0);
        }

        public Task CompleteSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken)
        {
            Completed.Add(session);
            return Task.FromResult(0);
        }

        /// <summary>Sessions returned by <see cref="GetSessionAsync"/>.</summary>
        public Dictionary<Guid, ExecutionSessionDetail> Details { get; } = new Dictionary<Guid, ExecutionSessionDetail>();

        public bool FailSearch { get; set; }
        public List<HistorySearchCriteria> Searches { get; } = new List<HistorySearchCriteria>();
        public HistoryFilterValues FilterValues { get; set; } = new HistoryFilterValues();

        public Task<ExecutionSessionDetail> GetSessionAsync(Guid executionSessionId, CancellationToken cancellationToken)
        {
            ExecutionSessionDetail detail;
            return Task.FromResult(Details.TryGetValue(executionSessionId, out detail) ? detail : null);
        }

        /// <summary>Filters <see cref="Details"/> by server, database and status, newest first.</summary>
        public Task<IReadOnlyList<ExecutionSessionRecord>> SearchSessionsAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken)
        {
            if (FailSearch)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_ExecutionSession_Search'.");
            }

            Searches.Add(criteria);
            IReadOnlyList<ExecutionSessionRecord> found = Details.Values.Select(d => d.Session)
                .Where(s => criteria.ServerName == null || s.ServerName == criteria.ServerName)
                .Where(s => criteria.DatabaseName == null || s.DatabaseName == criteria.DatabaseName)
                .Where(s => !criteria.OverallStatus.HasValue || s.OverallStatus == criteria.OverallStatus.Value)
                .OrderByDescending(s => s.StartedUtc).Take(criteria.Top).ToList();
            return Task.FromResult(found);
        }

        public Task<HistoryFilterValues> GetFilterValuesAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(FilterValues);
        }

        public Task<IReadOnlyList<PreviousScriptExecution>> FindPreviousExecutionsAsync(string serverName, string databaseName, IEnumerable<string> fileSha256, CancellationToken cancellationToken)
        {
            if (FailFind)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_ScriptExecution_FindPrevious'.");
            }

            var hashes = new HashSet<string>(fileSha256, StringComparer.OrdinalIgnoreCase);
            return Task.FromResult<IReadOnlyList<PreviousScriptExecution>>(Previous.Where(p => hashes.Contains(p.FileSha256)).ToList());
        }
    }
}
