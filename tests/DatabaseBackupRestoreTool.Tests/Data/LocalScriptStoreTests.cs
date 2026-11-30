using System;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class LocalScriptStoreTests
    {
        private string _root;
        private readonly LocalScriptStore _store = new LocalScriptStore();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "dbrt-store-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string folder in Directory.GetDirectories(Path.GetTempPath(), Path.GetFileName(_root) + "*"))
            {
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Writes_files_atomically_into_sub_folders_and_lists_them()
        {
            _store.WriteFileAtomic(_root, "tables/01_Create.sql", Encoding.UTF8.GetBytes("CREATE TABLE t (id int);"));
            _store.WriteFileAtomic(_root, "02_Seed.SQL", Encoding.UTF8.GetBytes("INSERT"));
            File.WriteAllText(Path.Combine(_root, "notes.txt"), "ignored");

            var files = _store.ListSqlFiles(_root).OrderBy(f => f.RelativePath).ToList();

            Assert.That(files.Select(f => f.RelativePath), Is.EqualTo(new[] { "02_Seed.SQL", "tables/01_Create.sql" }));
            Assert.That(Encoding.UTF8.GetString(_store.ReadFile(_root, "tables/01_Create.sql", 1000)), Is.EqualTo("CREATE TABLE t (id int);"));
            Assert.That(Directory.GetFiles(_root, "*dbtool-tmp*", SearchOption.AllDirectories), Is.Empty, "no temporary files are left behind");
        }

        [Test]
        public void Overwrites_existing_files_but_not_read_only_ones()
        {
            _store.WriteFileAtomic(_root, "a.sql", Encoding.UTF8.GetBytes("v1"));
            _store.WriteFileAtomic(_root, "a.sql", Encoding.UTF8.GetBytes("v2"));
            Assert.That(File.ReadAllText(Path.Combine(_root, "a.sql")), Is.EqualTo("v2"));

            File.SetAttributes(Path.Combine(_root, "a.sql"), FileAttributes.ReadOnly);
            Assert.Throws<UnauthorizedAccessException>(() => _store.WriteFileAtomic(_root, "a.sql", Encoding.UTF8.GetBytes("v3")));
            Assert.That(File.ReadAllText(Path.Combine(_root, "a.sql")), Is.EqualTo("v2"));
        }

        [TestCase("../escape.sql")]
        [TestCase("sub/../../escape.sql")]
        [TestCase("C:/escape.sql")]
        [TestCase("/abs.sql")]
        public void Rejects_paths_outside_the_root(string path)
        {
            Assert.Throws<InvalidOperationException>(() => _store.WriteFileAtomic(_root, path, new byte[] { 1 }));
            Assert.Throws<InvalidOperationException>(() => _store.DeleteFile(_root, path));
        }

        [Test]
        public void Manifest_round_trips_and_ignores_unsafe_entries()
        {
            var manifest = new ScriptManifest
            {
                RepositoryFullName = "contoso/db",
                BranchName = "main",
                ScriptFolderPath = "sql",
                CommitSha = "abc",
                DownloadedUtc = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc)
            };
            manifest.Files.Add(new ScriptManifestFile { RelativePath = "01.sql", BlobSha = "b1", Size = 3 });
            manifest.Files.Add(new ScriptManifestFile { RelativePath = "../evil.sql", BlobSha = "b2" });

            _store.WriteManifest(_root, manifest);
            string problem;
            ScriptManifest read = _store.ReadManifest(_root, out problem);

            Assert.That(problem, Is.Null);
            Assert.That(read.RepositoryFullName, Is.EqualTo("contoso/db"));
            Assert.That(read.DownloadedUtc, Is.EqualTo(manifest.DownloadedUtc));
            Assert.That(read.Files.Select(f => f.RelativePath), Is.EqualTo(new[] { "01.sql" }));
        }

        [Test]
        public void Corrupt_or_missing_manifest_is_reported_not_thrown()
        {
            string problem;
            Assert.That(_store.ReadManifest(_root, out problem), Is.Null);
            Assert.That(problem, Is.Null);

            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, LocalScriptStore.ManifestFileName), "{ not json");
            Assert.That(_store.ReadManifest(_root, out problem), Is.Null);
            Assert.That(problem, Does.Contain("could not be read"));
        }

        [Test]
        public void Archive_renames_the_folder_without_deleting_anything()
        {
            _store.WriteFileAtomic(_root, "keep.sql", Encoding.UTF8.GetBytes("x"));

            string archive = _store.ArchiveFolder(_root);

            Assert.That(Directory.Exists(_root), Is.False);
            Assert.That(File.Exists(Path.Combine(archive, "keep.sql")), Is.True);
            Assert.That(archive, Does.StartWith(_root + ".archived-"));
        }

        [Test]
        public void Delete_removes_a_file_inside_the_root()
        {
            _store.WriteFileAtomic(_root, "x/y.sql", Encoding.UTF8.GetBytes("x"));

            _store.DeleteFile(_root, "x/y.sql");

            Assert.That(_store.ListSqlFiles(_root), Is.Empty);
        }
    }
}
