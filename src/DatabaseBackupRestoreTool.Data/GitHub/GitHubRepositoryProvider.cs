using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.GitHub
{
    /// <summary>
    /// GitHub REST API v3 (github.com and GitHub Enterprise Server). Security rules:
    /// <list type="bullet">
    /// <item>The token is sent only as an Authorization header, only to the configured API host, and never logged.</item>
    /// <item>Pagination links are followed only when they point to the same API base address.</item>
    /// <item>Owner, repository and SHA values are validated and URL-escaped before use.</item>
    /// <item>Responses are size-limited and pagination is capped.</item>
    /// </list>
    /// </summary>
    public sealed class GitHubRepositoryProvider : IGitRepositoryProvider, IDisposable
    {
        public const int PageSize = 100;
        private const long MaxResponseBytes = 64L * 1024 * 1024;
        private static readonly Regex NextLinkPattern = new Regex("<([^>]+)>\\s*;\\s*rel=\"next\"", RegexOptions.Compiled);

        private readonly HttpClient _http;
        private readonly IAppLogger _logger;

        public GitHubRepositoryProvider(IAppLogger logger)
            : this(CreateDefaultHandler(), logger)
        {
        }

        /// <summary>Constructor used by tests to supply a fake handler.</summary>
        public GitHubRepositoryProvider(HttpMessageHandler handler, IAppLogger logger)
        {
            Guard.NotNull(handler, nameof(handler));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<GitHubRepositoryProvider>();
            _http = new HttpClient(handler, disposeHandler: true)
            {
                Timeout = TimeSpan.FromSeconds(60),
                MaxResponseContentBufferSize = MaxResponseBytes
            };
        }

        public GitProviderType Provider => GitProviderType.GitHub;

        public async Task<GitIdentity> GetIdentityAsync(GitApiContext context, CancellationToken cancellationToken)
        {
            if (!context.HasToken)
            {
                return null;
            }

            using (HttpResponseMessage response = await SendAsync(context, BuildUri(context, "user"), cancellationToken).ConfigureAwait(false))
            using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
            {
                IEnumerable<string> scopes;
                return new GitIdentity
                {
                    Login = GetString(json.RootElement, "login"),
                    Scopes = response.Headers.TryGetValues("X-OAuth-Scopes", out scopes) ? string.Join(",", scopes).Trim() : string.Empty
                };
            }
        }

        public async Task<GitRateLimit> GetRateLimitAsync(GitApiContext context, CancellationToken cancellationToken)
        {
            using (HttpResponseMessage response = await SendAsync(context, BuildUri(context, "rate_limit"), cancellationToken).ConfigureAwait(false))
            using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
            {
                JsonElement core;
                JsonElement resources;
                if (!json.RootElement.TryGetProperty("resources", out resources) || !resources.TryGetProperty("core", out core))
                {
                    core = json.RootElement.TryGetProperty("rate", out core) ? core : default(JsonElement);
                }

                return core.ValueKind != JsonValueKind.Object
                    ? null
                    : new GitRateLimit
                    {
                        Limit = GetInt(core, "limit"),
                        Remaining = GetInt(core, "remaining"),
                        ResetUtc = FromUnixSeconds(GetLong(core, "reset"))
                    };
            }
        }

        public async Task<GitRepositoryInfo> GetRepositoryAsync(GitApiContext context, string owner, string repository, CancellationToken cancellationToken)
        {
            ValidateRepository(owner, repository);
            using (HttpResponseMessage response = await SendAsync(context, BuildUri(context, "repos/" + Escape(owner) + "/" + Escape(repository)), cancellationToken).ConfigureAwait(false))
            using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
            {
                return ParseRepository(json.RootElement);
            }
        }

        public async Task<IReadOnlyList<GitRepositoryInfo>> ListRepositoriesAsync(GitApiContext context, string owner, int maxResults, CancellationToken cancellationToken)
        {
            Uri first;
            if (context.HasToken)
            {
                first = BuildUri(context, "user/repos?per_page=" + PageSize + "&sort=updated&affiliation=owner,collaborator,organization_member");
            }
            else
            {
                if (!GitNameRules.IsValidOwner(owner))
                {
                    throw new GitProviderException(GitErrorKind.InvalidRequest, "Enter the repository owner (user or organisation) to list public repositories without a token.");
                }

                first = BuildUri(context, "users/" + Escape(owner) + "/repos?per_page=" + PageSize + "&sort=updated");
            }

            var repositories = new List<GitRepositoryInfo>();
            await ForEachPageAsync(context, first, maxResults, cancellationToken, element => repositories.Add(ParseRepository(element))).ConfigureAwait(false);
            return repositories.Take(maxResults).ToList();
        }

        public async Task<IReadOnlyList<GitBranchInfo>> ListBranchesAsync(GitApiContext context, string owner, string repository, string defaultBranch, int maxResults, CancellationToken cancellationToken)
        {
            ValidateRepository(owner, repository);
            var branches = new List<GitBranchInfo>();
            Uri first = BuildUri(context, "repos/" + Escape(owner) + "/" + Escape(repository) + "/branches?per_page=" + PageSize);
            await ForEachPageAsync(context, first, maxResults, cancellationToken, element =>
            {
                JsonElement commit;
                string name = GetString(element, "name");
                branches.Add(new GitBranchInfo
                {
                    Name = name,
                    CommitSha = element.TryGetProperty("commit", out commit) ? GetString(commit, "sha") : null,
                    IsProtected = GetBool(element, "protected"),
                    IsDefault = string.Equals(name, defaultBranch, StringComparison.Ordinal)
                });
            }).ConfigureAwait(false);

            return branches
                .Where(b => !string.IsNullOrEmpty(b.Name))
                .OrderByDescending(b => b.IsDefault)
                .ThenBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .Take(maxResults)
                .ToList();
        }

        public async Task<GitCommitInfo> GetCommitAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken)
        {
            ValidateRepository(owner, repository);
            ValidateSha(commitSha);
            using (HttpResponseMessage response = await SendAsync(context,
                       BuildUri(context, "repos/" + Escape(owner) + "/" + Escape(repository) + "/commits/" + commitSha), cancellationToken).ConfigureAwait(false))
            using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
            {
                JsonElement root = json.RootElement;
                JsonElement commit;
                JsonElement author;
                var info = new GitCommitInfo { Sha = GetString(root, "sha"), HtmlUrl = GetString(root, "html_url") };
                if (root.TryGetProperty("commit", out commit))
                {
                    info.Message = GetString(commit, "message");
                    if (commit.TryGetProperty("author", out author) && author.ValueKind == JsonValueKind.Object)
                    {
                        info.AuthorName = GetString(author, "name");
                        info.AuthoredAtUtc = GetDate(author, "date");
                    }
                }

                return info;
            }
        }

        public async Task<GitTree> GetTreeAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken)
        {
            ValidateRepository(owner, repository);
            ValidateSha(commitSha);
            using (HttpResponseMessage response = await SendAsync(context,
                       BuildUri(context, "repos/" + Escape(owner) + "/" + Escape(repository) + "/git/trees/" + commitSha + "?recursive=1"), cancellationToken).ConfigureAwait(false))
            using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
            {
                JsonElement root = json.RootElement;
                JsonElement tree;
                var entries = new List<GitTreeEntry>();
                if (root.TryGetProperty("tree", out tree) && tree.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in tree.EnumerateArray())
                    {
                        string type = GetString(item, "type");
                        entries.Add(new GitTreeEntry
                        {
                            Path = GetString(item, "path"),
                            Sha = GetString(item, "sha"),
                            Size = GetLong(item, "size"),
                            Mode = GetString(item, "mode"),
                            Type = type == "blob" ? GitTreeEntryType.Blob : type == "tree" ? GitTreeEntryType.Tree : GitTreeEntryType.Other
                        });
                    }
                }

                return new GitTree { Sha = GetString(root, "sha"), Entries = entries, Truncated = GetBool(root, "truncated") };
            }
        }

        public async Task<byte[]> GetBlobAsync(GitApiContext context, string owner, string repository, string blobSha, long maxBytes, CancellationToken cancellationToken)
        {
            ValidateRepository(owner, repository);
            ValidateSha(blobSha);
            Uri uri = BuildUri(context, "repos/" + Escape(owner) + "/" + Escape(repository) + "/git/blobs/" + blobSha);
            using (HttpResponseMessage response = await SendAsync(context, uri, cancellationToken, RawMediaType, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
            {
                long? declared = response.Content.Headers.ContentLength;
                if (declared.HasValue && declared.Value > maxBytes)
                {
                    throw new GitProviderException(GitErrorKind.InvalidResponse,
                        string.Format(CultureInfo.InvariantCulture, "The file is too large ({0:N0} bytes; the limit is {1:N0}).", declared.Value, maxBytes));
                }

                using (System.IO.Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var buffer = new System.IO.MemoryStream())
                {
                    var chunk = new byte[81920];
                    int read;
                    while ((read = await stream.ReadAsync(chunk, 0, chunk.Length, cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        if (buffer.Length + read > maxBytes)
                        {
                            throw new GitProviderException(GitErrorKind.InvalidResponse,
                                string.Format(CultureInfo.InvariantCulture, "The file is larger than the limit of {0:N0} bytes.", maxBytes));
                        }

                        buffer.Write(chunk, 0, read);
                    }

                    return buffer.ToArray();
                }
            }
        }

        public void Dispose()
        {
            _http.Dispose();
        }

        // ------------------------------------------------------------------ HTTP

        private static HttpMessageHandler CreateDefaultHandler()
        {
            return new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                UseProxy = true,
                // Corporate proxies that require Windows authentication.
                DefaultProxyCredentials = CredentialCache.DefaultCredentials,
                AllowAutoRedirect = false
            };
        }

        private async Task ForEachPageAsync(GitApiContext context, Uri first, int maxResults, CancellationToken cancellationToken, Action<JsonElement> onItem)
        {
            Uri next = first;
            int count = 0;
            int pages = 0;
            int maxPages = Math.Max(1, (maxResults + PageSize - 1) / PageSize);
            while (next != null && pages < maxPages && count < maxResults)
            {
                using (HttpResponseMessage response = await SendAsync(context, next, cancellationToken).ConfigureAwait(false))
                using (JsonDocument json = await ReadJsonAsync(response).ConfigureAwait(false))
                {
                    if (json.RootElement.ValueKind != JsonValueKind.Array)
                    {
                        throw new GitProviderException(GitErrorKind.InvalidResponse, "The provider returned an unexpected response (array expected).");
                    }

                    foreach (JsonElement element in json.RootElement.EnumerateArray())
                    {
                        onItem(element);
                        count++;
                    }

                    next = GetNextPage(context, response);
                    pages++;
                }
            }
        }

        /// <summary>Follows rel="next" only within the configured API base address (the token must not leak elsewhere).</summary>
        internal static Uri GetNextPage(GitApiContext context, HttpResponseMessage response)
        {
            IEnumerable<string> links;
            if (!response.Headers.TryGetValues("Link", out links))
            {
                return null;
            }

            Match match = NextLinkPattern.Match(string.Join(",", links));
            Uri next;
            if (!match.Success || !Uri.TryCreate(match.Groups[1].Value, UriKind.Absolute, out next))
            {
                return null;
            }

            string basePrefix = context.ApiBaseUri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/";
            return next.Scheme == Uri.UriSchemeHttps && next.AbsoluteUri.StartsWith(basePrefix, StringComparison.OrdinalIgnoreCase) ? next : null;
        }

        private const string JsonMediaType = "application/vnd.github+json";
        private const string RawMediaType = "application/vnd.github.raw+json";

        private Task<HttpResponseMessage> SendAsync(GitApiContext context, Uri uri, CancellationToken cancellationToken)
        {
            return SendAsync(context, uri, cancellationToken, JsonMediaType, HttpCompletionOption.ResponseContentRead);
        }

        private async Task<HttpResponseMessage> SendAsync(GitApiContext context, Uri uri, CancellationToken cancellationToken, string mediaType, HttpCompletionOption completion)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("DatabaseBackupRestoreTool", "1.0"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(mediaType));
            request.Headers.Add("X-GitHub-Api-Version", GitHubDefaults.ApiVersion);
            if (context.HasToken)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.Token);
            }

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, completion, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException ex)
            {
                throw new GitProviderException(GitErrorKind.Timeout, "The request to " + uri.Host + " timed out.", null, null, ex);
            }
            catch (HttpRequestException ex)
            {
                string detail = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                throw new GitProviderException(GitErrorKind.Network, "Could not reach " + uri.Host + ": " + detail, null, null, ex);
            }
            finally
            {
                request.Dispose();
            }

            _logger.Debug("GitHub GET {Path} -> {Status}", uri.AbsolutePath, (int)response.StatusCode);
            if (response.IsSuccessStatusCode)
            {
                return response;
            }

            using (response)
            {
                throw await CreateErrorAsync(response, context).ConfigureAwait(false);
            }
        }

        private static async Task<GitProviderException> CreateErrorAsync(HttpResponseMessage response, GitApiContext context)
        {
            string body = response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            string apiMessage = ExtractMessage(body);
            HttpStatusCode status = response.StatusCode;
            DateTime? reset = null;
            IEnumerable<string> values;
            if (response.Headers.TryGetValues("X-RateLimit-Reset", out values))
            {
                long seconds;
                if (long.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out seconds))
                {
                    reset = FromUnixSeconds(seconds);
                }
            }

            bool rateLimited = (response.Headers.TryGetValues("X-RateLimit-Remaining", out values) && values.FirstOrDefault() == "0")
                               || apiMessage.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0;
            string detail = string.IsNullOrEmpty(apiMessage) ? string.Empty : " GitHub says: " + apiMessage;

            switch ((int)status)
            {
                case 401:
                    return new GitProviderException(GitErrorKind.Unauthorized, (context.HasToken ? "The access token was rejected." : "Authentication is required.") + detail, status);
                case 403:
                case 429:
                    if (rateLimited)
                    {
                        return new GitProviderException(GitErrorKind.RateLimited, "The GitHub API rate limit has been reached." + detail, status, reset);
                    }

                    if (response.Headers.Contains("X-GitHub-SSO"))
                    {
                        return new GitProviderException(GitErrorKind.SsoRequired, "The token must be authorised for the organisation's single sign-on." + detail, status);
                    }

                    return new GitProviderException(GitErrorKind.Forbidden, "Access was denied." + detail, status);
                case 404:
                    return new GitProviderException(GitErrorKind.NotFound, "Not found." + detail, status);
                case 409:
                    return new GitProviderException(GitErrorKind.EmptyRepository, "The repository is empty." + detail, status);
                default:
                    return (int)status >= 500
                        ? new GitProviderException(GitErrorKind.ServerError, "GitHub returned a server error (" + (int)status + ")." + detail, status)
                        : new GitProviderException(GitErrorKind.InvalidResponse, "Unexpected response " + (int)status + "." + detail, status);
            }
        }

        private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
        {
            byte[] content = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            try
            {
                return JsonDocument.Parse(content, new JsonDocumentOptions { MaxDepth = 64 });
            }
            catch (JsonException ex)
            {
                throw new GitProviderException(GitErrorKind.InvalidResponse, "The provider returned invalid JSON.", response.StatusCode, null, ex);
            }
        }

        private static string ExtractMessage(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            try
            {
                using (JsonDocument json = JsonDocument.Parse(body))
                {
                    return json.RootElement.ValueKind == JsonValueKind.Object ? GetString(json.RootElement, "message") ?? string.Empty : string.Empty;
                }
            }
            catch (JsonException)
            {
                return string.Empty;
            }
        }

        // ------------------------------------------------------------------ helpers

        private static Uri BuildUri(GitApiContext context, string relative)
        {
            return new Uri(context.ApiBaseUri.AbsoluteUri.TrimEnd('/') + "/" + relative);
        }

        private static string Escape(string value)
        {
            return Uri.EscapeDataString(value);
        }

        private static void ValidateRepository(string owner, string repository)
        {
            if (!GitNameRules.IsValidOwner(owner) || !GitNameRules.IsValidRepositoryName(repository))
            {
                throw new GitProviderException(GitErrorKind.InvalidRequest, "The repository owner or name is not valid.");
            }
        }

        private static void ValidateSha(string sha)
        {
            if (!GitNameRules.IsValidCommitSha(sha))
            {
                throw new GitProviderException(GitErrorKind.InvalidRequest, "The commit SHA is not valid.");
            }
        }

        private static GitRepositoryInfo ParseRepository(JsonElement element)
        {
            JsonElement owner;
            JsonElement permissions;
            var info = new GitRepositoryInfo
            {
                Name = GetString(element, "name"),
                FullName = GetString(element, "full_name"),
                Description = GetString(element, "description"),
                IsPrivate = GetBool(element, "private"),
                IsArchived = GetBool(element, "archived"),
                DefaultBranch = GetString(element, "default_branch"),
                HtmlUrl = GetString(element, "html_url"),
                PushedAtUtc = GetDate(element, "pushed_at"),
                Owner = element.TryGetProperty("owner", out owner) && owner.ValueKind == JsonValueKind.Object ? GetString(owner, "login") : null
            };

            if (element.TryGetProperty("permissions", out permissions) && permissions.ValueKind == JsonValueKind.Object)
            {
                info.CanPull = GetBool(permissions, "pull");
                info.CanPush = GetBool(permissions, "push");
            }

            return info;
        }

        private static string GetString(JsonElement element, string name)
        {
            JsonElement value;
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static bool GetBool(JsonElement element, string name)
        {
            JsonElement value;
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.True;
        }

        private static long GetLong(JsonElement element, string name)
        {
            JsonElement value;
            long number;
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value)
                   && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out number)
                ? number
                : 0;
        }

        private static int GetInt(JsonElement element, string name)
        {
            long value = GetLong(element, name);
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }

        private static DateTime? GetDate(JsonElement element, string name)
        {
            DateTime date;
            string text = GetString(element, name);
            return text != null && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out date)
                ? date
                : (DateTime?)null;
        }

        private static DateTime? FromUnixSeconds(long seconds)
        {
            return seconds <= 0 ? (DateTime?)null : new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
        }
    }
}
