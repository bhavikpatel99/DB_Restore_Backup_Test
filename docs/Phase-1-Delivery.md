# Phase 1: solution setup, project structure and Windows Forms dashboard

**Status:** delivered for review. Phase 2 starts only after approval.

## 1. Scope delivered

| Item | Delivered |
|---|---|
| Visual Studio 2022 solution with 4 layered projects + test project | ✅ |
| Shared build settings and central NuGet versions | ✅ `Directory.Build.props`, `Directory.Packages.props` |
| Dependency injection composition root | ✅ `UI/Infrastructure/CompositionRoot.cs` |
| Configuration (App.config → typed settings) with start-up validation | ✅ |
| Structured logging (Serilog) with secret masking and a live in-memory feed | ✅ |
| DPAPI secret protector (used from Phase 2) | ✅ |
| Path-traversal-safe path helpers (used from Phase 4) | ✅ |
| Global exception handling, single-instance guard, TLS 1.2 | ✅ |
| Application database v1 (tables, procedures, role) + deploy script | ✅ |
| Audit service (database + log, never blocks the UI) | ✅ |
| Main window: sidebar navigation (10 modules), header badges, status bar, keyboard shortcuts | ✅ |
| Dashboard: KPIs, 12-step workflow, system / app-DB status, live activity, folder shortcuts | ✅ |
| Placeholder pages for modules delivered in later phases | ✅ |
| Unit tests (59) | ✅ |
| Architecture, installation and delivery documentation | ✅ |

The empty WinForms template (`DB_Restore_Backup_Test`) that was in the repository was replaced by
this solution.

## 2. Files created

### Solution root
| File | Purpose |
|---|---|
| `DatabaseBackupRestoreTool.sln` | Visual Studio solution (`src` and `tests` solution folders) |
| `Directory.Build.props` | net48, C# 7.3, version 1.0.0-phase1, reference assemblies for build agents |
| `Directory.Packages.props` | Central package versions |
| `.editorconfig` | Code style |
| `.gitignore` | Updated so the `BackupRestore` source folder isn't ignored |

### `src/DatabaseBackupRestoreTool.Common`
| File | Purpose |
|---|---|
| `Configuration/AppSettings.cs`, `IAppSettingsProvider.cs`, `AppConfigSettingsProvider.cs` | Typed settings loaded from App.config (env-var expansion, relative paths, defaults) |
| `Configuration/AppRuntimeInfo.cs` | App session ID, start time, version |
| `Configuration/AppDirectoryInitializer.cs` | Creates the data, scripts, logs and reports folders |
| `Constants/AppConstants.cs`, `ConfigKeys.cs`, `AuditCategories.cs` | Constants |
| `Helpers/Guard.cs`, `PathHelper.cs`, `OperationResult.cs`, `IClock.cs`, `FormatHelper.cs`, `EnvironmentInfo.cs` | Helpers. `PathHelper.CombineWithinRoot` blocks path traversal |
| `Logging/IAppLogger.cs`, `SerilogAppLogger.cs`, `SanitizedException.cs` | Logging abstraction with masking of messages, arguments and exceptions |
| `Logging/ISensitiveDataMasker.cs`, `SensitiveDataMasker.cs` | Masks passwords, tokens, auth headers, GitHub tokens, URL credentials |
| `Logging/InMemoryLogSink.cs`, `ILogEntryStore.cs`, `LogEntry.cs`, `LoggingBootstrapper.cs` | Rolling file + in-memory sink for the UI |
| `Models/*.cs` | Workflow step IDs and states, status enums, `AppDatabaseStatus`, `AuditEntry` |
| `Security/ISecretProtector.cs`, `DpapiSecretProtector.cs` | DPAPI (CurrentUser) encryption for secrets |
| `Security/ICurrentUserService.cs` | Windows identity (user, machine, elevation) |
| `DependencyInjection/CommonServiceCollectionExtensions.cs` | `AddCommonServices()` |

### `src/DatabaseBackupRestoreTool.Data`
| File | Purpose |
|---|---|
| `SqlServer/IAppDatabaseConnectionFactory.cs`, `AppDatabaseConnectionFactory.cs` | Application-database connections (timeout, Application Name) |
| `SqlServer/SqlCommandExtensions.cs` | Stored-procedure commands with typed parameters |
| `SqlServer/SqlErrorNumbers.cs` | Error numbers handled explicitly (4060, 18456, 2812, …) |
| `Repositories/IApplicationDatabaseRepository.cs`, `ApplicationDatabaseRepository.cs` | Application-database health and schema check |
| `Repositories/IAuditLogRepository.cs`, `AuditLogRepository.cs` | Audit insert and read |
| `DependencyInjection/DataServiceCollectionExtensions.cs` | `AddDataServices()` |
| `GitHub/`, `BackupRestore/` | Reserved for Phases 3 and 6–7 |

### `src/DatabaseBackupRestoreTool.Business`
| File | Purpose |
|---|---|
| `Models/SessionState.cs`, `WorkflowStepStatus.cs`, `DashboardSnapshot.cs` | Session state and dashboard data |
| `Interfaces/*.cs`, `Services/AppSessionContext.cs` | Thread-safe session state with change events |
| `Services/WorkflowStateService.cs` | 12-step workflow rules (prerequisites, optional steps, current step) |
| `Services/DashboardService.cs` | Builds the dashboard snapshot; raises app-DB status changes |
| `Services/AuditService.cs` | Audit to database and log, with back-off when the database is unavailable |
| `Validators/ValidationResult.cs`, `AppSettingsValidator.cs` | Start-up configuration validation |
| `DependencyInjection/BusinessServiceCollectionExtensions.cs` | `AddBusinessServices()` |

### `src/DatabaseBackupRestoreTool.UI`
| File | Purpose |
|---|---|
| `Program.cs` | Start-up sequence and global exception handlers |
| `App.config`, `app.manifest` | Settings and connection string; DPI awareness, Windows 10/11 compatibility, long paths |
| `Infrastructure/CompositionRoot.cs` | DI wiring |
| `Forms/MainForm(.Designer).cs` | Shell: sidebar, header, content host, status bar, `Ctrl+1…0` / `F5` |
| `Forms/DashboardForm(.Designer).cs` | Dashboard |
| `Forms/ModulePlaceholderForm(.Designer).cs` | Placeholder for modules from later phases |
| `Controls/*.cs` | `SidebarButton`, `CardPanel`, `KpiCard`, `StatusBadge`, `WorkflowStepItem`, `ThinProgressBar` |
| `Navigation/*.cs` | Module catalogue, navigation service, form factory, `IModulePage` |
| `Services/*.cs` | Dialog and status-bar services |
| `Theme/*.cs` | Colours, fonts, glyphs, DPI scaling, drawing helpers, icon loader |
| `Models/BadgeKind.cs`, `StatusPresentation.cs` | Consistent status text and colours |
| `Resources/AppIcon.ico` | Application icon (16–256 px) |

### `tests/DatabaseBackupRestoreTool.Tests` (NUnit)
`SensitiveDataMaskerTests`, `PathHelperTests`, `AppConfigSettingsProviderTests`,
`DpapiSecretProtectorTests` (Windows only), `FormatHelperTests`, `InMemoryLogSinkTests`,
`WorkflowStateServiceTests`, `AppSettingsValidatorTests`, `AppSessionContextTests`,
`ApplicationDatabaseRepositoryTests`.

### `database/ApplicationDatabase`
| File | Purpose |
|---|---|
| `000_CreateDatabase.sql` | Creates `DatabaseBackupRestoreTool` (idempotent) |
| `001_Phase1_CoreSchema.sql` | Tables `SchemaVersion`, `AppSetting`, `AuditLog`; trigger `TR_AuditLog_PreventChange`; procedures; role `DbToolApplication`; schema version 1 |
| `Deploy-ApplicationDatabase.cmd` | Runs the scripts in order with `sqlcmd -b` |

## 3. Project references and NuGet packages

| Project | Project references | NuGet packages | Framework references |
|---|---|---|---|
| Common | – | Serilog 4.2.0, Serilog.Sinks.File 6.0.0, M.E.DependencyInjection.Abstractions 8.0.2 | System.Configuration, System.Security |
| Data | Common | Microsoft.Data.SqlClient 5.2.2, M.E.DependencyInjection.Abstractions 8.0.2 | – |
| Business | Common, Data | M.E.DependencyInjection.Abstractions 8.0.2 | – |
| UI | Common, Data, Business | Microsoft.Extensions.DependencyInjection 8.0.1 | System.Windows.Forms, System.Drawing |
| Tests | Common, Data, Business | NUnit 3.14.0, NUnit3TestAdapter 4.6.0, Microsoft.NET.Test.Sdk 17.11.1 | System.Configuration |

All projects: Microsoft.NETFramework.ReferenceAssemblies 1.0.3 (build-time only).

## 4. SQL scripts and stored procedures

| Object | Type | Notes |
|---|---|---|
| `dbo.SchemaVersion` | table | Version 1 recorded by the script |
| `dbo.AppSetting` | table | Seeded with `AuditRetentionDays = 365` |
| `dbo.AuditLog` | table | Indexed by time, category and correlation ID |
| `dbo.TR_AuditLog_PreventChange` | trigger | Blocks UPDATE (error 50100) and DELETE (50101), except through the purge procedure |
| `dbo.usp_App_GetSchemaInfo` | procedure | Schema version, server, database, version, edition. Always returns one row |
| `dbo.usp_AuditLog_Insert` | procedure | Validated insert; returns `@AuditLogId` |
| `dbo.usp_AuditLog_GetRecent` | procedure | Newest entries first; `@Top` clamped to 1–1000 |
| `dbo.usp_AuditLog_Purge` | procedure | Batched delete of entries older than N days (minimum 30) |
| `dbo.usp_AppSetting_Get` / `usp_AppSetting_Upsert` | procedures | Settings read / insert-or-update |
| `DbToolApplication` | role | EXECUTE on the four application procedures only |

## 5. Visual Studio configuration

1. Install Visual Studio 2022 (17.2 or later) with the **.NET desktop development** workload. In
   *Individual components*, tick **.NET Framework 4.8 targeting pack**.
2. Open `DatabaseBackupRestoreTool.sln`. NuGet restore runs automatically. If it doesn't, use
   *Tools → NuGet Package Manager → Package Manager Settings → Clear All NuGet Cache(s)* and rebuild.
3. Right-click **DatabaseBackupRestoreTool.UI** → **Set as Startup Project**.
4. Build once (`Ctrl+Shift+B`) before opening a form in the designer. Custom controls must be
   compiled before the designer can show them. They then appear in the Toolbox under
   *DatabaseBackupRestoreTool.UI Components*.
5. Open forms in the designer with `Shift+F7` (for example `Forms\DashboardForm.cs`).
6. Deploy the application database (see `docs/Installation-and-Configuration.md` §3), or keep the
   default LocalDB connection string and run `Deploy-ApplicationDatabase.cmd`.
7. Press `F5`.

## 6. Testing instructions

### 6.1 Unit tests
*Test → Run All Tests* (Test Explorer). Command-line alternative:
```bash
dotnet test DatabaseBackupRestoreTool.sln
```
**Expected:** 59 tests, all passing on Windows (including the 2 DPAPI tests).

### 6.2 Manual tests

| # | Action | Expected result |
|---|---|---|
| M1 | Start the application (app DB deployed) | The window opens on the Dashboard. Header badges show **App DB: Ready** (green) and **Not connected** (grey). The status bar shows the app DB status, "Not connected", `v1.0.0-phase1` and the clock |
| M2 | Look at the workflow card | "0 of 12 steps completed". Step 1 is highlighted as current ("Ready"). Step 4 is "Ready". All others say "Requires step N". Step 12 says "Execute scripts or run tests first" |
| M3 | Look at System status | Application DB badge, target `(localdb)\MSSQLLocalDB / DatabaseBackupRestoreTool`, Schema "Version 1 · SQL Server …", your Windows user, machine, .NET Framework 4.8.x, folder paths |
| M4 | Click each sidebar item, or press `Ctrl+1` … `Ctrl+9`, `Ctrl+0` | The page and header title change, the active item gets a blue accent bar, and placeholder pages show the planned phase, form name and capabilities. The status bar says "<Module> will be available in Phase N." |
| M5 | Click step 1 or **Continue: Enter connection details** | Opens Database Connections (placeholder) |
| M6 | Click a locked step (for example step 2) | Nothing happens (hand cursor only on unlocked steps); the grey hint under the title names the prerequisite |
| M7 | Press `F5` on the dashboard, or click **Refresh** | "Checking application database…", then "Dashboard updated at hh:mm:ss" |
| M8 | **Open scripts folder** / **Open logs folder** / **Open today's log** | Explorer or the default text editor opens `%LOCALAPPDATA%\DatabaseBackupTool\…` |
| M9 | Change the `AppDatabase` connection string to `Data Source=NoSuchServer;…`, restart | The window opens immediately. After the connection timeout (15 s) the badge shows **App DB: Unreachable** with the SQL error in the yellow message bar. The UI stays responsive throughout |
| M10 | Change the `AppDatabase` connection string to `Initial Catalog=NoSuchDb`, restart | **App DB: Not deployed** with deployment instructions |
| M11 | Set `DefaultCommandTimeoutSeconds` to `abc`, restart | A start-up error dialog lists "DefaultCommandTimeoutSeconds must be a whole number." and the app exits |
| M12 | Start a second instance | "Database Backup Restore Tool is already running in this Windows session." |
| M13 | Open the newest `Logs\app-*.log` | Start-up lines with version, user and .NET version, audit lines (`AUDIT Application/ApplicationStarted`), no passwords |
| M14 | In SSMS: `SELECT TOP 5 * FROM DatabaseBackupRestoreTool.dbo.AuditLog ORDER BY AuditLogId DESC;` | `ApplicationStarted` / `ApplicationExited` rows with your user and machine |
| M15 | In SSMS: `UPDATE DatabaseBackupRestoreTool.dbo.AuditLog SET Details = 'x';` | Error 50100 "Audit log entries cannot be modified." |
| M16 | Windows display scaling 150%, restart | Layout scales; text is crisp; nothing clipped at 1366×768 (the page scrolls if the window is smaller than the minimum dashboard size) |

## 7. Verification performed for this delivery

The following was run in a Linux build container. Windows-only behaviour (DPAPI, the Visual
Studio designer, real Windows rendering) still needs the manual checks above.

| Check | Result |
|---|---|
| `dotnet build` of the full solution (net48 reference assemblies) | ✅ 0 errors, 0 warnings |
| Unit tests (NUnit console under Mono) | ✅ 57 passed, 2 skipped (DPAPI: Windows only) |
| Application launched under Mono + virtual display; dashboard and navigation (`Ctrl+2`) inspected via screenshots | ✅ Layout, sidebar, badges, workflow stepper, activity feed, placeholder page |
| SQL scripts deployed twice to SQL Server 2022 with `sqlcmd -b` | ✅ Idempotent, schema version 1 |
| 10 procedure behaviour checks (insert, read, update/delete blocked, validation, purge guard and purge, upsert, role can execute, role cannot read tables or run admin procedures) | ✅ All passed |
| 8 Data-layer checks against SQL Server 2022 (Ready, NotInitialized for a missing DB (4060) and a missing schema (2812), Unreachable for a bad login (18456) with the password not echoed, NotConfigured, audit round-trip) | ✅ All passed |

## 8. Validation checklist

- [ ] Solution opens in Visual Studio 2022 and builds without errors or warnings
- [ ] All unit tests pass in Test Explorer
- [ ] `MainForm`, `DashboardForm` and `ModulePlaceholderForm` open in the Windows Forms designer
- [ ] Application database deployed; dashboard shows **App DB: Ready**
- [ ] All 10 sidebar modules reachable by mouse and keyboard (`Ctrl+1…0`)
- [ ] Workflow shows 12 steps with correct initial states; current step highlighted
- [ ] Continue button and step clicks navigate to the right module
- [ ] Activity grid updates live; log file written under `%LOCALAPPDATA%\DatabaseBackupTool\Logs`
- [ ] No secrets in the log file
- [ ] Invalid configuration is reported at start-up; second instance blocked
- [ ] Audit rows written for application start and exit; audit rows cannot be updated
- [ ] UI stays responsive when the application database is unreachable
- [ ] Layout acceptable at 100% and 150% display scaling

## 9. Notes and known limitations

- **DPI:** the application is *system* DPI aware. It is crisp on the primary monitor's scaling.
  Windows bitmap-stretches it on a secondary monitor with different scaling. Per-monitor V2 can be
  evaluated in Phase 10. It needs extra work in .NET Framework Windows Forms.
- **Icons:** sidebar and card icons use the *Segoe MDL2 Assets* font (Windows 10/11). Where the
  font is missing, icons are hidden and the layout still works.
- **Session state:** in Phase 1 nothing changes the workflow state yet, because the dashboard
  reflects a fresh session. Each later phase updates `IAppSessionContext`, and the dashboard
  refreshes automatically.
- **Schema upgrades:** every phase that adds tables ships the next numbered script (002, 003, …)
  and increases `AppConstants.ExpectedAppDatabaseSchemaVersion`. The dashboard reports
  "Update required" until the script is applied.
