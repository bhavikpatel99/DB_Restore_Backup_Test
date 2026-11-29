using System;
using System.IO;
using DatabaseBackupRestoreTool.Common.Helpers;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class PathHelperTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "dbrt-tests", Guid.NewGuid().ToString("N"));
        }

        [Test]
        public void CombineWithinRoot_accepts_nested_relative_paths_with_forward_slashes()
        {
            string result = PathHelper.CombineWithinRoot(_root, "database/scripts/01_CreateTables.sql");

            Assert.That(result, Is.EqualTo(Path.Combine(_root, "database", "scripts", "01_CreateTables.sql")));
        }

        [TestCase("../outside.sql")]
        [TestCase("scripts/../../outside.sql")]
        [TestCase("..")]
        [TestCase(".")]
        public void CombineWithinRoot_rejects_traversal(string relative)
        {
            Assert.Throws<InvalidOperationException>(() => PathHelper.CombineWithinRoot(_root, relative));
        }

        [Test]
        public void CombineWithinRoot_rejects_absolute_paths()
        {
            string absolute = Path.Combine(Path.GetTempPath(), "evil.sql");

            Assert.Throws<InvalidOperationException>(() => PathHelper.CombineWithinRoot(_root, absolute));
            Assert.Throws<InvalidOperationException>(() => PathHelper.CombineWithinRoot(_root, "C:evil.sql"));
        }

        [Test]
        public void IsPathWithinRoot_does_not_match_sibling_folders_with_common_prefix()
        {
            Assert.That(PathHelper.IsPathWithinRoot(_root, _root + "-other" + Path.DirectorySeparatorChar + "a.sql"), Is.False);
            Assert.That(PathHelper.IsPathWithinRoot(_root, Path.Combine(_root, "a.sql")), Is.True);
            Assert.That(PathHelper.IsPathWithinRoot(_root, _root), Is.True);
        }

        [TestCase("feature/new-tables", "feature_new-tables")]
        [TestCase("  release:1.0  ", "release_1.0")]
        [TestCase("CON", "_CON")]
        [TestCase("...", "unnamed")]
        [TestCase(null, "unnamed")]
        public void SanitizeFileName_produces_safe_names(string input, string expected)
        {
            Assert.That(PathHelper.SanitizeFileName(input), Is.EqualTo(expected));
        }
    }
}
