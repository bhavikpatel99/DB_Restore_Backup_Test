using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.QueryHistory;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Opens <see cref="FakeQuerySession"/>s and remembers the connection strings it was given.</summary>
    internal sealed class FakeQuerySessionFactory : ISqlQuerySessionFactory
    {
        private int _nextSpid = 51;

        public List<string> ConnectionStrings { get; } = new List<string>();

        public List<FakeQuerySession> Sessions { get; } = new List<FakeQuerySession>();

        /// <summary>Decides the outcome of each batch; the default succeeds with one SELECT row for SELECT batches.</summary>
        public Func<string, QueryBatchOutcome> Outcome { get; set; }

        public bool FailOpen { get; set; }

        public Task<ISqlQuerySession> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            if (FailOpen)
            {
                throw new InvalidOperationException("Cannot open database \"X\" requested by the login. The login failed.");
            }

            ConnectionStrings.Add(connectionString);
            var session = new FakeQuerySession(_nextSpid++, new SqlConnectionStringBuilder(connectionString).InitialCatalog, sql => (Outcome ?? DefaultOutcome)(sql));
            Sessions.Add(session);
            return Task.FromResult<ISqlQuerySession>(session);
        }

        public static QueryBatchOutcome DefaultOutcome(string sql)
        {
            var outcome = new QueryBatchOutcome { Succeeded = true };
            if (Regex.IsMatch(sql, @"\bSELECT\b", RegexOptions.IgnoreCase))
            {
                var set = new QueryResultSet { TotalRows = 1 };
                set.Columns.Add(new QueryResultColumn { Name = "Value", DataTypeName = "int" });
                set.Rows.Add(new object[] { 1 });
                outcome.ResultSets.Add(set);
                outcome.RowsReturned = 1;
            }

            if (Regex.IsMatch(sql, @"\b(UPDATE|DELETE|INSERT)\b", RegexOptions.IgnoreCase))
            {
                outcome.RowsAffected = 3;
                outcome.Messages.Add(new QueryMessage { Kind = QueryMessageKind.RowsAffected, Text = "(3 rows affected)" });
            }

            return outcome;
        }
    }

    /// <summary>Simulates @@TRANCOUNT (BEGIN TRAN / COMMIT / ROLLBACK in the text) and USE.</summary>
    internal sealed class FakeQuerySession : ISqlQuerySession
    {
        private readonly Func<string, QueryBatchOutcome> _outcome;

        public FakeQuerySession(int spid, string database, Func<string, QueryBatchOutcome> outcome)
        {
            ServerProcessId = spid;
            Database = database;
            _outcome = outcome;
        }

        public bool IsOpen { get; set; } = true;

        public bool Disposed { get; private set; }

        public int ServerProcessId { get; }

        public string Database { get; set; }

        public int TranCount { get; set; }

        public List<string> Executed { get; } = new List<string>();

        public List<string> Calls { get; } = new List<string>();

        public Task<QueryBatchOutcome> ExecuteAsync(string sql, int timeoutSeconds, int maxRows, CancellationToken cancellationToken)
        {
            Executed.Add(sql);
            Calls.Add("Execute(" + timeoutSeconds + "," + maxRows + ")");
            QueryBatchOutcome outcome = _outcome(sql);
            if (outcome.Succeeded)
            {
                Match use = Regex.Match(sql, @"^\s*USE\s+\[?(?<db>[^\]\s;]+)", RegexOptions.IgnoreCase | RegexOptions.Multiline);
                if (use.Success)
                {
                    Database = use.Groups["db"].Value;
                }

                TranCount += Regex.Matches(sql, @"\bBEGIN\s+TRAN", RegexOptions.IgnoreCase).Count;
                if (Regex.IsMatch(sql, @"\b(COMMIT|ROLLBACK)\b", RegexOptions.IgnoreCase))
                {
                    TranCount = 0;
                }
            }

            return Task.FromResult(outcome);
        }

        public Task<int> GetTransactionCountAsync()
        {
            return Task.FromResult(IsOpen ? TranCount : -1);
        }

        public Task BeginTransactionAsync()
        {
            Calls.Add("Begin");
            TranCount++;
            return Task.FromResult(0);
        }

        public Task CommitAsync()
        {
            Calls.Add("Commit");
            TranCount = 0;
            return Task.FromResult(0);
        }

        public Task<bool> RollbackAsync()
        {
            Calls.Add("Rollback");
            TranCount = 0;
            return Task.FromResult(IsOpen);
        }

        public Task ChangeDatabaseAsync(string database, CancellationToken cancellationToken)
        {
            Calls.Add("Use " + database);
            Database = database;
            return Task.FromResult(0);
        }

        public void Dispose()
        {
            Disposed = true;
            IsOpen = false;
        }
    }

    internal sealed class FakeCatalogReader : ISqlCatalogReader
    {
        public int Reads { get; private set; }

        public Task<SqlCompletionCatalog> ReadAsync(string connectionString, CancellationToken cancellationToken)
        {
            Reads++;
            var catalog = new SqlCompletionCatalog { DatabaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog };
            catalog.Schemas.Add("dbo");
            return Task.FromResult(catalog);
        }
    }

    internal sealed class FakeLocalQueryHistory : ILocalQueryHistoryStore
    {
        public List<LocalQueryHistoryEntry> Entries { get; } = new List<LocalQueryHistoryEntry>();

        public IReadOnlyList<LocalQueryHistoryEntry> Load()
        {
            return Entries.AsEnumerable().Reverse().ToList();
        }

        public void Add(LocalQueryHistoryEntry entry)
        {
            Entries.Add(entry);
        }

        public void Clear()
        {
            Entries.Clear();
        }
    }

    /// <summary>Only the pre-execution backup is used by the query editor.</summary>
    internal sealed class FakeBackupService : IBackupService
    {
        public string Folder { get; set; } = @"D:\Backup";

        public event EventHandler RunningChanged
        {
            add { }
            remove { }
        }

        public bool IsRunning => false;

        public bool BackupBeforeExecution { get; set; }

        public string SuggestFileName(string databaseName, BackupType type, BackupPurpose purpose)
        {
            return databaseName + ".bak";
        }

        public BackupStatus Status { get; set; } = BackupStatus.Succeeded;

        public List<string> BackedUp { get; } = new List<string>();

        public Task<string> GetPreExecutionFolderAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(Folder);
        }

        public Task<BackupResult> BackupBeforeExecutionAsync(string databaseName, string folder, Guid? executionSessionId, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            BackedUp.Add(databaseName);
            return Task.FromResult(new BackupResult
            {
                Status = Status,
                DatabaseName = databaseName,
                FilePath = folder + @"\" + databaseName + ".bak",
                Verification = BackupVerificationStatus.Verified,
                VerificationMessage = "Verified.",
                Message = Status == BackupStatus.Succeeded ? "ok" : "The backup FAILED: disk full."
            });
        }

        public Task<OperationResult<BackupTarget>> LoadTargetAsync(string databaseName, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DestinationAssessment> CheckDestinationAsync(BackupRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BackupResult> BackupAsync(BackupRequest request, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BackupList> ListBackupsAsync(string databaseName, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BackupResult> BackupBeforeRestoreAsync(string databaseName, string folder, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
