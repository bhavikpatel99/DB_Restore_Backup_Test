# Phase 5: SQL script execution engine (Run Selected / Run All)

**Status:** delivered for review. Phase 6 (database backup) starts only after approval.

## 1. Scope delivered

| Requirement (section 6 of the specification) | Delivered |
|---|---|
| `SqlScriptExecutionForm` with a DataGridView | ✅ The **SQL Scripts** page (`Ctrl+4`) now has the execution dashboard |
| Columns Select, Script Name, File Path, Status, Execution Time, Rows Affected, Error | ✅ Plus **#** (execution order) and **Local copy** (the Phase 4 status of the file) |
| Status Pending, Running, Passed, Failed, Skipped | ✅ Colour-coded; a skipped script shows why (Stop on First Failure, cancelled, already executed, no statements) |
| Buttons Run Selected, Run All, Stop Execution, Clear Results, View Logs, Refresh Scripts | ✅ All six. View Logs shows the complete session log with Copy and Save as text |
| Asynchronous execution, responsive UI | ✅ Fully async ADO.NET. The UI stays usable, and you can switch pages while scripts run; the progress stays on the SQL Scripts page |
| Live progress with a ProgressBar and status labels | ✅ Progress per batch, "Script 3 of 6 · name · batch 2 of 4", live row updates, a live execution log (PRINT output, errors), and a status badge |
| SQL Server batch separators such as `GO` | ✅ Split with the SQL Server lexer (ScriptDom): `GO` counts only on its own line, never inside strings, comments or identifiers. `GO n` repeats the batch n times |
| Configurable execution order | ✅ Natural order by default. **Move up / Move down** set a custom order, which is saved with the local scripts. **Reset order** restores the natural order |
| Stop on First Failure / Continue on Failure | ✅ Option on the page, recorded with each run |
| Deterministic sequence | ✅ The order shown in **#** is the order of execution; every run records it |
| Never execute downloaded scripts automatically; explicit user action | ✅ Every run goes through a **review dialog** (target, scripts, batches, warnings) and needs **Execute** |
| Confirmation before destructive SQL operations | ✅ Destructive statements are listed with their line (DROP TABLE/DATABASE/SCHEMA, TRUNCATE, DELETE/UPDATE without WHERE, DROP COLUMN, ALTER DATABASE, RESTORE, SHUTDOWN, KILL). Execute stays disabled until the warnings are acknowledged |
| SQL script validation | ✅ Syntax check with the grammar of the target server's version, unclosed comments or strings, SQLCMD commands (`:setvar`, `:r`), invalid text after `GO`, `USE` statements |
| Production database protection | ✅ The database name must be typed to run against a production connection (Phase 2 detection). The missing-backup warning needs acknowledgement there |
| Prevention of accidental duplicate execution | ✅ One run at a time in the application. An exclusive lock per target database blocks other users and computers. A reviewed plan runs only once. Scripts whose exact content already ran successfully on that database are detected by SHA-256 and skipped unless you choose to run them again |
| Execution records (specification section 10) | ✅ Saved now: session (ID, server, database, repository, branch, commit, start/end, duration, totals, status) and per script (name, path, start/end, duration, status, error number/message/line, batch number, rows affected). The report screens and exports are Phase 9 |
| Automatic backup before execution | ➡️ Phase 6. The review warns when no backup was taken in the session |

Also delivered:
- an optional **transaction per script** (rolled back completely if the script fails);
- **detection of transactions left open** by a script (they are rolled back and the script fails);
- a configurable **command timeout**;
- protection against **closing the application** during a run.

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/004_Phase5_ExecutionHistory.sql` | Schema v4: `ExecutionSession`, `ScriptExecution`, `ExecutionLogEntry`, table types, 6 procedures |
| `src/…Common/Models/ExecutionModels.cs` | Run mode, failure policy, transaction mode, log level, script analysis (batches, issues), batch outcome, history records |
| `src/…Data/SqlServer/SqlScriptAnalyzer.cs` | `GO` splitting with the ScriptDom lexer; validation and destructive-statement detection with the ScriptDom parser |
| `src/…Data/SqlServer/SqlScriptExecutor.cs` | Batch execution on non-pooled connections: result sets drained, rows affected, PRINT/info messages, errors with line numbers, timeout, cancellation (`SqlCommand.Cancel`), transaction control, `sp_getapplock` |
| `src/…Data/Repositories/ExecutionHistoryRepository.cs` | Start / save script / append log (table-valued parameter) / complete / get session / find previous executions |
| `src/…Business/Interfaces/IScriptExecutionService.cs`, `Services/ScriptExecutionService.cs` | The engine: prepare (read, hash, split, validate, warnings) and execute (order, failure policy, transactions, cancel, progress, history, audit, session state) |
| `src/…Business/Models/ExecutionModels.cs` | Request, plan, warnings, confirmation, progress, script and session results |
| `src/…UI/Forms/ExecutionReviewDialog.cs` (+ `.Designer.cs`) | Review and confirmation before every run |
| `src/…UI/Forms/ExecutionLogDialog.cs` (+ `.Designer.cs`) | View Logs: full log, Copy, Save as text, open the application log |
| `src/…UI/Navigation/IApplicationCloseGuard.cs` | Lets a page veto closing the application (running execution) |
| `tests/…/Data/SqlScriptAnalyzerTests.cs`, `Business/ScriptExecutionServiceTests.cs`, `Fakes/ExecutionFakes.cs` | 54 new tests and test doubles |
| `docs/Phase-5-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…UI/Forms/SqlScriptExecutionForm.cs` (+ `.Designer.cs`) | New layout: repository banner, run card (actions, target, options), resizable split with the execution grid above the details/preview and the live execution log |
| `src/…UI/Controls/SqlRtfRenderer.cs` | Coloured execution log and review warnings |
| `src/…UI/Forms/MainForm.cs` | Asks every open page before closing (execution running) |
| `src/…Business/Services/ScriptWorkspaceService.cs`, `Interfaces/IScriptWorkspaceService.cs`, `Models/ScriptModels.cs`, `src/…Common/Models/ScriptManifest.cs` | Custom execution order saved in the manifest (`ExecutionOrder`) and kept across downloads |
| `src/…Common/Models/StatusEnums.cs` | `Running` and `Interrupted` overall statuses (history) |
| `src/…Common/Constants/AppConstants.cs` | Expected application database schema: version 4 |
| `src/…Data/SqlServer/SqlErrorNumbers.cs` | Timeout number |
| DI registrations, `ModuleCatalog.cs`, `*.csproj`, `Directory.Build.props`, `Directory.Packages.props` | New services, phase 5, ScriptDom package, version `1.0.0-phase5` |
| `database/ApplicationDatabase/Deploy-ApplicationDatabase.cmd` | Runs `004_Phase5_ExecutionHistory.sql` |
| `tests/…/Business/ScriptWorkspaceServiceTests.cs` | Execution order tests |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 5 status, schema v4, packages, permissions for executing scripts |

## 3. NuGet packages

| Package | Version | Project | Purpose |
|---|---|---|---|
| Microsoft.SqlServer.TransactSql.ScriptDom | 180.140.0 | Data | Microsoft's T-SQL parser (MIT licence, .NET Framework 4.7.2+, no dependencies) |

Added to `Directory.Packages.props`; Visual Studio restores it automatically.

## 4. SQL (schema version 4)

Run `Deploy-ApplicationDatabase.cmd` again, or run `004_Phase5_ExecutionHistory.sql` in SSMS. It is
idempotent and requires version 3. The application expects version 4. With version 3 the dashboard
reports *Outdated schema*, and the review warns that the execution history is unavailable: the run
is possible only after acknowledging that, and its results go to the application log only.

| Object | Purpose |
|---|---|
| `dbo.ExecutionSession` | One row per run: target (server as reported by `@@SERVERNAME`, data source, database), production flag, repository, branch, commit, folder, mode, failure policy, transaction mode, timeout, totals, backup/restore status, overall status, user, machine, version, start, end, duration. CHECK constraints on every enumerated value and on the counts |
| `dbo.ScriptExecution` | One row per script in execution order: path, SHA-256, Git blob SHA, local state, status, times, batches, rows affected, error number/severity/state/line/batch/procedure/message, transaction outcome, skip reason |
| `dbo.ExecutionLogEntry` | The session log (information, warnings, errors, server output) |
| `dbo.ExecutionLogEntryList`, `dbo.Sha256List` | Table types for set-based calls |
| `usp_ExecutionSession_Start` | Records a run as *Running*; marks earlier *Running* sessions of the same user and machine as *Interrupted* (application closed during a run) |
| `usp_ScriptExecution_Save` | Inserts or updates one script result (only while the session is running) |
| `usp_ExecutionLog_Append` | Appends log entries (table-valued parameter) |
| `usp_ExecutionSession_Complete` | Records the final status and totals (once) |
| `usp_ExecutionSession_Get` | Session, scripts and log (used by Phase 9 reports) |
| `usp_ScriptExecution_FindPrevious` | Latest successful run of each script hash on a server and database (duplicate detection) |

Errors 50400–50405. The `DbToolApplication` role gets EXECUTE on the procedures and types only.

## 5. How to use it

1. Connect to the target database (**Database Connections**), select the repository (**Repository
   Management**), and download the scripts (**SQL Scripts**).
2. Optionally set the order (**Move up / Move down**), the failure policy, transactions per script
   and the command timeout.
3. Tick the scripts and click **Run Selected**, or click **Run All**.
4. Check the **review**: target, scripts and batches, warnings. Tick *I have reviewed the warnings*
   when asked; for production, type the database name. Click **Execute N script(s)**.
5. Follow the progress in the grid, the progress bar and the execution log. **Stop Execution**
   cancels the running batch and skips the rest.
6. The badge shows the result (SUCCESS, PARTIAL SUCCESS, FAILED, CANCELLED). Click a script to see
   its last run; **View Logs** shows the complete log. The dashboard's *Last execution* card and
   workflow step 10 are updated.

How a run behaves:

| Situation | Behaviour |
|---|---|
| A batch fails | The script stops at that batch (as `sqlcmd -b`). The error shows the script line (`Msg 208. Line 5: ...`) |
| Stop on First Failure | Remaining scripts are *Skipped* |
| Continue on Failure | The next script runs |
| Transaction per script | All batches of a script run in one transaction: committed on success, rolled back on failure or cancel |
| No transaction (default) | Each batch commits on its own, as in SSMS. Batches before a failure stay applied; the log says so |
| Script leaves a transaction open | Rolled back; the script fails with *left N transaction(s) open* |
| Script runs `USE other_db` | Warned in the review; logged when the script ends elsewhere. The next script starts in the target database again |
| Stop Execution | The server cancels the running batch. With a transaction per script it is rolled back. Remaining scripts are skipped; status CANCELLED |
| Command timeout | The batch fails with *Timeout after N s*; the policy applies |
| Same content already ran here | Skipped by default with *Already executed successfully on … by …*; untick the option in the review to run it again |
| Another run on the same database | Refused before anything runs: *Another script execution is running against …* |
| Application database not configured | Allowed with a notice; results go to the application log only |
| Application database configured but unavailable | Warned in the review. If the run cannot be recorded when it starts, nothing is executed |

Overall status: **SUCCESS** (nothing failed and at least one script passed), **PARTIAL SUCCESS**
(some passed, some failed), **FAILED** (none passed), **CANCELLED**, **NO SCRIPTS** (everything skipped).

## 6. Security notes

| Topic | Measure |
|---|---|
| Explicit action | No code path runs SQL without the review dialog and Execute. The service refuses a plan whose warnings were not acknowledged, whose production name was not typed, whose connection changed after the review, or which already ran |
| What runs is what was reviewed | The review reads each file once, hashes it (SHA-256) and executes that exact text. Later edits of the file do not change the run |
| Production | Typed database name; the Execute button turns red |
| Duplicates | Application-wide single run, `sp_getapplock` per target database (other users and machines), one run per review, SHA-256 history check |
| Secrets | Connection strings and passwords never appear in the log, the audit trail or the history. Only server and database names are recorded |
| Isolation | Non-pooled connection per script: no leaking `SET` options, temporary tables or open transactions between scripts |
| History integrity | Status values constrained by CHECK constraints; a session completes once; the audit log records start and end of every run |
| Closing | The application cannot be closed while scripts run (Stop Execution first). If it is terminated, the session is marked *Interrupted* at the next run |

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 324 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover:
- **GO splitting:** comments, strings, identifiers, mid-line `GO`, `GO n`, trailing comments, invalid separators, comment-only batches, empty scripts.
- **Validation:** SQLCMD commands, syntax error lines, 16 destructive/non-destructive cases, USE, parser per server version, non-pooled connections.
- **Prepare:** prerequisites, order and hashes, warnings, production confirmation, refused confirmations, plan reuse, missing or failing history.
- **Execute:** batch order and `GO n`, one connection per script, rows affected, PRINT capture, history and session state, both failure policies, overall statuses, error line mapping.
- **Transactions and safeguards:** transaction per script, open transactions, duplicate skipping, lock refusal, unrecordable sessions, history failures during a run, cancellation, output cap, empty scripts, reviewed content, no secrets.
- **Execution order:** persistence and reset.

### 7.2 Manual tests (Windows)

Prepare a test database, for example `RecruitmentDB_Test`, and a script folder with a few scripts.

| # | Action | Expected result |
|---|---|---|
| E1 | Deploy schema v4, start the app | Dashboard *App DB: Ready*, schema *Version 4* |
| E2 | SQL Scripts without a connection, click **Run All** | Offer to open Database Connections; nothing runs |
| E3 | Connect, download, click **Run All** | Review: target, scripts in order, batches, warnings (no backup, no transaction) |
| E4 | **Cancel** in the review | "Nothing was executed" |
| E5 | **Run All** → **Execute** | Rows turn Running → Passed; times and rows affected; progress bar; live log with PRINT output; badge SUCCESS; dashboard step 10 completed |
| E6 | Script with `GO 3` after an INSERT | Three rows inserted; *Rows affected* 3 |
| E7 | Script with an error on line 7 (second batch) | Failed, `Msg 208. Line 7: …`; with Stop on First Failure the rest is Skipped; badge PARTIAL SUCCESS |
| E8 | Same with **Continue on failure** | Later scripts still run |
| E9 | **Transaction per script**, script = INSERT; GO; RAISERROR('x',16,1) | Failed; the INSERT is rolled back (row absent) |
| E10 | Script `BEGIN TRAN; INSERT …` without COMMIT | Failed "left 1 transaction(s) open"; row absent |
| E11 | Script with `WAITFOR DELAY '00:01:00'`, click **Stop Execution** | Stops within seconds; CANCELLED; remaining scripts Skipped |
| E12 | Command timeout 5 s with `WAITFOR DELAY '00:00:10'` | Failed "Timeout after 5 s" |
| E13 | Script `DELETE FROM dbo.X;` | Review lists the line; Execute disabled until acknowledged |
| E14 | Script with a syntax error / `:setvar` | Listed as validation errors in the review |
| E15 | Run All again without changes | Review: "N script(s) already ran successfully"; they are skipped (untick to run again) |
| E16 | Start a run on PC 1, then on PC 2 against the same database | PC 2: "Another script execution is running …" |
| E17 | Production profile (or name containing *prod*) | Review in red; Execute enabled only after typing the database name |
| E18 | **Move up / Move down**, restart the app | Order kept; **Reset order** restores the natural order |
| E19 | Close the app during a run | Refused with a message; after Stop the app closes normally |
| E20 | **View Logs**, **Save as text…** | Complete log; saved UTF-8 text file |
| E21 | `SELECT * FROM dbo.ExecutionSession ORDER BY StartedUtc DESC` and `dbo.ScriptExecution` | One row per run and per script with status, error, line, batch, rows, SHA-256; no passwords anywhere |
| E22 | Change the edited file after the review but before Execute | The reviewed content runs (check the log's SHA-256) |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 324 tests: 322 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v4 deployed twice to SQL Server 2022 | ✅ Idempotent |
| Procedure tests (T-SQL) | ✅ Upsert, log append, completion once (50403), save after completion (50403), previous runs per database, Interrupted marking, duplicate id (50402), count CHECK, non-final status (50405), Get |
| Integration harness: real SQL Server 2022, least-privilege application login, 21 checks | ✅ All passed (below) |
| UI under Mono with the real forms, services and DI | ✅ Download, select, review, live run, results, log viewer, Stop Execution, dashboard: screenshots supplied |
| Application start under Mono | ✅ DI validates, SQL Scripts page opens |

Integration checks (scripts executed for real against SQL Server 2022):
- **Prepare:** batches split at `GO`, `GO 2` repeat count.
- **Run All with Stop on First Failure:** PARTIAL SUCCESS, 6 rows from `GO 2`, error 208 at script line 5 in batch 2, PRINT output in the log, skip reason, 26 progress events.
- **History:** saved through the `DbToolApplication` role, including the table-valued parameters.
- **Re-runs:** the same review refused a second time; after fixing the failing script, the two earlier successful scripts were detected and skipped, giving SUCCESS.
- **Transactions:** transaction per script rolled back an INSERT followed by RAISERROR; a `BEGIN TRANSACTION` without COMMIT was rolled back in both transaction modes.
- **Concurrency:** a second session holding the application lock blocked the run.
- **Cancel, timeout, production:** cancelling a 20 s `WAITFOR` after 2 s stopped it within 2 s and skipped the rest; a 1 s timeout was reported; production needed the typed name.
- **Clean-up:** no secrets in the audit entries, no session left *Running*.

Under Mono on Linux, Microsoft.Data.SqlClient cannot open connections because its native network
library is Windows-only. So the UI screenshots use the real application with a simulated SQL
Server; the engine itself was verified against SQL Server 2022 by the harness above. **Please run
E1–E22 on Windows.**

## 9. Validation checklist

- [ ] Schema v4 deployed; dashboard **App DB: Ready**
- [ ] The grid shows Select, Script Name, File Path, Status, Execution Time, Rows Affected and Error
- [ ] Run Selected and Run All always show the review; nothing runs without Execute
- [ ] `GO` and `GO n` split and repeat batches correctly; errors show the script line
- [ ] Stop on First Failure and Continue on Failure behave as described
- [ ] Stop Execution cancels the running batch and skips the rest
- [ ] Progress bar, live status and execution log update during the run; the UI stays responsive
- [ ] The execution order can be changed and is kept
- [ ] Destructive statements, validation errors, local changes and earlier runs are warned about
- [ ] Production requires typing the database name
- [ ] A second run on the same database is refused; identical scripts are not re-run by accident
- [ ] Sessions, script results and logs are saved; no secrets in logs, audit or history
- [ ] Clear Results, View Logs and Refresh Scripts work

## 10. Notes

- **Statements that cannot run in a transaction** (CREATE/ALTER DATABASE, BACKUP, RESTORE, some
  full-text statements) fail with *Transaction per script*. Use the default mode for such scripts.
- **Dynamic SQL** (`EXEC('DROP TABLE …')`) cannot be analysed before execution; the review shows
  only statements written in the script.
- **Duplicate detection** compares the script content with successful runs on the same server and
  database name. After a restore or a re-creation of the database, earlier runs may still be listed;
  untick the skip option in the review to run the scripts again.
- **Result sets** returned by scripts are read and discarded (the number of rows is logged). Phase 8
  (testing) compares expected and actual results.
- **Pre-execution backup** (`<Db>_<timestamp>_PreExecution.bak`) is added to the review in Phase 6.
- **Execution history and report exports** (PDF, Excel, CSV, TXT) use the saved records in Phase 9.
