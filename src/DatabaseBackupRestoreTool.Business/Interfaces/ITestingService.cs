using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Tests a database on the active connection's server, preferably a test copy restored with the tool: test scripts
    /// with expected results, checks of the objects the downloaded scripts create, module and reference checks, and
    /// stored procedure tests.
    /// <list type="bullet">
    /// <item>Nothing runs automatically: <see cref="PrepareAsync"/> builds a plan the user reviews, <see cref="RunAsync"/>
    /// runs exactly that plan.</item>
    /// <item>Test scripts and procedure tests run in a transaction that is rolled back (production: always).</item>
    /// <item>Destructive test scripts, scripts that switch database and procedure tests never run against a production
    /// database; system databases and the tool's application database are never tested.</item>
    /// </list>
    /// </summary>
    public interface ITestingService
    {
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>The last completed run of this application session (also when it could not be saved), or null.</summary>
        TestRunResult LastResult { get; }

        /// <summary>Databases of the active server, with production flags and the restores done with the tool.</summary>
        Task<OperationResult<TestingTarget>> LoadAsync(CancellationToken cancellationToken);

        /// <summary>Downloaded scripts and added local files, with test-script recognition and case counts.</summary>
        Task<IReadOnlyList<TestScriptItem>> ListScriptsAsync(CancellationToken cancellationToken);

        /// <summary>Adds local .sql files as test scripts (kept for this application session). Returns the problems, if any.</summary>
        IReadOnlyList<string> AddLocalScripts(IEnumerable<string> filePaths);

        void RemoveLocalScript(string filePath);

        /// <summary>Stored procedures of a database, with parameters.</summary>
        Task<OperationResult<IReadOnlyList<ProcedureInfo>>> ListProceduresAsync(string databaseName, CancellationToken cancellationToken);

        /// <summary>Reads, parses and checks everything that would run, applying the safety rules. Runs nothing.</summary>
        Task<OperationResult<TestPlan>> PrepareAsync(TestRunRequest request, CancellationToken cancellationToken);

        /// <summary>Runs a prepared plan once. Never throws for SQL errors: see the results.</summary>
        Task<TestRunResult> RunAsync(TestPlan plan, TestConfirmation confirmation, IProgress<TestProgress> progress, CancellationToken cancellationToken);

        /// <summary>Earlier test runs on the active server (optionally one database), newest first.</summary>
        Task<OperationResult<IReadOnlyList<TestRunRecord>>> ListRunsAsync(string databaseName, CancellationToken cancellationToken);

        Task<OperationResult<TestRunDetail>> GetRunAsync(Guid testRunId, CancellationToken cancellationToken);
    }
}
