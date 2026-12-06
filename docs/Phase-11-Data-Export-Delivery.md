# Phase 11 (extended plan): Data Export

**Status:** delivered for review. Phases 12–16 (Query Editor, Database Explorer, Schema Compare, Object Manager, security/performance/testing) are still shown as "Planned" in the sidebar.

Data Export builds on Data Import (Phase 10) and the Security baseline. It uses the same connection manager, roles and production policy, audit log and Serilog logger. It records its history in the same `dbo.DataOperation` table.

## 1. Scope delivered

### 1.1 Section 17 of the specification (Data Export)

| Requirement | Delivered |
|---|---|
| Workflow | ✅ Connection, then database, then schema filter and search, then one or more tables (ticked in a list). For each table: columns, filters, sorting and a preview. Then format, content and folder, then **Check**, then **Export** |
| Formats | ✅ Excel `.xlsx`, CSV (delimiter, encoding, NULL text, formula protection), JSON, XML and SQL `INSERT` scripts |
| Complete table | ✅ All columns, no filter |
| Selected columns | ✅ Tick the columns per table; the order follows the table |
| Filtered records | ✅ Several conditions per table: equal, not equal, greater/less (or equal), between, contains, does not contain, starts with, ends with, is NULL, is not NULL. They are combined with **all** (AND) or **any** (OR). Values are converted to the column type and sent as **parameters**; LIKE wildcards in the value are matched literally |
| Sorting | ✅ Several columns, ascending or descending; the first row sorts first |
| Multiple tables | ✅ Up to 500 tables in one export. Each gets its own file, or one workbook or one script for all of them (Excel and SQL) |
| Structure and data / schema only / data only | ✅ **Data only** (any format). **Structure and data** (for SQL, one script with CREATE TABLE and INSERTs; for other formats, the data file plus a `.schema.sql` script). **Structure only** (a `.schema.sql` script per table; no rows are read) |
| Column headers | ✅ CSV and Excel can include them (default on). JSON and XML always use the column names |
| NULL handling | ✅ CSV: an empty field (or your text, for example `NULL`), while an empty string is written as `""`. JSON: `null`. XML: the element has `xsi:nil="true"`. Excel: an empty cell. SQL: `NULL` |
| Streaming | ✅ Rows are read with `SqlDataReader` (`SequentialAccess`) and written straight to the file, so memory does not grow with the table. On the test server, 200,000 rows went to CSV in 0.6 s and to Excel in 1.2 s |
| Progress | ✅ Table *n* of *m*, rows of the current table (with an estimate from the catalog), total rows, the current file, and a log |
| Total exported records | ✅ Per table and in total, on the **Results** tab and in the report |
| Completion report | ✅ Options, result, tables (rows, filter, duration, files, message), files (size and SHA-256), warnings and log. It can be saved as PDF, Excel, CSV or text |
| SQL INSERT safety | ✅ See section 1.2 |

### 1.2 SQL INSERT scripts

- **Correct escaping.** These rules are applied to every value:
  - identifiers are quoted like `QUOTENAME`, so `]` becomes `]]`;
  - text literals are `N'...'` with `'` doubled;
  - binary is `0x...`;
  - dates are in ISO format inside `CONVERT`, so they do not depend on the language or DATEFORMAT setting;
  - numbers use the invariant culture, and floats round-trip exactly;
  - `GUID`, `bit`, `money` and `datetimeoffset` are handled exactly as well.
- **No injection from data.** A value can never end a literal. Line breaks in text are kept inside the literal. A line inside a text value that starts with `GO` would split the script in sqlcmd and SSMS. Such values are written with `CHAR(13)+CHAR(10)` concatenation, so no line of the script ever starts with `GO` except the batch separators the tool writes.
- **Identity columns.** With *Keep identity values*, the script wraps the inserts in `SET IDENTITY_INSERT ... ON/OFF`, and the identity continues after the largest value. Without it, the identity column is left out and SQL Server generates new values.
- **Columns SQL Server fills itself.** Computed, `rowversion`/`timestamp` and generated-always columns are left out of the INSERT statements, with a comment. CLR types (`geography`, `geometry`, `hierarchyid`) are read as binary and inserted as `0x...`, which converts back exactly.
- **NULL values.** Written as `NULL`.
- **Batches.** You choose the rows per `INSERT` (1–1,000; 1,000 is the SQL Server limit for `VALUES`) and the INSERT statements per `GO` batch.
- **Safe to review.** The script:
  - starts with a header that names the source and says to review it before running;
  - has **no** `USE` statement and **no** `DROP`;
  - sets the session options that filtered indexes, computed-column indexes and xml/spatial methods need (`QUOTED_IDENTIFIER ON` and so on), so it runs the same in SSMS and in sqlcmd, whose default is `QUOTED_IDENTIFIER OFF`.
- **Structure.** CREATE statements run only when the object does not exist (`IF OBJECT_ID(...) IS NULL`). The structure includes:
  - the schema;
  - columns with their collation, always written, so a different default collation on the target cannot change the code page or comparison rules;
  - identity seed and increment;
  - defaults, computed columns, the primary key, unique and check constraints;
  - other indexes, including filtered and included columns;
  - foreign keys after all tables and data, and only when the referenced table exists.
- **Never executed by the tool.** The export only writes files. Running a script is always the user's own action, after review, for example in SSMS or on the **SQL Scripts** page.

### 1.3 Files

- **Names.** Each file is named `{database}.{schema}.{table}_{yyyyMMdd-HHmmss}{extension}`; with *One file for all tables*, `{database}_export_{stamp}`. Structure scripts end in `.schema.sql`. Characters that Windows does not allow are replaced with `_`, and each name part is limited to 60 characters.
- **Existing files.** **Check** lists the files and marks those that already exist. The export refuses to overwrite them unless *Replace existing files* is ticked.
- **No half-written files.** A file is written as `*.partial` and renamed only when it is complete. If a table fails or the export is cancelled, its partial file is deleted. Files already completed for other tables stay, and the result says which.
- **Integrity.** The size and SHA-256 of each file are shown, stored in the history and printed in the report.
- **Folder.** The default is `Documents\Database Exports`. A missing folder is created and noted in the log.

### 1.4 Safety, roles and privacy

| Role | Data Export |
|---|---|
| Viewer | Can open the page, list tables and columns, and read the export history. Cannot preview rows, count or export (`AppPermission.ExportData`) |
| Developer | Can preview and export from non-production databases |
| DBA, Administrator | Can also export from production databases (`ProductionOperation.DataExport`). No policy switch is needed: an export reads and never changes the database |

- System databases (`master`, `model`, `msdb`, `tempdb`) and the tool's own application database are not offered.
- One export at a time per application. The page asks for confirmation before leaving or closing while an export runs.
- **Privacy:**
  - filter values and row values never reach the history, audit log, Serilog log or report;
  - filters are described as `Name contains (value) or Code equal to (value)`;
  - SQL Server errors go through `DataValueRedactor`;
  - the preview and the files are the only places where data appears.
- **Audit:** category `DataExport`, actions *Export* and *AccessDenied*.
- **Reads:** the export reads with the login's normal isolation level (READ COMMITTED). It takes no table locks of its own, and there are no NOLOCK hints, so it never returns uncommitted data.

### 1.5 Architecture integration (section 24)

- Connections come from the existing **connection manager**: the active connection, saved profiles and DPAPI passwords. There is no separate connection implementation.
- Table lists and column metadata reuse the Phase 10 catalog reader (`ISqlTableImporter.ListTablesAsync`/`GetTableAsync`). Structure is read by the new `SqlTableDefinitionReader`, which uses catalog views only.
- History goes to `dbo.DataOperation` with `OperationType = 'Export'`: one record per table, with its file name, format, row count, file SHA-256 and size.
- Reports use the existing report exporters (PDF, Excel, CSV, text).

## 2. Files

### Created

| File | Purpose |
|---|---|
| `database/ApplicationDatabase/011_Phase11_DataExport.sql` | Schema v11: `usp_DataOperation_Complete` stores the file hash and size; `usp_DataOperation_Start` interrupts only older operations (section 4) |
| `src/DatabaseBackupRestoreTool.Common/Models/DataExportModels.cs` | Formats, content, filters, sorting, table selection, file options, progress |
| `src/DatabaseBackupRestoreTool.Common/Models/TableDefinitionModels.cs` | Table structure: columns, constraints, indexes, foreign keys |
| `src/DatabaseBackupRestoreTool.Data/Schema/SqlTableDefinitionReader.cs` | Reads a table's structure from the catalog views |
| `src/DatabaseBackupRestoreTool.Data/Schema/TableScriptGenerator.cs` | CREATE SCHEMA / TABLE / INDEX and foreign keys, safe to run more than once |
| `src/DatabaseBackupRestoreTool.Data/Export/ExportQuery.cs` | Builds the parameterized SELECT (columns, WHERE, ORDER BY) |
| `src/DatabaseBackupRestoreTool.Data/Export/SqlTableExporter.cs` | Preview, count and streaming read (`SequentialAccess`) |
| `src/DatabaseBackupRestoreTool.Data/Export/IExportWriter.cs` | Writer contract, table context, `ExportWriterFactory` |
| `src/DatabaseBackupRestoreTool.Data/Export/CsvExportWriter.cs` | RFC 4180 CSV, delimiter, encoding, NULL text, formula protection |
| `src/DatabaseBackupRestoreTool.Data/Export/JsonExportWriter.cs` | JSON array per table; exact numbers |
| `src/DatabaseBackupRestoreTool.Data/Export/XmlExportWriter.cs` | XML with `xsi:nil`, Base64 for characters XML cannot hold, line breaks kept |
| `src/DatabaseBackupRestoreTool.Data/Export/XlsxExportWriter.cs` | Streaming `.xlsx` writer (sheets per table, continuation sheets, typed cells) |
| `src/DatabaseBackupRestoreTool.Data/Export/SqlInsertExportWriter.cs` | SQL scripts: header, structure, batched INSERTs, identity |
| `src/DatabaseBackupRestoreTool.Data/Export/SqlLiteralFormatter.cs` | T-SQL literals for every type; detection of `GO` lines |
| `src/DatabaseBackupRestoreTool.Data/Export/ExportValueText.cs` | Invariant text for values (CSV, XML, Excel text cells) |
| `src/DatabaseBackupRestoreTool.Business/Models/DataExportModels.cs` | Target, table details, preview, request, plan, results |
| `src/DatabaseBackupRestoreTool.Business/Interfaces/IDataExportService.cs` | Service contract |
| `src/DatabaseBackupRestoreTool.Business/Services/DataExportService.cs` | Workflow, checks, authorization, files, history, audit, logging |
| `src/DatabaseBackupRestoreTool.Business/Services/ExportReportBuilder.cs` | The export report |
| `src/DatabaseBackupRestoreTool.UI/Forms/DataExportForm.cs` and `.Designer.cs` | The Data Export page |
| `tests/DatabaseBackupRestoreTool.Tests/Data/ExportWriterTests.cs` | Literals, writers, round trips through the import readers, query builder, structure scripts |
| `tests/DatabaseBackupRestoreTool.Tests/Business/DataExportServiceTests.cs` | Service workflow tests |
| `tests/DatabaseBackupRestoreTool.Tests/Fakes/ExportFakes.cs` | Fake table reader and structure reader |
| `docs/Phase-11-Data-Export-Delivery.md` | This document |

### Modified

| File | Change |
|---|---|
| `database/ApplicationDatabase/Deploy-ApplicationDatabase.cmd` | Runs script 011 |
| `src/DatabaseBackupRestoreTool.Common/Constants/AppConstants.cs` | Expected schema version 11 |
| `src/DatabaseBackupRestoreTool.Common/Constants/AuditCategories.cs` | `DataExport` |
| `src/DatabaseBackupRestoreTool.Common/Security/AppPermission.cs` | `ExportData` (Developer) |
| `src/DatabaseBackupRestoreTool.Common/Models/DataImportModels.cs` | `DataOperationRecord.InterruptRunningBeforeUtc` |
| `src/DatabaseBackupRestoreTool.Common/Reporting/TextReportWriter.cs` | Text table columns up to 64 characters, so a SHA-256 fits on one line |
| `src/DatabaseBackupRestoreTool.Business/Models/SecurityModels.cs` | `ProductionOperation.DataExport` |
| `src/DatabaseBackupRestoreTool.Business/Services/AuthorizationService.cs` | Production rule for exports (DBA role) |
| `src/DatabaseBackupRestoreTool.Business/Services/DataImportService.cs` | Passes the application start time when a history record starts |
| `src/DatabaseBackupRestoreTool.Business/DependencyInjection/BusinessServiceCollectionExtensions.cs` | Registers `IDataExportService` |
| `src/DatabaseBackupRestoreTool.Data/DependencyInjection/DataServiceCollectionExtensions.cs` | Registers the exporter, structure reader and writer factory |
| `src/DatabaseBackupRestoreTool.Data/Repositories/DataOperationRepository.cs` | Hash and size on completion; `@InterruptRunningBeforeUtc` |
| `src/DatabaseBackupRestoreTool.Data/Import/XmlImportReader.cs` | Decodes XmlConvert names (`Order_x0020_Date`), as the export writes them |
| `src/DatabaseBackupRestoreTool.Data/Import/JsonImportReader.cs` | Numbers with an exponent are read as floating point (see section 9) |
| `src/DatabaseBackupRestoreTool.UI/Navigation/ModuleCatalog.cs`, `IModuleFormFactory.cs` | Data Export delivered (phase 11) |
| `src/DatabaseBackupRestoreTool.UI/Infrastructure/CompositionRoot.cs` | Creates `DataExportForm` |
| `src/DatabaseBackupRestoreTool.UI/Forms/SettingsForm.cs` | `DataExport` in the Audit Log category filter |
| `tests/DatabaseBackupRestoreTool.Tests/Fakes/ImportFakes.cs` | History search filters by operation type |
| `tests/DatabaseBackupRestoreTool.Tests/Common/ReportWritersTests.cs` | Column cap 64 |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 11, schema version 11 |

## 3. Project references and NuGet packages

**No new packages and no new project references.** The writers use only the .NET Framework:

- `.xlsx` is written as Office Open XML with `System.IO.Compression` (`ZipArchive`) and `XmlWriter`; there is no Excel and no third-party library;
- JSON uses Newtonsoft.Json, which is already referenced;
- XML uses `System.Xml`.

The project references stay UI → Business → Data → Common. Microsoft.Data.SqlClient, Serilog, ScriptDom and ExcelDataReader (import) are unchanged.

## 4. SQL (schema version 11)

Run `Deploy-ApplicationDatabase.cmd` again, or run `011_Phase11_DataExport.sql` in SSMS. It requires version 10. It is idempotent: running it again changes nothing.

| Object | Change |
|---|---|
| `usp_DataOperation_Complete` | New optional parameters `@FileSha256` and `@FileSizeBytes`. An export knows the hash and size of its file only at the end. NULL keeps the values given at the start, which is what imports do |
| `usp_DataOperation_Start` | New optional parameter `@InterruptRunningBeforeUtc`, the time the calling application instance started. Only *Running* records of the same user and computer that started **before** it are marked *Interrupted*, because those were left behind by an application that ended. Records of the running instance are left alone: the other tables of a multi-table export, or an import running at the same time. NULL keeps the version 10 behaviour |
| `dbo.SchemaVersion` row | Version 11 |

EXECUTE stays granted to `[DbToolApplication]`, and there is still no table access. The tables do not change; exports use the existing columns (`RowsReturned`, `SourceName`, `SourceFormat`, `FileSha256`, `FileSizeBytes`, `Details`).

**Source databases** need no objects from the tool. The exporting login needs:

- `SELECT` on the exported tables;
- `VIEW DEFINITION`, for the columns and, for structure exports, the constraints, indexes and foreign keys.

## 5. Visual Studio configuration

1. Pull the branch. Nothing new needs to be restored.
2. Build the solution (`Ctrl+Shift+B`). The result should be 0 errors and 0 warnings.
3. Deploy schema v11 (section 4). The application checks the version at start and reports a mismatch.
4. F5. **Data Export** is in the sidebar under **DATA**.

No project or solution settings change.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| SQL injection | Table and column names come from the catalog, and are quoted with `QUOTENAME` rules. Filter values are typed parameters (`@p0`…). LIKE patterns escape `%`, `_` and `[` |
| Generated scripts | Escaped literals; no `USE` and no `DROP`; CREATE statements guarded; no line can start with `GO` except the tool's own separators. **Never executed by the tool** |
| Spreadsheet formulas | CSV *Protect formulas* puts `'` before text that starts with `=`, `+`, `-`, `@`, a tab or a CR. Excel cells are always typed values (inline strings), never formulas |
| Production | Exports need the DBA role. Refusals are audited |
| Data privacy | No filter values or row values in history, audit, logs or reports. SQL error values are redacted |
| Files | Partial files are never left behind; existing files are not overwritten without the option; SHA-256 recorded |
| Credentials | The existing connection manager (DPAPI). Connection strings are never logged or displayed |
| System databases | Not offered, and the service refuses them too |

## 7. How to use it

1. Connect on **Database Connections**, as before.
2. Open **Data Export** (DATA group).
3. **1. Database and tables:**
   - choose the database;
   - optionally filter by schema or search by name;
   - tick the tables (*All* / *None*).
4. **2. Columns, filters and preview.** Select a table in the list.
   - *Columns*: untick the columns you do not want.
   - *Filters and sorting*:
     - add conditions (column, operator, value, and a second value for *between*);
     - choose whether rows must match **all** or **any** of them;
     - add sort columns.
   - *Preview* shows the first 1,000 rows and the SELECT statement, with parameters in place of the values. *Count rows* counts the matching rows.
5. **3. Format and destination:**
   - choose the format and the content (data only, structure and data, structure only), then the folder;
   - optionally tick *One file for all tables* (Excel and SQL) and *Replace existing files*;
   - set the format options: CSV delimiter, encoding and NULL text; *Protect formulas*; *Indented* (JSON/XML); *Keep identity values*, rows per INSERT and INSERTs per batch (SQL).
6. Press **Check**. The **Files** tab shows each file that will be written, problems that must be fixed, and warnings.
7. Press **Export** and confirm. The **Export log** tab shows the progress, and **Cancel** stops the export.
8. **Results:**
   - shows rows per table, the files with their size and SHA-256, and the warnings;
   - *Open folder* shows the files;
   - *Report...* saves the completion report.
9. **Export history:** search earlier exports; double-click a row for its details.

## 8. Testing instructions

### 8.1 Unit tests

Test Explorer → Run All. **Expected:** 839 tests, all passing on Windows. On non-Windows test runners, the 2 DPAPI tests are skipped.

New tests cover:

- **Literals:** every type, culture independence, `GO` lines.
- **CSV:**
  - quoting, delimiter, encodings including windows-1252;
  - formula protection;
  - a round trip through the import reader.
- **JSON and XML:**
  - exact numbers;
  - XML encoding and Base64;
  - line breaks kept;
  - round trips, including floats with exponents.
- **Excel:**
  - package parts, sheet names, cell escaping;
  - CR kept;
  - date/times more precise than a millisecond as text;
  - continuation sheets.
- **SQL scripts:**
  - batches, identity, computed columns;
  - comments that cannot break out;
  - session options;
  - no `USE`.
- **Query builder:** filters, LIKE escaping, sorting.
- **Structure scripts:** constraints, indexes, foreign keys, collation always written, unsafe collation names refused.
- **Service:**
  - target databases and refusals; plan file names; single file;
  - problems listed without filter values; option checks; line breaks in names;
  - roles and the production DBA rule;
  - CSV export with history and hash; filter values never in logs, history, audit or report;
  - SQL structure and data; structure only; replacing files;
  - a failing table gives *PartiallyCompleted*; cancel;
  - Excel single file; no application database;
  - preview and count; report; one export at a time; safe file names;
  - history records only interrupt operations older than the application.

### 8.2 SQL Server checks (performed, section 9)

These ran against SQL Server 2022 with the least-privilege application login, a scratch source database (`ExportSource`) and scratch replay databases. Generated scripts were run with sqlcmd, as a user would run them after review. Do **not** run destructive tests against a production database.

### 8.3 Manual test plan (Windows)

Use a **test** database with, for example:

```sql
CREATE TABLE dbo.Customer (
    Id int IDENTITY(100,5) PRIMARY KEY,
    Code varchar(10) NOT NULL UNIQUE,
    Name nvarchar(50) NULL,
    Balance decimal(18,4) NOT NULL DEFAULT 0,
    Created datetime2 NULL,
    Note nvarchar(max) NULL);
INSERT dbo.Customer (Code, Name, Balance, Created, Note) VALUES
    ('A1', N'Ann O''Neil', 10.5, SYSDATETIME(), N'line1' + CHAR(13) + CHAR(10) + N'line2'),
    ('B2', NULL, 0, NULL, N'=1+2'),
    ('C3', N'Zoë', -1, '1753-01-01', N'');
```

| # | Step | Expected result |
|---|---|---|
| E1 | Tick `dbo.Customer`, CSV, data only, **Check**, **Export** | One file `{db}.dbo.Customer_{stamp}.csv`. 3 rows. NULLs are empty fields, and the empty Note is `""`. The Note with a line break is quoted. Size and SHA-256 shown |
| E2 | Untick *Created*; filter *Name is not NULL*; sort *Balance* descending; **Preview**, **Count rows** | Preview of 2 rows, A1 first. The SELECT shows `@p0`-style parameters only where a value is used. Count = 2 |
| E3 | Filter *Note contains* `%` | 0 rows: `%` is matched literally |
| E4 | JSON, XML and Excel, data only | Files open in an editor or Excel. JSON numbers are exact, NULL is `null`. XML NULL has `xsi:nil="true"`. Excel: typed cells, dates as dates |
| E5 | SQL INSERT, **Structure and data**, *Keep identity values* | Script with CREATE TABLE (guarded), `SET IDENTITY_INSERT`, then INSERTs. Run it in SSMS against an **empty test** database: the table is created with identity (100,5), constraints and the same rows. The next insert gets Id 115 |
| E6 | Run the same script again | It fails on duplicate keys only. Nothing is dropped or changed |
| E7 | SQL INSERT without *Keep identity values* | No IDENTITY_INSERT. The Id column is left out |
| E8 | **Structure only** | Only `.schema.sql` files are written; no rows are read |
| E9 | Export again to the same folder with the same stamp | **Check** lists the files as existing. **Export** is refused until *Replace existing files* is ticked |
| E10 | Export a large table (e.g. 1 million rows) and press **Cancel** half-way | "The export was cancelled". No `.partial` file left. The history shows *Cancelled* |
| E11 | Sign in as a Viewer, then as a Developer on a production database | Viewer: preview and export are disabled, with the reason. Developer is refused on production; DBA is allowed |
| E12 | **Export history**, then **Report...** | Every exported table with format, status and rows. The report exports in PDF, Excel, CSV and text |
| E13 | Open the Serilog log and the audit log | Exports and refusals are there. No filter values, no row values, no passwords |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build (`dotnet build`, net48) | 0 errors, 0 warnings |
| Unit tests | 839 total: 837 passed, 2 skipped (DPAPI, Windows only) |
| Schema deployment | Scripts 000–011 deployed to a new SQL Server 2022 instance. Script 011 was run again with no changes (idempotent) |
| Data Export against SQL Server 2022 | **50/50 checks passed** (see below) |
| Regression of earlier phases against SQL Server | See section 9.1 |
| UI | The whole workflow was run in the application with a demo data set, through the real service and writers. A screenshot was taken of each step: columns, filters, preview, plan, results, log, CSV options, history |

The Data Export checks against SQL Server 2022 used a source table with:

- identity (100,5);
- varchar, nvarchar(max) with CR LF, Unicode text with emoji, an empty string and NULLs;
- decimal(18,4), float extremes (`1.79E+308`, `-2.5E-300`), datetime2(7) (`9999-12-31 23:59:59.9999999`), date `0001-01-01`, datetimeoffset;
- bit, uniqueidentifier, varbinary(max) (5,000 bytes), a computed column and rowversion;
- a filtered index, a check constraint, defaults, a unique constraint and a foreign key.

There were also `sales.[Order Lines]` (spaces, money, smallint), a table with `geography` and `hierarchyid`, a table named `[We]]ird Name]` with columns `[Col]]1]`, `[Sel ect]` and `[GO]`, and a 200,000-row table. The checks:

- system databases and the tool's database are refused; tables are listed with row counts;
- preview SQL is parameterized; `%` is matched literally; OR filters match the SQL count; sorting; Unicode filters;
- every format (CSV, JSON, XML, Excel, SQL) for 5 tables: files complete, no `.partial` left, SHA-256 and size equal to the file, **one history record per table** with hash, size and rows;
- **round trips** through the Data Import service into a copy table, compared column by column with `EXCEPT`:
  - CSV, JSON, XML and Excel: all 13 data columns identical;
  - the empty string reads back as NULL from CSV (importer option) and Excel (Excel limitation); see section 11;
- SQL **structure and data** in one script, run with sqlcmd (without `-I`) in an empty database with a **different default collation**:
  - all rows identical, including geography and hierarchyid;
  - identity values kept, and the next identity is 125;
  - seed/increment, computed column, check, default and unique constraints, the filtered index and **trusted** foreign keys are all present;
  - running it again fails on duplicate keys only;
- the data-only script for the oddly named table runs, and the data is identical;
- structure-only scripts run, and create empty tables with their foreign key;
- selected columns with filters, without identity values; the filter value is not in the history, log or report;
- **200,000 rows** streamed to CSV in 0.6 s (9.4 MB, 102 progress reports) and to Excel in 1.2 s (6.0 MB);
- **cancel** at 20,000 rows: status Cancelled, no file left, history *Cancelled*;
- history search; reports in PDF, Excel, CSV and text.

Bugs found by these tests and fixed before this delivery:

1. **History records of a multi-table export were marked *Interrupted*.** Starting a record marked every other *Running* record of the same user and computer as interrupted, including the other tables of the same export, so their hash and size were lost. An import running at the same time on the Import page would have been affected too. Fixed in schema v11 (`@InterruptRunningBeforeUtc`, section 4); imports pass it as well.
2. **Scripts with a filtered index failed in sqlcmd** (`QUOTED_IDENTIFIER`). The script header now sets the required session options.
3. **Collation of character columns was left out** when it equalled the source database's default. The table then took the target's default, which can change the code page of `varchar` data. The collation is now always written.
4. **XML lost CR in CR LF** (XML readers normalize line breaks). Line breaks are now written as character references.
5. **Excel lost CR in CR LF, and sub-millisecond times.** CR is written as `_x000D_`, as Excel does. Date/times with more precision than a millisecond are text cells, with a warning, as numbers over 15 digits already were.
6. **Import (Phase 10): tiny JSON floats became 0.** `-2.5E-300` was read as a decimal, which silently rounds it. JSON numbers with an exponent are now read as floating point.
7. On non-Windows test runners, `Path.GetInvalidFileNameChars` lists only `/`. The safe file name rule now always uses the Windows set.

### 9.1 Regression of earlier phases

All the earlier SQL Server harnesses were run again against the schema v11 database, and all passed. The Phase 10 import harness also ran with the changed `usp_DataOperation_Start`.

| Area | Checks |
|---|---|
| Connections and repositories (Phases 2–4) | 21/21 |
| Backup (Phase 6) | 28/28 |
| Restore (Phase 7) | 46/46 |
| Script testing (Phase 8) | 45/45 |
| History and reports (Phase 9) | 32/32 |
| Security baseline | 43/43 |
| Data Import (Phase 10) | 37/37 |

## 10. Validation checklist

- [ ] The solution builds with 0 errors and 0 warnings
- [ ] Schema v11 deployed; running script 011 again changes nothing
- [ ] Data Export appears under DATA (no longer "Planned")
- [ ] Tables can be ticked, filtered by schema and searched; columns, filters and sorting per table
- [ ] Preview shows up to 1,000 rows and the parameterized SELECT; *Count rows* matches
- [ ] Excel, CSV, JSON, XML and SQL INSERT files are written for one and for several tables, and in one file (Excel and SQL)
- [ ] Data only, structure and data, and structure only
- [ ] NULLs and empty strings are written as described in section 1.1
- [ ] SQL scripts: escaped literals, identity handled, no USE or DROP, guarded CREATE statements; they run in SSMS on an empty test database (E5–E7)
- [ ] Existing files are not replaced without the option; no `.partial` files after an error or cancel
- [ ] Progress, total rows, results with SHA-256, and a completion report in four formats
- [ ] Viewer cannot preview or export; Developer cannot export from production; DBA can
- [ ] History shows each exported table; the import history still works (records of a running import are not interrupted)
- [ ] No filter values, row values, passwords or tokens in the Serilog log, audit log or history

## 11. Notes and possible follow-ups

- **Empty string and NULL in CSV and Excel.** The export keeps them apart in CSV (`""` vs an empty field). The Data Import page treats empty fields as NULL (or as the column default), so `''` comes back as NULL. Excel has no way to tell an empty text cell from a blank one. Use JSON, XML or SQL when that difference matters.
- **Excel limits.** A sheet holds 1,048,576 rows; longer tables continue on further sheets with a warning. Cells hold 32,767 characters; longer text is cut, with a warning. Numbers over 15 digits and sub-millisecond times are text cells so that they stay exact.
- **Consistency across tables.** Each table is read by its own SELECT under READ COMMITTED. For a consistent snapshot of several tables of a busy database, export from a database snapshot or a restored copy (Phase 7).
- **Structure scripts** cover tables: columns, keys, constraints, indexes and foreign keys. Triggers, permissions, partitioning and full-text indexes are not scripted.
  - The script and the Columns tab list a note when the table uses alias types (scripted with the base type), typed XML columns (scripted untyped), or system versioning (the period columns become ordinary columns).
  - Notes are also listed for memory-optimized tables (scripted disk-based) and for columnstore, XML, spatial or hash indexes (not scripted).
  - Schema Compare (Phase 14) and the Object Manager (Phase 15) will cover other objects.
- **PDF character set:** as before, PDF reports use the standard fonts; names outside Windows-1252 print as `?` in the PDF only.
- **Next phase:** Phase 12, Query Editor. It reuses the connection manager, the `dbo.DataOperation` history (`OperationType = 'Query'`) and the export writers, to save query results.
