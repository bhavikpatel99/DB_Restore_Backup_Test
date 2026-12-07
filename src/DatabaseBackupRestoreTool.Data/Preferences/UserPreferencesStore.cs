using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Data.Preferences
{
    /// <summary>Choices the user makes in the application that are kept between sessions. Contains no secrets.</summary>
    public sealed class UserPreferences
    {
        /// <summary>Create a full, copy-only backup before every script execution (pre-ticked in the review).</summary>
        public bool BackupBeforeExecution { get; set; }

        /// <summary>Last backup folder per server (key: server name as reported by the server, upper case).</summary>
        public Dictionary<string, string> BackupFolders { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public bool VerifyBackups { get; set; } = true;

        /// <summary>Query editor: command timeout in seconds (0 = no timeout).</summary>
        public int QueryTimeoutSeconds { get; set; } = 60;

        /// <summary>Query editor: rows kept per result set.</summary>
        public int QueryMaxRows { get; set; } = 50000;

        /// <summary>Query editor: read-only mode for non-production databases (production always starts read-only).</summary>
        public bool QueryReadOnly { get; set; }
    }

    public interface IUserPreferencesStore
    {
        UserPreferences Load();

        void Save(UserPreferences preferences);
    }

    /// <summary>
    /// Stores <see cref="UserPreferences"/> as JSON in the user's data folder (preferences.json). A missing or unreadable
    /// file gives the defaults; writes are atomic.
    /// </summary>
    public sealed class UserPreferencesStore : IUserPreferencesStore
    {
        public const string FileName = "preferences.json";
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };
        private readonly string _path;
        private readonly object _sync = new object();

        public UserPreferencesStore(AppSettings settings)
        {
            Guard.NotNull(settings, nameof(settings));
            _path = Path.Combine(settings.DataRootFolder ?? Path.GetTempPath(), FileName);
        }

        public UserPreferences Load()
        {
            lock (_sync)
            {
                try
                {
                    if (!File.Exists(_path))
                    {
                        return new UserPreferences();
                    }

                    UserPreferences loaded = JsonSerializer.Deserialize<UserPreferences>(File.ReadAllText(_path, Encoding.UTF8), JsonOptions) ?? new UserPreferences();
                    loaded.BackupFolders = new Dictionary<string, string>(loaded.BackupFolders ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
                    return loaded;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
                {
                    return new UserPreferences();
                }
            }
        }

        public void Save(UserPreferences preferences)
        {
            Guard.NotNull(preferences, nameof(preferences));
            lock (_sync)
            {
                string folder = Path.GetDirectoryName(_path);
                PathHelper.EnsureDirectory(folder);
                string temp = _path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(preferences, JsonOptions), new UTF8Encoding(false));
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
}
