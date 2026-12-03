using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RestorePathRulesTests
    {
        [TestCase("RecruitmentDB_Test", true)]
        [TestCase("Sales DB 2026", true)]
        [TestCase("", false)]
        [TestCase(" Padded", false)]
        [TestCase("Bad]Name", false)]
        [TestCase("Quote'Name", false)]
        [TestCase("MASTER", false)]
        [TestCase("tempdb", false)]
        [TestCase("distribution", false)]
        public void Database_names(string name, bool valid)
        {
            Assert.That(RestorePathRules.ValidateDatabaseName(name) == null, Is.EqualTo(valid), RestorePathRules.ValidateDatabaseName(name));
        }

        [Test]
        public void A_very_long_database_name_is_refused()
        {
            Assert.That(RestorePathRules.ValidateDatabaseName(new string('a', 129)), Does.Contain("too long"));
        }

        [TestCase(@"D:\Backups\RecruitmentDB.bak", ServerHostPlatform.Windows, true)]
        [TestCase(@"D:\RecruitmentDB.bak", ServerHostPlatform.Windows, true)]
        [TestCase(@"\\fileserver\backups\RecruitmentDB.bak", ServerHostPlatform.Windows, true)]
        [TestCase(@"RecruitmentDB.bak", ServerHostPlatform.Windows, false)]
        [TestCase(@"D:\Backups\", ServerHostPlatform.Windows, false)]
        [TestCase(@"D:\Backups\..\x.bak", ServerHostPlatform.Windows, false)]
        [TestCase(@"D:\Backups\a?b.bak", ServerHostPlatform.Windows, false)]
        [TestCase("/var/opt/mssql/backup/RecruitmentDB.bak", ServerHostPlatform.Linux, true)]
        [TestCase(@"D:\Backups\RecruitmentDB.bak", ServerHostPlatform.Linux, false)]
        [TestCase("/x.bak", ServerHostPlatform.Linux, false)]
        public void File_paths(string path, ServerHostPlatform platform, bool valid)
        {
            string error = RestorePathRules.ValidateFilePath(path, platform, "backup file path");
            Assert.That(error == null, Is.EqualTo(valid), error);
        }

        [Test]
        public void Proposed_file_names_follow_the_destination()
        {
            var data = new BackupFileEntry { LogicalName = "Sales", FileType = "D", PhysicalName = @"E:\Data\Sales.mdf" };
            var data2 = new BackupFileEntry { LogicalName = "Sales Archive", FileType = "D", PhysicalName = @"E:\Data\Sales2.ndf" };
            var log = new BackupFileEntry { LogicalName = "Sales_log", FileType = "L", PhysicalName = "/var/opt/mssql/data/Sales_log.ldf" };
            var stream = new BackupFileEntry { LogicalName = "Docs", FileType = "S", PhysicalName = @"E:\Data\Docs" };

            Assert.That(RestorePathRules.ProposeFilePath(@"D:\SQLData", "Sales_Test", data, true, ServerHostPlatform.Windows), Is.EqualTo(@"D:\SQLData\Sales_Test.mdf"));
            Assert.That(RestorePathRules.ProposeFilePath(@"D:\SQLData\", "Sales_Test", data2, false, ServerHostPlatform.Windows), Is.EqualTo(@"D:\SQLData\Sales_Test_Sales_Archive.ndf"));
            Assert.That(RestorePathRules.ProposeFilePath("/var/opt/mssql/data", "Sales_Test", log, true, ServerHostPlatform.Linux), Is.EqualTo("/var/opt/mssql/data/Sales_Test_log.ldf"));
            Assert.That(RestorePathRules.ProposeFilePath(@"D:\SQLData", "Sales_Test", stream, false, ServerHostPlatform.Windows), Is.EqualTo(@"D:\SQLData\Sales_Test_Docs"));
        }

        [Test]
        public void Test_names_are_unique()
        {
            Assert.That(RestorePathRules.SuggestTestName("RecruitmentDB", new[] { "master" }), Is.EqualTo("RecruitmentDB_Test"));
            Assert.That(RestorePathRules.SuggestTestName("RecruitmentDB", new[] { "recruitmentdb_test" }), Is.EqualTo("RecruitmentDB_Test2"));
            Assert.That(RestorePathRules.SuggestTestName("RecruitmentDB_Test", new[] { "RecruitmentDB_Test", "RecruitmentDB_Test2" }), Is.EqualTo("RecruitmentDB_Test3"));
            Assert.That(RestorePathRules.SuggestTestName(null, null), Is.EqualTo("Restored_Test"));
        }

        [TestCase("16.0.4135.4", 16)]
        [TestCase("9.00.5000", 9)]
        [TestCase("", null)]
        [TestCase("abc", null)]
        public void Major_versions(string version, int? major)
        {
            Assert.That(RestorePathRules.MajorVersion(version), Is.EqualTo(major));
        }

        [Test]
        public void Version_names()
        {
            Assert.That(RestorePathRules.VersionName(16), Is.EqualTo("SQL Server 2022"));
            Assert.That(RestorePathRules.VersionName(99), Is.EqualTo("SQL Server version 99"));
        }

        [Test]
        public void Folders_of_paths()
        {
            Assert.That(RestorePathRules.FolderOf(@"D:\Data\x.mdf", ServerHostPlatform.Windows), Is.EqualTo(@"D:\Data"));
            Assert.That(RestorePathRules.FolderOf(@"D:\x.mdf", ServerHostPlatform.Windows), Is.EqualTo(@"D:\"));
            Assert.That(RestorePathRules.FolderOf("/var/opt/x.mdf", ServerHostPlatform.Linux), Is.EqualTo("/var/opt"));
            Assert.That(RestorePathRules.FolderOf("x.mdf", ServerHostPlatform.Linux), Is.Null);
        }

        [Test]
        public void Error_advice_for_common_restore_errors()
        {
            var server = new BackupServerInfo { HostName = "SQL01", ServiceAccount = @"NT Service\MSSQLSERVER" };
            Assert.That(Hint(3101, server), Does.Contain("Disconnect other users"));
            Assert.That(Hint(3159, server), Does.Contain("tail of the log"));
            Assert.That(Hint(1834, server), Does.Contain("in use by another database"));
            Assert.That(Hint(3169, server), Does.Contain("newer SQL Server version"));
            Assert.That(Hint(4305, server), Does.Contain("in order"));
            Assert.That(Hint(3201, server, "Operating system error 5(Access is denied.)"), Does.Contain("cannot read the backup file").And.Contain(@"NT Service\MSSQLSERVER"));
            Assert.That(Hint(262, server), Does.Contain("dbcreator"));
            Assert.That(Hint(50000, server), Is.Null);
        }

        private static string Hint(int number, BackupServerInfo server, string message = "x")
        {
            return RestoreErrorAdvisor.GetHint(new[] { new SqlServerMessage { Number = number, Severity = 16, Message = message } }, server, "SalesDb");
        }
    }
}
