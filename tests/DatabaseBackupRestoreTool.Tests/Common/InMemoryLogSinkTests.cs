using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Logging;
using NUnit.Framework;
using Serilog;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class InMemoryLogSinkTests
    {
        [Test]
        public void Keeps_only_the_most_recent_entries_and_masks_secrets_via_the_app_logger()
        {
            var sink = new InMemoryLogSink(capacity: 3);
            var received = new List<LogEntry>();
            sink.EntryAdded += (s, e) => received.Add(e);
            using (var serilog = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(sink).CreateLogger())
            {
                IAppLogger logger = new SerilogAppLogger(serilog, SensitiveDataMasker.Instance).ForContext<InMemoryLogSinkTests>();
                for (int i = 1; i <= 4; i++)
                {
                    logger.Information("Entry {Number}", i);
                }

                logger.Warning("Connecting with {ConnectionString}", "Server=x;Password=hunter2");
            }

            IReadOnlyList<LogEntry> entries = sink.GetEntries();
            Assert.That(entries.Select(e => e.Message), Is.EqualTo(new[] { "Entry 3", "Entry 4", "Connecting with Server=x;Password=******" }));
            Assert.That(entries.Last().Level, Is.EqualTo("Warning"));
            Assert.That(entries.Last().Source, Is.EqualTo("InMemoryLogSinkTests"));
            Assert.That(received, Has.Count.EqualTo(5));
        }

        [Test]
        public void Exceptions_are_masked_before_reaching_the_sink()
        {
            var sink = new InMemoryLogSink();
            using (var serilog = new LoggerConfiguration().WriteTo.Sink(sink).CreateLogger())
            {
                new SerilogAppLogger(serilog, SensitiveDataMasker.Instance)
                    .Error(new System.InvalidOperationException("Login failed; Password=topsecret"), "Failure");
            }

            Assert.That(sink.GetEntries().Single().Exception, Does.Not.Contain("topsecret"));
        }
    }
}
