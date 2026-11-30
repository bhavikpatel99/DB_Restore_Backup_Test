/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 003_Phase3_RepositoryProfiles.sql
  Phase  : 3
  Schema : version 3 (requires version 2)
  Purpose: Saved Git repository selections (provider, repository, branch, SQL script folder).
             - dbo.RepositoryProfile   one row per saved repository selection, owned by a Windows user
             - stored procedures: List, Get, Save, Delete, MarkRefreshed

  Access tokens: only DPAPI-protected values ("dpapi:v1:...") can be stored (CHECK constraint).
  Every procedure is scoped to @OwnerUserName because a DPAPI value can only be decrypted by the
  Windows user who saved it.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 2)
    THROW 50300, N'Schema version 2 is required. Run 002_Phase2_ConnectionProfiles.sql first.', 1;
GO

IF OBJECT_ID(N'dbo.RepositoryProfile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RepositoryProfile
    (
        RepositoryProfileId     int IDENTITY(1, 1) NOT NULL,
        OwnerUserName           nvarchar(256)   NOT NULL,
        ProfileName             nvarchar(100)   NOT NULL,
        Provider                nvarchar(20)    NOT NULL CONSTRAINT DF_RepositoryProfile_Provider DEFAULT (N'GitHub'),
        ApiBaseUrl              nvarchar(400)   NOT NULL CONSTRAINT DF_RepositoryProfile_ApiBaseUrl DEFAULT (N'https://api.github.com'),
        RepositoryOwner         nvarchar(100)   NOT NULL,
        RepositoryName          nvarchar(100)   NOT NULL,
        BranchName              nvarchar(255)   NOT NULL,
        ScriptFolderPath        nvarchar(1024)  NOT NULL,
        ProtectedToken          nvarchar(max)   NULL,
        LastCommitSha           varchar(64)     NULL,
        LastRefreshedUtc        datetime2(3)    NULL,
        CreatedUtc              datetime2(3)    NOT NULL CONSTRAINT DF_RepositoryProfile_CreatedUtc DEFAULT (SYSUTCDATETIME()),
        CreatedBy               nvarchar(256)   NOT NULL,
        UpdatedUtc              datetime2(3)    NOT NULL CONSTRAINT DF_RepositoryProfile_UpdatedUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedBy               nvarchar(256)   NOT NULL,
        RowVersion              rowversion      NOT NULL,
        CONSTRAINT PK_RepositoryProfile PRIMARY KEY CLUSTERED (RepositoryProfileId),
        CONSTRAINT UQ_RepositoryProfile_Owner_Name UNIQUE (OwnerUserName, ProfileName),
        CONSTRAINT CK_RepositoryProfile_Provider CHECK (Provider IN (N'GitHub')),
        CONSTRAINT CK_RepositoryProfile_ApiBaseUrl CHECK (ApiBaseUrl LIKE N'https://%'),
        CONSTRAINT CK_RepositoryProfile_TokenProtected CHECK (ProtectedToken IS NULL OR ProtectedToken LIKE N'dpapi:v1:%'),
        CONSTRAINT CK_RepositoryProfile_Folder CHECK (ScriptFolderPath NOT LIKE N'/%' AND ScriptFolderPath NOT LIKE N'%..%' AND ScriptFolderPath NOT LIKE N'%\%'),
        CONSTRAINT CK_RepositoryProfile_Sha CHECK (LastCommitSha IS NULL OR LastCommitSha NOT LIKE '%[^0-9a-fA-F]%')
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RepositoryProfile_Get
    @RepositoryProfileId int,
    @OwnerUserName       nvarchar(256),
    @IncludeToken        bit = 1
AS
/* One profile of the owner. The protected token is returned only when @IncludeToken = 1. */
BEGIN
    SET NOCOUNT ON;

    SELECT RepositoryProfileId, OwnerUserName, ProfileName, Provider, ApiBaseUrl, RepositoryOwner, RepositoryName,
           BranchName, ScriptFolderPath,
           HasSavedToken  = CAST(CASE WHEN ProtectedToken IS NULL THEN 0 ELSE 1 END AS bit),
           ProtectedToken = CASE WHEN @IncludeToken = 1 THEN ProtectedToken END,
           LastCommitSha, LastRefreshedUtc, CreatedUtc, UpdatedUtc, RowVersion
    FROM dbo.RepositoryProfile
    WHERE RepositoryProfileId = @RepositoryProfileId
      AND OwnerUserName = @OwnerUserName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RepositoryProfile_List
    @OwnerUserName nvarchar(256)
AS
/* The owner's profiles, most recently refreshed first. Tokens are never returned. */
BEGIN
    SET NOCOUNT ON;

    SELECT RepositoryProfileId, OwnerUserName, ProfileName, Provider, ApiBaseUrl, RepositoryOwner, RepositoryName,
           BranchName, ScriptFolderPath,
           HasSavedToken  = CAST(CASE WHEN ProtectedToken IS NULL THEN 0 ELSE 1 END AS bit),
           ProtectedToken = CAST(NULL AS nvarchar(max)),
           LastCommitSha, LastRefreshedUtc, CreatedUtc, UpdatedUtc, RowVersion
    FROM dbo.RepositoryProfile
    WHERE OwnerUserName = @OwnerUserName
    ORDER BY ProfileName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RepositoryProfile_Save
    @RepositoryProfileId int            = NULL,
    @OwnerUserName       nvarchar(256),
    @ProfileName         nvarchar(100),
    @Provider            nvarchar(20),
    @ApiBaseUrl          nvarchar(400),
    @RepositoryOwner     nvarchar(100),
    @RepositoryName      nvarchar(100),
    @BranchName          nvarchar(255),
    @ScriptFolderPath    nvarchar(1024),
    @TokenAction         nvarchar(10),
    @ProtectedToken      nvarchar(max)  = NULL,
    @LastCommitSha       varchar(64)    = NULL,
    @RowVersion          binary(8)      = NULL,
    @ChangedBy           nvarchar(256)
AS
/*  Inserts (@RepositoryProfileId NULL) or updates a profile and returns it (same shape as _Get, without token).
    @TokenAction: Keep | Replace | Clear. Replace requires a DPAPI-protected value.
    Errors: 50301 duplicate name, 50302 concurrency conflict, 50303 not found, 50304/50305 invalid input. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @ProfileName     = LTRIM(RTRIM(@ProfileName));
    SET @RepositoryOwner = LTRIM(RTRIM(@RepositoryOwner));
    SET @RepositoryName  = LTRIM(RTRIM(@RepositoryName));
    SET @ApiBaseUrl      = LTRIM(RTRIM(@ApiBaseUrl));
    SET @ScriptFolderPath = ISNULL(@ScriptFolderPath, N'');

    IF NULLIF(@OwnerUserName, N'') IS NULL OR NULLIF(@ChangedBy, N'') IS NULL
        THROW 50304, N'Owner and changed-by user are required.', 1;
    IF NULLIF(@ProfileName, N'') IS NULL OR NULLIF(@RepositoryOwner, N'') IS NULL OR NULLIF(@RepositoryName, N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@BranchName)), N'') IS NULL
        THROW 50304, N'Profile name, repository owner, repository name and branch are required.', 1;
    IF @TokenAction NOT IN (N'Keep', N'Replace', N'Clear')
        THROW 50304, N'@TokenAction must be Keep, Replace or Clear.', 1;
    IF @TokenAction = N'Replace' AND (@ProtectedToken IS NULL OR @ProtectedToken NOT LIKE N'dpapi:v1:%')
        THROW 50305, N'Only DPAPI-protected tokens can be stored.', 1;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.RepositoryProfile WITH (UPDLOCK, HOLDLOCK)
               WHERE OwnerUserName = @OwnerUserName AND ProfileName = @ProfileName
                 AND (@RepositoryProfileId IS NULL OR RepositoryProfileId <> @RepositoryProfileId))
        THROW 50301, N'A repository profile with this name already exists.', 1;

    IF @RepositoryProfileId IS NULL
    BEGIN
        INSERT INTO dbo.RepositoryProfile
            (OwnerUserName, ProfileName, Provider, ApiBaseUrl, RepositoryOwner, RepositoryName, BranchName, ScriptFolderPath,
             ProtectedToken, LastCommitSha, LastRefreshedUtc, CreatedBy, UpdatedBy)
        VALUES
            (@OwnerUserName, @ProfileName, @Provider, @ApiBaseUrl, @RepositoryOwner, @RepositoryName, @BranchName, @ScriptFolderPath,
             CASE WHEN @TokenAction = N'Replace' THEN @ProtectedToken END,
             @LastCommitSha, CASE WHEN @LastCommitSha IS NOT NULL THEN SYSUTCDATETIME() END, @ChangedBy, @ChangedBy);

        SET @RepositoryProfileId = CAST(SCOPE_IDENTITY() AS int);
    END
    ELSE
    BEGIN
        UPDATE dbo.RepositoryProfile
        SET ProfileName      = @ProfileName,
            Provider         = @Provider,
            ApiBaseUrl       = @ApiBaseUrl,
            RepositoryOwner  = @RepositoryOwner,
            RepositoryName   = @RepositoryName,
            BranchName       = @BranchName,
            ScriptFolderPath = @ScriptFolderPath,
            ProtectedToken   = CASE @TokenAction WHEN N'Replace' THEN @ProtectedToken WHEN N'Clear' THEN NULL ELSE ProtectedToken END,
            LastCommitSha    = COALESCE(@LastCommitSha, LastCommitSha),
            LastRefreshedUtc = CASE WHEN @LastCommitSha IS NOT NULL THEN SYSUTCDATETIME() ELSE LastRefreshedUtc END,
            UpdatedUtc       = SYSUTCDATETIME(),
            UpdatedBy        = @ChangedBy
        WHERE RepositoryProfileId = @RepositoryProfileId
          AND OwnerUserName = @OwnerUserName
          AND (@RowVersion IS NULL OR RowVersion = @RowVersion);

        IF @@ROWCOUNT = 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.RepositoryProfile
                           WHERE RepositoryProfileId = @RepositoryProfileId AND OwnerUserName = @OwnerUserName)
                THROW 50303, N'The repository profile no longer exists.', 1;

            THROW 50302, N'The repository profile was changed by another session. Reload it and try again.', 1;
        END
    END

    COMMIT TRANSACTION;

    EXEC dbo.usp_RepositoryProfile_Get @RepositoryProfileId = @RepositoryProfileId, @OwnerUserName = @OwnerUserName, @IncludeToken = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RepositoryProfile_Delete
    @RepositoryProfileId int,
    @OwnerUserName       nvarchar(256),
    @Deleted             bit OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM dbo.RepositoryProfile
    WHERE RepositoryProfileId = @RepositoryProfileId
      AND OwnerUserName = @OwnerUserName;

    SET @Deleted = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_RepositoryProfile_MarkRefreshed
    @RepositoryProfileId int,
    @OwnerUserName       nvarchar(256),
    @LastCommitSha       varchar(64)
AS
/* Records the branch head seen at the last refresh. Returns the new RowVersion. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.RepositoryProfile
    SET LastCommitSha = @LastCommitSha,
        LastRefreshedUtc = SYSUTCDATETIME()
    OUTPUT inserted.RowVersion
    WHERE RepositoryProfileId = @RepositoryProfileId
      AND OwnerUserName = @OwnerUserName;
END
GO

GRANT EXECUTE ON OBJECT::dbo.usp_RepositoryProfile_List          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RepositoryProfile_Get           TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RepositoryProfile_Save          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RepositoryProfile_Delete        TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_RepositoryProfile_MarkRefreshed TO [DbToolApplication];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 3)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (3, N'003_Phase3_RepositoryProfiles.sql', N'Phase 3: saved Git repository selections.');
GO

PRINT 'Schema version 3 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
