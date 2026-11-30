using DatabaseBackupRestoreTool.Business.Services;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class TextDiffTests
    {
        [Test]
        public void Produces_a_unified_diff_with_context()
        {
            string[] before = TextDiff.SplitLines("a\nb\nc\nd\ne\nf\ng\nh");
            string[] after = TextDiff.SplitLines("a\nb\nc\nD\ne\nf\ng\nh\ni");

            TextDiff.Result result = TextDiff.Unified(before, after, "repo", "local", 1);

            Assert.That(result.Added, Is.EqualTo(2));
            Assert.That(result.Removed, Is.EqualTo(1));
            Assert.That(result.Unified, Does.StartWith("--- repo"));
            Assert.That(result.Unified, Does.Contain("@@ -3,3 +3,3 @@"));
            Assert.That(result.Unified, Does.Contain("-d"));
            Assert.That(result.Unified, Does.Contain("+D"));
            Assert.That(result.Unified, Does.Contain("+i"));
        }

        [Test]
        public void Identical_input_has_no_hunks()
        {
            string[] lines = TextDiff.SplitLines("x\r\ny");

            TextDiff.Result result = TextDiff.Unified(lines, TextDiff.SplitLines("x\ny"), "a", "b");

            Assert.That(result.Added + result.Removed, Is.Zero);
            Assert.That(result.Unified, Does.Not.Contain("@@"));
        }

        [Test]
        public void Very_large_inputs_are_refused()
        {
            var big = new string[3000];
            for (int i = 0; i < big.Length; i++)
            {
                big[i] = "line " + i;
            }

            Assert.That(TextDiff.Unified(big, big, "a", "b").TooLarge, Is.True);
        }
    }
}
