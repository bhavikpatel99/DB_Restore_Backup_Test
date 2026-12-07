using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class SqlQueryAnalyzerTests
    {
        private static SqlQueryAnalysis Analyze(string text, int firstLine = 1)
        {
            return new SqlQueryAnalyzer(new SqlScriptAnalyzer()).Analyze(text, firstLine, 16);
        }

        [TestCase("SELECT * FROM dbo.Customers WHERE Id = 1")]
        [TestCase("WITH c AS (SELECT 1 AS x) SELECT x FROM c")]
        [TestCase("DECLARE @n int = 1; SET @n += 1; SELECT @n; PRINT @n;")]
        [TestCase("SET NOCOUNT ON; SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; SELECT 1")]
        [TestCase("IF EXISTS (SELECT 1 FROM sys.tables) BEGIN SELECT 1 END ELSE SELECT 2")]
        [TestCase("DECLARE @t TABLE (a int); INSERT INTO @t (a) SELECT 1; UPDATE @t SET a = 2; DELETE FROM @t; SELECT * FROM @t")]
        [TestCase("CREATE TABLE #t (a int); INSERT #t VALUES (1); SELECT a INTO #u FROM #t; DROP TABLE #t, #u")]
        [TestCase("BEGIN TRY SELECT 1/0 END TRY BEGIN CATCH SELECT ERROR_MESSAGE() END CATCH")]
        [TestCase("EXEC sp_help 'dbo.Customers'; EXEC sys.sp_who2")]
        [TestCase("WAITFOR DELAY '00:00:01'; SELECT 1")]
        [TestCase("DECLARE c CURSOR FOR SELECT 1; OPEN c; FETCH NEXT FROM c; CLOSE c; DEALLOCATE c")]
        public void Read_only_text_is_allowed_in_read_only_mode(string sql)
        {
            SqlQueryAnalysis analysis = Analyze(sql);

            Assert.That(analysis.Parsed, Is.True);
            Assert.That(analysis.ReadOnlyViolations, Is.Empty, string.Join("; ", analysis.ReadOnlyViolations));
            Assert.That(analysis.CanModify, Is.False);
        }

        [TestCase("UPDATE dbo.Customers SET Name = 'x' WHERE Id = 1", "UPDATE")]
        [TestCase("INSERT INTO dbo.Customers (Name) VALUES ('x')", "INSERT")]
        [TestCase("DELETE FROM dbo.Customers WHERE Id = 1", "DELETE")]
        [TestCase("SELECT * INTO dbo.Copy FROM dbo.Customers", "SELECT INTO")]
        [TestCase("EXEC dbo.usp_DoSomething", "EXEC")]
        [TestCase("EXEC ('SELECT 1')", "EXEC")]
        [TestCase("CREATE TABLE dbo.T (a int)", "CREATE TABLE")]
        [TestCase("CREATE OR ALTER PROCEDURE dbo.p AS SELECT 1", "CREATE OR ALTER PROCEDURE")]
        [TestCase("BEGIN TRAN; SELECT 1; COMMIT", "BEGIN TRAN")]
        [TestCase("SELECT * FROM OPENROWSET('SQLNCLI', 'Server=x;Trusted_Connection=yes;', 'SELECT 1') AS r", "SELECT")]
        [TestCase("SELECT * FROM OtherServer.Db.dbo.T", "SELECT")]
        [TestCase("SELECT NEXT VALUE FOR dbo.Seq", "SELECT")]
        [TestCase("IF 1 = 1 BEGIN UPDATE dbo.T SET a = 1 WHERE b = 2 END", "IF")]
        [TestCase("INSERT INTO #t EXEC dbo.p", "INSERT")]
        [TestCase("USE master", "USE")]
        [TestCase("MERGE dbo.T AS t USING dbo.S AS s ON t.id = s.id WHEN MATCHED THEN DELETE;", "MERGE")]
        public void Changing_text_is_refused_in_read_only_mode(string sql, string kind)
        {
            SqlQueryAnalysis analysis = Analyze(sql);

            Assert.That(analysis.Parsed, Is.True);
            Assert.That(analysis.ReadOnlyViolations, Is.Not.Empty);
            Assert.That(analysis.CanModify, Is.True);
            Assert.That(analysis.Statements.Select(s => s.Kind), Does.Contain(kind));
        }

        [Test]
        public void Sqlcmd_line_reports_only_the_sqlcmd_error()
        {
            SqlQueryAnalysis analysis = Analyze("SELECT 1;\n:r C:\\scripts\\other.sql\nSELECT 2;", 5);

            Assert.That(analysis.Errors, Has.Count.EqualTo(1));
            Assert.That(analysis.Errors[0].Line, Is.EqualTo(6));
            Assert.That(analysis.Errors[0].Message, Does.Contain("SQLCMD command ':r' is not supported"));
        }

        [Test]
        public void Warns_about_update_and_delete_without_where()
        {
            SqlQueryAnalysis analysis = Analyze("SELECT 1;\nUPDATE dbo.T SET a = 1;\nDELETE FROM dbo.U;\nDELETE FROM dbo.V WHERE id = 1;", 10);

            QueryWarning[] noWhere = analysis.Warnings.Where(w => w.Kind == QueryWarningKind.NoWhereClause).ToArray();
            Assert.That(noWhere.Select(w => w.Line), Is.EqualTo(new[] { 11, 12 }));
        }

        [TestCase("DROP TABLE dbo.T")]
        [TestCase("DROP VIEW dbo.V")]
        [TestCase("DROP PROCEDURE dbo.P")]
        [TestCase("DROP INDEX IX_T ON dbo.T")]
        [TestCase("DROP FUNCTION dbo.F")]
        [TestCase("DROP DATABASE Shop")]
        [TestCase("TRUNCATE TABLE dbo.T")]
        [TestCase("ALTER TABLE dbo.T DROP COLUMN a")]
        [TestCase("DROP LOGIN app")]
        public void Destructive_statements_need_confirmation(string sql)
        {
            SqlQueryAnalysis analysis = Analyze(sql);

            Assert.That(analysis.Warnings.Any(w => w.Kind == QueryWarningKind.Destructive), Is.True, sql);
        }

        [TestCase("DROP TABLE #t")]
        [TestCase("TRUNCATE TABLE #t")]
        [TestCase("DELETE FROM #t")]
        public void Temporary_objects_are_not_destructive(string sql)
        {
            Assert.That(Analyze(sql).Warnings, Is.Empty);
        }

        [Test]
        public void Reports_use_targets_and_written_objects()
        {
            SqlQueryAnalysis analysis = Analyze("USE Sales;\nGO\nUPDATE dbo.Orders SET a = 1 WHERE id = 2;\nINSERT INTO sales.Log (m) VALUES ('x');\nGO\nCREATE VIEW dbo.V AS SELECT 1 AS a;");

            Assert.That(analysis.UseDatabases, Is.EqualTo(new[] { "Sales" }));
            Assert.That(analysis.Warnings.Any(w => w.Kind == QueryWarningKind.DatabaseChange), Is.True);
            Assert.That(analysis.ModifiedObjects, Is.EquivalentTo(new[] { "dbo.Orders", "sales.Log", "dbo.V" }));
            Assert.That(analysis.Batches.Count, Is.EqualTo(3));
            Assert.That(analysis.Batches[1].StartLine, Is.EqualTo(3));
        }

        [Test]
        public void Statement_lines_are_editor_lines()
        {
            SqlQueryAnalysis analysis = Analyze("SELECT 1\nGO 3\nSELECT 2;\nSELECT 3", 20);

            Assert.That(analysis.Statements.Select(s => s.Line), Is.EqualTo(new[] { 20, 22, 23 }));
            Assert.That(analysis.Batches[0].RepeatCount, Is.EqualTo(3));
        }

        [Test]
        public void Text_that_does_not_parse_cannot_run_read_only_and_needs_confirmation()
        {
            SqlQueryAnalysis analysis = Analyze("SELEC 1 FROM");

            Assert.That(analysis.Parsed, Is.False);
            Assert.That(analysis.CanModify, Is.True);
            Assert.That(analysis.Warnings.Any(w => w.Kind == QueryWarningKind.NotParsed), Is.True);
            Assert.That(analysis.ReadOnlyViolations, Is.Not.Empty);
        }

        [Test]
        public void Finds_use_targets_in_text_that_does_not_parse()
        {
            SqlQueryAnalysis analysis = Analyze("USE [Pay]]roll]; SELEC 1;\nGO\nUSE Other\nSELECT FROM");

            Assert.That(analysis.Parsed, Is.False);
            Assert.That(analysis.UseDatabases, Is.EqualTo(new[] { "Pay]roll", "Other" }));
        }

        [TestCase(":setvar x 1\nSELECT 1")]
        [TestCase("SELECT 1\nGO x")]
        [TestCase("   ")]
        public void Invalid_text_is_refused(string sql)
        {
            Assert.That(Analyze(sql).Errors, Is.Not.Empty);
        }
    }
}
