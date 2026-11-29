using System.Threading;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class ApplicationDatabaseRepositoryTests
    {
        [Test]
        public void Reports_NotConfigured_without_touching_the_network()
        {
            var factory = new AppDatabaseConnectionFactory(new AppSettings { ConnectionTimeoutSeconds = 5 });
            var repository = new ApplicationDatabaseRepository(factory, SensitiveDataMasker.Instance, new NullLogger());

            AppDatabaseStatus status = repository.GetStatusAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(status.State, Is.EqualTo(AppDatabaseState.NotConfigured));
            Assert.That(factory.DescribeTarget(), Is.EqualTo("Not configured"));
        }

        [Test]
        public void Connection_factory_describes_target_without_credentials()
        {
            var factory = new AppDatabaseConnectionFactory(new AppSettings
            {
                ConnectionTimeoutSeconds = 5,
                AppDatabaseConnectionString = "Data Source=SQL01,1433;Initial Catalog=ToolDb;User ID=tool;Password=secret"
            });

            Assert.That(factory.IsConfigured, Is.True);
            Assert.That(factory.DescribeTarget(), Is.EqualTo("SQL01,1433 / ToolDb"));
        }

        [Test]
        public void Malformed_connection_string_is_treated_as_not_configured()
        {
            var factory = new AppDatabaseConnectionFactory(new AppSettings { AppDatabaseConnectionString = "this is not a connection string" });

            Assert.That(factory.IsConfigured, Is.False);
        }
    }
}
