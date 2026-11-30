using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class GitHubRepositoryProviderTests
    {
        private const string Token = "ghp_abcdefghijklmnopqrstuvwxyz0123456789";
        private const string Sha = "0123456789abcdef0123456789abcdef01234567";
        private FakeHttpHandler _http;
        private GitHubRepositoryProvider _provider;
        private readonly GitApiContext _withToken = new GitApiContext("https://api.github.com", Token);
        private readonly GitApiContext _anonymous = new GitApiContext("https://api.github.com/", null);

        [SetUp]
        public void SetUp()
        {
            _http = new FakeHttpHandler();
            _provider = new GitHubRepositoryProvider(_http, new NullLogger());
        }

        [TearDown]
        public void TearDown()
        {
            _provider.Dispose();
        }

        private static T Run<T>(Task<T> task)
        {
            return task.GetAwaiter().GetResult();
        }

        private GitProviderException Fail<T>(Func<Task<T>> call)
        {
            return Assert.Throws<GitProviderException>(() => call().GetAwaiter().GetResult());
        }

        [Test]
        public void Identity_sends_the_required_headers_and_bearer_token()
        {
            _http.On("/user", HttpStatusCode.OK, "{\"login\":\"octo-dev\"}", FakeHttpHandler.Header("X-OAuth-Scopes", "repo, read:org"));

            GitIdentity identity = Run(_provider.GetIdentityAsync(_withToken, CancellationToken.None));

            Assert.That(identity.Login, Is.EqualTo("octo-dev"));
            Assert.That(identity.Scopes, Is.EqualTo("repo, read:org"));
            HttpRequestMessage request = _http.Requests.Single();
            Assert.That(request.Headers.Authorization.Scheme, Is.EqualTo("Bearer"));
            Assert.That(request.Headers.Authorization.Parameter, Is.EqualTo(Token));
            Assert.That(request.Headers.UserAgent.ToString(), Does.Contain("DatabaseBackupRestoreTool"));
            Assert.That(request.Headers.Accept.ToString(), Does.Contain("application/vnd.github+json"));
            Assert.That(request.Headers.GetValues("X-GitHub-Api-Version").Single(), Is.EqualTo(GitHubDefaults.ApiVersion));
        }

        [Test]
        public void Anonymous_context_sends_no_authorization_and_has_no_identity()
        {
            _http.On("/repos/contoso/db-scripts", HttpStatusCode.OK, "{\"name\":\"db-scripts\",\"full_name\":\"contoso/db-scripts\",\"private\":false,\"default_branch\":\"main\",\"owner\":{\"login\":\"contoso\"}}");

            Assert.That(Run(_provider.GetIdentityAsync(_anonymous, CancellationToken.None)), Is.Null);
            GitRepositoryInfo repository = Run(_provider.GetRepositoryAsync(_anonymous, "contoso", "db-scripts", CancellationToken.None));

            Assert.That(repository.DefaultBranch, Is.EqualTo("main"));
            Assert.That(repository.Owner, Is.EqualTo("contoso"));
            Assert.That(_http.Requests.Single().Headers.Authorization, Is.Null);
        }

        [Test]
        public void Branches_follow_pagination_and_put_the_default_branch_first()
        {
            _http.On("/repos/contoso/db/branches?per_page=100", HttpStatusCode.OK,
                    "[{\"name\":\"zeta\",\"commit\":{\"sha\":\"1\"}},{\"name\":\"Alpha\",\"commit\":{\"sha\":\"2\"},\"protected\":true}]",
                    FakeHttpHandler.Header("Link", "<https://api.github.com/repos/contoso/db/branches?per_page=100&page=2>; rel=\"next\", <https://api.github.com/repos/contoso/db/branches?per_page=100&page=2>; rel=\"last\""))
                .On("/repos/contoso/db/branches?per_page=100&page=2", HttpStatusCode.OK, "[{\"name\":\"main\",\"commit\":{\"sha\":\"3\"}}]");

            var branches = Run(_provider.ListBranchesAsync(_withToken, "contoso", "db", "main", 1000, CancellationToken.None));

            Assert.That(branches.Select(b => b.Name), Is.EqualTo(new[] { "main", "Alpha", "zeta" }));
            Assert.That(branches[0].IsDefault, Is.True);
            Assert.That(branches[1].IsProtected, Is.True);
            Assert.That(_http.Requests.Count, Is.EqualTo(2));
        }

        [Test]
        public void Pagination_links_to_another_host_are_not_followed_so_the_token_cannot_leak()
        {
            _http.On("/repos/contoso/db/branches?per_page=100", HttpStatusCode.OK, "[{\"name\":\"main\",\"commit\":{\"sha\":\"1\"}}]",
                FakeHttpHandler.Header("Link", "<https://evil.example.com/steal?page=2>; rel=\"next\""));

            Run(_provider.ListBranchesAsync(_withToken, "contoso", "db", "main", 1000, CancellationToken.None));

            Assert.That(_http.Requests.Count, Is.EqualTo(1));
            Assert.That(_http.Requests.All(r => r.RequestUri.Host == "api.github.com"), Is.True);
        }

        [Test]
        public void Repository_listing_uses_the_user_endpoint_with_a_token_and_the_owner_endpoint_without()
        {
            _http.On("/user/repos?per_page=100&sort=updated&affiliation=owner,collaborator,organization_member", HttpStatusCode.OK, "[{\"full_name\":\"me/a\",\"name\":\"a\"}]")
                 .On("/users/contoso/repos?per_page=100&sort=updated", HttpStatusCode.OK, "[{\"full_name\":\"contoso/b\",\"name\":\"b\"}]");

            Assert.That(Run(_provider.ListRepositoriesAsync(_withToken, null, 500, CancellationToken.None)).Single().FullName, Is.EqualTo("me/a"));
            Assert.That(Run(_provider.ListRepositoriesAsync(_anonymous, "contoso", 500, CancellationToken.None)).Single().FullName, Is.EqualTo("contoso/b"));
            Assert.That(Fail(() => _provider.ListRepositoriesAsync(_anonymous, null, 500, CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.InvalidRequest));
        }

        [Test]
        public void Tree_and_commit_are_parsed()
        {
            _http.On("/repos/contoso/db/git/trees/" + Sha + "?recursive=1", HttpStatusCode.OK,
                     "{\"sha\":\"" + Sha + "\",\"truncated\":true,\"tree\":[{\"path\":\"sql\",\"type\":\"tree\",\"sha\":\"t\"},{\"path\":\"sql/01.sql\",\"type\":\"blob\",\"size\":42,\"sha\":\"b\"},{\"path\":\"mod\",\"type\":\"commit\",\"sha\":\"m\"}]}")
                 .On("/repos/contoso/db/commits/" + Sha, HttpStatusCode.OK,
                     "{\"sha\":\"" + Sha + "\",\"html_url\":\"https://github.com/x\",\"commit\":{\"message\":\"Add tables\\n\\nBody\",\"author\":{\"name\":\"Dev\",\"date\":\"2026-11-01T10:00:00Z\"}}}");

            GitTree tree = Run(_provider.GetTreeAsync(_withToken, "contoso", "db", Sha, CancellationToken.None));
            GitCommitInfo commit = Run(_provider.GetCommitAsync(_withToken, "contoso", "db", Sha, CancellationToken.None));

            Assert.That(tree.Truncated, Is.True);
            Assert.That(tree.Entries.Select(e => e.Type), Is.EqualTo(new[] { GitTreeEntryType.Tree, GitTreeEntryType.Blob, GitTreeEntryType.Other }));
            Assert.That(tree.Entries[1].Size, Is.EqualTo(42));
            Assert.That(commit.Title, Is.EqualTo("Add tables"));
            Assert.That(commit.AuthoredAtUtc, Is.EqualTo(new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public void Http_errors_are_classified()
        {
            _http.On("/repos/a/unauthorized", HttpStatusCode.Unauthorized, "{\"message\":\"Bad credentials\"}")
                 .On("/repos/a/ratelimited", HttpStatusCode.Forbidden, "{\"message\":\"API rate limit exceeded\"}",
                     FakeHttpHandler.Header("X-RateLimit-Remaining", "0"), FakeHttpHandler.Header("X-RateLimit-Reset", "1900000000"))
                 .On("/repos/a/sso", HttpStatusCode.Forbidden, "{\"message\":\"Resource protected by organization SAML enforcement.\"}",
                     FakeHttpHandler.Header("X-GitHub-SSO", "required; url=https://github.com/orgs/x/sso"))
                 .On("/repos/a/forbidden", HttpStatusCode.Forbidden, "{\"message\":\"Resource not accessible by personal access token\"}")
                 .On("/repos/a/broken", HttpStatusCode.InternalServerError, "oops")
                 .On("/repos/a/badjson", HttpStatusCode.OK, "{not json");

            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "unauthorized", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.Unauthorized));
            GitProviderException rate = Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "ratelimited", CancellationToken.None));
            Assert.That(rate.Kind, Is.EqualTo(GitErrorKind.RateLimited));
            Assert.That(rate.RateLimitResetUtc, Is.Not.Null);
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "sso", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.SsoRequired));
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "forbidden", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.Forbidden));
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "missing", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.NotFound));
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "broken", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.ServerError));
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "badjson", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.InvalidResponse));
        }

        [Test]
        public void Error_messages_never_contain_the_token()
        {
            _http.On("/repos/a/b", HttpStatusCode.Unauthorized, "{\"message\":\"Bad credentials\"}");

            GitProviderException error = Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "b", CancellationToken.None));

            Assert.That(error.Message, Does.Not.Contain(Token));
            Assert.That(_withToken.ToString(), Does.Not.Contain(Token));
        }

        [Test]
        public void Network_failures_and_timeouts_are_classified()
        {
            _http.Throw = r => new HttpRequestException("No such host is known");
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "b", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.Network));

            _http.Throw = r => new TaskCanceledException("timeout");
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, "a", "b", CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.Timeout));
        }

        [Test]
        public void Cancellation_by_the_caller_is_not_reported_as_a_timeout()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();
            _http.Throw = r => new TaskCanceledException("cancelled");

            Assert.Catch<OperationCanceledException>(() => _provider.GetRepositoryAsync(_withToken, "a", "b", cts.Token).GetAwaiter().GetResult());
        }

        [TestCase("../etc", "repo")]
        [TestCase("owner", "repo/../../x")]
        [TestCase("own er", "repo")]
        [TestCase("owner", "repo?x=1")]
        public void Invalid_names_are_rejected_before_any_request(string owner, string repository)
        {
            Assert.That(Fail(() => _provider.GetRepositoryAsync(_withToken, owner, repository, CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.InvalidRequest));
            Assert.That(_http.Requests, Is.Empty);
        }

        [TestCase("http://api.github.com")]
        [TestCase("https://user:pw@api.github.com")]
        [TestCase("https://api.github.com?x=1")]
        [TestCase("api.github.com")]
        public void Api_context_requires_a_clean_https_address(string url)
        {
            Assert.Throws<GitProviderException>(() => new GitApiContext(url, Token));
        }

        [Test]
        public void Blob_download_requests_raw_content_and_enforces_the_size_limit()
        {
            _http.On("/repos/contoso/db/git/blobs/" + Sha, HttpStatusCode.OK, "CREATE TABLE t (id int);");

            byte[] content = Run(_provider.GetBlobAsync(_withToken, "contoso", "db", Sha, 1000, CancellationToken.None));

            Assert.That(System.Text.Encoding.UTF8.GetString(content), Is.EqualTo("CREATE TABLE t (id int);"));
            Assert.That(_http.Requests.Single().Headers.Accept.ToString(), Does.Contain("application/vnd.github.raw+json"));
            Assert.That(Fail(() => _provider.GetBlobAsync(_withToken, "contoso", "db", Sha, 5, CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.InvalidResponse));
            Assert.That(Fail(() => _provider.GetBlobAsync(_withToken, "contoso", "db", "../x", 5, CancellationToken.None)).Kind, Is.EqualTo(GitErrorKind.InvalidRequest));
        }

        [Test]
        public void Tree_entries_carry_their_file_mode()
        {
            _http.On("/repos/contoso/db/git/trees/" + Sha + "?recursive=1", HttpStatusCode.OK,
                "{\"tree\":[{\"path\":\"a.sql\",\"type\":\"blob\",\"mode\":\"120000\",\"sha\":\"s\"}]}");

            GitTree tree = Run(_provider.GetTreeAsync(_withToken, "contoso", "db", Sha, CancellationToken.None));

            Assert.That(tree.Entries.Single().IsSymbolicLink, Is.True);
        }

        [Test]
        public void Rate_limit_is_read_from_the_core_resource()
        {
            _http.On("/rate_limit", HttpStatusCode.OK, "{\"resources\":{\"core\":{\"limit\":5000,\"remaining\":4321,\"reset\":1900000000}}}");

            GitRateLimit limit = Run(_provider.GetRateLimitAsync(_withToken, CancellationToken.None));

            Assert.That(limit.Limit, Is.EqualTo(5000));
            Assert.That(limit.Remaining, Is.EqualTo(4321));
            Assert.That(limit.ResetUtc, Is.Not.Null);
        }
    }
}
