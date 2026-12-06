/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 010_Phase10_DataOperations.sql
  Phase  : 10 (Data Import) of the extended plan
  Schema : version 10 (requires version 9)
  Purpose: The central history of data operations: imports (Phase 10), and later exports, custom queries, table
           edits and object executions (Phases 11-15), searched together on the history pages.
             - dbo.DataOperation            one row per operation: target, file name, mode, counts, status, timing
             - dbo.DataOperationIssue       validation and row problems of an operation (row, column, message)
             - dbo.DataOperationIssueList   table type for saving issues in one call
             - usp_DataOperation_Start, _Complete, _SaveIssues, _Search, _Get, _FindPrevious

  Privacy: values from imported files, query parameters and query results are never stored here. An issue holds the
  row number, the column and the message only. File names are stored without their folder.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 9)
    THROW 51000, N'Schema version 9 is required. Run 009_Phase10_Security.sql first.', 1;
GO

/*-----------------------------------------------------------------------------
  Tables
-----------------------------------------------------------------------------*/
IF OBJECT_ID(N'dbo.DataOperation', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DataOperation
    (
        DataOperationId     uniqueidentifier NOT NULL,
        OperationType       nvarchar(30)    NOT NULL,
        ServerName          nvarchar(256)   NOT NULL,
        DatabaseName        nvarchar(128)   NULL,
        ObjectName          nvarchar(1000)  NULL,
        IsProduction        bit             NOT NULL CONSTRAINT DF_DataOperation_IsProduction DEFAULT (0),
        SourceName          nvarchar(260)   NULL,
        SourceFormat        nvarchar(20)    NULL,
        FileSha256          char(64)        NULL,
        FileSizeBytes       bigint          NULL,
        Mode                nvarchar(30)    NULL,
        TransactionMode     nvarchar(30)    NULL,
        BatchSize           int             NULL,
        Status              nvarchar(30)    NOT NULL,
        StatusMessage       nvarchar(2000)  NULL,
        RowsRead            bigint          NULL,
        RowsInserted        bigint          NULL,
        RowsUpdated         bigint          NULL,
        RowsDeleted         bigint          NULL,
        RowsSkipped         bigint          NULL,
        RowsRejected        bigint          NULL,
        RowsReturned        bigint          NULL,
        ErrorNumber         int             NULL,
        ErrorMessage        nvarchar(2000)  NULL,
        Details             nvarchar(4000)  NULL,
        BackupHistoryId     bigint          NULL,
        ExecutedBy          nvarchar(256)   NOT NULL,
        MachineName         nvarchar(128)   NOT NULL,
        AppVersion          nvarchar(50)    NULL,
        StartedUtc          datetime2(3)    NOT NULL,
        CompletedUtc        datetime2(3)    NULL,
        DurationMs          bigint          NULL,
        CONSTRAINT PK_DataOperation PRIMARY KEY NONCLUSTERED (DataOperationId),
        CONSTRAINT CK_DataOperation_Type CHECK (OperationType IN (N'Import', N'Export', N'Query', N'TableEdit', N'ObjectExecution')),
        CONSTRAINT CK_DataOperation_Status CHECK (Status IN (N'Running', N'Succeeded', N'CompletedWithWarnings', N'PartiallyCompleted', N'Failed', N'Cancelled', N'Interrupted')),
        CONSTRAINT CK_DataOperation_Sha256 CHECK (FileSha256 IS NULL OR FileSha256 NOT LIKE N'%[^0-9a-f]%'),
        CONSTRAINT CK_DataOperation_SourceName CHECK (SourceName IS NULL OR (CHARINDEX(N'\', SourceName) = 0 AND CHARINDEX(N'/', SourceName) = 0)),
        CONSTRAINT FK_DataOperation_BackupHistory FOREIGN KEY (BackupHistoryId) REFERENCES dbo.BackupHistory (BackupHistoryId)
    );

    CREATE CLUSTERED INDEX CIX_DataOperation_StartedUtc ON dbo.DataOperation (StartedUtc);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DataOperation_Target' AND object_id = OBJECT_ID(N'dbo.DataOperation'))
    CREATE INDEX IX_DataOperation_Target ON dbo.DataOperation (ServerName, DatabaseName, OperationType, StartedUtc DESC) INCLUDE (ObjectName, Status, FileSha256);
GO

IF OBJECT_ID(N'dbo.DataOperationIssue', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DataOperationIssue
    (
        DataOperationIssueId bigint IDENTITY(1, 1) NOT NULL,
        DataOperationId     uniqueidentifier NOT NULL,
        Sequence            int             NOT NULL,
        Severity            nvarchar(10)    NOT NULL,
        RowNumber           bigint          NULL,
        Location            nvarchar(100)   NULL,
        ColumnName          nvarchar(128)   NULL,
        Message             nvarchar(1000)  NOT NULL,
        CONSTRAINT PK_DataOperationIssue PRIMARY KEY CLUSTERED (DataOperationIssueId),
        CONSTRAINT CK_DataOperationIssue_Severity CHECK (Severity IN (N'Error', N'Warning')),
        CONSTRAINT FK_DataOperationIssue_DataOperation FOREIGN KEY (DataOperationId) REFERENCES dbo.DataOperation (DataOperationId) ON DELETE CASCADE
    );

    CREATE INDEX IX_DataOperationIssue_Operation ON dbo.DataOperationIssue (DataOperationId, Sequence);
END
GO

IF TYPE_ID(N'dbo.DataOperationIssueList') IS NULL
    CREATE TYPE dbo.DataOperationIssueList AS TABLE
    (
        Sequence        int             NOT NULL PRIMARY KEY,
        Severity        nvarchar(10)    NOT NULL,
        RowNumber       bigint          NULL,
        Location        nvarchar(100)   NULL,
        ColumnName      nvarchar(128)   NULL,
        Message         nvarchar(1000)  NOT NULL
    );
GO

/*-----------------------------------------------------------------------------
  Procedures
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_Start
    @DataOperationId    uniqueidentifier,
    @OperationType      nvarchar(30),
    @ServerName         nvarchar(256),
    @DatabaseName       nvarchar(128),
    @ObjectName         nvarchar(1000),
    @IsProduction       bit,
    @SourceName         nvarchar(260),
    @SourceFormat       nvarchar(20),
    @FileSha256         char(64),
    @FileSizeBytes      bigint,
    @Mode               nvarchar(30),
    @TransactionMode    nvarchar(30),
    @BatchSize          int,
    @Details            nvarchar(4000),
    @ExecutedBy         nvarchar(256),
    @MachineName        nvarchar(128),
    @AppVersion         nvarchar(50),
    @StartedUtc         datetime2(3)
AS
/* Records the start of a data operation (Status = Running). Operations of the same user and machine that are still
   Running were interrupted (the application ended during the operation); they are marked Interrupted. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DataOperationId IS NULL OR NULLIF(@OperationType, N'') IS NULL OR NULLIF(@ServerName, N'') IS NULL
       OR NULLIF(@ExecutedBy, N'') IS NULL OR NULLIF(@MachineName, N'') IS NULL OR @StartedUtc IS NULL
        THROW 51001, N'Operation id, type, server, user, machine and start time are required.', 1;

    IF @SourceName IS NOT NULL AND (CHARINDEX(N'\', @SourceName) > 0 OR CHARINDEX(N'/', @SourceName) > 0)
        THROW 51002, N'@SourceName must be a file name without its folder.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.DataOperation
        SET Status = N'Interrupted',
            StatusMessage = N'The application ended before the operation completed.',
            CompletedUtc = @StartedUtc,
            DurationMs = DATEDIFF_BIG(MILLISECOND, StartedUtc, @StartedUtc)
        WHERE Status = N'Running'
          AND ExecutedBy = @ExecutedBy
          AND MachineName = @MachineName;

        INSERT INTO dbo.DataOperation
            (DataOperationId, OperationType, ServerName, DatabaseName, ObjectName, IsProduction, SourceName, SourceFormat, FileSha256,
             FileSizeBytes, Mode, TransactionMode, BatchSize, Status, Details, ExecutedBy, MachineName, AppVersion, StartedUtc)
        VALUES
            (@DataOperationId, @OperationType, @ServerName, @DatabaseName, @ObjectName, ISNULL(@IsProduction, 0), @SourceName, @SourceFormat,
             LOWER(@FileSha256), @FileSizeBytes, @Mode, @TransactionMode, @BatchSize, N'Running', @Details, @ExecutedBy, @MachineName, @AppVersion, @StartedUtc);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_Complete
    @DataOperationId    uniqueidentifier,
    @Status             nvarchar(30),
    @StatusMessage      nvarchar(2000),
    @RowsRead           bigint,
    @RowsInserted       bigint,
    @RowsUpdated        bigint,
    @RowsDeleted        bigint,
    @RowsSkipped        bigint,
    @RowsRejected       bigint,
    @RowsReturned       bigint,
    @ErrorNumber        int,
    @ErrorMessage       nvarchar(2000),
    @BackupHistoryId    bigint,
    @CompletedUtc       datetime2(3)
AS
/* Records the outcome of a running operation (once). */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status IS NULL OR @Status IN (N'Running', N'Interrupted')
        THROW 51003, N'A final status is required.', 1;

    UPDATE dbo.DataOperation
    SET Status          = @Status,
        StatusMessage   = @StatusMessage,
        RowsRead        = @RowsRead,
        RowsInserted    = @RowsInserted,
        RowsUpdated     = @RowsUpdated,
        RowsDeleted     = @RowsDeleted,
        RowsSkipped     = @RowsSkipped,
        RowsRejected    = @RowsRejected,
        RowsReturned    = @RowsReturned,
        ErrorNumber     = @ErrorNumber,
        ErrorMessage    = @ErrorMessage,
        BackupHistoryId = @BackupHistoryId,
        CompletedUtc    = @CompletedUtc,
        DurationMs      = DATEDIFF_BIG(MILLISECOND, StartedUtc, @CompletedUtc)
    WHERE DataOperationId = @DataOperationId
      AND Status = N'Running';

    IF @@ROWCOUNT = 0
        THROW 51004, N'The operation does not exist or is already complete.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_SaveIssues
    @DataOperationId    uniqueidentifier,
    @Issues             dbo.DataOperationIssueList READONLY
AS
/* Stores the issues of an operation (replacing earlier ones); at most 1000 are kept. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.DataOperation WHERE DataOperationId = @DataOperationId)
        THROW 51005, N'The operation does not exist.', 1;

    BEGIN TRANSACTION;

    DELETE FROM dbo.DataOperationIssue WHERE DataOperationId = @DataOperationId;

    INSERT INTO dbo.DataOperationIssue (DataOperationId, Sequence, Severity, RowNumber, Location, ColumnName, Message)
    SELECT TOP (1000) @DataOperationId, i.Sequence, i.Severity, i.RowNumber, i.Location, i.ColumnName, i.Message
    FROM @Issues AS i
    ORDER BY i.Sequence;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_Search
    @OperationType  nvarchar(30)    = NULL,
    @ServerName     nvarchar(256)   = NULL,
    @DatabaseName   nvarchar(128)   = NULL,
    @ObjectName     nvarchar(1000)  = NULL,
    @Status         nvarchar(30)    = NULL,
    @FromUtc        datetime2(3)    = NULL,
    @ToUtc          datetime2(3)    = NULL,
    @Text           nvarchar(200)   = NULL,
    @Top            int             = 200
AS
/* Data operations, newest first. Type, server, database, object and status match exactly (case-insensitive); the text
   matches the object, file name, mode, user, status message or error message. */
BEGIN
    SET NOCOUNT ON;

    DECLARE @pattern nvarchar(450) = dbo.ufn_LikeContains(@Text);

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 2000 THEN @Top ELSE 200 END)
           o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs
    FROM dbo.DataOperation AS o
    WHERE (@OperationType IS NULL OR o.OperationType = @OperationType)
      AND (@ServerName IS NULL OR o.ServerName = @ServerName)
      AND (@DatabaseName IS NULL OR o.DatabaseName = @DatabaseName)
      AND (@ObjectName IS NULL OR o.ObjectName = @ObjectName)
      AND (@Status IS NULL OR o.Status = @Status)
      AND (@FromUtc IS NULL OR o.StartedUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR o.StartedUtc < @ToUtc)
      AND (@pattern IS NULL
           OR o.ObjectName LIKE @pattern OR o.SourceName LIKE @pattern OR o.Mode LIKE @pattern OR o.ExecutedBy LIKE @pattern
           OR o.StatusMessage LIKE @pattern OR o.ErrorMessage LIKE @pattern)
    ORDER BY o.StartedUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_Get
    @DataOperationId uniqueidentifier
AS
/* One operation and its issues (two result sets). */
BEGIN
    SET NOCOUNT ON;

    SELECT o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs
    FROM dbo.DataOperation AS o
    WHERE o.DataOperationId = @DataOperationId;

    SELECT i.Sequence, i.Severity, i.RowNumber, i.Location, i.ColumnName, i.Message
    FROM dbo.DataOperationIssue AS i
    WHERE i.DataOperationId = @DataOperationId
    ORDER BY i.Sequence;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_FindPrevious
    @OperationType  nvarchar(30),
    @ServerName     nvarchar(256),
    @DatabaseName   nvarchar(128),
    @ObjectName     nvarchar(1000),
    @FileSha256     char(64)
AS
/* The latest operation of this type that already applied the same file (same SHA-256) to the same object, so the user
   can be warned before importing the same data twice. */
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
           o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs
    FROM dbo.DataOperation AS o
    WHERE o.OperationType = @OperationType
      AND o.ServerName = @ServerName
      AND o.DatabaseName = @DatabaseName
      AND o.ObjectName = @ObjectName
      AND o.FileSha256 = LOWER(@FileSha256)
      AND o.Status IN (N'Succeeded', N'CompletedWithWarnings', N'PartiallyCompleted')
    ORDER BY o.StartedUtc DESC;
END
GO

/*-----------------------------------------------------------------------------
  Permissions: EXECUTE only; no table access
-----------------------------------------------------------------------------*/
GRANT EXECUTE ON TYPE::dbo.DataOperationIssueList           TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Start        TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Complete     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_SaveIssues   TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Search       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Get          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_FindPrevious TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 10)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (10, N'010_Phase10_DataOperations.sql', N'Phase 10: data import and the central data-operation history.');
GO

PRINT 'Schema version 10 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
