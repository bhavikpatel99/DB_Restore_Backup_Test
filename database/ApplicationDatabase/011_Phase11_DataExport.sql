/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 011_Phase11_DataExport.sql
  Phase  : 11 (Data Export) of the extended plan
  Schema : version 11 (requires version 10)
  Purpose: Data exports are recorded in dbo.DataOperation (OperationType = 'Export', one row per exported table).
           An export only knows the SHA-256 and size of the file it wrote when it ends, so
           usp_DataOperation_Complete now also accepts them:
             - usp_DataOperation_Complete   new optional parameters @FileSha256 and @FileSizeBytes
                                            (NULL keeps the values given at the start, as imports do)
             - usp_DataOperation_Start      new optional parameter @InterruptRunningBeforeUtc: only Running
                                            operations that started before the calling application instance
                                            are marked Interrupted (an export runs one record per table, and
                                            an import may run at the same time in the same application)

  Privacy: as in version 10, no values from exported rows or filter values are stored. Filters are described by
  column names and operators only.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 10)
    THROW 51000, N'Schema version 10 is required. Run 010_Phase10_DataOperations.sql first.', 1;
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
    @FileSizeBytes      bigint          = NULL
AS
/* Records the outcome of a running operation (once). @FileSha256 and @FileSizeBytes describe the file the operation
   wrote (exports); NULL keeps the values recorded at the start (imports record the file they read). */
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

GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Complete TO [DbToolApplication];
GO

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
    @StartedUtc         datetime2(3),
    @InterruptRunningBeforeUtc datetime2(3) = NULL
AS
/* Records the start of a data operation (Status = Running). Operations of the same user and machine that are still
   Running were interrupted (the application ended during the operation); they are marked Interrupted.
   Version 11: with @InterruptRunningBeforeUtc (the time the calling application instance started), only operations
   that started before it are marked, so the other tables of a multi-table export and an import running at the same
   time in the same application are not. NULL keeps the version 10 behaviour. */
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
          AND MachineName = @MachineName
          AND DataOperationId <> @DataOperationId
          AND (@InterruptRunningBeforeUtc IS NULL OR StartedUtc < @InterruptRunningBeforeUtc);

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

GRANT EXECUTE ON OBJECT::dbo.usp_DataOperation_Start TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 11)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (11, N'011_Phase11_DataExport.sql', N'Phase 11: data export recorded in the data-operation history (file hash and size on completion; concurrent operations of one application instance).');
GO

PRINT 'Schema version 11 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
