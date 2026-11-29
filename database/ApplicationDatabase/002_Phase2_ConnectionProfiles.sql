/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 002_Phase2_ConnectionProfiles.sql
  Phase  : 2
  Schema : version 2 (requires version 1)
  Purpose: Saved SQL Server connection profiles.
             - dbo.ConnectionProfile       one row per profile, owned by a Windows user
             - dbo.ConnectionProfileUsage  last-used / last-successful timestamps (kept apart so that
                                           using a profile does not change its concurrency token)
             - stored procedures: List, Get, Save, Delete, MarkUsed

  Passwords: only DPAPI-protected values ("dpapi:v1:...") produced by the application can be stored.
  A CHECK constraint rejects anything else, so a plain-text password can never be saved.
  DPAPI (CurrentUser scope) means a saved password can only be decrypted by the Windows user who saved
  it, on the machine/profile where it was saved; every procedure is therefore scoped to @OwnerUserName.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 1)
    THROW 50200, N'Schema version 1 is required. Run 001_Phase1_CoreSchema.sql first.', 1;
GO

/*-----------------------------------------------------------------------------
  Tables
-----------------------------------------------------------------------------*/
IF OBJECT_ID(N'dbo.ConnectionProfile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConnectionProfile
    (
        ConnectionProfileId     int IDENTITY(1, 1) NOT NULL,
        OwnerUserName           nvarchar(256)   NOT NULL,
        ProfileName             nvarchar(100)   NOT NULL,
        ServerName              nvarchar(256)   NOT NULL,
        InstanceName            nvarchar(128)   NULL,
        Port                    int             NULL,
        DatabaseName            nvarchar(128)   NOT NULL,
        AuthenticationType      nvarchar(20)    NOT NULL,
        UserName                nvarchar(128)   NULL,
        ProtectedPassword       nvarchar(max)   NULL,
        EncryptMode             nvarchar(20)    NOT NULL CONSTRAINT DF_ConnectionProfile_EncryptMode DEFAULT (N'Mandatory'),
        TrustServerCertificate  bit             NOT NULL CONSTRAINT DF_ConnectionProfile_Trust DEFAULT (0),
        ConnectTimeoutSeconds   int             NOT NULL CONSTRAINT DF_ConnectionProfile_Timeout DEFAULT (15),
        ApplicationIntent       nvarchar(20)    NOT NULL CONSTRAINT DF_ConnectionProfile_Intent DEFAULT (N'ReadWrite'),
        MultiSubnetFailover     bit             NOT NULL CONSTRAINT DF_ConnectionProfile_Msf DEFAULT (0),
        Environment             nvarchar(20)    NOT NULL CONSTRAINT DF_ConnectionProfile_Environment DEFAULT (N'Development'),
        CreatedUtc              datetime2(3)    NOT NULL CONSTRAINT DF_ConnectionProfile_CreatedUtc DEFAULT (SYSUTCDATETIME()),
        CreatedBy               nvarchar(256)   NOT NULL,
        UpdatedUtc              datetime2(3)    NOT NULL CONSTRAINT DF_ConnectionProfile_UpdatedUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedBy               nvarchar(256)   NOT NULL,
        RowVersion              rowversion      NOT NULL,
        CONSTRAINT PK_ConnectionProfile PRIMARY KEY CLUSTERED (ConnectionProfileId),
        CONSTRAINT UQ_ConnectionProfile_Owner_Name UNIQUE (OwnerUserName, ProfileName),
        CONSTRAINT CK_ConnectionProfile_AuthType CHECK (AuthenticationType IN (N'Windows', N'SqlServer')),
        CONSTRAINT CK_ConnectionProfile_SqlUser CHECK (AuthenticationType = N'Windows' OR UserName IS NOT NULL),
        CONSTRAINT CK_ConnectionProfile_WindowsNoPassword CHECK (AuthenticationType = N'SqlServer' OR ProtectedPassword IS NULL),
        CONSTRAINT CK_ConnectionProfile_PasswordProtected CHECK (ProtectedPassword IS NULL OR ProtectedPassword LIKE N'dpapi:v1:%'),
        CONSTRAINT CK_ConnectionProfile_Port CHECK (Port IS NULL OR Port BETWEEN 1 AND 65535),
        CONSTRAINT CK_ConnectionProfile_Encrypt CHECK (EncryptMode IN (N'Optional', N'Mandatory', N'Strict')),
        CONSTRAINT CK_ConnectionProfile_Timeout CHECK (ConnectTimeoutSeconds BETWEEN 1 AND 300),
        CONSTRAINT CK_ConnectionProfile_Intent CHECK (ApplicationIntent IN (N'ReadWrite', N'ReadOnly')),
        CONSTRAINT CK_ConnectionProfile_Environment CHECK (Environment IN (N'Development', N'Test', N'UAT', N'Production'))
    );
END
GO

IF OBJECT_ID(N'dbo.ConnectionProfileUsage', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConnectionProfileUsage
    (
        ConnectionProfileId     int             NOT NULL,
        LastUsedUtc             datetime2(3)    NULL,
        LastTestSucceededUtc    datetime2(3)    NULL,
        UseCount                int             NOT NULL CONSTRAINT DF_ConnectionProfileUsage_UseCount DEFAULT (0),
        CONSTRAINT PK_ConnectionProfileUsage PRIMARY KEY CLUSTERED (ConnectionProfileId),
        CONSTRAINT FK_ConnectionProfileUsage_Profile FOREIGN KEY (ConnectionProfileId)
            REFERENCES dbo.ConnectionProfile (ConnectionProfileId) ON DELETE CASCADE
    );
END
GO

/*-----------------------------------------------------------------------------
  Stored procedures
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_ConnectionProfile_List
    @OwnerUserName nvarchar(256)
AS
/* The owner's profiles. The protected password is NOT returned (HasSavedPassword tells whether one exists). */
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.ConnectionProfileId, p.OwnerUserName, p.ProfileName, p.ServerName, p.InstanceName, p.Port,
        p.DatabaseName, p.AuthenticationType, p.UserName,
        HasSavedPassword = CAST(CASE WHEN p.ProtectedPassword IS NULL THEN 0 ELSE 1 END AS bit),
        ProtectedPassword = CAST(NULL AS nvarchar(max)),
        p.EncryptMode, p.TrustServerCertificate, p.ConnectTimeoutSeconds, p.ApplicationIntent,
        p.MultiSubnetFailover, p.Environment, p.CreatedUtc, p.UpdatedUtc,
        u.LastUsedUtc, u.LastTestSucceededUtc, p.RowVersion
    FROM dbo.ConnectionProfile AS p
    LEFT JOIN dbo.ConnectionProfileUsage AS u ON u.ConnectionProfileId = p.ConnectionProfileId
    WHERE p.OwnerUserName = @OwnerUserName
    ORDER BY p.ProfileName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConnectionProfile_Get
    @ConnectionProfileId int,
    @OwnerUserName       nvarchar(256)
AS
/* One profile of the owner, including the DPAPI-protected password. Empty result when not found. */
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.ConnectionProfileId, p.OwnerUserName, p.ProfileName, p.ServerName, p.InstanceName, p.Port,
        p.DatabaseName, p.AuthenticationType, p.UserName,
        HasSavedPassword = CAST(CASE WHEN p.ProtectedPassword IS NULL THEN 0 ELSE 1 END AS bit),
        p.ProtectedPassword,
        p.EncryptMode, p.TrustServerCertificate, p.ConnectTimeoutSeconds, p.ApplicationIntent,
        p.MultiSubnetFailover, p.Environment, p.CreatedUtc, p.UpdatedUtc,
        u.LastUsedUtc, u.LastTestSucceededUtc, p.RowVersion
    FROM dbo.ConnectionProfile AS p
    LEFT JOIN dbo.ConnectionProfileUsage AS u ON u.ConnectionProfileId = p.ConnectionProfileId
    WHERE p.ConnectionProfileId = @ConnectionProfileId
      AND p.OwnerUserName = @OwnerUserName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConnectionProfile_Save
    @ConnectionProfileId    int             = NULL,
    @OwnerUserName          nvarchar(256),
    @ProfileName            nvarchar(100),
    @ServerName             nvarchar(256),
    @InstanceName           nvarchar(128)   = NULL,
    @Port                   int             = NULL,
    @DatabaseName           nvarchar(128),
    @AuthenticationType     nvarchar(20),
    @UserName               nvarchar(128)   = NULL,
    @PasswordAction         nvarchar(10),
    @ProtectedPassword      nvarchar(max)   = NULL,
    @EncryptMode            nvarchar(20),
    @TrustServerCertificate bit,
    @ConnectTimeoutSeconds  int,
    @ApplicationIntent      nvarchar(20),
    @MultiSubnetFailover    bit,
    @Environment            nvarchar(20),
    @RowVersion             binary(8)       = NULL,
    @ChangedBy              nvarchar(256)
AS
/*  Inserts (@ConnectionProfileId NULL) or updates a profile and returns it (same shape as _Get).
    @PasswordAction: Keep | Replace | Clear. Replace requires a DPAPI-protected value.
    @RowVersion: when supplied on update, the update fails if the profile changed meanwhile.
    Errors: 50201 duplicate name, 50202 concurrency conflict, 50203 not found, 50204/50205 invalid input. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @ProfileName  = LTRIM(RTRIM(@ProfileName));
    SET @ServerName   = LTRIM(RTRIM(@ServerName));
    SET @DatabaseName = LTRIM(RTRIM(@DatabaseName));
    SET @InstanceName = NULLIF(LTRIM(RTRIM(@InstanceName)), N'');
    SET @UserName     = CASE WHEN @AuthenticationType = N'Windows' THEN NULL ELSE NULLIF(LTRIM(RTRIM(@UserName)), N'') END;

    IF NULLIF(@OwnerUserName, N'') IS NULL OR NULLIF(@ChangedBy, N'') IS NULL
        THROW 50204, N'Owner and changed-by user are required.', 1;
    IF NULLIF(@ProfileName, N'') IS NULL OR NULLIF(@ServerName, N'') IS NULL OR NULLIF(@DatabaseName, N'') IS NULL
        THROW 50204, N'Profile name, server name and database name are required.', 1;
    IF @PasswordAction NOT IN (N'Keep', N'Replace', N'Clear')
        THROW 50204, N'@PasswordAction must be Keep, Replace or Clear.', 1;
    IF @PasswordAction = N'Replace' AND (@ProtectedPassword IS NULL OR @ProtectedPassword NOT LIKE N'dpapi:v1:%')
        THROW 50205, N'Only DPAPI-protected passwords can be stored.', 1;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.ConnectionProfile WITH (UPDLOCK, HOLDLOCK)
               WHERE OwnerUserName = @OwnerUserName AND ProfileName = @ProfileName
                 AND (@ConnectionProfileId IS NULL OR ConnectionProfileId <> @ConnectionProfileId))
        THROW 50201, N'A connection profile with this name already exists.', 1;

    IF @ConnectionProfileId IS NULL
    BEGIN
        INSERT INTO dbo.ConnectionProfile
            (OwnerUserName, ProfileName, ServerName, InstanceName, Port, DatabaseName, AuthenticationType, UserName,
             ProtectedPassword, EncryptMode, TrustServerCertificate, ConnectTimeoutSeconds, ApplicationIntent,
             MultiSubnetFailover, Environment, CreatedBy, UpdatedBy)
        VALUES
            (@OwnerUserName, @ProfileName, @ServerName, @InstanceName, @Port, @DatabaseName, @AuthenticationType, @UserName,
             CASE WHEN @AuthenticationType = N'SqlServer' AND @PasswordAction = N'Replace' THEN @ProtectedPassword END,
             @EncryptMode, @TrustServerCertificate, @ConnectTimeoutSeconds, @ApplicationIntent,
             @MultiSubnetFailover, @Environment, @ChangedBy, @ChangedBy);

        SET @ConnectionProfileId = CAST(SCOPE_IDENTITY() AS int);
    END
    ELSE
    BEGIN
        UPDATE dbo.ConnectionProfile
        SET ProfileName            = @ProfileName,
            ServerName             = @ServerName,
            InstanceName           = @InstanceName,
            Port                   = @Port,
            DatabaseName           = @DatabaseName,
            AuthenticationType     = @AuthenticationType,
            UserName               = @UserName,
            ProtectedPassword      = CASE
                                         WHEN @AuthenticationType = N'Windows' THEN NULL
                                         WHEN @PasswordAction = N'Replace' THEN @ProtectedPassword
                                         WHEN @PasswordAction = N'Clear' THEN NULL
                                         ELSE ProtectedPassword
                                     END,
            EncryptMode            = @EncryptMode,
            TrustServerCertificate = @TrustServerCertificate,
            ConnectTimeoutSeconds  = @ConnectTimeoutSeconds,
            ApplicationIntent      = @ApplicationIntent,
            MultiSubnetFailover    = @MultiSubnetFailover,
            Environment            = @Environment,
            UpdatedUtc             = SYSUTCDATETIME(),
            UpdatedBy              = @ChangedBy
        WHERE ConnectionProfileId = @ConnectionProfileId
          AND OwnerUserName = @OwnerUserName
          AND (@RowVersion IS NULL OR RowVersion = @RowVersion);

        IF @@ROWCOUNT = 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.ConnectionProfile
                           WHERE ConnectionProfileId = @ConnectionProfileId AND OwnerUserName = @OwnerUserName)
                THROW 50203, N'The connection profile no longer exists.', 1;

            THROW 50202, N'The connection profile was changed by another session. Reload it and try again.', 1;
        END
    END

    COMMIT TRANSACTION;

    EXEC dbo.usp_ConnectionProfile_Get @ConnectionProfileId = @ConnectionProfileId, @OwnerUserName = @OwnerUserName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConnectionProfile_Delete
    @ConnectionProfileId int,
    @OwnerUserName       nvarchar(256),
    @Deleted             bit OUTPUT
AS
/* Deletes one of the owner's profiles (usage row is removed by cascade). */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM dbo.ConnectionProfile
    WHERE ConnectionProfileId = @ConnectionProfileId
      AND OwnerUserName = @OwnerUserName;

    SET @Deleted = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ConnectionProfile_MarkUsed
    @ConnectionProfileId int,
    @OwnerUserName       nvarchar(256),
    @Succeeded           bit
AS
/* Records use of a profile. Does not touch dbo.ConnectionProfile, so its RowVersion is unchanged. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ConnectionProfile
                   WHERE ConnectionProfileId = @ConnectionProfileId AND OwnerUserName = @OwnerUserName)
        RETURN;

    BEGIN TRANSACTION;

    UPDATE dbo.ConnectionProfileUsage WITH (UPDLOCK, SERIALIZABLE)
    SET LastUsedUtc          = SYSUTCDATETIME(),
        LastTestSucceededUtc = CASE WHEN @Succeeded = 1 THEN SYSUTCDATETIME() ELSE LastTestSucceededUtc END,
        UseCount             = UseCount + 1
    WHERE ConnectionProfileId = @ConnectionProfileId;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.ConnectionProfileUsage (ConnectionProfileId, LastUsedUtc, LastTestSucceededUtc, UseCount)
        VALUES (@ConnectionProfileId, SYSUTCDATETIME(), CASE WHEN @Succeeded = 1 THEN SYSUTCDATETIME() END, 1);

    COMMIT TRANSACTION;
END
GO

/*-----------------------------------------------------------------------------
  Permissions
-----------------------------------------------------------------------------*/
GRANT EXECUTE ON OBJECT::dbo.usp_ConnectionProfile_List     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ConnectionProfile_Get      TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ConnectionProfile_Save     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ConnectionProfile_Delete   TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_ConnectionProfile_MarkUsed TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 2)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (2, N'002_Phase2_ConnectionProfiles.sql', N'Phase 2: saved connection profiles.');
GO

PRINT 'Schema version 2 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
