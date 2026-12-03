using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Test database metadata and procedure calls, configurable per test.</summary>
    internal sealed class FakeObjectInspector : ISqlObjectInspector
    {
        public HashSet<string> ExistingObjects { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<ModuleCheckResult> Modules { get; } = new List<ModuleCheckResult>();
        public List<UnresolvedReference> References { get; } = new List<UnresolvedReference>();
        public List<ProcedureInfo> Procedures { get; } = new List<ProcedureInfo>();
        public Func<ProcedureInfo, IReadOnlyList<ProcedureArgument>, ProcedureCallResult> CallBehavior { get; set; }
        public List<string> Calls { get; } = new List<string>();
        public List<string> ConnectionStrings { get; } = new List<string>();
        public bool FailModules { get; set; }

        public Task<IReadOnlyList<ObjectCheckResult>> CheckObjectsAsync(string connectionString, IEnumerable<ScriptObjectChange> objects, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            return Task.FromResult<IReadOnlyList<ObjectCheckResult>>(objects.Select(o => new ObjectCheckResult
            {
                Object = o,
                Exists = ExistingObjects.Contains((o.Schema ?? "dbo") + "." + o.Name) || ExistingObjects.Contains(o.Name),
                ActualType = ExistingObjects.Contains((o.Schema ?? "dbo") + "." + o.Name) || ExistingObjects.Contains(o.Name) ? "USER_TABLE" : null
            }).ToList());
        }

        public Task<IReadOnlyList<ModuleCheckResult>> ValidateModulesAsync(string connectionString, CancellationToken cancellationToken)
        {
            if (FailModules)
            {
                throw new InvalidOperationException("VIEW DEFINITION permission denied.");
            }

            return Task.FromResult<IReadOnlyList<ModuleCheckResult>>(Modules);
        }

        public Task<IReadOnlyList<UnresolvedReference>> FindUnresolvedReferencesAsync(string connectionString, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<UnresolvedReference>>(References);
        }

        public Task<IReadOnlyList<ProcedureInfo>> ListProceduresAsync(string connectionString, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<ProcedureInfo>>(Procedures);
        }

        public Task<ProcedureCallResult> ExecuteProcedureAsync(string connectionString, ProcedureInfo procedure, IEnumerable<ProcedureArgument> arguments, int timeoutSeconds, CancellationToken cancellationToken)
        {
            List<ProcedureArgument> list = (arguments ?? Enumerable.Empty<ProcedureArgument>()).ToList();
            Calls.Add(procedure.FullName + "(" + string.Join(", ", list.Select(a => a.Name + "=" + (a.Value ?? "NULL"))) + ")");
            return Task.FromResult(CallBehavior != null ? CallBehavior(procedure, list) : new ProcedureCallResult { Succeeded = true, ReturnValue = 0 });
        }
    }

    internal sealed class FakeTestRunRepository : ITestRunRepository
    {
        public bool FailStart { get; set; }
        public List<TestRunRecord> Started { get; } = new List<TestRunRecord>();
        public List<TestCaseRecord> Results { get; } = new List<TestCaseRecord>();
        public List<KeyValuePair<Guid, ExecutionOverallStatus>> Completed { get; } = new List<KeyValuePair<Guid, ExecutionOverallStatus>>();

        public Task StartAsync(TestRunRecord run, CancellationToken cancellationToken)
        {
            if (FailStart)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_TestRun_Start'.");
            }

            Started.Add(run);
            return Task.FromResult(0);
        }

        public Task SaveResultsAsync(Guid testRunId, IEnumerable<TestCaseRecord> results, CancellationToken cancellationToken)
        {
            Results.AddRange(results);
            return Task.FromResult(0);
        }

        public Task CompleteAsync(Guid testRunId, ExecutionOverallStatus status, string message, DateTime completedUtc, CancellationToken cancellationToken)
        {
            Completed.Add(new KeyValuePair<Guid, ExecutionOverallStatus>(testRunId, status));
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<TestRunRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<TestRunRecord>>(Started.Where(s => s.ServerName == serverName).ToList());
        }

        public Task<TestRunDetail> GetAsync(Guid testRunId, CancellationToken cancellationToken)
        {
            TestRunRecord run = Started.FirstOrDefault(s => s.TestRunId == testRunId);
            return Task.FromResult(run == null ? null : new TestRunDetail { Run = run, Results = Results.ToList() });
        }

        public List<HistorySearchCriteria> Searches { get; } = new List<HistorySearchCriteria>();

        public Task<IReadOnlyList<TestRunRecord>> SearchAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken)
        {
            Searches.Add(criteria);
            IReadOnlyList<TestRunRecord> found = Started
                .Where(s => criteria.ServerName == null || s.ServerName == criteria.ServerName)
                .Where(s => criteria.DatabaseName == null || s.DatabaseName == criteria.DatabaseName)
                .OrderByDescending(s => s.StartedUtc).Take(criteria.Top).ToList();
            return Task.FromResult(found);
        }
    }
}
