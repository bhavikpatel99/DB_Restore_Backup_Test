using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>A database that tests can run against.</summary>
    public sealed class TestDatabaseItem
    {
        public string Name { get; set; }
        public string State { get; set; }
        public bool IsProduction { get; set; }
        public string ProductionReason { get; set; }

        /// <summary>The database of the active connection.</summary>
        public bool IsConnected { get; set; }

        /// <summary>The latest successful restore into this database done with the tool (null when none is known).</summary>
        public RestoreHistoryRecord LastRestore { get; set; }

        /// <summary>Restored with the tool in this application session (the natural test target).</summary>
        public bool RestoredThisSession { get; set; }

        public bool IsOnline => string.Equals(State, "ONLINE", StringComparison.OrdinalIgnoreCase);

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>The server tests run on.</summary>
    public sealed class TestingTarget
    {
        public string ServerName { get; set; }
        public IReadOnlyList<TestDatabaseItem> Databases { get; set; } = new TestDatabaseItem[0];

        /// <summary>Proposed test database: restored in this session, else a restored or non-production database, else the connected one.</summary>
        public string DefaultDatabase { get; set; }

        /// <summary>Why the restore history is missing (application database not configured or not readable), or null.</summary>
        public string RestoreHistoryNote { get; set; }
    }

    public enum TestScriptSource
    {
        /// <summary>Downloaded from the repository (SQL Scripts page).</summary>
        Repository,

        /// <summary>Added from a local folder on the Script Testing page.</summary>
        Local
    }

    /// <summary>A script that can be run as a test.</summary>
    public sealed class TestScriptItem
    {
        /// <summary>Path relative to the download folder, or the full path of a local file.</summary>
        public string Path { get; set; }

        public string FileName { get; set; }
        public string LocalPath { get; set; }
        public TestScriptSource Source { get; set; }

        /// <summary>Recognised as a test script: in a test folder, "test" in its name, or it contains @test / @expect.</summary>
        public bool IsTestScript { get; set; }

        /// <summary>Number of -- @test cases (0: the whole script is one test).</summary>
        public int CaseCount { get; set; }

        public int ExpectationCount { get; set; }
        public string Problem { get; set; }
    }

    public enum ExpectationKind
    {
        /// <summary>The batch completes without an error (the default for every batch).</summary>
        NoError,

        /// <summary>The batch fails, optionally with a given error number.</summary>
        Error,

        /// <summary>Rows of the last result set.</summary>
        Rows,

        /// <summary>First column of the first row of the last result set.</summary>
        Value,

        /// <summary>Rows changed by INSERT, UPDATE, DELETE or MERGE.</summary>
        Affected,

        /// <summary>Number of result sets.</summary>
        ResultSets,

        /// <summary>Column names of the last result set.</summary>
        Columns,

        /// <summary>A PRINT / informational message contains a text.</summary>
        Message
    }

    /// <summary>One "-- @expect ..." line.</summary>
    public sealed class TestExpectation
    {
        public ExpectationKind Kind { get; set; }

        /// <summary>=, !=, &lt;, &lt;=, &gt;, &gt;= (contains for messages).</summary>
        public string Operator { get; set; } = "=";

        public decimal? Number { get; set; }

        /// <summary>Text value (quoted in the script), or null.</summary>
        public string Text { get; set; }

        /// <summary>The expected value is NULL.</summary>
        public bool IsNull { get; set; }

        public IReadOnlyList<string> Columns { get; set; } = new string[0];

        /// <summary>Line of the script file.</summary>
        public int Line { get; set; }

        /// <summary>The annotation as written, after "@expect".</summary>
        public string Source { get; set; }
    }

    public sealed class TestBatch
    {
        public SqlBatch Batch { get; set; }
        public IReadOnlyList<TestExpectation> Expectations { get; set; } = new TestExpectation[0];
    }

    /// <summary>One test case of a script: the batches after a "-- @test name" line (or the whole script).</summary>
    public sealed class TestCaseDefinition
    {
        public string Name { get; set; }
        public int Line { get; set; }
        public IReadOnlyList<TestBatch> Batches { get; set; } = new TestBatch[0];
    }

    /// <summary>A test script split into setup batches and test cases.</summary>
    public sealed class TestScriptDefinition
    {
        /// <summary>Batches before the first "@test" line; they run first, and the cases fail when one of them fails.</summary>
        public IReadOnlyList<TestBatch> Setup { get; set; } = new TestBatch[0];

        public IReadOnlyList<TestCaseDefinition> Cases { get; set; } = new TestCaseDefinition[0];

        /// <summary>Annotations that could not be understood, with their line.</summary>
        public IReadOnlyList<string> Problems { get; set; } = new string[0];

        public bool HasAnnotations { get; set; }

        public int ExpectationCount => Setup.Concat(Cases.SelectMany(c => c.Batches)).Sum(b => b.Expectations.Count);
    }

    /// <summary>A stored procedure to test, with argument values and what is expected.</summary>
    public sealed class ProcedureTestDefinition
    {
        public ProcedureInfo Procedure { get; set; }

        /// <summary>For example: @CandidateId = 5, @Name = N'Ann', @From = '2026-01-01', @Flag = NULL</summary>
        public string Arguments { get; set; }

        /// <summary>Rows of the last result set, when given.</summary>
        public long? ExpectedRows { get; set; }

        /// <summary>RETURN value, when given.</summary>
        public int? ExpectedReturnValue { get; set; }

        /// <summary>The procedure must fail with this error number (0: any error).</summary>
        public int? ExpectedError { get; set; }
    }

    /// <summary>What to test.</summary>
    public sealed class TestRunRequest
    {
        public string DatabaseName { get; set; }
        public ExecutionRunMode Mode { get; set; }

        /// <summary>Paths of the scripts to run (ignored for Run All, which takes every test script).</summary>
        public IList<string> ScriptPaths { get; set; } = new List<string>();

        public bool CheckObjects { get; set; } = true;
        public bool CheckModules { get; set; } = true;
        public bool CheckReferences { get; set; } = true;
        public IList<ProcedureTestDefinition> ProcedureTests { get; set; } = new List<ProcedureTestDefinition>();
        public TestIsolationMode Isolation { get; set; } = TestIsolationMode.RollBack;
        public int CommandTimeoutSeconds { get; set; } = 300;
    }

    public sealed class PlannedTestScript
    {
        public TestScriptItem Item { get; set; }
        public string Text { get; set; }
        public string Sha256 { get; set; }
        public SqlScriptAnalysis Analysis { get; set; }
        public TestScriptDefinition Definition { get; set; }

        /// <summary>Why the script is not run (production safety, USE, unreadable), or null.</summary>
        public string SkipReason { get; set; }

        /// <summary>Why every case fails without running (syntax errors, invalid annotations), or null.</summary>
        public string FailReason { get; set; }

        public IReadOnlyList<string> Warnings { get; set; } = new string[0];

        public int TestCount => Math.Max(1, Definition == null ? 1 : Definition.Cases.Count);
    }

    public sealed class PlannedProcedureTest
    {
        public ProcedureTestDefinition Definition { get; set; }
        public IReadOnlyList<ProcedureArgument> Arguments { get; set; } = new ProcedureArgument[0];
        public string SkipReason { get; set; }
    }

    /// <summary>The reviewed test run: exactly what will run, with the safety decisions.</summary>
    public sealed class TestPlan
    {
        public TestRunRequest Request { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsProduction { get; set; }
        public string ProductionReason { get; set; }
        public TestIsolationMode Isolation { get; set; }
        public long? RestoreHistoryId { get; set; }
        public string RestoreDescription { get; set; }
        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string CommitSha { get; set; }
        public IReadOnlyList<PlannedTestScript> Scripts { get; set; } = new PlannedTestScript[0];

        /// <summary>Objects the downloaded scripts create (after drops in later scripts), to check.</summary>
        public IReadOnlyList<ScriptObjectChange> ExpectedObjects { get; set; } = new ScriptObjectChange[0];

        public IReadOnlyList<PlannedProcedureTest> ProcedureTests { get; set; } = new PlannedProcedureTest[0];
        public IReadOnlyList<string> Warnings { get; set; } = new string[0];

        /// <summary>Changes are kept: the user must confirm this separately.</summary>
        public bool RequiresCommitConfirmation => Isolation == TestIsolationMode.Commit;

        public int ScriptTestCount => Scripts.Sum(s => s.TestCount);

        public int RunnableCount => Scripts.Count(s => s.SkipReason == null) + ProcedureTests.Count(p => p.SkipReason == null)
                                    + (Request.CheckObjects && ExpectedObjects.Count > 0 ? 1 : 0) + (Request.CheckModules ? 1 : 0) + (Request.CheckReferences ? 1 : 0);
    }

    public sealed class TestConfirmation
    {
        /// <summary>"Keep the changes made by the tests in DATABASE" (Commit isolation).</summary>
        public bool ConfirmCommit { get; set; }
    }

    /// <summary>Result of one assertion of a test case.</summary>
    public sealed class AssertionResult
    {
        public bool Passed { get; set; }
        public string Description { get; set; }
        public string Expected { get; set; }
        public string Actual { get; set; }
        public int Line { get; set; }
    }

    /// <summary>One test result as shown on the page and stored in dbo.TestCaseResult.</summary>
    public sealed class TestCaseOutcome
    {
        public int Sequence { get; set; }
        public TestCategory Category { get; set; }
        public string Name { get; set; }
        public string ObjectName { get; set; }
        public string ScriptPath { get; set; }
        public string FileSha256 { get; set; }
        public TestStatus Status { get; set; }
        public string Expected { get; set; }
        public string Actual { get; set; }
        public DateTime? StartedUtc { get; set; }
        public TimeSpan Duration { get; set; }
        public SqlServerMessage Error { get; set; }

        /// <summary>Line of the script file where the failure happened.</summary>
        public int? ErrorLine { get; set; }

        public IReadOnlyList<AssertionResult> Assertions { get; set; } = new AssertionResult[0];
        public IReadOnlyList<string> Output { get; set; } = new string[0];

        /// <summary>The last result set returned, for the details view.</summary>
        public SqlResultSetSample LastResultSet { get; set; }

        public string Details { get; set; }
    }

    public sealed class TestProgress
    {
        public int Completed { get; set; }
        public int Total { get; set; }
        public string Message { get; set; }

        /// <summary>A test that has just finished, or null.</summary>
        public TestCaseOutcome Result { get; set; }
    }

    public sealed class TestRunResult
    {
        public Guid TestRunId { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public ExecutionOverallStatus Status { get; set; }
        public string Message { get; set; }
        public DateTime StartedUtc { get; set; }
        public TimeSpan Duration { get; set; }
        public IReadOnlyList<TestCaseOutcome> Results { get; set; } = new TestCaseOutcome[0];
        public bool HistorySaved { get; set; }
        public string HistoryError { get; set; }
        public IReadOnlyList<string> Log { get; set; } = new string[0];

        /// <summary>The plan that was run.</summary>
        public TestPlan Plan { get; set; }

        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
        public string AppVersion { get; set; }

        public int Passed => Results.Count(r => r.Status == TestStatus.Passed);
        public int Failed => Results.Count(r => r.Status == TestStatus.Failed);
        public int Warnings => Results.Count(r => r.Status == TestStatus.Warning);
        public int Skipped => Results.Count(r => r.Status == TestStatus.Skipped);
    }
}
