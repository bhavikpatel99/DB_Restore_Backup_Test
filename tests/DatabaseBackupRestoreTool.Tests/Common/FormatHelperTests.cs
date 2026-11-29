using System;
using System.Globalization;
using System.Threading;
using DatabaseBackupRestoreTool.Common.Helpers;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class FormatHelperTests
    {
        private CultureInfo _originalCulture;

        [SetUp]
        public void SetUp()
        {
            _originalCulture = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        }

        [TearDown]
        public void TearDown()
        {
            Thread.CurrentThread.CurrentCulture = _originalCulture;
        }

        [TestCase(0L, "0 B")]
        [TestCase(1023L, "1023 B")]
        [TestCase(1536L, "1.5 KB")]
        [TestCase(5L * 1024 * 1024 * 1024, "5 GB")]
        public void FormatBytes(long bytes, string expected)
        {
            Assert.That(FormatHelper.FormatBytes(bytes), Is.EqualTo(expected));
        }

        [Test]
        public void FormatDuration_picks_a_readable_unit()
        {
            Assert.That(FormatHelper.FormatDuration(TimeSpan.FromMilliseconds(250)), Is.EqualTo("250 ms"));
            Assert.That(FormatHelper.FormatDuration(TimeSpan.FromSeconds(12.34)), Is.EqualTo("12.3 s"));
            Assert.That(FormatHelper.FormatDuration(TimeSpan.FromSeconds(125)), Is.EqualTo("2m 05s"));
            Assert.That(FormatHelper.FormatDuration(new TimeSpan(1, 2, 3)), Is.EqualTo("1h 02m 03s"));
        }

        [Test]
        public void ShortSha_returns_seven_characters()
        {
            Assert.That(FormatHelper.ShortSha("0123456789abcdef"), Is.EqualTo("0123456"));
            Assert.That(FormatHelper.ShortSha(null), Is.EqualTo("-"));
        }
    }
}
