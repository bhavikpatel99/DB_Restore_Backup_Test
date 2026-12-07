using System;
using System.IO;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.QueryHistory;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class LocalQueryHistoryStoreTests
    {
        private string _folder;
        private LocalQueryHistoryStore _store;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dbtool-queryhistory-" + Guid.NewGuid().ToString("N"));
            _store = new LocalQueryHistoryStore(new AppSettings { DataRootFolder = _folder }, new FakeSecretProtector());
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static LocalQueryHistoryEntry Entry(int minute, string text = "SELECT 1")
        {
            return new LocalQueryHistoryEntry { ExecutedUtc = new DateTime(2026, 12, 7, 10, minute % 60, 0, DateTimeKind.Utc).AddHours(minute / 60), ServerName = "SQL01", DatabaseName = "Db", Text = text, Status = "Succeeded" };
        }

        [Test]
        public void Entries_are_kept_newest_first_and_encrypted_on_disk()
        {
            _store.Add(Entry(1, "SELECT 'first-query'"));
            _store.Add(Entry(2, "SELECT 'second-query'"));

            Assert.That(_store.Load().Select(e => e.Text), Is.EqualTo(new[] { "SELECT 'second-query'", "SELECT 'first-query'" }));
            string raw = File.ReadAllText(Path.Combine(_folder, LocalQueryHistoryStore.FileName));
            Assert.That(raw, Does.StartWith("dpapi:v1:"));
            Assert.That(raw, Does.Not.Contain("first-query"));
        }

        [Test]
        public void Only_the_newest_entries_and_a_bounded_text_are_kept()
        {
            for (int i = 0; i < LocalQueryHistoryStore.MaxEntries + 5; i++)
            {
                _store.Add(Entry(i));
            }

            _store.Add(Entry(LocalQueryHistoryStore.MaxEntries + 10, new string('x', LocalQueryHistoryEntry.MaxTextLength + 50)));

            var entries = _store.Load();
            Assert.That(entries.Count, Is.EqualTo(LocalQueryHistoryStore.MaxEntries));
            Assert.That(entries[0].Text.Length, Is.EqualTo(LocalQueryHistoryEntry.MaxTextLength));
        }

        [Test]
        public void An_unreadable_file_gives_an_empty_history_and_clear_removes_it()
        {
            Directory.CreateDirectory(_folder);
            string path = Path.Combine(_folder, LocalQueryHistoryStore.FileName);
            File.WriteAllText(path, "not protected");

            Assert.That(_store.Load(), Is.Empty);

            _store.Add(Entry(1));
            Assert.That(_store.Load().Count, Is.EqualTo(1));
            _store.Clear();
            Assert.That(File.Exists(path), Is.False);
            Assert.That(_store.Load(), Is.Empty);
        }
    }
}
