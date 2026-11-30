using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// Computes Git blob object IDs: SHA-1 over "blob {length}\0" followed by the file bytes. Comparing this
    /// value with the blob SHA in the repository tree tells exactly whether a local file equals the repository
    /// version, and verifies the integrity of downloaded content.
    /// </summary>
    public static class GitBlobHasher
    {
        public static string ComputeBlobSha(byte[] content)
        {
            Guard.NotNull(content, nameof(content));
            byte[] header = Encoding.ASCII.GetBytes("blob " + content.Length.ToString(CultureInfo.InvariantCulture) + "\0");
            using (SHA1 sha1 = SHA1.Create())
            {
                sha1.TransformBlock(header, 0, header.Length, null, 0);
                sha1.TransformFinalBlock(content, 0, content.Length);
                return ToHex(sha1.Hash);
            }
        }

        /// <summary>SHA-256 of the content (lower-case hex), recorded with executions from Phase 5.</summary>
        public static string ComputeSha256(byte[] content)
        {
            Guard.NotNull(content, nameof(content));
            using (SHA256 sha256 = SHA256.Create())
            {
                return ToHex(sha256.ComputeHash(content));
            }
        }

        private static string ToHex(byte[] hash)
        {
            var text = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
            {
                text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }
    }
}
