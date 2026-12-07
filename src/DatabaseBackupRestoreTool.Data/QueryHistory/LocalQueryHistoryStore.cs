using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Data.QueryHistory
{
    /// <summary>The query editor's local history of executed queries (text included, secrets masked).</summary>
    public interface ILocalQueryHistoryStore
    {
        /// <summary>Newest first. An unreadable file (another Windows user, corrupt) gives an empty list.</summary>
        IReadOnlyList<LocalQueryHistoryEntry> Load();

        /// <summary>Adds an entry; keeps the newest <see cref="LocalQueryHistoryStore.MaxEntries"/>.</summary>
        void Add(LocalQueryHistoryEntry entry);

        void Clear();
    }

    /// <summary>
    /// Keeps the history in query-history.dat in the user's data folder. The file is the JSON list protected with
    /// <see cref="ISecretProtector"/> (Windows DPAPI, current user), so the SQL text is never on disk in plain text and
    /// cannot be read by other Windows users. The text is masked by the caller before it gets here.
    /// </summary>
    public sealed class LocalQueryHistoryStore : ILocalQueryHistoryStore
    {
        public const string FileName = "query-history.dat";
        public const int MaxEntries = 200;

        private readonly string _path;
        private readonly ISecretProtector _protector;
        private readonly object _sync = new object();

        public LocalQueryHistoryStore(AppSettings settings, ISecretProtector protector)
        {
            Guard.NotNull(settings, nameof(settings));
            _protector = Guard.NotNull(protector, nameof(protector));
            _path = Path.Combine(settings.DataRootFolder ?? Path.GetTempPath(), FileName);
        }

        public IReadOnlyList<LocalQueryHistoryEntry> Load()
        {
            lock (_sync)
            {
                return Read();
            }
        }

        public void Add(LocalQueryHistoryEntry entry)
        {
            Guard.NotNull(entry, nameof(entry));
            if (entry.Text != null && entry.Text.Length > LocalQueryHistoryEntry.MaxTextLength)
            {
                entry.Text = entry.Text.Substring(0, LocalQueryHistoryEntry.MaxTextLength);
            }

            lock (_sync)
            {
                List<LocalQueryHistoryEntry> entries = Read();
                entries.Insert(0, entry);
                Write(entries.Take(MaxEntries).ToList());
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }
            }
        }

        private List<LocalQueryHistoryEntry> Read()
        {
            try
            {
                if (!File.Exists(_path))
                {
                    return new List<LocalQueryHistoryEntry>();
                }

                string json = _protector.Unprotect(File.ReadAllText(_path, Encoding.UTF8).Trim());
                List<LocalQueryHistoryEntry> entries = JsonSerializer.Deserialize<List<LocalQueryHistoryEntry>>(json) ?? new List<LocalQueryHistoryEntry>();
                return entries.Where(e => e != null).OrderByDescending(e => e.ExecutedUtc).ToList();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is CryptographicException
                                       || ex is FormatException || ex is ArgumentException)
            {
                return new List<LocalQueryHistoryEntry>();
            }
        }

        private void Write(List<LocalQueryHistoryEntry> entries)
        {
            PathHelper.EnsureDirectory(Path.GetDirectoryName(_path));
            string temp = _path + ".tmp";
            File.WriteAllText(temp, _protector.Protect(JsonSerializer.Serialize(entries)), new UTF8Encoding(false));
            if (File.Exists(_path))
            {
                File.Replace(temp, _path, null);
            }
            else
            {
                File.Move(temp, _path);
            }
        }
    }
}
