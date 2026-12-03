# Phase 8: SQL script testing

**Status:** delivered for review. Phase 9 (execution logs, history and report exports) starts only after approval.

## 1. Scope delivered

| Requirement (section 9 of the specification) | Delivered |
|---|---|
| `SqlScriptTestingForm` | ✅ The **Script Testing** page (`Ctrl+7`) |
| Select a test database | ✅ Every database of the connected server except system databases and the tool's own application database. A copy restored with the tool is proposed first (in this session, else the most recent one), then a non-production database. The page shows whether the database was restored with the tool, is production, or is the connected database |
| Select individual SQL test scripts | ✅ The **Test scripts** tab lists the downloaded scripts (test scripts by default: a `test`/`tests`/`testing` folder, "test" as a word of the file name, or `-- @test` / `-- @expect` lines), with their number of tests. **Add files...** adds local `.sql` files |
| Run all test scripts | ✅ **Run All** runs every test script, all database checks and the ticked procedure tests. **Run Selected** runs only what is ticked |
| Execute tests against a restored database | ✅ The restored copy is the default target. Each run records the restore that produced the database (`TestRun.RestoreHistoryId`) |
| Verify database objects | ✅ The **Database objects** tab has three read-only checks. (1) Every table, view, procedure, function, trigger, index, schema, type, sequence and synonym created by the downloaded scripts exists with the right kind; objects dropped by a later script are not expected. (2) Every procedure, view, function and trigger still compiles against the current schema, for example after a dropped column. (3) References to tables, views or procedures that do not exist |
| Test stored procedures | ✅ The **Stored procedures** tab lists the procedures with their parameters, types, OUTPUT and default values (defaults are read from the definition). Arguments are typed as `@Id = 5, @Name = N'Ann'`, with optional expected rows, RETURN value or error number. Every call runs in a transaction that is rolled back |
| Validate expected and actual results | ✅ Test scripts state their expectations in comments, `-- @expect rows = 3`, `value = 'Alex'`, `error 2627`, `affected = 1`, `columns = Id, Name`, `resultsets = 2`, `message contains 'ok'`; every batch must also complete without an error. Each result shows **Expected** and **Actual** |
| View detailed pass/fail results | ✅ The **Results** grid shows status, kind, test, expected, actual and time, updated live, with a filter for failures. The details pane shows every assertion with its line, the error with its script line, PRINT output and the first rows of the last result set. Earlier runs can be reopened from **Run** |
| Separate testing environment | ✅ Test scripts and procedure tests run in a transaction that is **rolled back**: the test database is not changed. Keeping changes is a separate choice with its own confirmation. A test run takes the same exclusive database lock as script execution, so tests and executions never overlap |
| Do not execute destructive test scripts against production databases | ✅ On a production database (name pattern, server/instance pattern, or a profile marked Production), test scripts with destructive statements (DROP, TRUNCATE, DELETE/UPDATE without WHERE, ALTER DATABASE...) and all procedure tests are skipped with the reason, and changes are always rolled back. The rule is enforced again in the database (`CK_TestRun_ProductionRollBack`) |

## 2. Writing test scripts

```sql
-- Batches before the first @test are setup: they run first, and every test fails if one of them fails.
INSERT INTO dbo.Vacancy (Title, IsOpen) VALUES (N'Closed role', 0);
GO
-- @test Open vacancies are listed
-- @expect rows = 3
-- @expect columns = VacancyId, Title
EXEC dbo.usp_GetOpenVacancies;
GO
-- @test Duplicate e-mail addresses are rejected
-- @expect error 2601
INSERT INTO dbo.Candidate (FullName, Email) VALUES (N'Duplicate', N'alex@example.com');
GO
-- @test A test fails with THROW or RAISERROR
IF NOT EXISTS (SELECT 1 FROM dbo.Vacancy) THROW 50001, N'No vacancies', 1;
```

| Annotation | Meaning |
|---|---|
| `-- @test name` | Starts a test; the batches up to the next `@test` belong to it |
| `-- @expect no error` | The batch completes without an error (the default for every batch) |
| `-- @expect error` / `error 2627` | The batch must fail (with that error number) |
| `-- @expect rows <op> n` | Rows of the last result set |
| `-- @expect value <op> 10` / `'text'` / `NULL` | First column of the first row of the last result set (numbers compared as numbers, text exactly) |
| `-- @expect affected <op> n` | Rows changed by INSERT/UPDATE/DELETE/MERGE |
| `-- @expect resultsets <op> n` | Number of result sets |
| `-- @expect columns = a, b` | Column names of the last result set |
| `-- @expect message contains 'text'` | A PRINT/informational message contains the text |

`<op>` is one of `= != <> < <= > >=`. The annotations are comments, so the scripts still run unchanged in SSMS
and sqlcmd. Scripts without annotations are one test each: they must complete without errors.

## 3. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/007_Phase8_TestRuns.sql` | Schema v7: `dbo.TestRun`, `dbo.TestCaseResult`, type `dbo.TestCaseResultList`, 5 procedures |
| `src/…Common/Models/TestingModels.cs` | Test category/status/isolation, object types, result-set samples, created objects, object/module/reference checks, procedures and parameters, procedure calls, history records |
| `src/…Data/SqlServer/SqlResultCapture.cs` | Reads all result sets, keeping column names, row counts and the first rows (SQL Server style values) |
| `src/…Data/SqlServer/SqlObjectInspector.cs` | Object existence, module compilation, unresolved references, procedures with parameters and defaults, procedure calls in a rolled-back transaction |
| `src/…Data/Repositories/TestRunRepository.cs` | Start, save results (table-valued parameter), complete, list, get |
| `src/…Business/Services/TestScriptParser.cs` | Test-script recognition, `@test`/`@expect` parsing, procedure arguments, expected-versus-actual evaluation |
| `src/…Business/Services/TestingService.cs`, `Interfaces/ITestingService.cs` | Target loading, scripts, procedures, plan with the safety rules, run with isolation, lock, progress, history and audit |
| `src/…Business/Services/ProductionDetectorExtensions.cs` | "Is this database production?" shared by restores and tests |
| `src/…Business/Models/TestingModels.cs` | Target, script items, expectations, test definitions, request, plan, confirmation, outcomes, progress, result |
| `src/…UI/Forms/SqlScriptTestingForm.cs` (+ `.Designer.cs`) | The Script Testing page |
| `tests/…/Business/TestingServiceTests.cs`, `TestScriptParserTests.cs`, `Data/SqlObjectInspectorTests.cs`, `Fakes/TestingFakes.cs` | 91 new tests and test doubles |
| `docs/Phase-8-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Data/SqlServer/SqlScriptExecutor.cs`, `Common/Models/ExecutionModels.cs` | Batches return samples of their result sets (used to compare expected and actual results) |
| `src/…Data/SqlServer/SqlScriptAnalyzer.cs` | Reports the objects each script creates or drops (ScriptDom), in order |
| `src/…Business/Services/RestoreService.cs` | Uses the shared production rule |
| DI registrations, `ModuleCatalog.cs`, `IModuleFormFactory.cs`, `CompositionRoot.cs`, `*.csproj`, `AppConstants.cs`, `Directory.Build.props`, `Deploy-ApplicationDatabase.cmd` | Testing page and services, phase 8, schema version 7, version `1.0.0-phase8` |
| `tests/…/Fakes` | Shared fakes reused |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 8 status, schema v7, testing permissions |

## 4. NuGet packages

None added.

## 5. SQL (schema version 7)

Run `Deploy-ApplicationDatabase.cmd` again, or run `007_Phase8_TestRuns.sql` in SSMS. It is idempotent.

| Object | Purpose |
|---|---|
| `dbo.TestRun` | One row per run: server, database, production flag, isolation (RollBack/Commit), mode, repository/branch/commit, the restore that produced the test database (FK), totals, status, message, user, machine, version, times. **A production run must roll back** (CHECK) |
| `dbo.TestCaseResult` | One row per test: sequence, category (Script/Object/Module/Reference/Procedure), name, object, script path and SHA-256, status, expected, actual, start, duration, error number/line/message, details |
| `usp_TestRun_Start` | Records a running test run; marks earlier running runs of the same user and machine *Interrupted*; refuses a production run that keeps changes (50702) |
| `usp_TestRun_SaveResults` | Stores results while the run is running (50703 afterwards); saving again replaces by sequence |
| `usp_TestRun_Complete` | Final status once (50704/50705); totals are counted from the stored results |
| `usp_TestRun_List`, `usp_TestRun_Get` | Latest runs; one run with its results |

Errors 50700–50705. `DbToolApplication` gets EXECUTE on the procedures and the table type.

The **target** servers need nothing installed. Checks read `sys.objects`, `sys.indexes`, `sys.schemas`, `sys.types`,
`sys.triggers`, `sys.sql_modules`, `sys.procedures`, `sys.parameters`, `sys.dm_sql_referenced_entities` and
`sys.sql_expression_dependencies` with parameters only. Procedures are called as RPCs with named parameters;
argument values are never placed in SQL text.

## 6. How to use it

1. Restore a test copy (Database Restore), download the scripts (SQL Scripts), then open **Script Testing**.
2. Check the test database: the restored copy is proposed. Keep **Roll back all changes** selected.
3. **Test scripts**: tick scripts, or use Run All. **Database objects**: choose the checks. **Stored procedures**:
   tick procedures, type arguments and the expected rows / RETURN value / error.
4. Click **Run Selected** or **Run All** and confirm. The confirmation lists what runs, what is skipped and why,
   destructive statements, and whether changes are kept.
5. Watch the results arrive. Untick **Show passed** to see only problems, and select a result to see its
   assertions, error, output and result rows. Earlier runs are available under **Run**.

## 7. Security and safety notes

| Topic | Measure |
|---|---|
| Explicit action | Nothing runs on page load; every run is a click plus a confirmation that lists what will run |
| Separate test environment | Rolled-back transactions by default; the restored copy is the default target; keeping changes needs a second confirmation and is impossible for production (UI, service and database CHECK) |
| Production | Destructive test scripts and procedure tests are skipped; only read-only checks and non-destructive scripts (rolled back) run |
| Database context | Test scripts that contain `USE` are never run: they could leave the chosen test database |
| Never tested | System databases and the application database |
| Transactions ended by a test | A script or procedure that commits or rolls back the test transaction itself is reported as a **warning** ("changes may have been kept"); errors that doom the transaction restart it for the next test |
| Overlap | The execution lock of the database is taken for the run; a plan runs only once |
| SQL injection | Metadata queries use parameters and `QUOTENAME`; procedure arguments are parsed (numbers, quoted text, NULL) and sent as parameters, so `@A = 1; DROP TABLE x` is rejected |
| Secrets | Logs, history and audit contain names, paths and results, never credentials |

## 8. Testing instructions

### 8.1 Unit tests
Test Explorer → Run All. **Expected:** 557 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover:
- **Annotations:** test-script recognition, setup and cases, problems with lines, every expectation form, invalid expectations, procedure arguments (quotes, commas inside text, NULL, numbers) and their errors.
- **Evaluation:** rows, values (numbers, text, NULL), affected rows, result sets, columns, messages, expected and unexpected errors, the error's script line, informational messages that are not errors.
- **Objects and metadata:** created/dropped objects of every kind in order (temporary and other-database objects ignored), parameter defaults from definitions, required parameters, object kinds, type names, output parameter types, value formatting, read-only metadata queries.
- **Service:** proposed database, refused databases, test-script listing, local files, production rules, `USE`, invalid scripts, expected objects, procedure plans, expected/actual results with rollback and lock, failing setup, commits inside a test, keeping changes, single use of a plan, lock held by an execution, database choice, database checks, check failures, procedure results, cancellation, history and audit, history failures.

### 8.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| T1 | Deploy schema v7, start | Dashboard *App DB: Ready*, schema *Version 7* |
| T2 | Restore `RecruitmentDB` as `RecruitmentDB_Test`, download scripts, open **Script Testing** | `RecruitmentDB_Test` proposed, "Restored with the tool..."; test scripts listed |
| T3 | Add a test script with `@test`/`@expect` lines (see section 2), **Run Selected** | Confirmation; each test with Expected/Actual; failing expectations in red with the line |
| T4 | Afterwards, query the test database | Data unchanged (rolled back) |
| T5 | A test script with `DELETE FROM dbo.X;` against a database named `...Prod...` | Skipped: "Destructive statements are never run against a production database" |
| T6 | A test script with `USE master` | Skipped |
| T7 | **Database objects**: drop a column used by a procedure in the test copy, run | "Compiles: dbo.usp_X — error 207: Invalid column name" |
| T8 | **Stored procedures**: Load, tick one with parameters, give arguments and expected rows | Passed/Failed with rows and RETURN value; skipped with "Needs a value for @..." when a required one is missing |
| T9 | **Keep changes**, run | Second confirmation; changes remain |
| T10 | Start a script execution on the same database from another computer, then run tests | "Scripts are being executed or tested on ..." |
| T11 | Long test (`WAITFOR DELAY '00:00:30'`), **Stop** | Cancelled; the rest skipped; nothing kept |
| T12 | **Run** list, choose the earlier run | Its results and summary are shown |
| T13 | `SELECT * FROM dbo.TestRun` / `dbo.TestCaseResult` | One row per run (RestoreHistoryId set for a restored copy) and per test |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 557 tests: 555 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v7 deployed to SQL Server 2022, 007 deployed again | ✅ Idempotent |
| Procedure tests (T-SQL) | ✅ Totals counted from results; results replaced, not duplicated; complete once (50705); no saves after completion (50703); production must roll back (50702); invalid isolation/mode and unknown restore refused (547) without an open transaction; *Interrupted* marking; non-final status (50704); list/get |
| Integration harness: real SQL Server 2022 **on Linux**, least-privilege application login, 45 checks | ✅ All passed (below) |
| Regression: Phase 5 (21), Phase 6 (28) and Phase 7 (46) harnesses | ✅ All passed |
| UI under Mono with the real forms and services (simulated SQL Server) | ✅ Page, procedure tests, confirmation, live run, failures, passed details with result rows, database checks: screenshots supplied |

Integration checks: a database was built with the deployment scripts, a column was dropped, and the database was backed up and restored as a test copy with the tool.
- **Target:** the restored copy was proposed; system and application databases were hidden.
- **Scripts:** 7 test scripts recognised, with the right test counts. 13 expected objects were found, minus a table dropped by a later script; a table from a script that had not been run on the database was reported missing.
- **Procedures:** parameters, types, OUTPUT and defaults were read from the definition.
- **Expectations:**
  - Passed: rows + columns, a scalar value, error 2601 on a duplicate, rows affected plus a second batch, PRINT output, a text value.
  - Failed with the line: a wrong row count (expected 99, actual 4), and THROW 50001.
  - Failed without running: a syntax error and an unknown annotation.
  - Skipped: a script with `USE`.
- **Transactions:**
  - A script that committed itself was reported as a warning; all other changes were rolled back.
  - A conversion error under XACT_ABORT ended the transaction, and the next test ran in a new one.
- **Database checks:** `usp_AddCandidate` and `usp_CandidatePhones` were reported with "Invalid column name 'Phone'", and the reference to the missing `CandidateArchive` table was reported as a warning.
- **Procedure tests:**
  - Passed: rows = 3; an expected error; an OUTPUT parameter (`@Result = 42`) with a date argument and RETURN 7.
  - Skipped: a call with a required value missing.
  - Flagged: a procedure that commits by itself (error 266, "committed or rolled back").
- **History:** the counts matched the results, the restore was linked, and the run could be read back. Session step 11 was updated.
- **Safety:**
  - A plan ran only once.
  - The execution lock blocked a run.
  - Keeping changes needed the extra confirmation.
  - Production refused keeping changes and skipped the destructive script and the procedure tests; its data stayed unchanged.
- **Cancel:** a 20-second test was stopped after 2 seconds; the rest was skipped.

Findings fixed during verification:
1. **Broken modules were not detected.** `sys.dm_sql_referenced_entities` swallows the binding error inside TRY/CATCH, and `COUNT(*)` skips the column binding. Modules are now checked one by one from the client, which receives the real error (for example 207). The informational 2020 error alone (a missing table) is left to the reference check.
2. A plan with only skipped scripts said "Nothing to test"; it now gives the reasons.
3. "test" inside another word (`latest.sql`) no longer marks a test script; an unquoted argument ends at a space, so a missing comma is reported as such.
4. A database restored in this session was described as "not restored" when the application database is not configured.

Under Mono on Linux the application cannot open SQL connections, so the screenshots use a simulated SQL Server.
The testing engine itself was verified against SQL Server 2022 above. **Please run T1–T13 on Windows.**

## 10. Validation checklist

- [ ] Schema v7 deployed; dashboard **App DB: Ready**
- [ ] The restored test copy is proposed; system and application databases are not offered
- [ ] Test scripts are listed (downloaded and local), can be ticked individually, and Run All runs them all
- [ ] `@test` / `@expect` expectations show Expected and Actual; failures show the script line
- [ ] Changes are rolled back unless "Keep changes" is chosen and confirmed (never on production)
- [ ] Destructive test scripts and procedure tests are skipped on production databases; scripts with USE never run
- [ ] Object checks report missing objects, modules that no longer compile and references to missing objects
- [ ] Stored procedure tests accept arguments and compare rows, RETURN value and expected errors
- [ ] Results update live, can be filtered to failures, and show details with result rows
- [ ] `dbo.TestRun` / `dbo.TestCaseResult` record every run, linked to the restore of the test database

## 11. Notes

- **Phase 9** builds the execution reports and exports (PDF, Excel, CSV, TXT) on `ExecutionSession`, `TestRun`,
  `BackupHistory` and `RestoreHistory`.
- Checks of **DDL triggers on the server**, **CLR objects** and **cross-database references** are out of scope.
- Result rows are sampled (20 sets of 20 rows) for display and comparison; row counts always cover all rows.
- Procedure tests always roll back, even when "Keep changes" is chosen for the test scripts.
