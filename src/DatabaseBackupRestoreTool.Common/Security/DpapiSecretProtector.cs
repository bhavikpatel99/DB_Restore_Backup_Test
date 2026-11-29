using System;
using System.Security.Cryptography;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>
    /// Windows DPAPI implementation of <see cref="ISecretProtector"/> using
    /// <see cref="DataProtectionScope.CurrentUser"/>: only the same Windows user on the same machine
    /// (or a roaming profile of that user) can decrypt the value. An application-specific entropy
    /// value prevents other DPAPI consumers from accidentally decrypting it.
    /// Format: "dpapi:v1:" + Base64(ciphertext).
    /// </summary>
    public sealed class DpapiSecretProtector : ISecretProtector
    {
        public const string Prefix = "dpapi:v1:";

        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("DatabaseBackupRestoreTool/secret-store/v1");

        public string Protect(string plainText)
        {
            Guard.NotNull(plainText, nameof(plainText));
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            try
            {
                byte[] cipher = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
                return Prefix + Convert.ToBase64String(cipher);
            }
            finally
            {
                Array.Clear(plainBytes, 0, plainBytes.Length);
            }
        }

        public string Unprotect(string protectedValue)
        {
            if (!IsProtected(protectedValue))
            {
                throw new CryptographicException("The value is not in the expected protected format.");
            }

            byte[] cipher;
            try
            {
                cipher = Convert.FromBase64String(protectedValue.Substring(Prefix.Length));
            }
            catch (FormatException ex)
            {
                throw new CryptographicException("The protected value is corrupt.", ex);
            }

            byte[] plainBytes = ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.CurrentUser);
            try
            {
                return Encoding.UTF8.GetString(plainBytes);
            }
            finally
            {
                Array.Clear(plainBytes, 0, plainBytes.Length);
            }
        }

        public bool IsProtected(string value)
        {
            return !string.IsNullOrEmpty(value)
                && value.StartsWith(Prefix, StringComparison.Ordinal)
                && value.Length > Prefix.Length;
        }
    }
}
