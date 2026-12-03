/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 006_Phase7_RestoreHistory.sql
  Phase  : 7
  Schema : version 6 (requires version 5)
  Purpose: History of the restores done with the tool.
             - dbo.RestoreHistory   one row per restore (source backup, target database, safety backup,
                                     outcome, verification of the restored database)
             - stored procedures: Start, Complete, List

  Paths are paths on the SQL Server computer. No secrets are stored.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 5)
    THROW 50600, N'Schema version 5 is required. Run 005_Phase6_BackupHistory.sql first.', 1;
GO

/*----------------------------------------------------------------------------
  BackupHistory: a third purpose, PreRestore (backup of a database just before a restore replaces it).
----------------------------------------------------------------------------*/
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BackupHistory_Purpose' AND definition NOT LIKE N'%PreRestore%')
    ALTER TABLE dbo.BackupHistory DROP CONSTRAINT CK_BackupHistory_Purpose;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BackupHistory_Purpose')
    ALTER TABLE dbo.BackupHistory ADD CONSTRAINT CK_BackupHistory_Purpose CHECK (Purpose IN (N'Manual', N'PreExecution', N'PreRestore'));
GO

IF OBJECT_ID(N'dbo.RestoreHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RestoreHistory
    (
        RestoreHistoryId        bigint IDENTITY(1, 1) NOT NULL,
        ServerName              nvarchar(256)   NOT NULL,   -- server restored on (@@SERVERNAME)
        SourceFilePath          nvarchar(1024)  NOT NULL,   -- backup file on the SQL Server computer
        BackupSetPosition       int             NOT NULL,
        BackupType              nvarchar(20)    NOT NULL,
        SourceServerName        nvarchar(256)   NULL,       -- server the backup was taken on
        SourceDatabaseName      nvarchar(128)   NULL,
        BackupFinishDate        datetime2(3)    NULL,       -- as recorded in the backup (server time)
        SourceBackupHistoryId   bigint          NULL,       -- the backup, when it was taken with the tool
        TargetDatabaseName      nvarchar(128)   NOT NULL,
        ReplacedExisting        bit             NOT NULL,
        IsProductionTarget      bit             NOT NULL,
        WithRecovery            bit             NOT NULL,
        SafetyBackupHistoryId   bigint          NULL,       -- backup of the replaced database taken just before
        SafetyBackupFile        nvarchar(1024)  NULL,
        Status                  nvarchar(20)    NOT NULL,
        StartedUtc              datetime2(3)    NOT NULL,
        CompletedUtc            datetime2(3)    NULL,
        DurationMs              bigint          NULL,
        VerificationStatus      nvarchar(20)    NOT NULL CONSTRAINT DF_RestoreHistory_Verification DEFAULT (N'NotVerified'),
        VerificationMessage     nvarchar(2000)  NULL,
        ErrorNumber             int             NULL,
        ErrorMessage            nvarchar(2000)  NULL,
        AuthorizedBy            nvarchar(256)   NULL,       -- user who confirmed replacing a (production) database
        ExecutedBy              nvarchar(256)   NOT NULL,
        MachineName             nvarchar(128)   NOT NULL,
        CONSTRAINT PK_RestoreHistory PRIMARY KEY CLUSTERED (RestoreHistoryId),
        CONSTRAINT FK_RestoreHistory_SourceBackup FOREIGN KEY (SourceBackupHistoryId) REFERENCES dbo.BackupHistory (BackupHistoryId),
        CONSTRAINT FK_RestoreHistory_SafetyBackup FOREIGN KEY (SafetyBackupHistoryId) REFERENCES dbo.BackupHistory (BackupHistoryId),
        CONSTRAINT CK_RestoreHistory_Type CHECK (BackupType IN (N'Full', N'Differential', N'Log')),
        CONSTRAINT CK_RestoreHistory_Status CHECK (Status IN (N'Running', N'Succeeded', N'Failed', N'Cancelled', N'Interrupted')),
        CONSTRAINT CK_RestoreHistory_Verification CHECK (VerificationStatus IN (N'NotVerified', N'Verified', N'Failed')),
        CONSTRAINT CK_RestoreHistory_Position CHECK (BackupSetPosition > 0),
        CONSTRAINT CK_RestoreHistory_ProductionReplace CHECK (NOT (ReplacedExisting = 1 AND IsProductionTarget = 1 AND AuthorizedBy IS NULL))
    );

    CREATE INDEX IX_RestoreHistory_Target ON dbo.RestoreHistory (ServerName, TargetDatabaseName, StartedUtc DESC)
        INCLUDE (Status, SourceFilePath);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RestoreHistory_Start
    @ServerName             nvarchar(256),
    @SourceFilePath         nvarchar(1024),
    @BackupSetPosition      int,
    @BackupType             nvarchar(20),
    @SourceServerName       nvarchar(256),
    @SourceDatabaseName     nvarchar(128),
    @BackupFinishDate       datetime2(3),
    @SourceBackupHistoryId  bigint,
    @TargetDatabaseName     nvarchar(128),
    @ReplacedExisting       bit,
    @IsProductionTarget     bit,
    @WithRecovery           bit,
    @SafetyBackupHistoryId  bigint,
    @SafetyBackupFile       nvarchar(1024),
    @AuthorizedBy           nvarchar(256),
    @ExecutedBy             nvarchar(256),
    @MachineName            nvarchar(128),
    @StartedUtc             datetime2(3),
    @RestoreHistoryId       bigint OUTPUT
AS
/* Records the start of a restore (Status = Running). Restores of the same user and machine that are still
   Running were interrupted (the application ended during the restore); they are marked Interrupted. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(@ServerName, N'') IS NULL OR NULLIF(@SourceFilePath, N'') IS NULL OR NULLIF(@TargetDatabaseName, N'') IS NULL
       OR NULLIF(@ExecutedBy, N'') IS NULL OR NULLIF(@MachineName, N'') IS NULL
        THROW 50601, N'Server, backup file, target database, user and machine are required.', 1;

    IF @ReplacedExisting = 1 AND @IsProductionTarget = 1 AND NULLIF(@AuthorizedBy, N'') IS NULL
        THROW 50602, N'Replacing a production database requires the name of the user who authorised it.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.RestoreHistory
        SET Status = N'Interrupted',
            ErrorMessage = N'The application ended before the restore completed. The database may be in the RESTORING state.',
            CompletedUtc = @StartedUtc
        WHERE Status = N'Running'
          AND ExecutedBy = @ExecutedBy
          AND MachineName = @MachineName;

        INSERT INTO dbo.RestoreHistory
            (ServerName, SourceFilePath, BackupSetPosition, BackupType, SourceServerName, SourceDatabaseName, BackupFinishDate,
             SourceBackupHistoryId, TargetDatabaseName, ReplacedExisting, IsProductionTarget, WithRecovery, SafetyBackupHistoryId,
             SafetyBackupFile, Status, StartedUtc, AuthorizedBy, ExecutedBy, MachineName)
        VALUES
            (@ServerName, @SourceFilePath, @BackupSetPosition, @BackupType, @SourceServerName, @SourceDatabaseName, @BackupFinishDate,
             @SourceBackupHistoryId, @TargetDatabaseName, @ReplacedExisting, @IsProductionTarget, @WithRecovery, @SafetyBackupHistoryId,
             @SafetyBackupFile, N'Running', @StartedUtc, @AuthorizedBy, @ExecutedBy, @MachineName);

        SET @RestoreHistoryId = CAST(SCOPE_IDENTITY() AS bigint);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RestoreHistory_Complete
    @RestoreHistoryId       bigint,
    @Status                 nvarchar(20),
    @CompletedUtc           datetime2(3),
    @VerificationStatus     nvarchar(20),
    @VerificationMessage    nvarchar(2000),
    @ErrorNumber            int,
    @ErrorMessage           nvarchar(2000)
AS
/* Records the outcome of a running restore (once). */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status IS NULL OR @Status IN (N'Running', N'Interrupted')
        THROW 50603, N'A final restore status is required.', 1;

    UPDATE dbo.RestoreHistory
    SET Status              = @Status,
        CompletedUtc        = @CompletedUtc,
        DurationMs          = DATEDIFF_BIG(MILLISECOND, StartedUtc, @CompletedUtc),
        VerificationStatus  = ISNULL(@VerificationStatus, N'NotVerified'),
        VerificationMessage = @VerificationMessage,
        ErrorNumber         = @ErrorNumber,
        ErrorMessage        = @ErrorMessage
    WHERE RestoreHistoryId = @RestoreHistoryId
      AND Status = N'Running';

    IF @@ROWCOUNT = 0
        THROW 50604, N'The restore does not exist or has already completed.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RestoreHistory_List
    @ServerName     nvarchar(256),
    @DatabaseName   nvarchar(128) = NULL,
    @Top            int = 100
AS
/* Most recent restores on a server (optionally into one target database), newest first. */
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 1000 THEN @Top ELSE 100 END)
           RestoreHistoryId, ServerName, SourceFilePath, BackupSetPosition, BackupType, SourceServerName, SourceDatabaseName,
           BackupFinishDate, SourceBackupHistoryId, TargetDatabaseName, ReplacedExisting, IsProductionTarget, WithRecovery,
           SafetyBackupHistoryId, SafetyBackupFile, Status, StartedUtc, CompletedUtc, DurationMs, VerificationStatus,
           VerificationMessage, ErrorNumber, ErrorMessage, AuthorizedBy, ExecutedBy, MachineName
    FROM dbo.RestoreHistory
    WHERE ServerName = @ServerName
      AND (@DatabaseName IS NULL OR TargetDatabaseName = @DatabaseName)
    ORDER BY StartedUtc DESC, RestoreHistoryId DESC;
END
GO

GRANT EXECUTE ON OBJECT::dbo.usp_RestoreHistory_Start    TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RestoreHistory_Complete TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RestoreHistory_List     TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 6)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (6, N'006_Phase7_RestoreHistory.sql', N'Phase 7: history of the restores done with the tool.');
GO

PRINT 'Schema version 6 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
