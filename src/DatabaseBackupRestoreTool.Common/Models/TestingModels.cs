using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>What a test checks.</summary>
    public enum TestCategory
    {
        /// <summary>A test case of a test script (-- @test).</summary>
        Script,

        /// <summary>An object created by the downloaded scripts exists in the test database.</summary>
        Object,

        /// <summary>A procedure, view, function or trigger still compiles against the current schema.</summary>
        Module,

        /// <summary>A module references an object that does not exist.</summary>
        Reference,

        /// <summary>A stored procedure executed with given arguments.</summary>
        Procedure
    }

    public enum TestStatus
    {
        Passed,
        Failed,

        /// <summary>Worth a look, but not a failure (for example a reference resolved only at run time).</summary>
        Warning,

        Skipped
    }

    /// <summary>What happens to the changes made by test scripts and procedure tests.</summary>
    public enum TestIsolationMode
    {
        /// <summary>Each test script and procedure test runs in a transaction that is rolled back afterwards.</summary>
        RollBack,

        /// <summary>Changes are kept (only for non-production databases, after an extra confirmation).</summary>
        Commit
    }

    public enum SqlObjectType
    {
        Table,
        View,
        Procedure,
        Function,
        Trigger,
        DatabaseTrigger,
        Index,
        Schema,
        Type,
        Sequence,
        Synonym
    }

    /// <summary>The first rows of a result set returned by a batch (enough to compare expected and actual results).</summary>
    public sealed class SqlResultSetSample
    {
        public IReadOnlyList<string> Columns { get; set; } = new string[0];

        /// <summary>All rows of the result set, not only the sampled ones.</summary>
        public long RowCount { get; set; }

        /// <summary>The first rows, values formatted as text (null for SQL NULL).</summary>
        public IReadOnlyList<string[]> Rows { get; set; } = new string[0][];

        public bool Truncated => RowCount > Rows.Count;
    }

    /// <summary>An object created (or dropped) by a script, found by parsing it.</summary>
    public sealed class ScriptObjectChange
    {
        public bool Dropped { get; set; }
        public SqlObjectType Type { get; set; }

        /// <summary>Schema as written in the script (null when not qualified).</summary>
        public string Schema { get; set; }

        public string Name { get; set; }

        /// <summary>Schema of the parent table (indexes, DML triggers).</summary>
        public string ParentSchema { get; set; }

        /// <summary>Table of an index or DML trigger.</summary>
        public string ParentName { get; set; }

        public int Line { get; set; }

        public string DisplayName
        {
            get
            {
                string own = (Schema == null ? string.Empty : Schema + ".") + Name;
                return ParentName == null ? own : own + " ON " + (ParentSchema == null ? string.Empty : ParentSchema + ".") + ParentName;
            }
        }
    }

    /// <summary>Whether an expected object exists in the test database.</summary>
    public sealed class ObjectCheckResult
    {
        public ScriptObjectChange Object { get; set; }
        public bool Exists { get; set; }

        /// <summary>Type found in the database (for example SQL_STORED_PROCEDURE), when it exists.</summary>
        public string ActualType { get; set; }
    }

    /// <summary>A procedure, view, function or trigger checked with sys.dm_sql_referenced_entities.</summary>
    public sealed class ModuleCheckResult
    {
        public string Schema { get; set; }
        public string Name { get; set; }
        public string TypeDescription { get; set; }

        /// <summary>Null when the module is valid.</summary>
        public int? ErrorNumber { get; set; }

        public string ErrorMessage { get; set; }
    }

    /// <summary>A module that references an object which does not exist.</summary>
    public sealed class UnresolvedReference
    {
        public string ReferencingSchema { get; set; }
        public string ReferencingName { get; set; }
        public string ReferencingType { get; set; }
        public string ReferencedSchema { get; set; }
        public string ReferencedName { get; set; }
    }

    public sealed class ProcedureParameterInfo
    {
        /// <summary>Name including the @.</summary>
        public string Name { get; set; }

        /// <summary>For example int, nvarchar(50), decimal(10,2).</summary>
        public string TypeName { get; set; }

        public string BaseTypeName { get; set; }
        public short MaxLength { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public bool IsOutput { get; set; }

        /// <summary>A table-valued parameter (may be omitted: it is empty then).</summary>
        public bool IsReadOnly { get; set; }

        /// <summary>True/false from the procedure's definition; null when the definition is not readable (encrypted).</summary>
        public bool? HasDefault { get; set; }

        /// <summary>The procedure cannot be called without a value for it.</summary>
        public bool IsRequired => !IsOutput && !IsReadOnly && HasDefault != true;
    }

    public sealed class ProcedureInfo
    {
        public string Schema { get; set; }
        public string Name { get; set; }
        public DateTime? ModifiedUtc { get; set; }

        /// <summary>The definition is not readable (WITH ENCRYPTION, or no VIEW DEFINITION permission).</summary>
        public bool DefinitionHidden { get; set; }

        public IReadOnlyList<ProcedureParameterInfo> Parameters { get; set; } = new ProcedureParameterInfo[0];

        public string FullName => Schema + "." + Name;
    }

    /// <summary>A named argument for a procedure test. Values are sent as parameters, never as SQL text.</summary>
    public sealed class ProcedureArgument
    {
        public string Name { get; set; }

        /// <summary>Null sends SQL NULL.</summary>
        public string Value { get; set; }
    }

    /// <summary>Outcome of executing a stored procedure in a transaction that is rolled back.</summary>
    public sealed class ProcedureCallResult
    {
        public bool Succeeded { get; set; }
        public bool Cancelled { get; set; }
        public int? ReturnValue { get; set; }
        public long? RowsAffected { get; set; }
        public IReadOnlyList<SqlResultSetSample> ResultSets { get; set; } = new SqlResultSetSample[0];
        public IReadOnlyList<KeyValuePair<string, string>> OutputValues { get; set; } = new KeyValuePair<string, string>[0];
        public IReadOnlyList<SqlServerMessage> Messages { get; set; } = new SqlServerMessage[0];
        public SqlServerMessage Error { get; set; }
        public IReadOnlyList<SqlServerMessage> Errors { get; set; } = new SqlServerMessage[0];
        public TimeSpan Duration { get; set; }

        /// <summary>The procedure committed or rolled back the test transaction itself; its changes may have been kept.</summary>
        public bool TransactionEndedByProcedure { get; set; }
    }

    /// <summary>A test run (dbo.TestRun).</summary>
    public sealed class TestRunRecord
    {
        public Guid TestRunId { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsProduction { get; set; }
        public TestIsolationMode IsolationMode { get; set; }
        public ExecutionRunMode RunMode { get; set; }
        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string CommitSha { get; set; }
        public long? RestoreHistoryId { get; set; }
        public int TotalTests { get; set; }
        public int PassedTests { get; set; }
        public int FailedTests { get; set; }
        public int WarningTests { get; set; }
        public int SkippedTests { get; set; }
        public ExecutionOverallStatus OverallStatus { get; set; }
        public string StatusMessage { get; set; }
        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
        public string AppVersion { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public long? DurationMs { get; set; }
    }

    /// <summary>One test of a run (dbo.TestCaseResult).</summary>
    public sealed class TestCaseRecord
    {
        public int Sequence { get; set; }
        public TestCategory Category { get; set; }
        public string TestName { get; set; }
        public string ObjectName { get; set; }
        public string ScriptPath { get; set; }
        public string FileSha256 { get; set; }
        public TestStatus Status { get; set; }
        public string Expected { get; set; }
        public string Actual { get; set; }
        public DateTime? StartedUtc { get; set; }
        public long? DurationMs { get; set; }
        public int? ErrorNumber { get; set; }
        public int? ErrorLine { get; set; }
        public string ErrorMessage { get; set; }
        public string Details { get; set; }
    }

    public sealed class TestRunDetail
    {
        public TestRunRecord Run { get; set; }
        public IReadOnlyList<TestCaseRecord> Results { get; set; } = new TestCaseRecord[0];
    }
}
