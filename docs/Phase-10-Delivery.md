# Phase 10: Security, error handling and complete application testing

**Status:** delivered for review. This is the last phase of the plan. All ten phases are now delivered.

## 1. Scope delivered

### 1.1 Section 12 of the specification (security and execution safety)

| Requirement | Delivered | Where |
|---|---|---|
| Secure database credential storage | ✅ Passwords in saved connection profiles are encrypted with Windows DPAPI (current user). The database refuses anything else (CHECK constraint). New in Phase 10: `DatabaseBackupRestoreTool.exe /protect-config` encrypts the `<connectionStrings>` section of the configuration file with DPAPI (`/unprotect-config` reverses it), and the security check reports a plain-text SQL password as **Fail** | Phases 2 and 10 |
| Secure GitHub token storage | ✅ DPAPI, current user, only when *Remember token* is ticked. The database refuses an unprotected token | Phase 3 |
| Role-based access | ✅ **New.** Four roles: Viewer, Developer, DBA and Administrator. They are assigned to Windows accounts or groups and resolved by SQL Server. Every business service checks the role before it changes anything, and the pages disable what the role does not allow and say why | Phase 10 |
| Audit logging | ✅ Append-only `dbo.AuditLog` (deletes are refused by a trigger). It records connections, downloads, executions, backups, restores, tests, exports, **refusals**, role and policy changes, and purges. New: the **Audit Log** tab searches by category, outcome, period and text | Phases 1–10 |
| SQL injection prevention (application database) | ✅ Stored procedures with typed parameters only. The application login has EXECUTE permission only and no table access (verified: error 229). LIKE wildcards are escaped in the database | Phases 1–10 |
| SQL script validation | ✅ Parsed with the SQL Server parser (ScriptDom) before the review. Syntax errors block execution, and destructive statements are listed | Phase 5 |
| Confirmation before destructive SQL operations | ✅ The review dialog lists the destructive statements per script and needs explicit confirmation. On production you must type the database name | Phase 5 |
| Production database protection | ✅ Detected by name patterns or by a profile marked Production. New: production operations need the **DBA** role, and the **security policy** can forbid execution, restore or testing on production altogether. Restoring over production is **off by default** | Phases 5–10 |
| Backup verification | ✅ `RESTORE VERIFYONLY` with checksum after each backup. A backup before production execution is **required by policy** (on by default) | Phases 6 and 10 |
| Prevention of accidental duplicate execution | ✅ Exclusive application lock per target database (any computer); warning when the same script and hash already ran there; single instance per Windows session; buttons locked while a run is active | Phase 5 |
| Never execute downloaded scripts automatically | ✅ Downloading never executes anything. Execution starts only from **Run Selected / Run All** followed by the review and confirmation | Phases 4 and 5 |
| No passwords, tokens or secrets in logs | ✅ `SensitiveDataMasker` is applied to every log entry, audit detail, error message, error dialog and copied error details. The security check verifies it with probe secrets | Phases 1–10 |

### 1.2 Error handling (new)

- **Unexpected errors** (on the UI thread, in background tasks, or a fatal background-thread exception) are shown in a single **error dialog**. It shows:
  - the masked message;
  - an **error ID** such as `E-20261204-153012-7F3A`, which is also written to the log so support can find the entry;
  - **Show Details**, **Copy Details** and **Open Log Folder** buttons.
- The details are masked too: no password or token reaches the screen or the clipboard.
- **Repeated errors:** the same error within 5 seconds opens only one dialog, and the log records how many were suppressed. A second error while the dialog is open never opens a second dialog.
- **Fatal errors** read *Close Application*. Recoverable errors return to the page.
- **Expected failures** (connection refused, SQL error, access denied, file locked and so on) are still shown by each page as a plain message, as in Phases 2–9.

### 1.3 Settings page (new, sidebar **Settings**)

| Tab | Content |
|---|---|
| **Your Access** | Your Windows account, machine, role, and where the role comes from: user assignment, group assignment, default role, *roles not configured* or *offline*. A table of all 14 permissions with the minimum role for each and whether you have it |
| **Security Policy** | Edited by Administrators; everyone else sees it read-only. Default role; allow script execution on production; require a verified backup before production execution; allow restore over production; allow testing on production; audit retention (30–3650 days); **Purge Old Entries**. Saving lists every change and warns about changes that weaken protection |
| **Roles** | Visible to DBA and above; Administrators can change it. Role assignments to Windows users or groups, with notes, granted by and when. Assign, change or remove a role. The last Administrator can never be removed or demoted |
| **Audit Log** | DBA and above. Filters by category, outcome and period, plus text search (up to 1000 entries); select an entry to see its full details |
| **Security Check** | 13 checks: application database credentials, encryption, schema, role assignments, identity verification, default role, production detection, production execution, production restore, secret masking, DPAPI, process privileges, single instance, GitHub transport. Each is Pass, Warning, Fail or Information, with an explanation |
| **Configuration** | The effective settings (secrets masked), the configuration file and whether its connection strings are encrypted, and buttons that open the data, logs and configuration folders |

### 1.4 Roles and permissions

| Permission | Minimum role |
|---|---|
| View reports, export reports, connect to a database (without saving the profile) | Viewer |
| Manage connection profiles, manage repositories, download scripts and change their order, execute scripts, run tests, create backups | Developer |
| Restore databases, **any operation on a production database**, view the audit log | DBA |
| Change the security policy, purge the audit log, manage roles | Administrator |

How the role is resolved:

- **Windows authentication** to the application database: SQL Server determines the Windows account and its groups (`ORIGINAL_LOGIN()`, `IS_MEMBER`), so the client cannot claim another identity.
- **SQL Server authentication:** the Windows name reported by the application is used, and the security check shows a warning.
- **Several assignments:** if the user has both a user assignment and group assignments, the **highest** role wins.
- **No assignment:** the user gets the policy's **default role**, which is **Viewer** by default.
- **Roles not configured:** until the first Administrator is assigned, everyone is Administrator. The status bar and the Settings page warn about this.
  - Deploying `009` assigns Administrator to the Windows login that runs it.
- **Application database unavailable:** the user gets `OfflineRole` from the configuration (Developer by default, capped at Developer). Production operations, restores and settings stay unavailable.
- **Refreshing the role:** the role is read at start-up, in the background, and again before each protected operation when it is older than 15 minutes (1 minute while offline). A change made on the Settings page applies immediately.

Server-side protection:

- Role, policy and purge procedures can be executed only by members of the new database role **`[DbToolAdministrator]`**. The application role `[DbToolApplication]` gets error 229 on them.
- The procedures validate their input (error numbers 50901–50912) and write their own audit entries, including the SQL login. A change made outside the application is therefore audited as well.

### 1.5 Complete application testing

- **Regression:**
  - all unit tests (705);
  - the SQL Server checks of Phases 5–9;
  - a new set of 44 Phase 10 checks.
- **Test plan:** the end-to-end test plan for the whole application on Windows is in section 8.3.

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/009_Phase10_Security.sql` | Schema v9: `AppRole`, `AppUserRole`, `PrincipalNameList`, role resolution, role list/save/delete, audit search, validated `usp_AppSetting_Upsert`, audited `usp_AuditLog_Purge`, `[DbToolAdministrator]`, policy defaults, first Administrator |
| `src/…Common/Security/AppRole.cs`, `AppPermission.cs` | Roles, the 14 permissions, the minimum role of each and their descriptions |
| `src/…Common/Security/ConnectionStringInspector.cs` | Reads a connection string's authentication, encryption and server without exposing the password |
| `src/…Common/Models/SecurityModels.cs` | Role assignment, audit entry and criteria models |
| `src/…Common/Configuration/ConfigurationProtection.cs` | DPAPI protection of `<connectionStrings>` (`/protect-config`, `/unprotect-config`), state and file path |
| `src/…Common/Logging/ErrorReport.cs` | Error ID, masked message and masked details |
| `src/…Data/Repositories/ISecurityRepository.cs`, `SecurityRepository.cs` | Role resolution, assignments, policy, audit search and purge, with errors 229 and 509xx translated into messages |
| `src/…Business/Models/SecurityModels.cs` | `UserAccess`, `SecurityPolicy`, role source, security check results, configuration summary |
| `src/…Business/Interfaces/IAuthorizationService.cs`, `Services/AuthorizationService.cs` | Role and policy resolution, cache and refresh, `AuthorizeAsync`, `AuthorizeProductionAsync`, audited refusals, offline role |
| `src/…Business/Interfaces/ISecurityAdministrationService.cs`, `Services/SecurityAdministrationService.cs` | Roles, policy (changed keys only), audit search and purge, security checks, configuration summary, assignment validation |
| `src/…UI/Forms/SettingsForm.cs` (+ `.Designer.cs`) | The Settings page (6 tabs) |
| `src/…UI/Forms/ErrorDialog.cs` (+ `.Designer.cs`) | The error dialog |
| `src/…UI/Infrastructure/ErrorReporter.cs` | Global error handling: logs with the error ID, shows the dialog, suppresses repeats |
| `src/…UI/Infrastructure/RoleGate.cs` | Role-based enabling of page buttons, with the reason as a tooltip (also over disabled buttons) |
| `tests/…/Business/AuthorizationServiceTests.cs`, `SecurityAdministrationServiceTests.cs`, `Common/ErrorReportTests.cs`, `Fakes/SecurityFakes.cs` | New tests and test doubles |
| `docs/Phase-10-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Business/Services/ConnectionService.cs`, `RepositoryService.cs`, `ScriptWorkspaceService.cs`, `ScriptExecutionService.cs`, `BackupService.cs`, `RestoreService.cs`, `TestingService.cs`, `ReportService.cs` | Role and production policy checked before every change. Execution requires the pre-execution backup on production when the policy says so. A Viewer can connect but not save a profile |
| `src/…Business/Validators/AppSettingsValidator.cs`, `Common/Configuration/AppSettings.cs`, `AppConfigSettingsProvider.cs`, `Constants/ConfigKeys.cs` | `OfflineRole` (Viewer or Developer) |
| `src/…Common/Security/ICurrentUserService.cs` | Windows groups of the current user (SIDs translated to names) |
| `src/…UI/Forms/DatabaseConnectionForm.cs`, `RepositoryManagementForm.cs`, `SqlScriptExecutionForm.cs`, `DatabaseBackupForm.cs`, `DatabaseRestoreForm.cs`, `SqlScriptTestingForm.cs`, `ExecutionReportForm.cs` | Buttons gated by role through `RoleGate` |
| `src/…UI/Forms/ExecutionReviewDialog.cs` | Shows that the policy requires the backup on production (the box cannot be cleared) |
| `src/…UI/Forms/MainForm.cs` | Role shown next to the user name; status bar warnings for *roles not configured* and *offline* |
| `src/…UI/Program.cs` | `/protect-config` and `/unprotect-config`; global error handlers through `ErrorReporter`; role read in the background at start-up |
| `src/…UI/Services/DialogService.cs` | Errors with details use the error dialog |
| `src/…UI/App.config` | `OfflineRole`; `/protect-config` mentioned next to the connection string |
| DI registrations, `CompositionRoot.cs`, `ModuleCatalog.cs`, `IModuleFormFactory.cs`, `AppConstants.cs`, `Directory.Build.props`, `Deploy-ApplicationDatabase.cmd` | Settings page and services, schema version 9, version `1.0.0` |
| Existing tests and fakes | Services now get an authorization service. New tests cover Viewer and Developer refusals and the production policy |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Final status, schema v9, roles, configuration protection, security policy |

## 3. Project references and NuGet packages

**No new packages and no new project references.** The security layer uses:
- the framework's `System.Security.Principal`, for Windows groups;
- `System.Configuration`, for protected configuration;
- `System.Security.Cryptography`, for error IDs and DPAPI.

All of these were already referenced.

## 4. SQL (schema version 9)

Run `Deploy-ApplicationDatabase.cmd` again, or run `009_Phase10_Security.sql` in SSMS. It requires version 8 and is idempotent.

**Run it with your own Windows login**: that login becomes the first Administrator.

| Object | Purpose |
|---|---|
| `dbo.AppRole` | Viewer (1), Developer (2), DBA (3), Administrator (4) |
| `dbo.AppUserRole` | One role per Windows account or group: PrincipalName (unique, case-insensitive), PrincipalType (User/Group), RoleName, Notes, GrantedBy, GrantedUtc |
| `dbo.PrincipalNameList` | Table type: the caller's group names (used with SQL Server authentication) |
| `usp_Security_ResolveRole` | The caller's assignments. With Windows authentication it uses `ORIGINAL_LOGIN()` and `IS_MEMBER`, not the names sent by the client. Also returns whether any Administrator exists and whether the identity was verified |
| `usp_AppRole_List`, `usp_AppUserRole_List` | Lists for the Settings page |
| `usp_AppUserRole_Save`, `usp_AppUserRole_Delete` | Assign, change or remove a role. Single name without wildcards (50902), valid role (50904), never remove or demote the last Administrator (50906), concurrent removal (50907). Audited with the SQL login |
| `usp_AppSetting_Upsert` | Now validates `Security.*` values (50910–50912) and audits every change with old and new value |
| `usp_AuditLog_Purge` | At least 30 days (50010); the purge itself is audited |
| `usp_AuditLog_Search` | Category, outcome, period `[from, to)`, literal text (LIKE wildcards escaped), Top 1–5000 |
| `[DbToolAdministrator]` | Database role allowed to run the four administrative procedures. It is a member of `[DbToolApplication]`. EXECUTE on `usp_AppSetting_Upsert` and `usp_AuditLog_Purge` is revoked from `[DbToolApplication]` |
| `dbo.AppSetting` rows | `Security.DefaultRole` = Viewer, `AllowProductionScriptExecution` = true, `RequireBackupBeforeProductionExecution` = true, `AllowRestoreOverProduction` = **false**, `AllowProductionTesting` = true. `AuditRetentionDays` already existed (365) |

The administrators of the tool need both:

- the **Administrator** role in the tool;
- a SQL Server login in `[DbToolAdministrator]`.

The role alone is not enough when their login is only in `[DbToolApplication]`: the database refuses the change and the message says which role is missing.

```sql
USE [DatabaseBackupRestoreTool];
CREATE USER [DOMAIN\DbToolAdmins] FOR LOGIN [DOMAIN\DbToolAdmins];
ALTER ROLE [DbToolAdministrator] ADD MEMBER [DOMAIN\DbToolAdmins];
```

## 5. Visual Studio configuration

Nothing changes in the solution or project settings.
1. Pull the branch and build the solution (`Ctrl+Shift+B`). The result should be 0 errors and 0 warnings.
2. Deploy schema v9 (section 4) to the application database in `App.config`.
3. Optional: set `OfflineRole` in `App.config` (`Developer` or `Viewer`).
4. Optional, with SQL Server authentication to the application database: after building, run the following from the output folder:
   ```bash
   DatabaseBackupRestoreTool.exe /protect-config
   ```
   It encrypts the connection strings in `DatabaseBackupRestoreTool.exe.config` on that computer (exit code 0; 4 on failure).
5. F5. The status bar shows your role next to your user name.

## 6. Security and safety notes

| Topic | Measure |
|---|---|
| Defence in depth | The pages disable buttons, the business services check the role again before acting, and the database refuses administrative procedures to non-administrator logins. Each layer works without the others |
| Identity | With Windows authentication, SQL Server decides who the user is and which groups they belong to. With SQL Server authentication the application's Windows name is used, and the security check warns about it |
| Refusals | Every refused operation is audited: category *Security*, action *AccessDenied*, with the permission and target. The user gets a message naming the role needed and their current role |
| First Administrator | Until one exists, everyone is Administrator. A warning is shown, and assigning the first Administrator to *someone else* asks for confirmation, because you lose the right to change roles afterwards |
| Lock-out protection | The last Administrator cannot be removed or demoted (enforced in the database) |
| Policy changes | Saved key by key, audited with the old and new values. The confirmation names every change that weakens protection |
| Audit log | Deletes are refused by a trigger. Purge is limited to entries older than at least 30 days, is Administrator-only, and is itself audited. Search text is a parameter, and LIKE wildcards are escaped |
| Offline | Without the application database the role is at most Developer, so there are no production operations, no restores and no settings changes |
| Errors | The error dialog and the copied details are masked. The error ID links the dialog to the full log entry |
| Configuration | `/protect-config` uses DPAPI (machine scope), so the file is useless on another computer. A plain-text SQL password in the file is reported as **Fail** by the security check |

## 7. How to use it

1. Deploy schema v9 with your Windows login: you are the first Administrator.
2. Open **Settings → Roles**:
   - assign **DBA** to your DBA group, for example `CONTOSO\SQL-DBAs`;
   - assign **Developer** to your developer group;
   - add a second Administrator.
3. On **Security Policy**:
   - choose the default role (Viewer is safest);
   - decide whether scripts may run on production and whether a restore may replace a production database;
   - **Save Policy**.
4. **Security Check → Run Checks**: fix every *Fail* and review the *Warning* entries.
5. Users see their role in the status bar and on **Your Access**. Buttons they cannot use are disabled, and hovering over one shows the reason.
6. DBAs and Administrators review activity on **Audit Log**.

## 8. Testing instructions

### 8.1 Unit tests
Test Explorer → Run All. **Expected:** 705 tests, all passing on Windows (including the 2 DPAPI tests).

New and changed tests cover:
- **Authorization:**
  - permissions per role and minimum roles;
  - user, group, highest-of-both and default role;
  - roles not configured;
  - offline role, capped at Developer;
  - production operations need DBA;
  - policy switches for execution, restore and testing;
  - refusals audited;
  - stale role re-read;
  - `Changed` raised;
  - SQL authentication marked unverified.
- **Security administration:**
  - role save and remove, with validation (wildcards, brackets, quotes, unknown role);
  - first-Administrator warning, including when the assignment is for someone else;
  - last Administrator;
  - Viewer and DBA refusals;
  - policy saves only changed keys and lists weakening changes;
  - audit search criteria;
  - purge by retention;
  - all 13 security checks, including a plain-text password and the masking probe;
  - the configuration summary with secrets masked.
- **Services:**
  - Viewer can connect but not save;
  - Viewer cannot download, reorder, manage repositories, execute, back up, restore or test;
  - Developer is refused on production;
  - the policy forbids production execution or testing;
  - the backup is required on production.
- **Error report:**
  - error ID format;
  - masked message and details;
  - first line only, limited to 500 characters;
  - AggregateException unwrapped;
  - fatal flag.
- **Settings validation:** `OfflineRole` and the protected configuration section.

### 8.2 SQL Server checks (performed, section 9)
Run against SQL Server 2022 with a least-privilege application login (`DbToolApplication`) and an administrative login (`DbToolAdministrator`).

### 8.3 Complete application test plan (Windows)

Prepare:
- an application database on schema v9;
- a test server with a database `RecruitmentDB`, a database whose name contains `Prod` (for example `SalesProd`), and a GitHub repository with a few `.sql` scripts;
- two Windows accounts:
  - **admin**, the one that deployed v9;
  - **dev**, which you assign Developer.

| # | Module | Action | Expected result |
|---|---|---|---|
| A1 | Start-up | Start as admin | Dashboard *App DB: Ready*, schema *Version 9*; status bar *Administrator* |
| A2 | Settings | **Your Access** | Role Administrator through your user assignment; all 14 permissions allowed |
| A3 | Settings | **Roles**: assign Developer to `DOMAIN\dev`, DBA to a group, Administrator to a second account | Saved; listed with *granted by* you; three *RoleAssigned* audit entries |
| A4 | Settings | Remove your own Administrator assignment while it is the only one | Refused: last Administrator |
| A5 | Settings | **Security Policy**: default role Viewer, untick *Allow script execution on production*; Save | The confirmation lists both changes and warns that none weakens protection; *SettingChanged* audit entries |
| A6 | Settings | **Security Check** | No *Fail*; with Windows authentication *Identity verification: Pass* |
| A7 | Connections | Test Connection, Make Connection, save a profile for `RecruitmentDB` | Connected; the profile is saved with its DPAPI-protected password (if using SQL authentication) |
| A8 | Repository | Enter the repository, load branches, choose the folder, **Use Repository** | Commit SHA shown, `.sql` count per folder |
| A9 | SQL Scripts | **Download** | Files under `DatabaseScripts\<Repository>\<Branch>`, verified; nothing executed |
| A10 | SQL Scripts | Select scripts, **Run Selected**, review with backup ticked, confirm | Backup verified, scripts run with live status, session SUCCESS |
| A11 | SQL Scripts | Run the same scripts again | Duplicate warning in the review |
| A12 | SQL Scripts | Start a run from a second computer on the same database while one runs | Refused: another run holds the lock |
| A13 | Backup | Full backup of `RecruitmentDB` with verification | Succeeded, *Verified* |
| A14 | Restore | Restore that backup as `RecruitmentDB_Test` | Restored and verified |
| A15 | Restore | Try to replace `SalesProd` | Refused: the policy does not allow restoring over production |
| A16 | Testing | Run tests on `RecruitmentDB_Test` | Pass/fail results; changes rolled back |
| A17 | Reports | Open **Reports**, export PDF, Excel, CSV and TXT | Four files open in their programs; no passwords |
| A18 | Production | Connect to `SalesProd` as admin and Run Selected | Refused: the policy does not allow script execution on production. Reset the policy and try again: a typed confirmation and a forced backup are required |
| B1 | Roles | Sign in as **dev**; start | Status bar *Developer*. On Settings, **Security Policy** is read-only, and **Roles** and **Audit Log** say that the DBA role is needed |
| B2 | Roles | As dev: Backup page, Restore page | Backup allowed; **Start Restore** disabled, and hovering over it says DBA is needed |
| B3 | Roles | As dev: connect to `SalesProd` and Run Selected | Refused: production needs the DBA role; *AccessDenied* in the audit log |
| B4 | Roles | Remove dev's assignment (as admin); dev clicks **Refresh** on Settings | dev becomes Viewer: execution, download, backup and profile saving disabled with reasons; reports still work |
| B5 | Roles | As a member of the DBA group | Restore allowed, Audit Log tab visible, Security Policy read-only |
| C1 | Audit | As admin, **Audit Log**: category *Security*, outcome *Failure* | The refusals from B3 and A15 |
| C2 | Audit | Purge old entries | Confirmation; entries older than the retention removed; an *AuditLogPurged* entry |
| C3 | Audit | In SSMS: `DELETE FROM dbo.AuditLog WHERE AuditLogId = 1` | Error 50101: the audit log is append-only |
| D1 | Errors | Stop SQL Server of the application database while the tool runs, then open **Execution History** | A plain message; the tool keeps running |
| D2 | Errors | Restart the tool with the application database unreachable | Status bar *Developer (offline)* warning; production operations and restore unavailable |
| D3 | Errors | Unexpected error (for example a damaged `preferences.json` edited by hand) | Error dialog with error ID; **Show Details** masked; **Copy Details** works; the same ID is in the log |
| E1 | Configuration | Change the application database connection string to SQL authentication with a password; run **Security Check** | *Application database credentials: Fail* |
| E2 | Configuration | Run `DatabaseBackupRestoreTool.exe /protect-config`, restart, **Security Check** | The file shows `<EncryptedData>`; the check passes; the tool still connects |
| E3 | Logs | Search the log folder for the SQL password and the GitHub token | Not found |

## 9. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 705 tests: 703 passed, 2 skipped (DPAPI: Windows only) |
| Schema v0–v9 deployed to SQL Server 2022; 008 and 009 deployed again | ✅ Idempotent |
| Phase 10 checks: SQL Server 2022 **on Linux**, application login plus administrative login | ✅ 44/44 passed (below) |
| Regression on schema v9: Phase 5 (21), Phase 6 (28), Phase 7 (46), Phase 8 (45) and Phase 9 (32) checks | ✅ All passed (172 checks) |
| UI under Mono with the real forms and services (simulated data), as Administrator and as Viewer | ✅ Settings tabs, policy confirmation, role assignment, audit search, security check, role-gated buttons with reasons, error dialog: screenshots supplied |

What the Phase 10 checks covered:
- **Database protection:**
  - audit rows cannot be deleted (50101);
  - the application login has no table access and cannot run the administrative procedures (229);
  - the application refuses role changes made with that login and names `[DbToolAdministrator]`.
- **Role resolution:**
  - roles not configured → Administrator;
  - SQL authentication → identity not verified;
  - after the first Administrator, others get the default role;
  - a group's DBA role beats a lower user assignment;
  - names match case-insensitively;
  - with no assignment, the default role applies.
- **Assignments:**
  - saved and audited with the SQL login;
  - listed through the application login;
  - wildcards rejected before and in the database (50902);
  - an unknown role rejected (50904);
  - the last Administrator cannot be removed or demoted (50906);
  - a Viewer cannot assign roles even with the administrative login.
- **Policy:**
  - DBA refused;
  - only changed keys saved and audited;
  - the new default role applies immediately;
  - invalid role, boolean and retention values rejected (50910–50912).
- **Audit:**
  - a DBA can search;
  - text search is literal;
  - the category, outcome and period filters work;
  - a DBA cannot purge;
  - purge by retention is audited.
- **Refusals:** a Viewer is refused and the refusal is audited.
- **Offline:** the role is capped at Developer, and production operations are refused.
- **Security check:** all 13 checks run; a plain-text password is flagged; the masking probe passes.

Findings fixed during verification:
1. **The first Administrator could lock out the person assigning it.** Assigning Administrator to someone else while roles were not configured immediately turned the assigning user into a Viewer. That behaviour is correct, but it was unexpected. The confirmation now warns about it.
2. **Role reasons were invisible on disabled buttons.** Windows shows no tooltips for disabled controls. `RoleGate` now shows the reason when the mouse is over a disabled button, wrapped to a readable width.
3. **Error dialog layout.** Part of the hidden details box was visible and the buttons could be cut off. The dialog now sizes itself to its content when it opens and when the details are shown or hidden.
4. **Safe defaults broke earlier checks.** Restore over production is now off by default, so the Phase 5 and Phase 7 checks needed an explicit policy. The checks were updated; the defaults stay safe.
5. **Settings page polish:** column widths, label spacing, selection colours, and the audit detail pane not filling when the first entry is selected automatically.

Under Mono on Linux the application cannot open SQL connections, so the screenshots use simulated data. The
repositories and services were verified against SQL Server 2022 (above). Windows-only behaviour was not tested in this delivery:
- DPAPI;
- Windows group resolution;
- protected configuration;
- the elevated-process check.

**Please run the test plan in section 8.3 on Windows.**

## 10. Validation checklist

- [ ] Schema v9 deployed with your Windows login; you are Administrator (status bar and **Your Access**)
- [ ] Roles assigned to Windows users and groups; the last Administrator cannot be removed
- [ ] Developer, DBA and Viewer see exactly the permissions in section 1.4; disabled buttons say why
- [ ] Production execution, restore and testing follow the security policy; restore over production is off by default
- [ ] A verified backup is taken before production execution when the policy requires it
- [ ] Refusals, role changes, policy changes and purges appear in the audit log; the audit log cannot be deleted from
- [ ] Audit Log search works for DBAs and Administrators; purge only for Administrators
- [ ] Security Check shows no *Fail*
- [ ] `/protect-config` encrypts the connection strings and the tool still starts
- [ ] Unexpected errors show the error dialog with an error ID that is found in the log; no secrets in the dialog, clipboard or logs
- [ ] The complete application test plan (A1–E3) passes on Windows

## 11. Final deliverables (section 15 of the specification)

| # | Deliverable | Where |
|---|---|---|
| 1 | Complete Visual Studio solution | `DatabaseBackupRestoreTool.sln` (4 projects + tests) |
| 2 | WinForms app on .NET Framework 4.8 | `src/DatabaseBackupRestoreTool.UI` |
| 3 | SQL Server connection management | Phase 2: Database Connections |
| 4 | GitHub repository and branch integration | Phase 3: Repository Management |
| 5 | SQL script file management | Phase 4: SQL Scripts (download, preview, order) |
| 6 | Execution engine | Phase 5: Run Selected / Run All |
| 7 | Backup and restore | Phases 6 and 7 |
| 8 | Script testing | Phase 8 |
| 9 | Execution history and logs | Phases 5 and 9 |
| 10 | PDF / Excel / CSV / TXT exports | Phase 9 |
| 11 | Installation and configuration guide | `docs/Installation-and-Configuration.md` |
| 12 | Complete source code | This repository, branch `ClaudeCode` |

## 12. Notes and possible follow-ups

- **PDF character set:** the PDF still uses the standard fonts. Names outside Windows-1252 print as `?` in PDF only. Embedding a Unicode font would need a font file in the deployment.
- **SQL Server authentication to the application database:** it works, but roles then rely on the Windows name reported by the client. Windows authentication is recommended (security check warning).
- **Group membership:** changes to Windows group membership apply after the user signs in to Windows again. This is how Windows tokens work.
- **Installer:** deployment is xcopy, as described in the installation guide. An MSI or MSIX installer was not part of the specification.
