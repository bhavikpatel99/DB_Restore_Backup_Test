using System;
using System.Data;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class SqlObjectInspectorTests
    {
        [Test]
        public void Created_and_dropped_objects_are_found_in_script_order()
        {
            const string script = "CREATE TABLE dbo.Candidate (Id int);\r\nGO\r\nCREATE TABLE #temp (Id int);\r\nGO\r\n"
                                  + "CREATE UNIQUE INDEX UX_Email ON dbo.Candidate (Id);\r\nGO\r\nCREATE OR ALTER PROCEDURE hr.usp_Get AS SELECT 1;\r\nGO\r\n"
                                  + "ALTER VIEW dbo.vCandidates AS SELECT 1 AS X;\r\nGO\r\nCREATE FUNCTION dbo.fn() RETURNS int AS BEGIN RETURN 1; END\r\nGO\r\n"
                                  + "CREATE TRIGGER dbo.trCandidate ON dbo.Candidate AFTER INSERT AS SELECT 1;\r\nGO\r\n"
                                  + "CREATE TRIGGER trDdl ON DATABASE FOR CREATE_TABLE AS SELECT 1;\r\nGO\r\nCREATE SCHEMA hr;\r\nGO\r\n"
                                  + "CREATE TYPE dbo.IdList AS TABLE (Id int);\r\nGO\r\nCREATE SEQUENCE dbo.Seq;\r\nGO\r\nCREATE SYNONYM dbo.Syn FOR dbo.Candidate;\r\nGO\r\n"
                                  + "CREATE TABLE OtherDb.dbo.Remote (Id int);\r\nGO\r\nDROP TABLE IF EXISTS dbo.Old, #temp;\r\nGO\r\nDROP INDEX UX_Email ON dbo.Candidate;\r\n";

            var objects = new SqlScriptAnalyzer().Analyze(script, 16).Objects;

            Assert.That(objects.Select(o => (o.Dropped ? "-" : "+") + o.Type + " " + o.DisplayName), Is.EqualTo(new[]
            {
                "+Table dbo.Candidate", "+Index UX_Email ON dbo.Candidate", "+Procedure hr.usp_Get", "+View dbo.vCandidates", "+Function dbo.fn",
                "+Trigger dbo.trCandidate ON dbo.Candidate", "+DatabaseTrigger trDdl", "+Schema hr", "+Type dbo.IdList", "+Sequence dbo.Seq", "+Synonym dbo.Syn",
                "-Table dbo.Old", "-Index UX_Email ON dbo.Candidate"
            }));
            Assert.That(objects[0].Line, Is.EqualTo(1));
            Assert.That(objects[2].Line, Is.EqualTo(7));
        }

        [Test]
        public void Scripts_with_syntax_errors_report_no_objects()
        {
            Assert.That(new SqlScriptAnalyzer().Analyze("CREATE TABLE dbo.X (", 16).Objects, Is.Empty);
        }

        [Test]
        public void Parameter_defaults_are_read_from_the_definition()
        {
            var defaults = SqlObjectInspector.ReadParameterDefaults(
                "CREATE PROCEDURE dbo.usp_Add\r\n  @Name nvarchar(50),\r\n  @Phone nvarchar(30) = NULL,\r\n  @Day date = '2026-01-01',\r\n  @Id int OUTPUT\r\nAS\r\nSELECT 1;");

            Assert.That(defaults["@Name"], Is.False);
            Assert.That(defaults["@phone"], Is.True);
            Assert.That(defaults["@Day"], Is.True);
            Assert.That(defaults["@Id"], Is.False);
            Assert.That(SqlObjectInspector.ReadParameterDefaults(null), Is.Null);
            Assert.That(SqlObjectInspector.ReadParameterDefaults("SELECT 1"), Is.Null);
        }

        [Test]
        public void Required_parameters()
        {
            Assert.That(new ProcedureParameterInfo { HasDefault = false }.IsRequired, Is.True);
            Assert.That(new ProcedureParameterInfo { HasDefault = null }.IsRequired, Is.True, "unknown defaults: a value is needed");
            Assert.That(new ProcedureParameterInfo { HasDefault = true }.IsRequired, Is.False);
            Assert.That(new ProcedureParameterInfo { IsOutput = true }.IsRequired, Is.False);
            Assert.That(new ProcedureParameterInfo { IsReadOnly = true }.IsRequired, Is.False);
        }

        [TestCase(SqlObjectType.Table, "USER_TABLE", true)]
        [TestCase(SqlObjectType.Table, "VIEW", false)]
        [TestCase(SqlObjectType.Procedure, "SQL_STORED_PROCEDURE", true)]
        [TestCase(SqlObjectType.Function, "SQL_INLINE_TABLE_VALUED_FUNCTION", true)]
        [TestCase(SqlObjectType.Function, "SQL_STORED_PROCEDURE", false)]
        [TestCase(SqlObjectType.Trigger, "SQL_TRIGGER", true)]
        [TestCase(SqlObjectType.Index, "NONCLUSTERED", true)]
        public void Object_types(SqlObjectType expected, string actual, bool matches)
        {
            Assert.That(SqlObjectInspector.TypeMatches(expected, actual), Is.EqualTo(matches));
        }

        [Test]
        public void Types_and_identifiers()
        {
            Assert.That(SqlObjectInspector.DescribeType("nvarchar", 100, 0, 0), Is.EqualTo("nvarchar(50)"));
            Assert.That(SqlObjectInspector.DescribeType("varbinary", -1, 0, 0), Is.EqualTo("varbinary(max)"));
            Assert.That(SqlObjectInspector.DescribeType("decimal", 9, 10, 2), Is.EqualTo("decimal(10,2)"));
            Assert.That(SqlObjectInspector.DescribeType("int", 4, 10, 0), Is.EqualTo("int"));
            Assert.That(SqlObjectInspector.Quote("odd]name"), Is.EqualTo("[odd]]name]"));
        }

        [Test]
        public void Output_parameters_use_the_declared_type()
        {
            SqlParameter number = SqlObjectInspector.OutputParameter(new ProcedureParameterInfo { Name = "@Id", BaseTypeName = "int" });
            SqlParameter money = SqlObjectInspector.OutputParameter(new ProcedureParameterInfo { Name = "@Total", BaseTypeName = "decimal", Precision = 12, Scale = 2 });
            SqlParameter text = SqlObjectInspector.OutputParameter(new ProcedureParameterInfo { Name = "@Name", BaseTypeName = "nvarchar", MaxLength = 100 });
            SqlParameter max = SqlObjectInspector.OutputParameter(new ProcedureParameterInfo { Name = "@Doc", BaseTypeName = "nvarchar", MaxLength = -1 });

            Assert.That(number.SqlDbType, Is.EqualTo(SqlDbType.Int));
            Assert.That(number.Direction, Is.EqualTo(ParameterDirection.InputOutput));
            Assert.That(money.SqlDbType, Is.EqualTo(SqlDbType.Decimal));
            Assert.That(money.Scale, Is.EqualTo(2));
            Assert.That(text.Size, Is.EqualTo(50));
            Assert.That(max.Size, Is.EqualTo(-1));
        }

        [Test]
        public void Values_are_formatted_like_SQL_Server()
        {
            Assert.That(SqlResultCapture.Format(null), Is.Null);
            Assert.That(SqlResultCapture.Format(DBNull.Value), Is.Null);
            Assert.That(SqlResultCapture.Format(true), Is.EqualTo("1"));
            Assert.That(SqlResultCapture.Format(12.50m), Is.EqualTo("12.50"));
            Assert.That(SqlResultCapture.Format(1.5d), Is.EqualTo("1.5"));
            Assert.That(SqlResultCapture.Format(new DateTime(2026, 12, 3)), Is.EqualTo("2026-12-03"));
            Assert.That(SqlResultCapture.Format(new DateTime(2026, 12, 3, 9, 5, 7, 250)), Is.EqualTo("2026-12-03 09:05:07.25"));
            Assert.That(SqlResultCapture.Format(new DateTime(2026, 12, 3, 9, 5, 7)), Is.EqualTo("2026-12-03 09:05:07"));
            Assert.That(SqlResultCapture.Format(new byte[] { 0x0A, 0xFF }), Is.EqualTo("0x0AFF"));
            Assert.That(SqlResultCapture.Format(new string('x', 600)).Length, Is.EqualTo(SqlResultCapture.MaxValueLength + 3));
        }

        [Test]
        public void Module_and_reference_queries_only_read_metadata()
        {
            foreach (string sql in new[] { SqlObjectInspector.ModuleListQuery, SqlObjectInspector.ModuleQuery, SqlObjectInspector.UnresolvedQuery, SqlObjectInspector.ProceduresQuery, SqlObjectInspector.ObjectQuery })
            {
                Assert.That(sql, Does.Not.Contain("INSERT INTO dbo").And.Not.Contain("EXEC").And.Not.Contain("sp_refreshsqlmodule"));
            }

            Assert.That(SqlObjectInspector.ModuleQuery, Does.Contain("QUOTENAME(@Schema)"));
        }
    }
}
