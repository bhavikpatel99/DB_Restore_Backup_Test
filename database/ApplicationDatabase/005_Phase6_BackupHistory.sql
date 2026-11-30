/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 005_Phase6_BackupHistory.sql
  Phase  : 6
  Schema : version 5 (requires version 4)
  Purpose: History of the backups taken with the tool.
             - dbo.BackupHistory   one row per backup (manual or before a script execution)
             - stored procedures: Start, Complete, List

  File paths are paths on the SQL Server computer (the SQL Server service writes the backup file).
  No secrets are stored.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 4)
    THROW 50500, N'Schema version 4 is required. Run 004_Phase5_ExecutionHistory.sql first.', 1;
GO

IF OBJECT_ID(N'dbo.BackupHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BackupHistory
    (
        BackupHistoryId         bigint IDENTITY(1, 1) NOT NULL,
        ServerName              nvarchar(256)   NOT NULL,   -- as reported by the server (@@SERVERNAME)
        DatabaseName            nvarchar(128)   NOT NULL,
        BackupType              nvarchar(20)    NOT NULL,
        IsCopyOnly              bit             NOT NULL,
        Purpose                 nvarchar(20)    NOT NULL,
        FilePath                nvarchar(1024)  NOT NULL,   -- path on the SQL Server computer
        IsCompressed            bit             NOT NULL,
        HasChecksum             bit             NOT NULL,
        Status                  nvarchar(20)    NOT NULL,
        StartedUtc              datetime2(3)    NOT NULL,
        CompletedUtc            datetime2(3)    NULL,
        DurationMs              bigint          NULL,
        BackupSizeBytes         bigint          NULL,
        CompressedSizeBytes     bigint          NULL,
        BackupSetPosition       int             NULL,
        FirstLsn                numeric(25, 0)  NULL,
        LastLsn                 numeric(25, 0)  NULL,
        VerificationStatus      nvarchar(20)    NOT NULL CONSTRAINT DF_BackupHistory_Verification DEFAULT (N'NotVerified'),
        VerificationMessage     nvarchar(1000)  NULL,
        ErrorNumber             int             NULL,
        ErrorMessage            nvarchar(2000)  NULL,
        ExecutionSessionId      uniqueidentifier NULL,
        ExecutedBy              nvarchar(256)   NOT NULL,
        MachineName             nvarchar(128)   NOT NULL,
        CONSTRAINT PK_BackupHistory PRIMARY KEY CLUSTERED (BackupHistoryId),
        CONSTRAINT FK_BackupHistory_ExecutionSession FOREIGN KEY (ExecutionSessionId) REFERENCES dbo.ExecutionSession (ExecutionSessionId),
        CONSTRAINT CK_BackupHistory_Type CHECK (BackupType IN (N'Full', N'Differential', N'Log')),
        CONSTRAINT CK_BackupHistory_Purpose CHECK (Purpose IN (N'Manual', N'PreExecution')),
        CONSTRAINT CK_BackupHistory_Status CHECK (Status IN (N'Running', N'Succeeded', N'Failed', N'Cancelled', N'Interrupted')),
        CONSTRAINT CK_BackupHistory_Verification CHECK (VerificationStatus IN (N'NotVerified', N'Verified', N'Failed')),
        CONSTRAINT CK_BackupHistory_PreExecution CHECK (Purpose = N'Manual' OR (BackupType = N'Full' AND IsCopyOnly = 1)),
        CONSTRAINT CK_BackupHistory_Sizes CHECK ((BackupSizeBytes IS NULL OR BackupSizeBytes >= 0) AND (CompressedSizeBytes IS NULL OR CompressedSizeBytes >= 0))
    );

    CREATE INDEX IX_BackupHistory_Target ON dbo.BackupHistory (ServerName, DatabaseName, StartedUtc DESC)
        INCLUDE (BackupType, Status, FilePath);
    CREATE INDEX IX_BackupHistory_Session ON dbo.BackupHistory (ExecutionSessionId) WHERE ExecutionSessionId IS NOT NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_BackupHistory_Start
    @ServerName         nvarchar(256),
    @DatabaseName       nvarchar(128),
    @BackupType         nvarchar(20),
    @IsCopyOnly         bit,
    @Purpose            nvarchar(20),
    @FilePath           nvarchar(1024),
    @IsCompressed       bit,
    @HasChecksum        bit,
    @ExecutionSessionId uniqueidentifier,
    @ExecutedBy         nvarchar(256),
    @MachineName        nvarchar(128),
    @StartedUtc         datetime2(3),
    @BackupHistoryId    bigint OUTPUT
AS
/* Records the start of a backup (Status = Running). Backups of the same user and machine that are still
   Running were interrupted (the application ended during the backup); they are marked Interrupted. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(@ServerName, N'') IS NULL OR NULLIF(@DatabaseName, N'') IS NULL OR NULLIF(@FilePath, N'') IS NULL
       OR NULLIF(@ExecutedBy, N'') IS NULL OR NULLIF(@MachineName, N'') IS NULL
        THROW 50501, N'Server, database, file path, user and machine are required.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.BackupHistory
        SET Status = N'Interrupted',
            ErrorMessage = N'The application ended before the backup completed.',
            CompletedUtc = @StartedUtc
        WHERE Status = N'Running'
          AND ExecutedBy = @ExecutedBy
          AND MachineName = @MachineName;

        INSERT INTO dbo.BackupHistory
            (ServerName, DatabaseName, BackupType, IsCopyOnly, Purpose, FilePath, IsCompressed, HasChecksum, Status, StartedUtc,
             ExecutionSessionId, ExecutedBy, MachineName)
        VALUES
            (@ServerName, @DatabaseName, @BackupType, @IsCopyOnly, @Purpose, @FilePath, @IsCompressed, @HasChecksum, N'Running', @StartedUtc,
             @ExecutionSessionId, @ExecutedBy, @MachineName);

        SET @BackupHistoryId = CAST(SCOPE_IDENTITY() AS bigint);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_BackupHistory_Complete
    @BackupHistoryId        bigint,
    @Status                 nvarchar(20),
    @CompletedUtc           datetime2(3),
    @BackupSizeBytes        bigint,
    @CompressedSizeBytes    bigint,
    @BackupSetPosition      int,
    @FirstLsn               numeric(25, 0),
    @LastLsn                numeric(25, 0),
    @VerificationStatus     nvarchar(20),
    @VerificationMessage    nvarchar(1000),
    @ErrorNumber            int,
    @ErrorMessage           nvarchar(2000)
AS
/* Records the outcome of a running backup (once). */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status IS NULL OR @Status IN (N'Running', N'Interrupted')
        THROW 50502, N'A final backup status is required.', 1;

    UPDATE dbo.BackupHistory
    SET Status              = @Status,
        CompletedUtc        = @CompletedUtc,
        DurationMs          = DATEDIFF_BIG(MILLISECOND, StartedUtc, @CompletedUtc),
        BackupSizeBytes     = @BackupSizeBytes,
        CompressedSizeBytes = @CompressedSizeBytes,
        BackupSetPosition   = @BackupSetPosition,
        FirstLsn            = @FirstLsn,
        LastLsn             = @LastLsn,
        VerificationStatus  = ISNULL(@VerificationStatus, N'NotVerified'),
        VerificationMessage = @VerificationMessage,
        ErrorNumber         = @ErrorNumber,
        ErrorMessage        = @ErrorMessage
    WHERE BackupHistoryId = @BackupHistoryId
      AND Status = N'Running';

    IF @@ROWCOUNT = 0
        THROW 50503, N'The backup does not exist or has already completed.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_BackupHistory_List
    @ServerName     nvarchar(256),
    @DatabaseName   nvarchar(128) = NULL,
    @Top            int = 100
AS
/* Most recent backups taken with the tool on a server (optionally one database), newest first. */
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 1000 THEN @Top ELSE 100 END)
           BackupHistoryId, ServerName, DatabaseName, BackupType, IsCopyOnly, Purpose, FilePath, IsCompressed, HasChecksum,
           Status, StartedUtc, CompletedUtc, DurationMs, BackupSizeBytes, CompressedSizeBytes, BackupSetPosition,
           FirstLsn, LastLsn, VerificationStatus, VerificationMessage, ErrorNumber, ErrorMessage, ExecutionSessionId,
           ExecutedBy, MachineName
    FROM dbo.BackupHistory
    WHERE ServerName = @ServerName
      AND (@DatabaseName IS NULL OR DatabaseName = @DatabaseName)
    ORDER BY StartedUtc DESC, BackupHistoryId DESC;
END
GO

GRANT EXECUTE ON OBJECT::dbo.usp_BackupHistory_Start    TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_BackupHistory_Complete TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_BackupHistory_List     TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 5)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (5, N'005_Phase6_BackupHistory.sql', N'Phase 6: history of the backups taken with the tool.');
GO

PRINT 'Schema version 5 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
