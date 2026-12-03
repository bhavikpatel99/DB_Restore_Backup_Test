# Phase 7: Database restore

**Status:** delivered for review. Phase 8 starts only after approval.

## 1. Scope delivered

| Requirement (section 8 of the specification) | Delivered |
|---|---|
| `DatabaseRestoreForm` | ✅ The **Database Restore** page (`Ctrl+6`) |
| Browse and select a backup file | ✅ Path of the file **on the SQL Server computer**. **From backup list...** picks a backup from SQL Server's history (msdb) and this tool's records; **Browse...** is enabled only when SQL Server runs on this computer |
| Validate the backup file | ✅ **Read** runs `RESTORE HEADERONLY` (the file exists, SQL Server can read it, it is a backup). **Verify backup** runs `RESTORE VERIFYONLY` (`WITH CHECKSUM` when the backup has checksums) on the selected set |
| View backup metadata | ✅ Every backup set in the file (position, type, copy-only, database, finish time, size), plus the source server, SQL Server version, collation, recovery model, compatibility level, checksums, user, name and encryption. The database files come from `RESTORE FILELISTONLY` |
| Select the destination database | ✅ Select an existing database (replace it) or type a new name. **Test copy name** proposes `<Source>_Test` (for example `RecruitmentDB_Test`), or `_Test2`… when that name is taken. A full backup preselects this test copy |
| Restore the database | ✅ **Start Restore**, or **Replace Database** in red when an existing database is overwritten. Options: WITH RECOVERY / NORECOVERY, checksum, integrity check, disconnect other users, safety backup |
| View restore progress | ✅ Live progress from SQL Server's `STATS` messages (progress bar and percent), plus a restore log with every server message and the verification result |
| Verify the restored database | ✅ State, user access, recovery model, size, user tables and rows, **orphaned users**, and `DBCC CHECKDB WITH NO_INFOMSGS, ALL_ERRORMSGS`. The result shows as Verified / Not verified / FAILED |
| Restore to a separate test database (Production `RecruitmentDB` → Test `RecruitmentDB_Test`) | ✅ The default destination. Files are moved (`MOVE`) to the server's default data and log folders and named after the destination (`RecruitmentDB_Test.mdf`, `RecruitmentDB_Test_log.ldf`), so they never collide with the source database |
| Explicit confirmation before overwriting an existing database | ✅ Tick "I understand that the existing database X is replaced" **and** type the database name exactly. Then a final Yes/No question summarises the source, the destination, the safety backup and disconnected users. Confirmations reset after every restore and every change of destination |
| Prevent accidental production database restoration | ✅ A production destination is recognised by its name pattern (`prod`, `prd`, `live`, `production`), by the server or instance name, or as the database of a connection profile marked Production. Replacing it also needs "I am authorised to replace the PRODUCTION database X", and a **safety backup is always taken**. System databases and the tool's own application database are never restored |
| Backup verification / production protection / confirmation before destructive operations (section 12) | ✅ As above. Every check runs again when the restore starts |

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/006_Phase7_RestoreHistory.sql` | Schema v6: `dbo.RestoreHistory` + 3 procedures; `PreRestore` backup purpose |
| `src/…Common/Models/RestoreModels.cs` | Restore status, backup set header, backup file entry, server database file, RESTORE command, restored-database summary, history record |
| `src/…Data/BackupRestore/SqlRestoreOperations.cs` | Default data/log folders, `RESTORE HEADERONLY` / `FILELISTONLY`, files of all databases, file checks, session count, `RESTORE DATABASE/LOG` with live progress and cancellation, SINGLE_USER / MULTI_USER, summary of the restored database, `DBCC CHECKDB` |
| `src/…Data/Repositories/RestoreHistoryRepository.cs` | Start / complete / list restores recorded by the tool |
| `src/…Business/Interfaces/IRestoreService.cs`, `Services/RestoreService.cs` | Server loading, reading and verifying backups, assessment, confirmation rules, safety backup, restore, verification, history, audit |
| `src/…Business/Services/RestorePathRules.cs` | Database name rules, system databases, server path rules (Windows/Linux), proposed file paths, test-copy names, SQL Server versions |
| `src/…Business/Services/RestoreErrorAdvisor.cs` | Advice for 3101, 3159, 3154, 1834/1802/5170, 3169, 3201, 5120/5133, disk full, 4305/4326 (log chain), 3117, damaged backups, encryption certificates, permissions |
| `src/…Business/Models/RestoreModels.cs` | Server, source, file move, request, assessment, confirmation, progress, result, verification |
| `src/…UI/Forms/DatabaseRestoreForm.cs` (+ `.Designer.cs`) | The Database Restore page |
| `src/…UI/Forms/BackupPickerDialog.cs` (+ `.Designer.cs`) | **From backup list...**: known disk backups of a database |
| `tests/…/Business/RestoreServiceTests.cs`, `RestorePathRulesTests.cs`, `Data/SqlRestoreOperationsTests.cs`, `Fakes/RestoreFakes.cs` | 87 new tests and test doubles |
| `docs/Phase-7-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Business/Services/BackupService.cs`, `Interfaces/IBackupService.cs`, `BackupPathRules.cs`, `Common/Models/BackupModels.cs` | `BackupBeforeRestoreAsync`: the full, copy-only, verified safety backup (purpose `PreRestore`, `<Db>_<timestamp>_PreRestore.bak`) |
| `src/…Data/BackupRestore/SqlBackupOperations.cs` | Shared helpers made `internal` for the restore operations. Connections into a user database no longer use the connection pool, so they do not block a restore of that database (error 3101) |
| `src/…Business/Services/ScriptExecutionService.cs`, `Data/Repositories/ExecutionHistoryRepository.cs`, `Business/Models/SessionState.cs` | An execution session records `RestoreStatus` = Succeeded/Failed when its database was restored with the tool in this application session (scripts tested on a restored copy) |
| `database/ApplicationDatabase/004_Phase5_ExecutionHistory.sql` | `usp_ExecutionSession_Complete` accepts `@RestoreStatus` (optional, default NotApplicable) |
| `src/…UI/Forms/DatabaseBackupForm.cs` | A reload after a backup no longer replaces the result in the status bar |
| DI registrations, `ModuleCatalog.cs`, `IModuleFormFactory.cs`, `CompositionRoot.cs`, `*.csproj`, `AppConstants.cs`, `Directory.Build.props`, `Deploy-ApplicationDatabase.cmd` | Restore page and services, phase 7, schema version 6, version `1.0.0-phase7` |
| `tests/…/Fakes/BackupFakes.cs`, `ConnectionFakes.cs` | More databases on the fake server; settable application database name |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 7 status, schema v6, restore permissions |

## 3. NuGet packages

None added.

## 4. SQL (schema version 6)

Run `Deploy-ApplicationDatabase.cmd` again, or run `004_Phase5_ExecutionHistory.sql` (updated procedure)
and `006_Phase7_RestoreHistory.sql` in SSMS. Both are idempotent.

| Object | Purpose |
|---|---|
| `dbo.RestoreHistory` | One row per restore: server, backup file and set, backup type, source server/database and backup date, the tool's record of the source backup (FK), destination, replaced existing, production destination, WITH RECOVERY, the safety backup (FK + path), status, times, duration, verification status and message, error, the user who authorised a replacement, user and machine. CHECK constraints on every enumerated value, and **a replaced production database must have `AuthorizedBy`** |
| `usp_RestoreHistory_Start` | Records a running restore; marks earlier running restores of the same user and machine as *Interrupted*; refuses a production replacement without `AuthorizedBy` (50602) |
| `usp_RestoreHistory_Complete` | Records the outcome (once) |
| `usp_RestoreHistory_List` | Latest restores of a server / destination database |
| `CK_BackupHistory_Purpose` | Now also allows `PreRestore` |

Errors 50600–50604. `DbToolApplication` gets EXECUTE on the three procedures.

The **target** servers need nothing installed. The tool runs `RESTORE HEADERONLY`, `RESTORE FILELISTONLY`,
`RESTORE VERIFYONLY`, `RESTORE DATABASE/LOG` and `DBCC CHECKDB` with parameters only. Database name, path,
backup set position and every `MOVE` pair are variables. Disconnecting users uses
`ALTER DATABASE QUOTENAME(@Database) SET SINGLE_USER WITH ROLLBACK IMMEDIATE`, built on the server.
The tool reads `sys.databases`, `sys.master_files`, `sys.dm_exec_sessions`, `SERVERPROPERTY('InstanceDefaultDataPath'/'InstanceDefaultLogPath')`
and `xp_fileexist`. Whatever the login may not read is reported as unknown or as a warning.

## 5. How to use it

1. Connect to the server (**Database Connections**), then open **Database Restore**.
2. Enter the backup file's path on the SQL Server computer and press **Read** (or Enter), or use
   **From backup list...**. The backup sets appear; select one to see its details. **Verify backup**
   checks it with RESTORE VERIFYONLY.
3. For a full backup, the destination is preset to a test copy such as `RecruitmentDB_Test`. Select an
   existing database to replace it instead, or type another name. The file grid shows where SQL Server
   creates each file; double-click a path to change it.
4. Read the checks: they cover the backup set, version, destination, production, other sessions,
   safety backup, file locations and free space. Errors block the restore.
5. To **replace** a database, tick the confirmation and type its name. For a production database,
   also tick the authorisation. Then click **Replace Database** and answer the final question.
6. Progress and the server's messages appear in the restore log. Afterwards the restored database is
   checked (state, content, orphaned users, DBCC CHECKDB). The result appears in the status bar, a
   dialog and **Restore history**.
7. Restoring a chain: restore the full backup with **With RECOVERY** unticked, then each differential or
   log backup (the database is shown as RESTORING), and the last one with **With RECOVERY** ticked.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| Overwriting a database | Only a **full** restore over an existing database replaces it (`WITH REPLACE`). It needs the ticked confirmation and the exact typed name. The final question repeats what is overwritten. The service checks the confirmation again; the UI alone cannot bypass it |
| Production | Replacing a production database also needs the explicit authorisation. The safety backup cannot be turned off for it. History records who authorised it, and the database refuses a production replacement without that name (`CK_RestoreHistory_ProductionReplace`, error 50602) |
| Safety backup | Full, copy-only (the backup chain of the replaced database is not broken), with checksum, verified. **If it fails or its verification fails, nothing is restored.** It is linked to the restore in history |
| Never restored | `master`, `model`, `msdb`, `tempdb`, `distribution`, and the tool's own application database |
| Files | Paths are validated for the server's operating system. The tool refuses: files of other databases, existing files that do not belong to the database being replaced, two files on one path, missing folders. It warns when free space is too low |
| Versions | A backup from a newer SQL Server version is refused before the restore. Differential and log backups are only applied to a database in the RESTORING state |
| Other users | Never disconnected silently. Without the option, the restore fails with error 3101 and an explanation. With it, `SINGLE_USER WITH ROLLBACK IMMEDIATE` runs in the same batch as the restore. After a failure the database is set back to MULTI_USER |
| Re-check | Every check runs again when the restore starts, because the server may have changed since the page showed it |
| SQL injection | All values are parameters; `ALTER DATABASE` uses `QUOTENAME` on the server; database names with `[ ] ' "` are refused |
| Cancel | Cancels the `RESTORE` on the server (`SqlCommand.Cancel`). The page warns that a stopped restore leaves the database RESTORING; the result names the safety backup to restore it from |
| Closing | The application cannot be closed while a restore runs. An interrupted restore is marked *Interrupted* next time |
| Secrets | Logs, history and audit contain the server, database, paths and results, never credentials |

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 466 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover:
- **Reading and verifying:** backup sets, wrong path syntax, files without sets, verification with checksums, failed verification with advice.
- **New databases:** no confirmation, moved files named after the destination, unique test names, edited paths, restore command options, verification, history, session state, audit.
- **Refusals:** system databases, the application database, newer SQL Server versions, file/filegroup and damaged backup sets, missing positions, files of other databases, existing files, duplicate paths, missing folders, hidden server files (warning only).
- **Replacing:** confirmation and exact name, nothing happens without them (not even the safety backup), safety backup first and linked, no restore when the safety backup fails, safety backup optional for non-production, sessions and disconnect, 3101 advice and MULTI_USER reset, cancellation leaving RESTORING.
- **Production:** authorisation, forced safety backup, history; a new database with a production name; a profile marked Production protecting its own database only.
- **Chains and verification:** differential only on RESTORING databases, NORECOVERY without CHECKDB, CHECKDB errors, integrity check off, backups without checksums.
- **Statements and parsing:** parameterised RESTORE statements (no literal values), LOG/NORECOVERY, QUOTENAME for SINGLE_USER/MULTI_USER, header types, headers read by column name with missing columns, default folders.
- **Rules and advice:** database names, Windows/UNC/Linux file paths, proposed file names, test names, versions, folders, error advice.
- **Execution link:** `RestoreStatus` of an execution session.

### 7.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| R1 | Deploy schema v6, start | Dashboard *App DB: Ready*, schema *Version 6* |
| R2 | **Database Restore** without a connection | "No database connection"; **Connect...** opens Database Connections |
| R3 | Connect, open the page | Banner: server, host, operating system, default data folder, service account |
| R4 | Path `D:\NoSuchFile.bak`, **Read** | "The backup file cannot be read: … Operating system error 2" with advice |
| R5 | **From backup list...**, choose a full backup of `RecruitmentDB` | Path filled in; sets listed; details shown; destination `RecruitmentDB_Test` (or `_Test2`); files in the default data/log folders |
| R6 | **Verify backup** | "complete and readable and its checksums are correct" |
| R7 | **Start Restore** into the new test database | Progress 5 % … 100 %, then the summary and CHECKDB; "Restore of RecruitmentDB_Test completed … DBCC CHECKDB found no errors"; listed in **Restore history** |
| R8 | Select the existing `RecruitmentDB_Test` | Red "REPLACES the existing database"; button **Replace Database** disabled until confirmed and the exact name typed |
| R9 | Open a query window on `RecruitmentDB_Test` in SSMS, replace without "Disconnect other users" | Warning about the session; the restore fails with 3101 and explains the option; the database is unchanged |
| R10 | Same with "Disconnect other users" | The SSMS session is disconnected; the restore succeeds; a `_PreRestore.bak` safety backup exists in the backup folder |
| R11 | Destination `master` / the application database | ✖ refused |
| R12 | A database whose name contains `prod` (or the database of a profile marked Production) | "PRODUCTION"; safety backup ticked and locked; authorisation checkbox required |
| R13 | Untick **With RECOVERY**, restore a full backup; then restore a log backup of the same database with RECOVERY | First: database RESTORING, "Not verified"; second: ONLINE and verified |
| R14 | A backup of a newer SQL Server version | ✖ "cannot be restored on an older version" |
| R15 | Edit a file path to a file of another database | ✖ "used by the database …" |
| R16 | A large backup, **Cancel** while it runs | "was cancelled … left in the RESTORING state"; restoring again works |
| R17 | Run scripts against the restored test database | `dbo.ExecutionSession.RestoreStatus` = Succeeded |
| R18 | `SELECT * FROM dbo.RestoreHistory` | One row per restore with status, verification, safety backup and AuthorizedBy for replacements |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 466 tests: 464 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v6 deployed to SQL Server 2022, 006 deployed again | ✅ Idempotent |
| Procedure tests (T-SQL) | ✅ Complete; completion once (50604); production replacement without authorisation (50602); position 0 and unknown source backup refused; *Interrupted* marking; non-final status (50603); execution session RestoreStatus; list |
| Integration harness: real SQL Server 2022 **on Linux**, least-privilege application login, 46 checks | ✅ All passed (below) |
| Cancel on a 1 GB backup | ✅ Cancel at 20 % (0.93 s) stopped the restore 0.56 s later; the database was left RESTORING and explained; recorded as Cancelled; a new restore over it succeeded |
| UI under Mono with the real forms and services (simulated SQL Server) | ✅ Restore page, backup list, replace confirmation, final question, live progress, result, production protection: screenshots supplied |
| Regression: Phase 6 backup and execution harness | ✅ All passed |

Integration checks:
- **Server:** default data and log folders detected (`/var/opt/mssql/data`).
- **Reading a backup:** HEADERONLY returned the type, source server, version 16.0.4325, FULL recovery, checksums and collation. A missing file was explained, a Windows path was refused for the Linux server, and LSNs were read from a log backup. VERIFYONLY passed.
- **New test database:** files moved to `BackupTarget_Test.mdf` / `_log.ldf`. Live progress was reported (0 → 100 % in 21 steps). The database came ONLINE with 1 table and 1,000 rows, and CHECKDB was clean. The orphaned user `gone_user` was detected, while a user without login was not reported. History was linked to the tool's own backup record, and the session state was updated.
- **Refused:** `master`, the application database, a missing backup set, a file of another database, an existing file, a missing folder, two files on one path.
- **Replace:** refused without the confirmation and with a differently cased name, and the data was unchanged. With both, a copy-only, verified `_PreRestore.bak` safety backup was taken, linked in history (`1|CONTOSO\tester|PreRestore|1|…`), and contained the replaced data.
- **Sessions:** an open transaction in the database was reported. The restore then failed with 3101 and an explanation, and the database stayed ONLINE. With "Disconnect other users" it succeeded and the database was MULTI_USER again.
- **Production (`SalesProd`):** creating it was allowed. Replacing it needed authorisation and took the safety backup although it was unticked, and history recorded `1|CONTOSO\tester|safety`. A profile marked Production protected its own database and warned for the others.
- **Chain:** full WITH NORECOVERY (RESTORING, not verified), then differential, then log WITH RECOVERY, gave 1,750 rows and a clean CHECKDB. A differential on an online database and a log on a missing database were refused. Skipping a log backup failed with 4305 and the advice to restore in order; completing the chain in order then worked (1,760 rows).
- **Execution on the restored copy:** the session recorded `Success|Succeeded`.
- **History and audit:** no restore left *Running*; audit entries contain no secrets.

Findings fixed during verification:
1. **Default folders ended with a separator.** SERVERPROPERTY returns `/var/opt/mssql/data/`; the trailing separator is now removed.
2. **The tool counted its own connections as "other sessions".** Idle pooled connections of the application inside the database were counted. Pools are now cleared before counting and before a restore, and connections into user databases are no longer pooled.
3. **The safety backup was not recorded in history.** `PreRestore` was missing from the backup history constraint; schema 006 now adds it.
4. Under Mono a disabled flat button kept its hover colour after a modal dialog; the Start button now keeps its disabled colour.

Under Mono on Linux the application cannot open SQL connections (SqlClient's native network library
is Windows-only), so the screenshots use a simulated SQL Server. The restore engine itself was
verified against SQL Server 2022 above. **Please run R1–R18 on Windows, especially R9/R10 (sessions),
R12 (production) and a remote SQL Server (paths on another computer).**

## 9. Validation checklist

- [ ] Schema v6 deployed; dashboard **App DB: Ready**
- [ ] A backup file can be chosen (path, backup list, Browse on the same computer), read and verified
- [ ] Backup sets and metadata (source, version, recovery model, checksums, files) are shown
- [ ] A full backup defaults to a separate test database (`RecruitmentDB_Test`), with files named after it
- [ ] Replacing a database needs the ticked confirmation, the exact typed name and the final question
- [ ] Production databases also need authorisation and always get a verified safety backup
- [ ] System databases and the application database cannot be restored
- [ ] File conflicts, missing folders, newer versions and other sessions are reported before the restore
- [ ] Progress and log update during the restore; Cancel stops it and explains the RESTORING state
- [ ] The restored database is verified (state, content, orphaned users, CHECKDB)
- [ ] Differential and log backups can be applied (NORECOVERY chain)
- [ ] `dbo.RestoreHistory` records every restore, with the safety backup and who authorised a replacement

## 10. Notes

- **Orphaned users** (database users whose login does not exist on this server) are reported, not
  fixed. Mapping them (`ALTER USER … WITH LOGIN`) is a security decision for the DBA.
- **Point-in-time restore (`STOPAT`)**, **tail-log backups**, **restores from URL / Azure** and
  **file/filegroup/partial restores** are not part of the specification and are not offered. Error 3159
  (tail of the log not backed up) is explained instead of being overridden.
- **Encrypted backups / TDE:** the certificate must exist on the destination server; the tool says so.
- **Free space** for the new files comes from SQL Server's volume information (needs VIEW SERVER STATE);
  for network shares it is unknown.
- The restore page lists the tool's own restore history on the connected server; **Execution History
  and Reports (Phase 8+)** will build on `dbo.RestoreHistory` and `ExecutionSession.RestoreStatus`.
