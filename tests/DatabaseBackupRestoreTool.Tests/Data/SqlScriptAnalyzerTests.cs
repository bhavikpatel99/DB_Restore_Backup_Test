using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class SqlScriptAnalyzerTests
    {
        private readonly SqlScriptAnalyzer _analyzer = new SqlScriptAnalyzer();

        private SqlScriptAnalysis Analyze(string sql, int? version = 16)
        {
            return _analyzer.Analyze(sql, version);
        }

        [Test]
        public void Splits_at_GO_lines_and_keeps_script_line_numbers()
        {
            SqlScriptAnalysis result = Analyze("-- header\r\nCREATE TABLE dbo.A (Id int);\r\nGO\r\n\r\nINSERT INTO dbo.A VALUES (1);\r\ngo\r\nSELECT 1;");

            Assert.That(result.Batches.Count, Is.EqualTo(3));
            Assert.That(result.Batches.Select(b => b.StartLine), Is.EqualTo(new[] { 1, 4, 7 }));
            Assert.That(result.Batches[0].Text, Does.Contain("CREATE TABLE").And.Not.Contain("GO"));
            Assert.That(result.Batches[1].Text.Trim(), Is.EqualTo("INSERT INTO dbo.A VALUES (1);"));
            Assert.That(result.Batches[1].ToScriptLine(2), Is.EqualTo(5), "SQL Server reports lines relative to the batch");
            Assert.That(result.Issues, Is.Empty);
        }

        [Test]
        public void GO_inside_strings_comments_identifiers_or_mid_line_is_not_a_separator()
        {
            SqlScriptAnalysis result = Analyze("PRINT 'GO';\r\n/*\r\nGO\r\n*/\r\n-- GO\r\nSELECT [GO] FROM (SELECT 1 AS [GO]) AS t; SELECT 2 GO_\r\nSELECT 'x\r\nGO\r\n';");

            Assert.That(result.Batches.Count, Is.EqualTo(1));
        }

        [Test]
        public void GO_with_a_count_repeats_the_batch_and_may_have_a_trailing_comment()
        {
            SqlScriptAnalysis result = Analyze("INSERT INTO dbo.T DEFAULT VALUES;\r\n  GO 5   -- five rows\r\nSELECT COUNT(*) FROM dbo.T;\r\nGO");

            Assert.That(result.Batches.Count, Is.EqualTo(2));
            Assert.That(result.Batches[0].RepeatCount, Is.EqualTo(5));
            Assert.That(result.Batches[1].RepeatCount, Is.EqualTo(1));
            Assert.That(result.Batches[1].StartLine, Is.EqualTo(3));
        }

        [Test]
        public void Invalid_text_after_GO_is_reported()
        {
            SqlScriptAnalysis result = Analyze("SELECT 1;\r\nGO SELECT 2;\r\nSELECT 3;\r\nGO 0\r\n");

            Assert.That(result.Issues.Where(i => i.Kind == SqlScriptIssueKind.InvalidSeparator).Select(i => i.Line), Is.EqualTo(new[] { 2, 4 }));
            Assert.That(result.Issues.All(i => i.Severity == SqlScriptIssueSeverity.Error || i.Kind != SqlScriptIssueKind.InvalidSeparator), Is.True);
        }

        [Test]
        public void Comment_only_batches_are_skipped_and_empty_scripts_reported()
        {
            Assert.That(Analyze("SELECT 1;\r\nGO\r\n-- nothing here\r\nGO\r\n").Batches.Count, Is.EqualTo(1));

            SqlScriptAnalysis empty = Analyze("/* just a comment */\r\nGO\r\n");
            Assert.That(empty.Batches, Is.Empty);
            Assert.That(empty.Issues.Single().Kind, Is.EqualTo(SqlScriptIssueKind.Empty));
        }

        [Test]
        public void Sqlcmd_commands_are_reported()
        {
            SqlScriptAnalysis result = Analyze(":setvar Env Test\r\nSELECT 1;\r\n:r other.sql\r\n");

            Assert.That(result.Issues.Count(i => i.Kind == SqlScriptIssueKind.SqlCmdCommand), Is.EqualTo(2));
            Assert.That(result.Issues.First(i => i.Kind == SqlScriptIssueKind.SqlCmdCommand).Message, Does.Contain(":setvar"));
        }

        [Test]
        public void Syntax_errors_are_mapped_to_the_line_of_the_script()
        {
            SqlScriptAnalysis result = Analyze("SELECT 1;\r\nGO\r\nSELECT 2;\r\nSELEC 3;\r\n");

            SqlScriptIssue issue = result.Issues.Single(i => i.Kind == SqlScriptIssueKind.Syntax);
            Assert.That(issue.Line, Is.EqualTo(4));
            Assert.That(issue.Severity, Is.EqualTo(SqlScriptIssueSeverity.Warning));
        }

        [TestCase("DROP TABLE dbo.Orders;", true)]
        [TestCase("DROP TABLE IF EXISTS #work;", false)]
        [TestCase("DROP DATABASE Sales;", true)]
        [TestCase("TRUNCATE TABLE dbo.Orders;", true)]
        [TestCase("DELETE FROM dbo.Orders;", true)]
        [TestCase("DELETE FROM dbo.Orders WHERE OrderId = 1;", false)]
        [TestCase("DELETE o FROM dbo.Orders AS o JOIN dbo.Old AS x ON x.Id = o.OrderId;", false)]
        [TestCase("DECLARE @t TABLE (Id int); DELETE FROM @t;", false)]
        [TestCase("DELETE FROM #tmp;", false)]
        [TestCase("UPDATE dbo.Orders SET Status = 1;", true)]
        [TestCase("UPDATE dbo.Orders SET Status = 1 WHERE OrderId = 7;", false)]
        [TestCase("ALTER TABLE dbo.Orders DROP COLUMN Notes;", true)]
        [TestCase("ALTER TABLE dbo.Orders DROP CONSTRAINT DF_Orders_Status;", false)]
        [TestCase("ALTER DATABASE CURRENT SET RECOVERY SIMPLE;", true)]
        [TestCase("CREATE TABLE dbo.Orders (Id int);", false)]
        [TestCase("DROP PROCEDURE IF EXISTS dbo.usp_Old;", false)]
        public void Destructive_statements_are_detected(string sql, bool destructive)
        {
            SqlScriptAnalysis result = Analyze("SELECT 1;\r\nGO\r\n" + sql);

            Assert.That(result.CountIssues(SqlScriptIssueKind.Destructive) > 0, Is.EqualTo(destructive), string.Join("; ", result.Issues));
            if (destructive)
            {
                Assert.That(result.Issues.First(i => i.Kind == SqlScriptIssueKind.Destructive).Line, Is.EqualTo(3));
            }
        }

        [Test]
        public void Use_statements_are_reported()
        {
            SqlScriptAnalysis result = Analyze("USE master;\r\nSELECT 1;");

            Assert.That(result.Issues.Single().Kind, Is.EqualTo(SqlScriptIssueKind.DatabaseContextChange));
            Assert.That(result.Issues.Single().Message, Does.Contain("master"));
        }

        [Test]
        public void The_parser_follows_the_server_version()
        {
            Assert.That(Analyze("SELECT 1", 16).ParserName, Is.EqualTo("SQL Server 2022 grammar"));
            Assert.That(Analyze("SELECT 1", 13).ParserName, Is.EqualTo("SQL Server 2016 grammar"));
            Assert.That(Analyze("SELECT 1", null).ParserName, Is.EqualTo("SQL Server 2025 grammar"));
        }

        [Test]
        public void Script_connections_are_not_pooled()
        {
            string prepared = SqlScriptExecutor.PrepareConnectionString("Data Source=s;Initial Catalog=d;Integrated Security=True;Pooling=True;MultipleActiveResultSets=True");
            var builder = new SqlConnectionStringBuilder(prepared);

            Assert.That(builder.Pooling, Is.False);
            Assert.That(builder.MultipleActiveResultSets, Is.False);
            Assert.That(builder.InitialCatalog, Is.EqualTo("d"));
        }
    }
}
