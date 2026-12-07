# Phase 12 (extended plan): Custom SQL Query Editor

This phase delivers the **SQL Query Editor** (section 18 of the extended specification): a dedicated `SqlQueryEditorForm` in the SCRIPTS group. It runs custom queries against the **currently connected database**, through the existing connection manager, logging, audit, role and production-protection infrastructure.

Schema version: **12**. Branch: `ClaudeCode`.

## 1. Scope delivered

### 1.1 Editor (section 18)

| Requirement | Delivered |
|---|---|
| Syntax highlighting | Keywords, functions, data types, strings, numbers, comments, variables, `GO` and operators. Only the visible lines are coloured (debounced); the editor stays responsive with large scripts. Over 2 MB, colouring is switched off |
| Keyword formatting / query formatting | **Format SQL** (`Ctrl+Shift+F`) formats the selected lines, or the whole text. Keywords upper case; clauses, joins, AND/OR and column lists on their own lines; strings, comments, identifiers and `GO` lines are never changed. One undo step |
| Line numbers | Gutter with line numbers, current line highlighted |
| Auto indent | Enter keeps the indentation; Tab / Shift+Tab indent or outdent the selected lines |
| Find and replace | `Ctrl+F` / `Ctrl+H` / `F3`: match case, whole word, search up, wrap around, Replace All (one undo step) |
| Comment / uncomment | `Ctrl+K, Ctrl+C` and `Ctrl+K, Ctrl+U` (also buttons and the context menu) |
| Basic completion | `Ctrl+Space`, and automatically after `.`: keywords, schemas, tables, views, procedures and functions of the current database, and the columns of the tables named in the query (aliases understood). The catalog is read once per database and cached |
| Query history | **History** tab with two sources. *My recent queries* keeps the last 200 queries with their text, on this computer only, encrypted with DPAPI and with secrets masked. *Recorded history* comes from the application database and holds metadata only (section 6). Double-click opens a query in a new tab; **it is never run automatically** |
| Save and open .sql files | **Open Query** (UTF-8, up to 20 MB; nothing is run) and **Save Query** / **Save As** (CRLF, UTF-8 with BOM, written to a temporary file and then replaced) |
| Multiple tabs | **New Tab** (`Ctrl+N`) and **Close Tab** (`Ctrl+W`, middle-click). Each tab has its own session, database, read-only switch, results, messages and transaction. Unsaved tabs are marked `*` |
| Configurable timeout | 0 (none) to 3,600 s, default 60. Max rows per result set 100 to 1,000,000, default 50,000. Saved per user |
| Undo / redo | `Ctrl+Z` / `Ctrl+Y`, 200 steps. Typing is grouped by word; formatting, replace-all, comment and indent are one step each |

### 1.2 Buttons and shortcuts

| Button | Shortcut | Runs |
|---|---|---|
| Execute | `F5`, `Ctrl+E` | The selection if there is one, otherwise the whole editor (SSMS behaviour) |
| Execute Selected | `Ctrl+Shift+E` | Only the selected text; refused when nothing is selected |
| Execute Current Batch | `Ctrl+F5` | The `GO` batch that contains the cursor |
| Execute All | `Shift+F5` | The whole editor, whatever is selected |
| Cancel Execution | `Alt+Pause` | Cancels the running batch on the server (attention signal); the session stays usable |
| Format SQL | `Ctrl+Shift+F` | |
| Clear Editor | | Clears the text, as one undo step |
| Save Query / Open Query | `Ctrl+S` / `Ctrl+O` | |

Commit and Rollback buttons are enabled while the tab has an open transaction.

### 1.3 Statements and results

- SELECT, INSERT, UPDATE, DELETE, MERGE, CREATE, ALTER, DROP, EXEC and stored procedures, transactions (`BEGIN TRAN` / `COMMIT` / `ROLLBACK` across executions) and `GO` / `GO n` are supported.
- Batches are split with the same rules as SSMS and sqlcmd. Each batch is sent as is, and the run stops at the first failing batch.
- SQLCMD commands (`:r`, `:connect`, `:setvar`, ...) are refused with a clear message; they are never interpreted.
- **Results:**
  - Each result set is shown in a virtual-mode DataGridView, with a list of all result sets. NULL is shown as `NULL` and binary as `0x…`; exact numbers, dates and times are shown as SSMS shows them.
  - Ctrl+C copies the selected cells with their headers.
  - A value longer than 65,535 characters is cut, with a note. A result set over *Max rows* keeps the first rows and counts the rest.
- **Status line:** status, duration, rows returned, rows affected, batches run and `Msg n at line x`.
- **Messages tab:** PRINT output, row counts, and SQL errors in SSMS format (`Msg 208, Level 16, State 1, Line 6`). Line numbers are **editor** lines, also for the second and later batches and for selections. Double-click an error to go to its line.
- Timeouts and lost connections are reported as such.

### 1.4 Safety (section 18)

| Requirement | How |
|---|---|
| Show the active server and database prominently | A banner above the editor: server / database in large type, a badge (*Connected*, *READ-ONLY*, *PRODUCTION* in red, *CONNECTION CHANGED*), the session id, and a one-line explanation. The confirmation dialog repeats the target |
| Only the connected database unless the user changes it | A tab starts in the database of the active connection. Another database of **the same server and login** is used only when the user picks it in the *Database* list (refused while the tab has an open transaction). A `USE` statement needs confirmation. After each batch, the session's database is checked; if a batch switched to a database that was not confirmed (for example dynamic SQL), the run stops. When the user connects to another server on **Database Connections**, open tabs are re-attached; a tab with an open transaction keeps its session until the transaction is committed or rolled back |
| Warn before UPDATE or DELETE without WHERE | Found by parsing (ScriptDom), not by text search; comments and strings are ignored. The confirmation dialog lists each one with its line, in red |
| Confirm DROP, TRUNCATE and other destructive operations | DROP (any object, including DATABASE), TRUNCATE, `ALTER TABLE … DROP`, and the other destructive statements found by the Phase 5 analyzer. Text that cannot be parsed also needs confirmation |
| Do not run several statements when the user selected one | Execute and Execute Selected run **exactly** the selected text. A selection with more than one statement that can change something needs confirmation, and the dialog lists them. No statement outside the selection is ever sent |
| Read-only mode | Statements that can change anything are refused **before** anything is sent: INSERT, UPDATE, DELETE, MERGE, DDL, SELECT INTO, EXEC (a procedure can change data), dynamic SQL, BEGIN TRAN and others. Allowed statements run inside a transaction that is always rolled back. **Production databases start read-only. System databases and the tool's own database are always read-only** |
| Timeout and cancellation | Per tab; see 1.1 and 1.2 |
| Production | DBA role for any query. A change also needs the **database name typed** in the confirmation dialog, and, when the security policy requires it (*Back up before execution on production*), a full, copy-only, verified backup taken first; if the backup fails, nothing runs |
| Roles | New permission **RunQueries** (Developer and above). Viewers see the page but cannot run queries |
| Never run automatically | Opening a file, a history entry or a query never runs it. Every run is an explicit button or key press |

### 1.5 Architecture integration (section 24)

- **Connections:** queries run on the active connection's credentials (`IActiveConnectionContext`, DPAPI-protected password) through `ISqlQuerySessionFactory`. There is no separate connection implementation. The connection string is built by the existing `TargetConnectionStringFactory` and never displayed or logged.
- **Logging:** Serilog through `IAppLogger`, with metadata only: query id, server, database, mode, statement kinds, status, counts, error number and duration.
- **Audit:** `IAuditService`, category `Query` (`RunQuery`, `CommitTransaction`, `RollbackTransaction`, refusals).
- **History:** `IDataOperationRepository` (the Phase 10 table; schema v12 adds `RowsAffected`).
- **Roles and production:** `IAuthorizationService` and `IProductionDetector`, as in the other modules; backup through the Phase 6 `IBackupService`.
- Layers: UI (`SqlQueryEditorForm`, `SqlEditorControl`, dialogs) → Business (`QueryEditorService`, the `SqlText` editing engine) → Data (`SqlQueryAnalyzer`, `SqlQuerySession`, `SqlCatalogReader`, `LocalQueryHistoryStore`) → Common (models).

## 2. Files

Delivered in two commits on `ClaudeCode`: `01b913e` (engine, data layer, service) and the Phase 12 commit (UI, tests, docs). The full source is in the branch.

### Created

| File | Purpose |
|---|---|
| `database/ApplicationDatabase/012_Phase12_QueryEditor.sql` | Schema version 12 (section 4) |
| `src/DatabaseBackupRestoreTool.Common/Models/QueryEditorModels.cs` | Analysis, batches, warnings, result sets, messages, catalog, local history entry, limits |
| `src/DatabaseBackupRestoreTool.Business/Interfaces/IQueryEditorService.cs` | Service contract |
| `src/DatabaseBackupRestoreTool.Business/Models/QueryEditorModels.cs` | Settings, target, tab, request, plan, result, progress |
| `src/DatabaseBackupRestoreTool.Business/Services/QueryEditorService.cs` | Tabs and sessions, planning and checks, execution, transactions, history, audit, catalog |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlLexer.cs` | Tokenizer for colouring, formatting and completion |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlKeywords.cs` | Keyword, function and type lists |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlFormatter.cs` | Format SQL |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlEditing.cs` | Comment, uncomment, indent, find, replace, current batch, line/column |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlCompletionProvider.cs` | Completion items for the caret position |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlSecretMasker.cs` | Masks passwords, secrets and tokens in query text kept in the local history |
| `src/DatabaseBackupRestoreTool.Business/SqlText/SqlEditHistory.cs` | Undo / redo snapshots and the minimal text change between two texts |
| `src/DatabaseBackupRestoreTool.Data/SqlServer/SqlQueryAnalyzer.cs` | Batches with editor lines, statement kinds, read-only checks, warnings, modified objects (ScriptDom) |
| `src/DatabaseBackupRestoreTool.Data/SqlServer/SqlQuerySession.cs` | One SQL connection per tab: batches, result sets, messages, cancel, timeout, transactions, database change |
| `src/DatabaseBackupRestoreTool.Data/SqlServer/SqlCatalogReader.cs` | Schemas, objects and columns for completion |
| `src/DatabaseBackupRestoreTool.Data/QueryHistory/LocalQueryHistoryStore.cs` | Recent queries on this computer, DPAPI-encrypted |
| `src/DatabaseBackupRestoreTool.UI/Controls/SqlEditorControl.cs` | The editor control (RichTextBox, gutter, completion list, colouring, undo) |
| `src/DatabaseBackupRestoreTool.UI/Forms/SqlQueryEditorForm.cs` / `.Designer.cs` | The page |
| `src/DatabaseBackupRestoreTool.UI/Forms/QueryConfirmDialog.cs` / `.Designer.cs` | Confirmation dialog |
| `src/DatabaseBackupRestoreTool.UI/Forms/FindReplaceDialog.cs` / `.Designer.cs` | Find and replace |
| `tests/.../Business/QueryEditorServiceTests.cs`, `SqlTextTests.cs`, `SqlEditHistoryTests.cs` | Unit tests |
| `tests/.../Data/SqlQueryAnalyzerTests.cs`, `LocalQueryHistoryStoreTests.cs`, `tests/.../Common/QueryMessageTests.cs` | Unit tests |
| `tests/.../Fakes/QueryFakes.cs` | Fake sessions, catalog, local history, backup service |
| `docs/Phase-12-Query-Editor-Delivery.md` | This document |

### Modified

| File | Change |
|---|---|
| `database/ApplicationDatabase/Deploy-ApplicationDatabase.cmd` | Runs script 012 |
| `src/DatabaseBackupRestoreTool.Common/Security/AppPermission.cs` | `RunQueries` (Developer) |
| `src/DatabaseBackupRestoreTool.Common/Constants/AuditCategories.cs` | `Query` |
| `src/DatabaseBackupRestoreTool.Common/Constants/AppConstants.cs` | Schema version 12 |
| `src/DatabaseBackupRestoreTool.Common/Models/DataImportModels.cs` | `RowsAffected` on `DataOperationRecord` |
| `src/DatabaseBackupRestoreTool.Business/Models/SecurityModels.cs`, `Services/AuthorizationService.cs` | Production operations `Query` and `QueryChange` |
| `src/DatabaseBackupRestoreTool.Business/DependencyInjection/BusinessServiceCollectionExtensions.cs` | `IQueryEditorService` |
| `src/DatabaseBackupRestoreTool.Data/DependencyInjection/DataServiceCollectionExtensions.cs` | Analyzer, session factory, catalog reader, local history |
| `src/DatabaseBackupRestoreTool.Data/Preferences/UserPreferencesStore.cs` | Query editor settings |
| `src/DatabaseBackupRestoreTool.Data/Repositories/DataOperationRepository.cs` | `RowsAffected` |
| `src/DatabaseBackupRestoreTool.UI/Infrastructure/CompositionRoot.cs`, `Navigation/IModuleFormFactory.cs`, `Navigation/ModuleCatalog.cs` | Page registered; current phase 12 |
| `src/DatabaseBackupRestoreTool.UI/Forms/SettingsForm.cs` | `Query` in the audit category filter |
| `tests/.../Fakes/SecurityFakes.cs`, `BackupFakes.cs` | Query policy and preferences |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 12, schema version 12 |

## 3. Project references and NuGet packages

**No new packages and no new project references.** The parser is `Microsoft.SqlServer.TransactSql.ScriptDom`, which is already referenced (Phase 5). The editor is a standard WinForms `RichTextBox`; there is no third-party editor control. The project references stay UI → Business → Data → Common.

## 4. SQL (schema version 12)

Run `Deploy-ApplicationDatabase.cmd` again, or run `012_Phase12_QueryEditor.sql` in SSMS. It requires version 11. It is idempotent: running it again changes nothing.

| Object | Change |
|---|---|
| `dbo.DataOperation` | New column `RowsAffected bigint NULL` (total rows changed by a query) |
| `usp_DataOperation_Complete` | New optional parameter `@RowsAffected` |
| `usp_DataOperation_Search`, `usp_DataOperation_Get`, `usp_DataOperation_FindPrevious` | Return `RowsAffected`; Search also matches `Details` |
| `dbo.SchemaVersion` row | Version 12 |

EXECUTE stays granted to `[DbToolApplication]`; there is still no table access.

Each run is one `dbo.DataOperation` row with `OperationType = 'Query'`. **The SQL text is never stored there.** The row holds the SHA-256 of the executed text, the statement kinds, mode and options (`Details`), the objects it changes, the file name, row counts, duration, and the SQL Server error number with a redacted message.

**Target databases** need no objects from the tool. The user's login needs the permissions for the queries they run, as in SSMS. The completion list needs `VIEW DEFINITION`; without it, the list shows keywords only.

## 5. Visual Studio configuration

1. Pull the branch. Nothing new needs to be restored.
2. Build the solution (`Ctrl+Shift+B`). The result should be 0 errors and 0 warnings.
3. Deploy schema v12 (section 4). The application checks the version at start and reports a mismatch.
4. F5. **SQL Query Editor** is in the sidebar under **SCRIPTS**.

No project or solution settings change.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| Credentials | The existing connection manager: the password is DPAPI-protected in memory and in the profile store. Connection strings are never displayed or logged |
| Query text in logs, audit and history | **Never.** Serilog, the audit log and `dbo.DataOperation` get metadata only (SHA-256, statement kinds, counts, error number). SQL error messages are redacted (the existing `DataValueRedactor`) before they are stored, so values quoted in them are not kept |
| Local history | The text is kept only on the user's computer, in `%LOCALAPPDATA%\DatabaseBackupTool\query-history.dat`, **encrypted with DPAPI (current user)**. Passwords (`CREATE/ALTER LOGIN`, master keys, password variables, `sp_addlogin`), credential secrets, tokens and `Pwd=` in connection strings are masked (`******`) before saving. **Clear My History** deletes it |
| Clipboard | Paste is plain text only; no RTF or objects |
| Automatic execution | None. Files and history entries are only loaded into the editor |
| SQLCMD | Refused, never interpreted (no `:r` file inclusion, no `:connect`) |
| Database scope | Section 1.4. System databases and the tool's own database are always read-only |
| Production | DBA role; typed database name for changes; backup first when the policy requires it; production tabs start read-only |
| Transactions | An open transaction is shown in orange with `@@TRANCOUNT`. Closing a tab, the page or the application asks first, then rolls it back. A tab cannot change database with a transaction open |
| SQL injection | Queries are the user's own text and run with the user's own login and permissions; the tool adds nothing to them. The tool's own statements (database change, transaction control, catalog) use `QUOTENAME` or parameters |

## 7. How to use it

1. Connect on **Database Connections**, as before.
2. Open **SQL Query Editor** (SCRIPTS group). The banner shows the server and database the queries will run in.
3. Type or paste a query, or **Open Query** a `.sql` file. Use `Ctrl+Space` for completion.
4. Press **Execute** (`F5`):
   - with a selection, only the selection runs;
   - **Execute Current Batch** (`Ctrl+F5`) runs the `GO` batch at the cursor;
   - **Execute All** (`Shift+F5`) runs everything.
5. If the query needs confirmation, a dialog lists what it will do: target, lines, statements, warnings with their lines, and the objects changed. Tick *I have checked…* (and, on production, type the database name), then **Run Query**.
6. Results appear in **Results** (one entry per result set), messages and errors in **Messages**, and the summary on the status line. Double-click an error to go to its line.
7. With `BEGIN TRAN`, the status line shows *Open transaction*. Use **Commit** or **Rollback**.
8. **Read-only** (checkbox) lets only reading statements run, and rolls everything back.
9. **History** tab: search your recent queries and open one in a new tab. *Recorded history* shows what was run on the server (metadata only).

## 8. Testing instructions

### 8.1 Unit tests

Test Explorer → Run All. **Expected:** 1,036 tests, all passing on Windows. On non-Windows test runners, the 2 DPAPI tests are skipped.

New tests cover:

- **Lexer:** tokens cover the whole text with no gaps; token kinds; `GO` lines recognised only as whole lines, never inside comments or strings.
- **Formatter:**
  - clauses on their own lines; blocks and subqueries indented; only reserved keywords change case;
  - every significant token kept and formatting idempotent, on 27 samples and on all the application database scripts;
  - line comments, CRLF and the final line break kept.
- **Editing:** comment / uncomment, indent / outdent, find (case, whole word, backwards, wrap), replace all, current batch, line / column.
- **Completion:**
  - keywords, objects after `schema.`, columns after an alias or `schema.table`, declared variables;
  - only tables of the current batch contribute columns; names quoted when needed; a size limit;
  - nothing inside strings or comments.
- **Secret masking:** `CREATE/ALTER LOGIN … PASSWORD` (also hashed), credentials, master keys, password variables, `sp_addlogin`, `sp_setapprole`, token parameters, and `Pwd=` in connection strings. Ordinary literals such as `'password reset'` are left alone.
- **Undo history:** grouping by word, line breaks, undo / redo, limits, minimal text change.
- **Analyzer:**
  - batches and editor lines, `GO n`;
  - UPDATE / DELETE without WHERE (comments ignored), destructive statements, USE;
  - read-only refusals; modified objects; a SQLCMD line gives one clear error.
- **Service (40+ tests):**
  - target, tabs, scopes (selection, current batch, all), `GO` repeat, error line mapping;
  - SQLCMD refusal, confirmations, stale plans, read-only and forced read-only, USE;
  - permissions, production policy and backup;
  - transactions, connection change, closing a tab rolls back, lost connection, timeout message;
  - history (metadata only, masking, redaction), missing application database, settings limits, catalog cache.
- **Messages:** SSMS format for server errors; tool messages without a `Msg 0` header.

### 8.2 SQL Server checks (performed, section 9)

These ran against SQL Server 2022 with the least-privilege application login and scratch databases (`QE_Test`, `QE_Other`, and `QE_Prod`, which is production by name). Do **not** run destructive tests against a production database.

### 8.3 Manual test plan (Windows)

Use a **test** database with, for example:

```sql
CREATE TABLE dbo.Candidate (CandidateId int IDENTITY PRIMARY KEY, FullName nvarchar(100) NOT NULL,
    IsActive bit NOT NULL DEFAULT 1, Score decimal(5,2) NULL);
INSERT dbo.Candidate (FullName, Score) VALUES (N'Alex', 80), (N'Jordan', 91.5), (N'Priya', NULL), (N'Chen', 70);
```

| # | Step | Expected result |
|---|---|---|
| Q1 | Open the page | Banner shows the server and database. One tab `SQLQuery1.sql` |
| Q2 | Type `SELECT * FROM dbo.` | The completion list opens with the tables; Enter inserts the name. After `c.` (alias `c`) it lists the columns |
| Q3 | `SELECT * FROM dbo.Candidate; SELECT COUNT(*) FROM dbo.Candidate;` then **F5** | Two result sets (4 rows, 1 row). Status: *Query executed successfully · duration · 5 row(s) returned*. NULL shown as `NULL` |
| Q4 | Add `PRINT 'x'` and `GO 3` after an INSERT; **Execute All** | Messages show `x` and the row counts. 3 rows inserted |
| Q5 | Select only the second of two UPDATE statements; **F5** | Only the selected UPDATE runs (check with a SELECT) |
| Q6 | `UPDATE dbo.Candidate SET IsActive = 0;` **F5** | Confirmation dialog: *UPDATE without a WHERE clause changes all rows*, line 1, in red. Run is disabled until the box is ticked. Cancel → nothing changed |
| Q7 | `DROP TABLE dbo.Candidate;` and `TRUNCATE TABLE …` | Confirmation dialog for each. **Cancel** |
| Q8 | Three batches, the third with `SELECT * FROM dbo.Missing` on editor line 6 | Messages: `Msg 208, Level 16, State 1, Line 6`. Double-click selects line 6. The status line shows `Msg 208 at line 6` |
| Q9 | Tick **Read-only**; run a DELETE | Refused before anything is sent; the Messages tab lists the reason. A SELECT still runs |
| Q10 | `BEGIN TRAN; UPDATE … WHERE CandidateId = 1;` **F5** | Orange *Open transaction (@@TRANCOUNT 1)*; the Database list is disabled. **Rollback** → change undone. Repeat, close the tab → asked, then rolled back |
| Q11 | `WAITFOR DELAY '00:00:30'` then **Cancel Execution** | *Query cancelled* within about 1 s; the next query runs on the same session |
| Q12 | Timeout 2, `WAITFOR DELAY '00:00:05'` | *Query timed out after 2 s* |
| Q13 | `USE master;` | Confirmation: the query changes the database. master is then read-only (badge) |
| Q14 | Pick a production database in the Database list (Developer role, then DBA) | Banner *PRODUCTION* in red; the tab is read-only. Developer: refused. DBA: an UPDATE needs the typed database name, and the backup is taken first when the policy says so |
| Q15 | `:r C:\x.sql` | Refused: *SQLCMD command ':r' is not supported* |
| Q16 | **Format SQL** on a one-line query; then `Ctrl+Z` | Formatted on several lines; one undo restores it |
| Q17 | `Ctrl+H`, replace a column name, **Replace All**; `Ctrl+Z` | All replaced; one undo reverts all |
| Q18 | Save, close, **Open Query** | Text identical; nothing runs on open |
| Q19 | Run `SELECT 'Password=Secret123'` then look at **History**, the Serilog log, the audit log and *Recorded history* | Local history shows `Password=******`. Logs, audit and recorded history contain no query text and no `Secret123` |
| Q20 | Sign in as a Viewer | Run buttons disabled, with the reason |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build (`dotnet build`, net48) | 0 errors, 0 warnings |
| Unit tests | 1,036 total: 1,034 passed, 2 skipped (DPAPI, Windows only) |
| Schema deployment | Scripts 000–012 deployed to a new SQL Server 2022 instance. Script 012 was run again with no changes (idempotent) |
| Query Editor against SQL Server 2022 | **51/51 checks passed** (see below), plus the session checks |
| Regression of earlier phases against SQL Server | See section 9.1 |
| UI | The page was run with a demo data set through the real service: editor, completion, two result sets, messages, the confirmation dialog, an error at its line, the read-only refusal, an open transaction, Format SQL, Find, History and the production banner. A screenshot was taken of each |

**Session checks:**

- result types: geography, hierarchyid, xml, decimal(38,9), varbinary, datetimeoffset, and a 70,000-character nvarchar(max) cut at 65,535;
- PRINT, errors with server lines, a failing statement in the middle of a batch;
- `@@TRANCOUNT` across executions;
- cancel after 1.5 s with the session still open; timeout;
- database change, a missing database refused;
- a 120,000-row result capped at 50,000 kept rows (counted to 120,000);
- the catalog of master: 608 objects, 7,039 columns.

**Service checks (`QueryEditorService` with the real analyzer, sessions, catalog reader, backup service, application database and local history):**

- **Target:**
  - target and database list; `QE_Prod` flagged production;
  - master and the tool's database forced read-only.
- **Scopes:**
  - Execute All with three batches and `GO 3`: 3 batches, 2 result sets, 3 rows affected, PRINT, NULL preserved;
  - a selection with one UPDATE ran **only** that UPDATE;
  - a selection with two needed confirmation, and an unconfirmed run changed nothing;
  - the current batch ran only the batch at the cursor (from editor line 3).
- **Errors:** `Msg 208` reported at **editor line 6** (server line 2 of batch 3); RAISERROR at line 2.
- **Confirmations:**
  - UPDATE and DELETE without WHERE need confirmation; refused unconfirmed, and 4 rows changed when confirmed;
  - DROP TABLE, TRUNCATE, `ALTER TABLE … DROP COLUMN` and DROP DATABASE are confirmed as destructive.
- **Read-only:**
  - UPDATE, SELECT INTO, EXEC and CREATE are refused;
  - SELECT runs with `@@TRANCOUNT` 1 inside the read-only transaction, and 0 after it.
- **Procedures:** CREATE PROCEDURE then EXEC.
- **Transactions:**
  - an open transaction is tracked, and a database change is refused while it is open;
  - rollback and commit verified in the data;
  - closing a tab rolled back its transaction.
- **Database scope:**
  - USE needs confirmation and moves the tab;
  - an explicit database change;
  - CREATE TABLE in master refused (forced read-only).
- **SQLCMD:** `:r` is refused with the SQLCMD message.
- **Cancel and timeout:** cancel took 1.5 s; timeout of 1 s; the session was usable afterwards.
- **Production:**
  - typed confirmation `QE_Prod` and backup required;
  - the UPDATE ran only after a verified copy-only backup (one new `msdb.backupset` row);
  - a SELECT needs neither; a Developer is refused and nothing changed.
- **Privacy:**
  - a query containing `Password=…` is masked in the local history;
  - the history file and preferences do not contain the secret;
  - the 36 recorded `dbo.DataOperation` rows contain neither the secret nor any query text;
  - the audit has no secret.
- **History and completion:** recorded history readable with failed runs; completion catalog with the new table, its columns and the procedure.

Bugs found by these checks and the UI run, and fixed before this delivery:

1. **The page failed to open on Mono** (and could on Windows during construction): the current tab was read through `TabControl.SelectedTab` while the index was stale. It is now read through the index with a bounds check.
2. **A partly applied edit could leave the editor out of step with its undo history.** If the text box did not end up with exactly the new text (seen on Mono during Format SQL), the whole text is now set instead.
3. **The refusal list began with "Msg 0, Level 0, State 0".** Messages from the tool itself (number 0) are now shown as plain text; SQL Server errors keep the SSMS format.
4. **Long status messages wrapped onto two lines** and pushed the transaction indicator. The status line is now one line with an ellipsis, and the full text is in a tooltip.
5. **`:r C:\file.sql` was reported as "Incorrect syntax near '\'"** (the lexer error hid the SQLCMD one). Lexer errors on a SQLCMD line are now dropped, so the clear SQLCMD message is shown.
6. **A timeout was summarised as "Query completed with errors (Msg -2)".** It now reads *Query timed out after n s*; a lost connection is also named.

### 9.1 Regression of earlier phases

All the earlier SQL Server harnesses were run again against the schema v12 database.

All passed. Two of the harnesses (backup) need fixture folders on the SQL Server host: `/var/opt/mssql/backup`, and a `/var/opt/mssql/readonly` folder that SQL Server cannot write to. These were missing from the new test instance and were created before the final run.

| Area | Checks |
|---|---|
| Connections and repositories (Phases 2–4) | 21/21 |
| Backup (Phase 6) | 28/28 |
| Restore (Phase 7) | 46/46 |
| Script testing (Phase 8) | 45/45 |
| History and reports (Phase 9) | 32/32 |
| Security baseline | 43/43 |
| Data Import (Phase 10) | 37/37 |
| Data Export (Phase 11) | 50/50 |

## 10. Validation checklist

- [ ] The solution builds with 0 errors and 0 warnings
- [ ] Schema v12 deployed; running script 012 again changes nothing
- [ ] SQL Query Editor appears under SCRIPTS (no longer "Planned")
- [ ] The banner shows the server and database; production is red; system databases are read-only
- [ ] Highlighting, line numbers, auto indent, Format SQL, comment / uncomment, find and replace, completion, undo / redo
- [ ] Several tabs, each with its own database, results and transaction; unsaved tabs marked and confirmed on close
- [ ] Open and save `.sql` files; nothing runs on open
- [ ] Execute, Execute Selected, Execute Current Batch, Execute All, Cancel; timeout and max rows
- [ ] Several result sets; status, duration, rows returned and affected; `Msg n` with the editor line
- [ ] UPDATE / DELETE without WHERE, DROP, TRUNCATE and USE need confirmation; a selection runs only the selection
- [ ] Read-only mode refuses changes and rolls back reads
- [ ] Production: DBA role, typed database name, backup first when the policy requires it
- [ ] Open transactions shown; Commit / Rollback; rolled back on close after a question
- [ ] History: local (encrypted, secrets masked) and recorded (metadata only)
- [ ] No query text, passwords or tokens in the Serilog log, audit log or `dbo.DataOperation`

## 11. Notes and possible follow-ups

- **Editor control.** The editor is a standard `RichTextBox` with its own colouring, undo and gutter, so no third-party package is needed. Colouring is limited to the visible part of the text, and is switched off over 2 MB. Very long lines (over 100,000 characters in the visible part) are shown uncoloured.
- **Read-only mode and EXEC.** EXEC is refused in read-only mode because the tool cannot know what a procedure does. To run a reading procedure, turn read-only off (on production, as a DBA).
- **Rows affected** is the total of all INSERT, UPDATE, DELETE and MERGE statements of the run, as reported by SQL Server, including statements inside procedures and triggers.
- **Results are kept in memory** per tab, up to *Max rows* per result set and 100 result sets. To work with more rows, use Data Export (Phase 11).
- **Database scope.** A tab can move only to databases of the connected server, with the connected login. Use **Database Connections** to change server or credentials. Three-part names (`OtherDb.dbo.T`) are passed to SQL Server as written, as in SSMS, and their permissions are enforced by SQL Server.
- **Mono** was used only for the screenshots in this environment. The Windows RichEdit control is the supported target.
