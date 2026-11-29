using System;
using System.IO;
using System.Linq;
using System.Text;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// File-system path helpers. <see cref="CombineWithinRoot"/> and <see cref="IsPathWithinRoot"/> are the
    /// building blocks of path-traversal protection used when writing files that come from Git.
    /// </summary>
    public static class PathHelper
    {
        private static readonly string[] ReservedDeviceNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        /// <summary>Creates the directory if needed and returns its full path.</summary>
        public static string EnsureDirectory(string path)
        {
            Guard.NotNullOrWhiteSpace(path, nameof(path));
            string fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(fullPath);
            return fullPath;
        }

        /// <summary>
        /// Returns true when <paramref name="candidatePath"/> resolves to <paramref name="rootPath"/> itself or
        /// to a location beneath it. Comparison is case-insensitive (Windows semantics).
        /// </summary>
        public static bool IsPathWithinRoot(string rootPath, string candidatePath)
        {
            if (string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(candidatePath))
            {
                return false;
            }

            string root;
            string candidate;
            try
            {
                root = AppendSeparator(Path.GetFullPath(rootPath));
                candidate = AppendSeparator(Path.GetFullPath(candidatePath));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return false;
            }

            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Combines a root folder with a relative path (for example a path received from a Git repository)
        /// and guarantees the result stays inside the root. Throws <see cref="InvalidOperationException"/>
        /// for absolute paths, drive-qualified paths or ".." segments that escape the root.
        /// </summary>
        public static string CombineWithinRoot(string rootPath, string relativePath)
        {
            Guard.NotNullOrWhiteSpace(rootPath, nameof(rootPath));
            Guard.NotNullOrWhiteSpace(relativePath, nameof(relativePath));

            string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Trim();
            if (Path.IsPathRooted(normalized) || normalized.Contains(":"))
            {
                throw new InvalidOperationException("Absolute or drive-qualified paths are not allowed: " + relativePath);
            }

            string combined;
            try
            {
                combined = Path.GetFullPath(Path.Combine(rootPath, normalized));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                throw new InvalidOperationException("Invalid path: " + relativePath, ex);
            }

            if (!IsPathWithinRoot(rootPath, combined) || string.Equals(
                    AppendSeparator(Path.GetFullPath(rootPath)), AppendSeparator(combined), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Path escapes the allowed folder: " + relativePath);
            }

            return combined;
        }

        /// <summary>
        /// Converts arbitrary text (repository or branch names, report titles) into a safe single file or
        /// folder name. Invalid characters become '_', reserved device names are prefixed with '_'.
        /// </summary>
        public static string SanitizeFileName(string name, string fallback = "unnamed")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return fallback;
            }

            char[] invalid = Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }).ToArray();
            var builder = new StringBuilder(name.Length);
            foreach (char c in name.Trim())
            {
                builder.Append(invalid.Contains(c) || char.IsControl(c) ? '_' : c);
            }

            string result = builder.ToString().Trim(' ', '.');
            if (result.Length == 0)
            {
                return fallback;
            }

            string withoutExtension = result.Split('.')[0];
            if (ReservedDeviceNames.Contains(withoutExtension, StringComparer.OrdinalIgnoreCase))
            {
                result = "_" + result;
            }

            return result.Length > 120 ? result.Substring(0, 120) : result;
        }

        private static string AppendSeparator(string path)
        {
            return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? path
                : path + Path.DirectorySeparatorChar;
        }
    }
}
