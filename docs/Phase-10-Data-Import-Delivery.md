# Phase 10 (extended plan): Data Import

**Status:** delivered for review. This is the first phase of the extended plan (16 phases). Phases 11–16 are planned and appear in the sidebar as "Planned" until they are delivered.

The earlier security phase (`docs/Phase-10-Delivery.md`) is now called the **Security baseline**. All of its features remain in place, and Data Import builds on them: roles, the production policy, the audit log, the error dialog and masking.

## 1. Scope delivered

### 1.1 Section 17 of the specification (Data Import)

| Requirement | Delivered |
|---|---|
| File formats | ✅ Excel `.xlsx` and `.xls` (ExcelDataReader), CSV and other delimited text (delimiter, encoding, quote handling, header row), JSON (array of objects, nested array path), XML (repeating row element, attributes or child elements) and SQL `INSERT ... VALUES` scripts |
| SQL scripts are never executed | ✅ The SQL file is **parsed** with the SQL Server parser (ScriptDom), and only the literal values of `INSERT ... VALUES` statements are read. Every other statement (for example `DROP TABLE`) is ignored and listed in a warning. Expressions such as `GETDATE()` are refused as values |
| Preview | ✅ The first 100 rows, with sheet, row element, JSON path, source table, encoding, delimiter, culture and date format choices |
| Column mapping | ✅ Automatic mapping by name (case-insensitive, ignores spaces and underscores), changeable per column, with **(not imported)**. The target column type, nullability, default, identity and key flags are shown |
| Validation | ✅ Every row is converted to the target type **before** anything is written: types, ranges, length, precision and scale, required columns, dates, XML, GUIDs and binary. Duplicate keys in the file follow the column collation. Keys that already exist in the table are checked too. The result is a report with row numbers and columns, and **no data values** |
| Import modes | ✅ **Insert Only**, **Update Existing**, **Upsert** and **Replace Data**. Replace Data needs a typed confirmation of the table name, and the button turns red |
| Identity handling | ✅ Generate new values, or keep the file's values (`SET IDENTITY_INSERT`, with the seed continuing after the largest value) |
| NULL and default handling | ✅ Empty values become NULL, take the column **DEFAULT** from SQL Server, or count as an error. Columns that are not mapped keep their default |
| Duplicate detection | ✅ In the file (by key, using the column collation) and against the table (the key already exists: skip it or stop) |
| Batch size | ✅ 100–100,000 rows (default 5,000) |
| Transactions with rollback | ✅ **All or nothing** (one transaction, rolled back on any error), or **per batch** (earlier batches stay committed; the message says how many) |
| Validation report | ✅ On screen, and exportable to PDF, Excel, CSV and text |
| Import history | ✅ `dbo.DataOperation` and `dbo.DataOperationIssue` in the application database, searchable on the **History** tab, with result reports in four formats |
| SqlBulkCopy | ✅ The rows go into a `#stage` temp table with SqlBulkCopy. Set-based INSERT, UPDATE or MERGE-style statements then apply them in the chosen transaction |

### 1.2 Safety rules for imports

- **Two-step confirmation.** Validation produces a single-use plan. The import is refused when, since the validation:
  - the file changed (size, time or SHA-256);
  - the table's columns changed;
  - the settings or the connection changed.
- **Previous import detected.** When the same file (same SHA-256) was already imported into the same table, the date, user and status are shown before you confirm.
- **Triggers.** A warning names the enabled triggers that will run for the imported rows.
- **System databases.** `master`, `model`, `msdb`, `tempdb` and the tool's own database are never offered.
- **Production.** Import needs the **DBA** role and follows the existing production policy:
  - "Allow script execution on production" also covers imports;
  - "Require a backup before execution on production" takes a **verified backup** before the import, and a failed backup stops it.
- **One import per table.** An application lock per table (`sp_getapplock`) refuses a second import into the same table from any computer. It runs on an unpooled connection and is released explicitly.
- **Accurate counts.** Inserted, updated and deleted rows come from `ROWCOUNT_BIG()` per statement, so rows written by triggers are not counted.

### 1.3 Privacy (no data values outside the screen)

Values from the file appear only on the screen and in a validation report that the user exports themselves.

- Issue messages describe the problem without the value, for example "The value is not a whole number."
- SQL Server errors that quote values (duplicate key, truncation, conversion) pass through `DataValueRedactor` before they reach the history, audit log, Serilog or the result report. For example: "The duplicate key value is (value hidden)."
- Exceptions are logged as type, redacted message and stack trace.
- The existing `SensitiveDataMasker` still masks passwords and tokens in all log entries.

### 1.4 Roles

| Role | Data Import |
|---|---|
| Viewer | Can open the page, preview files and read history. Cannot import |
| Developer | Can import into non-production databases (`AppPermission.ImportData`) |
| DBA, Administrator | Can also import into production databases, subject to the security policy |

Refusals are audited (category *Security*, action *AccessDenied*), as in the Security baseline.

### 1.5 Architecture integration (section 24 of the specification)

- The sidebar has 16 modules in groups: WORKSPACE, SCRIPTS, DATA, TOOLS, RESULTS and SYSTEM. Ctrl+1..Ctrl+0 open the first ten, Ctrl+Shift+1..6 the others. Data Import is under **DATA**. Data Export, Query Editor, Database Explorer, Schema Compare and Object Manager are shown as planned.
- Import uses the **existing connection manager**: saved profiles, DPAPI passwords and the active connection. It has no separate connection implementation.
- Logging goes through the existing Serilog logger and audit service (new category `DataImport`).
- `dbo.DataOperation` is the **central history** for all data modules. Phases 11–15 add their records to it (OperationType Export, Query, Edit and so on), so one history page can search everything.

## 2. Files

### Created

| File | Purpose |
|---|---|
| `database/ApplicationDatabase/010_Phase10_DataOperations.sql` | Schema v10: data operation history |
| `src/DatabaseBackupRestoreTool.Common/Models/DataImportModels.cs` | Formats, modes, options, source and target table metadata |
| `src/DatabaseBackupRestoreTool.Common/Helpers/DataValueRedactor.cs` | Removes quoted row values from SQL Server error text |
| `src/DatabaseBackupRestoreTool.Data/Import/ImportRowReader.cs` | Common reader contract and base class |
| `src/DatabaseBackupRestoreTool.Data/Import/CsvImportReader.cs` | Delimited text (RFC 4180 quoting, encoding detection) |
| `src/DatabaseBackupRestoreTool.Data/Import/ExcelImportReader.cs` | `.xlsx` and `.xls` through ExcelDataReader |
| `src/DatabaseBackupRestoreTool.Data/Import/JsonImportReader.cs` | JSON arrays of objects, nested paths |
| `src/DatabaseBackupRestoreTool.Data/Import/XmlImportReader.cs` | Repeating XML elements (DTD processing off) |
| `src/DatabaseBackupRestoreTool.Data/Import/SqlInsertImportReader.cs` | Parses `INSERT ... VALUES` literals with ScriptDom, never executes |
| `src/DatabaseBackupRestoreTool.Data/Import/ImportFileReaderFactory.cs` | Chooses the reader by format or extension |
| `src/DatabaseBackupRestoreTool.Data/Import/SqlTableImporter.cs` | Catalog metadata, key checks, applock, SqlBulkCopy staging, set-based apply |
| `src/DatabaseBackupRestoreTool.Data/Repositories/DataOperationRepository.cs` | Stored procedures for the history |
| `src/DatabaseBackupRestoreTool.Business/Models/DataImportModels.cs` | Mapping, validation result, plan, import result, history models |
| `src/DatabaseBackupRestoreTool.Business/Interfaces/IDataImportService.cs` | Service contract |
| `src/DatabaseBackupRestoreTool.Business/Services/DataImportService.cs` | Workflow, authorization, production policy, backup, history, audit |
| `src/DatabaseBackupRestoreTool.Business/Services/ImportValueConverter.cs` | Type conversion and checks per SQL Server type |
| `src/DatabaseBackupRestoreTool.Business/Services/ImportReportBuilder.cs` | Validation and result reports (PDF, Excel, CSV, text) |
| `src/DatabaseBackupRestoreTool.UI/Forms/DataImportForm.cs` and `.Designer.cs` | The Data Import page: Source, Mapping, Validate & Import, History |
| `tests/DatabaseBackupRestoreTool.Tests/Business/DataImportServiceTests.cs` | Service workflow tests |
| `tests/DatabaseBackupRestoreTool.Tests/Business/ImportValueConverterTests.cs` | Conversion tests |
| `tests/DatabaseBackupRestoreTool.Tests/Data/ImportReaderTests.cs` | Reader tests for all six formats |
| `tests/DatabaseBackupRestoreTool.Tests/Common/DataValueRedactorTests.cs` | Redaction tests |
| `tests/DatabaseBackupRestoreTool.Tests/Fakes/ImportFakes.cs` | Fake importer and history repository |
| `docs/Phase-10-Data-Import-Delivery.md` | This document |

### Modified

| File | Change |
|---|---|
| `Directory.Packages.props` | ExcelDataReader 3.7.0 |
| `src/DatabaseBackupRestoreTool.Data/DatabaseBackupRestoreTool.Data.csproj` | ExcelDataReader package; `System.Xml.Linq` reference |
| `database/ApplicationDatabase/Deploy-ApplicationDatabase.cmd` | Runs script 010 |
| `src/DatabaseBackupRestoreTool.Common/Constants/AppConstants.cs` | Expected schema version 10 |
| `src/DatabaseBackupRestoreTool.Common/Constants/AuditCategories.cs` | `DataImport` |
| `src/DatabaseBackupRestoreTool.Common/Security/AppPermission.cs` | `ImportData` (Developer) |
| `src/DatabaseBackupRestoreTool.Business/Models/SecurityModels.cs` | `ProductionOperation.DataImport` |
| `src/DatabaseBackupRestoreTool.Business/Services/AuthorizationService.cs` | Production policy for imports |
| `src/DatabaseBackupRestoreTool.Business/Services/SecurityAdministrationService.cs` | Policy texts mention imports; schema check |
| `src/DatabaseBackupRestoreTool.Business/DependencyInjection/BusinessServiceCollectionExtensions.cs` | Registers `IDataImportService` |
| `src/DatabaseBackupRestoreTool.Data/DependencyInjection/DataServiceCollectionExtensions.cs` | Registers readers, importer and repository |
| `src/DatabaseBackupRestoreTool.UI/Navigation/AppModule.cs`, `ModuleCatalog.cs`, `IModuleFormFactory.cs` | 16 modules in groups; Data Import |
| `src/DatabaseBackupRestoreTool.UI/Infrastructure/CompositionRoot.cs` | Creates `DataImportForm` |
| `src/DatabaseBackupRestoreTool.UI/Forms/MainForm.cs`, `Controls/SidebarButton.cs`, `Theme/AppTheme.cs` | Compact sidebar for 16 modules; Ctrl+Shift+1..6 for modules 11–16; new glyphs |
| `src/DatabaseBackupRestoreTool.UI/Forms/SettingsForm.cs` and `.Designer.cs` | Production policy text covers imports; `DataImport` audit category in the Audit Log filter |
| `tests/DatabaseBackupRestoreTool.Tests/Fakes/SecurityFakes.cs` | The production policy applies to imports |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Extended plan, architecture, installation |

## 3. Project references and NuGet packages

| Project | Package | Version | Licence | Why |
|---|---|---|---|---|
| DatabaseBackupRestoreTool.Data | **ExcelDataReader** (new) | 3.7.0 | MIT | Reads `.xlsx` and `.xls` without Excel or OLE DB installed |

- New framework reference in Data: `System.Xml.Linq`.
- CSV, JSON (Newtonsoft.Json, already used), XML (`System.Xml`), ScriptDom, Microsoft.Data.SqlClient (SqlBulkCopy) and the report exporters were already referenced.
- No new project references.

The project references stay UI → Business → Data → Common. Business has no reference to ExcelDataReader.

## 4. SQL (schema version 10)

Run `Deploy-ApplicationDatabase.cmd` again, or run `010_Phase10_DataOperations.sql` in SSMS. It requires version 9 and is idempotent: running it again changes nothing.

| Object | Purpose |
|---|---|
| `dbo.DataOperation` | One row per operation. It holds: type, server, database, object, file name, size and SHA-256, format, mode, options, row counts, status, duration, message, user and computer. It holds **no data values** |
| `dbo.DataOperationIssue` | Validation issues and the error of an operation: severity, row number, location, column and message (without values) |
| `dbo.DataOperationIssueList` | Table type for saving issues in one call |
| `usp_DataOperation_Start`, `usp_DataOperation_Complete` | Start and finish a record (status, counts, duration, message) |
| `usp_DataOperation_SaveIssues` | Saves up to the first 1,000 issues of an operation |
| `usp_DataOperation_Search` | History search: type, server, database, status, period, literal text (LIKE wildcards escaped), Top 1–2000 (default 200) |
| `usp_DataOperation_Get` | One record with its issues |
| `usp_DataOperation_FindPrevious` | The previous import of the same file into the same table |
| `dbo.SchemaVersion` row | Version 10 |

EXECUTE is granted to `[DbToolApplication]`, as with the earlier procedures. There is still no table access.

**Target databases** need no objects from the tool. The importing login needs:

- `SELECT`, `INSERT`, `UPDATE` and (for Replace Data) `DELETE` on the target table;
- `VIEW DEFINITION`, to read the columns, keys, defaults and triggers;
- `ALTER` on the table only when identity values are kept (`SET IDENTITY_INSERT`).

## 5. Visual Studio configuration

1. Pull the branch. On build, NuGet restores ExcelDataReader 3.7.0 automatically.
2. Build the solution (`Ctrl+Shift+B`). The result should be 0 errors and 0 warnings.
3. Deploy schema v10 (section 4).
4. F5. **Data Import** is in the sidebar under **DATA**.

Nothing else changes in the solution or project settings.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| SQL files | Parsed, never executed. Only literal values are read; other statements are listed and ignored |
| Destructive mode | Replace Data needs the table name typed exactly and a final confirmation. On production a verified backup is taken first when the policy requires it |
| Stale validation | The plan is single-use and is refused when the file, the table's columns, the settings or the connection changed |
| SQL injection | Table and column names come from `sys.tables` and `sys.columns` and are quoted with `QUOTENAME` rules. All values travel through SqlBulkCopy or parameters |
| Concurrency | `sp_getapplock` per table (on another computer as well), unpooled connection, explicit release |
| Production | DBA role, policy switches and backup as for script execution. Refusals are audited |
| Data privacy | No file values in history, audit, logs or result reports. SQL error values are redacted |
| Credentials | The existing connection manager is used (DPAPI). No passwords are shown or logged |
| XML | DTD processing is disabled, and there is no external entity resolution |

## 7. How to use it

1. Connect to the target server on **Database Connections**, as before.
2. Open **Data Import**.
3. **Source:**
   - choose the file; the format is detected from the extension;
   - pick the sheet, delimiter, encoding, culture or row element if needed;
   - check the 100-row preview.
4. **Mapping:**
   - choose the database and table;
   - check the automatic mapping;
   - set columns to *(not imported)* where needed;
   - choose the mode, the key columns (for Update and Upsert), identity handling, empty values, batch size and transaction mode.
5. **Validate & Import:**
   - press **Validate**;
   - fix errors in the file, or choose "skip invalid rows";
   - read the warnings (previous import, triggers, rounding);
   - for Replace Data, type the table name;
   - press **Import** and confirm.
6. The result shows the inserted, updated, deleted and skipped rows. Export the validation or result report if needed.
7. **History:** search earlier imports and export their result reports.

## 8. Testing instructions

### 8.1 Unit tests

Test Explorer → Run All. **Expected:** 796 tests, all passing on Windows (including the 2 DPAPI tests, which are skipped on non-Windows test runners).

New tests cover:

- **Readers:**
  - CSV quoting, delimiters, encodings and header rows;
  - Excel sheets and types;
  - JSON paths;
  - XML attributes and elements;
  - SQL INSERT literals, with other statements ignored ("DROP TABLE" warning) and expressions refused.
- **Conversion:**
  - every SQL Server type, with ranges, length, precision and scale, cultures, date formats and Excel serial dates;
  - messages without values.
- **Service:**
  - system databases and tables per database;
  - automatic mapping;
  - validation (valid, invalid, collation duplicates, required columns, identity, keys);
  - Insert Only, Update Existing, Upsert (including ambiguous keys) and Replace Data with typed confirmation;
  - previous import; SQL DEFAULT;
  - single-use plan; changed file, table, settings or connection;
  - roles and production policy; backup and failed backup;
  - engine errors redacted;
  - history with and without the application database;
  - reports in all formats.
- **Redaction:** duplicate key, truncation and conversion messages.

### 8.2 SQL Server checks (performed, section 9)

These ran against SQL Server 2022 with the least-privilege application login and a scratch target database (`ImportTarget`). Do **not** repeat these tests on a production database.

### 8.3 Manual test plan (Windows)

Use a **test** database with a table such as:

```sql
CREATE TABLE dbo.Customer (
    Id int IDENTITY PRIMARY KEY,
    Code varchar(10) NOT NULL UNIQUE,
    Name nvarchar(50) NULL,
    Balance decimal(10,2) NOT NULL DEFAULT 0,
    Active bit NOT NULL DEFAULT 1);
```

| # | Step | Expected result |
|---|---|---|
| I1 | Import a CSV with Code, Name and Balance, Insert Only | Preview of the rows. Code and Name mapped automatically. "Import completed: N inserted." Active = 1 from the default |
| I2 | Import the same file again | Warning "This file (same content) was already imported…", and existing keys are skipped |
| I3 | Change a Balance to `abc` and validate | Error with the row number and column. The value itself is not shown in the message. Import is disabled until you choose "skip invalid rows" |
| I4 | Upsert with key Code, with one changed and one new row | "1 inserted, 1 updated" |
| I5 | Update Existing with an unknown key | "0 inserted, 1 updated, 1 skipped (no matching record)" |
| I6 | Replace Data | The confirmation needs `dbo.Customer` typed, and the button is red. "N inserted, M deleted first" |
| I7 | `.xlsx`, `.json`, `.xml` and a `.sql` file with INSERTs and a DROP TABLE | All import. The DROP TABLE is listed as ignored and the table still exists |
| I8 | A duplicate on a unique index, with All or nothing | "Everything was rolled back; the table is unchanged." The message says "(value hidden)" |
| I9 | Start a second import into the same table from another PC during a large import | "Another import into dbo.Customer is running…" |
| I10 | Sign in as a Viewer, then as a Developer on a production database | Import is disabled, with the reason; a Developer is refused on production |
| I11 | On production, as a DBA, with "Require a backup" on | A verified backup is taken before the import |
| I12 | History tab | The earlier imports, with status and counts. Result report in PDF, Excel, CSV and text |
| I13 | Open the Serilog log and the audit log | Imports and refusals are there, with no file values and no passwords |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build (`dotnet build`, net48) | 0 errors, 0 warnings |
| Unit tests | 796 total: 794 passed, 2 skipped (DPAPI, Windows only) |
| Schema deployment | Scripts 000–010 deployed to SQL Server 2022. Script 010 was run a second time without changes (idempotent) |
| Data Import against SQL Server 2022 | **37/37 checks passed** (see below) |
| Regression of earlier phases against SQL Server | 21 + 28 + 46 + 45 + 32 + 43 checks, all passed (connections, repositories, execution, backup and restore, testing, history and reports, security) |
| UI | The whole workflow was run in the application with a demo data set; screenshots were taken of each step |

The Data Import checks against SQL Server 2022:

- system and tool databases are not offered;
- table metadata: primary key, identity and the rowversion column excluded;
- Insert Only; column defaults and NULL; decimal, datetime2(3) and bit stored exactly;
- previous import of the same file detected; existing keys skipped or blocking;
- Upsert (unmapped columns kept) and Update Existing (no insert);
- identity values kept, and the seed continues after them;
- All or nothing rolls back on a foreign key error; Per batch keeps the earlier batches;
- SQL error values redacted;
- the lock is released after each import, and a concurrent import is refused;
- the trigger warning; triggers fire; counts ignore rows written by triggers;
- Excel (with a rounding warning), XML, and SQL INSERT files (a DROP TABLE ignored, never executed);
- Replace Data needs the table name, and a verified backup is taken first;
- **performance:** 50,000 rows validated in about 0.7 s and imported in about 1.3 s; an upsert of 50,000 rows in about 1.0 s;
- history search and detail; no values in the history tables;
- result reports in PDF, Excel, CSV and text.

Bugs found by the SQL Server tests and fixed before this delivery:

1. The application lock stayed held by a pooled connection. The importer now uses an unpooled connection and releases the lock explicitly.
2. Trigger rows were counted as imported rows, which could also make an Upsert look ambiguous. Counts now use `ROWCOUNT_BIG()` per statement.
3. SQL Server error messages contained row values. They are now redacted everywhere.
4. The CSV result report was empty when there were no issues. It now contains a summary row.
5. A table changed after validation was compared by reference. It is now compared by its stored column signature.

## 10. Validation checklist

- [ ] The solution builds with 0 errors and 0 warnings; ExcelDataReader is restored
- [ ] Schema v10 deployed; running script 010 again changes nothing
- [ ] Data Import appears under DATA; the planned modules (11–15) show as Planned
- [ ] CSV, Excel (`.xlsx`, `.xls`), JSON, XML and SQL INSERT files preview 100 rows
- [ ] SQL files are never executed; other statements are listed as ignored
- [ ] Mapping is automatic and can be changed; unmapped columns keep their defaults
- [ ] Validation reports errors with row and column, without values, and blocks the import until resolved or skipped
- [ ] Insert Only, Update Existing, Upsert and Replace Data give the expected counts (I1–I6)
- [ ] Replace Data needs the typed table name and a final confirmation
- [ ] All or nothing rolls back completely; Per batch keeps the committed batches
- [ ] Identity: generate new values or keep the file's values
- [ ] A second import into the same table is refused
- [ ] Viewer cannot import; Developer cannot import into production; DBA follows the production policy and backup rule
- [ ] History shows every import; reports export in PDF, Excel, CSV and text
- [ ] No file values, passwords or tokens in the Serilog log, audit log or history

## 11. Notes and possible follow-ups

- **Excel formulas:** cached values are read. A workbook saved by a tool that does not store calculated values shows empty cells for formulas. Open and save it in Excel first.
- **Very large files:** validation reads the whole file once, and the import reads it again from the start, streaming. Memory stays bounded; time grows linearly (about 1.3 s per 50,000 rows on the test server).
- **Issue list:** the first 1,000 issues are stored in the history. The validation report on screen and its export contain all issues.
- **PDF character set:** as in earlier phases, PDF reports use the standard fonts; names outside Windows-1252 print as `?` in PDF only.
- **Next phase:** Phase 11, Data Export. It reuses the connection manager, the central `dbo.DataOperation` history and the report exporters.

## 12. Fixes after review

| Reported | Cause | Fix |
|---|---|---|
| Fatal error when closing the application: `ObjectDisposedException: The CancellationTokenSource has been disposed` in `DashboardForm_Disposed` | Every page is disposed twice at exit: once with the main window (pages are its child controls) and once more by the service container that created it. Windows Forms raises the `Disposed` event on every `Dispose` call. The Dashboard's handler cancelled its refresh token again after it had already disposed it on the first call | `DashboardForm` cleans up only once (`_cleanedUp` flag). The token is cancelled in `try`/`finally` and always disposed, and a refresh is no longer started after the cleanup. The other pages' `Disposed` handlers were reviewed: they only unsubscribe events and cancel tokens that are never disposed, so they are safe to run twice |

Verification: the shutdown was reproduced in the demo application with the earlier code (same exception and stack), then repeated with the fix. The application closes cleanly, both straight away and after opening all 16 pages.
