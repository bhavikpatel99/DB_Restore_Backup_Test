using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;
using IOFile = System.IO.File;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ScriptWorkspaceServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private const string Folder = "database/scripts";
        private string _scriptsRoot;
        private FakeGitProvider _git;
        private ActiveRepositoryContext _active;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ScriptWorkspaceService _service;
        private int _commit;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _scriptsRoot = Path.Combine(Path.GetTempPath(), "dbrt-ws-" + Guid.NewGuid().ToString("N"));
            _git = new FakeGitProvider();
            _git.Tree.Clear();
            _git.AddFile(Folder + "/10_Seed.sql", "INSERT INTO t VALUES (10);");
            _git.AddFile(Folder + "/2_Tables.sql", "CREATE TABLE t (id int);");
            _git.AddFile(Folder + "/procs/1_Proc.sql", "CREATE PROCEDURE p AS SELECT 1;");
            _git.AddFile("other/ignored.sql", "SELECT 0;");
            _active = new ActiveRepositoryContext(new FakeSecretProtector());
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            _service = new ScriptWorkspaceService(_active, _git, new LocalScriptStore(), new AppSettings { ScriptsFolder = _scriptsRoot },
                _session, _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger());
            Activate("main", Folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_scriptsRoot))
            {
                foreach (string file in Directory.GetFiles(_scriptsRoot, "*", SearchOption.AllDirectories))
                {
                    IOFile.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(_scriptsRoot, true);
            }
        }

        private void Activate(string branch, string folder, string owner = "contoso")
        {
            string sha = (++_commit).ToString("D40");
            var settings = new RepositorySettings { ApiBaseUrl = "https://api.github.com", RepositoryOwner = owner, RepositoryName = "db-scripts", BranchName = branch, ScriptFolderPath = folder };
            var snapshot = new RepositorySnapshot(new GitRepositoryInfo { FullName = owner + "/db-scripts" }, new GitBranchInfo { Name = branch, CommitSha = sha },
                new GitCommitInfo { Sha = sha }, _git.Tree.ToList(), false, DateTime.UtcNow);
            _active.Set(new ActiveRepository { Settings = settings, Snapshot = snapshot, ProtectedToken = new FakeSecretProtector().Protect("ghp_token123456789012345678901234567890") });
        }

        private ScriptWorkspace Scan()
        {
            var result = _service.ScanAsync(CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private SyncResult Download(SyncDecisions decisions = null)
        {
            ScriptWorkspace workspace = Scan();
            return _service.DownloadAsync(_service.BuildPlan(workspace), decisions ?? new SyncDecisions(), null, CancellationToken.None).GetAwaiter().GetResult();
        }

        private static ScriptFileInfo Entry(ScriptWorkspace workspace, string path)
        {
            return workspace.Files.Single(f => f.RelativePath == path);
        }

        private string LocalPath(string relative)
        {
            return Path.Combine(_service.GetLocalRoot(), relative.Replace('/', Path.DirectorySeparatorChar));
        }

        [Test]
        public void Fresh_scan_lists_repository_scripts_in_natural_order_as_not_downloaded()
        {
            ScriptWorkspace workspace = Scan();

            Assert.That(workspace.LocalRoot, Is.EqualTo(Path.GetFullPath(Path.Combine(_scriptsRoot, "db-scripts", "main"))));
            Assert.That(workspace.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "2_Tables.sql", "10_Seed.sql", "procs/1_Proc.sql" }));
            Assert.That(workspace.Files.Select(f => f.Order), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(workspace.Files.All(f => f.State == ScriptSyncState.NotDownloaded), Is.True);
            Assert.That(_session.GetSnapshot().DownloadedScriptCount, Is.Zero);
        }

        [Test]
        public void Download_writes_exact_content_and_a_manifest_and_completes_step_7()
        {
            SyncResult result = Download();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Downloaded.Count, Is.EqualTo(3));
            Assert.That(IOFile.ReadAllText(LocalPath("procs/1_Proc.sql")), Is.EqualTo("CREATE PROCEDURE p AS SELECT 1;"));
            Assert.That(IOFile.Exists(Path.Combine(_service.GetLocalRoot(), LocalScriptStore.ManifestFileName)), Is.True);
            ScriptWorkspace workspace = _service.Current;
            Assert.That(workspace.IsInSync, Is.True);
            Assert.That(workspace.Manifest.CommitSha, Is.EqualTo(_active.Current.CommitSha));
            Assert.That(_session.GetSnapshot().DownloadedScriptCount, Is.EqualTo(3));
            Assert.That(new WorkflowStateService().Evaluate(_session.GetSnapshot()).Single(s => s.Number == 7).State, Is.EqualTo(WorkflowStepState.Completed));
            Assert.That(_audit.Entries.Last(), Does.Contain("DownloadScripts").And.Contain("3 downloaded"));
            Assert.That(_audit.Entries, Has.None.Contains("ghp_"));
        }

        [Test]
        public void Integrity_failure_is_reported_and_nothing_is_written()
        {
            _git.CorruptBlobs.Add(_git.Tree.Single(e => e.Path.EndsWith("2_Tables.sql", StringComparison.Ordinal)).Sha);

            SyncResult result = Download();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Failed.Single().Key, Is.EqualTo("2_Tables.sql"));
            Assert.That(result.Failed.Single().Value, Does.Contain("Integrity check failed"));
            Assert.That(IOFile.Exists(LocalPath("2_Tables.sql")), Is.False);
            Assert.That(Entry(_service.Current, "2_Tables.sql").State, Is.EqualTo(ScriptSyncState.NotDownloaded));
        }

        [Test]
        public void Local_edits_are_detected_and_never_overwritten_without_confirmation()
        {
            Download();
            IOFile.WriteAllText(LocalPath("2_Tables.sql"), "CREATE TABLE t (id int, name nvarchar(50)); -- edited");

            ScriptWorkspace workspace = Scan();
            Assert.That(Entry(workspace, "2_Tables.sql").State, Is.EqualTo(ScriptSyncState.ModifiedLocally));
            SyncPlan plan = _service.BuildPlan(workspace);
            Assert.That(plan.LocalChanges.Single().RelativePath, Is.EqualTo("2_Tables.sql"));
            Assert.That(plan.Downloads, Is.Empty);

            SyncResult kept = _service.DownloadAsync(plan, new SyncDecisions(), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(kept.KeptLocal, Is.EqualTo(new[] { "2_Tables.sql" }));
            Assert.That(IOFile.ReadAllText(LocalPath("2_Tables.sql")), Does.Contain("-- edited"));
            Assert.That(Entry(_service.Current, "2_Tables.sql").State, Is.EqualTo(ScriptSyncState.ModifiedLocally), "still detected after the manifest is rewritten");

            var confirm = new SyncDecisions();
            confirm.OverwriteLocalChanges.Add("2_Tables.sql");
            SyncResult overwritten = Download(confirm);
            Assert.That(overwritten.Overwritten, Is.EqualTo(new[] { "2_Tables.sql" }));
            Assert.That(IOFile.ReadAllText(LocalPath("2_Tables.sql")), Is.EqualTo("CREATE TABLE t (id int);"));
        }

        [Test]
        public void Newer_repository_versions_are_downloaded_without_confirmation()
        {
            Download();
            _git.AddFile(Folder + "/10_Seed.sql", "INSERT INTO t VALUES (10), (11);");
            Activate("main", Folder);

            ScriptWorkspace workspace = Scan();
            Assert.That(Entry(workspace, "10_Seed.sql").State, Is.EqualTo(ScriptSyncState.ChangedInRepository));
            Assert.That(workspace.IsInSync, Is.False);

            SyncResult result = Download();
            Assert.That(result.Downloaded, Is.EqualTo(new[] { "10_Seed.sql" }));
            Assert.That(IOFile.ReadAllText(LocalPath("10_Seed.sql")), Does.Contain("(11)"));
        }

        [Test]
        public void Changes_on_both_sides_are_a_conflict()
        {
            Download();
            IOFile.WriteAllText(LocalPath("10_Seed.sql"), "local edit");
            _git.AddFile(Folder + "/10_Seed.sql", "repository edit");
            Activate("main", Folder);

            ScriptWorkspace workspace = Scan();

            Assert.That(Entry(workspace, "10_Seed.sql").State, Is.EqualTo(ScriptSyncState.Conflict));
            Assert.That(_service.BuildPlan(workspace).LocalChanges.Single().RelativePath, Is.EqualTo("10_Seed.sql"));
        }

        [Test]
        public void Deleted_local_copies_are_restored()
        {
            Download();
            IOFile.Delete(LocalPath("procs/1_Proc.sql"));

            Assert.That(Entry(Scan(), "procs/1_Proc.sql").State, Is.EqualTo(ScriptSyncState.MissingLocally));
            Download();
            Assert.That(IOFile.Exists(LocalPath("procs/1_Proc.sql")), Is.True);
        }

        [Test]
        public void Scripts_removed_from_the_repository_are_kept_unless_deletion_is_confirmed()
        {
            Download();
            _git.Tree.RemoveAll(e => e.Path.EndsWith("10_Seed.sql", StringComparison.Ordinal));
            Activate("main", Folder);

            ScriptWorkspace workspace = Scan();
            Assert.That(Entry(workspace, "10_Seed.sql").State, Is.EqualTo(ScriptSyncState.DeletedInRepository));
            SyncResult kept = Download();
            Assert.That(kept.KeptLocal, Does.Contain("10_Seed.sql"));
            Assert.That(IOFile.Exists(LocalPath("10_Seed.sql")), Is.True);

            var confirm = new SyncDecisions();
            confirm.DeleteRemovedFiles.Add("10_Seed.sql");
            SyncResult deleted = Download(confirm);
            Assert.That(deleted.Deleted, Is.EqualTo(new[] { "10_Seed.sql" }));
            Assert.That(IOFile.Exists(LocalPath("10_Seed.sql")), Is.False);
            Assert.That(_service.Current.Files.Any(f => f.RelativePath == "10_Seed.sql"), Is.False);
        }

        [Test]
        public void Local_only_scripts_are_never_touched()
        {
            Download();
            IOFile.WriteAllText(LocalPath("my_notes.sql"), "-- mine");

            ScriptWorkspace workspace = Scan();
            Assert.That(Entry(workspace, "my_notes.sql").State, Is.EqualTo(ScriptSyncState.LocalOnly));
            Assert.That(_service.BuildPlan(workspace).IsEmpty, Is.True);
            Download();
            Assert.That(IOFile.ReadAllText(LocalPath("my_notes.sql")), Is.EqualTo("-- mine"));
        }

        [Test]
        public void A_different_script_folder_requires_archiving_and_never_deletes()
        {
            Download();
            Activate("main", "other");

            ScriptWorkspace workspace = Scan();
            Assert.That(workspace.ManifestMismatch, Is.True);
            SyncPlan plan = _service.BuildPlan(workspace);
            Assert.That(plan.RequiresArchive, Is.True);

            SyncResult refused = _service.DownloadAsync(plan, new SyncDecisions(), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(refused.Succeeded, Is.False);
            Assert.That(IOFile.Exists(LocalPath("2_Tables.sql")), Is.True);

            SyncResult archived = _service.DownloadAsync(_service.BuildPlan(Scan()), new SyncDecisions { ArchiveExistingFolder = true }, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(archived.Succeeded, Is.True, archived.Message);
            Assert.That(IOFile.Exists(Path.Combine(archived.ArchivedTo, "2_Tables.sql")), Is.True);
            Assert.That(_service.Current.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "ignored.sql" }));
            Assert.That(_service.Current.IsInSync, Is.True);
        }

        [Test]
        public void Branch_and_owner_names_map_to_separate_safe_folders()
        {
            Download();
            Activate("feature/new-tables", Folder);
            Assert.That(_service.GetLocalRoot(), Does.EndWith(Path.Combine("db-scripts", "feature_new-tables")));

            Activate("main", Folder, owner: "fabrikam");
            Assert.That(_service.GetLocalRoot(), Does.EndWith(Path.Combine("db-scripts (fabrikam)", "main")), "another owner's repository with the same name gets its own folder");
        }

        [Test]
        public void Selection_keeps_only_local_scripts_in_execution_order()
        {
            Scan();
            Assert.That(_service.SetSelection(new[] { "2_Tables.sql" }), Is.Empty, "not downloaded scripts cannot be selected");

            Download();
            IReadOnlyList<string> selection = _service.SetSelection(new[] { "procs/1_Proc.sql", "2_Tables.sql", "unknown.sql" });

            Assert.That(selection, Is.EqualTo(new[] { "2_Tables.sql", "procs/1_Proc.sql" }));
            Assert.That(_session.GetSnapshot().SelectedScriptCount, Is.EqualTo(2));
            Scan();
            Assert.That(_service.SelectedPaths, Is.EqualTo(new[] { "2_Tables.sql", "procs/1_Proc.sql" }), "selection survives a rescan");

            Activate("develop", Folder);
            Scan();
            Assert.That(_service.SelectedPaths, Is.Empty, "a different folder resets the selection");
        }

        [Test]
        public void Preview_reads_local_or_repository_content()
        {
            ScriptWorkspace before = Scan();
            var remote = _service.PreviewAsync(Entry(before, "2_Tables.sql"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(remote.Value.Source, Does.StartWith("Repository"));
            Assert.That(remote.Value.Text, Is.EqualTo("CREATE TABLE t (id int);"));

            Download();
            IOFile.WriteAllText(LocalPath("2_Tables.sql"), "local");
            var local = _service.PreviewAsync(Entry(Scan(), "2_Tables.sql"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(local.Value.Source, Is.EqualTo("Local file"));
            Assert.That(local.Value.Text, Is.EqualTo("local"));
        }

        [Test]
        public void Compare_shows_line_differences_and_ignores_line_ending_only_changes()
        {
            Download();
            IOFile.WriteAllText(LocalPath("2_Tables.sql"), "CREATE TABLE t (id int);\nGO\n");
            var diff = _service.CompareAsync(Entry(Scan(), "2_Tables.sql"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(diff.Value.Identical, Is.False);
            Assert.That(diff.Value.UnifiedDiff, Does.Contain("+GO"));
            Assert.That(diff.Value.AddedLines, Is.EqualTo(2));

            _git.AddFile(Folder + "/2_Tables.sql", "A\nB\n");
            Activate("main", Folder);
            var confirm = new SyncDecisions();
            confirm.OverwriteLocalChanges.Add("2_Tables.sql");
            Download(confirm);
            IOFile.WriteAllText(LocalPath("2_Tables.sql"), "A\r\nB\r\n");
            var lineEndings = _service.CompareAsync(Entry(Scan(), "2_Tables.sql"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(lineEndings.Value.LineEndingsOnly, Is.True);
        }

        [Test]
        public void Symbolic_links_in_the_repository_are_never_downloaded()
        {
            _git.Tree.Add(new GitTreeEntry { Path = Folder + "/link.sql", Type = GitTreeEntryType.Blob, Mode = "120000", Sha = "1".PadLeft(40, '1'), Size = 10 });
            Activate("main", Folder);

            ScriptWorkspace workspace = Scan();

            Assert.That(workspace.Files.Any(f => f.RelativePath == "link.sql"), Is.False);
            Assert.That(_active.Current.Snapshot.UnsafePaths, Does.Contain(Folder + "/link.sql"));
        }

        [Test]
        public void Execution_order_can_be_changed_is_saved_with_the_scripts_and_reset()
        {
            Assert.That(_service.SetExecutionOrderAsync(new[] { "10_Seed.sql" }, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False, "nothing downloaded yet");
            Download();

            var changed = _service.SetExecutionOrderAsync(new[] { "procs/1_Proc.sql", "2_Tables.sql", "10_Seed.sql" }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(changed.Succeeded, Is.True, changed.Message);
            Assert.That(changed.Value.HasCustomOrder, Is.True);
            Assert.That(changed.Value.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "procs/1_Proc.sql", "2_Tables.sql", "10_Seed.sql" }));
            Assert.That(changed.Value.Files.Select(f => f.Order), Is.EqualTo(new[] { 1, 2, 3 }));
            string problem;
            Assert.That(new LocalScriptStore().ReadManifest(_service.GetLocalRoot(), out problem).ExecutionOrder, Is.EqualTo(new[] { "procs/1_Proc.sql", "2_Tables.sql", "10_Seed.sql" }));

            _git.AddFile(Folder + "/05_New.sql", "SELECT 5;");
            Activate("main", Folder);
            Download();
            Assert.That(_service.Current.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "procs/1_Proc.sql", "2_Tables.sql", "10_Seed.sql", "05_New.sql" }),
                "the order survives downloads; new scripts follow in natural order");
            Assert.That(_service.SetSelection(new[] { "2_Tables.sql", "procs/1_Proc.sql" }), Is.EqualTo(new[] { "procs/1_Proc.sql", "2_Tables.sql" }), "the selection follows the execution order");

            var reset = _service.SetExecutionOrderAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(reset.Value.HasCustomOrder, Is.False);
            Assert.That(reset.Value.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "2_Tables.sql", "05_New.sql", "10_Seed.sql", "procs/1_Proc.sql" }));
        }

        [Test]
        public void Choosing_the_natural_order_stores_no_custom_order()
        {
            Download();

            var result = _service.SetExecutionOrderAsync(new[] { "2_Tables.sql", "10_Seed.sql", "procs/1_Proc.sql" }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Value.HasCustomOrder, Is.False);
        }

        [Test]
        public void Scan_without_an_active_repository_fails_cleanly()
        {
            _active.Clear();

            Assert.That(_service.ScanAsync(CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_service.GetLocalRoot(), Is.Null);
        }

        [Test]
        public void Viewer_cannot_download_scripts_or_change_the_order()
        {
            _authorization.Role = AppRole.Viewer;

            SyncResult result = Download();
            OperationResult<ScriptWorkspace> order = _service.SetExecutionOrderAsync(new[] { Folder + "/2_Tables.sql" }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Message, Does.Contain("Viewer"));
            Assert.That(Directory.Exists(_scriptsRoot) ? Directory.GetFiles(_scriptsRoot, "*.sql", SearchOption.AllDirectories) : new string[0], Is.Empty);
            Assert.That(order.Succeeded, Is.False);
        }

    }
}
