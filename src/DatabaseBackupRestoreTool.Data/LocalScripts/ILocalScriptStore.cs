using System.Collections.Generic;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.LocalScripts
{
    /// <summary>
    /// File-system access for downloaded scripts. Every relative path is validated and must resolve inside
    /// the given root; folders that are junctions or symbolic links are never written through.
    /// </summary>
    public interface ILocalScriptStore
    {
        bool FolderExists(string root);

        /// <summary>The manifest, or null when there is none (or it is unreadable; see <paramref name="problem"/>).</summary>
        ScriptManifest ReadManifest(string root, out string problem);

        /// <summary>Writes the manifest atomically.</summary>
        void WriteManifest(string root, ScriptManifest manifest);

        /// <summary>All *.sql files below the root (case-insensitive extension), skipping links and unsafe names.</summary>
        IReadOnlyList<LocalScriptFile> ListSqlFiles(string root);

        byte[] ReadFile(string root, string relativePath, long maxBytes);

        /// <summary>Writes through a temporary file and replaces the target, so a failure never leaves a half-written script.</summary>
        void WriteFileAtomic(string root, string relativePath, byte[] content);

        void DeleteFile(string root, string relativePath);

        /// <summary>Renames the folder to "&lt;root&gt;.archived-yyyyMMdd-HHmmss" and returns the new path. Nothing is deleted.</summary>
        string ArchiveFolder(string root);
    }
}
