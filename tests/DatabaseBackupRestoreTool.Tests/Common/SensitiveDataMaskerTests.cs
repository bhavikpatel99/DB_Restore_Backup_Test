using DatabaseBackupRestoreTool.Common.Logging;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class SensitiveDataMaskerTests
    {
        private readonly SensitiveDataMasker _masker = SensitiveDataMasker.Instance;

        [TestCase("Server=SQL01;Database=App;User ID=sa;Password=P@ss;w0rd", "Password=******")]
        [TestCase("Data Source=x;Pwd=secret123;Encrypt=True", "Pwd=******;Encrypt=True")]
        [TestCase("server=x;password='quoted;value';x=1", "password=******;x=1")]
        [TestCase("server=x;User Password=abc", "User Password=******")]
        public void Masks_connection_string_passwords(string input, string expectedFragment)
        {
            string masked = _masker.Mask(input);

            Assert.That(masked, Does.Contain(expectedFragment));
            Assert.That(masked, Does.Not.Contain("P@ss").And.Not.Contain("secret123").And.Not.Contain("quoted").And.Not.Contain("abc"));
        }

        [Test]
        public void Masks_github_tokens_anywhere_in_text()
        {
            string classic = "ghp_" + new string('a', 36);
            string fineGrained = "github_pat_" + new string('B', 30) + "_" + new string('c', 20);

            string masked = _masker.Mask("using " + classic + " and " + fineGrained + " now");

            Assert.That(masked, Is.EqualTo("using ****** and ****** now"));
        }

        [Test]
        public void Masks_authorization_headers()
        {
            Assert.That(_masker.Mask("Authorization: Bearer abc.def.ghi"), Is.EqualTo("Authorization: Bearer ******"));
            Assert.That(_masker.Mask("authorization: token 12345"), Is.EqualTo("authorization: token ******"));
        }

        [Test]
        public void Masks_json_secret_properties()
        {
            string masked = _masker.Mask("{\"user\":\"bob\",\"password\":\"hunter2\",\"access_token\":\"xyz\"}");

            Assert.That(masked, Is.EqualTo("{\"user\":\"bob\",\"password\":\"******\",\"access_token\":\"******\"}"));
        }

        [Test]
        public void Masks_key_value_tokens_and_url_credentials()
        {
            Assert.That(_masker.Mask("token=abc123&x=1"), Is.EqualTo("token=******&x=1"));
            Assert.That(_masker.Mask("api_key: k-999"), Is.EqualTo("api_key: ******"));
            Assert.That(_masker.Mask("https://user:s3cret@github.com/org/repo.git"), Is.EqualTo("https://******@github.com/org/repo.git"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Executed 01_CreateTables.sql in 120 ms (42 rows affected)")]
        public void Leaves_text_without_secrets_unchanged(string input)
        {
            Assert.That(_masker.Mask(input), Is.EqualTo(input));
        }
    }
}
