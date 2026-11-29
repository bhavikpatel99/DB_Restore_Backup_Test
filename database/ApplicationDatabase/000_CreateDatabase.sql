/*=============================================================================
  Database Backup Restore Tool - application database
  Script : 000_CreateDatabase.sql
  Phase  : 1
  Purpose: Creates the application database if it does not exist.
           Run while connected to [master]. Safe to run more than once.

  The application database stores the tool's own data (connection profiles,
  repository settings, execution history, backup/restore history, audit log).
  It is NOT one of the target databases that scripts are executed against.

  To use a different name, replace DatabaseBackupRestoreTool below and in
  001_Phase1_CoreSchema.sql, and update the "AppDatabase" connection string
  in DatabaseBackupRestoreTool.exe.config.

  Requires: SQL Server 2016 SP1 or later (including LocalDB and Express).
=============================================================================*/
SET NOCOUNT ON;

IF DB_ID(N'DatabaseBackupRestoreTool') IS NULL
BEGIN
    CREATE DATABASE [DatabaseBackupRestoreTool];
    PRINT 'Database [DatabaseBackupRestoreTool] created.';
END
ELSE
BEGIN
    PRINT 'Database [DatabaseBackupRestoreTool] already exists - nothing to do.';
END
GO

ALTER DATABASE [DatabaseBackupRestoreTool] SET RECOVERY SIMPLE;
GO
