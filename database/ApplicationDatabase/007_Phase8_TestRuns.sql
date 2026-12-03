/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 007_Phase8_TestRuns.sql
  Phase  : 8
  Schema : version 7 (requires version 6)
  Purpose: History of the test runs done with the tool.
             - dbo.TestRun          one row per test run (test database, isolation, totals, outcome)
             - dbo.TestCaseResult   one row per test (test script case, object check, procedure test)
             - type dbo.TestCaseResultList, stored procedures: Start, SaveResults, Complete, List, Get

  No secrets are stored.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 6)
    THROW 50700, N'Schema version 6 is required. Run 006_Phase7_RestoreHistory.sql first.', 1;
GO

IF OBJECT_ID(N'dbo.TestRun', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestRun
    (
        TestRunId           uniqueidentifier NOT NULL,
        ServerName          nvarchar(256)   NOT NULL,
        DatabaseName        nvarchar(128)   NOT NULL,
        IsProduction        bit             NOT NULL,
        IsolationMode       nvarchar(20)    NOT NULL,   -- RollBack: every test script and procedure test is rolled back
        RunMode             nvarchar(20)    NOT NULL,   -- RunSelected / RunAll
        RepositoryFullName  nvarchar(200)   NULL,
        BranchName          nvarchar(250)   NULL,
        CommitSha           char(40)        NULL,
        RestoreHistoryId    bigint          NULL,       -- the restore that produced the test database, when done with the tool
        TotalTests          int             NOT NULL CONSTRAINT DF_TestRun_Total DEFAULT (0),
        PassedTests         int             NOT NULL CONSTRAINT DF_TestRun_Passed DEFAULT (0),
        FailedTests         int             NOT NULL CONSTRAINT DF_TestRun_Failed DEFAULT (0),
        WarningTests        int             NOT NULL CONSTRAINT DF_TestRun_Warning DEFAULT (0),
        SkippedTests        int             NOT NULL CONSTRAINT DF_TestRun_Skipped DEFAULT (0),
        OverallStatus       nvarchar(20)    NOT NULL,
        StatusMessage       nvarchar(2000)  NULL,
        ExecutedBy          nvarchar(256)   NOT NULL,
        MachineName         nvarchar(128)   NOT NULL,
        AppVersion          nvarchar(50)    NULL,
        StartedUtc          datetime2(3)    NOT NULL,
        CompletedUtc        datetime2(3)    NULL,
        DurationMs          bigint          NULL,
        CONSTRAINT PK_TestRun PRIMARY KEY CLUSTERED (TestRunId),
        CONSTRAINT FK_TestRun_Restore FOREIGN KEY (RestoreHistoryId) REFERENCES dbo.RestoreHistory (RestoreHistoryId),
        CONSTRAINT CK_TestRun_Isolation CHECK (IsolationMode IN (N'RollBack', N'Commit')),
        CONSTRAINT CK_TestRun_ProductionRollBack CHECK (IsProduction = 0 OR IsolationMode = N'RollBack'),
        CONSTRAINT CK_TestRun_Mode CHECK (RunMode IN (N'RunSelected', N'RunAll')),
        CONSTRAINT CK_TestRun_Status CHECK (OverallStatus IN (N'Running', N'Success', N'Failed', N'PartialSuccess', N'Cancelled', N'NoScripts', N'Interrupted')),
        CONSTRAINT CK_TestRun_Counts CHECK (TotalTests >= 0 AND PassedTests >= 0 AND FailedTests >= 0 AND WarningTests >= 0 AND SkippedTests >= 0)
    );

    CREATE INDEX IX_TestRun_Target ON dbo.TestRun (ServerName, DatabaseName, StartedUtc DESC) INCLUDE (OverallStatus);
END
GO

IF OBJECT_ID(N'dbo.TestCaseResult', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestCaseResult
    (
        TestCaseResultId    bigint IDENTITY(1, 1) NOT NULL,
        TestRunId           uniqueidentifier NOT NULL,
        Sequence            int             NOT NULL,
        Category            nvarchar(20)    NOT NULL,   -- Script, Object, Module, Reference, Procedure
        TestName            nvarchar(400)   NOT NULL,
        ObjectName          nvarchar(400)   NULL,
        ScriptPath          nvarchar(1024)  NULL,
        FileSha256          char(64)        NULL,
        Status              nvarchar(20)    NOT NULL,
        Expected            nvarchar(1000)  NULL,
        Actual              nvarchar(1000)  NULL,
        StartedUtc          datetime2(3)    NULL,
        DurationMs          bigint          NULL,
        ErrorNumber         int             NULL,
        ErrorLine           int             NULL,
        ErrorMessage        nvarchar(2000)  NULL,
        Details             nvarchar(4000)  NULL,
        CONSTRAINT PK_TestCaseResult PRIMARY KEY CLUSTERED (TestCaseResultId),
        CONSTRAINT FK_TestCaseResult_Run FOREIGN KEY (TestRunId) REFERENCES dbo.TestRun (TestRunId) ON DELETE CASCADE,
        CONSTRAINT UQ_TestCaseResult_Sequence UNIQUE (TestRunId, Sequence),
        CONSTRAINT CK_TestCaseResult_Category CHECK (Category IN (N'Script', N'Object', N'Module', N'Reference', N'Procedure')),
        CONSTRAINT CK_TestCaseResult_Status CHECK (Status IN (N'Passed', N'Failed', N'Warning', N'Skipped'))
    );
END
GO

IF TYPE_ID(N'dbo.TestCaseResultList') IS NULL
    CREATE TYPE dbo.TestCaseResultList AS TABLE
    (
        Sequence        int             NOT NULL PRIMARY KEY,
        Category        nvarchar(20)    NOT NULL,
        TestName        nvarchar(400)   NOT NULL,
        ObjectName      nvarchar(400)   NULL,
        ScriptPath      nvarchar(1024)  NULL,
        FileSha256      char(64)        NULL,
        Status          nvarchar(20)    NOT NULL,
        Expected        nvarchar(1000)  NULL,
        Actual          nvarchar(1000)  NULL,
        StartedUtc      datetime2(3)    NULL,
        DurationMs      bigint          NULL,
        ErrorNumber     int             NULL,
        ErrorLine       int             NULL,
        ErrorMessage    nvarchar(2000)  NULL,
        Details         nvarchar(4000)  NULL
    );
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_Start
    @TestRunId          uniqueidentifier,
    @ServerName         nvarchar(256),
    @DatabaseName       nvarchar(128),
    @IsProduction       bit,
    @IsolationMode      nvarchar(20),
    @RunMode            nvarchar(20),
    @RepositoryFullName nvarchar(200),
    @BranchName         nvarchar(250),
    @CommitSha          char(40),
    @RestoreHistoryId   bigint,
    @TotalTests         int,
    @ExecutedBy         nvarchar(256),
    @MachineName        nvarchar(128),
    @AppVersion         nvarchar(50),
    @StartedUtc         datetime2(3)
AS
/* Records the start of a test run (Status = Running). Runs of the same user and machine that are still Running were
   interrupted (the application ended during the run); they are marked Interrupted. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @TestRunId IS NULL OR NULLIF(@ServerName, N'') IS NULL OR NULLIF(@DatabaseName, N'') IS NULL
       OR NULLIF(@ExecutedBy, N'') IS NULL OR NULLIF(@MachineName, N'') IS NULL
        THROW 50701, N'Run id, server, database, user and machine are required.', 1;

    IF @IsProduction = 1 AND @IsolationMode <> N'RollBack'
        THROW 50702, N'Tests against a production database must roll back their changes.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.TestRun
        SET OverallStatus = N'Interrupted',
            StatusMessage = N'The application ended before the test run completed.',
            CompletedUtc = @StartedUtc
        WHERE OverallStatus = N'Running'
          AND ExecutedBy = @ExecutedBy
          AND MachineName = @MachineName;

        INSERT INTO dbo.TestRun
            (TestRunId, ServerName, DatabaseName, IsProduction, IsolationMode, RunMode, RepositoryFullName, BranchName, CommitSha,
             RestoreHistoryId, TotalTests, OverallStatus, ExecutedBy, MachineName, AppVersion, StartedUtc)
        VALUES
            (@TestRunId, @ServerName, @DatabaseName, @IsProduction, @IsolationMode, @RunMode, @RepositoryFullName, @BranchName, @CommitSha,
             @RestoreHistoryId, ISNULL(@TotalTests, 0), N'Running', @ExecutedBy, @MachineName, @AppVersion, @StartedUtc);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_SaveResults
    @TestRunId  uniqueidentifier,
    @Results    dbo.TestCaseResultList READONLY
AS
/* Stores (or replaces) the results of a running test run. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.TestRun WHERE TestRunId = @TestRunId AND OverallStatus = N'Running')
        THROW 50703, N'The test run does not exist or has already completed.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE t
        FROM dbo.TestCaseResult AS t
        JOIN @Results AS r ON r.Sequence = t.Sequence
        WHERE t.TestRunId = @TestRunId;

        INSERT INTO dbo.TestCaseResult
            (TestRunId, Sequence, Category, TestName, ObjectName, ScriptPath, FileSha256, Status, Expected, Actual,
             StartedUtc, DurationMs, ErrorNumber, ErrorLine, ErrorMessage, Details)
        SELECT @TestRunId, r.Sequence, r.Category, r.TestName, r.ObjectName, r.ScriptPath, r.FileSha256, r.Status, r.Expected, r.Actual,
               r.StartedUtc, r.DurationMs, r.ErrorNumber, r.ErrorLine, r.ErrorMessage, r.Details
        FROM @Results AS r;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_Complete
    @TestRunId      uniqueidentifier,
    @OverallStatus  nvarchar(20),
    @StatusMessage  nvarchar(2000),
    @CompletedUtc   datetime2(3)
AS
/* Records the outcome of a running test run (once). The totals are counted from the stored results. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @OverallStatus IS NULL OR @OverallStatus IN (N'Running', N'Interrupted')
        THROW 50704, N'A final test run status is required.', 1;

    UPDATE r
    SET OverallStatus = @OverallStatus,
        StatusMessage = @StatusMessage,
        CompletedUtc  = @CompletedUtc,
        DurationMs    = DATEDIFF_BIG(MILLISECOND, r.StartedUtc, @CompletedUtc),
        TotalTests    = c.Total,
        PassedTests   = c.Passed,
        FailedTests   = c.Failed,
        WarningTests  = c.Warnings,
        SkippedTests  = c.Skipped
    FROM dbo.TestRun AS r
    CROSS APPLY (SELECT Total    = COUNT(*),
                        Passed   = ISNULL(SUM(CASE WHEN t.Status = N'Passed'  THEN 1 ELSE 0 END), 0),
                        Failed   = ISNULL(SUM(CASE WHEN t.Status = N'Failed'  THEN 1 ELSE 0 END), 0),
                        Warnings = ISNULL(SUM(CASE WHEN t.Status = N'Warning' THEN 1 ELSE 0 END), 0),
                        Skipped  = ISNULL(SUM(CASE WHEN t.Status = N'Skipped' THEN 1 ELSE 0 END), 0)
                 FROM dbo.TestCaseResult AS t WHERE t.TestRunId = r.TestRunId) AS c
    WHERE r.TestRunId = @TestRunId
      AND r.OverallStatus = N'Running';

    IF @@ROWCOUNT = 0
        THROW 50705, N'The test run does not exist or has already completed.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_List
    @ServerName     nvarchar(256),
    @DatabaseName   nvarchar(128) = NULL,
    @Top            int = 100
AS
/* Most recent test runs on a server (optionally against one database), newest first. */
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 1000 THEN @Top ELSE 100 END)
           TestRunId, ServerName, DatabaseName, IsProduction, IsolationMode, RunMode, RepositoryFullName, BranchName, CommitSha,
           RestoreHistoryId, TotalTests, PassedTests, FailedTests, WarningTests, SkippedTests, OverallStatus, StatusMessage,
           ExecutedBy, MachineName, AppVersion, StartedUtc, CompletedUtc, DurationMs
    FROM dbo.TestRun
    WHERE ServerName = @ServerName
      AND (@DatabaseName IS NULL OR DatabaseName = @DatabaseName)
    ORDER BY StartedUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_Get
    @TestRunId uniqueidentifier
AS
/* A test run and its results (two result sets). */
BEGIN
    SET NOCOUNT ON;

    SELECT TestRunId, ServerName, DatabaseName, IsProduction, IsolationMode, RunMode, RepositoryFullName, BranchName, CommitSha,
           RestoreHistoryId, TotalTests, PassedTests, FailedTests, WarningTests, SkippedTests, OverallStatus, StatusMessage,
           ExecutedBy, MachineName, AppVersion, StartedUtc, CompletedUtc, DurationMs
    FROM dbo.TestRun
    WHERE TestRunId = @TestRunId;

    SELECT Sequence, Category, TestName, ObjectName, ScriptPath, FileSha256, Status, Expected, Actual,
           StartedUtc, DurationMs, ErrorNumber, ErrorLine, ErrorMessage, Details
    FROM dbo.TestCaseResult
    WHERE TestRunId = @TestRunId
    ORDER BY Sequence;
END
GO

GRANT EXECUTE ON TYPE::dbo.TestCaseResultList          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_Start          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_SaveResults    TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_Complete       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_List           TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_Get            TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 7)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (7, N'007_Phase8_TestRuns.sql', N'Phase 8: history of the test runs done with the tool.');
GO

PRINT 'Schema version 7 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
