using System;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Data.GitHub
{
    /// <summary>
    /// Endpoint and credentials for one series of provider calls. The token is held only for the duration
    /// of the calls and is never logged; ToString() deliberately omits it.
    /// </summary>
    public sealed class GitApiContext
    {
        public GitApiContext(string apiBaseUrl, string token)
        {
            Uri uri;
            if (!Uri.TryCreate(Guard.NotNullOrWhiteSpace(apiBaseUrl, nameof(apiBaseUrl)).Trim().TrimEnd('/'), UriKind.Absolute, out uri)
                || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new GitProviderException(GitErrorKind.InvalidRequest, "The API URL must be an absolute https:// address without credentials, query or fragment.");
            }

            ApiBaseUri = uri;
            Token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        }

        public Uri ApiBaseUri { get; }

        public string Token { get; }

        public bool HasToken => Token != null;

        public override string ToString()
        {
            return ApiBaseUri + (HasToken ? " (token)" : " (anonymous)");
        }
    }
}
