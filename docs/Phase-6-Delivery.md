# Phase 6: Database backup

**Status:** delivered for review. Phase 7 (database restore) starts only after approval.

## 1. Scope delivered

| Requirement (section 7 of the specification) | Delivered |
|---|---|
| `DatabaseBackupForm` | ✅ The **Database Backup** page (`Ctrl+5`) |
| Select a connected database | ✅ All databases of the connected server (except tempdb); the connected database is preselected. Shows recovery model, data/log size, and the last full, differential and log backups |
| Full, Differential or Transaction Log backup where supported | ✅ Each type is offered only when it works. Otherwise the page says why: SIMPLE recovery, no full backup as differential base, log chain not started, master, missing permission, database not online, Azure SQL. Options: copy-only, compression (editions that support it), checksum, verify |
| Select a backup destination | ✅ Folder **on the SQL Server computer**, prefilled with the instance's default backup folder or the last folder used on that server. **Default** restores the instance default; **Browse** is enabled only when SQL Server runs on this computer |
| Enter a backup file name | ✅ Generated as `<Database>_<yyyyMMdd_HHmmss>_<Full\|Diff\|Log>.bak/.trn`; editable. **New name** generates a fresh one |
| View existing backups | ✅ The server's backup history (msdb, every tool), merged with this tool's records (verification, purpose, failed attempts) |
| Start a backup | ✅ **Start Backup** and **Cancel** |
| View backup progress and logs | ✅ Live progress from SQL Server's `STATS` messages (progress bar and percent), plus a backup log with every server message and the verification result |
| Option: automatically create a backup before SQL execution | ✅ Checkbox on the Backup page, stored per user. The execution review shows **Back up the database before executing** (pre-ticked when chosen, always for production): a full, copy-only, verified backup. **No script runs if it fails** |
| Backup names from database name and timestamp | ✅ For example `RecruitmentDB_20261129_131500_PreExecution.bak` |
| Validate destination permissions and available storage | ✅ SQL Server itself checks that the folder exists and is visible to the service, that the file does not exist yet, and the free space of the volume, compared with the estimated backup size. Write permission is confirmed by the backup itself; an access-denied error names the folder, the computer and the service account |
| Distinguish the application computer's file system from the SQL Server service's | ✅ The banner and the checks say where SQL Server runs and which account writes the file. Paths follow the server's operating system (Windows or Linux). Every path is labelled "on the SQL Server computer" |
| Backup verification (section 12) | ✅ `WITH CHECKSUM` and `RESTORE VERIFYONLY` by default; the result is recorded and shown |

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/005_Phase6_BackupHistory.sql` | Schema v5: `dbo.BackupHistory` + 3 procedures |
| `src/…Common/Models/BackupModels.cs` | Backup type/purpose/status/verification, server and database facts, destination probe, msdb backup set, BACKUP command, history record |
| `src/…Data/BackupRestore/SqlBackupOperations.cs` | Server facts, databases, database state, destination checks (`xp_fileexist`, volume free space), msdb history, `BACKUP` with live `STATS` progress and cancellation, `RESTORE VERIFYONLY` |
| `src/…Data/Repositories/BackupHistoryRepository.cs` | Start / complete / list backups recorded by the tool |
| `src/…Data/Preferences/UserPreferencesStore.cs` | Per-user preferences (backup folder per server, backup before execution) in `preferences.json` |
| `src/…Business/Interfaces/IBackupService.cs`, `Services/BackupService.cs` | Target loading, type availability, destination assessment, backup and verification, history, existing backups, pre-execution backup |
| `src/…Business/Services/BackupPathRules.cs` | Folder rules for Windows and Linux servers, file names, path joining, generated names |
| `src/…Business/Services/BackupErrorAdvisor.cs` | Advice for access denied, missing folder, full disk, missing full backup, SIMPLE recovery, permissions |
| `src/…Business/Models/BackupModels.cs` | Request, type options, assessment, progress, result, backup list |
| `src/…UI/Forms/DatabaseBackupForm.cs` (+ `.Designer.cs`) | The Database Backup page |
| `tests/…/Business/BackupServiceTests.cs`, `BackupPathRulesTests.cs`, `Data/SqlBackupOperationsTests.cs`, `Fakes/BackupFakes.cs` | 52 new tests and test doubles |
| `docs/Phase-6-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Business/Services/ScriptExecutionService.cs`, `Models/ExecutionModels.cs` | Backup before execution: offered in the plan, run after the session starts and before the first script, linked to the session; scripts are skipped when it fails |
| `src/…UI/Forms/ExecutionReviewDialog.cs` (+ `.Designer.cs`) | "Back up the database before executing" checkbox and destination; button "Back up and execute N" |
| `src/…UI/Controls/SqlRtfRenderer.cs` | Rendering of destination checks |
| `database/ApplicationDatabase/004_Phase5_ExecutionHistory.sql` | `usp_ExecutionSession_Start` rolls back its own transaction on error (callers using TRY/CATCH are no longer left with a doomed transaction) |
| `tests/…/Business/ScriptExecutionServiceTests.cs` | Pre-execution backup tests |
| DI registrations, `ModuleCatalog.cs`, `IModuleFormFactory.cs`, `CompositionRoot.cs`, `*.csproj`, `AppConstants.cs`, `Directory.Build.props`, `Deploy-ApplicationDatabase.cmd` | Backup page and services, phase 6, schema version 5, version `1.0.0-phase6` |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 6 status, schema v5, backup permissions and folders |

## 3. NuGet packages

None added.

## 4. SQL (schema version 5)

Run `Deploy-ApplicationDatabase.cmd` again, or run `004_Phase5_ExecutionHistory.sql` (updated procedure)
and `005_Phase6_BackupHistory.sql` in SSMS. Both are idempotent.

| Object | Purpose |
|---|---|
| `dbo.BackupHistory` | One row per backup taken with the tool: server, database, type, copy-only, purpose (Manual / PreExecution), path on the SQL Server computer, compression, checksum, status, times, duration, sizes, backup set position, first/last LSN, verification status and message, error, the execution session it belongs to, user and machine. CHECK constraints on every enumerated value; a pre-execution backup must be full and copy-only |
| `usp_BackupHistory_Start` | Records a running backup; marks earlier running backups of the same user and machine as *Interrupted* |
| `usp_BackupHistory_Complete` | Records the outcome (once) |
| `usp_BackupHistory_List` | Latest backups of a server / database |

Errors 50500–50503. `DbToolApplication` gets EXECUTE on the three procedures.

The **target** servers need nothing installed. The tool runs `BACKUP` and `RESTORE VERIFYONLY`
with parameters only (database, path, name and description are variables), and reads
`sys.databases`, `sys.master_files`, `sys.database_recovery_status`, `msdb.dbo.backupset`,
`sys.dm_os_volume_stats` / `sys.dm_os_enumerate_fixed_drives` and `xp_fileexist`. Whatever the login
may not read is reported as unknown, never as an error.

## 5. How to use it

1. Connect to the server (**Database Connections**), then open **Database Backup**.
2. Choose the database and the backup type. Unavailable types are disabled, with the reason below them.
3. Check the folder (a folder on the SQL Server computer) and the file name. The check list below
   updates as you type: folder found, file name free, free space versus estimated size, the
   account that writes the file.
4. Click **Start Backup**. Progress and the server's messages appear in the backup log; verification
   follows. The result is shown in the status bar and the list of existing backups.
5. Optional: tick **Automatically create a backup before SQL execution**. Every execution review then
   offers a verified, full, copy-only backup before the first script. It is always pre-ticked for
   production databases.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| No overwriting | A file name that already exists on the server is refused; names carry a timestamp |
| Pre-execution backups | Copy-only, so they never break the differential base or the log chain of the regular backup schedule. If the backup fails or its verification fails, **no script runs** and the session is recorded as Failed |
| Verification | `WITH CHECKSUM` plus `RESTORE VERIFYONLY`. A failed verification is shown as such and the file must not be relied on |
| SQL injection | `BACKUP DATABASE @Database TO DISK = @Path WITH ... NAME = @Name, DESCRIPTION = @Description`: values are parameters; options are fixed keywords. Folders and file names are validated (no `..`, wildcards, quotes or other paths) |
| File system boundary | The application never writes the backup file and never browses the server's disks. Browse is offered only when SQL Server runs on this computer |
| Cancel | Cancels the `BACKUP` on the server (`SqlCommand.Cancel`). SQL Server removes the incomplete file |
| Closing | The application cannot be closed during a backup (cancel or wait first). An interrupted backup is marked *Interrupted* next time |
| Production | Starting a manual backup of the production database asks for confirmation, since it adds I/O load |
| Secrets | Logs, history and audit contain the server, database, path and results, never credentials |

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 379 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover:
- **Path rules:** Windows/UNC/Linux folder rules, file names, path joining, the specification's file name example.
- **Error advice and statements:** access denied, missing path, disk full, missing log chain, SIMPLE recovery, missing differential base, permissions; parameterised BACKUP statements; progress parsing; volume matching.
- **Preferences:** round trip and a corrupt file.
- **Type availability and destination checks:** availability rules, target loading, folder and file checks, free space, folder checks not permitted.
- **Backup:** success with verification, history and session state; no overwriting; failure with advice; failed verification; missing verify permission; verification off; cancellation; refused choices; history failures; pre-execution backups; the pre-execution preference; the merged backup list and missing sources.
- **Execution:** the review offer and production recommendation; backup before the first script, linked to the session; no script when the backup or its verification fails.

### 7.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| B1 | Deploy schema v5, start | Dashboard *App DB: Ready*, schema *Version 5* |
| B2 | **Database Backup** without a connection | "No database connection"; **Connect...** opens Database Connections |
| B3 | Connect, open the page | Banner: server, host computer, operating system, service account, default backup folder; databases listed; recovery model, sizes, last backups |
| B4 | New database in SIMPLE recovery | Only *Full* enabled; the reasons for differential and log are shown |
| B5 | Folder `D:\NoSuchFolder` | ✖ "does not exist on <server>"; Start disabled |
| B6 | Default folder, **Start Backup** | Progress 5 % … 100 %, then verification; "Backup completed … Verified"; the backup appears at the top of *Existing backups* with Verified = Yes; dashboard step 9 completed |
| B7 | Start again with the same file name | ✖ "already exists … never overwrite" |
| B8 | After a full backup in FULL recovery | Differential and Transaction log become available; take one of each (`_Diff.bak`, `_Log.trn`) |
| B9 | A folder where the service account has no write permission | Failed: "Access denied: the SQL Server service account (NT Service\MSSQLSERVER) has no write permission on …" |
| B10 | A large database, **Cancel** while it runs | "The backup was cancelled"; no usable file remains |
| B11 | Compression on Express edition | Compression checkbox disabled |
| B12 | Login with only `db_backupoperator` | Backup works; verification reported as "not verified" (needs CREATE DATABASE) |
| B13 | SQL Server on another computer | Banner says "another computer"; Browse disabled; paths are that computer's |
| B14 | Tick **Automatically create a backup before SQL execution**, run scripts | Review pre-ticks the backup with its destination; log shows backup 25/50/75/100 %, the file, "checksums are correct", then the scripts |
| B15 | Same with a folder without write permission (via a manual backup to that folder first) | Execution: all scripts *Skipped*, status FAILED, backup error in the log |
| B16 | Production connection, review | Backup option pre-ticked |
| B17 | `SELECT * FROM dbo.BackupHistory` and `dbo.ExecutionSession` (BackupStatus, BackupFile) | One row per backup; pre-execution rows linked to their session |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 379 tests: 377 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v5 deployed twice to SQL Server 2022 | ✅ Idempotent |
| Procedure tests (T-SQL) | ✅ Complete, completion once (50503), pre-execution must be full copy-only, unknown type, unknown session (FK), *Interrupted* marking, non-final status (50502), list |
| Integration harness: real SQL Server 2022 **on Linux**, least-privilege application login, 29 checks | ✅ All passed (below) |
| Progress and cancellation on a 1 GB database | ✅ Progress arrives during the backup (5 % at 0.25 s … 60 % at 0.7 s); cancel at 20 % stops the backup in 0.48 s and SQL Server removes the incomplete file |
| UI under Mono with the real forms and services (simulated SQL Server) | ✅ Backup page, live progress, log and list; review with the backup option; execution log with the backup; dashboard step 9: screenshots supplied |
| Regression: Phase 5 execution harness (22 checks) | ✅ All passed |

Integration checks:
- **Server facts:** the Linux host and default folder were detected. On Linux SQL Server, the service account is not visible.
- **Before the first full backup:** only full backups were offered, with reasons for the other types. Sizes were reported.
- **Destination checks:** a Windows path was refused for the Linux server, and SQL Server reported the missing folder. For a valid destination, the check items showed 55 GB free against the estimated size.
- **Full backup:** compressed 37 MB → 0.85 MB, verified, progress reported, file name pattern correct, session step 9 set, folder remembered. An existing file was refused.
- **Differential and log backups:** both possible after the full backup, both verified.
- **Access denied (OS error 5):** explained with the folder and the service account.
- **SIMPLE recovery:** log backups unavailable and refused before starting.
- **Backup list:** msdb and the tool's records merged; no backup left *Running*.
- **Execution with a pre-execution backup:** the backup ran before the scripts and is linked to the session (`Succeeded|<path>|PreExecution|1`). With a folder without write permission, no script ran, and the session was recorded as `Failed|Failed`.
- **Audit:** entries contain no secrets.

Findings fixed during verification:
1. **Progress arrived only at the end.** SqlClient holds informational messages until the command ends. The fix turns on `FireInfoMessageEventOnUserErrors` and collects errors from the messages.
2. **Cancelling did not stop the server.** Cancelling through the token did not stop a running `BACKUP`, but `SqlCommand.Cancel` does. The cancel now calls it directly.

Under Mono on Linux the application cannot open SQL connections (SqlClient's native network library
is Windows-only), so the screenshots use a simulated SQL Server. The backup engine itself was
verified against SQL Server 2022 above. **Please run B1–B17 on Windows, especially B9, B12 and B13
(permissions and a remote server).**

## 9. Validation checklist

- [ ] Schema v5 deployed; dashboard **App DB: Ready**
- [ ] Databases of the server listed with recovery model, sizes and last backups
- [ ] Full, Differential and Transaction log offered only when possible, with reasons otherwise
- [ ] The folder is clearly a folder on the SQL Server computer; host, OS and service account shown
- [ ] Missing folders, existing files and low free space are reported before the backup
- [ ] Generated names follow `<Database>_<yyyyMMdd_HHmmss>_<Type>.bak/.trn`
- [ ] Progress and log update during the backup; Cancel stops it
- [ ] Backups are verified (checksum + VERIFYONLY) and shown in *Existing backups*
- [ ] Access-denied and similar errors explain what to fix
- [ ] "Automatically create a backup before SQL execution" pre-ticks the backup in the review; a failed backup prevents all scripts
- [ ] `dbo.BackupHistory` records every backup; pre-execution backups are linked to their execution session

## 10. Notes

- **Retention / deleting old backups** is not part of the specification; the tool never deletes
  files on the server. Use the SQL Server maintenance plans or your backup policy.
- **Backups to URL (Azure Blob) and tape** are not offered; Azure SQL Database and Managed Instance
  are recognised and explained.
- **Free space** comes from SQL Server's volume information (needs VIEW SERVER STATE); for network
  shares it is unknown and the page says so.
- The **estimated size** is the used data space (or the used log space for log backups) before
  compression; compressed backups are usually much smaller.
- **Phase 7 (restore)** will use the backups listed here, including the backup file and position
  recorded in `dbo.BackupHistory`.
