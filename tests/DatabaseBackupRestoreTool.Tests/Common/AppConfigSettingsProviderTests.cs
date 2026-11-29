using System;
using System.Collections.Specialized;
using System.IO;
using DatabaseBackupRestoreTool.Common.Configuration;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class AppConfigSettingsProviderTests
    {
        [Test]
        public void Uses_safe_defaults_when_nothing_is_configured()
        {
            AppSettings settings = new AppConfigSettingsProvider(new NameValueCollection(), null).Load();

            string expectedRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DatabaseBackupTool");
            Assert.That(settings.DataRootFolder, Is.EqualTo(expectedRoot));
            Assert.That(settings.ScriptsFolder, Is.EqualTo(Path.Combine(expectedRoot, "DatabaseScripts")));
            Assert.That(settings.DefaultCommandTimeoutSeconds, Is.EqualTo(300));
            Assert.That(settings.AllowMultipleInstances, Is.False);
            Assert.That(settings.ProductionNamePatterns, Is.EquivalentTo(new[] { "prod", "prd", "live", "production" }));
            Assert.That(settings.AppDatabaseConnectionString, Is.Null);
        }

        [Test]
        public void Resolves_relative_folders_against_the_data_root()
        {
            string root = Path.Combine(Path.GetTempPath(), "dbrt-root");
            var values = new NameValueCollection
            {
                { "DataRootFolder", root },
                { "ScriptsFolder", "Scripts" },
                { "LogsFolder", Path.Combine(Path.GetTempPath(), "dbrt-logs") }
            };

            AppSettings settings = new AppConfigSettingsProvider(values, "Data Source=.;Integrated Security=True").Load();

            Assert.That(settings.ScriptsFolder, Is.EqualTo(Path.Combine(root, "Scripts")));
            Assert.That(settings.LogsFolder, Is.EqualTo(Path.Combine(Path.GetTempPath(), "dbrt-logs")));
            Assert.That(settings.AppDatabaseConnectionString, Is.EqualTo("Data Source=.;Integrated Security=True"));
        }

        [Test]
        public void Marks_unparsable_numbers_so_the_validator_reports_them()
        {
            var values = new NameValueCollection { { "DefaultCommandTimeoutSeconds", "five minutes" } };

            AppSettings settings = new AppConfigSettingsProvider(values, null).Load();

            Assert.That(settings.DefaultCommandTimeoutSeconds, Is.EqualTo(int.MinValue));
        }
    }
}
