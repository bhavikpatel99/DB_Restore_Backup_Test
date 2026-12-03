using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class TestScriptParserTests
    {
        private static TestScriptDefinition Parse(string text, string name = "script")
        {
            return TestScriptParser.Parse(new SqlScriptAnalyzer().Analyze(text, 16).Batches, name);
        }

        private static TestExpectation Expect(string text)
        {
            string problem;
            TestExpectation expectation = TestScriptParser.ParseExpectation(text, 7, out problem);
            Assert.That(expectation, Is.Not.Null, problem);
            return expectation;
        }

        [TestCase("tests/usp_Get.sql", "SELECT 1", true)]
        [TestCase("Testing/x.sql", "SELECT 1", true)]
        [TestCase("06_TestScripts.sql", "SELECT 1", true)]
        [TestCase("db/procs/latest.sql", "SELECT 1", false)]
        [TestCase("db/OrderTesting.sql", "SELECT 1", true)]
        [TestCase("db/usp_Get.tests.sql", "SELECT 1", true)]
        [TestCase("01_Tables.sql", "CREATE TABLE t (i int)", false)]
        [TestCase("checks.sql", "-- @expect rows = 1\nSELECT 1", true)]
        [TestCase("checks.sql", "SELECT '-- @test not a comment line'", false)]
        public void Test_scripts_are_recognised(string path, string text, bool expected)
        {
            Assert.That(TestScriptParser.IsTestScript(path, text), Is.EqualTo(expected));
        }

        [Test]
        public void A_script_without_annotations_is_one_test()
        {
            TestScriptDefinition definition = Parse("SELECT 1;\r\nGO\r\nSELECT 2;\r\n", "smoke");

            Assert.That(definition.Setup, Is.Empty);
            Assert.That(definition.Cases.Single().Name, Is.EqualTo("smoke"));
            Assert.That(definition.Cases.Single().Batches.Count, Is.EqualTo(2));
            Assert.That(definition.HasAnnotations, Is.False);
        }

        [Test]
        public void Test_lines_start_cases_and_earlier_batches_are_setup()
        {
            TestScriptDefinition definition = Parse("CREATE TABLE #t (i int);\r\nGO\r\n-- @test First\r\n-- @expect rows = 1\r\nSELECT 1;\r\nGO\r\n-- @expect affected = 0\r\nDELETE #t;\r\nGO\r\n--@test: Second\r\nSELECT 2;\r\n");

            Assert.That(definition.Setup.Count, Is.EqualTo(1));
            Assert.That(definition.Cases.Select(c => c.Name), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(definition.Cases[0].Line, Is.EqualTo(3));
            Assert.That(definition.Cases[0].Batches.Count, Is.EqualTo(2));
            Assert.That(definition.Cases[0].Batches[1].Expectations.Single().Kind, Is.EqualTo(ExpectationKind.Affected));
            Assert.That(definition.Cases[0].Batches[0].Expectations.Single().Line, Is.EqualTo(4));
            Assert.That(definition.ExpectationCount, Is.EqualTo(2));
        }

        [Test]
        public void Problems_are_reported_with_their_line()
        {
            TestScriptDefinition definition = Parse("-- @test A\r\n-- @test B\r\n-- @expect rows about 3\r\nSELECT 1;\r\n");

            Assert.That(definition.Problems.Count, Is.EqualTo(2));
            Assert.That(definition.Problems[0], Does.StartWith("Line 2: a second @test"));
            Assert.That(definition.Problems[1], Does.StartWith("Line 3:").And.Contain("not understood"));
        }

        [Test]
        public void Expectation_syntax()
        {
            Assert.That(Expect("no error").Kind, Is.EqualTo(ExpectationKind.NoError));
            Assert.That(Expect("error").Number, Is.Null);
            Assert.That(Expect("error 2627").Number, Is.EqualTo(2627m));
            Assert.That(Expect("error = 547;").Number, Is.EqualTo(547m));
            TestExpectation rows = Expect("rows >= 3");
            Assert.That(rows.Kind, Is.EqualTo(ExpectationKind.Rows));
            Assert.That(rows.Operator, Is.EqualTo(">="));
            Assert.That(Expect("ROWS <> 2").Operator, Is.EqualTo("!="));
            Assert.That(Expect("result sets = 2").Kind, Is.EqualTo(ExpectationKind.ResultSets));
            Assert.That(Expect("value = 'O''Brien'").Text, Is.EqualTo("O'Brien"));
            Assert.That(Expect("value = N'Zoë'").Text, Is.EqualTo("Zoë"));
            Assert.That(Expect("value != NULL").IsNull, Is.True);
            Assert.That(Expect("value > -1.5").Number, Is.EqualTo(-1.5m));
            Assert.That(Expect("columns = [Id], Name ,\"Email\"").Columns, Is.EqualTo(new[] { "Id", "Name", "Email" }));
            Assert.That(Expect("message contains 'done'").Text, Is.EqualTo("done"));
            Assert.That(Expect("output contains ready").Text, Is.EqualTo("ready"));
            Assert.That(Expect("rows = 1").Line, Is.EqualTo(7));
        }

        [TestCase("rows about 3")]
        [TestCase("value = Ann")]
        [TestCase("value > NULL")]
        [TestCase("columns = ,")]
        [TestCase("")]
        public void Invalid_expectations(string text)
        {
            string problem;
            Assert.That(TestScriptParser.ParseExpectation(text, 1, out problem), Is.Null);
            Assert.That(problem, Is.Not.Empty);
        }

        [Test]
        public void Procedure_arguments()
        {
            string problem;
            var arguments = TestScriptParser.ParseArguments("@Id = 5, @Name = N'O''Brien, Ann', @Day='2026-01-01',@Flag = NULL, @Rate = -2.5", out problem);

            Assert.That(problem, Is.Null);
            Assert.That(arguments.Select(a => a.Name + "=" + (a.Value ?? "NULL")), Is.EqualTo(new[] { "@Id=5", "@Name=O'Brien, Ann", "@Day=2026-01-01", "@Flag=NULL", "@Rate=-2.5" }));
            Assert.That(TestScriptParser.ParseArguments("  ", out problem), Is.Empty);
        }

        [TestCase("Id = 5", "@Name = value")]
        [TestCase("@Name = Ann", "quotes")]
        [TestCase("@Name = 'Ann", "not closed")]
        [TestCase("@A = 1 @B = 2", "commas")]
        [TestCase("@A = 1,", "after the last comma")]
        [TestCase("@A = 1, @a = 2", "given twice")]
        [TestCase("@A = 1; DROP TABLE x", "quotes")]
        public void Invalid_arguments(string text, string reason)
        {
            string problem;
            Assert.That(TestScriptParser.ParseArguments(text, out problem), Is.Null);
            Assert.That(problem, Does.Contain(reason));
        }

        // ------------------------------------------------------------------ evaluation

        private static BatchObservation Rows(params string[] values)
        {
            return new BatchObservation
            {
                Succeeded = true, ResultSetCount = 2, RowsAffected = 4, Messages = new[] { "Smoke OK" },
                ResultSets = new[]
                {
                    new SqlResultSetSample { Columns = new[] { "X" }, RowCount = 1, Rows = new[] { new[] { "ignored" } } },
                    new SqlResultSetSample { Columns = new[] { "Id", "Name" }, RowCount = values.Length, Rows = values.Select(v => new[] { v, "n" }).ToArray() }
                }
            };
        }

        private static AssertionResult Evaluate(string expectation, BatchObservation observed)
        {
            return TestExpectationEvaluator.Evaluate(new[] { Expect(expectation) }, observed, 10).Single();
        }

        [TestCase("rows = 3", true)]
        [TestCase("rows > 3", false)]
        [TestCase("rows <= 3", true)]
        [TestCase("value = 10", true)]
        [TestCase("value = 10.0", true)]
        [TestCase("value < 9", false)]
        [TestCase("value = '10'", true)]
        [TestCase("value != NULL", true)]
        [TestCase("affected = 4", true)]
        [TestCase("resultsets = 2", true)]
        [TestCase("columns = id, NAME", true)]
        [TestCase("columns = Id", false)]
        [TestCase("message contains 'smoke'", true)]
        [TestCase("message contains 'other'", false)]
        [TestCase("no error", true)]
        [TestCase("error", false)]
        public void Expectations_against_a_successful_batch(string expectation, bool passed)
        {
            AssertionResult result = Evaluate(expectation, Rows("10", "20", "30"));
            Assert.That(result.Passed, Is.EqualTo(passed), result.Expected + " / " + result.Actual);
        }

        [Test]
        public void Missing_results_are_described()
        {
            var empty = new BatchObservation { Succeeded = true };

            Assert.That(Evaluate("rows = 0", empty).Actual, Is.EqualTo("no result set"));
            Assert.That(Evaluate("affected = 1", empty).Actual, Does.Contain("SET NOCOUNT ON"));
            Assert.That(Evaluate("value = NULL", Rows()).Actual, Is.EqualTo("no rows"));
        }

        [Test]
        public void Null_values()
        {
            var observed = Rows();
            observed.ResultSets = new[] { new SqlResultSetSample { Columns = new[] { "V" }, RowCount = 1, Rows = new[] { new string[] { null } } } };

            Assert.That(Evaluate("value = NULL", observed).Passed, Is.True);
            Assert.That(Evaluate("value = 1", observed).Passed, Is.False);
            Assert.That(Evaluate("value != 1", observed).Passed, Is.True);
            Assert.That(Evaluate("value = 1", observed).Actual, Is.EqualTo("NULL"));
        }

        [Test]
        public void Errors()
        {
            var failed = new BatchObservation
            {
                Error = new SqlServerMessage { Number = 2627, Severity = 14, LineNumber = 3, Message = "Violation of PRIMARY KEY constraint." },
                Errors = new[] { new SqlServerMessage { Number = 2627, Severity = 14, LineNumber = 3, Message = "Violation of PRIMARY KEY constraint." }, new SqlServerMessage { Number = 3621, Severity = 0, Message = "The statement has been terminated." } }
            };

            Assert.That(Evaluate("error 2627", failed).Passed, Is.True);
            Assert.That(Evaluate("error", failed).Passed, Is.True);
            Assert.That(Evaluate("error 547", failed).Passed, Is.False);
            Assert.That(Evaluate("error 3621", failed).Passed, Is.False, "informational messages are not errors");
            AssertionResult unexpected = TestExpectationEvaluator.Evaluate(new[] { Expect("rows = 1") }, failed, 10).Single();
            Assert.That(unexpected.Passed, Is.False);
            Assert.That(unexpected.Actual, Is.EqualTo("error 2627: Violation of PRIMARY KEY constraint."));
            Assert.That(unexpected.Line, Is.EqualTo(12));
            Assert.That(Evaluate("error 2627", Rows("1")).Actual, Is.EqualTo("no error"));
        }
    }
}
