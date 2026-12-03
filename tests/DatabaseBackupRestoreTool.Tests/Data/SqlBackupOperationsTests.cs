using System;
using System.Collections.Generic;
using System.IO;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Preferences;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class SqlBackupOperationsTests
    {
        [Test]
        public void Backup_statements_use_parameters_and_fixed_options_only()
        {
            string full = SqlBackupOperations.BuildBackupStatement(new BackupCommand { DatabaseName = "Db'; DROP DATABASE x;--", Type = BackupType.Full, FilePath = @"D:\B\x.bak", Compression = true });
            Assert.That(full, Is.EqualTo("BACKUP DATABASE @Database TO DISK = @Path WITH COMPRESSION, CHECKSUM, NAME = @Name, DESCRIPTION = @Description, STATS = 5;"));
            Assert.That(full, Does.Not.Contain("DROP"));

            string diff = SqlBackupOperations.BuildBackupStatement(new BackupCommand { Type = BackupType.Differential, Checksum = false, Compression = false, StatsPercent = 10 });
            Assert.That(diff, Is.EqualTo("BACKUP DATABASE @Database TO DISK = @Path WITH DIFFERENTIAL, NO_COMPRESSION, NO_CHECKSUM, NAME = @Name, DESCRIPTION = @Description, STATS = 10;"));

            string log = SqlBackupOperations.BuildBackupStatement(new BackupCommand { Type = BackupType.Log, CopyOnly = true });
            Assert.That(log, Is.EqualTo("BACKUP LOG @Database TO DISK = @Path WITH COPY_ONLY, CHECKSUM, NAME = @Name, DESCRIPTION = @Description, STATS = 5;"));
        }

        [TestCase("10 percent processed.", 10)]
        [TestCase(" 100 percent processed.", 100)]
        [TestCase("Processed 465 pages for database 'x'", null)]
        public void Progress_messages_are_parsed(string message, int? percent)
        {
            Assert.That(SqlBackupOperations.ParsePercent(message), Is.EqualTo(percent));
        }

        [Test]
        public void The_longest_matching_volume_is_used()
        {
            var volumes = new List<KeyValuePair<string, long>>
            {
                new KeyValuePair<string, long>(@"C:\", 10),
                new KeyValuePair<string, long>(@"D:\", 20),
                new KeyValuePair<string, long>(@"D:\Mount\Backups\", 30),
                new KeyValuePair<string, long>("/", 40),
                new KeyValuePair<string, long>("/var/opt/mssql", 50)
            };

            Assert.That(SqlBackupOperations.MatchVolume(@"d:\backups", volumes).Value.Value, Is.EqualTo(20));
            Assert.That(SqlBackupOperations.MatchVolume(@"D:\Mount\Backups\Nightly", volumes).Value.Value, Is.EqualTo(30));
            Assert.That(SqlBackupOperations.MatchVolume("/var/opt/mssql/backup", volumes).Value.Value, Is.EqualTo(50));
            Assert.That(SqlBackupOperations.MatchVolume("/home/x", volumes).Value.Value, Is.EqualTo(40));
            Assert.That(SqlBackupOperations.MatchVolume(@"\\fs\share", volumes), Is.Null);
            Assert.That(SqlBackupOperations.MatchVolume(@"E:\x", volumes), Is.Null);
        }

        [Test]
        public void Preferences_round_trip_and_survive_a_corrupt_file()
        {
            string folder = Path.Combine(Path.GetTempPath(), "dbrt-prefs-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new UserPreferencesStore(new AppSettings { DataRootFolder = folder });
                Assert.That(store.Load().BackupBeforeExecution, Is.False);

                var preferences = store.Load();
                preferences.BackupBeforeExecution = true;
                preferences.BackupFolders["SQL01"] = @"D:\Backups";
                store.Save(preferences);
                store.Save(store.Load());

                UserPreferences loaded = store.Load();
                Assert.That(loaded.BackupBeforeExecution, Is.True);
                Assert.That(loaded.BackupFolders["sql01"], Is.EqualTo(@"D:\Backups"), "server names are case-insensitive");

                File.WriteAllText(Path.Combine(folder, UserPreferencesStore.FileName), "{ broken");
                Assert.That(store.Load().BackupBeforeExecution, Is.False);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
