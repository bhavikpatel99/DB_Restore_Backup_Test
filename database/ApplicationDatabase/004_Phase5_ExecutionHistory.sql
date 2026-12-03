/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 004_Phase5_ExecutionHistory.sql
  Phase  : 5
  Schema : version 4 (requires version 3)
  Purpose: History of SQL script executions.
             - dbo.ExecutionSession     one row per Run Selected / Run All
             - dbo.ScriptExecution      one row per script of a session (in execution order)
             - dbo.ExecutionLogEntry    detailed log of a session (messages, PRINT output, errors)
             - types dbo.ExecutionLogEntryList and dbo.Sha256List (table-valued parameters)
             - stored procedures: Start, SaveScript, AppendLog, Complete, Get, FindPrevious

  No secrets are stored: the target is recorded as server and database name only.
  Script content is identified by its SHA-256 hash, which is also used to warn before a script that
  already ran successfully on the same database is executed again.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 3)
    THROW 50400, N'Schema version 3 is required. Run 003_Phase3_RepositoryProfiles.sql first.', 1;
GO

/*----------------------------------------------------------------------------
  Tables
----------------------------------------------------------------------------*/
IF OBJECT_ID(N'dbo.ExecutionSession', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExecutionSession
    (
        ExecutionSessionId      uniqueidentifier NOT NULL,
        ServerName              nvarchar(256)   NOT NULL,   -- as reported by the server (@@SERVERNAME)
        DataSource              nvarchar(400)   NOT NULL,   -- as entered (server\instance,port)
        DatabaseName            nvarchar(128)   NOT NULL,
        ConnectionProfileName   nvarchar(100)   NULL,
        IsProduction            bit             NOT NULL,
        Environment             nvarchar(20)    NULL,
        RepositoryFullName      nvarchar(201)   NULL,
        BranchName              nvarchar(255)   NULL,
        CommitSha               varchar(64)     NULL,
        ScriptFolderPath        nvarchar(1024)  NULL,
        LocalFolder             nvarchar(1024)  NULL,
        RunMode                 nvarchar(20)    NOT NULL,
        FailurePolicy           nvarchar(30)    NOT NULL,
        TransactionMode         nvarchar(20)    NOT NULL,
        CommandTimeoutSeconds   int             NOT NULL,
        TotalScripts            int             NOT NULL,
        PassedScripts           int             NOT NULL CONSTRAINT DF_ExecutionSession_Passed DEFAULT (0),
        FailedScripts           int             NOT NULL CONSTRAINT DF_ExecutionSession_Failed DEFAULT (0),
        SkippedScripts          int             NOT NULL CONSTRAINT DF_ExecutionSession_Skipped DEFAULT (0),
        BackupStatus            nvarchar(20)    NOT NULL CONSTRAINT DF_ExecutionSession_BackupStatus DEFAULT (N'NotRequested'),
        BackupFile              nvarchar(1024)  NULL,
        RestoreStatus           nvarchar(20)    NOT NULL CONSTRAINT DF_ExecutionSession_RestoreStatus DEFAULT (N'NotApplicable'),
        OverallStatus           nvarchar(20)    NOT NULL,
        StatusMessage           nvarchar(2000)  NULL,
        ExecutedBy              nvarchar(256)   NOT NULL,
        MachineName             nvarchar(128)   NOT NULL,
        AppVersion              nvarchar(50)    NULL,
        StartedUtc              datetime2(3)    NOT NULL,
        CompletedUtc            datetime2(3)    NULL,
        DurationMs              bigint          NULL,
        CONSTRAINT PK_ExecutionSession PRIMARY KEY CLUSTERED (ExecutionSessionId),
        CONSTRAINT CK_ExecutionSession_RunMode CHECK (RunMode IN (N'RunSelected', N'RunAll')),
        CONSTRAINT CK_ExecutionSession_FailurePolicy CHECK (FailurePolicy IN (N'StopOnFirstFailure', N'ContinueOnFailure')),
        CONSTRAINT CK_ExecutionSession_TransactionMode CHECK (TransactionMode IN (N'None', N'PerScript')),
        CONSTRAINT CK_ExecutionSession_BackupStatus CHECK (BackupStatus IN (N'NotRequested', N'Succeeded', N'Failed', N'Skipped')),
        CONSTRAINT CK_ExecutionSession_RestoreStatus CHECK (RestoreStatus IN (N'NotApplicable', N'Succeeded', N'Failed')),
        CONSTRAINT CK_ExecutionSession_OverallStatus CHECK (OverallStatus IN (N'Running', N'Success', N'Failed', N'PartialSuccess', N'Cancelled', N'NoScripts', N'Interrupted')),
        CONSTRAINT CK_ExecutionSession_Counts CHECK (TotalScripts >= 0 AND PassedScripts >= 0 AND FailedScripts >= 0 AND SkippedScripts >= 0
                                                     AND PassedScripts + FailedScripts + SkippedScripts <= TotalScripts),
        CONSTRAINT CK_ExecutionSession_Sha CHECK (CommitSha IS NULL OR CommitSha NOT LIKE '%[^0-9a-fA-F]%')
    );

    CREATE INDEX IX_ExecutionSession_StartedUtc ON dbo.ExecutionSession (StartedUtc DESC)
        INCLUDE (ServerName, DatabaseName, OverallStatus, ExecutedBy);
    CREATE INDEX IX_ExecutionSession_Target ON dbo.ExecutionSession (ServerName, DatabaseName, StartedUtc DESC);
END
GO

IF OBJECT_ID(N'dbo.ScriptExecution', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ScriptExecution
    (
        ScriptExecutionId       bigint IDENTITY(1, 1) NOT NULL,
        ExecutionSessionId      uniqueidentifier NOT NULL,
        Sequence                int             NOT NULL,
        ScriptName              nvarchar(260)   NOT NULL,
        RelativePath            nvarchar(1024)  NOT NULL,
        LocalPath               nvarchar(2048)  NULL,
        FileSha256              char(64)        NULL,
        GitBlobSha              varchar(64)     NULL,
        LocalState              nvarchar(30)    NULL,       -- state of the local copy when executed (UpToDate, ModifiedLocally, ...)
        Status                  nvarchar(10)    NOT NULL,
        StartedUtc              datetime2(3)    NULL,
        CompletedUtc            datetime2(3)    NULL,
        DurationMs              bigint          NULL,
        BatchCount              int             NOT NULL CONSTRAINT DF_ScriptExecution_BatchCount DEFAULT (0),
        BatchesExecuted         int             NOT NULL CONSTRAINT DF_ScriptExecution_BatchesExecuted DEFAULT (0),
        RowsAffected            bigint          NULL,
        ErrorNumber             int             NULL,
        ErrorSeverity           tinyint         NULL,
        ErrorState              tinyint         NULL,
        ErrorLine               int             NULL,       -- line in the script file
        ErrorBatchNumber        int             NULL,
        ErrorProcedure          nvarchar(128)   NULL,
        ErrorMessage            nvarchar(4000)  NULL,
        TransactionOutcome      nvarchar(20)    NULL,
        SkipReason              nvarchar(400)   NULL,
        CONSTRAINT PK_ScriptExecution PRIMARY KEY CLUSTERED (ScriptExecutionId),
        CONSTRAINT FK_ScriptExecution_Session FOREIGN KEY (ExecutionSessionId) REFERENCES dbo.ExecutionSession (ExecutionSessionId),
        CONSTRAINT UQ_ScriptExecution_Session_Sequence UNIQUE (ExecutionSessionId, Sequence),
        CONSTRAINT CK_ScriptExecution_Status CHECK (Status IN (N'Pending', N'Running', N'Passed', N'Failed', N'Skipped')),
        CONSTRAINT CK_ScriptExecution_TransactionOutcome CHECK (TransactionOutcome IS NULL OR TransactionOutcome IN (N'None', N'Committed', N'RolledBack')),
        CONSTRAINT CK_ScriptExecution_Sha256 CHECK (FileSha256 IS NULL OR FileSha256 NOT LIKE '%[^0-9a-f]%'),
        CONSTRAINT CK_ScriptExecution_Sequence CHECK (Sequence > 0)
    );

    CREATE INDEX IX_ScriptExecution_FileSha256 ON dbo.ScriptExecution (FileSha256, Status) INCLUDE (ExecutionSessionId, StartedUtc);
END
GO

IF OBJECT_ID(N'dbo.ExecutionLogEntry', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ExecutionLogEntry
    (
        ExecutionLogEntryId     bigint IDENTITY(1, 1) NOT NULL,
        ExecutionSessionId      uniqueidentifier NOT NULL,
        LoggedUtc               datetime2(3)    NOT NULL,
        Level                   nvarchar(11)    NOT NULL,
        ScriptSequence          int             NULL,
        Message                 nvarchar(4000)  NOT NULL,
        CONSTRAINT PK_ExecutionLogEntry PRIMARY KEY CLUSTERED (ExecutionLogEntryId),
        CONSTRAINT FK_ExecutionLogEntry_Session FOREIGN KEY (ExecutionSessionId) REFERENCES dbo.ExecutionSession (ExecutionSessionId),
        CONSTRAINT CK_ExecutionLogEntry_Level CHECK (Level IN (N'Information', N'Warning', N'Error', N'Output'))
    );

    CREATE INDEX IX_ExecutionLogEntry_Session ON dbo.ExecutionLogEntry (ExecutionSessionId, ExecutionLogEntryId);
END
GO

/*----------------------------------------------------------------------------
  Table types (passed as table-valued parameters)
----------------------------------------------------------------------------*/
IF TYPE_ID(N'dbo.ExecutionLogEntryList') IS NULL
    CREATE TYPE dbo.ExecutionLogEntryList AS TABLE
    (
        LoggedUtc       datetime2(3)    NOT NULL,
        Level           nvarchar(11)    NOT NULL,
        ScriptSequence  int             NULL,
        Message         nvarchar(4000)  NOT NULL
    );
GO

IF TYPE_ID(N'dbo.Sha256List') IS NULL
    CREATE TYPE dbo.Sha256List AS TABLE
    (
        FileSha256      char(64)        NOT NULL PRIMARY KEY
    );
GO

/*----------------------------------------------------------------------------
  Procedures
----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_ExecutionSession_Start
    @ExecutionSessionId     uniqueidentifier,
    @ServerName             nvarchar(256),
    @DataSource             nvarchar(400),
    @DatabaseName           nvarchar(128),
    @ConnectionProfileName  nvarchar(100),
    @IsProduction           bit,
    @Environment            nvarchar(20),
    @RepositoryFullName     nvarchar(201),
    @BranchName             nvarchar(255),
    @CommitSha              varchar(64),
    @ScriptFolderPath       nvarchar(1024),
    @LocalFolder            nvarchar(1024),
    @RunMode                nvarchar(20),
    @FailurePolicy          nvarchar(30),
    @TransactionMode        nvarchar(20),
    @CommandTimeoutSeconds  int,
    @TotalScripts           int,
    @ExecutedBy             nvarchar(256),
    @MachineName            nvarchar(128),
    @AppVersion             nvarchar(50),
    @StartedUtc             datetime2(3)
AS
/* Records the start of an execution session (OverallStatus = Running).
   Sessions of the same user on the same machine that are still "Running" were interrupted
   (the application ended during the run); they are marked Interrupted. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ExecutionSessionId IS NULL OR NULLIF(@ServerName, N'') IS NULL OR NULLIF(@DatabaseName, N'') IS NULL
       OR NULLIF(@ExecutedBy, N'') IS NULL OR NULLIF(@MachineName, N'') IS NULL
        THROW 50401, N'Session id, server, database, user and machine are required.', 1;

    IF EXISTS (SELECT 1 FROM dbo.ExecutionSession WHERE ExecutionSessionId = @ExecutionSessionId)
        THROW 50402, N'An execution session with this id already exists.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.ExecutionSession
        SET OverallStatus = N'Interrupted',
            StatusMessage = N'The application ended before the session completed.',
            CompletedUtc  = @StartedUtc
        WHERE OverallStatus = N'Running'
          AND ExecutedBy = @ExecutedBy
          AND MachineName = @MachineName;

        INSERT INTO dbo.ExecutionSession
            (ExecutionSessionId, ServerName, DataSource, DatabaseName, ConnectionProfileName, IsProduction, Environment,
             RepositoryFullName, BranchName, CommitSha, ScriptFolderPath, LocalFolder, RunMode, FailurePolicy, TransactionMode,
             CommandTimeoutSeconds, TotalScripts, OverallStatus, ExecutedBy, MachineName, AppVersion, StartedUtc)
        VALUES
            (@ExecutionSessionId, @ServerName, ISNULL(@DataSource, @ServerName), @DatabaseName, @ConnectionProfileName, @IsProduction, @Environment,
             @RepositoryFullName, @BranchName, @CommitSha, @ScriptFolderPath, @LocalFolder, @RunMode, @FailurePolicy, @TransactionMode,
             @CommandTimeoutSeconds, @TotalScripts, N'Running', @ExecutedBy, @MachineName, @AppVersion, @StartedUtc);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ScriptExecution_Save
    @ExecutionSessionId     uniqueidentifier,
    @Sequence               int,
    @ScriptName             nvarchar(260),
    @RelativePath           nvarchar(1024),
    @LocalPath              nvarchar(2048),
    @FileSha256             char(64),
    @GitBlobSha             varchar(64),
    @LocalState             nvarchar(30),
    @Status                 nvarchar(10),
    @StartedUtc             datetime2(3),
    @CompletedUtc           datetime2(3),
    @DurationMs             bigint,
    @BatchCount             int,
    @BatchesExecuted        int,
    @RowsAffected           bigint,
    @ErrorNumber            int,
    @ErrorSeverity          tinyint,
    @ErrorState             tinyint,
    @ErrorLine              int,
    @ErrorBatchNumber       int,
    @ErrorProcedure         nvarchar(128),
    @ErrorMessage           nvarchar(4000),
    @TransactionOutcome     nvarchar(20),
    @SkipReason             nvarchar(400)
AS
/* Inserts or updates the result of one script of a running session. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ExecutionSession WHERE ExecutionSessionId = @ExecutionSessionId AND OverallStatus = N'Running')
        THROW 50403, N'The execution session does not exist or has already completed.', 1;

    UPDATE dbo.ScriptExecution
    SET ScriptName = @ScriptName, RelativePath = @RelativePath, LocalPath = @LocalPath, FileSha256 = @FileSha256,
        GitBlobSha = @GitBlobSha, LocalState = @LocalState, Status = @Status, StartedUtc = @StartedUtc,
        CompletedUtc = @CompletedUtc, DurationMs = @DurationMs, BatchCount = @BatchCount, BatchesExecuted = @BatchesExecuted,
        RowsAffected = @RowsAffected, ErrorNumber = @ErrorNumber, ErrorSeverity = @ErrorSeverity, ErrorState = @ErrorState,
        ErrorLine = @ErrorLine, ErrorBatchNumber = @ErrorBatchNumber, ErrorProcedure = @ErrorProcedure,
        ErrorMessage = @ErrorMessage, TransactionOutcome = @TransactionOutcome, SkipReason = @SkipReason
    WHERE ExecutionSessionId = @ExecutionSessionId
      AND Sequence = @Sequence;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.ScriptExecution
            (ExecutionSessionId, Sequence, ScriptName, RelativePath, LocalPath, FileSha256, GitBlobSha, LocalState, Status,
             StartedUtc, CompletedUtc, DurationMs, BatchCount, BatchesExecuted, RowsAffected, ErrorNumber, ErrorSeverity,
             ErrorState, ErrorLine, ErrorBatchNumber, ErrorProcedure, ErrorMessage, TransactionOutcome, SkipReason)
        VALUES
            (@ExecutionSessionId, @Sequence, @ScriptName, @RelativePath, @LocalPath, @FileSha256, @GitBlobSha, @LocalState, @Status,
             @StartedUtc, @CompletedUtc, @DurationMs, ISNULL(@BatchCount, 0), ISNULL(@BatchesExecuted, 0), @RowsAffected, @ErrorNumber, @ErrorSeverity,
             @ErrorState, @ErrorLine, @ErrorBatchNumber, @ErrorProcedure, @ErrorMessage, @TransactionOutcome, @SkipReason);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ExecutionLog_Append
    @ExecutionSessionId uniqueidentifier,
    @Entries            dbo.ExecutionLogEntryList READONLY
AS
/* Appends log entries to a session. Entries are kept in the order they are passed. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ExecutionSession WHERE ExecutionSessionId = @ExecutionSessionId)
        THROW 50404, N'The execution session does not exist.', 1;

    INSERT INTO dbo.ExecutionLogEntry (ExecutionSessionId, LoggedUtc, Level, ScriptSequence, Message)
    SELECT @ExecutionSessionId, e.LoggedUtc, e.Level, e.ScriptSequence, e.Message
    FROM @Entries AS e
    ORDER BY e.LoggedUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ExecutionSession_Complete
    @ExecutionSessionId uniqueidentifier,
    @OverallStatus      nvarchar(20),
    @PassedScripts      int,
    @FailedScripts      int,
    @SkippedScripts     int,
    @StatusMessage      nvarchar(2000),
    @BackupStatus       nvarchar(20) = N'NotRequested',
    @BackupFile         nvarchar(1024) = NULL,
    @CompletedUtc       datetime2(3),
    @RestoreStatus      nvarchar(20) = N'NotApplicable'
AS
/* Records the outcome of a running session. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @OverallStatus IS NULL OR @OverallStatus IN (N'Running', N'Interrupted')
        THROW 50405, N'A final overall status is required.', 1;

    UPDATE dbo.ExecutionSession
    SET OverallStatus  = @OverallStatus,
        PassedScripts  = @PassedScripts,
        FailedScripts  = @FailedScripts,
        SkippedScripts = @SkippedScripts,
        StatusMessage  = @StatusMessage,
        BackupStatus   = ISNULL(@BackupStatus, N'NotRequested'),
        BackupFile     = @BackupFile,
        RestoreStatus  = ISNULL(@RestoreStatus, N'NotApplicable'),
        CompletedUtc   = @CompletedUtc,
        DurationMs     = DATEDIFF_BIG(MILLISECOND, StartedUtc, @CompletedUtc)
    WHERE ExecutionSessionId = @ExecutionSessionId
      AND OverallStatus = N'Running';

    IF @@ROWCOUNT = 0
        THROW 50403, N'The execution session does not exist or has already completed.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ExecutionSession_Get
    @ExecutionSessionId uniqueidentifier
AS
/* One session: 1) the session row, 2) its scripts in execution order, 3) its log. */
BEGIN
    SET NOCOUNT ON;

    SELECT ExecutionSessionId, ServerName, DataSource, DatabaseName, ConnectionProfileName, IsProduction, Environment,
           RepositoryFullName, BranchName, CommitSha, ScriptFolderPath, LocalFolder, RunMode, FailurePolicy, TransactionMode,
           CommandTimeoutSeconds, TotalScripts, PassedScripts, FailedScripts, SkippedScripts, BackupStatus, BackupFile,
           RestoreStatus, OverallStatus, StatusMessage, ExecutedBy, MachineName, AppVersion, StartedUtc, CompletedUtc, DurationMs
    FROM dbo.ExecutionSession
    WHERE ExecutionSessionId = @ExecutionSessionId;

    SELECT ScriptExecutionId, Sequence, ScriptName, RelativePath, LocalPath, FileSha256, GitBlobSha, LocalState, Status,
           StartedUtc, CompletedUtc, DurationMs, BatchCount, BatchesExecuted, RowsAffected, ErrorNumber, ErrorSeverity,
           ErrorState, ErrorLine, ErrorBatchNumber, ErrorProcedure, ErrorMessage, TransactionOutcome, SkipReason
    FROM dbo.ScriptExecution
    WHERE ExecutionSessionId = @ExecutionSessionId
    ORDER BY Sequence;

    SELECT ExecutionLogEntryId, LoggedUtc, Level, ScriptSequence, Message
    FROM dbo.ExecutionLogEntry
    WHERE ExecutionSessionId = @ExecutionSessionId
    ORDER BY ExecutionLogEntryId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ScriptExecution_FindPrevious
    @ServerName     nvarchar(256),
    @DatabaseName   nvarchar(128),
    @Hashes         dbo.Sha256List READONLY
AS
/* For each script hash: the most recent successful execution on the same server and database.
   Used to warn before the same script content is executed twice. */
BEGIN
    SET NOCOUNT ON;

    SELECT FileSha256, ScriptName, RelativePath, ExecutionSessionId, StartedUtc, ExecutedBy, CommitSha, BranchName
    FROM
    (
        SELECT se.FileSha256, se.ScriptName, se.RelativePath, se.ExecutionSessionId, se.StartedUtc,
               s.ExecutedBy, s.CommitSha, s.BranchName,
               rn = ROW_NUMBER() OVER (PARTITION BY se.FileSha256 ORDER BY se.StartedUtc DESC, se.ScriptExecutionId DESC)
        FROM @Hashes AS h
        JOIN dbo.ScriptExecution AS se ON se.FileSha256 = h.FileSha256 AND se.Status = N'Passed'
        JOIN dbo.ExecutionSession AS s ON s.ExecutionSessionId = se.ExecutionSessionId
        WHERE s.ServerName = @ServerName
          AND s.DatabaseName = @DatabaseName
    ) AS latest
    WHERE latest.rn = 1;
END
GO

/*----------------------------------------------------------------------------
  Permissions
----------------------------------------------------------------------------*/
GRANT EXECUTE ON TYPE::dbo.ExecutionLogEntryList            TO [DbToolApplication];
GRANT EXECUTE ON TYPE::dbo.Sha256List                       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ExecutionSession_Start     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ScriptExecution_Save       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ExecutionLog_Append        TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ExecutionSession_Complete  TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ExecutionSession_Get       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ScriptExecution_FindPrevious TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 4)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (4, N'004_Phase5_ExecutionHistory.sql', N'Phase 5: execution sessions, script results and execution logs.');
GO

PRINT 'Schema version 4 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
