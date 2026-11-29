namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>
    /// Encrypts secrets (SQL passwords, Git access tokens) before they are persisted.
    /// Plain-text secrets must never be written to disk, the application database or logs.
    /// </summary>
    public interface ISecretProtector
    {
        /// <summary>Encrypts <paramref name="plainText"/>; returns a self-describing, versioned string.</summary>
        string Protect(string plainText);

        /// <summary>Decrypts a value created by <see cref="Protect"/>.</summary>
        /// <exception cref="System.Security.Cryptography.CryptographicException">The value is corrupt or was protected by another Windows user.</exception>
        string Unprotect(string protectedValue);

        /// <summary>True when the value has the format produced by <see cref="Protect"/>.</summary>
        bool IsProtected(string value);
    }
}
