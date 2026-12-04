using System;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Logging;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class ErrorReportTests
    {
        [Test]
        public void Error_id_has_the_documented_format_and_differs_between_errors()
        {
            ErrorReport first = ErrorReport.Create("Saving", new InvalidOperationException("boom"), SensitiveDataMasker.Instance, "1.0.0", false);
            ErrorReport second = ErrorReport.Create("Saving", new InvalidOperationException("boom"), SensitiveDataMasker.Instance, "1.0.0", false);

            Assert.That(first.ErrorId, Does.Match(@"^E-\d{8}-\d{6}-[0-9A-F]{4}$"));
            Assert.That(first.Details, Does.Contain("Error ID:     " + first.ErrorId));
            Assert.That(first.Details, Does.Contain("Version:      1.0.0"));
            var ids = new System.Collections.Generic.HashSet<string> { first.ErrorId, second.ErrorId };
            for (int i = 0; i < 20; i++)
            {
                ids.Add(ErrorReport.NewErrorId(DateTime.Now));
            }

            Assert.That(ids.Count, Is.GreaterThan(15), "the random part makes errors in the same second distinguishable");
        }

        [Test]
        public void Secrets_never_reach_the_message_or_the_copied_details()
        {
            var exception = new InvalidOperationException("Login failed: Server=SQL01;User ID=sa;Password=Sup3rSecret!;\\r\\nmore");
            ErrorReport report;
            try
            {
                throw new AggregateException(new Exception("token ghp_abcdefghijklmnopqrstuvwxyz0123456789", exception));
            }
            catch (AggregateException ex)
            {
                report = ErrorReport.Create(null, ex, SensitiveDataMasker.Instance, "1.0.0", true);
            }

            Assert.That(report.Message, Does.Not.Contain("ghp_abcdefghijklmnopqrstuvwxyz0123456789"));
            Assert.That(report.Details, Does.Not.Contain("Sup3rSecret!"));
            Assert.That(report.Details, Does.Not.Contain("ghp_abcdefghijklmnopqrstuvwxyz0123456789"));
            Assert.That(report.Details, Does.Contain("InvalidOperationException"), "the stack and inner exceptions are kept");
            Assert.That(report.Title, Is.EqualTo("Unexpected error"));
            Assert.That(report.IsFatal, Is.True);
            Assert.That(report.ExceptionType, Is.EqualTo(typeof(Exception).FullName), "aggregate exceptions are unwrapped");
        }

        [Test]
        public void Message_is_the_first_line_and_is_limited()
        {
            ErrorReport report = ErrorReport.Create("t", new Exception(new string('x', 900) + "\r\nsecond line"), SensitiveDataMasker.Instance, null, false);

            Assert.That(report.Message, Does.Not.Contain("second line"));
            Assert.That(report.Message.Length, Is.LessThanOrEqualTo(503));
            Assert.That(report.Details, Does.Contain("Version:      unknown"));
            Assert.That(Regex.IsMatch(report.Details, "Severity: +Recovered"), Is.True);
        }
    }
}
