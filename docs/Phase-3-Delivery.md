# Phase 3: GitHub repository and branch selection

**Status:** delivered for review. Phase 4 (download of the SQL scripts) starts only after approval.

## 1. Scope delivered

| Requirement | Delivered |
|---|---|
| `RepositoryManagementForm` with Git provider, repository URL, owner and name, access token, branch, SQL script folder | ✅ Plus API URL (GitHub Enterprise Server) and profile name |
| Test repository connection | ✅ Shows the authenticated user, token scopes, rate limit, repository visibility, default branch, number of branches and access level, or a classified error with advice |
| Retrieve repositories / select a repository | ✅ "List": repositories visible to the token, or an owner's public repositories without a token |
| Retrieve branches / select a branch | ✅ "Branches": default branch first, then by name; protected branches marked |
| Select the folder containing SQL scripts | ✅ Folder tree of the branch head with `.sql` counts per folder (including sub-folders). Selecting a folder lists its scripts with sizes. The most likely folder is suggested |
| Refresh repository files | ✅ **Refresh** reloads the branch head and tree and reports new commits |
| Display the current commit SHA | ✅ Commit SHA, message, author and date; also in the banner and on the dashboard |
| Show selected repository, branch and last synchronisation time | ✅ Banner ("refreshed HH:mm"), dashboard KPI, workflow steps 4–6 |
| Private repositories with secure authentication | ✅ Token sent only as a Bearer header, only over https, only to the configured API host; DPAPI-protected when remembered; never shown, logged or audited |
| Architecture ready for more providers | ✅ `IGitRepositoryProvider` + `IGitProviderFactory`; GitHub is the first implementation |
| No hard-coded repositories, branches or paths | ✅ |
| Download SQL scripts | ➡️ Phase 4. This phase stops at selecting the repository, branch and folder, and lists the scripts there. Nothing is downloaded or executed |

## 2. Files

### Created
| File | Purpose |
|---|---|
| `database/ApplicationDatabase/003_Phase3_RepositoryProfiles.sql` | Schema v3: `dbo.RepositoryProfile` + 5 procedures |
| `src/…Common/Models/GitModels.cs` | Provider type, repository settings/profile, repository, branch, commit, tree entry, rate limit, connection-test result |
| `src/…Common/Helpers/GitNameRules.cs` | Owner / repository / branch / SHA rules; **safe relative path** rule (no `..`, drive letters, backslashes, reserved device names…) |
| `src/…Data/GitHub/IGitRepositoryProvider.cs`, `GitProviderFactory.cs`, `GitApiContext.cs`, `GitProviderException.cs` | Provider abstraction and error model |
| `src/…Data/GitHub/GitHubRepositoryProvider.cs` | GitHub REST API v3 client (HttpClient + System.Text.Json) |
| `src/…Data/Repositories/IRepositoryProfileRepository.cs`, `RepositoryProfileRepository.cs` | Stored-procedure access to repository profiles |
| `src/…Business/Models/RepositoryModels.cs` | `RepositoryRequest`, `RepositorySnapshot` (folders, `.sql` counts, unsafe paths), `ActiveRepository`, `UseRepositoryResult` |
| `src/…Business/Services/RepositoryUrlParser.cs` | Understands `owner/repo`, https and git@ URLs, `/tree/...` links and Enterprise hosts; detects credentials pasted into URLs |
| `src/…Business/Validators/RepositorySettingsValidator.cs` | Per-operation validation (test, list, branches, load, save) |
| `src/…Business/Services/GitErrorAdvisor.cs` | Advice for invalid tokens, not found / no access, SSO, rate limits, network and proxy problems |
| `src/…Business/Interfaces/IRepositoryService.cs`, `Services/RepositoryService.cs` | Test, list, load contents, use, activate, refresh, delete, clear |
| `src/…Business/Interfaces/IActiveRepositoryContext.cs`, `Services/ActiveRepositoryContext.cs` | The selection used by Phase 4 (token kept DPAPI-protected) |
| `src/…UI/Forms/RepositoryManagementForm(.Designer).cs` | The module screen |
| `tests/…/Fakes/FakeHttpHandler.cs`, `RepositoryFakes.cs` + 6 test classes | 102 new unit tests |

### Modified
| File | Change |
|---|---|
| `Directory.Packages.props`, `Data.csproj` | System.Text.Json 8.0.5, System.Net.Http |
| `Common/Constants/AppConstants.cs` | Expected schema version 3 |
| DI registrations, `ModuleFormFactory`, `ModuleCatalog` (phase 3), `CompositionRoot` | Wiring |
| `Deploy-ApplicationDatabase.cmd` | Runs script 003 |
| `Directory.Build.props` | Version `1.0.0-phase3` |

## 3. NuGet packages

| Package | Version | Project | Why |
|---|---|---|---|
| System.Text.Json | 8.0.5 | Data | JSON parsing of GitHub API responses (supports .NET Framework 4.6.2+; 8.0.5 contains the security fixes of the 8.0.x line) |

Framework reference: `System.Net.Http`. LibGit2Sharp isn't used: reading files needs no clone, and
the REST API avoids native binaries and local repository copies.

## 4. SQL (schema version 3)

| Object | Notes |
|---|---|
| `dbo.RepositoryProfile` | Unique (OwnerUserName, ProfileName); `rowversion`. CHECK constraints: provider, https API URL, **token must be `dpapi:v1:…`**, folder can't start with `/` or contain `..` / `\`, commit SHA is hex |
| `usp_RepositoryProfile_List` | Owner's profiles; **never returns the token** |
| `usp_RepositoryProfile_Get` | One profile; token returned only with `@IncludeToken = 1` |
| `usp_RepositoryProfile_Save` | Insert or update; `@TokenAction` Keep / Replace / Clear; errors 50301 duplicate name, 50302 changed elsewhere, 50303 not found, 50304/50305 invalid input (50305 = unprotected token) |
| `usp_RepositoryProfile_Delete` | Owner-scoped |
| `usp_RepositoryProfile_MarkRefreshed` | Stores the branch head seen at refresh; returns the new row version |
| Grants | EXECUTE on the five procedures to `DbToolApplication` |

## 5. How to use it

1. **Repository URL:** paste `https://github.com/owner/repo` (or `git@…`, or type `owner/repo`) and
   press Enter. Owner, repository and API URL are filled in. For GitHub Enterprise Server the API
   URL becomes `https://<server>/api/v3`.
2. **Access token** (required for private repositories):
   - Fine-grained token: *Repository access* → the repository; *Permissions* → **Contents: Read-only**
     (Metadata: Read-only is added automatically).
   - Classic token: the **repo** scope for private repositories, no scope for public ones.
   - Organisations with SAML SSO: authorise the token for the organisation ("Configure SSO").
3. **Test Connection** (optional): checks the token and repository and fills the branch list.
   Nothing is saved.
4. **Branches:** loads the branches and the contents of the selected (default) branch. Pick
   another branch in the drop-down to load it.
5. In **Repository contents**, click the folder that contains the SQL scripts; its `.sql` files
   (including sub-folders) are listed.
6. **Use Repository:** saves the selection as a profile and makes it active. Dashboard steps 4–6
   are then completed and step 7 (download, Phase 4) becomes available.
7. Later: double-click a saved repository to re-activate it (refreshes the branch head), or press
   **Refresh** in the banner to pick up new commits.

## 6. Security notes

| Topic | Implementation |
|---|---|
| Token storage | DPAPI (CurrentUser) via `ISecretProtector`. The database rejects anything else. Stored only if *Remember token* is ticked |
| Token in transit | Only as `Authorization: Bearer`, only over https. The API URL must be https without credentials, query or fragment |
| Token leakage | Pagination links are followed only within the configured API base. Error messages, logs and audit entries contain no token (verified by tests). The log masker also recognises `ghp_` / `github_pat_` tokens |
| Pasted credentials | A URL like `https://user:token@github.com/...` is rejected with advice to use the token field |
| Untrusted repository content | Owner, repository and SHA values are validated and URL-escaped. Tree paths that aren't safe local paths (`..`, absolute, `C:`, `\`, `CON`, trailing dots…) are excluded and reported, ready for Phase 4's download |
| Response limits | 64 MB per response; pagination capped (500 repositories, 1000 branches); no redirects followed |
| Proxy | The Windows system proxy is used with your Windows credentials (corporate NTLM proxies) |

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 233 tests, all passing on Windows (including the 2 DPAPI tests).

### 7.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| R1 | `Deploy-ApplicationDatabase.cmd`, start the app | Dashboard **App DB: Ready**, schema *Version 3* |
| R2 | Open **Repository Management** (`Ctrl+3`) | Banner "No repository"; empty contents; Use Repository disabled |
| R3 | Paste `https://github.com/<owner>/<public-repo>`, press Enter | Owner and Repository filled in; status "Repository … recognised" |
| R4 | **Test Connection** without a token | "Access OK", authenticated: anonymous, rate limit 60/hour, visibility *Public*, default branch, branches; warning about anonymous access |
| R5 | Same with a valid token | Authenticated as your login, token scopes (or "fine-grained"), rate limit 5,000/hour |
| R6 | Invalid token → Test | "Failed", HTTP 401, advice to create a new token; the token appears nowhere on screen or in the log |
| R7 | Private repository without a token | "Failed", 404, advice that private repositories need a token |
| R8 | With a token: Repository **List** | Drop-down of your repositories (owned, collaborator, organisation); selecting one loads its branches |
| R9 | **Branches** | Branch list with the default first; default branch contents loaded; folder tree with `.sql` counts; most likely folder selected; scripts listed with sizes |
| R10 | Choose another branch in the drop-down | Contents reload for that branch (new commit SHA) |
| R11 | Click folders in the tree | Script folder field updates; file list and summary update; a folder without scripts shows a warning |
| R12 | **Use Repository** | Banner "Selected" with repository, branch, folder, script count, commit and refresh time; profile saved and listed; dashboard steps 4–6 completed |
| R13 | Use a folder without `.sql` files | Confirmation "contains no .sql files. Use it anyway?" |
| R14 | Push a commit to the branch, then **Refresh** | "The branch has new commits…" message; new SHA in the banner |
| R15 | Restart, double-click the saved repository | Re-activated without re-entering the token (if remembered) |
| R16 | Untick *Remember token*, Use, restart, double-click a private repository | Asks for the token |
| R17 | Paste `https://user:ghp_xxx@github.com/o/r` | Error icon on the URL field: remove credentials, use the token field |
| R18 | `SELECT ProfileName, ProtectedToken FROM dbo.RepositoryProfile` | Tokens start with `dpapi:v1:`; `Logs\app-*.log` and `dbo.AuditLog` contain no token |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 233 tests: 231 passed, 2 skipped (DPAPI: Windows only) |
| Schema v1–v3 deployed twice to SQL Server 2022 | ✅ Idempotent |
| Integration harness: real GitHub API + SQL Server 2022, 20 checks | ✅ All passed (below) |
| UI under Mono, against the real GitHub API | ✅ Typed `owner/repo`, loaded branches and contents (folder tree with counts, file list), Use Repository, banner, dashboard steps 4–6 completed |

Integration checks:
- Against this repository (read-only): repository info, branch list (default first), head commit,
  recursive tree (193 entries), rate limit.
- Classified errors for an inaccessible repository and an unreachable host.
- Service: test connection, load contents, use repository (saved profile + active selection +
  session), profile list without the token.
- Procedures: duplicate name (50301), token stored protected and returned only by Get, stale edit
  (50302), plain-text token refused (50305), mark refreshed, owner isolation.
- Activating a saved profile.
- No token in audit entries.

The build sandbox authenticates GitHub requests through its own proxy. So the live tests ran
without an explicit token, and an inaccessible repository returned the proxy's 403 instead of
GitHub's 404. The token handling itself (header, host restriction, error mapping) is covered by the
unit tests with a fake HTTP layer. **Please run R5–R8 and R15–R16 with a real token on Windows.**

## 9. Validation checklist

- [ ] Schema v3 deployed; dashboard **App DB: Ready**
- [ ] Test Connection works with and without a token and saves nothing
- [ ] Repositories and branches can be listed and selected; private repositories work with a token
- [ ] The folder tree shows `.sql` counts; the selected folder's scripts are listed
- [ ] Commit SHA, message, author and refresh time are shown
- [ ] Use Repository saves the profile and activates the selection; dashboard steps 4–6 complete
- [ ] Saved repositories can be re-activated, refreshed and deleted
- [ ] Tokens are never shown or logged; stored only as `dpapi:v1:…`
- [ ] Error messages explain invalid tokens, missing access, SSO, rate limits and network problems

## 10. Notes

- **"Last synchronisation time"** in this phase is the last refresh of the branch head (the
  repository's state). Phase 4 adds the download time of the local script copies.
- Very large repositories: if GitHub truncates the tree, the screen says so and asks before using
  the selection.
- Changing the repository, branch, folder or commit resets "downloaded" and "selected" script counts,
  so stale local copies can't be executed by mistake (Phase 4/5).
