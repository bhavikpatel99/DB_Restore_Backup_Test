# Phase 4: SQL script download and local folder management

**Status:** delivered for review. Phase 5 (Run Selected / Run All) starts only after approval.

## 1. Scope delivered

| Requirement (section 5 of the specification) | Delivered |
|---|---|
| Download SQL scripts from the selected repository folder into a dedicated local folder | ✅ **Download scripts** on the new **SQL Scripts** screen (`Ctrl+4`). Files are fetched by their Git blob SHA from the commit shown in the banner, so a download is always one consistent commit |
| Folder layout `DatabaseBackupTool\DatabaseScripts\RepositoryName\BranchName\…` | ✅ `<ScriptsFolder>\<Repository>\<Branch>\` with the repository folder's sub-folders preserved. `feature/x` becomes `feature_x`. Two repositories with the same name from different owners get `Repo (owner)` |
| Preserve the repository folder structure | ✅ `procs\usp_X.sql` in the repository is `…\Branch\procs\usp_X.sql` locally |
| View downloaded SQL files | ✅ Grid: execution order, script name, sub-folder, size, last modified, status |
| Search by name | ✅ Search box (name or folder, case-insensitive) and an **Only differences** filter |
| Preview content | ✅ Read-only preview with SQL syntax highlighting (keywords, comments, strings, `GO`), encoding detection (UTF-8/UTF-16 with BOM, UTF-8, Windows-1252) and line count. A script that isn't downloaded yet is previewed straight from the repository |
| Select individual scripts / select all / deselect all | ✅ Check boxes, **Select all**, **Deselect all**, `Space` on a row. Only downloaded scripts can be selected; the selection keeps execution order and survives a rescan |
| Configurable execution order | ✅ Natural order of the relative path (`2_x.sql` before `10_x.sql`), shown in the **#** column. Phase 5 uses this order and lets you change it before a run |
| Refresh from GitHub | ✅ **Download scripts** downloads only what changed; **Rescan** re-reads the local folder; the Repository Management **Refresh** reloads the branch head |
| Compare local files with the repository version | ✅ Each file's Git blob SHA is computed locally and compared with the repository tree and with the SHA recorded at download time. **Compare with repository** shows a unified line diff and says if only line endings differ |
| Clear warning when local files differ | ✅ Red **Local changes** banner, *Modified locally* / *Changed on both sides* status per file, "N differ from the repository" in the summary, and a status badge on the file details |
| File size, last modified date, commit SHA | ✅ Details panel: local size and modified time, repository size and blob SHA, local blob SHA, commit of the download. Banner: commit, download time, user |
| **Never overwrite modified local files without confirmation** | ✅ Locally modified files and files changed on both sides are listed in a confirmation dialog with every box **unticked**. Unticked files are kept. The same applies to scripts that were deleted from the repository. A folder that holds scripts from another folder or repository is renamed to `…archived-yyyyMMdd-HHmmss`, never deleted, and only after you confirm |
| Never execute downloaded scripts automatically | ✅ Phase 4 contains no execution code. Downloading, previewing and selecting never run anything. Execution arrives in Phase 5 and needs an explicit **Run Selected** or **Run All** |
| Do not log tokens or other secrets | ✅ The access token stays in the `Authorization` header. Logs and audit entries contain the repository, branch, folder, commit and counts only |

## 2. Files

### Created
| File | Purpose |
|---|---|
| `src/…Common/Helpers/GitBlobHasher.cs` | Git blob SHA-1 (`blob <size>\0<content>`), identical to `git hash-object`; SHA-256 for later reports |
| `src/…Common/Helpers/NaturalStringComparer.cs` | Natural, deterministic ordering of script paths |
| `src/…Common/Helpers/TextFileDecoder.cs` | BOM / UTF-8 / Windows-1252 decoding for preview and compare |
| `src/…Common/Models/ScriptManifest.cs` | Manifest (`.dbtool-manifest.json`) and local file models |
| `src/…Data/LocalScripts/ILocalScriptStore.cs`, `LocalScriptStore.cs` | File-system access: list `.sql` files, read with size limit, **atomic writes** (temporary file + replace), delete, archive (rename), manifest read/write. Every path is checked to stay inside the local root; reparse points (symbolic links, junctions) are never followed or written through |
| `src/…Business/Interfaces/IScriptWorkspaceService.cs` | Scan, plan, download, preview, compare, selection |
| `src/…Business/Services/ScriptWorkspaceService.cs` | Sync logic: local root, status per file, download plan, parallel verified download, manifest, audit, session state |
| `src/…Business/Services/TextDiff.cs` | Line diff (LCS) producing a unified diff with context |
| `src/…Business/Models/ScriptModels.cs` | `ScriptSyncState`, `ScriptFileInfo`, `ScriptWorkspace`, `SyncPlan`, `SyncDecisions`, `SyncProgress`, `SyncResult`, `ScriptPreview`, `ScriptComparison` |
| `src/…UI/Forms/SqlScriptExecutionForm.cs` (+ `.Designer.cs`) | The **SQL Scripts** screen: status banner, script grid, details, preview and diff. Phase 5 adds the execution part |
| `src/…UI/Forms/ConfirmFilesDialog.cs` (+ `.Designer.cs`) | "Tick the files you allow to be overwritten / deleted" dialog, everything unticked by default |
| `src/…UI/Controls/SqlRtfRenderer.cs` | RTF rendering for SQL highlighting, plain text and diffs (highlighting up to 400 KB; larger files are shown as plain text) |
| `tests/…/Common/ScriptHelpersTests.cs`, `Business/TextDiffTests.cs`, `Business/ScriptWorkspaceServiceTests.cs`, `Data/LocalScriptStoreTests.cs` | 35 new tests |
| `docs/Phase-4-Delivery.md` | This document |

### Modified
| File | Change |
|---|---|
| `src/…Common/Models/GitModels.cs` | `GitTreeEntry.Mode` and `IsSymbolicLink` |
| `src/…Data/GitHub/IGitRepositoryProvider.cs`, `GitHubRepositoryProvider.cs` | `GetBlobAsync`: raw blob download (`application/vnd.github.raw+json`), streamed with a size limit; tree mode parsed |
| `src/…Business/Models/RepositoryModels.cs` | Symbolic links in the repository are excluded from the script list and reported as unsafe |
| `src/…Business/DependencyInjection/…`, `src/…Data/DependencyInjection/…` | Registrations for `IScriptWorkspaceService` and `ILocalScriptStore` |
| `src/…UI/Navigation/IModuleFormFactory.cs`, `ModuleCatalog.cs`, `Infrastructure/CompositionRoot.cs`, `DatabaseBackupRestoreTool.UI.csproj` | SQL Scripts module wired in; current phase 4 |
| `src/…UI/Forms/DashboardForm.cs` | A hidden dashboard no longer overwrites the status bar message of the active screen |
| `tests/…/Fakes/RepositoryFakes.cs`, `Data/GitHubRepositoryProviderTests.cs` | Fake blobs and blob/tree-mode tests |
| `Directory.Build.props` | Version `1.0.0-phase4` |
| `README.md`, `docs/01-Architecture.md`, `docs/Installation-and-Configuration.md` | Phase 4 status, data design, folder layout |

## 3. NuGet packages

None added. Phase 4 uses `System.Text.Json` 8.0.5 (added in Phase 3) for the manifest.

## 4. SQL

**No schema change; the application database stays at version 3.** The architecture document planned
`ScriptSyncSnapshot` / `ScriptFile` tables. They were replaced by:

- the **manifest** `.dbtool-manifest.json` in each local folder: repository, branch, folder, API host,
  commit, download time and user, plus each file's path, blob SHA and size at download time. It
  belongs with the files, so it stays correct when the folder is copied, and it works even when the
  application database isn't configured;
- the existing **audit log** (`usp_AuditLog_Insert`): `Scripts / DownloadScripts` (repository,
  branch, folder, commit, counts) and `Scripts / ArchiveLocalScripts`.

Phase 5 records the exact file hash of every executed script in the execution history, so the
link between a run and the script content will be kept in the database.

## 5. How to use it

1. Select a repository, branch and script folder in **Repository Management** and click **Use Repository**.
2. Open **SQL Scripts** (`Ctrl+4`). Every script in the folder is listed as *Not downloaded*.
3. Click **Download scripts**. Progress is shown with a **Cancel** button. When it finishes the
   banner turns green: *Up to date*, with the commit and download time.
4. Click a script to see its details and preview. **Compare with repository** shows the
   differences; **Open file** shows the file in Windows Explorer.
5. Tick the scripts to run in Phase 5 (or **Select all**). Dashboard steps 7 and 8 are completed.

Statuses:

| Status | Meaning | What **Download scripts** does |
|---|---|---|
| Not downloaded | In the repository, no local copy | Downloads it |
| Up to date | Local file identical to the repository | Nothing |
| Newer in repository | The repository changed, the local file wasn't edited | Downloads the new version |
| Modified locally | The local file was edited after the download | **Asks.** Kept unless you tick it |
| Changed on both sides | Changed in the repository **and** edited locally | **Asks.** Kept unless you tick it |
| Missing locally | Downloaded before, then deleted locally | Downloads it again |
| Removed from repository | Deleted in the repository, still local | **Asks** whether to delete; kept unless ticked |
| Local only | A `.sql` file you added yourself | Never touched |

If the local folder holds scripts from a different repository folder (for example you changed the
script folder of the same branch), the download asks to **archive** the existing folder. It's renamed
to `<Branch>.archived-yyyyMMdd-HHmmss` next to the new one.

## 6. Security notes

| Topic | Measure |
|---|---|
| No automatic execution | No code path in Phase 4 executes SQL. Selection only records which local files Phase 5 may run |
| Integrity | Each downloaded file is hashed and must match the blob SHA from the commit tree, otherwise it's rejected and nothing is written. The manifest records what was downloaded, so later edits are detected |
| Overwrite protection | Edited, conflicting and removed files need an explicit tick in the confirmation dialog. Folders are archived (renamed), never deleted |
| Path safety | Repository paths are validated (no `..`, absolute paths, drive letters, device names). Every write is checked to stay inside the local root. Symbolic links in the repository are not downloaded; reparse points on disk are not followed or written through |
| Atomic writes | Content is written to a temporary file in the same folder and then replaces the target, so an interrupted download never leaves a half-written script. Read-only files are not overwritten |
| Limits | 25 MB per script, 4 parallel downloads, preview up to 2 million characters, diff size limit |
| Secrets | The token is sent only in the `Authorization` header to the configured API host. It is not in the manifest, logs, audit entries or status messages |
| Opening files | **Open file** / **Open folder** only show the location in Explorer; they never open a script with its associated program |

## 7. Testing instructions

### 7.1 Unit tests
Test Explorer → Run All. **Expected:** 268 tests, all passing on Windows (including the 2 DPAPI tests).

New tests cover: Git blob SHA reference values, natural order, decoding, diff output, atomic writes,
path traversal refusal, read-only files, manifest round trip and corruption, archiving, every sync
status, download with integrity failure, no overwrite without confirmation, confirmed overwrite,
removed files, local-only files, folder mismatch with archiving, branch and owner folder names,
selection, preview, compare (including line-ending-only differences), symbolic links, raw blob
requests and the blob size limit.

### 7.2 Manual tests (Windows)

| # | Action | Expected result |
|---|---|---|
| S1 | Open **SQL Scripts** without a selected repository | Banner "No repository selected" with a hint; the main button reads **Select repository...** and opens Repository Management |
| S2 | Select a repository and folder (Phase 3), open **SQL Scripts** | All scripts *Not downloaded*, in natural order; banner shows repository, branch, folder, commit and the local path |
| S3 | Click a script, **Preview** | Repository content with syntax highlighting; status bar shows source, lines and encoding |
| S4 | **Download scripts** | Progress, then *Up to date* everywhere; files under `%LOCALAPPDATA%\DatabaseBackupTool\DatabaseScripts\<Repo>\<Branch>\` with sub-folders; `.dbtool-manifest.json` present |
| S5 | Compare a downloaded file with the repository on GitHub | Byte-identical (also for files with a BOM or CRLF line endings) |
| S6 | Edit a downloaded script in Notepad, click **Rescan** | Red banner *Local changes*; file *Modified locally*; summary "1 differ from the repository" |
| S7 | **Compare with repository** | Unified diff with your added/removed lines in green/red |
| S8 | **Download scripts**, leave the box unticked, **Continue** | Status bar "1 kept local"; your edit is still in the file |
| S9 | **Download scripts**, tick the file, **Continue** | "1 overwritten"; file matches the repository again |
| S10 | **Download scripts**, **Cancel** in the dialog | Nothing is changed |
| S11 | Push a change to one script, Repository Management **Refresh**, then SQL Scripts | That file *Newer in repository*; Download fetches it without asking |
| S12 | Change the file locally **and** in the repository | *Changed on both sides*; Download asks before overwriting |
| S13 | Delete a script in the repository, Refresh, Download | Dialog to confirm deleting the local copy; unticked → kept as *Removed from repository* |
| S14 | Add `my_test.sql` to the local folder, Rescan | *Local only*; never changed by Download |
| S15 | Choose another script folder for the same branch, Use Repository, Download | Confirmation to archive; old folder renamed `…archived-…`; new scripts downloaded |
| S16 | Search for part of a name; tick **Only differences** | Grid filters; summary shows "showing N" |
| S17 | **Select all**, **Deselect all**, tick single rows, `Space` | Selected count in the summary and on the dashboard (step 8) |
| S18 | Make a downloaded file read-only and edit it, confirm overwrite | Reported as failed (read-only); the file is unchanged |
| S19 | Disconnect the network during a download | Failed files listed with the reason; files already written are complete; Download again resumes |
| S20 | `Logs\app-*.log` and `dbo.AuditLog` | DownloadScripts entries with counts and commit; no token anywhere |

## 8. Verification performed for this delivery

| Check | Result |
|---|---|
| Build | ✅ 0 errors, 0 warnings |
| Unit tests (Mono) | ✅ 268 tests: 266 passed, 2 skipped (DPAPI: Windows only) |
| Integration harness against the real GitHub API, 14 checks | ✅ All passed (below) |
| UI under Mono, against the real GitHub API | ✅ Scenarios S2–S4, S6–S9, S16, S17 and the dashboard: screenshots supplied with the delivery |
| Log check | ✅ No token, `Bearer` or `Authorization` text in the application log |

Integration checks (this repository, `database/ApplicationDatabase`, read-only):
- scan lists the 4 scripts in natural order; preview before download reads the repository blob;
- download of 4 files verified by blob SHA (≈0.5 s), **byte-identical to the checked-in files**,
  manifest written with the commit SHA, session step 7 completed;
- local edit detected; compare shows +2 −0 lines; download without confirmation keeps the edit;
  confirmed overwrite restores the repository version;
- choosing the parent folder for the same branch is detected as a mismatch; the old folder is
  archived and the new download preserves the `ApplicationDatabase\` sub-folder;
- audit entries contain no token.

## 9. Validation checklist

- [ ] SQL Scripts lists the scripts of the selected folder in execution order
- [ ] Download creates `DatabaseScripts\<Repository>\<Branch>\…` with the folder structure preserved
- [ ] Downloaded files are byte-identical to the repository; the manifest records the commit
- [ ] Preview works for downloaded and not-yet-downloaded scripts
- [ ] Search, Only differences, Select all, Deselect all and single selection work
- [ ] Local edits are flagged clearly and can be compared with the repository version
- [ ] Locally modified files are **never** overwritten without ticking them in the confirmation
- [ ] Removed scripts are deleted only after confirmation; unrelated folders are archived, not deleted
- [ ] Size, last modified, blob SHA and commit SHA are shown
- [ ] Nothing is executed; dashboard steps 7 and 8 complete
- [ ] No token appears in logs, audit entries or the manifest

## 10. Notes

- **Execution order** is the natural order of the relative path, the common convention for
  numbered migration scripts. Phase 5 shows the same order in the execution grid and allows
  reordering for a run.
- **Line endings**: files are stored exactly as in Git (no CRLF conversion), which keeps the blob
  SHA comparison exact. *Compare* points out when only line endings differ.
- **Rate limits**: one request per changed file. Anonymous access (60 requests/hour) suits small
  public folders; use a token for larger folders.
- Changing the repository, branch or script folder resets the selection, so scripts from another
  folder can't be run by mistake. A new commit on the same branch keeps the selection of files that
  still exist locally; their status shows whether the repository has a newer version.
