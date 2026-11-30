using System;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Parses what users paste: "owner/repo", "https://github.com/owner/repo(.git)" (also /tree/... links),
    /// "git@github.com:owner/repo.git", "ssh://git@host/owner/repo.git" and GitHub Enterprise URLs.
    /// </summary>
    public static class RepositoryUrlParser
    {
        private static readonly Regex ScpPattern = new Regex(@"^(?<user>[^@\s/]+)@(?<host>[^:\s/]+):(?<path>.+)$", RegexOptions.Compiled);

        public static bool TryParse(string input, out ParsedRepositoryLocation location)
        {
            location = null;
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string text = input.Trim();
            string host = GitHubDefaults.WebHost;
            string path;
            bool credentials = false;

            Uri uri;
            Match scp;
            if (text.IndexOf("://", StringComparison.Ordinal) > 0 && Uri.TryCreate(text, UriKind.Absolute, out uri))
            {
                if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != "ssh" && uri.Scheme != "git")
                {
                    return false;
                }

                host = uri.Host;
                path = uri.AbsolutePath;
                credentials = !string.IsNullOrEmpty(uri.UserInfo) && !(uri.Scheme == "ssh" && uri.UserInfo == "git");
            }
            else if ((scp = ScpPattern.Match(text)).Success)
            {
                host = scp.Groups["host"].Value;
                path = scp.Groups["path"].Value;
            }
            else
            {
                path = text;
            }

            string[] segments = path.Trim('/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length < 2)
            {
                return false;
            }

            string owner = segments[0];
            string name = segments[1];
            if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 4);
            }

            if (!GitNameRules.IsValidOwner(owner) || !GitNameRules.IsValidRepositoryName(name))
            {
                return false;
            }

            bool isGitHubCom = host.Equals(GitHubDefaults.WebHost, StringComparison.OrdinalIgnoreCase)
                               || host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase);
            location = new ParsedRepositoryLocation
            {
                Owner = owner,
                Name = name,
                WebHost = isGitHubCom ? GitHubDefaults.WebHost : host.ToLowerInvariant(),
                ApiBaseUrl = isGitHubCom ? GitHubDefaults.ApiBaseUrl : "https://" + host.ToLowerInvariant() + "/api/v3",
                ContainedCredentials = credentials
            };
            return true;
        }
    }
}
