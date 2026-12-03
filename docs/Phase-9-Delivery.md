# Phase 9: Execution logs and reports

**Status:** delivered for review. Phase 10 (security hardening, error handling, full application testing) starts only after approval.

## 1. Scope delivered

| Requirement (section 10 of the specification) | Delivered |
|---|---|
| `ExecutionReportForm` | ✅ One form serves two sidebar modules. **Execution History** (`Ctrl+8`) searches earlier runs. **Reports** (`Ctrl+9`) opens on the latest run, from this session if there is one, otherwise the newest in the history |
| Session ID, server, database, repository, branch, Git commit SHA | ✅ Report header and the **Execution session** section. The history grid shows server / database, and the commit's first 7 characters |
| Start time, end time, total duration | ✅ In the local time zone, shown as "UTC+hh:mm" on every report |
| Total / passed / failed / skipped scripts | ✅ **Results** section, the history grid (passed of total) and the summary line above the tabs |
| Backup status, restore status, overall status | ✅ For example *Succeeded / Failed / Not requested*, with the backup file; the coloured status badge |
| Script name, file path, start/end time, duration, status | ✅ The **Scripts** tab grid, one row per script, coloured by status. Selecting a row shows every value in the detail pane |
| SQL error number, error message, batch number, rows affected | ✅ Columns *SQL error*, *Message* (level, procedure, line and text; "(rolled back)" when the script's transaction was rolled back), *Error batch*, *Batches* ("1 of 2") and *Rows affected* |
| View Report | ✅ Opens the report of the selected run (also on double-click or Enter) |
| Export to PDF / Excel / CSV | ✅ Save dialog with the reports folder and a file name such as `Execution_RecruitmentDB_Test_20261203_060200_6ac443de.pdf`. Optionally opens the file afterwards |
| Export Logs to TXT | ✅ The detailed log alone, with time, level, script number and message |
| View Previous Executions | ✅ In Reports mode it opens Execution History. In Execution History it reads **Show All Executions** and clears the filters |
| DataGridView for history | ✅ Started, server / database, status, passed / total, commit. Filters: script executions or test runs, server, database, status, text, from / to day |
| RichTextBox / log viewer | ✅ The **Log** tab, coloured by level, with a filter (all, warnings and errors, errors only). The **Summary** tab has every field |

Test runs (Phase 8) get the same report: the run, the results, a **Tests** table (category, test, object, script,
start time, duration, status, SQL error, line, expected, actual, message) and a log built from the results.

Runs that are not in the history are listed and reported too:
- the application database is not configured;
- or saving to it failed.

These runs are marked *(not saved)* and come from the current application session.

## 2. Report formats

| Format | Content |
|---|---|
| **PDF** | A4 landscape. Header with title, status badge, subtitle (server / database · repository @ branch (commit)) and the generation time. Fields in two columns, then the scripts/tests table, then the log. Tables repeat their header on each page ("(continued)"), with coloured statuses, zebra rows and right-aligned numbers. Footer: product, generation time, "Page n of N". Standard PDF fonts (Helvetica, Courier): no fonts are embedded |
| **Excel (.xlsx)** | Sheet **Report** with all fields. One sheet per table, with a frozen header row, an AutoFilter, real numbers, dates as Excel dates in the report's time zone and durations in seconds. A **Log** sheet. Values are always stored as text or numbers, never as formulas |
| **CSV** | The scripts/tests table, one row per script. Leading columns repeat the session ID, server, database and commit, so files from several runs can be combined. UTF-8 with BOM, CRLF, RFC 4180 quoting. Dates are ISO 8601 with their offset; durations are seconds. Text starting with `= + - @` gets a leading `'`, so it is not read as a formula (CSV injection) |
| **TXT** | The whole report: aligned fields, fixed-width tables (up to 200 characters; long values wrap) and the log |
| **TXT (logs)** | Header and the log only |

## 3. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/008_Phase9_Reporting.sql` | Schema v8: 2 search procedures, filter values, LIKE-escaping function, 2 indexes |
| `src/…Common/Reporting/ReportDocument.cs` | The format-independent report: fields, tables (columns with kind and weight, rows with tone), log, CSV context |
| `src/…Common/Reporting/ReportFormatting.cs` | Display and machine formats, time zones, safe file names, XML-safe text |
| `src/…Common/Reporting/PdfReportWriter.cs`, `PdfFontMetrics.cs` | PDF writer: layout, pagination, text wrapping with font metrics, FlateDecode, cross-reference table |
| `src/…Common/Reporting/XlsxReportWriter.cs` | SpreadsheetML workbook with styles, frozen panes, filters, typed cells |
| `src/…Common/Reporting/CsvReportWriter.cs`, `TextReportWriter.cs` | CSV and text writers |
| `src/…Common/Models/HistoryModels.cs` | Search criteria and filter values |
| `src/…Business/Models/ReportModels.cs` | History query, entries, search result, report |
| `src/…Business/Services/ReportBuilder.cs` | Builds the execution and test-run reports and the history rows |
| `src/…Business/Services/ReportService.cs`, `Interfaces/IReportService.cs` | Search (history plus this session), reports, latest run, export with audit |
| `src/…UI/Forms/ExecutionReportForm.cs` (+ `.Designer.cs`) | The Execution History and Reports page |
| `tests/…/Common/ReportWritersTests.cs`, `Business/ReportBuilderTests.cs`, `Business/ReportServiceTests.cs`, `Fakes/ReportFakes.cs` | 81 new tests, test doubles and sample reports |
| `docs/Phase-9-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Data/Repositories/ExecutionHistoryRepository.cs`, `TestRunRepository.cs` | `SearchSessionsAsync`, `GetFilterValuesAsync`, `SearchAsync`, with shared parameter handling (blank → NULL, text ≤ 200 characters, Top 1–2000) |
| `src/…Business/Services/ScriptExecutionService.cs`, `Models/ExecutionModels.cs` | The result keeps the backup/restore status, user, machine and version, so an unsaved run has a complete report |
| `src/…Business/Services/TestingService.cs`, `Interfaces/ITestingService.cs`, `Models/TestingModels.cs` | `LastResult`, the plan, user, machine and version on the result |
| `src/…UI/Controls/SqlRtfRenderer.cs` | Report summary and log rendering |
| `src/…UI/Models/StatusPresentation.cs` | Running and Interrupted statuses |
| DI registrations, `ModuleCatalog.cs`, `IModuleFormFactory.cs`, `CompositionRoot.cs`, `*.csproj`, `AppConstants.cs`, `Directory.Build.props`, `Deploy-ApplicationDatabase.cmd` | Report page and service, phase 9, schema version 8, version `1.0.0-phase9`, `System.IO.Compression` reference |
| `tests/…/Fakes/ExecutionFakes.cs`, `TestingFakes.cs`, `Business/ScriptExecutionServiceTests.cs`, `TestingServiceTests.cs` | Search support in the fakes; 2 tests for the last result |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 9 status, schema v8, reporting design, permissions |

## 4. NuGet packages

**None added.** The architecture planned PDFsharp-MigraDoc, ClosedXML and CsvHelper. The reports contain fields,
tables, text and colours only, so the four writers were written in `Common/Reporting` instead:
- PDF 1.4 with the standard fonts;
- Office Open XML through the framework's `System.IO.Compression`;
- RFC 4180 CSV.

This adds no assemblies, licences or binding-redirect conflicts to the .NET Framework 4.8 deployment. The new
framework reference is `System.IO.Compression` in the Common project.

## 5. SQL (schema version 8)

Run `Deploy-ApplicationDatabase.cmd` again, or run `008_Phase9_Reporting.sql` in SSMS. It requires version 7 and is idempotent.

| Object | Purpose |
|---|---|
| `usp_ExecutionSession_Search` | Sessions newest first. Server and database match exactly (case-insensitive). Status. Period `[@FromUtc, @ToUtc)`. Text in the repository, branch, commit, user, session ID, status message, or a script name or path. `@Top` 1–2000 (default 200) |
| `usp_TestRun_Search` | The same for test runs; the text also matches test names, scripts and object names |
| `usp_History_GetFilterValues` | Servers and databases that have history (two result sets), for the filter lists |
| `dbo.ufn_LikeContains` | `'%text%'` with `[`, `%` and `_` escaped, so a search for `50%_off` finds only that text |
| `IX_TestRun_StartedUtc`, `IX_ScriptExecution_Session` | Support the newest-first lists and the script-name search |

`DbToolApplication` gets EXECUTE on the three procedures; it still has no table permissions. The search text is a
parameter and is never concatenated into SQL. Reports are built from `ExecutionSession`, `ScriptExecution`,
`ExecutionLogEntry`, `TestRun` and `TestCaseResult` through the existing `usp_ExecutionSession_Get` / `usp_TestRun_Get`.

## 6. How to use it

1. Run scripts (SQL Scripts) or tests (Script Testing), then open **Reports**: the latest run is shown.
2. Or open **Execution History**:
   - choose **Script executions** or **Test runs**;
   - filter by server, database, status, text or days;
   - click **Search**.
3. Double-click a run, or select it and click **View Report**.
   - **Summary** shows every field.
   - **Scripts** / **Tests** list each item; select one for its details.
   - **Log** shows the detailed log, filtered by level.
4. Export with **Export to PDF / Excel / CSV** or **Export Logs to TXT**. Tick **Open after export** to open the
   file with its default program.

## 7. Security and safety notes

| Topic | Measure |
|---|---|
| Secrets | Reports are built from history records, which hold names, paths, counts and messages only. Passwords, tokens and connection strings are never part of a report, a log line or the audit entry |
| Audit | Each view and export is recorded (category *Report*: kind, ID, format and **file name only**, not the folder). Failed exports are recorded as failures |
| SQL injection | Search values are parameters. LIKE wildcards are escaped in the database. The text is trimmed and limited to 200 characters |
| Least privilege | The application login can only EXECUTE the procedures. The SQL checks confirmed that a direct `SELECT` is denied (error 229) |
| Spreadsheet injection | CSV text starting with `= + - @` (or tab or CR) gets a leading `'`. Excel cells are never formulas |
| File writing | The whole file is produced in memory first, so a failure never leaves a half-written report. A file open in another program gives "close it and try again" |
| Read-only | The report pages never connect to target servers and change nothing except the "report viewed" workflow step |
| Untrusted text in reports | Script names, SQL messages and log text are escaped for PDF (`\(`, `\)`, `\\`), XML (control characters removed) and RTF |

## 8. Testing instructions

### 8.1 Unit tests
Test Explorer → Run All. **Expected:** 640 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover:
- **CSV:**
  - BOM, header and context columns, ISO dates and durations;
  - quoting of commas and quotes;
  - formula prefixing, with negative numbers left alone;
  - a report without a table.
- **TXT:**
  - header, fields, table and log;
  - the log-only form;
  - table width;
  - widest-column shrinking that never splits a header word;
  - wrapping long paths after `/`.
- **XLSX:**
  - package parts and sheet names;
  - frozen header, AutoFilter and its defined name;
  - typed cells (numbers, dates as serials, durations in seconds);
  - no formulas;
  - invalid XML characters removed;
  - column names (A, Z, AA, ZZ, AAA).
- **PDF:**
  - header, `%%EOF` and every cross-reference offset;
  - pagination with "Page n of N" and "(continued)";
  - escaping;
  - the zlib stream (header check bits, inflate, Adler-32);
  - path wrapping, line limits with an ellipsis;
  - Windows-1252 encoding.
- **Report builder:**
  - all required session fields;
  - the scripts table with the error, batch, rows affected and the rollback note;
  - skipped scripts;
  - log levels and sources;
  - file name;
  - production marking;
  - an empty session;
  - test-run tables and logs;
  - history entries;
  - unsaved results;
  - labels;
  - no connection secrets in the output.
- **Report service:**
  - local days → UTC range, including the last day;
  - blank filters and the limit;
  - validation;
  - newest first, truncation;
  - unsaved runs listed once and filtered like the database;
  - no application database;
  - missing schema 8;
  - test-run search;
  - merged filter values;
  - stored, unsaved and unknown reports;
  - latest run;
  - default file names;
  - export in every format with the folder created and audit by file name;
  - a locked file;
  - marking a report as viewed.
- **Services:** the last execution and the last test run are kept for the reports; a refused run is not.

### 8.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| R1 | Deploy schema v8, start | Dashboard *App DB: Ready*, schema *Version 8* |
| R2 | Execute a few scripts where one fails (SQL Scripts), then open **Reports** | The latest session is shown with the PARTIAL SUCCESS / FAILED badge, all fields and the summary line |
| R3 | **Scripts** tab: select the failed script | SQL error number, message with level/line, error batch, batches "1 of 2", duration |
| R4 | **Log** tab: choose *Errors only* | Only the error lines, in red |
| R5 | **View Previous Executions** | Execution History with every session, newest first |
| R6 | Filter by database, status *Failed*, a text such as part of a script name, and a day range | Only matching sessions; "*n* execution sessions" |
| R7 | Search for `';DROP TABLE x;--` and for `50%` | No error and no matches (unless such text exists) |
| R8 | **Test runs**, open a run | Tests table with expected/actual and the test log |
| R9 | **Export to PDF**, tick *Open after export* | The PDF opens: header, fields, table with coloured statuses, log, page numbers |
| R10 | **Export to Excel** | Sheets Report / Scripts / Log; header frozen; filters; Start time sortable as a date; durations as numbers |
| R11 | **Export to CSV**, open in Excel | One row per script; `=…` messages shown as text |
| R12 | **Export Logs to TXT** | Log only |
| R13 | Export again while the file is open in Excel | "close it and try again" |
| R14 | Clear `AppDatabaseConnectionString`, restart, run a script, open Reports | The run is shown *(not saved)*; the notice says only this session's runs are listed |
| R15 | `SELECT TOP 5 * FROM dbo.AuditLog WHERE Category = 'Report' ORDER BY AuditLogId DESC` | View and Export entries with file names, no folders or secrets |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 640 tests: 638 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v8 deployed to SQL Server 2022, 008 deployed again | ✅ Idempotent |
| Integration checks: real SQL Server 2022 **on Linux**, least-privilege application login, 32 checks | ✅ All passed (below) |
| Regression: Phase 5 (21), Phase 6 (28), Phase 7 (46) and Phase 8 (45) SQL checks on schema v8 | ✅ All passed |
| Exports opened by other tools | ✅ PDF: `pdfinfo`, `pdftotext`, `pdftoppm` (9-page sample, rendering checked); XLSX: `openpyxl` and LibreOffice; CSV: LibreOffice |
| UI under Mono with the real form and services (simulated history) | ✅ History, summary, failed-script details, coloured log, test runs, Reports mode, export through the save dialog: screenshots supplied |

What the integration checks covered:
- **History:** 3 sessions and 2 test runs were written with the existing repositories.
- **Search:**
  - newest first, with every column read back;
  - server (case-insensitive), database (exact), status, period (from inclusive, to exclusive);
  - text in the repository, commit (any case), part of the session ID, a script name and a script path;
  - `50%_off[x]`, `[x]` and `%` matched only the literal text, and `5_%` matched nothing;
  - an injection attempt returned nothing and the table was intact;
  - Top 1; a 500-character text; blank criteria.
- **Details:** scripts with error 2601, error batch and rows affected; the log.
- **Test runs:** newest first, filters, text in test and object names, warning count and isolation.
- **Filter values** came from both histories.
- **Permissions:** a direct `SELECT` by the application login was denied (229).
- **Report service:**
  - a search by local day;
  - the latest run from the history;
  - the report;
  - export in all five formats (PDF structure, 3 worksheets, CSV rows with `2601`, TXT, log only);
  - the audit held file names only, with no passwords;
  - the report step was marked done.
- **Schema 7 database:** "schema version 8 is required. Run 008_Phase9_Reporting.sql".

Findings fixed during verification:
1. **TXT tables squeezed 12 columns into 132 characters.** Script names and headers broke mid-word. Tables may now be 200 characters wide. The widest column shrinks first, a header word is never split, and long paths break after `/`.
2. **Log colours were lost under Mono.** The log was rendered while its tab was hidden. It is now rendered when the **Log** tab is shown, which also avoids building up to 20,000 lines nobody looks at.
3. **Summary values were misaligned under Mono.** Mono's RichTextBox ignores RTF tab stops, so labels are now padded in a fixed-width font. This lines up on Windows too.
4. **History list too narrow.** It was cut off at 1440×900; the card widths, column widths and export-button wrapping were adjusted.
5. **PDF line breaks.** Line breaks inside values printed as `?`, and file paths broke mid-word; both are fixed.

Under Mono on Linux the application cannot open SQL connections, so the screenshots use a simulated history.
The search procedures, repositories and report service were verified against SQL Server 2022 above.
**Please run R1–R15 on Windows.**

## 10. Validation checklist

- [ ] Schema v8 deployed; dashboard **App DB: Ready**
- [ ] Reports opens on the latest run; Execution History lists earlier executions and test runs, newest first
- [ ] Filters (server, database, status, text, days) and **Show All Executions** work
- [ ] The report shows session ID, server, database, repository, branch, commit SHA, start/end time, duration, totals, backup, restore and overall status
- [ ] Each script shows name, path, start/end time, duration, status, SQL error number and message, batch and rows affected
- [ ] The log viewer shows the detailed log, coloured, with a level filter
- [ ] Export to PDF, Excel and CSV, and Export Logs to TXT produce files that open in their programs
- [ ] CSV/Excel never turn text into formulas; reports contain no passwords, tokens or connection strings
- [ ] Views and exports appear in the audit log with file names only
- [ ] Without an application database, this session's runs can still be viewed and exported

## 11. Notes

- **PDF character set:** the PDF uses the standard fonts, so text outside Windows-1252 (for example Chinese or
  Cyrillic names) prints as `?`. Excel, CSV and TXT keep every character. Embedding a Unicode font would need a font
  file in the deployment; this can be added in Phase 10 if needed.
- Backup and restore history keep their own pages (Phases 6 and 7). Their status is part of each execution report.
- The history list shows up to 200 runs per search (Reports mode: 50), with "newest shown; narrow the search for older ones" when there are more.
  The search filters narrow it down.
- **Phase 10:** roles (Viewer, Developer, DBA, Administrator), restrictions per role, error-handling review and full
  application testing.
