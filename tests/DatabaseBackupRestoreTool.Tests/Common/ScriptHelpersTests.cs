using System;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class ScriptHelpersTests
    {
        [Test]
        public void Git_blob_sha_matches_git_hash_object()
        {
            // Reference values from `git hash-object`.
            Assert.That(GitBlobHasher.ComputeBlobSha(new byte[0]), Is.EqualTo("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391"));
            Assert.That(GitBlobHasher.ComputeBlobSha(Encoding.ASCII.GetBytes("hello\n")), Is.EqualTo("ce013625030ba8dba906f756967f9e9ca394464a"));
            Assert.That(GitBlobHasher.ComputeSha256(Encoding.ASCII.GetBytes("abc")), Is.EqualTo("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"));
        }

        [Test]
        public void Natural_order_compares_numbers_by_value()
        {
            var names = new[] { "10_Seed.sql", "2_Tables.sql", "1_Schema.sql", "a/02.sql", "A/01.sql", "02b.sql", "02a.sql", "001_Init.sql" };

            string[] sorted = names.OrderBy(n => n, NaturalStringComparer.Instance).ToArray();

            Assert.That(sorted, Is.EqualTo(new[] { "001_Init.sql", "1_Schema.sql", "02a.sql", "02b.sql", "2_Tables.sql", "10_Seed.sql", "A/01.sql", "a/02.sql" }));
        }

        [Test]
        public void Natural_order_is_deterministic_for_case_only_differences()
        {
            Assert.That(NaturalStringComparer.Instance.Compare("Script.sql", "script.sql"), Is.Not.Zero);
            Assert.That(NaturalStringComparer.Instance.Compare("x", "x"), Is.Zero);
        }

        [Test]
        public void Decoder_detects_byte_order_marks_and_falls_back_to_windows_1252()
        {
            Assert.That(TextFileDecoder.Decode(new byte[] { 0xEF, 0xBB, 0xBF, 0x41 }).EncodingName, Is.EqualTo("UTF-8 (BOM)"));
            DecodedText utf16 = TextFileDecoder.Decode(new byte[] { 0xFF, 0xFE, 0x41, 0x00, 0x42, 0x00 });
            Assert.That(utf16.Text, Is.EqualTo("AB"));
            Assert.That(utf16.EncodingName, Is.EqualTo("UTF-16 LE (BOM)"));
            Assert.That(TextFileDecoder.Decode(Encoding.UTF8.GetBytes("Café")).EncodingName, Is.EqualTo("UTF-8"));
            DecodedText ansi = TextFileDecoder.Decode(new byte[] { 0x43, 0x61, 0x66, 0xE9 });
            Assert.That(ansi.Text, Is.EqualTo("Café"));
            Assert.That(ansi.EncodingName, Is.EqualTo("Windows-1252"));
        }
    }
}
