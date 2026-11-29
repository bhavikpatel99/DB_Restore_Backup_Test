# Phase 2: SQL Server connection configuration and Test Connection

**Status:** delivered for review. Phase 3 starts only after approval.

## 1. Scope delivered

| Requirement | Delivered |
|---|---|
| `DatabaseConnectionForm` with server/IP, instance or port, database, authentication type, user name and password, encryption, trust server certificate, profile name | ✅ Also: environment (Dev/Test/UAT/Production), connect timeout, application intent, multi-subnet failover |
| **Test Connection**: test without saving; show success/failure, SQL Server version, server and database name, duration, detailed errors | ✅ Also shows edition, login, auth scheme, encryption actually negotiated, transport and permissions (sysadmin / db_owner / can back up). Failures get plain-language advice plus technical details |
| **Make Connection**: establish the connection and save it as a reusable profile | ✅ Enabled only after a successful test of exactly the values on screen. Re-tests before connecting |
| Switch between saved profiles | ✅ Profile list (double-click / Enter / Connect). Active profile marked; environment badge per profile |
| Windows and SQL Server authentication | ✅ |
| Passwords stored securely (DPAPI or Credential Manager), never in plain text | ✅ DPAPI (CurrentUser). The database rejects anything that is not DPAPI-protected (CHECK constraint + procedure check) |
| Never display passwords or write them to logs | ✅ Masked password box (copy disabled); never re-displayed; masked connection string; audit/log entries verified to contain no password |
| Active connection status and selected database | ✅ Banner on the page, header badge, status bar, dashboard KPI and workflow steps 1–3 |
| Production protection (groundwork for Phase 5) | ✅ Production detection by environment or name patterns; red badge; confirmation before connecting |

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/002_Phase2_ConnectionProfiles.sql` | Schema v2: `ConnectionProfile`, `ConnectionProfileUsage`, 5 procedures, grants |
| `src/…Common/Models/ConnectionEnums.cs` | `SqlAuthenticationType`, `ConnectionEncryptMode`, `ConnectionApplicationIntent`, `DatabaseEnvironment` |
| `src/…Common/Models/ConnectionSettings.cs` | Connection values (never the password); display server; test fingerprint |
| `src/…Common/Models/ConnectionProfile.cs` | Saved profile (protected password, row version, usage) |
| `src/…Common/Models/ServerConnectionInfo.cs`, `ConnectionTestResult.cs` | Test outcome and server facts |
| `src/…Data/SqlServer/ConnectionPurpose.cs`, `ITargetConnectionStringFactory.cs`, `TargetConnectionStringFactory.cs` | Injection-safe connection strings (`SqlConnectionStringBuilder`); pooling per purpose; masked display version |
| `src/…Data/SqlServer/ISqlServerProbe.cs`, `SqlServerProbe.cs` | Connection test with server/permission query, database list, error capture (masked) |
| `src/…Data/Repositories/IConnectionProfileRepository.cs`, `ConnectionProfileRepository.cs`, `RepositoryConflictException.cs` | Profile procedures; duplicate/concurrency/not-found mapped to typed conflicts |
| `src/…Business/Models/ConnectionModels.cs` | `ConnectionRequest`, `MakeConnectionResult`, `ProductionAssessment`, `ActiveConnection` |
| `src/…Business/Validators/ConnectionSettingsValidator.cs` | Field-level validation (server format, instance rules, port, SQL login, encryption warnings) |
| `src/…Business/Interfaces/IConnectionService.cs`, `Services/ConnectionService.cs` | Test / Make / switch / delete / list databases / disconnect |
| `src/…Business/Interfaces/IActiveConnectionContext.cs`, `Services/ActiveConnectionContext.cs` | The active connection for all later modules (decrypts the password only when a connection string is built) |
| `src/…Business/Interfaces/IProductionDetector.cs`, `Services/ProductionDetector.cs` | Production classification |
| `src/…Business/Services/SqlErrorAdvisor.cs` | Plain-language advice for login, database, network, instance, TLS/certificate, timeout and client-library errors |
| `src/…UI/Forms/DatabaseConnectionForm(.Designer).cs` | The module screen |
| `src/…UI/Models/ComboItem.cs`, `Controls/NativeMethods.cs` | Combo items; placeholder (cue) text |
| `tests/…/Fakes/ConnectionFakes.cs` and 5 new test classes | 72 new unit tests |
| `docs/Phase-2-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `Common/Constants/AppConstants.cs` | Expected schema version 2; name length limits |
| `Common/Configuration/*`, `UI/App.config` | Default production patterns now `prod,prd,live,production` |
| `Business/Validators/ValidationResult.cs` | Field-level errors and warnings |
| `Data/…/DataServiceCollectionExtensions.cs`, `Business/…/BusinessServiceCollectionExtensions.cs`, `UI/Infrastructure/CompositionRoot.cs` | Registrations |
| `UI/Navigation/IModuleFormFactory.cs`, `ModuleCatalog.cs` | Database Connections opens the real form; current phase = 2 |
| `UI/Theme/ThemeHelper.cs`, `AppTheme.cs` | Disabled primary buttons are visibly muted |
| `database/ApplicationDatabase/Deploy-ApplicationDatabase.cmd` | Runs script 002 |
| `Directory.Build.props` | Version `1.0.0-phase2` |

## 3. Project references and NuGet packages
No new packages and no new project references. Phase 2 uses Microsoft.Data.SqlClient 5.2.2 (Data) and
`System.Security` DPAPI (Common), which are already referenced.

## 4. SQL scripts and stored procedures (schema version 2)

Run `002_Phase2_ConnectionProfiles.sql` after `001`, or run `Deploy-ApplicationDatabase.cmd`, which
runs all of them. Until it is applied, the dashboard shows **App DB: Update required**.

| Object | Notes |
|---|---|
| `dbo.ConnectionProfile` | Unique (OwnerUserName, ProfileName). `rowversion` for optimistic concurrency. CHECK constraints: valid enums, SQL login has a user name, Windows profiles never hold a password, **password must be `dpapi:v1:…`**, port 1–65535, timeout 1–300 |
| `dbo.ConnectionProfileUsage` | LastUsedUtc, LastTestSucceededUtc and UseCount, kept separate so using a profile doesn't change its row version. Cascade delete |
| `usp_ConnectionProfile_List` | The owner's profiles. Returns `HasSavedPassword`, **not** the protected password |
| `usp_ConnectionProfile_Get` | One profile of the owner, including the protected password |
| `usp_ConnectionProfile_Save` | Insert or update; `@PasswordAction` Keep / Replace / Clear; errors 50201 duplicate name, 50202 changed by another session, 50203 not found, 50204/50205 invalid input (50205 = unprotected password) |
| `usp_ConnectionProfile_Delete` | Owner-scoped delete |
| `usp_ConnectionProfile_MarkUsed` | Usage tracking |
| Grants | EXECUTE on the five procedures to `DbToolApplication`. No table access |

## 5. Visual Studio configuration
No new configuration. Pull, build, and run `Deploy-ApplicationDatabase.cmd` again; it is idempotent.

## 6. How it works

```text
 Fill in details ──► [Test Connection] ── validation (field icons, no network) ──► probe (no pooling) ──► result panel
                                                                                       │ success
                                                                                       ▼
                         Make Connection enabled for exactly these values ──► [Make Connection]
                                                                                       │
             production? ─► confirm ─► re-test ─► protect password (DPAPI) ─► save profile ─► set active connection
                                                                                       │           │
                                                       app DB unavailable: connected for this session + warning
                                                       duplicate name / changed elsewhere: stop, show field error
```

- **Password handling:** typed → DPAPI-protected immediately → stored only if *Remember password* is
  ticked. A saved password is never shown; leave the box empty to keep it, or type a new one to
  replace it. The active connection keeps only the protected value. It is decrypted briefly when a
  connection string is built.
- **Profiles are per Windows user.** DPAPI ties the stored password to the account (and machine)
  that saved it, so every procedure filters on the owner.
- **Production:** the environment is set to Production, or a configured pattern matches a word in
  the server, instance, database or profile name. Examples: `SQLPROD01`, `PRODDB`,
  `RecruitmentDB_Prod`, `ProductionDb`. Words like `Products`, `ProductCatalog` or `Livery` don't
  match.

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 131 tests, all passing on Windows (including the 2 DPAPI tests).

### 7.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| C1 | Run `Deploy-ApplicationDatabase.cmd`, start the app | Dashboard: **App DB: Ready**, schema *Version 2* |
| C2 | Open **Database Connections** (`Ctrl+2`) | Banner "Not connected"; profile list "No saved profiles yet…"; result panel "Not tested"; Make Connection disabled (muted blue) |
| C3 | Click **Test Connection** with an empty form | Error icons next to Server and Database; red summary below the fields; no network call |
| C4 | Server `(localdb)\MSSQLLocalDB`, Database `master`, Windows Authentication → **Test Connection** | "Connection successful": server, database, SQL Server version, edition, Windows Authentication (NTLM/KERBEROS), your login, encryption, permissions, duration. Profile name suggested. **Make Connection** enabled |
| C5 | Change any connection field (e.g. timeout) | Make Connection disabled again until you re-test |
| C6 | Click **List DBs** | Drop-down lists the databases you can open |
| C7 | **Make Connection** | Banner green "Connected"; profile appears in the list with a green dot and DEV badge; header badge "Connected: master"; dashboard steps 1–3 completed |
| C8 | SQL Server authentication with a wrong password → Test | "Connection failed", error 18456, advice about login name and password; the password appears nowhere in the panel |
| C9 | Correct SQL login, *Remember password* ticked → Test → Make; then **New**, select the profile again | Password box empty with grey text "saved password - leave empty to keep it". Double-click the profile: connects without typing |
| C10 | Same with *Remember password* unticked; then double-click the profile | "This profile does not store a password…"; the password box gets focus |
| C11 | Database name `Sales_Prod` (or Environment = Production) | Red **PRODUCTION** badge and explanation while typing; confirmation dialog on Make Connection; red header badge after connecting |
| C12 | Save a second profile with an existing name | "A connection profile named … already exists"; error icon on Profile name; not connected |
| C13 | Server `10.255.255.1`, timeout 30 → Test → **Cancel** | Stops within about a second; "Cancelled" |
| C14 | Encryption *Mandatory*, Trust unticked, against a server with a self-signed certificate | Advice explains the untrusted certificate (install a trusted certificate, or tick Trust for development servers only) |
| C15 | **Delete** a profile | Confirmation; removed from the list |
| C16 | **Disconnect** | Banner and header back to "Not connected"; dashboard steps 1–3 no longer completed (step 2 stays completed after a successful test) |
| C17 | `Logs\app-*.log` and `SELECT * FROM dbo.AuditLog` | TestConnection / MakeConnection / CreateProfile / SwitchProfile / Disconnect entries with server, database, login and duration, and **no passwords** |
| C18 | `SELECT ProfileName, ProtectedPassword FROM dbo.ConnectionProfile` | Values start with `dpapi:v1:` and can't be read |
| C19 | Start the app as a different Windows user | Their profile list does not contain your profiles |
| C20 | Empty `AppDatabase` connection string, restart, test and connect | Works for the session; profile list explains that profiles can't be saved |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build (full solution) | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 131 tests: 129 passed, 2 skipped (DPAPI: Windows only) |
| Schema v2 deployed twice to SQL Server 2022 (`sqlcmd -b`) | ✅ Idempotent |
| Schema rules | ✅ Plain-text password rejected by CHECK (547) and procedure (50205); Windows profile stored without user/password; names trimmed; invalid enums rejected; role can't read the table (229) |
| Integration harness (real Data + Business code against SQL Server 2022), 27 checks | ✅ All passed (see below) |
| UI under Mono + virtual display | ✅ Form layout, validation summary, production badge, disabled-button styling, failure panel and advice |

Integration checks:
- Success with Mandatory + trust: version, edition, login, auth scheme, TCP, encrypted = TRUE, sysadmin.
- Untrusted self-signed certificate, Mandatory and Strict: certificate advice.
- Wrong password: 18456, password not echoed.
- Unknown database: 4060.
- Unreachable port: network advice in 2.5 s.
- Cancellation within 300 ms.
- Least-privilege login: no db_owner, no backup rights, encryption flag unknown without VIEW SERVER STATE.
- Database list for sa and for the least-privilege login.
- Make Connection saves the profile; the list hides the protected password; the stored value is protected; profiles are isolated per owner.
- MarkUsed keeps the row version.
- Duplicate name → 50201.
- Editing without retyping keeps the saved password.
- Stale edit → 50202.
- Switching profile connects.
- The active connection string opens a pooled connection.
- A profile without a saved password asks for one.
- Production flag from the profile name.
- Delete.
- 20 audit entries without any password.

**Defects found and fixed during verification:**
1. Switching to a saved profile established the connection *without* its password: the test
   passed, but the first real use would have failed. The unit test now checks the established
   connection, not just the test.
2. TLS certificate failures (error -2146893019, "SSL Provider" handshake) got the generic handshake
   advice instead of certificate advice.
3. Network failures reported with error number 0 got generic advice.
4. Error classification read stack traces, so a missing client DLL was described as a certificate
   problem. It now uses only messages, and has its own advice.
5. The production name rule flagged `Products`, `ProductCatalog` and `Livery`.
6. Long checkbox captions were clipped; disabled primary buttons looked clickable.
7. Validation-icon handling queried every control on the form. This hangs Mono's ErrorProvider;
   it now updates only the fields that have errors.

## 9. Validation checklist

- [ ] Schema v2 deployed; dashboard shows **App DB: Ready**
- [ ] Test Connection works for Windows and SQL authentication and saves nothing
- [ ] Results show success/failure, server, database, version, authentication, duration and a clear error with advice
- [ ] Make Connection is enabled only after a successful test of the current values
- [ ] Make Connection saves the profile and shows the active connection (page banner, header, status bar, dashboard)
- [ ] Saved profiles can be selected, connected (switch), edited and deleted
- [ ] Passwords: never shown, never in logs or audit, stored only as `dpapi:v1:…`, optional *Remember password*
- [ ] Production profiles are flagged and need confirmation
- [ ] The UI stays responsive during tests; Cancel works
- [ ] Without an application database you can still test and connect for the session

## 10. Notes

- **DPAPI scope:** a saved password can only be decrypted by the same Windows user on the same
  machine (or with a roaming profile). On another machine, connecting asks for the password again.
- **Encryption reporting:** the "encrypted" flag comes from `sys.dm_exec_connections` and needs VIEW
  SERVER STATE. Without it, the requested encryption mode is shown alone.
- **Mono-only artefacts during verification:** SqlClient's native SNI library doesn't exist on
  Linux, so real connections were verified with the .NET 8 harness. This doesn't affect Windows,
  where the SNI DLLs ship in the output folder.
