using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.LocalScripts
{
    public sealed class LocalScriptStore : ILocalScriptStore
    {
        public const string ManifestFileName = ".dbtool-manifest.json";
        private const string TempSuffix = ".dbtool-tmp";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public bool FolderExists(string root)
        {
            return Directory.Exists(root);
        }

        public ScriptManifest ReadManifest(string root, out string problem)
        {
            problem = null;
            string path = Path.Combine(root, ManifestFileName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var info = new FileInfo(path);
                if (info.Length > 16 * 1024 * 1024)
                {
                    problem = "The manifest file is unexpectedly large and was ignored.";
                    return null;
                }

                ScriptManifest manifest = JsonSerializer.Deserialize<ScriptManifest>(File.ReadAllBytes(path), JsonOptions);
                if (manifest == null || manifest.FormatVersion != 1)
                {
                    problem = "The manifest file has an unknown format and was ignored.";
                    return null;
                }

                manifest.Files = (manifest.Files ?? new List<ScriptManifestFile>())
                    .Where(f => f != null && GitNameRules.IsSafeRelativePath(f.RelativePath))
                    .ToList();
                return manifest;
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                problem = "The manifest file could not be read (" + ex.Message + ") and was ignored.";
                return null;
            }
        }

        public void WriteManifest(string root, ScriptManifest manifest)
        {
            Guard.NotNull(manifest, nameof(manifest));
            string fullRoot = PathHelper.EnsureDirectory(root);
            WriteAtomic(Path.Combine(fullRoot, ManifestFileName), JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions));
        }

        public IReadOnlyList<LocalScriptFile> ListSqlFiles(string root)
        {
            var files = new List<LocalScriptFile>();
            if (!Directory.Exists(root))
            {
                return files;
            }

            string fullRoot = Path.GetFullPath(root);
            var pending = new Stack<DirectoryInfo>();
            pending.Push(new DirectoryInfo(fullRoot));
            while (pending.Count > 0)
            {
                DirectoryInfo directory = pending.Pop();
                foreach (DirectoryInfo child in directory.EnumerateDirectories())
                {
                    if ((child.Attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        pending.Push(child);
                    }
                }

                foreach (FileInfo file in directory.EnumerateFiles())
                {
                    if ((file.Attributes & FileAttributes.ReparsePoint) != 0
                        || !file.Name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string relative = file.FullName.Substring(fullRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        .Replace(Path.DirectorySeparatorChar, '/');
                    if (!GitNameRules.IsSafeRelativePath(relative))
                    {
                        continue;
                    }

                    files.Add(new LocalScriptFile
                    {
                        RelativePath = relative,
                        FullPath = file.FullName,
                        Size = file.Length,
                        LastWriteUtc = file.LastWriteTimeUtc,
                        IsReadOnly = file.IsReadOnly
                    });
                }
            }

            return files;
        }

        public byte[] ReadFile(string root, string relativePath, long maxBytes)
        {
            string path = Resolve(root, relativePath);
            var info = new FileInfo(path);
            if (info.Length > maxBytes)
            {
                throw new IOException(string.Format(CultureInfo.InvariantCulture, "'{0}' is larger than {1:N0} bytes.", relativePath, maxBytes));
            }

            return File.ReadAllBytes(path);
        }

        public void WriteFileAtomic(string root, string relativePath, byte[] content)
        {
            Guard.NotNull(content, nameof(content));
            string fullRoot = PathHelper.EnsureDirectory(root);
            string path = Resolve(fullRoot, relativePath);
            string directory = Path.GetDirectoryName(path);
            EnsureNoLinksBetween(fullRoot, directory);
            Directory.CreateDirectory(directory);
            EnsureNoLinksBetween(fullRoot, directory);
            WriteAtomic(path, content);
        }

        public void DeleteFile(string root, string relativePath)
        {
            string fullRoot = Path.GetFullPath(root);
            string path = Resolve(fullRoot, relativePath);
            EnsureNoLinksBetween(fullRoot, Path.GetDirectoryName(path));
            if (File.Exists(path))
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }

        public string ArchiveFolder(string root)
        {
            string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            string target = fullRoot + ".archived-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            int suffix = 1;
            while (Directory.Exists(target) || File.Exists(target))
            {
                target = fullRoot + ".archived-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + suffix++;
            }

            Directory.Move(fullRoot, target);
            return target;
        }

        private static string Resolve(string root, string relativePath)
        {
            if (!GitNameRules.IsSafeRelativePath(relativePath))
            {
                throw new InvalidOperationException("Unsafe script path rejected: " + relativePath);
            }

            return PathHelper.CombineWithinRoot(root, relativePath);
        }

        /// <summary>
        /// Refuses to write when any existing folder between the root and the target is a junction or symbolic
        /// link: such a link could redirect the write outside the scripts folder.
        /// </summary>
        private static void EnsureNoLinksBetween(string root, string directory)
        {
            string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            for (var current = new DirectoryInfo(directory); current != null; current = current.Parent)
            {
                string currentPath = current.FullName.TrimEnd(Path.DirectorySeparatorChar);
                if (currentPath.Length < fullRoot.Length)
                {
                    break;
                }

                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException("The folder '" + current.FullName + "' is a link; scripts are not written through links.");
                }

                if (string.Equals(currentPath, fullRoot, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }
        }

        private static void WriteAtomic(string path, byte[] content)
        {
            string temp = path + TempSuffix + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            try
            {
                File.WriteAllBytes(temp, content);
                if (File.Exists(path))
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                    {
                        throw new UnauthorizedAccessException("'" + Path.GetFileName(path) + "' is read-only.");
                    }

                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch (IOException)
                    {
                        // Leftover temp files are ignored by the scanner (not *.sql).
                    }
                }
            }
        }
    }
}
