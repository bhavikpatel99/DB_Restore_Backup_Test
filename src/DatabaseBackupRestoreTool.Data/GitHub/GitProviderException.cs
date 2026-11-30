using System;
using System.Net;

namespace DatabaseBackupRestoreTool.Data.GitHub
{
    /// <summary>Category of a Git provider failure (drives the advice shown to the user).</summary>
    public enum GitErrorKind
    {
        Unauthorized,
        Forbidden,
        SsoRequired,
        RateLimited,
        NotFound,
        EmptyRepository,
        Network,
        Timeout,
        ServerError,
        InvalidResponse,
        InvalidRequest
    }

    /// <summary>A failed Git provider call. The message never contains the access token.</summary>
    [Serializable]
    public sealed class GitProviderException : Exception
    {
        public GitProviderException(GitErrorKind kind, string message, HttpStatusCode? statusCode = null, DateTime? rateLimitResetUtc = null, Exception innerException = null)
            : base(message, innerException)
        {
            Kind = kind;
            StatusCode = statusCode;
            RateLimitResetUtc = rateLimitResetUtc;
        }

        public GitErrorKind Kind { get; }

        public HttpStatusCode? StatusCode { get; }

        public DateTime? RateLimitResetUtc { get; }
    }
}
