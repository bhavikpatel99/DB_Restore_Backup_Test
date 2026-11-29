/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 001_Phase1_CoreSchema.sql
  Phase  : 1
  Schema : version 1
  Purpose: Core infrastructure objects:
             - dbo.SchemaVersion   deployed schema versions
             - dbo.AppSetting      application-wide settings (key/value)
             - dbo.AuditLog        append-only audit trail
             - stored procedures used by the application (ADO.NET, stored procedures only)
             - database role [DbToolApplication] with EXECUTE permission on those procedures

  Idempotent: safe to run more than once.
  Requires  : SQL Server 2016 SP1 or later (CREATE OR ALTER, SESSION_CONTEXT).
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

/*-----------------------------------------------------------------------------
  Tables
-----------------------------------------------------------------------------*/
IF OBJECT_ID(N'dbo.SchemaVersion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SchemaVersion
    (
        VersionNumber   int             NOT NULL,
        ScriptName      nvarchar(200)   NOT NULL,
        Description     nvarchar(500)   NULL,
        AppliedUtc      datetime2(3)    NOT NULL CONSTRAINT DF_SchemaVersion_AppliedUtc DEFAULT (SYSUTCDATETIME()),
        AppliedBy       nvarchar(256)   NOT NULL CONSTRAINT DF_SchemaVersion_AppliedBy DEFAULT (ORIGINAL_LOGIN()),
        CONSTRAINT PK_SchemaVersion PRIMARY KEY CLUSTERED (VersionNumber)
    );
END
GO

IF OBJECT_ID(N'dbo.AppSetting', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppSetting
    (
        SettingKey      nvarchar(100)   NOT NULL,
        SettingValue    nvarchar(max)   NULL,
        Description     nvarchar(500)   NULL,
        UpdatedUtc      datetime2(3)    NOT NULL CONSTRAINT DF_AppSetting_UpdatedUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       nvarchar(256)   NOT NULL CONSTRAINT DF_AppSetting_UpdatedBy DEFAULT (ORIGINAL_LOGIN()),
        CONSTRAINT PK_AppSetting PRIMARY KEY CLUSTERED (SettingKey)
    );
END
GO

IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLog
    (
        AuditLogId      bigint IDENTITY(1, 1) NOT NULL,
        EventTimeUtc    datetime2(3)    NOT NULL CONSTRAINT DF_AuditLog_EventTimeUtc DEFAULT (SYSUTCDATETIME()),
        UserName        nvarchar(256)   NOT NULL,
        MachineName     nvarchar(128)   NULL,
        Category        nvarchar(50)    NOT NULL,
        Action          nvarchar(200)   NOT NULL,
        Details         nvarchar(max)   NULL,
        Outcome         nvarchar(20)    NOT NULL,
        CorrelationId   uniqueidentifier NULL,
        CONSTRAINT PK_AuditLog PRIMARY KEY CLUSTERED (AuditLogId),
        CONSTRAINT CK_AuditLog_Outcome CHECK (Outcome IN (N'Success', N'Failure', N'Info'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLog_EventTimeUtc' AND object_id = OBJECT_ID(N'dbo.AuditLog'))
    CREATE NONCLUSTERED INDEX IX_AuditLog_EventTimeUtc ON dbo.AuditLog (EventTimeUtc DESC) INCLUDE (Category, Action, Outcome, UserName);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLog_Category_EventTimeUtc' AND object_id = OBJECT_ID(N'dbo.AuditLog'))
    CREATE NONCLUSTERED INDEX IX_AuditLog_Category_EventTimeUtc ON dbo.AuditLog (Category, EventTimeUtc DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLog_CorrelationId' AND object_id = OBJECT_ID(N'dbo.AuditLog'))
    CREATE NONCLUSTERED INDEX IX_AuditLog_CorrelationId ON dbo.AuditLog (CorrelationId);
GO

/*-----------------------------------------------------------------------------
  Audit log protection: rows can never be updated, and can only be deleted by
  dbo.usp_AuditLog_Purge (which sets SESSION_CONTEXT 'AllowAuditPurge').
-----------------------------------------------------------------------------*/
CREATE OR ALTER TRIGGER dbo.TR_AuditLog_PreventChange
ON dbo.AuditLog
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted)
        THROW 50100, N'Audit log entries cannot be modified.', 1;

    IF CAST(SESSION_CONTEXT(N'AllowAuditPurge') AS int) = 1
    BEGIN
        DELETE a
        FROM dbo.AuditLog AS a
        INNER JOIN deleted AS d ON d.AuditLogId = a.AuditLogId;
        RETURN;
    END;

    THROW 50101, N'Audit log entries can only be removed with dbo.usp_AuditLog_Purge.', 1;
END
GO

/*-----------------------------------------------------------------------------
  Stored procedures
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_App_GetSchemaInfo
AS
/* Returns the deployed schema version and basic server information.
   Always returns exactly one row (SchemaVersion is NULL when nothing is recorded). */
BEGIN
    SET NOCOUNT ON;

    SELECT
        SchemaVersion    = v.VersionNumber,
        SchemaAppliedUtc = v.AppliedUtc,
        ServerName       = CAST(@@SERVERNAME AS nvarchar(256)),
        DatabaseName     = DB_NAME(),
        ProductVersion   = CAST(SERVERPROPERTY(N'ProductVersion') AS nvarchar(128)),
        Edition          = CAST(SERVERPROPERTY(N'Edition') AS nvarchar(128))
    FROM (VALUES (1)) AS single_row (n)
    OUTER APPLY
    (
        SELECT TOP (1) sv.VersionNumber, sv.AppliedUtc
        FROM dbo.SchemaVersion AS sv
        ORDER BY sv.VersionNumber DESC
    ) AS v;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_Insert
    @EventTimeUtc   datetime2(3)     = NULL,
    @UserName       nvarchar(256),
    @MachineName    nvarchar(128)    = NULL,
    @Category       nvarchar(50),
    @Action         nvarchar(200),
    @Details        nvarchar(max)    = NULL,
    @Outcome        nvarchar(20),
    @CorrelationId  uniqueidentifier = NULL,
    @AuditLogId     bigint           OUTPUT
AS
/* Appends one audit entry. Details must already be free of secrets (the application masks them). */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@UserName)), N'') IS NULL
        THROW 50001, N'@UserName is required.', 1;
    IF NULLIF(LTRIM(RTRIM(@Category)), N'') IS NULL
        THROW 50002, N'@Category is required.', 1;
    IF NULLIF(LTRIM(RTRIM(@Action)), N'') IS NULL
        THROW 50003, N'@Action is required.', 1;
    IF @Outcome NOT IN (N'Success', N'Failure', N'Info')
        THROW 50004, N'@Outcome must be Success, Failure or Info.', 1;

    INSERT INTO dbo.AuditLog (EventTimeUtc, UserName, MachineName, Category, Action, Details, Outcome, CorrelationId)
    VALUES (COALESCE(@EventTimeUtc, SYSUTCDATETIME()), @UserName, @MachineName, @Category, @Action, @Details, @Outcome, @CorrelationId);

    SET @AuditLogId = CAST(SCOPE_IDENTITY() AS bigint);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_GetRecent
    @Top int = 100
AS
/* Most recent audit entries, newest first. @Top is clamped to 1..1000. */
BEGIN
    SET NOCOUNT ON;

    DECLARE @Rows int = CASE WHEN @Top IS NULL OR @Top < 1 THEN 1 WHEN @Top > 1000 THEN 1000 ELSE @Top END;

    SELECT TOP (@Rows)
        AuditLogId, EventTimeUtc, UserName, MachineName, Category, Action, Details, Outcome, CorrelationId
    FROM dbo.AuditLog
    ORDER BY AuditLogId DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_Purge
    @OlderThanDays int,
    @DeletedRows   int OUTPUT
AS
/* Deletes audit entries older than @OlderThanDays (minimum 30) in batches. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @OlderThanDays IS NULL OR @OlderThanDays < 30
        THROW 50010, N'@OlderThanDays must be at least 30.', 1;

    DECLARE @Cutoff datetime2(3) = DATEADD(DAY, -@OlderThanDays, SYSUTCDATETIME());
    DECLARE @Batch int = 1;
    SET @DeletedRows = 0;

    EXEC sys.sp_set_session_context @key = N'AllowAuditPurge', @value = 1;
    BEGIN TRY
        WHILE @Batch > 0
        BEGIN
            DELETE TOP (5000) FROM dbo.AuditLog WHERE EventTimeUtc < @Cutoff;
            SET @Batch = @@ROWCOUNT;
            SET @DeletedRows += @Batch;
        END
        EXEC sys.sp_set_session_context @key = N'AllowAuditPurge', @value = 0;
    END TRY
    BEGIN CATCH
        EXEC sys.sp_set_session_context @key = N'AllowAuditPurge', @value = 0;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AppSetting_Get
    @SettingKey nvarchar(100) = NULL
AS
/* One setting, or all settings when @SettingKey is NULL. */
BEGIN
    SET NOCOUNT ON;

    SELECT SettingKey, SettingValue, Description, UpdatedUtc, UpdatedBy
    FROM dbo.AppSetting
    WHERE @SettingKey IS NULL OR SettingKey = @SettingKey
    ORDER BY SettingKey;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AppSetting_Upsert
    @SettingKey   nvarchar(100),
    @SettingValue nvarchar(max) = NULL,
    @Description  nvarchar(500) = NULL,
    @UpdatedBy    nvarchar(256)
AS
/* Inserts or updates one setting. Secrets must never be stored here. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@SettingKey)), N'') IS NULL
        THROW 50020, N'@SettingKey is required.', 1;
    IF NULLIF(LTRIM(RTRIM(@UpdatedBy)), N'') IS NULL
        THROW 50021, N'@UpdatedBy is required.', 1;

    BEGIN TRANSACTION;

    UPDATE dbo.AppSetting WITH (UPDLOCK, SERIALIZABLE)
    SET SettingValue = @SettingValue,
        Description  = COALESCE(@Description, Description),
        UpdatedUtc   = SYSUTCDATETIME(),
        UpdatedBy    = @UpdatedBy
    WHERE SettingKey = @SettingKey;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.AppSetting (SettingKey, SettingValue, Description, UpdatedBy)
        VALUES (@SettingKey, @SettingValue, @Description, @UpdatedBy);

    COMMIT TRANSACTION;
END
GO

/*-----------------------------------------------------------------------------
  Security: the application only needs EXECUTE on its procedures.
  Add the Windows users/groups (or SQL logins) that run the tool to this role:
      CREATE USER [DOMAIN\DbToolUsers] FOR LOGIN [DOMAIN\DbToolUsers];
      ALTER ROLE [DbToolApplication] ADD MEMBER [DOMAIN\DbToolUsers];
-----------------------------------------------------------------------------*/
IF DATABASE_PRINCIPAL_ID(N'DbToolApplication') IS NULL
    CREATE ROLE [DbToolApplication] AUTHORIZATION [dbo];
GO

GRANT EXECUTE ON OBJECT::dbo.usp_App_GetSchemaInfo  TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AuditLog_Insert    TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AuditLog_GetRecent TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AppSetting_Get     TO [DbToolApplication];
-- usp_AppSetting_Upsert and usp_AuditLog_Purge are administrative: granted in Phase 10 to the admin role only.
GO

/*-----------------------------------------------------------------------------
  Default settings and schema version
-----------------------------------------------------------------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.AppSetting WHERE SettingKey = N'AuditRetentionDays')
    INSERT INTO dbo.AppSetting (SettingKey, SettingValue, Description, UpdatedBy)
    VALUES (N'AuditRetentionDays', N'365', N'Audit entries older than this are eligible for purging.', ORIGINAL_LOGIN());
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 1)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (1, N'001_Phase1_CoreSchema.sql', N'Phase 1: schema version, settings, audit log.');
GO

PRINT 'Schema version 1 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
