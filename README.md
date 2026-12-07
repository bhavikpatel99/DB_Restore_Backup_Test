# Database Backup, Restore & SQL Script Testing Tool

A Windows Forms desktop application (C#, .NET Framework 4.8) for developers and DBAs. You can:

1. connect to SQL Server (connections tested and saved securely)
2. pick a GitHub repository, branch and script folder
3. download the SQL scripts into a local folder
4. back up the target database
5. run selected scripts or Run All, with live progress
6. restore backups, preferably to a separate test database
7. test database objects
8. produce execution reports (PDF, Excel, CSV, TXT)
9. import Excel, CSV, JSON, XML and SQL INSERT files into a table
10. export data, write and run queries, browse and compare databases, manage database objects (Phases 11–13 delivered; 14–15 planned)

> **Status: the plan was extended to 16 phases. Phases 1–13 are delivered; Phase 13 (Database Explorer) is the latest.**
> - Phase 1: architecture, infrastructure, dashboard.
> - Phase 2: SQL Server connections. Test Connection, Make Connection, saved profiles with
>   DPAPI-protected passwords, switching between profiles, production detection.
> - Phase 3: GitHub repository, branch and script-folder selection, with private repository support,
>   a folder tree with `.sql` counts, commit SHA and refresh.
> - Phase 4: download of the SQL scripts into `DatabaseScripts\<Repository>\<Branch>\`, verified
>   by Git blob SHA. Preview, search, selection, comparison with the repository, and local changes
>   that are never overwritten without confirmation. Nothing is executed.
> - Phase 5: execution engine. Run Selected / Run All after a review with explicit confirmation, GO batches,
>   configurable order, Stop on First Failure / Continue on Failure, optional transaction per script,
>   Stop Execution, live status and log, execution history with duplicate detection.
> - Phase 6: database backups. Full, Differential and Transaction log backups to a folder on the SQL Server
>   computer, with checks done by SQL Server, progress, checksum and verification, existing backups, and an
>   optional verified backup before every script execution.
> - Phase 7: database restores. Read and verify backup files, restore preferably to a separate test database
>   (`RecruitmentDB` → `RecruitmentDB_Test`), explicit typed confirmation before a database is replaced,
>   production protection with a forced safety backup, progress, and verification of the restored database.
> - Phase 8: script testing. Test scripts with `-- @test` / `-- @expect` expected results, checks that the objects
>   created by the scripts exist and that procedures, views, functions and triggers still compile, stored procedure
>   tests, detailed pass/fail results; changes rolled back by default, destructive tests never run on production.
> - Phase 9: execution history and reports. Search earlier script executions and test runs, view a report with the
>   session details, every script or test with its timing, status, SQL error, batch and rows affected, and the
>   detailed log, and export it to PDF, Excel, CSV or TXT (or the log alone to TXT).
> - Security baseline (delivered as "Phase 10" before the plan was extended; Phase 16 completes it): roles (Viewer,
>   Developer, DBA, Administrator) for Windows accounts and groups, enforced by every service and shown on every page;
>   a security policy for production databases; audit log search and purge; a security check of the installation;
>   DPAPI protection of the configuration file (`/protect-config`); an error dialog with error IDs and masked details.
> - Phase 10: data import. Excel (.xlsx/.xls), CSV, JSON, XML and SQL INSERT files (parsed, never executed) into a
>   table: 100-row preview, automatic and manual column mapping, key columns, identity and default handling, a full
>   validation of every row before anything is changed, Insert Only / Update Existing / Upsert / Replace Data (typed
>   confirmation), SqlBulkCopy in batches with one transaction or a transaction per batch, rollback, a backup before
>   production imports, validation and import reports, and import history. Values from the file never reach logs,
>   the audit trail or the history.
>   Exports keep empty strings and NULL apart (see the Phase 11 notes for the limits of CSV and Excel).
> - Phase 11: data export. One or more tables to Excel (.xlsx), CSV, JSON, XML or SQL INSERT scripts: columns,
>   filters (parameterized) and sorting per table, a 1,000-row preview and row count, data only / structure and data /
>   structure only, one file per table or one workbook or script for all, streaming with progress and cancel,
>   SHA-256 of every file, a completion report and export history. SQL scripts escape every value, handle identity
>   columns and NULLs, contain no USE or DROP, and are never run by the tool.
> - Phase 12: SQL Query Editor. Tabs with syntax highlighting, line numbers, auto indent, Format SQL, find and
>   replace, comment / uncomment, completion from the database catalog, undo / redo, and .sql files. Execute,
>   Execute Selected, Execute Current Batch, Execute All and Cancel; GO batches, transactions and stored procedures;
>   several result sets, rows returned and affected, and SQL errors at their editor line. Runs only in the connected
>   database; UPDATE/DELETE without WHERE, DROP, TRUNCATE and USE need confirmation; read-only mode; production needs
>   the DBA role, the typed database name and, by policy, a backup first. Query text never reaches logs, the audit
>   trail or the server history; the local history is DPAPI-encrypted with secrets masked.
> - Phase 13: Database Explorer. A tree of the server's databases with Tables, Views, Stored Procedures, Functions,
>   Triggers and Schemas; table tabs for Data, Columns, Primary Keys, Foreign Keys, Indexes, Constraints, Dependencies
>   and Properties; definitions and parameters of views, procedures, functions and triggers. Table data is read one
>   page at a time, with search, parameterized filters, multi-column sort, copy, export of selected rows, and hand-offs
>   to Data Export, Data Import and the Query Editor. An explicit edit mode validates every cell and saves inserts,
>   changes and deletes with parameterized statements in one transaction, detects rows changed by someone else, and
>   asks for confirmation before bulk changes. Production needs the DBA role, the typed database name and, by policy,
>   a backup first. Searched, filtered and edited values never reach logs, the audit trail or the history.
> - Planned: Phase 14 Schema Comparison, 15 Database Object Manager, 16 security, performance and complete
>   application testing.

## Quick start

1. Open `DatabaseBackupRestoreTool.sln` in **Visual Studio 2022** (.NET desktop development workload,
   .NET Framework 4.8 targeting pack).
2. Deploy the application database (LocalDB by default):
   ```bash
   database\ApplicationDatabase\Deploy-ApplicationDatabase.cmd "(localdb)\MSSQLLocalDB"
   ```
   Run it with your own Windows login: that login becomes the tool's first Administrator.
3. Set **DatabaseBackupRestoreTool.UI** as the startup project and press **F5**.

## Solution layout

| Project | Role |
|---|---|
| `src/DatabaseBackupRestoreTool.UI` | Windows Forms application, composition root |
| `src/DatabaseBackupRestoreTool.Business` | Services, workflow rules, validators |
| `src/DatabaseBackupRestoreTool.Data` | ADO.NET (stored procedures), SQL Server, GitHub, backup/restore |
| `src/DatabaseBackupRestoreTool.Common` | Logging with secret masking, DPAPI, configuration, helpers |
| `tests/DatabaseBackupRestoreTool.Tests` | NUnit unit tests |
| `database/ApplicationDatabase` | Numbered, idempotent SQL deployment scripts |

## Documentation

- [Architecture](docs/01-Architecture.md): layers, solution structure, NuGet packages, data model, UI design, workflow, roadmap
- [Installation and configuration](docs/Installation-and-Configuration.md)
- [Phase 1 delivery notes](docs/Phase-1-Delivery.md): files, packages, SQL, testing instructions, validation checklist
- [Phase 2 delivery notes](docs/Phase-2-Delivery.md): database connection module
- [Phase 3 delivery notes](docs/Phase-3-Delivery.md): GitHub repository and branch selection
- [Phase 4 delivery notes](docs/Phase-4-Delivery.md): SQL script download and local folder management
- [Phase 5 delivery notes](docs/Phase-5-Delivery.md): SQL script execution engine
- [Phase 6 delivery notes](docs/Phase-6-Delivery.md): database backup
- [Phase 7 delivery notes](docs/Phase-7-Delivery.md): database restore
- [Phase 8 delivery notes](docs/Phase-8-Delivery.md): SQL script testing
- [Phase 9 delivery notes](docs/Phase-9-Delivery.md): execution logs, history and reports
- [Security baseline delivery notes](docs/Phase-10-Delivery.md): security, error handling and the application test plan
  (delivered as "Phase 10" before the plan was extended to 16 phases)
- [Phase 10 delivery notes: Data Import](docs/Phase-10-Data-Import-Delivery.md)
- [Phase 11 delivery notes: Data Export](docs/Phase-11-Data-Export-Delivery.md)
- [Phase 12 delivery notes: SQL Query Editor](docs/Phase-12-Query-Editor-Delivery.md)
- [Phase 13 delivery notes: Database Explorer](docs/Phase-13-Database-Explorer-Delivery.md)
