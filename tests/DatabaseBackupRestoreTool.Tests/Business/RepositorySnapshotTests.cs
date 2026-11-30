using System;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RepositorySnapshotTests
    {
        private static GitTreeEntry Blob(string path, long size = 10)
        {
            return new GitTreeEntry { Path = path, Type = GitTreeEntryType.Blob, Size = size, Sha = "s" };
        }

        private static RepositorySnapshot Create(params GitTreeEntry[] entries)
        {
            return new RepositorySnapshot(new GitRepositoryInfo { FullName = "a/b" }, new GitBranchInfo { Name = "main", CommitSha = "x" },
                new GitCommitInfo { Sha = "x" }, entries, false, DateTime.UtcNow);
        }

        [Test]
        public void Counts_sql_files_per_folder_including_sub_folders()
        {
            RepositorySnapshot snapshot = Create(
                Blob("db/01.sql", 100), Blob("db/02.SQL", 50), Blob("db/seed/03.sql", 25), Blob("db/readme.md"), Blob("root.sql"),
                new GitTreeEntry { Path = "docs", Type = GitTreeEntryType.Tree });

            Assert.That(snapshot.GetFolder("").SqlFileCount, Is.EqualTo(4));
            Assert.That(snapshot.GetFolder("db").SqlFileCount, Is.EqualTo(3));
            Assert.That(snapshot.GetFolder("db").DirectSqlFileCount, Is.EqualTo(2));
            Assert.That(snapshot.GetFolder("db").SqlBytes, Is.EqualTo(175));
            Assert.That(snapshot.GetFolder("db/seed").SqlFileCount, Is.EqualTo(1));
            Assert.That(snapshot.GetFolder("docs").SqlFileCount, Is.EqualTo(0));
            Assert.That(snapshot.Folders.Select(f => f.Path), Is.EqualTo(new[] { "", "db", "db/seed", "docs" }));
        }

        [Test]
        public void Sql_files_are_ordered_and_scoped_to_the_folder_boundary()
        {
            RepositorySnapshot snapshot = Create(Blob("db/10_b.sql"), Blob("db/02_a.sql"), Blob("db2/x.sql"), Blob("db/sub/01.sql"));

            Assert.That(snapshot.GetSqlFiles("db").Select(f => f.Path), Is.EqualTo(new[] { "db/02_a.sql", "db/10_b.sql", "db/sub/01.sql" }));
            Assert.That(snapshot.GetSqlFiles("").Count, Is.EqualTo(4));
            Assert.That(snapshot.GetSqlFiles(null), Is.Empty);
        }

        [Test]
        public void Unsafe_paths_are_excluded_and_reported()
        {
            RepositorySnapshot snapshot = Create(Blob("db/ok.sql"), Blob("db/../../evil.sql"), Blob("CON/x.sql"), Blob("db/x?.sql"));

            Assert.That(snapshot.Entries.Select(e => e.Path), Is.EqualTo(new[] { "db/ok.sql" }));
            Assert.That(snapshot.UnsafePaths.Count, Is.EqualTo(3));
            Assert.That(snapshot.FolderExists("CON"), Is.False);
        }
    }
}
