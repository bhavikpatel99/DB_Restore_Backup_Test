using System;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class BackupPathRulesTests
    {
        [TestCase(@"D:\Backups")]
        [TestCase(@"D:\")]
        [TestCase(@"E:\SQL Backups\Nightly")]
        [TestCase(@"\\fileserver\backups")]
        [TestCase(@"\\fileserver\backups\sql01")]
        public void Valid_windows_folders(string folder)
        {
            Assert.That(BackupPathRules.ValidateFolder(folder, ServerHostPlatform.Windows), Is.Null);
        }

        [TestCase("", "Enter the backup folder")]
        [TestCase("Backups", "full path")]
        [TestCase(@".\Backups", "full path")]
        [TestCase("/var/opt/mssql/backup", "full path")]
        [TestCase(@"D:\Back*ups", "not allowed")]
        [TestCase(@"D:\Backups\..\Windows", "Relative")]
        [TestCase(@"D:\Backups\x:y", "not allowed")]
        [TestCase(@"\\server", "full path")]
        [TestCase(@" D:\Backups", "spaces")]
        public void Invalid_windows_folders(string folder, string reason)
        {
            Assert.That(BackupPathRules.ValidateFolder(folder, ServerHostPlatform.Windows), Does.Contain(reason));
        }

        [TestCase("/var/opt/mssql/backup", null)]
        [TestCase("/", null)]
        [TestCase(@"D:\Backups", "Linux")]
        [TestCase("/var/opt/../etc", "Relative")]
        [TestCase("/var/$(whoami)", "not allowed")]
        public void Linux_folders(string folder, string reason)
        {
            string result = BackupPathRules.ValidateFolder(folder, ServerHostPlatform.Linux);
            if (reason == null)
            {
                Assert.That(result, Is.Null);
            }
            else
            {
                Assert.That(result, Does.Contain(reason));
            }
        }

        [TestCase("Db_Full.bak", null)]
        [TestCase("Db_Log.trn", null)]
        [TestCase("Db.zip", ".bak")]
        [TestCase(@"sub\Db.bak", "not allowed")]
        [TestCase("Db'; DROP--.bak", "not allowed")]
        [TestCase(".bak", "dot")]
        [TestCase("", "Enter")]
        public void File_names(string name, string reason)
        {
            string result = BackupPathRules.ValidateFileName(name);
            if (reason == null)
            {
                Assert.That(result, Is.Null);
            }
            else
            {
                Assert.That(result, Does.Contain(reason));
            }
        }

        [Test]
        public void Combine_uses_the_server_separator()
        {
            Assert.That(BackupPathRules.Combine(@"D:\Backups\", "a.bak", ServerHostPlatform.Windows), Is.EqualTo(@"D:\Backups\a.bak"));
            Assert.That(BackupPathRules.Combine(@"D:\", "a.bak", ServerHostPlatform.Windows), Is.EqualTo(@"D:\a.bak"));
            Assert.That(BackupPathRules.Combine(@"\\fs\b", "a.bak", ServerHostPlatform.Windows), Is.EqualTo(@"\\fs\b\a.bak"));
            Assert.That(BackupPathRules.Combine("/var/opt/mssql/backup/", "a.bak", ServerHostPlatform.Linux), Is.EqualTo("/var/opt/mssql/backup/a.bak"));
            Assert.That(BackupPathRules.Combine("/", "a.bak", ServerHostPlatform.Linux), Is.EqualTo("/a.bak"));
        }

        [Test]
        public void File_names_follow_the_specification_example()
        {
            var time = new DateTime(2026, 11, 29, 13, 15, 0);
            Assert.That(BackupPathRules.BuildFileName("RecruitmentDB", BackupType.Full, BackupPurpose.PreExecution, time), Is.EqualTo("RecruitmentDB_20261129_131500_PreExecution.bak"));
            Assert.That(BackupPathRules.BuildFileName("RecruitmentDB", BackupType.Full, BackupPurpose.Manual, time), Is.EqualTo("RecruitmentDB_20261129_131500_Full.bak"));
            Assert.That(BackupPathRules.BuildFileName("RecruitmentDB", BackupType.Differential, BackupPurpose.Manual, time), Is.EqualTo("RecruitmentDB_20261129_131500_Diff.bak"));
            Assert.That(BackupPathRules.BuildFileName("RecruitmentDB", BackupType.Log, BackupPurpose.Manual, time), Is.EqualTo("RecruitmentDB_20261129_131500_Log.trn"));
            Assert.That(BackupPathRules.BuildFileName("Sales: 2026/Q4", BackupType.Full, BackupPurpose.Manual, time), Is.EqualTo("Sales__2026_Q4_20261129_131500_Full.bak"));
            Assert.That(BackupPathRules.ValidateFileName(BackupPathRules.BuildFileName("[weird];name", BackupType.Full, BackupPurpose.Manual, time)), Is.Null);
        }

        [Test]
        public void Error_advice()
        {
            var server = new BackupServerInfo { HostName = "SQL01", ServiceAccount = @"NT Service\MSSQLSERVER" };
            Func<int, string, string> hint = (number, message) => BackupErrorAdvisor.GetHint(new[] { new SqlServerMessage { Number = number, Message = message } }, server, @"D:\B");

            Assert.That(hint(3201, @"Cannot open backup device 'D:\B\x.bak'. Operating system error 5(Access is denied.)."), Does.Contain("NT Service\\MSSQLSERVER").And.Contain("write permission"));
            Assert.That(hint(3201, @"Cannot open backup device 'D:\B\x.bak'. Operating system error 3(The system cannot find the path specified.)."), Does.Contain("does not exist on SQL01"));
            Assert.That(hint(3202, "Write on 'x' failed: 112(There is not enough space on the disk.)"), Does.Contain("disk is full"));
            Assert.That(hint(4214, "BACKUP LOG cannot be performed because there is no current database backup."), Does.Contain("full backup first"));
            Assert.That(hint(4208, "The statement BACKUP LOG is not allowed while the recovery model is SIMPLE."), Does.Contain("SIMPLE"));
            Assert.That(hint(3035, "Cannot perform a differential backup"), Does.Contain("differential"));
            Assert.That(hint(262, "BACKUP DATABASE permission denied"), Does.Contain("permission"));
            Assert.That(hint(50000, "something else"), Is.Null);
        }
    }
}
