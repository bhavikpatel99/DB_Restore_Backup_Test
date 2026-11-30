using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>
    /// Written next to the downloaded scripts (".dbtool-manifest.json"). Records which repository, branch,
    /// folder and commit the local copies came from and the blob SHA of every file as downloaded, which is
    /// what lets the tool tell "modified locally" apart from "changed in the repository".
    /// </summary>
    public sealed class ScriptManifest
    {
        public int FormatVersion { get; set; } = 1;
        public string RepositoryFullName { get; set; }
        public string ApiBaseUrl { get; set; }
        public string BranchName { get; set; }
        public string ScriptFolderPath { get; set; }
        public string CommitSha { get; set; }
        public DateTime DownloadedUtc { get; set; }
        public string DownloadedBy { get; set; }
        public List<ScriptManifestFile> Files { get; set; } = new List<ScriptManifestFile>();

        /// <summary>
        /// Execution order chosen by the user (relative paths). Null or empty means the natural order of the paths.
        /// Scripts not listed (for example new ones) follow in natural order.
        /// </summary>
        public List<string> ExecutionOrder { get; set; }
    }

    public sealed class ScriptManifestFile
    {
        /// <summary>Path relative to the local scripts folder, '/'-separated.</summary>
        public string RelativePath { get; set; }

        /// <summary>Git blob SHA of the content as downloaded.</summary>
        public string BlobSha { get; set; }

        public long Size { get; set; }

        /// <summary>Commit the file was downloaded from.</summary>
        public string CommitSha { get; set; }

        public DateTime DownloadedUtc { get; set; }
    }

    /// <summary>A .sql file found in the local scripts folder.</summary>
    public sealed class LocalScriptFile
    {
        public string RelativePath { get; set; }
        public string FullPath { get; set; }
        public long Size { get; set; }
        public DateTime LastWriteUtc { get; set; }
        public bool IsReadOnly { get; set; }
    }
}
