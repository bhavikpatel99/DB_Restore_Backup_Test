/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 008_Phase9_Reporting.sql
  Phase  : 9
  Schema : version 8 (requires version 7)
  Purpose: Searching the execution and test history for the Execution History and Reports pages.
             - usp_ExecutionSession_Search   execution sessions by server, database, status, period and text
             - usp_TestRun_Search            test runs by the same criteria
             - usp_History_GetFilterValues   servers and databases that have history (for the filters)

  Search text is matched with LIKE after escaping its wildcards; nothing is concatenated into SQL.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 7)
    THROW 50800, N'Schema version 7 is required. Run 007_Phase8_TestRuns.sql first.', 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TestRun_StartedUtc' AND object_id = OBJECT_ID(N'dbo.TestRun'))
    CREATE INDEX IX_TestRun_StartedUtc ON dbo.TestRun (StartedUtc DESC) INCLUDE (ServerName, DatabaseName, OverallStatus);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ScriptExecution_Session' AND object_id = OBJECT_ID(N'dbo.ScriptExecution'))
    CREATE INDEX IX_ScriptExecution_Session ON dbo.ScriptExecution (ExecutionSessionId) INCLUDE (ScriptName, RelativePath);
GO

CREATE OR ALTER FUNCTION dbo.ufn_LikeContains (@Text nvarchar(200))
RETURNS nvarchar(450)
WITH SCHEMABINDING
AS
/* '%text%' with the LIKE wildcards of the text escaped ([, %, _), or NULL for empty text. */
BEGIN
    IF NULLIF(LTRIM(RTRIM(@Text)), N'') IS NULL
        RETURN NULL;

    RETURN N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Text)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%';
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ExecutionSession_Search
    @ServerName     nvarchar(256)   = NULL,
    @DatabaseName   nvarchar(128)   = NULL,
    @OverallStatus  nvarchar(20)    = NULL,
    @FromUtc        datetime2(3)    = NULL,
    @ToUtc          datetime2(3)    = NULL,
    @Text           nvarchar(200)   = NULL,
    @Top            int             = 200
AS
/* Execution sessions, newest first. Server and database match exactly (case-insensitive); the text matches the
   repository, branch, commit, user, session id, status message or a script name or path. */
BEGIN
    SET NOCOUNT ON;

    DECLARE @pattern nvarchar(450) = dbo.ufn_LikeContains(@Text);

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 2000 THEN @Top ELSE 200 END)
           s.ExecutionSessionId, s.ServerName, s.DataSource, s.DatabaseName, s.ConnectionProfileName, s.IsProduction, s.Environment,
           s.RepositoryFullName, s.BranchName, s.CommitSha, s.ScriptFolderPath, s.LocalFolder, s.RunMode, s.FailurePolicy, s.TransactionMode,
           s.CommandTimeoutSeconds, s.TotalScripts, s.PassedScripts, s.FailedScripts, s.SkippedScripts, s.BackupStatus, s.BackupFile,
           s.RestoreStatus, s.OverallStatus, s.StatusMessage, s.ExecutedBy, s.MachineName, s.AppVersion, s.StartedUtc, s.CompletedUtc, s.DurationMs
    FROM dbo.ExecutionSession AS s
    WHERE (@ServerName IS NULL OR s.ServerName = @ServerName)
      AND (@DatabaseName IS NULL OR s.DatabaseName = @DatabaseName)
      AND (@OverallStatus IS NULL OR s.OverallStatus = @OverallStatus)
      AND (@FromUtc IS NULL OR s.StartedUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR s.StartedUtc < @ToUtc)
      AND (@pattern IS NULL
           OR s.RepositoryFullName LIKE @pattern OR s.BranchName LIKE @pattern OR s.CommitSha LIKE @pattern
           OR s.ExecutedBy LIKE @pattern OR s.StatusMessage LIKE @pattern
           OR CONVERT(nvarchar(36), s.ExecutionSessionId) LIKE @pattern
           OR EXISTS (SELECT 1 FROM dbo.ScriptExecution AS x
                      WHERE x.ExecutionSessionId = s.ExecutionSessionId AND (x.ScriptName LIKE @pattern OR x.RelativePath LIKE @pattern)))
    ORDER BY s.StartedUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TestRun_Search
    @ServerName     nvarchar(256)   = NULL,
    @DatabaseName   nvarchar(128)   = NULL,
    @OverallStatus  nvarchar(20)    = NULL,
    @FromUtc        datetime2(3)    = NULL,
    @ToUtc          datetime2(3)    = NULL,
    @Text           nvarchar(200)   = NULL,
    @Top            int             = 200
AS
/* Test runs, newest first; the text matches the repository, branch, commit, user, run id or a test name or script. */
BEGIN
    SET NOCOUNT ON;

    DECLARE @pattern nvarchar(450) = dbo.ufn_LikeContains(@Text);

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 2000 THEN @Top ELSE 200 END)
           r.TestRunId, r.ServerName, r.DatabaseName, r.IsProduction, r.IsolationMode, r.RunMode, r.RepositoryFullName, r.BranchName, r.CommitSha,
           r.RestoreHistoryId, r.TotalTests, r.PassedTests, r.FailedTests, r.WarningTests, r.SkippedTests, r.OverallStatus, r.StatusMessage,
           r.ExecutedBy, r.MachineName, r.AppVersion, r.StartedUtc, r.CompletedUtc, r.DurationMs
    FROM dbo.TestRun AS r
    WHERE (@ServerName IS NULL OR r.ServerName = @ServerName)
      AND (@DatabaseName IS NULL OR r.DatabaseName = @DatabaseName)
      AND (@OverallStatus IS NULL OR r.OverallStatus = @OverallStatus)
      AND (@FromUtc IS NULL OR r.StartedUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR r.StartedUtc < @ToUtc)
      AND (@pattern IS NULL
           OR r.RepositoryFullName LIKE @pattern OR r.BranchName LIKE @pattern OR r.CommitSha LIKE @pattern
           OR r.ExecutedBy LIKE @pattern OR r.StatusMessage LIKE @pattern
           OR CONVERT(nvarchar(36), r.TestRunId) LIKE @pattern
           OR EXISTS (SELECT 1 FROM dbo.TestCaseResult AS t
                      WHERE t.TestRunId = r.TestRunId AND (t.TestName LIKE @pattern OR t.ScriptPath LIKE @pattern OR t.ObjectName LIKE @pattern)))
    ORDER BY r.StartedUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_History_GetFilterValues
AS
/* Servers and databases that appear in the execution or test history (two result sets). */
BEGIN
    SET NOCOUNT ON;

    SELECT ServerName FROM dbo.ExecutionSession
    UNION
    SELECT ServerName FROM dbo.TestRun
    ORDER BY ServerName;

    SELECT DatabaseName FROM dbo.ExecutionSession
    UNION
    SELECT DatabaseName FROM dbo.TestRun
    ORDER BY DatabaseName;
END
GO

GRANT EXECUTE ON OBJECT::dbo.usp_ExecutionSession_Search  TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_TestRun_Search           TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_History_GetFilterValues  TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 8)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (8, N'008_Phase9_Reporting.sql', N'Phase 9: searching the execution and test history.');
GO

PRINT 'Schema version 8 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
