using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Explorer;
using DatabaseBackupRestoreTool.Data.Export;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class ExplorerSqlTests
    {
        private static TableSchemaInfo Table()
        {
            return new TableSchemaInfo
            {
                Schema = "dbo",
                Name = "Odd]Name",
                Columns = new[]
                {
                    new TableColumnInfo { Ordinal = 1, Name = "Id", TypeName = "int", IsPrimaryKey = true },
                    new TableColumnInfo { Ordinal = 2, Name = "Name", TypeName = "nvarchar", MaxLength = 50, IsNullable = true },
                    new TableColumnInfo { Ordinal = 3, Name = "Notes", TypeName = "nvarchar", MaxLength = -1, IsNullable = true },
                    new TableColumnInfo { Ordinal = 4, Name = "Doc", TypeName = "xml", IsNullable = true },
                    new TableColumnInfo { Ordinal = 5, Name = "Place", TypeName = "geography", IsNullable = true },
                    new TableColumnInfo { Ordinal = 6, Name = "Code", TypeName = "char", MaxLength = 3, IsNullable = true },
                    new TableColumnInfo { Ordinal = 7, Name = "Amount", TypeName = "decimal", Precision = 10, Scale = 2, IsNullable = true }
                }
            };
        }

        [Test]
        public void Page_select_quotes_names_cuts_large_values_and_pages_with_parameters()
        {
            TableSchemaInfo table = Table();
            var query = new TablePageQuery { Table = table, KeyColumns = table.PrimaryKey, Offset = 400, PageSize = 200 };
            var parameters = new List<SqlParameter>();

            string sql = SqlTablePageReader.BuildSelect(query, null, parameters);

            Assert.That(sql, Does.StartWith("SELECT [Id], [Name], SUBSTRING([Notes], 1, 4001) AS [Notes], SUBSTRING(CONVERT(nvarchar(max), [Doc]), 1, 4001) AS [Doc], "
                                            + "SUBSTRING(CONVERT(nvarchar(max), [Place].ToString()), 1, 4001) AS [Place], [Code], [Amount] FROM [dbo].[Odd]]Name]"));
            Assert.That(sql, Does.EndWith(" ORDER BY [Id] ASC OFFSET @__offset ROWS FETCH NEXT @__take ROWS ONLY;"));
            Assert.That(parameters.Single(p => p.ParameterName == "@__offset").Value, Is.EqualTo(400L));
            Assert.That(parameters.Single(p => p.ParameterName == "@__take").Value, Is.EqualTo(201), "one extra row tells whether more rows follow");
        }

        [Test]
        public void Page_order_puts_user_sort_first_then_the_key_and_skips_unsortable_columns()
        {
            TableSchemaInfo table = Table();
            var query = new TablePageQuery
            {
                Table = table,
                KeyColumns = table.PrimaryKey,
                Order = new[] { new ExportOrder { Column = table.Find("Name"), Descending = true }, new ExportOrder { Column = table.Find("Doc") }, new ExportOrder { Column = table.Find("Id") } }
            };

            Assert.That(SqlTablePageReader.OrderBy(query), Is.EqualTo("[Name] DESC, [Id] ASC"));
            Assert.That(SqlTablePageReader.OrderBy(new TablePageQuery { Table = table }), Is.EqualTo("(SELECT NULL)"), "no key and no sort");
        }

        [Test]
        public void Search_is_a_parameterized_contains_on_text_columns_combined_with_filters()
        {
            TableSchemaInfo table = Table();
            var query = new TablePageQuery
            {
                Table = table,
                SearchText = "50%_[x]",
                Conditions = new[] { new ExportCondition { Column = table.Find("Amount"), Operator = ExportFilterOperator.GreaterThan, Value = 10m } }
            };
            var parameters = new List<SqlParameter>();

            string where = SqlTablePageReader.BuildWhere(query, parameters);

            Assert.That(where, Is.EqualTo("(([Amount] > @p0)) AND (([Name] LIKE @p1 ESCAPE N'\\') OR ([Notes] LIKE @p2 ESCAPE N'\\') OR ([Code] LIKE @p3 ESCAPE N'\\'))"));
            Assert.That(parameters[1].Value, Is.EqualTo("%50\\%\\_\\[x]%"));
            Assert.That(where, Does.Not.Contain("50"), "the search text is never part of the SQL text");
            Assert.That(parameters[3].SqlDbType, Is.EqualTo(System.Data.SqlDbType.VarChar));
        }

        [Test]
        public void Search_without_text_columns_matches_nothing()
        {
            var table = new TableSchemaInfo { Schema = "dbo", Name = "N", Columns = new[] { new TableColumnInfo { Name = "Id", TypeName = "int" } } };
            Assert.That(SqlTablePageReader.BuildWhere(new TablePageQuery { Table = table, SearchText = "a" }, new List<SqlParameter>()), Is.EqualTo("(1 = 0)"));
        }

        [Test]
        public void Values_past_the_limit_are_cut_and_flagged()
        {
            object text = new string('x', 4001);
            object bytes = new byte[4001];
            object small = "abc";

            Assert.That(SqlTablePageReader.Cut(ref text), Is.True);
            Assert.That(((string)text).Length, Is.EqualTo(4000));
            Assert.That(SqlTablePageReader.Cut(ref bytes), Is.True);
            Assert.That(((byte[])bytes).Length, Is.EqualTo(4000));
            Assert.That(SqlTablePageReader.Cut(ref small), Is.False);
            Assert.That(SqlTablePageReader.PageSize(0), Is.EqualTo(TableDataPage.DefaultPageSize));
            Assert.That(SqlTablePageReader.PageSize(1000000), Is.EqualTo(TableDataPage.MaxPageSize));
        }

        [Test]
        public void Update_uses_parameters_output_into_and_a_null_safe_match()
        {
            TableSchemaInfo table = Table();
            var change = new TableRowChange
            {
                Kind = TableRowChangeKind.Update,
                RowNumber = 3,
                Match = { new TableCellValue(table.Find("Id"), 7), new TableCellValue(table.Find("Name"), null) },
                Values = { new TableCellValue(table.Find("Name"), "Robert'); DROP TABLE x;--"), new TableCellValue(table.Find("Doc"), "<a/>") }
            };
            var parameters = new List<SqlParameter>();

            string sql = SqlTableEditor.BuildStatement(table, change, parameters);

            Assert.That(sql, Is.EqualTo("DECLARE @__rows TABLE (x int NOT NULL);\nUPDATE [dbo].[Odd]]Name] SET [Name] = @p0, [Doc] = @p1 OUTPUT 1 INTO @__rows (x) WHERE [Id] = @p2 AND [Name] IS NULL;\nSELECT COUNT(*) FROM @__rows;"));
            Assert.That(parameters[0].Value, Is.EqualTo("Robert'); DROP TABLE x;--"));
            Assert.That(parameters[1].SqlDbType, Is.EqualTo(System.Data.SqlDbType.Xml));
            Assert.That(parameters[2].SqlDbType, Is.EqualTo(System.Data.SqlDbType.Int));
        }

        [Test]
        public void Insert_and_delete_statements()
        {
            TableSchemaInfo table = Table();
            var parameters = new List<SqlParameter>();
            string insert = SqlTableEditor.BuildStatement(table, new TableRowChange
            {
                Kind = TableRowChangeKind.Insert,
                Values = { new TableCellValue(table.Find("Id"), 1), new TableCellValue(table.Find("Amount"), 2.5m) }
            }, parameters);
            Assert.That(insert, Does.Contain("INSERT INTO [dbo].[Odd]]Name] ([Id], [Amount]) OUTPUT 1 INTO @__rows (x) VALUES (@p0, @p1);"));
            Assert.That(parameters[1].Precision, Is.EqualTo(10));

            string defaults = SqlTableEditor.BuildStatement(table, new TableRowChange { Kind = TableRowChangeKind.Insert }, new List<SqlParameter>());
            Assert.That(defaults, Does.Contain("INSERT INTO [dbo].[Odd]]Name] OUTPUT 1 INTO @__rows (x) DEFAULT VALUES;"));

            string delete = SqlTableEditor.BuildStatement(table, new TableRowChange { Kind = TableRowChangeKind.Delete, Match = { new TableCellValue(table.Find("Id"), 9) } }, new List<SqlParameter>());
            Assert.That(delete, Does.Contain("DELETE FROM [dbo].[Odd]]Name] OUTPUT 1 INTO @__rows (x) WHERE [Id] = @p0;"));
        }

        [Test]
        public void Update_or_delete_without_a_match_is_never_built()
        {
            TableSchemaInfo table = Table();
            Assert.Throws<ArgumentException>(() => SqlTableEditor.BuildStatement(table, new TableRowChange { Kind = TableRowChangeKind.Delete }, new List<SqlParameter>()));
            Assert.Throws<ArgumentException>(() => SqlTableEditor.BuildStatement(table, new TableRowChange
            {
                Kind = TableRowChangeKind.Update,
                Values = { new TableCellValue(table.Find("Name"), "x") }
            }, new List<SqlParameter>()));
        }

        [Test]
        public void Predicate_builder_joins_conditions()
        {
            TableSchemaInfo table = Table();
            var parameters = new List<SqlParameter>();
            string predicate = ExportQueryBuilder.BuildPredicate(new[]
            {
                new ExportCondition { Column = table.Find("Id"), Operator = ExportFilterOperator.EqualTo, Value = 1 },
                new ExportCondition { Column = table.Find("Name"), Operator = ExportFilterOperator.IsNull }
            }, false, parameters);

            Assert.That(predicate, Is.EqualTo("(([Id] = @p0) OR ([Name] IS NULL))"));
            Assert.That(ExportQueryBuilder.BuildPredicate(new ExportCondition[0], true, parameters), Is.Null);
        }

        [Test]
        public void Catalog_helpers_describe_types_and_kinds()
        {
            Assert.That(SqlDatabaseBrowser.TypeText("nvarchar", 100, 0, 0), Is.EqualTo("nvarchar(50)"));
            Assert.That(SqlDatabaseBrowser.TypeText("varbinary", -1, 0, 0), Is.EqualTo("varbinary(max)"));
            Assert.That(SqlDatabaseBrowser.TypeText("decimal", 9, 18, 2), Is.EqualTo("decimal(18, 2)"));
            Assert.That(SqlDatabaseBrowser.TypeText("datetime2", 8, 27, 7), Is.EqualTo("datetime2(7)"));
            Assert.That(SqlDatabaseBrowser.KindOf("U"), Is.EqualTo(ExplorerObjectKind.Table));
            Assert.That(SqlDatabaseBrowser.KindOf("IF"), Is.EqualTo(ExplorerObjectKind.Function));
            Assert.That(SqlDatabaseBrowser.KindOf("PC"), Is.EqualTo(ExplorerObjectKind.Procedure));
            Assert.That(SqlDatabaseBrowser.KindOf("TR"), Is.EqualTo(ExplorerObjectKind.Trigger));
            Assert.That(SqlDatabaseBrowser.Describe("SQL_INLINE_TABLE_VALUED_FUNCTION"), Is.EqualTo("SQL inline table valued function"));
            Assert.That(SqlDatabaseBrowser.Describe("USER_TABLE"), Is.EqualTo("User table"));
        }

        [Test]
        public void Catalog_queries_take_values_only_as_parameters()
        {
            foreach (string sql in new[] { SqlDatabaseBrowser.ContentsQuery, SqlDatabaseBrowser.ObjectQuery, SqlDatabaseBrowser.TablePropertiesQuery, SqlDatabaseBrowser.ViewPropertiesQuery, SqlDatabaseBrowser.DatabaseTriggerQuery })
            {
                Assert.That(sql, Does.Not.Contain("{0}"));
                Assert.That(sql.Contains("@id") || sql.Contains("@max"), Is.True);
            }

            Assert.That(SqlDatabaseBrowser.ContentsQuery, Does.Contain("is_ms_shipped = 0"));
        }

        [Test]
        public void Page_model_reports_truncated_cells()
        {
            var page = new TableDataPage();
            page.Rows.Add(new object[] { 1, "x" });
            page.TruncatedCells.Add(new[] { false, true });
            page.Rows.Add(new object[] { 2, "y" });
            page.TruncatedCells.Add(null);

            Assert.That(page.IsTruncated(0, 1), Is.True);
            Assert.That(page.IsTruncated(0, 0), Is.False);
            Assert.That(page.IsTruncated(1, 1), Is.False);
            Assert.That(page.IsTruncated(5, 1), Is.False);
        }
    }
}
