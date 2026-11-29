using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ConnectionSettingsValidatorTests
    {
        private readonly ConnectionSettingsValidator _validator = new ConnectionSettingsValidator();

        private static ConnectionSettings Valid()
        {
            return new ConnectionSettings
            {
                ProfileName = "Recruitment",
                ServerName = "sql01.contoso.com",
                DatabaseName = "RecruitmentDB",
                AuthenticationType = SqlAuthenticationType.Windows,
                EncryptMode = ConnectionEncryptMode.Mandatory,
                ConnectTimeoutSeconds = 15
            };
        }

        private ValidationResult Validate(ConnectionSettings s, bool forSave = true, bool password = false, bool saved = false)
        {
            return _validator.Validate(s, new ConnectionValidationOptions { RequireProfileName = forSave, PasswordProvided = password, HasSavedPassword = saved });
        }

        [Test]
        public void Valid_windows_settings_pass_without_warnings()
        {
            ValidationResult result = Validate(Valid());

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings, Is.Empty);
        }

        [TestCase("(localdb)\\MSSQLLocalDB")]
        [TestCase("10.0.0.5")]
        [TestCase("tcp:sql01,1433")]
        [TestCase("[fe80::1]")]
        [TestCase("SQL01\\INST1")]
        public void Accepts_common_server_formats(string server)
        {
            ConnectionSettings s = Valid();
            s.ServerName = server;

            Assert.That(Validate(s).IsValid, Is.True);
        }

        [TestCase("")]
        [TestCase("sql 01")]
        [TestCase("sql01;Database=master")]
        [TestCase("sql01=x")]
        public void Rejects_missing_or_unsafe_server_names(string server)
        {
            ConnectionSettings s = Valid();
            s.ServerName = server;

            ValidationResult result = Validate(s);

            Assert.That(result.FieldErrors.Keys, Does.Contain(ConnectionFields.ServerName));
        }

        [Test]
        public void Instance_in_both_server_and_instance_fields_is_an_error()
        {
            ConnectionSettings s = Valid();
            s.ServerName = "SQL01\\A";
            s.InstanceName = "B";

            Assert.That(Validate(s).FieldErrors.Keys, Does.Contain(ConnectionFields.InstanceName));
        }

        [Test]
        public void Port_with_instance_is_a_warning_and_invalid_port_an_error()
        {
            ConnectionSettings s = Valid();
            s.InstanceName = "INST1";
            s.Port = 1433;
            Assert.That(Validate(s).IsValid, Is.True);
            Assert.That(Validate(s).FieldWarnings.Keys, Does.Contain(ConnectionFields.InstanceName));

            s.Port = 70000;
            Assert.That(Validate(s).FieldErrors.Keys, Does.Contain(ConnectionFields.Port));
        }

        [TestCase("1INST")]
        [TestCase("INST-1")]
        [TestCase("ABCDEFGHIJKLMNOPQ")]
        public void Rejects_invalid_instance_names(string instance)
        {
            ConnectionSettings s = Valid();
            s.InstanceName = instance;

            Assert.That(Validate(s).FieldErrors.Keys, Does.Contain(ConnectionFields.InstanceName));
        }

        [Test]
        public void Sql_authentication_needs_user_and_password_unless_saved()
        {
            ConnectionSettings s = Valid();
            s.AuthenticationType = SqlAuthenticationType.SqlServer;

            ValidationResult missing = Validate(s);
            Assert.That(missing.FieldErrors.Keys, Is.SupersetOf(new[] { ConnectionFields.UserName, ConnectionFields.Password }));

            s.UserName = "app";
            Assert.That(Validate(s, password: true).IsValid, Is.True);
            Assert.That(Validate(s, saved: true).IsValid, Is.True);
        }

        [Test]
        public void Profile_name_is_required_only_for_saving()
        {
            ConnectionSettings s = Valid();
            s.ProfileName = "";

            Assert.That(Validate(s, forSave: true).FieldErrors.Keys, Does.Contain(ConnectionFields.ProfileName));
            Assert.That(Validate(s, forSave: false).IsValid, Is.True);
        }

        [Test]
        public void Weak_encryption_choices_produce_warnings_not_errors()
        {
            ConnectionSettings s = Valid();
            s.EncryptMode = ConnectionEncryptMode.Optional;
            s.TrustServerCertificate = true;

            ValidationResult result = Validate(s);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings, Has.Count.EqualTo(2));
        }

        [Test]
        public void Timeout_out_of_range_is_an_error()
        {
            ConnectionSettings s = Valid();
            s.ConnectTimeoutSeconds = 0;

            Assert.That(Validate(s).FieldErrors.Keys, Does.Contain(ConnectionFields.ConnectTimeout));
        }
    }
}
