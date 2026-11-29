using System.Security.Cryptography;
using DatabaseBackupRestoreTool.Common.Security;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    /// <summary>DPAPI is a Windows API: these tests run on Windows only.</summary>
    [TestFixture]
    [Platform(Include = "Win")]
    public class DpapiSecretProtectorTests
    {
        private readonly DpapiSecretProtector _protector = new DpapiSecretProtector();

        [Test]
        public void Protect_then_Unprotect_round_trips_and_hides_the_plain_text()
        {
            const string secret = "P@ssw0rd! ünïcødé";

            string protectedValue = _protector.Protect(secret);

            Assert.That(protectedValue, Does.StartWith(DpapiSecretProtector.Prefix));
            Assert.That(protectedValue, Does.Not.Contain(secret));
            Assert.That(_protector.IsProtected(protectedValue), Is.True);
            Assert.That(_protector.Unprotect(protectedValue), Is.EqualTo(secret));
        }

        [Test]
        public void Unprotect_rejects_values_that_were_not_protected()
        {
            Assert.Throws<CryptographicException>(() => _protector.Unprotect("plain-text"));
            Assert.Throws<CryptographicException>(() => _protector.Unprotect(DpapiSecretProtector.Prefix + "not-base64!"));
        }
    }
}
