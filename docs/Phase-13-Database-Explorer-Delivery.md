# Phase 13 (extended plan): Database Explorer and Table Browser

This phase delivers the **Database Explorer** (section 19 of the extended specification): a dedicated `DatabaseExplorerForm` in the WORKSPACE group. It shows the structure of the databases of the **active connection's server**, browses table data page by page, and offers an explicit **edit mode** whose changes are validated, confirmed and saved in one transaction. Everything goes through the existing connection manager, logging, audit, role and production-protection infrastructure.

Schema version: **12 (unchanged)**. Branch: `ClaudeCode`.

## 1. Scope delivered

### 1.1 Object tree

```text
Server (version, profile)
├── System Databases
│   └── master, model, msdb, tempdb
└── <database>                      (PRODUCTION / OFFLINE / tool database marked)
    ├── Tables                       (schema.name, row count)
    ├── Views
    ├── Stored Procedures
    ├── Functions                    (scalar, inline, table-valued, CLR)
    ├── Triggers                     (table triggers and database DDL triggers; disabled ones marked)
    └── Schemas                      (owner, number of objects)
```

- A database is read only when it is expanded. The objects come from one catalog query, `sys.objects` with `sys.schemas` and `sys.partitions`, without touching any table data.
- **Filter box:** filters the object names of the expanded databases; the tree keeps the folders the user expanded.
- **Refresh:** `F5` or the **Refresh** button reloads the selected database and reselects the object that was open.
- **Context menu on objects:**
  - Open (the Data tab for a table)
  - Script `SELECT TOP 1000` (tables and views): the script opens in the Query Editor and **is not run**
  - Export table…, Import into table…: open Data Export or Data Import with the table already selected
  - Copy name: copies the quoted name, for example `[sales].[Orders]`
  - Refresh

### 1.2 Object details (tabs)

| Selected | Tabs |
|---|---|
| Server, database, folder, schema | **Properties**: version, edition, collation, recovery model, state, size, owner, compatibility level, number of objects, and similar |
| Table | **Data**, **Columns**, **Primary Keys**, **Foreign Keys** (outgoing and incoming, with ON DELETE / ON UPDATE), **Indexes** (type, unique, key and included columns, filter), **Constraints** (check, default, unique, with their definitions), **Dependencies** (objects it references and objects that reference it), **Table Properties** (rows, space used, created / modified, identity seed and current value, temporal history table, memory-optimised, compression, partitions, filegroup, change tracking / CDC, triggers, extended properties) |
| View | Columns, Definition, Dependencies, Properties. Its rows: **Script SELECT TOP 1000** opens a query in the Query Editor |
| Procedure, function | Definition, **Parameters** (type, OUTPUT, default), Columns (table-valued functions), Dependencies, Properties |
| Trigger | Definition, Dependencies, Properties (events, disabled, INSTEAD OF) |

Encrypted modules show *The definition is encrypted (WITH ENCRYPTION) and cannot be shown*. A module that no longer compiles still shows its definition, and its dependencies are listed as far as SQL Server knows them.

### 1.3 Data operations (section 19)

| Requirement | Delivered |
|---|---|
| View table data | **Data** tab with a virtual-mode grid. Rows are read **one page at a time**: 100, 200 (default), 500, 1,000, 2,000 or 5,000 rows, with First / Previous / Next / Last and *Rows 201–400 of 1,236*. A page is read with `ORDER BY … OFFSET … FETCH`, so a large table is never loaded whole. The total comes from the catalog when nothing is filtered, and from `COUNT_BIG` (at most 15 s) when it is |
| Search | Looks for the text in every text column (`LIKE` with the wildcards of the text escaped), combined with the filters by AND |
| Filter | Filter panel: column, operator (=, ≠, >, ≥, <, ≤, between, contains, does not contain, starts with, ends with, is NULL, is not NULL), value(s); *all filters (AND)* or *any filter (OR)*. Values are converted to the column type and sent as **parameters**. `Ctrl+Enter` applies the filters |
| Sort | Click a column header to sort by it; click again to reverse the order. Shift+click adds a column to the sort. The key columns are always appended, so pages never overlap or skip rows |
| Refresh | **Reload**: reads the page again. Pending edits are confirmed before they are discarded |
| Export selected rows | **Export Rows…**: the selected rows (or the whole page) to CSV, Excel (.xlsx), JSON, XML or SQL INSERT, using the Phase 11 writers. **Export Table…** opens Data Export for the whole table |
| Import data | **Import…** opens Data Import with this table selected as the target |
| Copy cells | `Ctrl+C` copies the selected cells as tab-separated text; `Ctrl+Shift+C` includes the headers. NULL is copied as empty text |
| View structure | The structure tabs (1.2) are always available, also to Viewers |

Values are shown as they are stored: `NULL` in grey italics; dates in invariant format (`yyyy-MM-dd HH:mm:ss.fffffff`); binary as `0x…`; xml, geography and geometry as text. A value longer than 4,000 characters is **cut on the server** (`SUBSTRING`) and shown ending in `…`. Such a cell is read-only, because its full value was never loaded.

### 1.4 Edit mode (section 19)

| Requirement | How |
|---|---|
| Explicit editable mode | The grid is read-only until **Edit Mode** is switched on. The button then reads *Editing: ON* and the grid gets an amber border. Edit mode is refused, with the reason, when the role lacks **EditTableData**, the database is a system or the tool's database, or the table has no primary or unique key (heap) |
| Validation | Every typed value is checked against the column type at once: int ranges, decimal precision and scale, dates, `uniqueidentifier`, binary `0x…`, bit, string length, NOT NULL, and well-formed xml. Invalid cells are shown in red with the message as a tooltip. **Save** is refused until every cell is valid |
| Not editable | Identity, computed, rowversion and timestamp columns, temporal period columns, truncated values, and text / ntext / image / sql_variant / hierarchyid / geography / geometry columns. The reason is shown when the user tries to edit |
| Changes | Changed cells are yellow; **Add Row** gives a green new row (columns left empty take their defaults); **Delete Rows** marks the selected rows red with strikeout (press again to undo); **Set NULL** (`Ctrl+0`); **Discard** (with confirmation) |
| Parameterized UPDATE / INSERT / DELETE | `SqlTableEditor` builds one statement per row with **typed parameters** for every value, and names from the catalog quoted with `QUOTENAME` rules. Rows are matched on the primary key, or else a unique key. The match also uses the **rowversion** when the table has one, or else the original values of the changed columns. Each statement must touch **exactly one row** (counted with `OUTPUT … INTO`, so triggers do not distort the count) |
| One transaction | All changes run in one transaction with `XACT_ABORT ON`. If any row fails (a constraint, a type, or a trigger error) or **conflicts** (changed or deleted by someone else since it was read), everything is rolled back. The message names the grid row, and the edits stay in the grid |
| Confirmation for bulk changes | More than one row, any delete, or any production change opens **Save Table Changes**. It shows the target server, database and table, a summary (*Insert 1 row. Change 3 rows (columns Name, Email). Delete 1 row.*), how rows are matched, warnings for cascading deletes, triggers, temporal history and conflict checking without rowversion, and the backup notice. A delete or warning needs *I have checked…* ticked; production also needs the **database name typed** |
| Pagination | Moving to another page, sorting, filtering or closing the page with unsaved edits asks first |

### 1.5 Safety and integration (section 24)

- **Connections:** every read and write uses the active connection (`IActiveConnectionContext`, DPAPI-protected password) with `TargetConnectionStringFactory`; another database of the same server is reached by changing `Initial Catalog` only. **No separate connection implementation was added.**
- **Roles:** three new permissions:
  - **BrowseDatabases** (Viewer): the tree and structure tabs.
  - **ViewTableData** (Developer): rows, search, filters, export of rows.
  - **EditTableData** (Developer): edit mode.
  
  Buttons are disabled with the reason as a tooltip (RoleGate, as on the other pages). The service checks again on every call.
- **Production:**
  - Viewing rows of a production database is the new production operation **TableData**, which needs the DBA role. It is audited once per table per session.
  - Saving is **TableDataChange**. It needs the DBA role and the policy *Allow script execution on production*, plus the typed database name. When the policy *Back up before execution on production* is on, a verified copy-only backup is taken first through the Phase 6 `IBackupService`; if it fails, nothing is saved.
  - A red **PRODUCTION** banner is shown.
- **System databases and the tool's own database:** structure only. Their rows can be queried in the Query Editor, where they are read-only.
- **Logging:** Serilog through `IAppLogger`, with metadata only: database, table, row counts, the **names** of filtered columns, *search yes/no*, sort columns and duration. **Never** search text, filter values or cell values.
- **Audit:** `IAuditService`, new category `DatabaseExplorer`:
  - `EditTableData` with the counts, changed column names and match method;
  - `ViewTableData` for production tables;
  - row exports under `DataExport/ExportTableRows`.
  
  Role and policy refusals are audited by `AuthorizationService` (`Security/AccessDenied`), as for the other modules.
- **History:** `IDataOperationRepository` (`dbo.DataOperation`):
  - `OperationType = 'TableEdit'`: counts, changed columns, match method, backup, status, and the redacted error;
  - `'Export'` for exported rows, with the file's SHA-256.
- **Layers:**
  - UI: `DatabaseExplorerForm`, `TableSaveConfirmDialog`;
  - Business: `DatabaseExplorerService`;
  - Data: `SqlDatabaseBrowser`, `SqlTablePageReader`, `SqlTableEditor`, plus the existing `SqlTableImporter`, `SqlTableDefinitionReader` and export writers;
  - Common: models.
- **Hand-offs between pages:**
  - `INavigationService.NavigateTo(module, request)` opens Data Export or Data Import with the table selected (`OpenTableRequest`).
  - It also opens the Query Editor with a script in a new tab (`OpenQueryRequest`). That script is **never run automatically**.

## 2. Files

Delivered in one commit on `ClaudeCode`. The full source is in the branch.

### Created

| File | Purpose |
|---|---|
| `src/DatabaseBackupRestoreTool.Common/Models/DatabaseExplorerModels.cs` | Objects, schemas, database contents, object details (definition, parameters, columns, properties, dependencies, incoming foreign keys, triggers), `TableDataPage` |
| `src/DatabaseBackupRestoreTool.Data/Explorer/SqlDatabaseBrowser.cs` | Catalog queries: database objects and schemas, module definitions, parameters, dependencies, table / view / trigger properties, database triggers |
| `src/DatabaseBackupRestoreTool.Data/Explorer/SqlTablePageReader.cs` | One page with search, filters, sort, OFFSET / FETCH, server-side truncation, count with a time limit |
| `src/DatabaseBackupRestoreTool.Data/Explorer/SqlTableEditor.cs` | Parameterized INSERT / UPDATE / DELETE in one transaction with exact-one-row checks and conflict detection |
| `src/DatabaseBackupRestoreTool.Business/Interfaces/IDatabaseExplorerService.cs` | Service contract |
| `src/DatabaseBackupRestoreTool.Business/Models/DatabaseExplorerModels.cs` | Server, database item, table info, page request, row edits, save plan and result, cell validation, row export |
| `src/DatabaseBackupRestoreTool.Business/Services/DatabaseExplorerService.cs` | Permissions and production checks, loading, paging, validation, save planning and saving, backup, history, audit, row export, copy text, SELECT script |
| `src/DatabaseBackupRestoreTool.UI/Forms/DatabaseExplorerForm.cs` / `.Designer.cs` | The page |
| `src/DatabaseBackupRestoreTool.UI/Forms/TableSaveConfirmDialog.cs` / `.Designer.cs` | Save confirmation dialog |
| `src/DatabaseBackupRestoreTool.UI/Navigation/ModuleRequests.cs` | `OpenTableRequest`, `OpenQueryRequest`, `IModuleRequestTarget` |
| `tests/.../Business/DatabaseExplorerServiceTests.cs` | 38 service tests |
| `tests/.../Data/ExplorerSqlTests.cs` | 12 tests of the generated SQL (page, search, filters, edits) |
| `tests/.../Fakes/ExplorerFakes.cs` | Fake browser, page reader, editor, table reader |
| `docs/Phase-13-Database-Explorer-Delivery.md` | This document |

### Modified

| File | Change |
|---|---|
| `src/DatabaseBackupRestoreTool.Common/Security/AppPermission.cs` | `BrowseDatabases` (Viewer), `ViewTableData` and `EditTableData` (Developer) |
| `src/DatabaseBackupRestoreTool.Common/Constants/AuditCategories.cs` | `DatabaseExplorer` |
| `src/DatabaseBackupRestoreTool.Business/Models/SecurityModels.cs`, `Services/AuthorizationService.cs` | Production operations `TableData` (DBA) and `TableDataChange` (DBA and the script-execution policy) |
| `src/DatabaseBackupRestoreTool.Business/DependencyInjection/BusinessServiceCollectionExtensions.cs` | `IDatabaseExplorerService` |
| `src/DatabaseBackupRestoreTool.Data/DependencyInjection/DataServiceCollectionExtensions.cs` | Browser, page reader, table editor |
| `src/DatabaseBackupRestoreTool.Data/Export/ExportQuery.cs` | `BuildPredicate` and `ValueParameter` made reusable, so the explorer's filters are built by the same code as Data Export's |
| `src/DatabaseBackupRestoreTool.UI/DatabaseBackupRestoreTool.UI.csproj` | The new forms |
| `src/DatabaseBackupRestoreTool.UI/Navigation/INavigationService.cs`, `NavigationService.cs` | `NavigateTo(module, request)` |
| `src/DatabaseBackupRestoreTool.UI/Forms/DataExportForm.cs`, `DataImportForm.cs`, `SqlQueryEditorForm.cs` | Accept a table or a script from the explorer |
| `src/DatabaseBackupRestoreTool.UI/Forms/SettingsForm.cs` | `DatabaseExplorer` in the audit category filter |
| `src/DatabaseBackupRestoreTool.UI/Infrastructure/CompositionRoot.cs`, `Navigation/IModuleFormFactory.cs`, `Navigation/ModuleCatalog.cs` | Page registered; current phase 13 |
| `tests/.../Fakes/SecurityFakes.cs` | Production `TableDataChange` follows the script-execution policy |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 13 |

## 3. Project references and NuGet packages

**No new packages and no new project references.** The project references stay UI → Business → Data → Common. The explorer uses `Microsoft.Data.SqlClient` (already referenced) and the Phase 11 export writers.

## 4. SQL

**No schema change: the application database stays at version 12**, and there is no script to run for this phase. Edits and row exports are recorded in the existing `dbo.DataOperation` table through the existing stored procedures (`OperationType = 'TableEdit'` and `'Export'`).

**Target databases** need no objects from the tool. The login of the active connection needs:

| To | Permission |
|---|---|
| See objects, definitions and dependencies | `VIEW DEFINITION` (otherwise SQL Server hides what the login cannot see) |
| View rows | `SELECT` on the table or view |
| Edit rows | `INSERT`, `UPDATE`, `DELETE` on the table |
| Backup before a production save (when the policy requires it) | `BACKUP DATABASE`, as in Phase 6 |

The catalog views used are `sys.databases`, `sys.objects`, `sys.schemas`, `sys.partitions`, `sys.sql_modules`, `sys.parameters`, `sys.sql_expression_dependencies`, `sys.triggers`, `sys.trigger_events`, `sys.extended_properties`, `sys.tables`, `sys.views`, `sys.indexes`, `sys.allocation_units`, plus those of the Phase 11 structure reader.

## 5. Visual Studio configuration

1. Pull the branch. There is nothing new to restore.
2. Build the solution (`Ctrl+Shift+B`). Expected result: 0 errors, 0 warnings.
3. No database deployment is needed: schema v12 from Phase 12 is current.
4. Press F5. **Database Explorer** is in the sidebar under **WORKSPACE**.

No project or solution settings change.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| Credentials | The existing connection manager. The password is DPAPI-protected in memory and in the profile store. Connection strings are never displayed or logged |
| Values in logs, audit and history | **Never.** Search text, filter values, cell values (old and new) and exported values never reach Serilog, the audit log or `dbo.DataOperation`. Only column names, counts, status and the SQL error number are stored. SQL error messages are redacted (`DataValueRedactor`) before they are stored or logged. Verified against SQL Server, see section 9 |
| SQL injection | Object and column names come from the catalog and are quoted (`]` doubled). Search text, filter values, cell values, offset and page size are **typed parameters**. A search for `'; DROP TABLE dbo.Tags; --` returned no rows and dropped nothing |
| Lost updates | Rows are matched on the key plus the rowversion, or the original values. A row changed by someone else stops the save with *changed or deleted by someone else*. Nothing is saved, and the user's edits stay in the grid |
| Partial saves | Impossible: one transaction with `XACT_ABORT ON`; any failure or conflict rolls back every row |
| Production | Viewing rows needs the DBA role. Saving needs the DBA role, the policy switch, the typed database name, and a backup first when the policy requires it. There is a red PRODUCTION banner |
| Automatic execution | None. Scripts sent to the Query Editor are only loaded. SQL INSERT exports are files that are never run |
| Clipboard | Copy only: plain tab-separated text. Paste into the grid is not offered |
| Exported files | They contain the data itself. Store and share them like the database |

## 7. How to use it

1. Connect on **Database Connections**, as before.
2. Open **Database Explorer** (WORKSPACE group). The banner shows the server; the tree lists its databases.
3. Expand a database and its **Tables** folder. Click a table: the **Data** tab shows the first 200 rows; the other tabs show its structure. A view, procedure, function or trigger shows its definition and details.
4. Type in **Search** and press Enter. Or use **Filters…**: add rows (column, operator, value), choose *all* or *any*, and **Apply**. Click column headers to sort, and use the paging buttons to move through the rows.
5. Select rows and use **Copy** (`Ctrl+C`) or **Export Rows…**. **Export Table…** and **Import…** open the Data Export and Data Import pages with this table selected. **Query** opens a `SELECT TOP 1000` in the Query Editor (not run).
6. To change data:
   1. Switch **Edit Mode** on and type in cells (an invalid value turns red), or use **Add Row**, **Delete Rows** and **Set NULL**.
   2. **Save (n)**. For several rows, deletes or production, read the confirmation, tick the box (and type the database name on production), then **Save**.
   3. After a successful save the page is read again. On a conflict or error, nothing is saved and your edits stay.
7. **Discard** drops the pending edits.

## 8. Testing instructions

### 8.1 Unit tests

Test Explorer → Run All. **Expected:** 1,086 tests, all passing on Windows. On non-Windows test runners, the 2 DPAPI tests are skipped.

The 50 new tests cover:

- **Generated SQL** (`ExplorerSqlTests`):
  - the page query uses OFFSET / FETCH with the key appended to the sort and the search as escaped LIKE parameters;
  - filters are combined with AND / OR in parentheses;
  - large types are cut on the server;
  - INSERT / UPDATE / DELETE use typed parameters and quoted names;
  - the match uses the key plus the rowversion, or the original values, and NULL originals use `IS NULL`.
- **Service** (`DatabaseExplorerServiceTests`):
  - server and database list, with production, system and tool databases flagged;
  - permissions per role (Viewer browses only, Developer views and edits test data);
  - production view and edit rules;
  - page requests limited to the maximum size;
  - cell validation for each type and `ReadOnlyReason` for identity, computed, rowversion, truncated values and unsupported types;
  - the save plan: summary, confirmation, warnings for cascades, triggers and temporal tables;
  - blocking errors: missing required values, invalid cells, no key;
  - typed confirmation and backup on production; refusals;
  - conflict and failure results; history and audit with no values;
  - row export; copy text; the SELECT script with quoted names.

### 8.2 SQL Server checks (performed, section 9)

These ran against SQL Server 2022 with the least-privilege application login and scratch databases: `ExplorerTarget`, which has every kind of object, and `ExplorerTarget_Prod`, which is production by its name. Do **not** run the edit tests against a production database.

### 8.3 Manual test plan (Windows)

Use a **test** database with, for example:

```sql
CREATE TABLE dbo.Customers (
  CustomerId int IDENTITY PRIMARY KEY, Name nvarchar(100) NOT NULL, Email varchar(200) NULL UNIQUE,
  Balance decimal(12,2) NOT NULL DEFAULT 0 CHECK (Balance >= -1000), Notes nvarchar(max) NULL, RowVer rowversion);
CREATE TABLE dbo.Orders (OrderId int PRIMARY KEY, CustomerId int NOT NULL
  REFERENCES dbo.Customers (CustomerId) ON DELETE CASCADE, Amount money NOT NULL);
INSERT dbo.Customers (Name, Email, Balance)
  SELECT TOP (1200) CONCAT(N'Customer ', ROW_NUMBER() OVER (ORDER BY (SELECT 1))), NULL, ABS(CHECKSUM(NEWID())) % 500
  FROM sys.all_objects;
UPDATE dbo.Customers SET Notes = REPLICATE(CONVERT(nvarchar(max), N'x'), 5000) WHERE CustomerId = 10;
```

| # | Step | Expected result |
|---|---|---|
| E1 | Open the page | Banner shows the server. Tree: *System Databases* and the user databases; production databases marked |
| E2 | Expand the test database | Folders Tables, Views, Stored Procedures, Functions, Triggers, Schemas with counts |
| E3 | Click `dbo.Customers` | Data tab: 200 rows, *Rows 1–200 of 1,200*. Columns, Primary Keys, Foreign Keys (incoming FK from Orders, ON DELETE CASCADE), Indexes, Constraints, Dependencies and Table Properties filled |
| E4 | **Next**, **Last**, page size 500 | Pages move; the last page shows the remaining rows; no row twice |
| E5 | Row with CustomerId 10 | Notes ends in `…`; the tooltip says the value is cut at 4,000 characters |
| E6 | Search `Customer 11` | Only the matching rows; *(searched/filtered)* |
| E7 | Filters: `Balance between 100 and 200`, Apply; then `CustomerId = abc` | First: only matching rows, counted. Second: refused, *The value is not a whole number* |
| E8 | Click the Balance header twice; Shift+click Name | Sorted descending by Balance, then by Name; glyphs and the sort text update |
| E9 | Select 3 rows, `Ctrl+Shift+C`, paste in Notepad | Header line and 3 tab-separated lines |
| E10 | **Export Rows…** → `.xlsx` | File with the selected rows; recorded in the history |
| E11 | **Edit Mode** on; type `abc` in Balance | Cell red, tooltip *The value is not a number*; Save refused |
| E12 | Change one Name; **Save (1)** | Saved without a dialog; page reloads with the new value |
| E13 | Change 2 names, add a row, delete a row; **Save (4)** | Confirmation: summary, *Deleting a row also deletes its rows in dbo.Orders*, tick required. **Save** → all four applied |
| E14 | Set Balance `-5000` on one row and change another; Save | Fails at that row (CHECK constraint). **Nothing** saved; edits remain |
| E15 | Change a row; in SSMS update the same row; Save | *Row n was changed or deleted by someone else… Nothing was saved* |
| E16 | Edit mode with pending edits, then **Next** | Asked whether to discard the edits |
| E17 | Try to edit CustomerId, RowVer, or Notes of row 10 | Refused with the reason (identity / rowversion / value cut) |
| E18 | Right-click the table: **Script SELECT TOP 1000** | Query Editor opens a new tab with the script; *not run yet* |
| E19 | Right-click: **Export table…** / **Import into table…** | Data Export / Data Import opens with the table selected |
| E20 | Open a view, a procedure, an encrypted procedure | Definition and parameters; encrypted: explanation |
| E21 | Open a table in master | Structure only: *master is a system database…* |
| E22 | Production database as Developer, then DBA | Developer: rows refused. DBA: rows shown, red banner. Saving needs the typed database name, and a backup is taken first when the policy says so |
| E23 | Sign in as a Viewer | Tree and structure tabs work; Data tab says *Your role cannot view table data*; buttons disabled with the reason |
| E24 | Search for a unique word, filter on a value, change a cell; then check the Serilog log, the audit log (Settings → Audit, category DatabaseExplorer) and the recorded history | Column names and counts only. None of the searched, filtered or typed values appear |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build (`dotnet build`, net48) | 0 errors, 0 warnings |
| Unit tests | 1,086 total: 1,084 passed, 2 skipped (DPAPI, Windows only) |
| Data layer against SQL Server 2022 | **18/18 checks passed** (see below) |
| `DatabaseExplorerService` against SQL Server 2022 | **52/52 checks passed** (see below) |
| Regression of earlier phases against SQL Server | See section 9.1 |
| UI | The page was run with a demo data set through the real service, and all 16 pages of the application were visited. A screenshot was taken of each of these: tree and server properties; Data tab with paging; Columns, Foreign Keys, Constraints and Dependencies tabs; search plus filter; edits with an invalid cell; the save confirmation (1 inserted, 3 changed, 1 deleted, cascade warning); view definition; procedure parameters; production banner and production confirmation (typed name, backup); a system database; the hand-offs to Data Export and the Query Editor; the Viewer role |

**Data-layer checks** (`SqlDatabaseBrowser`, `SqlTablePageReader`, `SqlTableEditor` on `ExplorerTarget`):

- **Catalog and definitions:**
  - 19 objects and 5 schemas;
  - the disabled DDL trigger listed as disabled;
  - definitions of a view, procedures, functions and triggers;
  - the encrypted procedure explained;
  - the broken procedure still listed.
- **Paging and filtering:**
  - first page with an estimated total of 1,235;
  - exact last page;
  - a 5,000-character note cut at 4,000;
  - a search containing `%` and `_` matched literally;
  - a filter counted to 30;
  - the geography value as text;
  - a heap paged without a key;
  - a table with `]`, `%` and `[` in its names.
- **Edits:**
  - insert, update and delete committed together on a table with a trigger;
  - a stale original value detected as a conflict;
  - a duplicate key rolled back, leaving the other rows unchanged;
  - an insert with xml and defaults;
  - a rowversion match, and an old rowversion detected as a conflict;
  - a foreign-key violation reported.

**Service checks** (`DatabaseExplorerService` with the real browser, page reader, editor, table reader, export writers, backup service and application database):

- **Server and catalog:**
  - 19 databases; `ExplorerTarget_Prod` flagged production;
  - master, msdb and the tool database refused for rows, with the reason;
  - contents: 9 tables, 2 views, 3 procedures, 3 functions, 1 trigger, 1 database trigger;
  - procedure definition with 2 parameters; encrypted procedure explained;
  - an unknown database reported.
- **Table info:**
  - primary key, rowversion, 3 indexes and the incoming FK of Customers;
  - the cascade note on Customers and the trigger note on Orders;
  - the heap is read-only with the reason; the unique key of Tags is used as its key.
- **Paging:**
  - 200 of 1,236 rows in 18 ms; the last page has 36 rows;
  - row 100's Notes cut at 4,000 characters;
  - sort by Balance descending; a between filter (10 rows, counted 10); search found 1 row;
  - a wrong-type filter value refused; an injection attempt returned no rows and dropped nothing.
- **Validation:** invalid number; NULL in a NOT NULL column; identity, computed, rowversion and truncated cells read-only.
- **Saving:**
  - one change saved without confirmation (match *PrimaryKey+RowVersion*);
  - insert, update and delete on Tags in one transaction with confirmation;
  - a CHECK violation on row 2 rolled back row 1 too (*Failed at row 2, Msg 547*);
  - a row changed in between gave a **Conflict** at row 5 and saved nothing;
  - the cascade-delete warning.
- **Roles:**
  - Viewer: rows refused, structure loads;
  - Developer: edits test data, but cannot read or change production rows.
- **Production (DBA):**
  - the plan asks for `ExplorerTarget_Prod` and a backup;
  - a wrong typed name is refused;
  - the change is saved after a verified backup (one new `msdb.backupset` row);
  - with the policy switch off, the save is refused and nothing changes.
- **Export and helpers:**
  - 4 selected rows to CSV, with SHA-256;
  - Tags as an INSERT script, not run;
  - copy with headers; `SELECT TOP (1000)` script with quoted names.
- **History, audit and logs:**
  - 6 `TableEdit` rows: 4 succeeded, 2 failed (the CHECK violation and the conflict). Refused saves never start and are not recorded as edits;
  - 2 `Export` rows;
  - 6 `EditTableData` audit entries (2 failures);
  - **no search text, filter value, cell value or password** in `dbo.DataOperation`, the audit entries or the 34 captured log lines.

Bugs found by these checks and the UI run, and fixed before this delivery:

1. **Loading the tree was cancelled when a table was opened**, because both used the same cancellation token, leaving a database stuck at *Loading…*. Tree loads now have their own token.
2. **The tab control could crash while painting on Mono** after all its pages were removed and added again. Pages are now added and removed one at a time, and the control is never left empty.
3. **The structure tabs of one object kind stayed visible when another kind was selected.** The set of tabs is now chosen per object kind.
4. **The Settings audit filter did not offer the new category.** `DatabaseExplorer` was added.

### 9.1 Regression of earlier phases

All the earlier SQL Server harnesses were run again against the schema v12 database with the Phase 13 code. All passed.

The first run of the Phase 9 harness stopped at its first search: `usp_ExecutionSession_Search` was missing. The harness's last check deliberately drops that procedure to test the *schema version 8 required* message, and its previous run had left it dropped. It was a test-environment problem, not a product regression. Script 008 was run again to restore the procedure (the script is idempotent and the schema stays at version 12). The harness now restores the procedure itself, and it passed twice in a row.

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
| Query Editor (Phase 12) | 51/51 |

## 10. Validation checklist

- [ ] The solution builds with 0 errors and 0 warnings
- [ ] No database script to run; the application reports schema v12 as current
- [ ] Database Explorer appears under WORKSPACE (no longer "Planned")
- [ ] The tree shows the server, system databases, databases, and the Tables, Views, Stored Procedures, Functions, Triggers and Schemas folders
- [ ] Table tabs: Data, Columns, Primary Keys, Foreign Keys, Indexes, Constraints, Dependencies, Table Properties
- [ ] View, procedure, function and trigger definitions and parameters; encrypted modules explained
- [ ] Data is read one page at a time; paging, page size and row counts are correct
- [ ] Search, filters (AND / OR) and multi-column sort; filter values of the wrong type are refused
- [ ] Copy cells (with and without headers), Export Rows, Export Table, Import, Script SELECT
- [ ] Edit mode is explicit; invalid values are flagged; identity, computed, rowversion and cut values are read-only
- [ ] Saving uses one transaction: a failure or a conflict saves nothing and keeps the edits
- [ ] Several rows, deletes and production changes need confirmation; production needs the typed name and, by policy, a backup
- [ ] Viewers see structure only; Developers cannot read production rows; system databases show structure only
- [ ] No search text, filter values, cell values or passwords in the Serilog log, the audit log or `dbo.DataOperation`

## 11. Notes and possible follow-ups

- **Tables without a key** (heaps) are browsable but not editable from the grid. A changed row could not be identified safely. Use an UPDATE in the Query Editor.
- **Tables without a rowversion** are checked against the original values of the changed columns (and of every column for deletes). A concurrent change to another column of the same row is then not detected. A rowversion column gives the strongest check.
- **Large values** (over 4,000 characters) and the types text, ntext, image, sql_variant, hierarchyid, geography and geometry are shown but not edited in the grid.
- **Totals:** without filters, the total comes from the catalog (`sys.partitions`) and is marked *about* while it may be an estimate. With filters, `COUNT_BIG` gets at most 15 s; after that the total is shown as unknown, and paging still works.
- **Paste into the grid** is not offered. Bulk changes belong to Data Import, which validates the whole file first.
- **Mono** was used only for the screenshots in this environment. Windows Forms on .NET Framework 4.8 is the supported target.
