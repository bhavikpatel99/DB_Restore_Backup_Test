# Architecture

Database Backup, Restore & SQL Script Testing Tool: a Windows Forms desktop application
(C#, .NET Framework 4.8).

This document covers the architecture, solution structure, NuGet packages, data design,
UI design and workflow for **all sixteen phases** of the extended plan (Phases 10–16 were added after the first
ten phases: data import and export, a query editor, a database explorer, schema comparison, an object manager,
and a final security, performance and testing phase). Each phase then implements its part.

---

## 1. Requirements analysis (summary)

| Area | Key requirements | Main technical risks / decisions |
|---|---|---|
| SQL Server connections | Test without saving; save profiles; SQL and Windows auth; encryption options; never store passwords in plain text | Passwords protected with **Windows DPAPI (CurrentUser)**; Microsoft.Data.SqlClient for `Encrypt=Strict` and TrustServerCertificate support |
| GitHub integration | Private repositories, branches, a script folder, the commit SHA, refresh | **GitHub REST API over HttpClient** behind an `IGitProvider` interface. LibGit2Sharp is not needed because no clone is required, and it would add native binaries |
| Local script folder | `DatabaseScripts\Repo\Branch\…`; preserve the folder structure; detect local changes; never overwrite without confirmation | Path-traversal protection (`PathHelper.CombineWithinRoot`); local edits detected by comparing **git blob SHA-1** of the local file with the repository tree |
| Execution engine | GO batches; deterministic and configurable order; Stop on First Failure or Continue on Failure; cancel; live progress; no duplicate runs | Batches split with **Microsoft.SqlServer.TransactSql.ScriptDom**, not a regex, so a `GO` inside comments or strings is ignored; async ADO.NET with `CancellationToken` → `SqlCommand.Cancel` |
| Backup / restore | Full, Differential and Log backups; destination as seen by the SQL Server **service**; verify; restore to a test database; production protection | All paths are validated **on the server** (`xp_fileexist` / `sys.dm_os_file_exists`). `RESTORE HEADERONLY/FILELISTONLY/VERIFYONLY`. Progress from `percent_complete` / `STATS` |
| Testing module | Object checks, procedure tests, expected vs actual results, blocked on production | Test types are declared in metadata; destructive statements are detected with ScriptDom |
| Reporting | Session and script-level results; PDF, Excel, CSV and TXT; history and search | Stored in the application database through stored procedures; searched with `usp_ExecutionSession_Search` / `usp_TestRun_Search`. One format-independent `ReportDocument` is rendered by four writers in `Common/Reporting` with no third-party packages (PDF 1.4 with the standard fonts, SpreadsheetML `.xlsx` through `System.IO.Compression`, RFC 4180 CSV, plain text) |
| Security | No secrets in logs; audit trail; roles; SQL-injection safety; production guard | Masking logger, append-only audit table, stored procedures only, Windows-identity roles |
| Data import (Phase 10) | xlsx/xls, CSV, JSON, XML, SQL INSERT; preview; mapping; validation before any change; Insert Only / Update / Upsert / Replace; batches, transactions, rollback; history | Streaming readers (ExcelDataReader for Excel; SQL INSERT files parsed with ScriptDom, never executed); a converter to the exact column types; `SqlBulkCopy` into a session temp table, then set-based INSERT/UPDATE with identifiers from the catalog (`QUOTENAME` rules) and parameters; `sp_getapplock` per table; rows counted with `ROWCOUNT_BIG()` so trigger rows are not counted. File values never reach logs, audit or history; SQL error text is redacted (`DataValueRedactor`) |
| Data export (Phase 11) | xlsx, CSV, JSON, XML, SQL INSERT; one or more tables; columns, filters and sorting; data and/or structure; streaming; progress; report; history | A parameterized SELECT per table (names from the catalog, `QUOTENAME` rules, LIKE escaping) read with `SequentialAccess` and written row by row by one writer per format (`.xlsx` streamed with `System.IO.Compression`). Files are written as `.partial` and renamed when complete, then hashed (SHA-256). SQL scripts: escaped literals, `IDENTITY_INSERT`, guarded CREATE statements from `SqlTableDefinitionReader` + `TableScriptGenerator`, no USE/DROP, never executed. Filter and row values never reach logs, audit or history |
| Query editor (Phase 12) | Tabs, highlighting, formatting, completion, find/replace, undo; Execute / Selected / Current batch / All / Cancel; GO, transactions, procedures; result sets and messages with editor lines; read-only mode; history | One `SqlQuerySession` (a `SqlConnection` built from the active connection) per tab. Text is split and checked by `SqlQueryAnalyzer` (ScriptDom) before anything is sent: exactly the selected text runs; UPDATE/DELETE without WHERE, destructive statements, USE and multi-statement selections need confirmation; read-only refuses changes and wraps reads in a rolled-back transaction; system and tool databases are forced read-only; the session database is checked after each batch. Production: DBA role, typed name, policy backup. History: metadata only in `dbo.DataOperation` (`OperationType = 'Query'`); text only in the DPAPI-encrypted local history, secrets masked |
| Database explorer (Phase 13) | Tree of databases and objects; table tabs (data, columns, keys, foreign keys, indexes, constraints, dependencies, properties); definitions and parameters; paged data with search, filters, sort, copy and export; explicit edit mode | Catalog views only for structure (`SqlDatabaseBrowser`, `SqlTableDefinitionReader`). Rows read one page at a time with `OFFSET … FETCH`, the key appended to the sort, large values cut on the server, search and filter values as typed parameters (`SqlTablePageReader`, filters built by the Phase 11 `ExportQuery`). Edits: one parameterized INSERT / UPDATE / DELETE per row in one `XACT_ABORT` transaction, matched on the key plus rowversion or original values, each touching exactly one row, else everything is rolled back (`SqlTableEditor`). Roles BrowseDatabases / ViewTableData / EditTableData; production: DBA to view, policy + typed name + backup to save. History `OperationType = 'TableEdit'`; no values in logs, audit or history |
| Schema comparison, object manager (Phases 14–15) | See the extended specification | All use the active connection (`IActiveConnectionContext`) and the logging, audit, role and production-protection infrastructure; no module opens its own kind of connection. Destructive statements need confirmation; generated synchronisation scripts are never run automatically |

Non-functional: responsive UI (everything async), resilient to an unavailable application
database, works at 100%–200% display scaling, structured logs, unit-testable business logic.

---

## 2. Architecture overview

Layered architecture with strict, one-way dependencies:

```mermaid
flowchart TB
    UI["DatabaseBackupRestoreTool.UI<br/>(WinExe)<br/>Forms · Controls · Navigation · Theme<br/>Composition root (DI)"]
    BUS["DatabaseBackupRestoreTool.Business<br/>Services · Interfaces · Validators · Models"]
    DATA["DatabaseBackupRestoreTool.Data<br/>Repositories · SqlServer · GitHub · BackupRestore"]
    COM["DatabaseBackupRestoreTool.Common<br/>Helpers · Constants · Logging · Security · Configuration · Models"]
    APPDB[("Application database<br/>(SQL Server)")]
    TGT[("Target databases<br/>(SQL Server)")]
    GH(["GitHub REST API"])

    UI --> BUS
    UI --> COM
    BUS --> DATA
    BUS --> COM
    DATA --> COM
    DATA -->|stored procedures| APPDB
    DATA -->|scripts, backup, restore| TGT
    DATA -->|HTTPS| GH
```

| Layer | Responsibility | Must not |
|---|---|---|
| **UI** | Windows Forms screens, custom controls, navigation, theming, dialogs. Wires the application together (composition root). | Contain business rules or SQL |
| **Business** | Workflow rules, orchestration (for example "back up, then execute"), validation, production-protection policy, session state | Reference Windows Forms or build SQL text |
| **Data** | ADO.NET (stored procedures for the application database), target-database operations, GitHub HTTP calls, backup/restore T-SQL | Make user-facing decisions |
| **Common** | Cross-cutting: logging with secret masking, DPAPI protector, configuration, path safety, shared enums and models | Depend on any other project |

### Cross-cutting design

| Concern | Implementation |
|---|---|
| Dependency injection | `Microsoft.Extensions.DependencyInjection` (supports .NET Framework 4.6.2+). Each layer exposes `AddXxxServices()`; `UI/Infrastructure/CompositionRoot.cs` is the only place types are wired. `ValidateOnBuild` catches missing registrations at start-up |
| Configuration | `App.config` → `AppConfigSettingsProvider` → typed `AppSettings` (singleton). Validated at start-up by `AppSettingsValidator` (errors stop start-up, warnings are logged) |
| Logging | Serilog: a daily rolling file (`Logs\app-YYYYMMDD.log`, size-capped, retention from configuration) plus an in-memory sink that feeds the live activity grid. Every message, string argument and exception passes through `SensitiveDataMasker` |
| Secrets | `ISecretProtector` → `DpapiSecretProtector` (CurrentUser scope, application entropy, versioned `dpapi:v1:` prefix). Used for SQL passwords (Phase 2) and Git tokens (Phase 3) |
| Error handling | Expected failures → `OperationResult` / status objects (no exceptions for control flow). Unexpected failures → global handlers (`Application.ThreadException`, `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`), which log and show a friendly dialog |
| Threading | All I/O is `async` (ADO.NET `OpenAsync` / `ExecuteReaderAsync`, HttpClient). Library code uses `ConfigureAwait(false)`; forms marshal events with `BeginInvoke`. The UI thread never blocks |
| Audit | `IAuditService` writes to `dbo.AuditLog` (append-only, enforced by a trigger) and always to the log file. It pauses database writes for 2 minutes after a failure so an offline server doesn't slow the UI |
| Single instance | Per-session mutex (configurable). Prevents two windows from running scripts concurrently |
| SQL-injection safety | Application database: stored procedures with typed parameters only. Target-database identifiers (Phases 6–7) are quoted with `QUOTENAME` / `SqlCommandBuilder.QuoteIdentifier`, and values are always parameters |

---

## 3. Solution structure

```text
DatabaseBackupRestoreTool.sln
├── Directory.Build.props              shared build settings (net48, C# 7.3, version)
├── Directory.Packages.props           central NuGet versions
├── src/
│   ├── DatabaseBackupRestoreTool.Common/
│   │   ├── Configuration/             AppSettings, AppConfigSettingsProvider, AppRuntimeInfo, AppDirectoryInitializer
│   │   ├── Constants/                 AppConstants, ConfigKeys, AuditCategories
│   │   ├── DependencyInjection/       AddCommonServices()
│   │   ├── Helpers/                   Guard, PathHelper, OperationResult, IClock, FormatHelper, EnvironmentInfo
│   │   ├── Logging/                   IAppLogger, SerilogAppLogger, SensitiveDataMasker, InMemoryLogSink, LoggingBootstrapper
│   │   ├── Models/                    WorkflowStepId, status enums, AppDatabaseStatus, AuditEntry
│   │   └── Security/                  ISecretProtector, DpapiSecretProtector, ICurrentUserService
│   ├── DatabaseBackupRestoreTool.Data/
│   │   ├── BackupRestore/             BACKUP (Phase 6) / RESTORE (Phase 7) commands, server checks, msdb history
│   │   ├── Import/                    file readers (CSV, Excel, JSON, XML, SQL INSERT) and the SqlBulkCopy import engine (Phase 10)
│   │   ├── Export/                    streaming table reader, query builder and file writers (xlsx, CSV, JSON, XML, SQL) (Phase 11)
│   │   ├── Schema/                    table structure reader (catalog views) and CREATE script generator (Phase 11)
│   │   ├── QueryHistory/              DPAPI-encrypted local query history (Phase 12)
│   │   ├── Explorer/                  catalog browser, table page reader, table row editor (Phase 13)
│   │   ├── DependencyInjection/       AddDataServices()
│   │   ├── GitHub/                    IGitRepositoryProvider, GitHub REST client, provider factory
│   │   ├── Repositories/              application-database repositories (stored procedures)
│   │   └── SqlServer/                 connection factory, command helpers, SQL error numbers
│   ├── DatabaseBackupRestoreTool.Business/
│   │   ├── DependencyInjection/       AddBusinessServices()
│   │   ├── Interfaces/                IDashboardService, IWorkflowStateService, IAppSessionContext, IAuditService
│   │   ├── Models/                    SessionState, WorkflowStepStatus, DashboardSnapshot
│   │   ├── Services/                  implementations
│   │   └── Validators/                ValidationResult, IValidator<T>, AppSettingsValidator
│   └── DatabaseBackupRestoreTool.UI/
│       ├── Controls/                  SidebarButton, CardPanel, KpiCard, StatusBadge, WorkflowStepItem, ThinProgressBar
│       ├── Forms/                     MainForm, DashboardForm, ModulePlaceholderForm (+ one form per module in later phases)
│       ├── Infrastructure/            CompositionRoot
│       ├── Models/                    BadgeKind, StatusPresentation
│       ├── Navigation/                AppModule, ModuleCatalog, NavigationService, IModulePage
│       ├── Resources/                 AppIcon.ico
│       ├── Services/                  DialogService, StatusService
│       ├── Theme/                     AppTheme, Glyphs, ThemeHelper, UiScale, AppIcons
│       ├── App.config, app.manifest, Program.cs
├── tests/
│   └── DatabaseBackupRestoreTool.Tests/   NUnit tests (Common, Data, Business)
├── database/
│   └── ApplicationDatabase/           numbered, idempotent deployment scripts + Deploy-ApplicationDatabase.cmd
└── docs/
```

**Project format:** SDK-style `.csproj` files targeting `net48`. Visual Studio 2022 opens them with
full Windows Forms designer support. They also build with `msbuild`/`dotnet build` on build agents
that don't have the 4.8 targeting pack, thanks to `Microsoft.NETFramework.ReferenceAssemblies`.
Language version is **C# 7.3**, the version supported for .NET Framework 4.8.

**Forms and modules:** each sidebar module is a `Form` hosted inside the main window
(`TopLevel = false`, docked). The navigation service creates each page once and keeps it, so
state survives navigation: selected scripts, a running execution. Pages implement
`IModulePage` (`OnNavigatedTo`, `CanNavigateAway`). A page can veto navigation or closing while
an execution is running.

| Sidebar module | Form | Phase |
|---|---|---|
| Dashboard | `DashboardForm` | 1 |
| Database Connections | `DatabaseConnectionForm` ✅ | 2 |
| Repository Management | `RepositoryManagementForm` ✅ | 3 |
| SQL Scripts | `SqlScriptExecutionForm` (files tab + execution grid) | 4–5 |
| Database Backup | `DatabaseBackupForm` | 6 |
| Database Restore | `DatabaseRestoreForm` | 7 |
| Script Testing | `SqlScriptTestingForm` | 8 |
| Execution History / Reports | `ExecutionReportForm` | 9 |
| Settings | `SettingsForm` ✅ | security baseline |

**Extended plan: 16 sidebar entries.** The sidebar is grouped as follows. An entry whose phase is not
delivered yet opens a placeholder page that lists its planned features.

| Group | Entry | Form | Phase |
|---|---|---|---|
| WORKSPACE | Dashboard | `DashboardForm` | 1 ✅ |
| WORKSPACE | Database Connections | `DatabaseConnectionForm` | 2 ✅ |
| WORKSPACE | Database Explorer | `DatabaseExplorerForm` | 13 ✅ |
| SCRIPTS | Repository Management | `RepositoryManagementForm` | 3 ✅ |
| SCRIPTS | SQL Scripts | `SqlScriptExecutionForm` | 4–5 ✅ |
| SCRIPTS | SQL Query Editor | `SqlQueryEditorForm` | 12 ✅ |
| DATA | Data Import | `DataImportForm` | 10 ✅ |
| DATA | Data Export | `DataExportForm` | 11 ✅ |
| DATA | Database Backup | `DatabaseBackupForm` | 6 ✅ |
| DATA | Database Restore | `DatabaseRestoreForm` | 7 ✅ |
| TOOLS | Schema Comparison | `DatabaseSchemaComparisonForm` | 14 |
| TOOLS | Database Object Manager | `DatabaseObjectManagerForm` | 15 |
| TOOLS | Script Testing | `SqlScriptTestingForm` | 8 ✅ |
| RESULTS | Execution History | `ExecutionReportForm` (central query and data operation history added in Phase 16) | 9 ✅ |
| RESULTS | Reports | `ExecutionReportForm` | 9 ✅ |
| SYSTEM | Settings | `SettingsForm` | ✅ |

---

## 4. NuGet packages

All packages are versioned centrally in `Directory.Packages.props`. Every package listed supports
.NET Framework 4.8.

### In use (Phase 1)

| Package | Version | Used by | Purpose |
|---|---|---|---|
| Microsoft.Extensions.DependencyInjection | 8.0.1 | UI | DI container |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | Common, Data, Business | `IServiceCollection` registration extensions |
| Microsoft.Data.SqlClient | 5.2.2 | Data | SQL Server ADO.NET provider (TLS 1.2/1.3, `Encrypt=Strict`, async) |
| Serilog | 4.2.0 | Common | Structured logging |
| Serilog.Sinks.File | 6.0.0 | Common | Rolling log files |
| Microsoft.NETFramework.ReferenceAssemblies | 1.0.3 | all (build only) | .NET 4.8 reference assemblies for build agents |
| NUnit / NUnit3TestAdapter / Microsoft.NET.Test.Sdk | 3.14.0 / 4.6.0 / 17.11.1 | Tests | Unit tests in Visual Studio Test Explorer |

Framework references: `System.Configuration` (App.config), `System.Security` (DPAPI),
`System.Windows.Forms` and `System.Drawing`.

### Planned (versions are pinned when the phase is implemented and verified)

| Phase | Package | Purpose |
|---|---|---|
| 3 ✅ | System.Text.Json 8.0.5 (+ `HttpClient`) | GitHub REST API v3 |
| 5 ✅ | Microsoft.SqlServer.TransactSql.ScriptDom 180.140.0 (MIT, no dependencies) | GO batch splitting with the SQL Server lexer; syntax validation; detection of destructive statements (DROP, TRUNCATE, DELETE/UPDATE without WHERE, DROP COLUMN, ALTER DATABASE...) |
| 10 ✅ | ExcelDataReader 3.7.0 (MIT, no dependencies on .NET Framework) | Reads `.xlsx` and `.xls` as a stream, row by row, for the data import. Writing `.xlsx` reports stays in `Common/Reporting` |
| 9 ✅ | *(none)* | PDFsharp-MigraDoc, ClosedXML and CsvHelper were planned. The reports need tables, text and colours only, so the exporters were written in `Common/Reporting` instead (framework reference `System.IO.Compression` for `.xlsx`). This keeps the deployment free of extra assemblies and their version conflicts on .NET Framework 4.8 |

---

## 5. Application database design

The tool keeps its own data in an **application database** (default `DatabaseBackupRestoreTool`,
LocalDB or any SQL Server 2016 SP1+). It is separate from the **target databases** that scripts
run against. All access goes through stored procedures. The `DbToolApplication` role gets EXECUTE
on those procedures only, with no table permissions. Schema changes ship as numbered, idempotent
scripts recorded in `dbo.SchemaVersion`. On every refresh the application compares the recorded
version with `AppConstants.ExpectedAppDatabaseSchemaVersion` and reports outdated schemas.

```mermaid
erDiagram
    SchemaVersion { int VersionNumber PK }
    AppSetting { nvarchar SettingKey PK }
    AuditLog { bigint AuditLogId PK }

    ConnectionProfile ||--o{ ExecutionSession : "target of"
    ExecutionSession ||--o{ ScriptExecution : runs
    ExecutionSession ||--o{ ExecutionLogEntry : logs
    ExecutionSession |o--o| BackupHistory : "pre-execution backup"
    BackupHistory ||--o{ RestoreHistory : "restored by"
    TestRun ||--o{ TestCaseResult : contains
    RestoreHistory |o--o{ TestRun : "tests the copy"
    AppRole ||--o{ AppUserRole : "granted to"
```

| Table | Phase | Key columns (summary) |
|---|---|---|
| `SchemaVersion` | 1 ✅ | VersionNumber, ScriptName, AppliedUtc, AppliedBy |
| `AppSetting` | 1 ✅ | SettingKey, SettingValue, Description, UpdatedUtc/By |
| `AuditLog` | 1 ✅ | EventTimeUtc, UserName, MachineName, Category, Action, Details (masked), Outcome, CorrelationId. **Append-only** (trigger) |
| `ConnectionProfile` / `ConnectionProfileUsage` | 2 ✅ | ProfileName, OwnerUserName, ServerName, InstanceName, Port, DatabaseName, AuthenticationType, UserName, ProtectedPassword (DPAPI only, enforced by CHECK), EncryptMode, TrustServerCertificate, ConnectTimeoutSeconds, ApplicationIntent, MultiSubnetFailover, Environment, RowVersion · LastUsedUtc, LastTestSucceededUtc, UseCount |
| `RepositoryProfile` | 3 ✅ | OwnerUserName, ProfileName, Provider, ApiBaseUrl, RepositoryOwner, RepositoryName, BranchName, ScriptFolderPath, ProtectedToken (DPAPI only, CHECK), LastCommitSha, LastRefreshedUtc, RowVersion |
| *(no table)* | 4 ✅ | Downloaded scripts are described by a manifest file, `.dbtool-manifest.json`, in each local folder (repository, branch, folder, API host, commit, download time and user; per file: relative path, Git blob SHA, size). Downloads and archiving are recorded in `AuditLog`. This replaces the `ScriptSyncSnapshot` / `ScriptFile` tables planned originally: the manifest moves with the files and works without the application database. Phase 5 stores the hash of each executed script in `ScriptExecution` |
| `ExecutionSession` | 5 ✅ | ExecutionSessionId (GUID), Server/Database, IsProduction, Repository, Branch, CommitSha, Mode (RunSelected/RunAll), FailurePolicy, TransactionMode, Totals, OverallStatus, BackupHistoryId, ExecutedBy, Started/CompletedUtc |
| `ScriptExecution` | 5 ✅ | Sequence, ScriptName, RelativePath, LocalPath, FileSha256, GitBlobSha, LocalState, Status, Started/Completed, DurationMs, BatchCount, BatchesExecuted, RowsAffected, ErrorNumber/Severity/State/Line/BatchNumber/Procedure/Message, TransactionOutcome, SkipReason. Per-batch rows were not needed: the failing batch and line are on the script row, every batch is in the log |
| `ExecutionLogEntry` | 5 ✅ | ExecutionSessionId, ScriptExecutionId, TimestampUtc, Level, Message |
| `BackupHistory` | 6 ✅ | ServerName, DatabaseName, BackupType (Full/Differential/Log), IsCopyOnly, Purpose (Manual/PreExecution/PreRestore), FilePath (on the SQL Server computer), IsCompressed, HasChecksum, Status, Started/CompletedUtc, DurationMs, BackupSize/CompressedSize, BackupSetPosition, First/LastLsn, VerificationStatus/Message, ErrorNumber/Message, ExecutionSessionId (FK), ExecutedBy, MachineName |
| `RestoreHistory` | 7 ✅ | ServerName, SourceFilePath, BackupSetPosition, BackupType, SourceServer/Database, BackupFinishDate, SourceBackupHistoryId (FK), TargetDatabaseName, ReplacedExisting, IsProductionTarget, WithRecovery, SafetyBackupHistoryId (FK) / SafetyBackupFile, Status, Started/CompletedUtc, DurationMs, VerificationStatus/Message, ErrorNumber/Message, AuthorizedBy (required for a replaced production database), ExecutedBy, MachineName. `ExecutionSession.RestoreStatus` notes scripts run against a database restored in the same application session |
| `TestRun` / `TestCaseResult` | 8 ✅ | TestRunId (GUID), Server/Database, IsProduction, IsolationMode (RollBack/Commit; production must roll back), RunMode, Repository/Branch/CommitSha, RestoreHistoryId (FK: the restore that produced the test database), totals (passed/failed/warning/skipped), OverallStatus, StatusMessage, ExecutedBy, MachineName, AppVersion, Started/CompletedUtc, DurationMs · Sequence, Category (Script/Object/Module/Reference/Procedure), TestName, ObjectName, ScriptPath, FileSha256, Status, Expected, Actual, StartedUtc, DurationMs, ErrorNumber/Line/Message, Details |
| `DataOperation` / `DataOperationIssue` | 10 ✅ (extended plan) | One row per data operation: OperationType (Import now; Export, Query, TableEdit, ObjectExecution in Phases 11–15), Server/Database, ObjectName, IsProduction, SourceName (file name without folder, CHECK), SourceFormat, FileSha256, FileSizeBytes, Mode, TransactionMode, BatchSize, Status, StatusMessage, row counts (read, inserted, updated, deleted, skipped, rejected, returned), ErrorNumber/Message (values redacted), Details (mapping summary), BackupHistoryId (FK), ExecutedBy, MachineName, AppVersion, Started/CompletedUtc, DurationMs · issues: Sequence, Severity, RowNumber, Location, ColumnName, Message. **No values from files, parameters or results are stored** |
| `AppRole` / `AppUserRole` | security baseline ✅ | RoleName, RoleRank (Viewer 1 … Administrator 4), Description · PrincipalName (Windows account or group, unique, case-insensitive), PrincipalType (User/Group), RoleName, Notes, GrantedBy, GrantedUtc. Security policy in `AppSetting` (`Security.*`) |

Phase 1 stored procedures: `usp_App_GetSchemaInfo`, `usp_AuditLog_Insert`, `usp_AuditLog_GetRecent`,
`usp_AuditLog_Purge`, `usp_AppSetting_Get`, `usp_AppSetting_Upsert`.
Phase 2 stored procedures: `usp_ConnectionProfile_List`, `_Get`, `_Save`, `_Delete`, `_MarkUsed`.
Phase 3 stored procedures: `usp_RepositoryProfile_List`, `_Get`, `_Save`, `_Delete`, `_MarkRefreshed`.
Phase 5 stored procedures: `usp_ExecutionSession_Start`, `_Complete`, `_Get`, `usp_ScriptExecution_Save`, `_FindPrevious`,
`usp_ExecutionLog_Append` (table types `dbo.ExecutionLogEntryList`, `dbo.Sha256List`).
Phase 6 stored procedures: `usp_BackupHistory_Start`, `_Complete`, `_List`. The server's own backup history (msdb) is
read directly with parameterised queries.
Phase 7 stored procedures: `usp_RestoreHistory_Start`, `_Complete`, `_List`; `usp_ExecutionSession_Complete` gained
`@RestoreStatus`. Backup files are inspected with `RESTORE HEADERONLY` / `FILELISTONLY` and restored with parameterised
`RESTORE DATABASE/LOG` statements.
Phase 8 stored procedures: `usp_TestRun_Start`, `_SaveResults` (table type `dbo.TestCaseResultList`), `_Complete`, `_List`, `_Get`.
Phase 9 stored procedures: `usp_ExecutionSession_Search`, `usp_TestRun_Search` (server, database, status, period, text; LIKE
wildcards in the text are escaped by `dbo.ufn_LikeContains`), `usp_History_GetFilterValues`; indexes `IX_TestRun_StartedUtc`,
`IX_ScriptExecution_Session`.
Object checks read `sys.objects`, `sys.indexes`, `sys.schemas`, `sys.types`, `sys.triggers`, `sys.dm_sql_referenced_entities` and
`sys.sql_expression_dependencies`; test scripts run through the Phase 5 batch executor inside a rolled-back transaction.
Security baseline stored procedures: `usp_Security_ResolveRole` (table type `dbo.PrincipalNameList`; with Windows authentication the
identity and groups come from `ORIGINAL_LOGIN()` / `IS_MEMBER`), `usp_AppRole_List`, `usp_AppUserRole_List`, `_Save`, `_Delete`,
`usp_AuditLog_Search`; `usp_AppSetting_Upsert` and `usp_AuditLog_Purge` validate and audit their changes. The administrative
procedures are granted only to the database role `[DbToolAdministrator]`.
Phase 10 (Data Import, schema version 10) stored procedures: `usp_DataOperation_Start`, `_Complete`, `_SaveIssues`
(table type `dbo.DataOperationIssueList`), `_Search`, `_Get`, `_FindPrevious` (warns when the same file content was already
imported into the same table). Target tables are read from `sys.tables`, `sys.schemas`, `sys.columns`, `sys.types`, `sys.indexes`,
`sys.index_columns`, `sys.default_constraints`, `sys.foreign_keys`, `sys.triggers` and `sys.partitions`; data is written to the target table only after a
validation, with `SqlBulkCopy` into a session temp table and parameterised, set-based statements.
Phase 11 (Data Export, schema version 11) records one `dbo.DataOperation` row per exported table (`OperationType = 'Export'`):
`usp_DataOperation_Complete` also takes the file's SHA-256 and size, and `usp_DataOperation_Start` takes the start time of the
application instance (`@InterruptRunningBeforeUtc`), so only operations left *Running* by an earlier instance are marked
*Interrupted*. Table structure is read from `sys.tables`, `sys.schemas`, `sys.columns`, `sys.types`, `sys.identity_columns`, `sys.computed_columns`,
`sys.default_constraints`, `sys.check_constraints`, `sys.key_constraints`, `sys.indexes`, `sys.index_columns`, `sys.foreign_keys`,
`sys.foreign_key_columns`, `sys.xml_schema_collections` and `sys.partitions`.
Phase 12 (SQL Query Editor, schema version 12) records one `dbo.DataOperation` row per query run (`OperationType = 'Query'`)
with metadata only: SHA-256 of the executed text, statement kinds and options (`Details`), changed objects, rows returned,
the new `RowsAffected` column, duration and the redacted error. `usp_DataOperation_Complete` takes `@RowsAffected`; the
search, get and find-previous procedures return it. The completion catalog is read from `sys.schemas`, `sys.objects`, `sys.all_objects` and
`sys.all_columns`.
Phase 13 (Database Explorer) needs no schema change (version 12). Row edits are recorded as `dbo.DataOperation` rows with
`OperationType = 'TableEdit'` (counts, changed column names, match method, backup, status, redacted error) and exported
rows as `'Export'` rows with the file's SHA-256; values are never stored. Structure is read from `sys.databases`,
`sys.objects`, `sys.sql_modules`, `sys.parameters`, `sys.sql_expression_dependencies`, `sys.triggers`, `sys.trigger_events`,
`sys.extended_properties`, `sys.partitions`, `sys.allocation_units` and the Phase 11 structure views.

---

## 6. UI design

### 6.1 Main window (shell)

```text
┌────────────────────┬─────────────────────────────────────────────────────────────────────┐
│ [logo] Database    │  Dashboard                                 ● App DB: Ready  ● Connected│
│        Backup      │  Workflow progress, connection status…                                │
│ OVERVIEW           ├─────────────────────────────────────────────────────────────────────┤
│ ▌⌂ Dashboard       │                                                                       │
│ WORKFLOW           │                                                                       │
│   Database Conn.   │                 Module page (Form hosted in content area)             │
│   Repository Mgmt  │                                                                       │
│   SQL Scripts      │                                                                       │
│ DATABASE           │                                                                       │
│   Database Backup  │                                                                       │
│   Database Restore │                                                                       │
│   Script Testing   │                                                                       │
│ RESULTS            │                                                                       │
│   Execution History│                                                                       │
│   Reports          │                                                                       │
│ SYSTEM             │                                                                       │
│   Settings         │                                                                       │
│ ───────────────    │                                                                       │
│ user · machine     │                                                                       │
├────────────────────┴─────────────────────────────────────────────────────────────────────┤
│ status message                       │ App DB: Ready │ SQL01 / RecruitmentDB │ v1.0 │ clock │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```

### 6.2 Dashboard (Phase 1)

```text
 Welcome, jsmith                                          [ Refresh ] [ Continue: <next step> ]
 Next: step 1 of 12 - Enter connection details. …
┌ ACTIVE CONNECTION ─┐┌ REPOSITORY & BRANCH ┐┌ SQL SCRIPTS ───────┐┌ LAST EXECUTION ─────┐
│ RecruitmentDB      ││ org/db-scripts      ││ 12                 ││ PARTIAL SUCCESS     │
│ SQL01 · PRODUCTION ││ main · a1b2c3d      ││ 5 selected · synced││ 10 passed, 2 failed │
└────────────────────┘└─────────────────────┘└────────────────────┘└─────────────────────┘
┌ Workflow ─────────────────────────────────────────┐┌ System status ─────────────────────┐
│ 3 of 12 steps completed ▓▓▓▓░░░░░░░░░░             ││ Application DB   ● Ready           │
│ ✔ 1 Enter connection details  │ 7 Download scripts ││ Target   (localdb)\… / DatabaseB…  │
│ ✔ 2 Test the connection       │ 8 Review & select  ││ Schema   Version 1 · SQL 16.0…     │
│ ✔ 3 Establish connection      │ 9 Backup (optional)││ Windows user · Machine · .NET 4.8  │
│ ● 4 Select a Git repository   │10 Execute scripts  ││ Scripts / Logs / Reports folders   │
│   5 Select a branch           │11 Test (optional)  ││ [Open scripts folder] [Open logs]  │
│   6 Select script folder      │12 View report      │└────────────────────────────────────┘
└────────────────────────────────────────────────────┘
┌ Recent activity ───────────────────────────────────────────────────── [Open today's log] ┐
│ Time      Level        Source       Message                                             │
└─────────────────────────────────────────────────────────────────────────────────────────┘
```

### 6.3 Design system

| Token | Value | Use |
|---|---|---|
| Sidebar | `#0F172A` (hover `#182236`, active `#1E293B`, accent bar `#3B82F6`) | Navigation |
| Content background | `#F1F5F9` | Page background |
| Surface / border | `#FFFFFF` / `#E2E8F0` | Cards, grids |
| Text | primary `#0F172A`, secondary `#475569`, muted `#64748B` | Typography |
| Accent | `#2563EB` (hover `#1D4ED8`) | Primary buttons, current step |
| Success / Warning / Danger / Info | `#16A34A` / `#D97706` / `#DC2626` / `#0284C7` with soft backgrounds | Badges, statuses |
| Font | Segoe UI 9 pt (body), Segoe UI Semibold 11.25 / 15.75 pt (headings) | |
| Icons | Segoe MDL2 Assets (Windows 10/11); hidden gracefully when unavailable | |

**Reusable controls:** `CardPanel` (rounded card with an optional accent strip), `KpiCard`,
`StatusBadge` (pill with a dot), `SidebarButton`, `WorkflowStepItem` (stepper row) and
`ThinProgressBar`. Status text and colours come from one mapping (`StatusPresentation`), so
"Passed", "Failed", "PARTIAL SUCCESS" and the rest look the same on every screen.

**Interaction rules:**
- Every long operation is async, shows progress, and can be cancelled where possible.
- Destructive actions need confirmation. From Phase 5, production targets require typing the
  database name.
- Errors appear as a short, plain-language message followed by the technical details,
  already masked of secrets. Full details go to the log file.
- The status bar shows the latest outcome. The activity grid shows the live log.

**Accessibility and DPI:**
- Full keyboard navigation: Tab order, Enter/Space on steps, `Ctrl+1…9/0` for modules,
  `F5` to refresh.
- Visible focus cues and accessible names on custom controls.
- System-DPI aware (100–200%). Custom-painted metrics scale through `UiScale`.

---

## 7. Execution workflow

| # | Step | Module | Completed when | Prerequisites |
|---|---|---|---|---|
| 1 | Enter connection details | Database Connections | details entered | – |
| 2 | Test the connection | Database Connections | test succeeded (failure is shown as *Failed*) | 1 |
| 3 | Establish and save the connection | Database Connections | connected | 2 |
| 4 | Select a Git repository | Repository Management | repository chosen | – |
| 5 | Select a branch | Repository Management | branch chosen | 4 |
| 6 | Select the SQL script folder | Repository Management | folder chosen | 5 |
| 7 | Download SQL scripts | SQL Scripts | ≥ 1 script downloaded | 6 |
| 8 | Review and select scripts | SQL Scripts | ≥ 1 script selected | 7 |
| 9 | Take a database backup *(optional, recommended)* | Database Backup | backup succeeded | 3 |
| 10 | Execute scripts | SQL Scripts | execution status SUCCESS | 3, 8 |
| 11 | Test database objects and scripts *(optional)* | Script Testing | test run SUCCESS | 3 |
| 12 | View report and logs | Reports | report viewed | any execution or test run with results |

These rules live in `WorkflowStateService` as pure, unit-tested logic. The dashboard shows them,
highlights the next step, and links each step to its module.

Planned execution sequence (Phase 5):
1. Confirm the target (server, database, repository, branch, commit, script count).
2. Production check: block or require typed confirmation.
3. Optional automatic pre-execution backup (`<Db>_<yyyyMMdd_HHmmss>_PreExecution.bak`); abort
   if it fails. *(Delivered in Phase 6: "Back up the database before executing" in the review; full, copy-only,
   checksum, verified; pre-ticked for production or when the user chose it on the Database Backup page.)*
4. Run scripts in deterministic order. Each script is split into batches. Each batch is recorded
   with its duration, rows affected and errors.
5. Apply the failure policy (Stop on First Failure / Continue on Failure). Cancel is honoured
   between batches and via `SqlCommand.Cancel`.
6. Persist the session and per-script results, then compute the overall status (SUCCESS / FAILED /
   PARTIAL SUCCESS / CANCELLED / NO SCRIPTS). Audit the session, then open the report.

---

## 8. Phase roadmap

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution setup, architecture, cross-cutting infrastructure, application database v1, dashboard | Delivered |
| 2 | SQL Server connection configuration, Test Connection, saved profiles (DPAPI) | Delivered |
| 3 | GitHub repository and branch selection | Delivered |
| 4 | SQL script download and local folder management | Delivered |
| 5 | Script execution engine: Run Selected / Run All | Delivered |
| 6 | Database backup | Delivered |
| 7 | Database restore | Delivered |
| 8 | SQL script testing module | Delivered |
| 9 | Execution logs, history and report exports | Delivered |
| — | Security baseline: roles, restrictions, policy, audit administration, error handling (delivered as "Phase 10" before the plan was extended) | Delivered |
| 10 | Data Import: Excel, CSV, JSON, XML, SQL INSERT files; preview; mapping; validation; Insert / Update / Upsert / Replace; batches and rollback; import history | Delivered |
| 11 | Data Export: Excel, CSV, JSON, XML, SQL INSERT; columns, filters, sorting; data and/or structure; streaming; report; export history | Delivered |
| 12 | Custom SQL Query Editor: tabs, highlighting, formatting, completion; selection / batch / all; transactions; result sets; safety confirmations; read-only; history | Delivered |
| 13 | Database Explorer and Table Browser: object tree, table tabs, paged data with search, filters, sort, copy and export; explicit edit mode with validation, one-transaction saves, conflict detection and confirmation | **Delivered (this phase)** |
| 14 | Database Schema Comparison | Planned |
| 15 | Database Object Manager | Planned |
| 16 | Security, performance optimisation and complete application testing (completes the security baseline; central query and data operation history with Excel, CSV and PDF export) | Planned |
