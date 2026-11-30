using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Supported Git hosting providers. New providers implement IGitRepositoryProvider.</summary>
    public enum GitProviderType
    {
        GitHub
    }

    /// <summary>Where and how to reach one repository. Never contains the access token.</summary>
    public sealed class RepositorySettings
    {
        public string ProfileName { get; set; }

        public GitProviderType Provider { get; set; } = GitProviderType.GitHub;

        /// <summary>REST API root, e.g. https://api.github.com or https://github.example.com/api/v3 (GitHub Enterprise Server).</summary>
        public string ApiBaseUrl { get; set; } = GitHubDefaults.ApiBaseUrl;

        /// <summary>User or organisation that owns the repository.</summary>
        public string RepositoryOwner { get; set; }

        public string RepositoryName { get; set; }

        public string BranchName { get; set; }

        /// <summary>Repository-relative folder with the SQL scripts ("" = repository root), always with '/' separators.</summary>
        public string ScriptFolderPath { get; set; }

        public string FullName => string.IsNullOrWhiteSpace(RepositoryOwner) || string.IsNullOrWhiteSpace(RepositoryName)
            ? null
            : RepositoryOwner.Trim() + "/" + RepositoryName.Trim();

        public RepositorySettings Clone()
        {
            return (RepositorySettings)MemberwiseClone();
        }
    }

    public static class GitHubDefaults
    {
        public const string ApiBaseUrl = "https://api.github.com";
        public const string WebHost = "github.com";
        public const string ApiVersion = "2022-11-28";
    }

    /// <summary>A saved repository profile (dbo.RepositoryProfile), owned by one Windows user.</summary>
    public sealed class RepositoryProfile
    {
        public int RepositoryProfileId { get; set; }

        public string OwnerUserName { get; set; }

        public RepositorySettings Settings { get; set; } = new RepositorySettings();

        /// <summary>DPAPI-protected access token ("dpapi:v1:..."), or null.</summary>
        public string ProtectedToken { get; set; }

        public bool HasSavedToken { get; set; }

        /// <summary>Commit SHA of the branch head when the repository was last refreshed.</summary>
        public string LastCommitSha { get; set; }

        public DateTime? LastRefreshedUtc { get; set; }

        public DateTime CreatedUtc { get; set; }

        public DateTime UpdatedUtc { get; set; }

        public byte[] RowVersion { get; set; }

        public string ProfileName => Settings == null ? null : Settings.ProfileName;
    }

    public sealed class GitRepositoryInfo
    {
        public string Owner { get; set; }
        public string Name { get; set; }
        public string FullName { get; set; }
        public string Description { get; set; }
        public bool IsPrivate { get; set; }
        public bool IsArchived { get; set; }
        public string DefaultBranch { get; set; }
        public string HtmlUrl { get; set; }
        public DateTime? PushedAtUtc { get; set; }

        /// <summary>The caller can read / write the repository (null when the provider does not say).</summary>
        public bool? CanPull { get; set; }
        public bool? CanPush { get; set; }

        public override string ToString()
        {
            return FullName;
        }
    }

    public sealed class GitBranchInfo
    {
        public string Name { get; set; }
        public string CommitSha { get; set; }
        public bool IsProtected { get; set; }
        public bool IsDefault { get; set; }

        public override string ToString()
        {
            return IsDefault ? Name + "  (default)" : Name;
        }
    }

    public sealed class GitCommitInfo
    {
        public string Sha { get; set; }
        public string Message { get; set; }
        public string AuthorName { get; set; }
        public DateTime? AuthoredAtUtc { get; set; }
        public string HtmlUrl { get; set; }

        /// <summary>First line of the commit message.</summary>
        public string Title
        {
            get
            {
                if (string.IsNullOrEmpty(Message))
                {
                    return string.Empty;
                }

                int newLine = Message.IndexOfAny(new[] { '\r', '\n' });
                return newLine < 0 ? Message : Message.Substring(0, newLine);
            }
        }
    }

    public enum GitTreeEntryType
    {
        Blob,
        Tree,
        Other
    }

    /// <summary>One file or folder of a repository tree at a specific commit.</summary>
    public sealed class GitTreeEntry
    {
        /// <summary>Repository-relative path with '/' separators.</summary>
        public string Path { get; set; }
        public GitTreeEntryType Type { get; set; }
        public long Size { get; set; }

        /// <summary>Git object SHA (for blobs: the blob SHA used to detect changed files).</summary>
        public string Sha { get; set; }

        /// <summary>Git file mode: 100644 file, 100755 executable, 120000 symbolic link, 040000 folder, 160000 submodule.</summary>
        public string Mode { get; set; }

        /// <summary>Symbolic links are never downloaded (they could point outside the scripts folder).</summary>
        public bool IsSymbolicLink => Mode == "120000";

        public string Name
        {
            get
            {
                int slash = Path == null ? -1 : Path.LastIndexOf('/');
                return slash < 0 ? Path : Path.Substring(slash + 1);
            }
        }
    }

    /// <summary>Rate-limit state reported by the provider.</summary>
    public sealed class GitRateLimit
    {
        public int Limit { get; set; }
        public int Remaining { get; set; }
        public DateTime? ResetUtc { get; set; }
    }

    /// <summary>Outcome of a repository connection test. Never contains the token.</summary>
    public sealed class GitConnectionTestResult
    {
        public bool Succeeded { get; set; }
        public bool WasCancelled { get; set; }

        /// <summary>Login the token belongs to, or null for anonymous access.</summary>
        public string AuthenticatedUser { get; set; }

        /// <summary>Classic token scopes (X-OAuth-Scopes); empty for fine-grained tokens.</summary>
        public string TokenScopes { get; set; }

        public GitRateLimit RateLimit { get; set; }

        /// <summary>The requested repository, when one was specified and is accessible.</summary>
        public GitRepositoryInfo Repository { get; set; }

        public IReadOnlyList<GitBranchInfo> Branches { get; set; }

        public TimeSpan Duration { get; set; }
        public string ErrorKind { get; set; }
        public int? StatusCode { get; set; }
        public string ErrorMessage { get; set; }
        public string ErrorHint { get; set; }
    }
}
