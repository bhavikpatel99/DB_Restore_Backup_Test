using System;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RepositoryServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private const string Token = "ghp_abcdefghijklmnopqrstuvwxyz0123456789";

        private FakeGitProvider _git;
        private FakeRepositoryProfileRepository _profiles;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private AppSessionContext _session;
        private ActiveRepositoryContext _active;
        private RepositoryService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _git = new FakeGitProvider();
            _profiles = new FakeRepositoryProfileRepository();
            _appDatabase = new FakeAppDatabase();
            _audit = new FakeAudit();
            _session = new AppSessionContext();
            var protector = new FakeSecretProtector();
            _active = new ActiveRepositoryContext(protector);
            _service = new RepositoryService(_git, _profiles, _appDatabase, protector, _active, _session, _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger());
        }

        private static RepositoryRequest Request(string folder = "database/scripts", string token = Token)
        {
            return new RepositoryRequest
            {
                Token = token,
                RememberToken = true,
                Settings = new RepositorySettings
                {
                    ProfileName = "DB scripts",
                    ApiBaseUrl = "https://api.github.com",
                    RepositoryOwner = "contoso",
                    RepositoryName = "db-scripts",
                    BranchName = "main",
                    ScriptFolderPath = folder
                }
            };
        }

        private RepositorySnapshot Load(RepositoryRequest request)
        {
            OperationResult<RepositorySnapshot> result = _service.LoadContentsAsync(request, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        [Test]
        public void Test_connection_reports_identity_repository_and_branches()
        {
            GitConnectionTestResult result = _service.TestConnectionAsync(Request(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.AuthenticatedUser, Is.EqualTo("octo-dev"));
            Assert.That(result.Repository.DefaultBranch, Is.EqualTo("main"));
            Assert.That(result.Branches.Count, Is.EqualTo(2));
            Assert.That(_git.TokensSeen, Has.All.EqualTo(Token));
            Assert.That(_profiles.Profiles, Is.Empty, "testing saves nothing");
        }

        [Test]
        public void Test_connection_failure_gets_advice()
        {
            _git.Failure = new GitProviderException(GitErrorKind.NotFound, "Not found.");

            GitConnectionTestResult result = _service.TestConnectionAsync(Request(token: null), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo("NotFound"));
            Assert.That(result.ErrorHint, Does.Contain("Private repositories need an access token"));
        }

        [Test]
        public void Loading_contents_builds_the_snapshot_of_the_branch_head()
        {
            RepositorySnapshot snapshot = Load(Request());

            Assert.That(snapshot.CommitSha, Is.EqualTo(FakeGitProvider.HeadSha));
            Assert.That(snapshot.Commit.Title, Is.EqualTo("Add scripts"));
            Assert.That(snapshot.GetSqlFiles("database/scripts").Count, Is.EqualTo(2));
        }

        [Test]
        public void Unknown_branch_is_reported()
        {
            RepositoryRequest request = Request();
            request.Settings.BranchName = "does-not-exist";

            OperationResult<RepositorySnapshot> result = _service.LoadContentsAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("does-not-exist"));
        }

        [Test]
        public void Use_repository_saves_a_protected_token_and_completes_workflow_steps_4_to_6()
        {
            _session.Update(s => { s.DownloadedScriptCount = 7; s.SelectedScriptCount = 3; });
            RepositoryRequest request = Request();
            RepositorySnapshot snapshot = Load(request);

            UseRepositoryResult result = _service.UseRepositoryAsync(request, snapshot, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.ProfileSaved, Is.True);
            RepositoryProfile stored = _profiles.Profiles.Values.Single();
            Assert.That(stored.ProtectedToken, Does.StartWith("dpapi:v1:").And.Not.Contain(Token));
            Assert.That(stored.LastCommitSha, Is.EqualTo(FakeGitProvider.HeadSha));
            Assert.That(_profiles.TokenUpdates.Single(), Is.EqualTo(PasswordUpdate.Replace));
            Assert.That(result.Profile.ProtectedToken, Is.Null);
            Assert.That(result.Repository.SqlFiles.Count, Is.EqualTo(2));
            Assert.That(_active.CreateApiContext().Token, Is.EqualTo(Token));

            SessionState session = _session.GetSnapshot();
            Assert.That(session.RepositoryFullName, Is.EqualTo("contoso/db-scripts"));
            Assert.That(session.BranchName, Is.EqualTo("main"));
            Assert.That(session.ScriptFolderPath, Is.EqualTo("database/scripts"));
            Assert.That(session.CommitSha, Is.EqualTo(FakeGitProvider.HeadSha));
            Assert.That(session.LastSyncUtc, Is.Not.Null);
            Assert.That(session.DownloadedScriptCount, Is.Zero, "a new selection invalidates previously downloaded scripts");
            Assert.That(session.SelectedScriptCount, Is.Zero);

            var steps = new WorkflowStateService().Evaluate(session);
            Assert.That(steps.Where(s => s.Number >= 4 && s.Number <= 6).All(s => s.State == WorkflowStepState.Completed), Is.True);
        }

        [Test]
        public void Use_repository_rejects_a_folder_that_is_not_on_the_branch()
        {
            RepositoryRequest request = Request();
            RepositorySnapshot snapshot = Load(request);
            request.Settings.ScriptFolderPath = "missing/folder";

            UseRepositoryResult result = _service.UseRepositoryAsync(request, snapshot, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Validation.FieldErrors.Keys, Does.Contain(RepositoryFields.ScriptFolder));
            Assert.That(_active.HasRepository, Is.False);
        }

        [Test]
        public void Use_repository_requires_the_snapshot_of_the_selected_branch()
        {
            RepositoryRequest request = Request();
            RepositorySnapshot snapshot = Load(request);
            request.Settings.BranchName = "feature/new-tables";

            UseRepositoryResult result = _service.UseRepositoryAsync(request, snapshot, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Validation.FieldErrors.Keys, Does.Contain(RepositoryFields.Branch));
        }

        [Test]
        public void Duplicate_profile_name_stops_and_points_at_the_name()
        {
            _profiles.SaveException = new RepositoryConflictException(ConflictKind.DuplicateName, "A repository profile named 'DB scripts' already exists.", null);
            RepositoryRequest request = Request();

            UseRepositoryResult result = _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Validation.FieldErrors.Keys, Does.Contain(RepositoryFields.ProfileName));
            Assert.That(_active.HasRepository, Is.False);
        }

        [Test]
        public void Unavailable_application_database_still_activates_for_the_session()
        {
            _profiles.SaveException = new InvalidOperationException("down");
            RepositoryRequest request = Request();

            UseRepositoryResult result = _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.ProfileSaved, Is.False);
            Assert.That(result.ProfileWarning, Does.Contain("session only"));
        }

        [Test]
        public void Activating_a_saved_profile_uses_its_token_and_records_the_refresh()
        {
            RepositoryRequest request = Request();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();
            _service.ClearSelection();
            _git.TokensSeen.Clear();

            UseRepositoryResult result = _service.ActivateProfileAsync(_profiles.Profiles.Keys.Single(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(_git.TokensSeen, Has.All.EqualTo(Token));
            Assert.That(_active.Current.RepositoryProfileId, Is.EqualTo(_profiles.Profiles.Keys.Single()));
            Assert.That(_profiles.Refreshed.Single(), Is.EqualTo(FakeGitProvider.HeadSha));
            Assert.That(result.CommitChanged, Is.False);
        }

        [Test]
        public void Refresh_detects_new_commits()
        {
            RepositoryRequest request = Request();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();
            _git.Branches[0].CommitSha = "1111111111111111111111111111111111111111";

            UseRepositoryResult result = _service.RefreshActiveAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.CommitChanged, Is.True);
            Assert.That(_session.GetSnapshot().CommitSha, Is.EqualTo("1111111111111111111111111111111111111111"));
        }

        [Test]
        public void Activating_a_profile_whose_folder_disappeared_reports_it()
        {
            RepositoryRequest request = Request();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();
            _service.ClearSelection();
            _git.Tree.RemoveAll(e => e.Path.StartsWith("database/scripts", StringComparison.Ordinal));

            UseRepositoryResult result = _service.ActivateProfileAsync(_profiles.Profiles.Keys.Single(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.FolderMissing, Is.True);
            Assert.That(_active.HasRepository, Is.False);
        }

        [Test]
        public void Rejected_token_on_activation_asks_for_a_new_one()
        {
            RepositoryRequest request = Request();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();
            _git.Failure = new GitProviderException(GitErrorKind.Unauthorized, "The access token was rejected.");

            UseRepositoryResult result = _service.ActivateProfileAsync(_profiles.Profiles.Keys.Single(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.TokenRequired, Is.True);
            Assert.That(result.Hint, Does.Contain("Personal access tokens"));
        }

        [Test]
        public void Not_remembering_the_token_stores_none_but_keeps_the_session_usable()
        {
            RepositoryRequest request = Request();
            request.RememberToken = false;

            UseRepositoryResult result = _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_profiles.Profiles.Values.Single().ProtectedToken, Is.Null);
            Assert.That(_active.CreateApiContext().Token, Is.EqualTo(Token));
        }

        [Test]
        public void Clear_selection_resets_the_repository_steps()
        {
            RepositoryRequest request = Request();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();

            _service.ClearSelection();

            Assert.That(_active.HasRepository, Is.False);
            Assert.That(_session.GetSnapshot().RepositoryFullName, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _active.CreateApiContext());
        }

        [Test]
        public void Audit_entries_never_contain_the_token()
        {
            RepositoryRequest request = Request();
            _service.TestConnectionAsync(request, CancellationToken.None).GetAwaiter().GetResult();
            _service.UseRepositoryAsync(request, Load(request), CancellationToken.None).GetAwaiter().GetResult();
            _service.RefreshActiveAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(_audit.Entries.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(_audit.Entries, Has.None.Contains(Token));
            Assert.That(_audit.Entries, Has.None.Contains("ghp_"));
        }

        [Test]
        public void Viewer_cannot_select_a_repository_or_delete_a_profile()
        {
            RepositoryRequest request = Request();
            RepositorySnapshot snapshot = Load(request);
            _authorization.Role = AppRole.Viewer;

            UseRepositoryResult result = _service.UseRepositoryAsync(request, snapshot, CancellationToken.None).GetAwaiter().GetResult();
            OperationResult deleted = _service.DeleteProfileAsync(1, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("Viewer"));
            Assert.That(_profiles.Profiles, Is.Empty);
            Assert.That(_active.HasRepository, Is.False);
            Assert.That(deleted.Succeeded, Is.False);
        }

    }
}
