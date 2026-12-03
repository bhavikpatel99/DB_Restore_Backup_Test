using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Reads the test annotations of a test script. Annotations are line comments, so the script still runs unchanged
    /// in SSMS or sqlcmd:
    /// <code>
    /// -- @test Open vacancies are returned
    /// -- @expect rows >= 1
    /// EXEC dbo.usp_GetOpenVacancies;
    /// GO
    /// -- @test A duplicate e-mail is rejected
    /// -- @expect error 2627
    /// INSERT INTO dbo.Candidate (FullName, Email) VALUES (N'A', N'alex@example.com');
    /// </code>
    /// A "@test" line starts a test case; the batches up to the next "@test" belong to it. Batches before the first
    /// "@test" are setup. "@expect" lines apply to the batch they are in. Every batch must complete without an error
    /// unless an "@expect error" says otherwise; THROW or RAISERROR in a test therefore fails it.
    /// </summary>
    public static class TestScriptParser
    {
        public const string Syntax = "@expect no error | error [number] | rows|affected|resultsets <op> n | value <op> n|'text'|NULL | columns = a, b | message contains 'text'   (op: = != < <= > >=)";

        private static readonly Regex TestLine = new Regex(@"^\s*--\s*@test\b[:\s]*(.*?)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ExpectLine = new Regex(@"^\s*--\s*@expect\b[:\s]*(.*?)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex NoError = new Regex(@"^no\s+errors?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Error = new Regex(@"^error\s*(?:(?:=|==)?\s*(\d+))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Count = new Regex(@"^(rows|affected|resultsets|result\s+sets)\s*(==|=|!=|<>|<=|>=|<|>)\s*(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Value = new Regex(@"^value\s*(==|=|!=|<>|<=|>=|<|>)\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Columns = new Regex(@"^columns\s*=\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Message = new Regex(@"^(?:message|output)\s+contains\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Argument = new Regex(@"^\s*(@[A-Za-z_#@$][\w#@$]*)\s*=\s*", RegexOptions.Compiled);
        private static readonly Regex NumberLiteral = new Regex(@"^-?\d+(\.\d+)?$", RegexOptions.Compiled);

        /// <summary>A test script by convention: a test/tests folder, "test" in the file name, or test annotations.</summary>
        public static bool IsTestScript(string path, string text)
        {
            string normalized = (path ?? string.Empty).Replace('\\', '/');
            string[] parts = normalized.Split('/');
            string file = parts[parts.Length - 1];
            if (parts.Take(parts.Length - 1).Any(p => p.Equals("test", StringComparison.OrdinalIgnoreCase) || p.Equals("tests", StringComparison.OrdinalIgnoreCase)
                                                      || p.Equals("testing", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // "test" as a word of the file name: 06_TestScripts.sql, usp_Get.tests.sql, OrderTesting.sql (not latest.sql).
            if (ProductionDetector.SplitWords(file).Any(w => w == "TEST" || w == "TESTS" || w == "TESTING"))
            {
                return true;
            }

            return text != null && HasAnnotations(text);
        }

        public static bool HasAnnotations(string text)
        {
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                if (TestLine.IsMatch(line) || ExpectLine.IsMatch(line))
                {
                    return true;
                }
            }

            return false;
        }

        public static TestScriptDefinition Parse(IReadOnlyList<SqlBatch> batches, string scriptName)
        {
            var problems = new List<string>();
            var setup = new List<TestBatch>();
            var cases = new List<TestCaseDefinition>();
            List<TestBatch> current = null;
            bool annotated = false;
            foreach (SqlBatch batch in batches ?? new SqlBatch[0])
            {
                string caseName = null;
                int caseLine = 0;
                var expectations = new List<TestExpectation>();
                string[] lines = (batch.Text ?? string.Empty).Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    int line = batch.StartLine + i;
                    Match test = TestLine.Match(lines[i]);
                    if (test.Success)
                    {
                        annotated = true;
                        if (caseName != null)
                        {
                            problems.Add("Line " + line + ": a second @test in the same batch; separate the tests with GO.");
                        }

                        caseName = test.Groups[1].Value.Length > 0 ? test.Groups[1].Value : "Test at line " + line;
                        caseLine = line;
                        continue;
                    }

                    Match expect = ExpectLine.Match(lines[i]);
                    if (expect.Success)
                    {
                        annotated = true;
                        string problem;
                        TestExpectation expectation = ParseExpectation(expect.Groups[1].Value, line, out problem);
                        if (expectation != null)
                        {
                            expectations.Add(expectation);
                        }
                        else
                        {
                            problems.Add("Line " + line + ": " + problem);
                        }
                    }
                }

                var testBatch = new TestBatch { Batch = batch, Expectations = expectations };
                if (caseName != null)
                {
                    current = new List<TestBatch>();
                    cases.Add(new TestCaseDefinition { Name = caseName, Line = caseLine, Batches = current });
                }

                (current ?? setup).Add(testBatch);
            }

            if (cases.Count == 0)
            {
                // No @test line: the whole script is one test.
                cases.Add(new TestCaseDefinition { Name = scriptName, Line = setup.Count > 0 ? setup[0].Batch.StartLine : 1, Batches = setup.ToList() });
                setup.Clear();
            }

            return new TestScriptDefinition { Setup = setup, Cases = cases, Problems = problems, HasAnnotations = annotated };
        }

        /// <summary>Parses the text after "@expect"; null with the reason when it is not understood.</summary>
        public static TestExpectation ParseExpectation(string text, int line, out string problem)
        {
            problem = null;
            string source = (text ?? string.Empty).Trim().TrimEnd(';').Trim();
            var expectation = new TestExpectation { Line = line, Source = source };
            Match match;
            if (NoError.IsMatch(source))
            {
                expectation.Kind = ExpectationKind.NoError;
                return expectation;
            }

            if ((match = Error.Match(source)).Success)
            {
                expectation.Kind = ExpectationKind.Error;
                if (match.Groups[1].Success)
                {
                    expectation.Number = decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                }

                return expectation;
            }

            if ((match = Count.Match(source)).Success)
            {
                string what = match.Groups[1].Value.ToLowerInvariant();
                expectation.Kind = what == "rows" ? ExpectationKind.Rows : what == "affected" ? ExpectationKind.Affected : ExpectationKind.ResultSets;
                expectation.Operator = NormalizeOperator(match.Groups[2].Value);
                expectation.Number = decimal.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
                return expectation;
            }

            if ((match = Value.Match(source)).Success)
            {
                expectation.Kind = ExpectationKind.Value;
                expectation.Operator = NormalizeOperator(match.Groups[1].Value);
                if (!ParseLiteral(match.Groups[2].Value.Trim(), expectation, out problem))
                {
                    return null;
                }

                if (expectation.IsNull && expectation.Operator != "=" && expectation.Operator != "!=")
                {
                    problem = "NULL can only be compared with = or !=.";
                    return null;
                }

                return expectation;
            }

            if ((match = Columns.Match(source)).Success)
            {
                expectation.Kind = ExpectationKind.Columns;
                expectation.Columns = match.Groups[1].Value.Split(',').Select(c => c.Trim().Trim('[', ']', '"')).Where(c => c.Length > 0).ToList();
                if (expectation.Columns.Count == 0)
                {
                    problem = "List the expected column names: @expect columns = Id, Name";
                    return null;
                }

                return expectation;
            }

            if ((match = Message.Match(source)).Success)
            {
                expectation.Kind = ExpectationKind.Message;
                expectation.Operator = "contains";
                string value = match.Groups[1].Value.Trim();
                string unquoted;
                expectation.Text = TryUnquote(value, out unquoted) ? unquoted : value;
                return expectation;
            }

            problem = "\"@expect " + source + "\" is not understood. Use " + Syntax;
            return null;
        }

        /// <summary>Parses "@Id = 5, @Name = N'Ann', @Day = '2026-01-01', @Flag = NULL" into named values.</summary>
        public static IReadOnlyList<ProcedureArgument> ParseArguments(string text, out string problem)
        {
            problem = null;
            var arguments = new List<ProcedureArgument>();
            string rest = (text ?? string.Empty).Trim();
            while (rest.Length > 0)
            {
                Match name = Argument.Match(rest);
                if (!name.Success)
                {
                    problem = "Write arguments as @Name = value, separated by commas (text in quotes, NULL for no value).";
                    return null;
                }

                rest = rest.Substring(name.Length);
                string literal;
                int consumed = ReadLiteral(rest, out literal);
                if (consumed == 0)
                {
                    problem = "The value of " + name.Groups[1].Value + " is missing or not closed.";
                    return null;
                }

                var target = new TestExpectation();
                string literalProblem;
                if (!ParseLiteral(literal, target, out literalProblem))
                {
                    problem = name.Groups[1].Value + ": " + literalProblem;
                    return null;
                }

                if (arguments.Any(a => string.Equals(a.Name, name.Groups[1].Value, StringComparison.OrdinalIgnoreCase)))
                {
                    problem = name.Groups[1].Value + " is given twice.";
                    return null;
                }

                arguments.Add(new ProcedureArgument { Name = name.Groups[1].Value, Value = target.IsNull ? null : target.Text });
                rest = rest.Substring(consumed).TrimStart();
                if (rest.StartsWith(",", StringComparison.Ordinal))
                {
                    rest = rest.Substring(1).TrimStart();
                    if (rest.Length == 0)
                    {
                        problem = "An argument is missing after the last comma.";
                        return null;
                    }
                }
                else if (rest.Length > 0)
                {
                    problem = "Separate the arguments with commas.";
                    return null;
                }
            }

            return arguments;
        }

        /// <summary>Length of the literal at the start of the text (a quoted string, or up to the next comma).</summary>
        private static int ReadLiteral(string text, out string literal)
        {
            literal = null;
            int start = 0;
            if (text.StartsWith("N'", StringComparison.OrdinalIgnoreCase))
            {
                start = 1;
            }

            if (start < text.Length && text[start] == '\'')
            {
                int i = start + 1;
                while (i < text.Length)
                {
                    if (text[i] == '\'')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '\'')
                        {
                            i += 2;
                            continue;
                        }

                        literal = text.Substring(0, i + 1);
                        return i + 1;
                    }

                    i++;
                }

                return 0;
            }

            // An unquoted value (number or NULL) ends at a comma or a space.
            int end = 0;
            while (end < text.Length && text[end] != ',' && !char.IsWhiteSpace(text[end]))
            {
                end++;
            }

            literal = text.Substring(0, end);
            return end;
        }

        private static bool ParseLiteral(string literal, TestExpectation target, out string problem)
        {
            problem = null;
            string unquoted;
            if (string.Equals(literal, "NULL", StringComparison.OrdinalIgnoreCase))
            {
                target.IsNull = true;
                return true;
            }

            if (TryUnquote(literal, out unquoted))
            {
                target.Text = unquoted;
                return true;
            }

            if (NumberLiteral.IsMatch(literal))
            {
                target.Text = literal;
                target.Number = decimal.Parse(literal, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                return true;
            }

            problem = "Write text and dates in quotes ('text'), numbers without quotes, or NULL.";
            return false;
        }

        private static bool TryUnquote(string literal, out string text)
        {
            text = null;
            string value = literal.StartsWith("N'", StringComparison.OrdinalIgnoreCase) ? literal.Substring(1) : literal;
            if (value.Length < 2 || value[0] != '\'' || value[value.Length - 1] != '\'')
            {
                return false;
            }

            string inner = value.Substring(1, value.Length - 2);
            if (inner.Replace("''", string.Empty).Contains("'"))
            {
                return false;
            }

            text = inner.Replace("''", "'");
            return true;
        }

        private static string NormalizeOperator(string op)
        {
            return op == "==" ? "=" : op == "<>" ? "!=" : op;
        }
    }

    /// <summary>What a batch did, for comparing with the expectations.</summary>
    public sealed class BatchObservation
    {
        public bool Succeeded { get; set; }
        public SqlServerMessage Error { get; set; }
        public IReadOnlyList<SqlServerMessage> Errors { get; set; } = new SqlServerMessage[0];
        public IReadOnlyList<SqlResultSetSample> ResultSets { get; set; } = new SqlResultSetSample[0];
        public int ResultSetCount { get; set; }
        public long? RowsAffected { get; set; }
        public IReadOnlyList<string> Messages { get; set; } = new string[0];
    }

    /// <summary>Compares expected and actual results of a batch.</summary>
    public static class TestExpectationEvaluator
    {
        /// <summary>
        /// Assertions for one batch. A batch must complete without an error unless an "@expect error" says otherwise. When
        /// the batch fails unexpectedly, only that failure is reported.
        /// </summary>
        public static IReadOnlyList<AssertionResult> Evaluate(IReadOnlyList<TestExpectation> expectations, BatchObservation observed, int batchLine)
        {
            var results = new List<AssertionResult>();
            List<TestExpectation> errors = expectations.Where(e => e.Kind == ExpectationKind.Error).ToList();
            if (errors.Count > 0)
            {
                foreach (TestExpectation expectation in errors)
                {
                    bool numberMatches = !expectation.Number.HasValue || observed.Errors.Any(e => e.Severity > 10 && e.Number == (int)expectation.Number.Value);
                    results.Add(new AssertionResult
                    {
                        Passed = !observed.Succeeded && numberMatches,
                        Description = "@expect " + expectation.Source,
                        Expected = expectation.Number.HasValue ? "error " + expectation.Number.Value.ToString(CultureInfo.InvariantCulture) : "an error",
                        Actual = observed.Succeeded ? "no error" : DescribeError(observed.Error),
                        Line = expectation.Line
                    });
                }

                return results;
            }

            if (!observed.Succeeded)
            {
                results.Add(new AssertionResult
                {
                    Passed = false,
                    Description = "The batch completes without an error",
                    Expected = "no error",
                    Actual = DescribeError(observed.Error),
                    Line = observed.Error != null && observed.Error.LineNumber > 0 ? batchLine + observed.Error.LineNumber - 1 : batchLine
                });
                return results;
            }

            SqlResultSetSample last = observed.ResultSets.Count > 0 ? observed.ResultSets[observed.ResultSets.Count - 1] : null;
            foreach (TestExpectation expectation in expectations)
            {
                var result = new AssertionResult { Description = "@expect " + expectation.Source, Line = expectation.Line };
                switch (expectation.Kind)
                {
                    case ExpectationKind.NoError:
                        result.Passed = true;
                        result.Expected = result.Actual = "no error";
                        break;
                    case ExpectationKind.Rows:
                        result.Expected = "rows " + expectation.Operator + " " + Number(expectation.Number);
                        if (last == null)
                        {
                            result.Actual = "no result set";
                        }
                        else
                        {
                            result.Actual = "rows = " + last.RowCount.ToString(CultureInfo.InvariantCulture);
                            result.Passed = Compare(last.RowCount, expectation.Operator, expectation.Number.Value);
                        }

                        break;
                    case ExpectationKind.Affected:
                        result.Expected = "rows affected " + expectation.Operator + " " + Number(expectation.Number);
                        if (!observed.RowsAffected.HasValue)
                        {
                            result.Actual = "not reported (SET NOCOUNT ON, or no INSERT/UPDATE/DELETE/MERGE)";
                        }
                        else
                        {
                            result.Actual = "rows affected = " + observed.RowsAffected.Value.ToString(CultureInfo.InvariantCulture);
                            result.Passed = Compare(observed.RowsAffected.Value, expectation.Operator, expectation.Number.Value);
                        }

                        break;
                    case ExpectationKind.ResultSets:
                        result.Expected = "result sets " + expectation.Operator + " " + Number(expectation.Number);
                        result.Actual = "result sets = " + observed.ResultSetCount.ToString(CultureInfo.InvariantCulture);
                        result.Passed = Compare(observed.ResultSetCount, expectation.Operator, expectation.Number.Value);
                        break;
                    case ExpectationKind.Value:
                        result.Expected = "value " + expectation.Operator + " " + (expectation.IsNull ? "NULL" : expectation.Number.HasValue ? expectation.Text : "'" + expectation.Text + "'");
                        if (last == null || last.Rows.Count == 0 || last.Columns.Count == 0)
                        {
                            result.Actual = last == null ? "no result set" : "no rows";
                        }
                        else
                        {
                            string actual = last.Rows[0][0];
                            result.Actual = actual == null ? "NULL" : "'" + actual + "'";
                            result.Passed = CompareValue(actual, expectation);
                        }

                        break;
                    case ExpectationKind.Columns:
                        result.Expected = "columns " + string.Join(", ", expectation.Columns);
                        result.Actual = last == null ? "no result set" : "columns " + string.Join(", ", last.Columns);
                        result.Passed = last != null && last.Columns.Count == expectation.Columns.Count
                                        && last.Columns.Zip(expectation.Columns, (a, b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase)).All(x => x);
                        break;
                    case ExpectationKind.Message:
                        result.Expected = "a message containing '" + expectation.Text + "'";
                        string found = observed.Messages.FirstOrDefault(m => m != null && m.IndexOf(expectation.Text ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0);
                        result.Passed = found != null;
                        result.Actual = found ?? (observed.Messages.Count == 0 ? "no messages" : observed.Messages.Count + " message(s), none matching");
                        break;
                }

                results.Add(result);
            }

            return results;
        }

        public static bool Compare(decimal actual, string op, decimal expected)
        {
            switch (op)
            {
                case "!=": return actual != expected;
                case "<": return actual < expected;
                case "<=": return actual <= expected;
                case ">": return actual > expected;
                case ">=": return actual >= expected;
                default: return actual == expected;
            }
        }

        /// <summary>NULL with = / !=; numbers numerically when both sides are numbers; otherwise exact (ordinal) text.</summary>
        public static bool CompareValue(string actual, TestExpectation expected)
        {
            if (expected.IsNull)
            {
                return expected.Operator == "!=" ? actual != null : actual == null;
            }

            if (actual == null)
            {
                return expected.Operator == "!=";
            }

            decimal number;
            if (expected.Number.HasValue && decimal.TryParse(actual, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                return Compare(number, expected.Operator, expected.Number.Value);
            }

            int comparison = string.CompareOrdinal(actual, expected.Text);
            return Compare(comparison, expected.Operator, 0);
        }

        public static string DescribeError(SqlServerMessage error)
        {
            if (error == null)
            {
                return "an error";
            }

            var text = new StringBuilder();
            if (error.Number != 0)
            {
                text.Append("error ").Append(error.Number.ToString(CultureInfo.InvariantCulture)).Append(": ");
            }

            text.Append(error.Message);
            return text.ToString();
        }

        private static string Number(decimal? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "?";
        }
    }
}
