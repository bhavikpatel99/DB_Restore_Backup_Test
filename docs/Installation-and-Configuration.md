# Installation and configuration

## 1. Prerequisites

| Component | Requirement |
|---|---|
| Operating system | Windows 10 / 11, or Windows Server 2016 or later |
| Runtime | .NET Framework 4.8 or 4.8.1 (included in current Windows versions) |
| Application database | SQL Server 2016 SP1 or later: LocalDB, Express, Standard, Enterprise or Azure SQL Managed Instance |
| Build (developers) | Visual Studio 2022 (17.2 or later) with the **.NET desktop development** workload and the **.NET Framework 4.8 targeting pack** |
| Database deployment | `sqlcmd` (installed with SSMS or the SQL Server command-line tools), or SSMS / Azure Data Studio |

LocalDB ships with Visual Studio (`(localdb)\MSSQLLocalDB`). It is the default application
database for a single-user installation.

## 2. Build

### Visual Studio
1. Open `DatabaseBackupRestoreTool.sln`.
2. Set **DatabaseBackupRestoreTool.UI** as the startup project (right-click → *Set as Startup Project*).
3. **Build → Build Solution** (`Ctrl+Shift+B`). NuGet packages are restored automatically.
4. Press `F5` to run.

### Command line
```bash
msbuild DatabaseBackupRestoreTool.sln /restore /p:Configuration=Release
```
or, with the .NET SDK installed:
```bash
dotnet build DatabaseBackupRestoreTool.sln -c Release
```
The application is written to `src\DatabaseBackupRestoreTool.UI\bin\Release\net48\`. Copy that
whole folder to install it (xcopy deployment). The `Microsoft.Data.SqlClient.SNI.*.dll` files in
the folder are required.

## 3. Deploy the application database

Run the deployment batch file from `database\ApplicationDatabase`:

```bash
Deploy-ApplicationDatabase.cmd "(localdb)\MSSQLLocalDB"
```
or for a shared server:
```bash
Deploy-ApplicationDatabase.cmd SQL01\INSTANCE
```

The scripts are idempotent and safe to run again. They create or upgrade the
`DatabaseBackupRestoreTool` database, the tables, the stored procedures and the `DbToolApplication`
and `DbToolAdministrator` roles, and record the schema version (currently 11).

**Run the deployment with your own Windows login.** Schema version 9 makes the Windows login that deploys it the
first **Administrator** of the tool (see *Roles and security policy* below).

Alternatively, execute the numbered scripts in SSMS in order: `000_CreateDatabase.sql`,
`001_Phase1_CoreSchema.sql`, `002_Phase2_ConnectionProfiles.sql`, `003_Phase3_RepositoryProfiles.sql`, `004_Phase5_ExecutionHistory.sql`, `005_Phase6_BackupHistory.sql`, `006_Phase7_RestoreHistory.sql`, `007_Phase8_TestRuns.sql`, `008_Phase9_Reporting.sql`, `009_Phase10_Security.sql`, `010_Phase10_DataOperations.sql` (data import history),
`011_Phase11_DataExport.sql` (data export history), `012_Phase12_QueryEditor.sql` (query history, schema version 12). When you upgrade, run the scripts
you haven't applied yet. Re-running all of them is also safe.

### Grant access (shared server)
The application needs only EXECUTE permission on its procedures, which the role provides:
```sql
USE [DatabaseBackupRestoreTool];
CREATE USER [DOMAIN\DbToolUsers] FOR LOGIN [DOMAIN\DbToolUsers];
ALTER ROLE [DbToolApplication] ADD MEMBER [DOMAIN\DbToolUsers];
```
The people who administer the tool (roles, security policy, audit purge) also need the `DbToolAdministrator`
database role. It is the only role that may execute the administrative procedures:
```sql
CREATE USER [DOMAIN\DbToolAdmins] FOR LOGIN [DOMAIN\DbToolAdmins];
ALTER ROLE [DbToolAdministrator] ADD MEMBER [DOMAIN\DbToolAdmins];
```

## 4. Configure `DatabaseBackupRestoreTool.exe.config`

`App.config` becomes `DatabaseBackupRestoreTool.exe.config` next to the executable.

| Key | Default | Meaning |
|---|---|---|
| `DataRootFolder` | `%LOCALAPPDATA%\DatabaseBackupTool` | Root for local data. Environment variables are expanded |
| `ScriptsFolder` | `DatabaseScripts` | Downloaded scripts (`DatabaseScripts\Repository\Branch\…`). Relative paths resolve against `DataRootFolder` |
| `LogsFolder` | `Logs` | Daily log files `app-YYYYMMDD.log` |
| `ReportsFolder` | `Reports` | Exported reports |
| `DefaultCommandTimeoutSeconds` | `300` | Default command timeout per batch on the SQL Scripts page (1–86400); can be changed per run |
| `ConnectionTimeoutSeconds` | `15` | Connection timeout (1–300) |
| `LogRetentionDays` | `30` | Number of daily log files kept (1–3650) |
| `MinimumLogLevel` | `Information` | `Verbose`, `Debug`, `Information`, `Warning`, `Error` or `Fatal` |
| `AllowMultipleInstances` | `false` | `false` allows one instance per Windows session |
| `ProductionNamePatterns` | `prod,prd,live,production` | Words that mark a server, instance, database or profile name as production (for example `SQLPROD01`, `PRODDB`, `Sales_Prod`) |
| `OfflineRole` | `Developer` | Role used while the roles cannot be read from the application database (`Viewer` or `Developer`). Production operations, restores and settings always need the application database |
| connection string `AppDatabase` | LocalDB, Integrated Security | The application database |

Invalid values stop start-up with a message that lists every problem. Warnings (for example, no
application database configured) are written to the log, and the dashboard shows them.

### Protecting the connection string
Prefer **Integrated Security**. If a SQL login is unavoidable, encrypt the `<connectionStrings>`
section with Windows DPAPI on the target computer. Run this from the application folder, as a user who can write
to the configuration file:

```bash
DatabaseBackupRestoreTool.exe /protect-config
```

The exit code is 0 on success and 4 on failure. `DatabaseBackupRestoreTool.exe /unprotect-config` decrypts the
section again, for example to change the connection string. The section is encrypted for the computer
(DataProtectionConfigurationProvider), so every user of that computer can run the tool. A copy of the file is
useless on another computer: run `/protect-config` on each computer after copying the plain file. The application
reads the encrypted section transparently. **Settings → Security Check** reports a plain-text password in the file
as *Fail*. Never commit a password to source control.

### Saved connection profiles
Connection profiles are stored in the application database per Windows user. Saved passwords are
encrypted with Windows DPAPI for that user. On another computer, or as another user, the password
must be entered again. The database rejects any password value that is not DPAPI-protected.

### Backups (target servers)
- **Backup files are written by the SQL Server service**, not by this application. The folder is a
  folder **on the SQL Server computer** (for example `D:\Backups`, a share such as
  `\\fileserver\backups`, or `/var/opt/mssql/backup` on Linux). The SQL Server service account
  (for example `NT Service\MSSQLSERVER`) needs Modify permission on it. For a network share, use a
  domain account or the computer account of the SQL Server.
- Permissions of the login:
  - Backups need **BACKUP DATABASE** / **BACKUP LOG** (`db_backupoperator`, `db_owner` or `sysadmin`).
  - Verification (`RESTORE VERIFYONLY`) needs **CREATE DATABASE**. Without it, backups are reported as
    "not verified".
  - Optional: **VIEW SERVER STATE** shows the free space of the destination and the service account.
  - Optional: reading `msdb` lists the server's backup history.
- The page proposes the instance's default backup folder, then the last folder you used on that server
  (kept per Windows user in `%LOCALAPPDATA%\DatabaseBackupTool\preferences.json`).
- Existing files are never overwritten: each backup gets a new timestamped name, and a name that already
  exists is refused.

### Restores (target servers)
- **Backup files are read by the SQL Server service**: the path is a path **on the SQL Server computer**,
  and the service account needs read permission on the file and its folder (on a share: a domain account
  or the computer account). New database files are created by the service in the instance's default
  data and log folders (or the paths you enter), so it needs write permission there.
- Permissions of the login:
  - Restoring into a **new** database needs **CREATE DATABASE** (for example the `dbcreator` server role).
  - **Replacing** an existing database needs `sysadmin` or `dbcreator`, or ownership of that database.
  - Reading backup files (`RESTORE HEADERONLY`, `FILELISTONLY`, `VERIFYONLY`) needs CREATE DATABASE as well.
  - The integrity check (`DBCC CHECKDB`) needs `db_owner` in the restored database or `sysadmin`; without it
    the result is "not verified".
  - Optional: **VIEW SERVER STATE** counts other sessions and shows free space; **VIEW ANY DEFINITION**
    (or CREATE DATABASE) shows the files of other databases for conflict checks.
- Replacing a database takes a full, copy-only safety backup first (to the backup folder used on the
  Backup page or the instance default), so the backup permissions above apply as well.
- The tool never restores `master`, `model`, `msdb`, `tempdb`, `distribution` or its own application database.

### Testing (target servers)
- Tests run with the login of the active connection against the database chosen on the Script Testing page
  (by default a copy restored with the tool). The login needs the permissions the test scripts use (for example
  `db_datareader`, `db_datawriter`, EXECUTE on the procedures).
- Object, compile and reference checks read metadata only: they need **VIEW DEFINITION** on the test database
  (included in `db_owner`). Without it the checks report what they could not read.
- Test scripts and procedure tests run inside a transaction that is rolled back, unless you choose to keep the
  changes (never for production databases). A test run takes the same exclusive application lock as script
  execution, so tests and script execution never overlap on one database.
- Never tested: `master`, `model`, `msdb`, `tempdb`, `distribution` and the tool's own application database.

### Roles and security policy
The tool has four roles. A role is assigned to a Windows account or a Windows group on **Settings → Roles**.

| Role | Can |
|---|---|
| **Viewer** | Connect to a database (without saving the profile), view and export reports |
| **Developer** | Viewer, plus: manage connection profiles and repositories, download scripts, execute scripts, run tests, create backups (non-production databases) |
| **DBA** | Developer, plus: restore databases, any operation on a production database, view the audit log |
| **Administrator** | DBA, plus: manage roles, change the security policy, purge the audit log |

- **Role resolution:**
  - With Windows authentication to the application database, SQL Server determines the user's Windows account and groups.
  - When both a user assignment and group assignments apply, the highest role wins.
  - Users without an assignment get the **default role** of the security policy (Viewer by default).
- **First Administrator:** the Windows login that deploys `009_Phase10_Security.sql`. Until an Administrator
  exists, every user is treated as Administrator, and the status bar warns about it.
- **Lock-out protection:** the last Administrator cannot be removed or demoted.
- **Administrators need two things:**
  - the Administrator role in the tool;
  - a SQL Server login in the `DbToolAdministrator` database role (see *Grant access*).
- **Offline:** without the application database the tool uses `OfflineRole` (at most Developer). Production
  operations, restores and settings are then unavailable.
- **Security policy** (Settings → Security Policy, Administrators only, every change audited):

  | Setting | Default | Meaning |
  |---|---|---|
  | Default role | Viewer | Role of users without an assignment |
  | Allow script execution on production | On | Off: scripts never run on production, whatever the role |
  | Require a verified backup before production execution | On | The pre-execution backup cannot be skipped on production |
  | Allow restore over production | **Off** | On: a DBA may replace a production database (typed confirmation and safety backup) |
  | Allow testing on production | On | Off: no tests at all on production databases |
  | Audit retention | 365 days | Entries older than this can be purged (30–3650) |
- Every refused operation, role change, policy change and purge is written to the audit log, which cannot be
  deleted from. DBAs and Administrators search it on **Settings → Audit Log**.
- **Settings → Security Check** reviews the installation:
  - credentials and encryption of the application database;
  - roles;
  - production protection;
  - secret masking;
  - DPAPI;
  - elevation;
  - single instance;
  - GitHub transport.

### Error handling
An unexpected error opens a dialog with an **error ID** (for example `E-20261204-153012-7F3A`). The same ID is
written to the log file. **Copy Details** copies the masked details (no passwords or tokens) for a support request;
**Open Log Folder** opens the logs.

### Execution history and reports
- The **Execution History** and **Reports** pages read the application database only (never the target servers).
  `008_Phase9_Reporting.sql` grants `DbToolApplication` EXECUTE on the search procedures; no table permissions are needed.
- Without an application database, only the runs of the current application session can be viewed and exported.
- Exports are written where you choose in the save dialog (default: `ReportsFolder`). Each export is recorded in the
  audit log with the file name only. Reports contain server, database, repository, user and script names, never
  passwords, tokens or connection strings; store them like any other operational document.

### Executing scripts (target databases)
- Scripts run with the login of the active connection (Database Connections). It needs the permissions
  the scripts require, for example `db_ddladmin` to create tables and procedures and `db_datawriter`
  for data changes. The tool adds no permissions of its own.
- Each run takes an exclusive application lock (`sp_getapplock`, resource
  `DatabaseBackupRestoreTool.ScriptExecution`) in the target database. A second run against the same
  database, from any computer, is refused until the first one ends. No extra permission is required.
- Every script gets its own, non-pooled connection, so `SET` options, temporary tables and `USE`
  never carry over to the next script.
- With the application database configured, every run is recorded in `dbo.ExecutionSession`,
  `dbo.ScriptExecution` and `dbo.ExecutionLogEntry`. A run that cannot be recorded does not start.

### Importing data (target databases)
- Imports use the login of the active connection. It needs `SELECT`, `INSERT` (and `UPDATE` / `DELETE` for Update
  Existing, Upsert and Replace Data) on the target table, permission to see the table's definition, and `ALTER` on the
  table only when identity values are kept from the file (`SET IDENTITY_INSERT`). The tool adds no permissions.
- Excel files are read with ExcelDataReader (`.xlsx` and `.xls`); Microsoft Office does not need to be installed.
  SQL INSERT files are parsed, never executed: statements other than `INSERT ... VALUES` are ignored and listed.
- Nothing is written before a validation has read the whole file. An import uses its own, non-pooled connection,
  a session temp table filled with `SqlBulkCopy`, and an exclusive application lock (`sp_getapplock`, resource
  `DatabaseBackupRestoreTool.Import:<object id>:<schema>.<table>`), so a second import into the same table, from any
  computer, is refused until the first one ends. Replace Data deletes and inserts in one transaction.
- Production databases follow the security policy, like scripts: only a DBA or Administrator may import, only when the
  policy allows changes to production, with the database name typed as confirmation, and with a verified backup first
  when the policy requires one.
- With the application database configured, every import is recorded in `dbo.DataOperation` and
  `dbo.DataOperationIssue` (`010_Phase10_DataOperations.sql`). Values from the file are never stored there, nor in the
  log files or the audit log: the history holds row numbers, column names and messages, and SQL Server error text is
  stored with its values replaced by `(value hidden)`. The on-screen validation report and its export show the
  offending values so that the file can be corrected; store exported validation reports like the data file itself.

### Exporting data (source databases)
- Exports use the login of the active connection. It needs `SELECT` on the exported tables and permission to see their
  definition (`VIEW DEFINITION`, for structure scripts). The tool adds no permissions and never changes the source.
- Developers export from non-production databases; production databases need the DBA or Administrator role. System
  databases and the tool's own database are not offered.
- Files go to the folder you choose (default `Documents\Database Exports`). Each file is written as `*.partial` and
  renamed when complete; existing files are replaced only with *Replace existing files*. The SHA-256 and size of each file
  are recorded in `dbo.DataOperation` (`011_Phase11_DataExport.sql`), with the table, format, filter description
  (column names and operators only) and row count. Filter values and row values are never stored there, nor in the log
  files or the audit log. **Exported files contain the data itself: store and share them like the database.**
- Generated SQL scripts are never run by the tool. Review them and run them yourself, against a test database first.

### SQL Query Editor
- Queries run with the login of the active connection, in the database shown in the editor's banner, and need the
  permissions the query itself needs (as in SSMS). The completion list needs `VIEW DEFINITION`; without it, only
  keywords are offered.
- Developers run queries on non-production databases; production databases need the DBA or Administrator role, and a
  change also needs the database name typed and, when the security policy says so, a verified backup first (to the
  pre-execution backup folder). Production tabs start read-only; system databases and the tool's own database are
  always read-only.
- Each run is recorded in `dbo.DataOperation` (`012_Phase12_QueryEditor.sql`) with metadata only: the SHA-256 of the
  query text, statement kinds, row counts, duration and the error number. The query text is never stored on the server,
  in log files or in the audit log.
- *My recent queries* (the last 200) are kept with their text in `%LOCALAPPDATA%\DatabaseBackupTool\query-history.dat`,
  encrypted with DPAPI for the current Windows user, with passwords and secrets masked. **Clear My History** deletes them.
- Timeout (default 60 s) and the maximum rows kept per result set (default 50,000) are per-user settings on the page.

### Database Explorer
- The explorer uses the login of the active connection. To see objects, definitions and dependencies the login needs
  `VIEW DEFINITION`; to view rows, `SELECT`; to edit rows, `INSERT`, `UPDATE` and `DELETE` on the table. No objects are
  created in the target databases, and no database script is needed for this phase (schema version 12).
- Viewers browse the structure; Developers view and edit rows of non-production databases. Production rows need the DBA
  or Administrator role to be viewed; saving changes also needs the policy *Allow script execution on production*, the
  database name typed, and, when the policy says so, a verified backup first. System databases and the tool's own
  database show their structure only.
- Data is read one page at a time (100 to 5,000 rows). Values over 4,000 characters are cut on the server and cannot be
  edited in the grid. Tables without a primary or unique key are read-only in the grid.
- Each save is recorded in `dbo.DataOperation` (`OperationType = 'TableEdit'`) with counts and column names only.
  Searched, filtered and edited values are never stored there, nor in the log files or the audit log (category
  `DatabaseExplorer`). Exported rows are files that contain the data itself.

### GitHub access
- Public repositories work without a token (GitHub allows 60 anonymous requests per hour).
- Private repositories need a personal access token:
  - Fine-grained: *Contents: Read-only* on the repository.
  - Classic: the *repo* scope.
- Tokens are stored DPAPI-protected per Windows user when *Remember token* is ticked.
- Outbound HTTPS to `api.github.com` (or your GitHub Enterprise Server) must be allowed. The Windows
  system proxy is used with the signed-in user's credentials.
- GitHub Enterprise Server: use `https://<server>/api/v3` as the API URL. It's filled in
  automatically when you paste a repository URL from that server.

## 5. Files and folders created at run time

| Location | Content |
|---|---|
| `%LOCALAPPDATA%\DatabaseBackupTool\DatabaseScripts` | Scripts downloaded from Git (see below) |
| `%LOCALAPPDATA%\DatabaseBackupTool\Logs` | Application logs (secrets masked) |
| `%LOCALAPPDATA%\DatabaseBackupTool\Reports` | Exported reports: the default folder of the export dialog (any folder can be chosen) |
| `%LOCALAPPDATA%\DatabaseBackupTool\preferences.json` | Your choices: backup folder per server, backup before SQL execution (no secrets) |
| Application database | Profiles, execution history (sessions, script results, logs), audit trail |

### Downloaded scripts
```text
DatabaseScripts\
  <Repository>\                       e.g. DbScripts
    <Branch>\                         e.g. main, feature_new-tables (a '/' becomes '_')
      .dbtool-manifest.json           what was downloaded: commit, blob SHAs, time, user
      001_Tables.sql
      procs\usp_GetOrders.sql         the repository folder's sub-folders are preserved
    <Branch>.archived-20261130-0915\  a previous download, archived (never deleted)
  <Repository> (<owner>)\             a second repository with the same name from another owner
```
You may edit scripts in these folders. The tool flags edited files and never overwrites them
without confirmation. Files you add yourself are listed as *Local only* and are never changed.
Delete old `*.archived-*` folders yourself when you no longer need them.

## 6. Uninstall
Delete the application folder and `%LOCALAPPDATA%\DatabaseBackupTool`. Optionally drop the
`DatabaseBackupRestoreTool` database.
