using System;
using System.Globalization;
using DatabaseBackupRestoreTool.Data.GitHub;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Plain-language advice for Git provider failures.</summary>
    public static class GitErrorAdvisor
    {
        public static string GetHint(GitProviderException error, bool hasToken, string apiHost)
        {
            if (error == null)
            {
                return null;
            }

            switch (error.Kind)
            {
                case GitErrorKind.Unauthorized:
                    return "The access token is invalid, expired or revoked. Create a new one in GitHub: Settings → Developer settings → Personal access tokens. "
                         + "Fine-grained tokens need 'Contents: Read-only' for the repository; classic tokens need the 'repo' scope for private repositories.";
                case GitErrorKind.NotFound:
                    return hasToken
                        ? "The repository was not found, or the token cannot see it. Check the owner and name. Fine-grained tokens must include the repository; "
                          + "organisation repositories may require the organisation to approve the token."
                        : "The repository was not found. Check the owner and name. Private repositories need an access token.";
                case GitErrorKind.Forbidden:
                    return "The token is valid but not allowed to read this repository or resource. Grant it read access to the repository contents.";
                case GitErrorKind.SsoRequired:
                    return "The organisation uses SAML single sign-on. In GitHub open Settings → Developer settings → Personal access tokens, "
                         + "choose 'Configure SSO' for the token and authorise it for the organisation.";
                case GitErrorKind.RateLimited:
                    return "GitHub's API rate limit has been reached"
                           + (error.RateLimitResetUtc.HasValue
                               ? " until " + error.RateLimitResetUtc.Value.ToLocalTime().ToString("t", CultureInfo.CurrentCulture)
                               : string.Empty)
                           + "." + (hasToken ? " Wait for the reset and try again." : " Use an access token: authenticated requests have a much higher limit.");
                case GitErrorKind.EmptyRepository:
                    return "The repository has no commits yet. Push the SQL scripts first.";
                case GitErrorKind.Network:
                    return "Could not connect to " + (apiHost ?? "the Git server") + ". Check the network connection, the API URL and any proxy or firewall "
                         + "settings (the system proxy is used, with your Windows credentials).";
                case GitErrorKind.Timeout:
                    return "The Git server did not respond in time. Try again; very large repositories can take longer.";
                case GitErrorKind.ServerError:
                    return "The Git server reported an internal error. Try again later.";
                case GitErrorKind.InvalidRequest:
                    return error.Message;
                default:
                    return "The Git server returned an unexpected response. Check the API URL.";
            }
        }
    }
}
