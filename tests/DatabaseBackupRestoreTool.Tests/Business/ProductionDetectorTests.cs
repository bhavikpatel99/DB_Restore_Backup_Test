using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ProductionDetectorTests
    {
        private readonly ProductionDetector _detector = new ProductionDetector(new AppSettings { ProductionNamePatterns = new[] { "prod", "prd", "live", "production" } });

        private ProductionAssessment Assess(string server, string database, DatabaseEnvironment environment = DatabaseEnvironment.Development)
        {
            return _detector.Assess(new ConnectionSettings { ServerName = server, DatabaseName = database, Environment = environment });
        }

        [TestCase("SQLPROD01", "AppDb")]
        [TestCase("sql01", "RecruitmentDB_Prod")]
        [TestCase("sql01", "ProductionDb")]
        [TestCase("prd-sql-02.contoso.com", "AppDb")]
        [TestCase("sql01", "Recruitment_LIVE")]
        [TestCase("PRODDB01", "AppDb")]
        public void Detects_production_names(string server, string database)
        {
            Assert.That(Assess(server, database).IsProduction, Is.True);
        }

        [TestCase("sql01", "RecruitmentDB_Test")]
        [TestCase("sql01", "DeliveredOrders")]
        [TestCase("reproducer", "AppDb")]
        [TestCase("(localdb)\\MSSQLLocalDB", "Products")]
        [TestCase("sql01", "ProductCatalog")]
        [TestCase("sql01", "LiveryDesign")]
        public void Does_not_flag_non_production_names(string server, string database)
        {
            Assert.That(Assess(server, database).IsProduction, Is.False);
        }

        [Test]
        public void Declared_production_environment_always_counts()
        {
            ProductionAssessment assessment = Assess("sql01", "AppDb", DatabaseEnvironment.Production);

            Assert.That(assessment.IsProduction, Is.True);
            Assert.That(assessment.DeclaredProduction, Is.True);
        }

        [Test]
        public void Splits_words_on_case_digits_and_punctuation()
        {
            Assert.That(ProductionDetector.SplitWords("RecruitmentDB_Prod01").ToArray(), Is.EqualTo(new[] { "RECRUITMENT", "DB", "PROD" }));
        }
    }
}
