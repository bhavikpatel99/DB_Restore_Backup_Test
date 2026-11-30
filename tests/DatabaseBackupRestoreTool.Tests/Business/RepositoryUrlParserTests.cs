using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RepositoryUrlParserTests
    {
        [TestCase("contoso/db-scripts")]
        [TestCase("https://github.com/contoso/db-scripts")]
        [TestCase("https://github.com/contoso/db-scripts.git")]
        [TestCase("https://github.com/contoso/db-scripts/tree/main/database")]
        [TestCase("  https://www.github.com/contoso/db-scripts/  ")]
        [TestCase("git@github.com:contoso/db-scripts.git")]
        [TestCase("ssh://git@github.com/contoso/db-scripts.git")]
        public void Parses_github_com_forms(string input)
        {
            ParsedRepositoryLocation location;

            Assert.That(RepositoryUrlParser.TryParse(input, out location), Is.True);
            Assert.That(location.Owner, Is.EqualTo("contoso"));
            Assert.That(location.Name, Is.EqualTo("db-scripts"));
            Assert.That(location.ApiBaseUrl, Is.EqualTo("https://api.github.com"));
            Assert.That(location.ContainedCredentials, Is.False);
        }

        [Test]
        public void Enterprise_hosts_get_the_api_v3_address()
        {
            ParsedRepositoryLocation location;

            Assert.That(RepositoryUrlParser.TryParse("https://git.contoso.com/dba/scripts", out location), Is.True);
            Assert.That(location.ApiBaseUrl, Is.EqualTo("https://git.contoso.com/api/v3"));
        }

        [Test]
        public void Credentials_in_the_url_are_detected()
        {
            ParsedRepositoryLocation location;

            Assert.That(RepositoryUrlParser.TryParse("https://user:ghp_secret@github.com/contoso/db-scripts.git", out location), Is.True);
            Assert.That(location.ContainedCredentials, Is.True);
        }

        [TestCase("")]
        [TestCase("contoso")]
        [TestCase("ftp://github.com/contoso/db")]
        [TestCase("https://github.com/../etc")]
        [TestCase("con toso/repo")]
        public void Rejects_unrecognised_input(string input)
        {
            ParsedRepositoryLocation location;

            Assert.That(RepositoryUrlParser.TryParse(input, out location), Is.False);
        }
    }
}
