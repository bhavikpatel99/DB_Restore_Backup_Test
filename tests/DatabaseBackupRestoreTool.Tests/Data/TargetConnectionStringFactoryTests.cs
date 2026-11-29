using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class TargetConnectionStringFactoryTests
    {
        private readonly TargetConnectionStringFactory _factory = new TargetConnectionStringFactory();

        private static ConnectionSettings Settings()
        {
            return new ConnectionSettings
            {
                ServerName = " SQL01 ",
                DatabaseName = " RecruitmentDB ",
                AuthenticationType = SqlAuthenticationType.SqlServer,
                UserName = "app",
                EncryptMode = ConnectionEncryptMode.Mandatory,
                ConnectTimeoutSeconds = 20
            };
        }

        [Test]
        public void Builds_data_source_from_server_instance_and_port()
        {
            ConnectionSettings s = Settings();
            Assert.That(TargetConnectionStringFactory.BuildDataSource(s), Is.EqualTo("SQL01"));
            s.InstanceName = "INST1";
            Assert.That(TargetConnectionStringFactory.BuildDataSource(s), Is.EqualTo("SQL01\\INST1"));
            s.Port = 14330;
            Assert.That(TargetConnectionStringFactory.BuildDataSource(s), Is.EqualTo("SQL01,14330"), "the port takes precedence over the instance name");
        }

        [Test]
        public void Sql_authentication_with_special_characters_round_trips_safely()
        {
            const string password = "p;w=d'\"x";

            var builder = new SqlConnectionStringBuilder(_factory.Build(Settings(), password, ConnectionPurpose.Work));

            Assert.That(builder.Password, Is.EqualTo(password));
            Assert.That(builder.UserID, Is.EqualTo("app"));
            Assert.That(builder.IntegratedSecurity, Is.False);
            Assert.That(builder.InitialCatalog, Is.EqualTo("RecruitmentDB"));
            Assert.That(builder.ConnectTimeout, Is.EqualTo(20));
            Assert.That(builder.ApplicationName, Is.EqualTo("DatabaseBackupRestoreTool"));
            Assert.That(builder.PersistSecurityInfo, Is.False);
            Assert.That(builder.Pooling, Is.True);
        }

        [Test]
        public void Values_cannot_inject_extra_keywords()
        {
            ConnectionSettings s = Settings();
            s.DatabaseName = "x;Integrated Security=True";

            var builder = new SqlConnectionStringBuilder(_factory.Build(s, "pw", ConnectionPurpose.Work));

            Assert.That(builder.InitialCatalog, Is.EqualTo("x;Integrated Security=True"));
            Assert.That(builder.IntegratedSecurity, Is.False);
        }

        [Test]
        public void Windows_authentication_never_carries_credentials()
        {
            ConnectionSettings s = Settings();
            s.AuthenticationType = SqlAuthenticationType.Windows;

            var builder = new SqlConnectionStringBuilder(_factory.Build(s, "ignored", ConnectionPurpose.Work));

            Assert.That(builder.IntegratedSecurity, Is.True);
            Assert.That(builder.UserID, Is.Empty);
            Assert.That(builder.Password, Is.Empty);
        }

        [Test]
        public void Purpose_controls_pooling_and_initial_catalog()
        {
            var test = new SqlConnectionStringBuilder(_factory.Build(Settings(), "pw", ConnectionPurpose.Test));
            var browse = new SqlConnectionStringBuilder(_factory.Build(Settings(), "pw", ConnectionPurpose.ServerBrowse));

            Assert.That(test.Pooling, Is.False);
            Assert.That(test.InitialCatalog, Is.EqualTo("RecruitmentDB"));
            Assert.That(browse.Pooling, Is.False);
            Assert.That(browse.InitialCatalog, Is.EqualTo("master"));
        }

        [Test]
        public void Encryption_options_are_mapped()
        {
            ConnectionSettings s = Settings();
            s.EncryptMode = ConnectionEncryptMode.Strict;
            s.TrustServerCertificate = true;
            var strict = new SqlConnectionStringBuilder(_factory.Build(s, "pw", ConnectionPurpose.Work));
            Assert.That(strict.Encrypt, Is.EqualTo(SqlConnectionEncryptOption.Strict));
            Assert.That(strict.TrustServerCertificate, Is.False, "Strict always validates the certificate");

            s.EncryptMode = ConnectionEncryptMode.Optional;
            var optional = new SqlConnectionStringBuilder(_factory.Build(s, "pw", ConnectionPurpose.Work));
            Assert.That(optional.Encrypt, Is.EqualTo(SqlConnectionEncryptOption.Optional));
            Assert.That(optional.TrustServerCertificate, Is.True);
        }

        [Test]
        public void Display_version_masks_the_password()
        {
            string display = _factory.BuildForDisplay(Settings(), ConnectionPurpose.Work);

            Assert.That(display, Does.Contain("Password=******"));
        }
    }
}
