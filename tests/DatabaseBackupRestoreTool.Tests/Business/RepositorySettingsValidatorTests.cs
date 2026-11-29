using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RepositorySettingsValidatorTests
    {
        private readonly RepositorySettingsValidator _validator = new RepositorySettingsValidator();

        private static RepositorySettings Full()
        {
            return new RepositorySettings
            {
                ProfileName = "Scripts",
                ApiBaseUrl = "https://api.github.com",
                RepositoryOwner = "contoso",
                RepositoryName = "db-scripts",
                BranchName = "main",
                ScriptFolderPath = "database/scripts"
            };
        }

        [Test]
        public void Complete_settings_can_be_saved()
        {
            Assert.That(_validator.Validate(Full(), RepositoryOperation.Save, "ghp_x", false).IsValid, Is.True);
        }

        [Test]
        public void Repository_root_is_a_valid_folder_but_none_is_not()
        {
            RepositorySettings s = Full();
            s.ScriptFolderPath = "";
            Assert.That(_validator.Validate(s, RepositoryOperation.Save, null, false).IsValid, Is.True);

            s.ScriptFolderPath = null;
            Assert.That(_validator.Validate(s, RepositoryOperation.Save, null, false).FieldErrors.Keys, Does.Contain(RepositoryFields.ScriptFolder));
        }

        [TestCase("http://api.github.com")]
        [TestCase("https://github.com")]
        [TestCase("https://user:pw@api.github.com")]
        [TestCase("not a url")]
        public void Unsafe_or_wrong_api_urls_are_errors(string url)
        {
            RepositorySettings s = Full();
            s.ApiBaseUrl = url;

            Assert.That(_validator.Validate(s, RepositoryOperation.Test, "ghp_x", false).FieldErrors.Keys, Does.Contain(RepositoryFields.ApiBaseUrl));
        }

        [Test]
        public void Test_needs_a_repository_or_a_token()
        {
            var empty = new RepositorySettings();

            Assert.That(_validator.Validate(empty, RepositoryOperation.Test, null, false).IsValid, Is.False);
            Assert.That(_validator.Validate(empty, RepositoryOperation.Test, "ghp_x", false).IsValid, Is.True);
        }

        [Test]
        public void Listing_repositories_without_a_token_needs_an_owner()
        {
            var empty = new RepositorySettings();

            Assert.That(_validator.Validate(empty, RepositoryOperation.ListRepositories, null, false).FieldErrors.Keys, Does.Contain(RepositoryFields.Owner));
            Assert.That(_validator.Validate(empty, RepositoryOperation.ListRepositories, null, true).IsValid, Is.True, "a saved token is enough");
        }

        [Test]
        public void Anonymous_access_is_a_warning()
        {
            ValidationResult result = _validator.Validate(Full(), RepositoryOperation.LoadContents, null, false);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.FieldWarnings.Keys, Does.Contain(RepositoryFields.Token));
        }

        [TestCase("ghp_abc def")]
        [TestCase("ghp_abc\ndef")]
        public void Tokens_with_whitespace_are_rejected(string token)
        {
            Assert.That(_validator.Validate(Full(), RepositoryOperation.Test, token, false).FieldErrors.Keys, Does.Contain(RepositoryFields.Token));
        }

        [Test]
        public void Unsafe_folder_and_branch_are_errors()
        {
            RepositorySettings s = Full();
            s.ScriptFolderPath = "../outside";
            s.BranchName = "bad..branch";

            ValidationResult result = _validator.Validate(s, RepositoryOperation.Save, null, false);

            Assert.That(result.FieldErrors.Keys, Is.SupersetOf(new[] { RepositoryFields.ScriptFolder, RepositoryFields.Branch }));
        }
    }
}
