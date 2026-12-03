using System;
using System.Collections.Generic;
using System.Data;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class SqlRestoreOperationsTests
    {
        [Test]
        public void Restore_statements_use_variables_for_every_value()
        {
            string sql = SqlRestoreOperations.BuildRestoreStatement(new RestoreCommand
            {
                DatabaseName = "Db'; DROP DATABASE x;--",
                FilePath = @"D:\B\x'.bak",
                Type = BackupType.Full,
                Moves = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Data'", @"D:\x.mdf"), new KeyValuePair<string, string>("Log", @"L:\x.ldf") },
                Replace = true,
                Checksum = true
            });

            Assert.That(sql, Is.EqualTo("RESTORE DATABASE @Database FROM DISK = @Path WITH FILE = @Position, MOVE @Logical0 TO @Physical0, MOVE @Logical1 TO @Physical1, REPLACE, RECOVERY, CHECKSUM, STATS = 5;"));
            Assert.That(sql, Does.Not.Contain("DROP").And.Not.Contain("'"));
        }

        [Test]
        public void Log_restores_with_norecovery()
        {
            string sql = SqlRestoreOperations.BuildRestoreStatement(new RestoreCommand { Type = BackupType.Log, Recovery = false, StatsPercent = 200 });

            Assert.That(sql, Is.EqualTo("RESTORE LOG @Database FROM DISK = @Path WITH FILE = @Position, NORECOVERY, STATS = 50;"));
        }

        [Test]
        public void Disconnecting_users_quotes_the_name_on_the_server()
        {
            Assert.That(SqlRestoreOperations.SingleUserPrefix, Does.Contain("QUOTENAME(@Database)").And.Contain("SINGLE_USER WITH ROLLBACK IMMEDIATE").And.Contain("@DisconnectUsers = 1"));
            Assert.That(SqlRestoreOperations.MultiUserStatement, Does.Contain("QUOTENAME(@Database)").And.Contain("MULTI_USER"));
        }

        [TestCase(1L, BackupType.Full)]
        [TestCase(2L, BackupType.Log)]
        [TestCase(5L, BackupType.Differential)]
        [TestCase(4L, null)]
        [TestCase(7L, null)]
        public void Header_backup_types(long code, BackupType? expected)
        {
            Assert.That(SqlRestoreOperations.MapBackupType(code), Is.EqualTo(expected));
        }

        [Test]
        public void Headers_are_read_by_column_name_and_tolerate_missing_columns()
        {
            var table = new DataTable();
            table.Columns.Add("BackupName", typeof(string));
            table.Columns.Add("BackupType", typeof(short));
            table.Columns.Add("Position", typeof(short));
            table.Columns.Add("DatabaseName", typeof(string));
            table.Columns.Add("BackupFinishDate", typeof(DateTime));
            table.Columns.Add("BackupSize", typeof(decimal));
            table.Columns.Add("FirstLSN", typeof(decimal));
            table.Columns.Add("SoftwareVersionMajor", typeof(int));
            table.Columns.Add("HasBackupChecksums", typeof(bool));
            table.Columns.Add("IsCopyOnly", typeof(bool));
            table.Columns.Add("KeyAlgorithm", typeof(string));
            table.Rows.Add("Nightly", (short)1, (short)2, "Sales", new DateTime(2026, 11, 30, 22, 0, 0), 1_000_000m, 42000000068000001m, 16, true, DBNull.Value, "aes_256");

            using (IDataReader reader = table.CreateDataReader())
            {
                reader.Read();
                var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    columns[reader.GetName(i)] = i;
                }

                BackupSetHeader header = SqlRestoreOperations.ReadHeader(reader, columns);
                Assert.That(header.Position, Is.EqualTo(2));
                Assert.That(header.Type, Is.EqualTo(BackupType.Full));
                Assert.That(header.DatabaseName, Is.EqualTo("Sales"));
                Assert.That(header.SizeBytes, Is.EqualTo(1_000_000));
                Assert.That(header.FirstLsn, Is.EqualTo(42000000068000001m));
                Assert.That(header.HasChecksums, Is.True);
                Assert.That(header.IsCopyOnly, Is.False);
                Assert.That(header.IsEncrypted, Is.True);
                Assert.That(header.CompressedSizeBytes, Is.Null, "column missing in older versions");
                Assert.That(header.Collation, Is.Null);
            }
        }

        [TestCase("/var/opt/mssql/data/", "/var/opt/mssql/data")]
        [TestCase(@"D:\Data\", @"D:\Data")]
        [TestCase(@"C:\", @"C:\")]
        [TestCase("/", "/")]
        [TestCase("  ", null)]
        public void Default_folders_lose_their_trailing_separator(string value, string expected)
        {
            Assert.That(SqlRestoreOperations.Trim(value), Is.EqualTo(expected));
        }

        [Test]
        public void Folder_of_the_master_files()
        {
            Assert.That(SqlRestoreOperations.FolderOf(@"C:\Program Files\MSSQL\DATA\master.mdf"), Is.EqualTo(@"C:\Program Files\MSSQL\DATA"));
            Assert.That(SqlRestoreOperations.FolderOf("/var/opt/mssql/data/master.mdf"), Is.EqualTo("/var/opt/mssql/data"));
            Assert.That(SqlRestoreOperations.FolderOf("master.mdf"), Is.Null);
        }
    }
}
