/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 012_Phase12_QueryEditor.sql
  Phase  : 12 (Custom SQL Query Editor) of the extended plan
  Schema : version 12 (requires version 11)
  Purpose: Custom queries run in the SQL Query Editor are recorded in dbo.DataOperation (OperationType = 'Query',
           one row per execution). A query reports the rows it changed as one total, so:
             - dbo.DataOperation            new column RowsAffected (bigint NULL)
             - usp_DataOperation_Complete   new optional parameter @RowsAffected
             - usp_DataOperation_Search,
               usp_DataOperation_Get,
               usp_DataOperation_FindPrevious  also return RowsAffected; Search also matches Details

  Privacy: the SQL text of a query is never stored here. A query is recorded with metadata only: the SHA-256 of the
  executed text (FileSha256), its statement kinds, mode and options (Details), the objects it changes (ObjectName),
  the file name it was opened from (SourceName), row counts, duration, and the SQL Server error number and redacted
  message. Values typed in the query (literals, passwords, parameter values) are never stored.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 11)
    THROW 51000, N'Schema version 11 is required. Run 011_Phase11_DataExport.sql first.', 1;
GO

IF COL_LENGTH(N'dbo.DataOperation', N'RowsAffected') IS NULL
    ALTER TABLE dbo.DataOperation ADD RowsAffected bigint NULL;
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
    @CompletedUtc       datetime2(3),
    @FileSha256         char(64)        = NULL,
    @FileSizeBytes      bigint          = NULL,
    @RowsAffected       bigint          = NULL
AS
/* Records the outcome of a running operation (once). @FileSha256 and @FileSizeBytes describe the file the operation
   wrote (exports); NULL keeps the values recorded at the start (imports record the file they read).
   Version 12: @RowsAffected is the total of rows changed by a custom query (INSERT, UPDATE, DELETE and MERGE together,
   as SQL Server reports them); NULL when no such statement ran. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status IS NULL OR @Status IN (N'Running', N'Interrupted')
        THROW 51003, N'A final status is required.', 1;

    IF @FileSha256 IS NOT NULL AND (LEN(@FileSha256) <> 64 OR LOWER(@FileSha256) LIKE N'%[^0-9a-f]%')
        THROW 51005, N'@FileSha256 must be 64 hexadecimal digits.', 1;

    IF @FileSizeBytes IS NOT NULL AND @FileSizeBytes < 0
        THROW 51006, N'@FileSizeBytes cannot be negative.', 1;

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
        RowsAffected    = @RowsAffected,
        ErrorNumber     = @ErrorNumber,
        ErrorMessage    = @ErrorMessage,
        BackupHistoryId = @BackupHistoryId,
        FileSha256      = COALESCE(LOWER(@FileSha256), FileSha256),
        FileSizeBytes   = COALESCE(@FileSizeBytes, FileSizeBytes),
        CompletedUtc    = @CompletedUtc,
        DurationMs      = DATEDIFF_BIG(MILLISECOND, StartedUtc, @CompletedUtc)
    WHERE DataOperationId = @DataOperationId
      AND Status = N'Running';

    IF @@ROWCOUNT = 0
        THROW 51004, N'The operation does not exist or is already complete.', 1;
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
   matches the object, file name, mode, user, status message or error message.
   Version 12: also returns RowsAffected, and the text also matches the details (custom queries keep their statement
   kinds there, never the SQL text). */
BEGIN
    SET NOCOUNT ON;

    DECLARE @pattern nvarchar(450) = dbo.ufn_LikeContains(@Text);

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 2000 THEN @Top ELSE 200 END)
           o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs,
           o.RowsAffected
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
           OR o.StatusMessage LIKE @pattern OR o.ErrorMessage LIKE @pattern OR o.Details LIKE @pattern)
    ORDER BY o.StartedUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DataOperation_Get
    @DataOperationId uniqueidentifier
AS
/* One operation and its issues (two result sets). Version 12: also returns RowsAffected. */
BEGIN
    SET NOCOUNT ON;

    SELECT o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs,
           o.RowsAffected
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
   can be warned before importing the same data twice. Version 12: also returns RowsAffected. */
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
           o.DataOperationId, o.OperationType, o.ServerName, o.DatabaseName, o.ObjectName, o.IsProduction, o.SourceName, o.SourceFormat,
           o.FileSha256, o.FileSizeBytes, o.Mode, o.TransactionMode, o.BatchSize, o.Status, o.StatusMessage, o.RowsRead, o.RowsInserted,
           o.RowsUpdated, o.RowsDeleted, o.RowsSkipped, o.RowsRejected, o.RowsReturned, o.ErrorNumber, o.ErrorMessage, o.Details,
           o.BackupHistoryId, o.ExecutedBy, o.MachineName, o.AppVersion, o.StartedUtc, o.CompletedUtc, o.DurationMs,
           o.RowsAffected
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

GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Complete     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Search       TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Get          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_FindPrevious TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 12)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (12, N'012_Phase12_QueryEditor.sql', N'Phase 12: custom queries recorded in the data-operation history (rows affected; metadata only, never the SQL text).');
GO

PRINT 'Schema version 12 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
