using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// Validation rules for values that end up in Git provider URLs or in local file paths. They protect
    /// against URL manipulation (values are also escaped) and path traversal from repository content.
    /// </summary>
    public static class GitNameRules
    {
        // GitHub user / organisation names: letters, digits and single hyphens, max 39 characters.
        private static readonly Regex OwnerPattern = new Regex(@"^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$", RegexOptions.Compiled);

        // Repository names: letters, digits, '.', '_' and '-', max 100 characters.
        private static readonly Regex RepositoryPattern = new Regex(@"^[A-Za-z0-9._-]{1,100}$", RegexOptions.Compiled);

        private static readonly Regex ShaPattern = new Regex(@"^[0-9a-fA-F]{40}(?:[0-9a-fA-F]{24})?$", RegexOptions.Compiled);

        private static readonly char[] InvalidBranchCharacters = { ' ', '~', '^', ':', '?', '*', '[', '\\' };

        private static readonly string[] ReservedDeviceNames =
        {
            "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static bool IsValidOwner(string owner)
        {
            return owner != null && OwnerPattern.IsMatch(owner);
        }

        public static bool IsValidRepositoryName(string name)
        {
            return name != null && RepositoryPattern.IsMatch(name) && name != "." && name != "..";
        }

        public static bool IsValidCommitSha(string sha)
        {
            return sha != null && ShaPattern.IsMatch(sha);
        }

        /// <summary>Subset of git-check-ref-format rules, enough to reject unsafe or malformed branch names.</summary>
        public static bool IsValidBranchName(string branch)
        {
            if (string.IsNullOrWhiteSpace(branch) || branch.Length > 255)
            {
                return false;
            }

            return branch.IndexOfAny(InvalidBranchCharacters) < 0
                   && !branch.Any(char.IsControl)
                   && !branch.StartsWith("/", StringComparison.Ordinal) && !branch.EndsWith("/", StringComparison.Ordinal)
                   && !branch.StartsWith("-", StringComparison.Ordinal)
                   && !branch.EndsWith(".", StringComparison.Ordinal) && !branch.EndsWith(".lock", StringComparison.OrdinalIgnoreCase)
                   && !branch.Contains("..") && !branch.Contains("//") && !branch.Contains("@{");
        }

        /// <summary>
        /// True for a repository-relative path that is safe to map onto the local file system:
        /// '/'-separated, no empty, "." or ".." segments, no drive letters, backslashes, control or
        /// file-name-invalid characters, no Windows device names, at most 1024 characters.
        /// </summary>
        public static bool IsSafeRelativePath(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 1024 || path.StartsWith("/", StringComparison.Ordinal) || path.EndsWith("/", StringComparison.Ordinal))
            {
                return false;
            }

            char[] invalid = Path.GetInvalidFileNameChars().Concat(new[] { '\\', ':', '*', '?', '"', '<', '>', '|' }).ToArray();
            foreach (string segment in path.Split('/'))
            {
                if (segment.Length == 0 || segment.Length > 255 || segment == "." || segment == ".."
                    || segment.IndexOfAny(invalid) >= 0 || segment.Any(char.IsControl)
                    || segment.EndsWith(".", StringComparison.Ordinal) || segment.EndsWith(" ", StringComparison.Ordinal)
                    || ReservedDeviceNames.Contains(segment.Split('.')[0], StringComparer.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Normalises a folder typed by the user ("\scripts\", "./scripts") to "scripts"; "/" or "" is the root ("").</summary>
        public static string NormalizeFolder(string folder)
        {
            if (folder == null)
            {
                return null;
            }

            string normalized = folder.Trim().Replace('\\', '/');
            while (normalized.StartsWith("./", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            return normalized.Trim('/');
        }
    }
}
