using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>How a script's local copy relates to the selected repository version.</summary>
    public enum ScriptSyncState
    {
        /// <summary>In the repository, never downloaded.</summary>
        NotDownloaded,

        /// <summary>The local copy equals the repository version.</summary>
        UpToDate,

        /// <summary>The repository has a newer version; the local copy is unchanged since download.</summary>
        ChangedInRepository,

        /// <summary>The local copy was edited; the repository version is unchanged.</summary>
        ModifiedLocally,

        /// <summary>Both the local copy and the repository version changed.</summary>
        Conflict,

        /// <summary>Downloaded before but the local file has been deleted.</summary>
        MissingLocally,

        /// <summary>Downloaded before but no longer in the repository folder.</summary>
        DeletedInRepository,

        /// <summary>A local .sql file that never came from the repository.</summary>
        LocalOnly
    }

    /// <summary>One script: its repository entry, its local copy and their relationship.</summary>
    public sealed class ScriptFileInfo
    {
        /// <summary>Path relative to the selected script folder (= relative to the local folder), '/'-separated.</summary>
        public string RelativePath { get; set; }

        public string FileName => RelativePath.Substring(RelativePath.LastIndexOf('/') + 1);

        /// <summary>Sub-folder within the script folder ("" for the folder itself).</summary>
        public string SubFolder => RelativePath.Contains("/") ? RelativePath.Substring(0, RelativePath.LastIndexOf('/')) : string.Empty;

        /// <summary>1-based execution position: the natural order of the paths, or the order chosen by the user.</summary>
        public int Order { get; set; }

        /// <summary>Full repository path, or null when the file is not in the repository.</summary>
        public string RepositoryPath { get; set; }
        public string RepositoryBlobSha { get; set; }
        public long? RepositorySize { get; set; }

        public bool LocalExists { get; set; }
        public string LocalFullPath { get; set; }
        public long? LocalSize { get; set; }
        public DateTime? LocalModifiedUtc { get; set; }
        public string LocalBlobSha { get; set; }
        public bool LocalReadOnly { get; set; }

        /// <summary>Blob SHA recorded in the manifest at the last download (null when unknown).</summary>
        public string ManifestBlobSha { get; set; }

        public ScriptSyncState State { get; set; }

        /// <summary>The local copy exists but differs from the repository version (warning before execution).</summary>
        public bool DiffersFromRepository => State == ScriptSyncState.ChangedInRepository || State == ScriptSyncState.ModifiedLocally
                                             || State == ScriptSyncState.Conflict || State == ScriptSyncState.DeletedInRepository
                                             || State == ScriptSyncState.LocalOnly;

        public bool InRepository => RepositoryBlobSha != null;
    }

    /// <summary>Local scripts folder of the active repository selection, compared with the repository.</summary>
    public sealed class ScriptWorkspace
    {
        public ActiveRepository Repository { get; set; }

        /// <summary>Absolute local folder: &lt;ScriptsFolder&gt;\&lt;Repository&gt;\&lt;Branch&gt;.</summary>
        public string LocalRoot { get; set; }

        public ScriptManifest Manifest { get; set; }

        /// <summary>The local folder holds scripts from another repository folder or server; it must be archived before downloading.</summary>
        public bool ManifestMismatch { get; set; }
        public string MismatchReason { get; set; }

        public IReadOnlyList<ScriptFileInfo> Files { get; set; } = new ScriptFileInfo[0];

        /// <summary>Non-fatal problems found while scanning (unreadable files, ignored manifest).</summary>
        public IReadOnlyList<string> Problems { get; set; } = new string[0];

        public DateTime ScannedUtc { get; set; }

        public int Count(ScriptSyncState state)
        {
            return Files.Count(f => f.State == state);
        }

        public int LocalCount => Files.Count(f => f.LocalExists);

        /// <summary>Scripts that exist locally and in the repository (the scripts that can be executed).</summary>
        public int AvailableCount => Files.Count(f => f.LocalExists && f.InRepository);

        public bool IsInSync => !ManifestMismatch && Files.All(f => f.State == ScriptSyncState.UpToDate || f.State == ScriptSyncState.LocalOnly);

        public string ManifestCommitSha => Manifest == null ? null : Manifest.CommitSha;

        /// <summary>The user changed the execution order (stored in the manifest).</summary>
        public bool HasCustomOrder { get; set; }
    }

    /// <summary>What a download would do; the user confirms anything that touches local changes.</summary>
    public sealed class SyncPlan
    {
        public ScriptWorkspace Workspace { get; set; }

        /// <summary>Safe downloads: not downloaded yet, missing locally, or changed only in the repository.</summary>
        public IReadOnlyList<ScriptFileInfo> Downloads { get; set; } = new ScriptFileInfo[0];

        /// <summary>Local edits that a download would overwrite (needs confirmation per file).</summary>
        public IReadOnlyList<ScriptFileInfo> LocalChanges { get; set; } = new ScriptFileInfo[0];

        /// <summary>Local copies of files removed from the repository (deleted only on confirmation).</summary>
        public IReadOnlyList<ScriptFileInfo> RemovedFromRepository { get; set; } = new ScriptFileInfo[0];

        public bool RequiresArchive => Workspace != null && Workspace.ManifestMismatch;

        public bool IsEmpty => !RequiresArchive && Downloads.Count == 0 && LocalChanges.Count == 0 && RemovedFromRepository.Count == 0;
    }

    /// <summary>The user's answers to the confirmations of a <see cref="SyncPlan"/>.</summary>
    public sealed class SyncDecisions
    {
        public ISet<string> OverwriteLocalChanges { get; set; } = new HashSet<string>(StringComparer.Ordinal);
        public ISet<string> DeleteRemovedFiles { get; set; } = new HashSet<string>(StringComparer.Ordinal);
        public bool ArchiveExistingFolder { get; set; }
    }

    public sealed class SyncProgress
    {
        public SyncProgress(int completed, int total, string currentFile)
        {
            Completed = completed;
            Total = total;
            CurrentFile = currentFile;
        }

        public int Completed { get; }
        public int Total { get; }
        public string CurrentFile { get; }
    }

    public sealed class SyncResult
    {
        public bool Succeeded => !Cancelled && Failed.Count == 0;
        public bool Cancelled { get; set; }
        public List<string> Downloaded { get; } = new List<string>();
        public List<string> Overwritten { get; } = new List<string>();
        public List<string> Deleted { get; } = new List<string>();
        public List<string> KeptLocal { get; } = new List<string>();
        public List<KeyValuePair<string, string>> Failed { get; } = new List<KeyValuePair<string, string>>();
        public string ArchivedTo { get; set; }
        public string CommitSha { get; set; }
        public string LocalRoot { get; set; }
        public TimeSpan Duration { get; set; }
        public string Message { get; set; }
    }

    public sealed class ScriptPreview
    {
        public ScriptFileInfo File { get; set; }
        public string Text { get; set; }
        public string EncodingName { get; set; }
        public int LineCount { get; set; }
        public long Size { get; set; }

        /// <summary>"Local file" or "Repository (commit abc1234)".</summary>
        public string Source { get; set; }

        public bool Truncated { get; set; }
    }

    public sealed class ScriptComparison
    {
        public ScriptFileInfo File { get; set; }
        public bool Identical { get; set; }

        /// <summary>The content is equal except for line endings (CRLF vs LF).</summary>
        public bool LineEndingsOnly { get; set; }

        public bool TooLargeForDiff { get; set; }
        public int AddedLines { get; set; }
        public int RemovedLines { get; set; }

        /// <summary>Unified diff: "-" repository line, "+" local line, "@@" hunk headers.</summary>
        public string UnifiedDiff { get; set; }

        public string LocalEncoding { get; set; }
        public string RepositoryEncoding { get; set; }
    }
}
