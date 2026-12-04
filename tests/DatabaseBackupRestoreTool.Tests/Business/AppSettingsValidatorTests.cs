using System;
using System.IO;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class AppSettingsValidatorTests
    {
        private readonly AppSettingsValidator _validator = new AppSettingsValidator();

        [Test]
        public void Valid_settings_pass()
        {
            ValidationResult result = _validator.Validate(ValidSettings());

            Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
            Assert.That(result.Warnings, Is.Empty);
        }

        [Test]
        public void Out_of_range_and_unparsable_numbers_are_errors()
        {
            AppSettings settings = ValidSettings();
            settings.DefaultCommandTimeoutSeconds = 0;
            settings.ConnectionTimeoutSeconds = int.MinValue;
            settings.LogRetentionDays = 5000;

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.Errors, Has.Count.EqualTo(3));
            Assert.That(result.Errors, Has.Some.Contains("ConnectionTimeoutSeconds must be a whole number"));
        }

        [Test]
        public void Relative_folder_and_unknown_log_level_are_errors()
        {
            AppSettings settings = ValidSettings();
            settings.LogsFolder = "Logs";
            settings.MinimumLogLevel = "Chatty";

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Count.EqualTo(2));
        }

        [Test]
        public void Undefined_environment_variable_in_a_folder_is_reported_clearly()
        {
            AppSettings settings = ValidSettings();
            settings.ScriptsFolder = "%DBRT_UNDEFINED_VARIABLE%\\Scripts";

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.Errors, Has.Some.Contains("environment variable that is not defined"));
        }

        [Test]
        public void Missing_app_database_is_only_a_warning()
        {
            AppSettings settings = ValidSettings();
            settings.AppDatabaseConnectionString = null;

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void Plain_text_password_in_app_database_connection_string_is_a_warning()
        {
            AppSettings settings = ValidSettings();
            settings.AppDatabaseConnectionString = "Data Source=SQL01;Initial Catalog=Tool;User ID=tool;Password=secret";

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings, Has.Some.Contains("plain text"));
            Assert.That(string.Join(" ", result.Warnings), Does.Not.Contain("secret"));
        }

        [Test]
        public void Malformed_connection_string_is_an_error_without_echoing_it()
        {
            AppSettings settings = ValidSettings();
            settings.AppDatabaseConnectionString = "Data Source=SQL01;Password='unterminated";

            ValidationResult result = _validator.Validate(settings);

            Assert.That(result.IsValid, Is.False);
            Assert.That(string.Join(" ", result.Errors), Does.Not.Contain("unterminated"));
        }

        private static AppSettings ValidSettings()
        {
            string root = Path.Combine(Path.GetTempPath(), "dbrt-validator");
            return new AppSettings
            {
                DataRootFolder = root,
                ScriptsFolder = Path.Combine(root, "DatabaseScripts"),
                LogsFolder = Path.Combine(root, "Logs"),
                ReportsFolder = Path.Combine(root, "Reports"),
                DefaultCommandTimeoutSeconds = 300,
                ConnectionTimeoutSeconds = 15,
                LogRetentionDays = 30,
                MinimumLogLevel = "Information",
                ProductionNamePatterns = new[] { "prod" },
                AppDatabaseConnectionString = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DatabaseBackupRestoreTool;Integrated Security=True"
            };
        }

        [Test]
        public void Unknown_offline_role_is_an_error_and_a_role_above_developer_a_warning()
        {
            AppSettings settings = ValidSettings();
            settings.OfflineRole = "Superuser";
            Assert.That(_validator.Validate(settings).Errors, Has.Some.Contains("OfflineRole"));

            settings.OfflineRole = "DBA";
            ValidationResult result = _validator.Validate(settings);
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings, Has.Some.Contains("Developer at most"));

            settings.OfflineRole = "viewer";
            Assert.That(_validator.Validate(settings).Warnings, Is.Empty, "names are case-insensitive");
        }

        [Test]
        public void Password_in_an_encrypted_connection_strings_section_is_not_a_warning()
        {
            AppSettings settings = ValidSettings();
            settings.AppDatabaseConnectionString = "Data Source=SQL01;Initial Catalog=DatabaseBackupRestoreTool;User ID=dbtool;Password=x";
            Assert.That(_validator.Validate(settings).Warnings, Has.Count.EqualTo(1));

            settings.AppDatabaseConnectionStringProtected = true;
            Assert.That(_validator.Validate(settings).Warnings, Is.Empty);
        }

    }
}
