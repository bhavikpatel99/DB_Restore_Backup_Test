using DatabaseBackupRestoreTool.Common.Helpers;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class GitNameRulesTests
    {
        [TestCase("contoso", true)]
        [TestCase("my-org-1", true)]
        [TestCase("-bad", false)]
        [TestCase("bad-", false)]
        [TestCase("double--hyphen", false)]
        [TestCase("with space", false)]
        [TestCase("abcdefghijabcdefghijabcdefghijabcdefghij", false)]
        public void Owner_rules(string owner, bool valid)
        {
            Assert.That(GitNameRules.IsValidOwner(owner), Is.EqualTo(valid));
        }

        [TestCase("db-scripts", true)]
        [TestCase("Db.Scripts_2", true)]
        [TestCase("..", false)]
        [TestCase("a/b", false)]
        [TestCase("", false)]
        public void Repository_rules(string name, bool valid)
        {
            Assert.That(GitNameRules.IsValidRepositoryName(name), Is.EqualTo(valid));
        }

        [TestCase("main", true)]
        [TestCase("feature/new-tables", true)]
        [TestCase("release/2026.11", true)]
        [TestCase("bad..name", false)]
        [TestCase("has space", false)]
        [TestCase("/leading", false)]
        [TestCase("trailing.lock", false)]
        [TestCase("x@{y", false)]
        [TestCase("colon:name", false)]
        public void Branch_rules(string branch, bool valid)
        {
            Assert.That(GitNameRules.IsValidBranchName(branch), Is.EqualTo(valid));
        }

        [TestCase("database/scripts/01_Create.sql", true)]
        [TestCase("scripts", true)]
        [TestCase("../outside.sql", false)]
        [TestCase("scripts/../../x.sql", false)]
        [TestCase("/absolute.sql", false)]
        [TestCase("C:/x.sql", false)]
        [TestCase("scripts\\x.sql", false)]
        [TestCase("scripts//x.sql", false)]
        [TestCase("CON/x.sql", false)]
        [TestCase("scripts/aux.sql", false)]
        [TestCase("scripts/trailing.", false)]
        [TestCase("scripts/x?.sql", false)]
        public void Safe_relative_paths(string path, bool safe)
        {
            Assert.That(GitNameRules.IsSafeRelativePath(path), Is.EqualTo(safe));
        }

        [TestCase("\\database\\scripts\\", "database/scripts")]
        [TestCase("./scripts", "scripts")]
        [TestCase("/", "")]
        [TestCase("", "")]
        [TestCase(null, null)]
        public void Folder_normalisation(string input, string expected)
        {
            Assert.That(GitNameRules.NormalizeFolder(input), Is.EqualTo(expected));
        }
    }
}
