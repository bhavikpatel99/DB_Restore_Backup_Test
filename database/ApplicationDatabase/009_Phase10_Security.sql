/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 009_Phase10_Security.sql
  Phase  : 10
  Schema : version 9 (requires version 8)
  Purpose: Role-based access, security policy and audit administration.
             - dbo.AppRole                 the four application roles (Viewer, Developer, DBA, Administrator)
             - dbo.AppUserRole             Windows accounts or groups and their role (one role per principal)
             - dbo.PrincipalNameList       table type: the caller's Windows group names
             - usp_Security_ResolveRole    the caller's role assignments; with Windows authentication the
                                           identity and group membership are taken from the server, not the client
             - usp_AppRole_List, usp_AppUserRole_List, usp_AppUserRole_Save, usp_AppUserRole_Delete
             - usp_AuditLog_Search         audit entries by category, outcome, period and text
             - usp_AppSetting_Upsert       now validates the security policy values and audits every change
             - usp_AuditLog_Purge          now audits the purge itself
             - database role [DbToolAdministrator]: the only role allowed to change roles, settings and purge the
               audit log (it is also a member of [DbToolApplication])
             - security policy settings in dbo.AppSetting (Security.*)

  Role, setting and purge changes are written to dbo.AuditLog by the procedures themselves, together with the
  SQL Server login that made them, so they are audited even when the client is not the application.

  The first deployment grants Administrator to the Windows login that runs this script (when it is a Windows login).
  Until an Administrator is assigned, the application treats every user as Administrator and shows a warning.

  Idempotent: safe to run more than once.
=============================================================================*/
USE [DatabaseBackupRestoreTool];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 8)
    THROW 50900, N'Schema version 8 is required. Run 008_Phase9_Reporting.sql first.', 1;
GO

/*-----------------------------------------------------------------------------
  Tables
-----------------------------------------------------------------------------*/
IF OBJECT_ID(N'dbo.AppRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppRole
    (
        RoleName        nvarchar(30)    NOT NULL,
        RoleRank        tinyint         NOT NULL,
        Description     nvarchar(400)   NOT NULL,
        CONSTRAINT PK_AppRole PRIMARY KEY CLUSTERED (RoleName),
        CONSTRAINT UQ_AppRole_RoleRank UNIQUE (RoleRank)
    );
END
GO

MERGE dbo.AppRole AS t
USING (VALUES
    (N'Viewer',        1, N'Views the dashboard, execution history and reports, and exports reports. Cannot change any database.'),
    (N'Developer',     2, N'Viewer, plus: connection and repository profiles, script downloads, script execution, backups and tests on non-production databases.'),
    (N'DBA',           3, N'Developer, plus: restores, and every operation on production databases (still with the typed confirmations). Views the audit log.'),
    (N'Administrator', 4, N'DBA, plus: security policy, role assignments and audit log retention.')
) AS s (RoleName, RoleRank, Description)
ON t.RoleName = s.RoleName
WHEN MATCHED AND (t.RoleRank <> s.RoleRank OR t.Description <> s.Description) THEN
    UPDATE SET RoleRank = s.RoleRank, Description = s.Description
WHEN NOT MATCHED THEN
    INSERT (RoleName, RoleRank, Description) VALUES (s.RoleName, s.RoleRank, s.Description);
GO

IF OBJECT_ID(N'dbo.AppUserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppUserRole
    (
        AppUserRoleId   int IDENTITY(1, 1) NOT NULL,
        PrincipalName   nvarchar(256)   NOT NULL,
        PrincipalType   nvarchar(10)    NOT NULL,
        RoleName        nvarchar(30)    NOT NULL,
        Notes           nvarchar(300)   NULL,
        GrantedBy       nvarchar(256)   NOT NULL,
        GrantedUtc      datetime2(3)    NOT NULL CONSTRAINT DF_AppUserRole_GrantedUtc DEFAULT (SYSUTCDATETIME()),
        GrantedByLogin  nvarchar(256)   NOT NULL CONSTRAINT DF_AppUserRole_GrantedByLogin DEFAULT (ORIGINAL_LOGIN()),
        CONSTRAINT PK_AppUserRole PRIMARY KEY CLUSTERED (AppUserRoleId),
        CONSTRAINT UQ_AppUserRole_Principal UNIQUE (PrincipalName),
        CONSTRAINT FK_AppUserRole_Role FOREIGN KEY (RoleName) REFERENCES dbo.AppRole (RoleName),
        CONSTRAINT CK_AppUserRole_PrincipalType CHECK (PrincipalType IN (N'User', N'Group')),
        CONSTRAINT CK_AppUserRole_PrincipalName CHECK (LEN(PrincipalName) > 0 AND PrincipalName NOT LIKE N'%[%*?;]%')
    );
END
GO

IF TYPE_ID(N'dbo.PrincipalNameList') IS NULL
    CREATE TYPE dbo.PrincipalNameList AS TABLE (PrincipalName nvarchar(256) NOT NULL PRIMARY KEY);
GO

/*-----------------------------------------------------------------------------
  Role resolution
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_Security_ResolveRole
    @ClientUserName nvarchar(256),
    @ClientGroups   dbo.PrincipalNameList READONLY
AS
/* Result set 1: the role assignments that apply to the caller, highest role first.
   Result set 2: one row - EffectiveUserName, IsVerifiedIdentity, AdministratorCount, AssignmentCount, DefaultRole.

   Windows authentication (the session has an NT user name): the user name is ORIGINAL_LOGIN() and group
   assignments match through IS_MEMBER, i.e. the Windows token checked by SQL Server. The client values are ignored.
   SQL Server authentication: the server cannot know the Windows user, so the user and group names reported by the
   application are used (IsVerifiedIdentity = 0). */
BEGIN
    SET NOCOUNT ON;

    DECLARE @ntUser nvarchar(256);
    SELECT @ntUser = NULLIF(nt_user_name, N'') FROM sys.dm_exec_sessions WHERE session_id = @@SPID;

    DECLARE @verified bit = CASE WHEN @ntUser IS NOT NULL THEN 1 ELSE 0 END;
    DECLARE @userName nvarchar(256) = CASE WHEN @verified = 1 THEN ORIGINAL_LOGIN() ELSE NULLIF(LTRIM(RTRIM(@ClientUserName)), N'') END;

    SELECT ur.AppUserRoleId, ur.PrincipalName, ur.PrincipalType, ur.RoleName, r.RoleRank
    FROM dbo.AppUserRole AS ur
    INNER JOIN dbo.AppRole AS r ON r.RoleName = ur.RoleName
    WHERE (ur.PrincipalType = N'User' AND ur.PrincipalName = @userName)
       OR (ur.PrincipalType = N'Group'
           AND ((@verified = 1 AND CHARINDEX(N'\', ur.PrincipalName) > 0 AND IS_MEMBER(ur.PrincipalName) = 1)
             OR (@verified = 0 AND EXISTS (SELECT 1 FROM @ClientGroups AS g WHERE g.PrincipalName = ur.PrincipalName))))
    ORDER BY r.RoleRank DESC, ur.PrincipalType DESC, ur.PrincipalName;

    SELECT EffectiveUserName  = @userName,
           IsVerifiedIdentity = @verified,
           AdministratorCount = (SELECT COUNT(*) FROM dbo.AppUserRole WHERE RoleName = N'Administrator'),
           AssignmentCount    = (SELECT COUNT(*) FROM dbo.AppUserRole),
           DefaultRole        = COALESCE((SELECT s.SettingValue FROM dbo.AppSetting AS s
                                          INNER JOIN dbo.AppRole AS r ON r.RoleName = s.SettingValue
                                          WHERE s.SettingKey = N'Security.DefaultRole'), N'Viewer');
END
GO

/*-----------------------------------------------------------------------------
  Role administration
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_AppRole_List
AS
BEGIN
    SET NOCOUNT ON;

    SELECT RoleName, RoleRank, Description FROM dbo.AppRole ORDER BY RoleRank;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AppUserRole_List
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ur.AppUserRoleId, ur.PrincipalName, ur.PrincipalType, ur.RoleName, r.RoleRank, ur.Notes,
           ur.GrantedBy, ur.GrantedUtc, ur.GrantedByLogin
    FROM dbo.AppUserRole AS ur
    INNER JOIN dbo.AppRole AS r ON r.RoleName = ur.RoleName
    ORDER BY r.RoleRank DESC, ur.PrincipalName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AppUserRole_Save
    @PrincipalName  nvarchar(256),
    @PrincipalType  nvarchar(10),
    @RoleName       nvarchar(30),
    @Notes          nvarchar(300)   = NULL,
    @ChangedBy      nvarchar(256),
    @MachineName    nvarchar(128)   = NULL,
    @AppUserRoleId  int             OUTPUT
AS
/* Assigns a role to a Windows account or group (one role per principal: an existing assignment is changed).
   The last Administrator cannot be downgraded. The change is written to the audit log. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @PrincipalName = NULLIF(LTRIM(RTRIM(@PrincipalName)), N'');
    SET @ChangedBy = NULLIF(LTRIM(RTRIM(@ChangedBy)), N'');

    IF @PrincipalName IS NULL
        THROW 50901, N'@PrincipalName is required.', 1;
    IF @PrincipalName LIKE N'%[%*?;]%'
        THROW 50902, N'@PrincipalName must be a single Windows account or group name, without wildcards.', 1;
    IF @PrincipalType IS NULL OR @PrincipalType NOT IN (N'User', N'Group')
        THROW 50903, N'@PrincipalType must be User or Group.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.AppRole WHERE RoleName = @RoleName)
        THROW 50904, N'@RoleName must be Viewer, Developer, DBA or Administrator.', 1;
    IF @ChangedBy IS NULL
        THROW 50905, N'@ChangedBy is required.', 1;

    BEGIN TRANSACTION;

    DECLARE @oldRole nvarchar(30), @oldType nvarchar(10), @id int;
    SELECT @id = AppUserRoleId, @oldRole = RoleName, @oldType = PrincipalType
    FROM dbo.AppUserRole WITH (UPDLOCK, HOLDLOCK)
    WHERE PrincipalName = @PrincipalName;

    IF @oldRole = N'Administrator' AND @RoleName <> N'Administrator'
       AND (SELECT COUNT(*) FROM dbo.AppUserRole WITH (UPDLOCK, HOLDLOCK) WHERE RoleName = N'Administrator') = 1
        THROW 50906, N'This is the last Administrator assignment. Assign Administrator to another account or group first.', 1;

    IF @id IS NULL
    BEGIN
        INSERT INTO dbo.AppUserRole (PrincipalName, PrincipalType, RoleName, Notes, GrantedBy)
        VALUES (@PrincipalName, @PrincipalType, @RoleName, NULLIF(LTRIM(RTRIM(@Notes)), N''), @ChangedBy);
        SET @id = CAST(SCOPE_IDENTITY() AS int);
    END
    ELSE
    BEGIN
        UPDATE dbo.AppUserRole
        SET PrincipalType = @PrincipalType, RoleName = @RoleName, Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
            GrantedBy = @ChangedBy, GrantedUtc = SYSUTCDATETIME(), GrantedByLogin = ORIGINAL_LOGIN()
        WHERE AppUserRoleId = @id;
    END

    INSERT INTO dbo.AuditLog (UserName, MachineName, Category, Action, Details, Outcome)
    VALUES (@ChangedBy, @MachineName, N'Security', CASE WHEN @oldRole IS NULL THEN N'RoleAssigned' ELSE N'RoleChanged' END,
            @PrincipalType + N' ' + @PrincipalName + N': '
            + CASE WHEN @oldRole IS NULL THEN @RoleName ELSE @oldRole + N' -> ' + @RoleName END
            + N' (SQL login ' + ORIGINAL_LOGIN() + N')', N'Success');

    COMMIT TRANSACTION;
    SET @AppUserRoleId = @id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AppUserRole_Delete
    @AppUserRoleId  int,
    @ChangedBy      nvarchar(256),
    @MachineName    nvarchar(128)   = NULL
AS
/* Removes a role assignment. The last Administrator assignment cannot be removed. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @ChangedBy = NULLIF(LTRIM(RTRIM(@ChangedBy)), N'');
    IF @ChangedBy IS NULL
        THROW 50905, N'@ChangedBy is required.', 1;

    BEGIN TRANSACTION;

    DECLARE @name nvarchar(256), @type nvarchar(10), @role nvarchar(30);
    SELECT @name = PrincipalName, @type = PrincipalType, @role = RoleName
    FROM dbo.AppUserRole WITH (UPDLOCK, HOLDLOCK)
    WHERE AppUserRoleId = @AppUserRoleId;

    IF @name IS NULL
        THROW 50907, N'The role assignment does not exist (it may have been removed by someone else).', 1;

    IF @role = N'Administrator'
       AND (SELECT COUNT(*) FROM dbo.AppUserRole WITH (UPDLOCK, HOLDLOCK) WHERE RoleName = N'Administrator') = 1
        THROW 50906, N'This is the last Administrator assignment. Assign Administrator to another account or group first.', 1;

    DELETE FROM dbo.AppUserRole WHERE AppUserRoleId = @AppUserRoleId;

    INSERT INTO dbo.AuditLog (UserName, MachineName, Category, Action, Details, Outcome)
    VALUES (@ChangedBy, @MachineName, N'Security', N'RoleRemoved',
            @type + N' ' + @name + N': ' + @role + N' removed (SQL login ' + ORIGINAL_LOGIN() + N')', N'Success');

    COMMIT TRANSACTION;
END
GO

/*-----------------------------------------------------------------------------
  Settings and audit administration
-----------------------------------------------------------------------------*/
CREATE OR ALTER PROCEDURE dbo.usp_AppSetting_Upsert
    @SettingKey   nvarchar(100),
    @SettingValue nvarchar(max) = NULL,
    @Description  nvarchar(500) = NULL,
    @UpdatedBy    nvarchar(256),
    @MachineName  nvarchar(128) = NULL
AS
/* Inserts or updates one setting. Secrets must never be stored here. Security policy values are validated and every
   change is written to the audit log. */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @SettingKey = NULLIF(LTRIM(RTRIM(@SettingKey)), N'');
    IF @SettingKey IS NULL
        THROW 50020, N'@SettingKey is required.', 1;
    IF NULLIF(LTRIM(RTRIM(@UpdatedBy)), N'') IS NULL
        THROW 50021, N'@UpdatedBy is required.', 1;

    IF @SettingKey = N'Security.DefaultRole' AND NOT EXISTS (SELECT 1 FROM dbo.AppRole WHERE RoleName = @SettingValue)
        THROW 50910, N'Security.DefaultRole must be Viewer, Developer, DBA or Administrator.', 1;
    IF @SettingKey IN (N'Security.AllowProductionScriptExecution', N'Security.RequireBackupBeforeProductionExecution',
                       N'Security.AllowRestoreOverProduction', N'Security.AllowProductionTesting')
       AND (@SettingValue IS NULL OR @SettingValue NOT IN (N'true', N'false'))
        THROW 50911, N'This setting must be true or false.', 1;
    IF @SettingKey = N'AuditRetentionDays' AND (TRY_CONVERT(int, @SettingValue) IS NULL OR TRY_CONVERT(int, @SettingValue) NOT BETWEEN 30 AND 3650)
        THROW 50912, N'AuditRetentionDays must be a whole number from 30 to 3650.', 1;

    BEGIN TRANSACTION;

    DECLARE @old nvarchar(max), @existed bit = 0;
    SELECT @old = SettingValue, @existed = 1 FROM dbo.AppSetting WITH (UPDLOCK, SERIALIZABLE) WHERE SettingKey = @SettingKey;

    IF @existed = 1
        UPDATE dbo.AppSetting
        SET SettingValue = @SettingValue,
            Description  = COALESCE(@Description, Description),
            UpdatedUtc   = SYSUTCDATETIME(),
            UpdatedBy    = @UpdatedBy
        WHERE SettingKey = @SettingKey;
    ELSE
        INSERT INTO dbo.AppSetting (SettingKey, SettingValue, Description, UpdatedBy)
        VALUES (@SettingKey, @SettingValue, @Description, @UpdatedBy);

    IF @existed = 0 OR ISNULL(@old, N'<null>') <> ISNULL(@SettingValue, N'<null>')
        INSERT INTO dbo.AuditLog (UserName, MachineName, Category, Action, Details, Outcome)
        VALUES (@UpdatedBy, @MachineName, N'Security', N'SettingChanged',
                @SettingKey + N': ' + ISNULL(LEFT(@old, 200), N'(not set)') + N' -> ' + ISNULL(LEFT(@SettingValue, 200), N'(not set)')
                + N' (SQL login ' + ORIGINAL_LOGIN() + N')', N'Success');

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_Purge
    @OlderThanDays int,
    @DeletedRows   int OUTPUT,
    @PurgedBy      nvarchar(256) = NULL,
    @MachineName   nvarchar(128) = NULL
AS
/* Deletes audit entries older than @OlderThanDays (minimum 30) in batches, then records the purge itself. */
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

    INSERT INTO dbo.AuditLog (UserName, MachineName, Category, Action, Details, Outcome)
    VALUES (COALESCE(NULLIF(LTRIM(RTRIM(@PurgedBy)), N''), ORIGINAL_LOGIN()), @MachineName, N'Security', N'AuditLogPurged',
            CONVERT(nvarchar(20), @DeletedRows) + N' entries older than ' + CONVERT(nvarchar(20), @OlderThanDays)
            + N' days removed (SQL login ' + ORIGINAL_LOGIN() + N')', N'Success');
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_Search
    @Category   nvarchar(50)    = NULL,
    @Outcome    nvarchar(20)    = NULL,
    @FromUtc    datetime2(3)    = NULL,
    @ToUtc      datetime2(3)    = NULL,
    @Text       nvarchar(200)   = NULL,
    @Top        int             = 500
AS
/* Audit entries, newest first. The text matches the user, machine, action or details (LIKE wildcards escaped). */
BEGIN
    SET NOCOUNT ON;

    DECLARE @pattern nvarchar(450) = dbo.ufn_LikeContains(@Text);

    SELECT TOP (CASE WHEN @Top BETWEEN 1 AND 5000 THEN @Top ELSE 500 END)
           AuditLogId, EventTimeUtc, UserName, MachineName, Category, Action, Details, Outcome, CorrelationId
    FROM dbo.AuditLog
    WHERE (@Category IS NULL OR Category = @Category)
      AND (@Outcome IS NULL OR Outcome = @Outcome)
      AND (@FromUtc IS NULL OR EventTimeUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR EventTimeUtc < @ToUtc)
      AND (@pattern IS NULL OR UserName LIKE @pattern OR MachineName LIKE @pattern OR Action LIKE @pattern OR Details LIKE @pattern)
    ORDER BY AuditLogId DESC;
END
GO

/*-----------------------------------------------------------------------------
  Permissions
  [DbToolApplication]   every user of the tool: EXECUTE on the everyday procedures.
  [DbToolAdministrator] application administrators: role assignments, settings, audit purge.
      CREATE USER [DOMAIN\DbToolAdmins] FOR LOGIN [DOMAIN\DbToolAdmins];
      ALTER ROLE [DbToolAdministrator] ADD MEMBER [DOMAIN\DbToolAdmins];
-----------------------------------------------------------------------------*/
IF DATABASE_PRINCIPAL_ID(N'DbToolAdministrator') IS NULL
    CREATE ROLE [DbToolAdministrator] AUTHORIZATION [dbo];
GO

IF IS_ROLEMEMBER(N'DbToolApplication', N'DbToolAdministrator') = 0
    ALTER ROLE [DbToolApplication] ADD MEMBER [DbToolAdministrator];
GO

GRANT EXECUTE ON TYPE::dbo.PrincipalNameList          TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_Security_ResolveRole TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AppRole_List         TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AppUserRole_List     TO [DbToolApplication];
GRANT EXECUTE ON OBJECT::dbo.usp_AuditLog_Search      TO [DbToolApplication];

GRANT EXECUTE ON OBJECT::dbo.usp_AppUserRole_Save     TO [DbToolAdministrator];
GRANT EXECUTE ON OBJECT::dbo.usp_AppUserRole_Delete   TO [DbToolAdministrator];
GRANT EXECUTE ON OBJECT::dbo.usp_AppSetting_Upsert    TO [DbToolAdministrator];
GRANT EXECUTE ON OBJECT::dbo.usp_AuditLog_Purge       TO [DbToolAdministrator];
GO

-- Earlier versions may have granted the administrative procedures to every user: make sure they are not.
REVOKE EXECUTE ON OBJECT::dbo.usp_AppSetting_Upsert FROM [DbToolApplication];
REVOKE EXECUTE ON OBJECT::dbo.usp_AuditLog_Purge    FROM [DbToolApplication];
GO

/*-----------------------------------------------------------------------------
  Security policy defaults (changed on the Settings page by an Administrator)
-----------------------------------------------------------------------------*/
MERGE dbo.AppSetting AS t
USING (VALUES
    (N'Security.DefaultRole', N'Viewer',
        N'Role of users with no role assignment once an Administrator is assigned.'),
    (N'Security.AllowProductionScriptExecution', N'true',
        N'false: scripts are never executed against production databases, whatever the role.'),
    (N'Security.RequireBackupBeforeProductionExecution', N'true',
        N'true: script execution on a production database always takes a verified backup first.'),
    (N'Security.AllowRestoreOverProduction', N'false',
        N'true: a DBA may replace a production database with a restore (with typed confirmation and a safety backup).'),
    (N'Security.AllowProductionTesting', N'true',
        N'false: tests never run against production databases, not even the read-only checks.')
) AS s (SettingKey, SettingValue, Description)
ON t.SettingKey = s.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedBy) VALUES (s.SettingKey, s.SettingValue, s.Description, ORIGINAL_LOGIN());
GO

/*-----------------------------------------------------------------------------
  First Administrator: the Windows login that deploys the schema
-----------------------------------------------------------------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.AppUserRole WHERE RoleName = N'Administrator')
   AND CHARINDEX(N'\', ORIGINAL_LOGIN()) > 0
   AND EXISTS (SELECT 1 FROM sys.dm_exec_sessions WHERE session_id = @@SPID AND NULLIF(nt_user_name, N'') IS NOT NULL)
BEGIN
    INSERT INTO dbo.AppUserRole (PrincipalName, PrincipalType, RoleName, Notes, GrantedBy)
    VALUES (ORIGINAL_LOGIN(), N'User', N'Administrator', N'Deployed schema version 9', ORIGINAL_LOGIN());

    INSERT INTO dbo.AuditLog (UserName, MachineName, Category, Action, Details, Outcome)
    VALUES (ORIGINAL_LOGIN(), HOST_NAME(), N'Security', N'RoleAssigned',
            N'User ' + ORIGINAL_LOGIN() + N': Administrator (first Administrator, schema deployment)', N'Success');

    PRINT 'Administrator role assigned to ' + ORIGINAL_LOGIN() + '.';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 9)
    INSERT INTO dbo.SchemaVersion (VersionNumber, ScriptName, Description)
    VALUES (9, N'009_Phase10_Security.sql', N'Phase 10: roles, security policy and audit administration.');
GO

PRINT 'Schema version 9 deployed.';
EXEC dbo.usp_App_GetSchemaInfo;
GO
