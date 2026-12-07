using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Business.SqlText;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class SqlLexerTests
    {
        [TestCase("SELECT 1")]
        [TestCase("select N'it''s' AS [a]]b], \"q\"\"x\" FROM t -- c\r\n/* a /* nested */ b */ GO")]
        [TestCase("x = 'unterminated\nstring")]
        [TestCase("/* unterminated")]
        [TestCase("SELECT $12.50, 0x1F, 1.5E-3, .5, @a, @@ROWCOUNT, #t, ##g, a<>b, a!=b, a::b, $action ¤")]
        [TestCase("")]
        public void Tokens_cover_the_text_without_gaps(string text)
        {
            List<SqlToken> tokens = SqlLexer.Tokenize(text);

            int position = 0;
            var rebuilt = new StringBuilder();
            foreach (SqlToken token in tokens)
            {
                Assert.That(token.Start, Is.EqualTo(position));
                Assert.That(token.Length, Is.GreaterThan(0));
                rebuilt.Append(token.TextOf(text));
                position = token.End;
            }

            Assert.That(rebuilt.ToString(), Is.EqualTo(text));
        }

        [Test]
        public void Classifies_tokens()
        {
            const string text = "SELECT count(x), N'a''b', [c]]], 1.5, @v FROM dbo.t -- note\nWHERE d = date";
            List<SqlToken> tokens = SqlLexer.Significant(SqlLexer.Tokenize(text));
            var kinds = tokens.Select(t => t.TextOf(text) + ":" + t.Kind).ToList();

            Assert.That(kinds, Does.Contain("SELECT:Keyword"));
            Assert.That(kinds, Does.Contain("count:Function"));
            Assert.That(kinds, Does.Contain("N'a''b':String"));
            Assert.That(kinds, Does.Contain("1.5:Number"));
            Assert.That(kinds, Does.Contain("@v:Variable"));
            Assert.That(kinds, Does.Contain("dbo:Identifier"));
            Assert.That(kinds, Does.Contain("date:DataType"));
            Assert.That(SqlLexer.Tokenize(text).Any(t => t.Kind == SqlTokenKind.LineComment && t.TextOf(text) == "-- note"), Is.True);
        }

        [TestCase("GO", true)]
        [TestCase("  go 5  -- repeat", true)]
        [TestCase("GO;", false)]
        [TestCase("GOTO label", false)]
        [TestCase("SELECT 1 GO", false)]
        public void Recognises_batch_separator_lines(string line, bool expected)
        {
            List<SqlToken> tokens = SqlLexer.Tokenize("SELECT 1\n" + line + "\nSELECT 2");

            Assert.That(tokens.Any(t => t.Kind == SqlTokenKind.BatchSeparator), Is.EqualTo(expected));
        }

        [Test]
        public void Go_inside_a_comment_or_string_is_not_a_separator()
        {
            List<SqlToken> tokens = SqlLexer.Tokenize("SELECT '\nGO\n' /*\nGO\n*/");

            Assert.That(tokens.Any(t => t.Kind == SqlTokenKind.BatchSeparator), Is.False);
        }
    }

    [TestFixture]
    public class SqlFormatterTests
    {
        private static readonly string[] Samples =
        {
            "select a.Id, a.Name, count(*) as cnt, case when a.x > 1 then 'big' else 'small' end as size from dbo.Customers a inner join dbo.Orders o on o.CustomerId = a.Id left outer join dbo.X x on x.id=a.id where a.Active = 1 and (a.Region = 'EU' or a.Region='US') and a.d between 1 and 5 group by a.Id, a.Name having count(*) > -1 order by cnt desc;",
            "-- comment here\nupdate dbo.T set a = 1, b = @x where id in (select id from dbo.U where z = 2)",
            "if @x > 0 begin print 'yes'; delete from dbo.T where id = 1 end else begin print 'no' end\nGO\ncreate table dbo.Foo (Id int not null primary key, Name nvarchar(50) null, constraint ck check (Id > 0))",
            "begin try exec dbo.p @a = 1, @b = N'x' end try begin catch throw; end catch\nGO 2\ndeclare @t table (a int, b int); insert into @t (a, b) values (1, 2), (3, 4)",
            "select dbo.f(1), x/*c*/ from t with (nolock) where a=-1",
            "with cte as (select id, row_number() over (partition by g order by d desc) rn from t) select * from cte where rn = 1",
            "if exists(select 1 from sys.tables) print 'a' else if @x = 1 print 'b'",
            "grant select, insert, execute on schema::dbo to app",
            "create trigger tr on dbo.t after insert, update as begin set nocount on; select 1 end",
            "merge dbo.t as tgt using dbo.s as src on tgt.id = src.id when matched then update set tgt.a = src.a when not matched then insert (id, a) values (src.id, src.a) output $action, inserted.id;",
            "select*from t where a=-1 and b-1>2 and c=@a-@b and d = 'x''y' and e = N'z' and [f]]] = 1 -- trailing",
            "select 1 union all select 2 except select 3",
            "create procedure dbo.p @a int = 1, @b nvarchar(10) output as begin select @a end",
            "select x.a from t x cross apply (select top (1) * from u where u.id = x.id order by u.d) y",
            "alter table t add constraint fk foreign key (a) references u (id) on delete cascade on update set null",
            "begin tran; update t set a = 1 where b = 2; commit tran",
            "select cast(1 as int), convert(varchar(10), getdate(), 120), coalesce(a, b), identity(int, 1, 1) into #x from t",
            "select '\nmulti line string\n' as s /* block\ncomment */ from t",
            "select a--b\n-c, 1-- 2\n, 'x'+'y', N'a'+N'b', 1e5, 1. , .5e1, a.b.c.d, [a].[b], t.*, -(-1), ~1, @a+=1",
            "SELECT 1 GO\nSELECT 2\n  GO  \n\n\nselect 3",
            "select case when a = 1 then case b when 2 then 'x' end else 'y' end from t where c not between 1 and 2 and d is not null",
            "while @i < 10 begin set @i += 1; if @i = 5 break; end",
            "exec sp_executesql N'select @a', N'@a int', @a = 1; execute ('select 1')",
            "unclosed ( parens ( select 1",
            "end end ) ) begin",
            "select N'x' from t where a = $1.5 and b = 0xFF and c = 'a' collate Latin1_General_CS_AS",
            "select 1 as [select], 2 as \"from\", [group].[order] from [where]",
        };

        [Test]
        public void Formatting_keeps_every_significant_token_and_is_idempotent([Range(0, 26)] int index)
        {
            AssertFormatIsSafe(Samples[index]);
        }

        [Test]
        public void The_application_database_scripts_format_safely()
        {
            string folder = FindRepositoryFolder("database/ApplicationDatabase");
            if (folder == null)
            {
                Assert.Ignore("The repository database folder is not available.");
            }

            foreach (string file in Directory.GetFiles(folder, "*.sql"))
            {
                AssertFormatIsSafe(File.ReadAllText(file));
            }
        }

        [Test]
        public void Formats_clauses_on_their_own_lines()
        {
            string formatted = SqlFormatter.Format("select a, b from dbo.t where x = 1 and y = 2 order by a");

            Assert.That(formatted, Is.EqualTo("SELECT a,\n    b\nFROM dbo.t\nWHERE x = 1\n    AND y = 2\nORDER BY a"));
        }

        [Test]
        public void Indents_blocks_and_subqueries()
        {
            string formatted = SqlFormatter.Format("if 1=1 begin select 1 from t where id in (select id from u) end");

            Assert.That(formatted, Is.EqualTo("IF 1 = 1\nBEGIN\n    SELECT 1\n    FROM t\n    WHERE id IN (\n        SELECT id\n        FROM u\n    )\nEND"));
        }

        [Test]
        public void Only_reserved_keywords_change_case()
        {
            string formatted = SqlFormatter.Format("select date, count(*), MyCol, nocount from t");

            Assert.That(formatted, Does.StartWith("SELECT date,"));
            Assert.That(formatted, Does.Contain("count(*)"));
            Assert.That(formatted, Does.Contain("MyCol"));
            Assert.That(formatted, Does.Contain("nocount"));
            Assert.That(formatted, Does.Contain("FROM t"));
        }

        [Test]
        public void Line_comments_keep_their_own_line_end()
        {
            string formatted = SqlFormatter.Format("select a -- the a column\n, b from t");

            Assert.That(formatted, Does.Contain("-- the a column\n"));
            Assert.That(formatted.Split('\n').Single(l => l.Contains("--")).TrimEnd(), Does.EndWith("-- the a column"));
        }

        [Test]
        public void Keeps_crlf_line_breaks_and_the_final_line_break()
        {
            string formatted = SqlFormatter.Format("select 1 from t\r\n");

            Assert.That(formatted, Is.EqualTo("SELECT 1\r\nFROM t\r\n"));
        }

        [Test]
        public void Uppercase_keywords_changes_nothing_else()
        {
            const string text = "select  date,\n  count(*) -- select\nfrom t where n = 'select'";

            Assert.That(SqlFormatter.UppercaseKeywords(text), Is.EqualTo("SELECT  date,\n  count(*) -- select\nFROM t WHERE n = 'select'"));
        }

        [Test]
        public void Empty_and_blank_text_is_returned_unchanged()
        {
            Assert.That(SqlFormatter.Format(string.Empty), Is.EqualTo(string.Empty));
            Assert.That(SqlFormatter.Format("  \n "), Is.EqualTo("  \n "));
            Assert.That(SqlFormatter.Format(null), Is.EqualTo(string.Empty));
        }

        internal static void AssertFormatIsSafe(string text)
        {
            string formatted = SqlFormatter.Format(text);
            Assert.That(Signature(formatted), Is.EqualTo(Signature(text)), "Formatting changed the tokens of:\n" + text + "\n---\n" + formatted);
            Assert.That(SqlFormatter.Format(formatted), Is.EqualTo(formatted), "Formatting is not idempotent:\n" + formatted);
            Assert.That(Comments(formatted), Is.EqualTo(Comments(text)));
            Assert.That(Batches(formatted), Is.EqualTo(Batches(text)));
        }

        /// <summary>Significant tokens with their kinds; keywords compared without case.</summary>
        private static List<string> Signature(string text)
        {
            return SqlLexer.Significant(SqlLexer.Tokenize(text))
                .Select(t => t.Kind + ":" + (t.Kind == SqlTokenKind.Keyword ? t.TextOf(text).ToUpperInvariant() : t.Kind == SqlTokenKind.BatchSeparator ? t.TextOf(text).Trim().ToUpperInvariant() : t.TextOf(text)))
                .ToList();
        }

        private static List<string> Comments(string text)
        {
            return SqlLexer.Tokenize(text).Where(t => t.Kind == SqlTokenKind.LineComment || t.Kind == SqlTokenKind.BlockComment).Select(t => t.TextOf(text)).ToList();
        }

        private static int Batches(string text)
        {
            return SqlLexer.Tokenize(text).Count(t => t.Kind == SqlTokenKind.BatchSeparator);
        }

        internal static string FindRepositoryFolder(string relative)
        {
            string directory = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 8 && directory != null; i++)
            {
                string candidate = Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar));
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                directory = Path.GetDirectoryName(directory);
            }

            return null;
        }
    }

    [TestFixture]
    public class SqlEditingTests
    {
        [Test]
        public void Comments_selected_lines_at_the_smallest_indent()
        {
            const string text = "SELECT 1\n    a,\n\n  b\nFROM t";
            SqlEditResult result = SqlEditing.Comment(text, 10, 10);

            Assert.That(result.Text, Is.EqualTo("SELECT 1\n  --   a,\n\n  -- b\nFROM t"));
            Assert.That(result.Text.Substring(result.SelectionStart, result.SelectionLength), Is.EqualTo("  --   a,\n\n  -- b"));
        }

        [Test]
        public void Uncomment_reverses_comment()
        {
            const string text = "SELECT a,\n  b\nFROM t";
            SqlEditResult commented = SqlEditing.Comment(text, 0, text.Length);
            SqlEditResult uncommented = SqlEditing.Uncomment(commented.Text, 0, commented.Text.Length);

            Assert.That(commented.Text, Is.EqualTo("-- SELECT a,\n--   b\n-- FROM t"));
            Assert.That(uncommented.Text, Is.EqualTo(text));
        }

        [Test]
        public void Uncomment_leaves_lines_without_comments()
        {
            SqlEditResult result = SqlEditing.Uncomment("SELECT 1 -- x\n--y", 0, 16);

            Assert.That(result.Text, Is.EqualTo("SELECT 1 -- x\ny"));
        }

        [Test]
        public void A_selection_ending_at_a_line_start_does_not_include_that_line()
        {
            const string text = "a\nb\nc";
            SqlEditResult result = SqlEditing.Comment(text, 0, 2);

            Assert.That(result.Text, Is.EqualTo("-- a\nb\nc"));
        }

        [Test]
        public void Indents_and_outdents_lines()
        {
            const string text = "a\n  b\n\tc";
            SqlEditResult indented = SqlEditing.Indent(text, 0, text.Length, false);
            SqlEditResult outdented = SqlEditing.Indent(text, 0, text.Length, true);

            Assert.That(indented.Text, Is.EqualTo("    a\n      b\n    \tc"));
            Assert.That(outdented.Text, Is.EqualTo("a\nb\nc"));
        }

        [TestCase("    SELECT 1", "    ")]
        [TestCase("  IF 1 = 1 BEGIN", "      ")]
        [TestCase("BEGIN TRY", "    ")]
        [TestCase("INSERT INTO t (", "    ")]
        [TestCase("SELECT 'BEGIN'", "")]
        [TestCase("SELECT 1 -- BEGIN", "")]
        public void Auto_indent_follows_the_current_line(string line, string expected)
        {
            Assert.That(SqlEditing.AutoIndent("x\n" + line, line.Length + 2), Is.EqualTo(expected));
        }

        [Test]
        public void Finds_with_case_and_whole_word_options()
        {
            const string text = "select Id, UserId, id FROM t";

            Assert.That(SqlEditing.Find(text, "id", 0, new SqlFindOptions()), Is.EqualTo(7));
            Assert.That(SqlEditing.Find(text, "id", 0, new SqlFindOptions { MatchCase = true }), Is.EqualTo(19));
            Assert.That(SqlEditing.Find(text, "Id", 8, new SqlFindOptions { WholeWord = true }), Is.EqualTo(19));
            Assert.That(SqlEditing.Find(text, "Id", 20, new SqlFindOptions { WholeWord = true }), Is.EqualTo(7), "wraps");
            Assert.That(SqlEditing.Find(text, "Id", 20, new SqlFindOptions { WholeWord = true, Wrap = false }), Is.EqualTo(-1));
            Assert.That(SqlEditing.Find(text, "id", 19, new SqlFindOptions { Backwards = true, WholeWord = true }), Is.EqualTo(7));
            Assert.That(SqlEditing.Find(text, "nothing", 0, new SqlFindOptions()), Is.EqualTo(-1));
        }

        [Test]
        public void Replaces_all_matches()
        {
            string result = SqlEditing.ReplaceAll("a.Id = b.ID and c.UserId = 1", "id", "Key", new SqlFindOptions { WholeWord = true }, out int count);

            Assert.That(result, Is.EqualTo("a.Key = b.Key and c.UserId = 1"));
            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void Finds_the_batch_at_the_caret()
        {
            const string text = "SELECT 1\nGO\nSELECT 2\nSELECT 3\n  go 2\nSELECT 4";

            Assert.That(Batch(text, 3), Is.EqualTo("SELECT 1\n"));
            Assert.That(Batch(text, 10), Is.EqualTo("SELECT 1\n"), "the GO line belongs to the batch before it");
            Assert.That(Batch(text, 15), Is.EqualTo("SELECT 2\nSELECT 3\n"));
            Assert.That(Batch(text, text.Length), Is.EqualTo("SELECT 4"));
            Assert.That(Batch("SELECT 1", 0), Is.EqualTo("SELECT 1"));
        }

        [Test]
        public void Converts_offsets_to_lines()
        {
            Assert.That(SqlEditing.LineOf("a\nb\nc", 4), Is.EqualTo(2));
            Assert.That(SqlEditing.LineOf("a\nb", 0), Is.EqualTo(0));
            Assert.That(SqlEditing.LineStartOf("ab\ncd", 4), Is.EqualTo(3));
        }

        private static string Batch(string text, int caret)
        {
            SqlTextRange range = SqlEditing.CurrentBatch(text, caret);
            return text.Substring(range.Start, range.Length);
        }
    }

    [TestFixture]
    public class SqlCompletionProviderTests
    {
        private static SqlCompletionCatalog Catalog()
        {
            return new SqlCompletionCatalog
            {
                DatabaseName = "Shop",
                Schemas = { "dbo", "sales" },
                Objects =
                {
                    new SqlCatalogObject { Schema = "dbo", Name = "Customers", Kind = SqlCatalogObjectKind.Table, Columns = { "CustomerId", "Name", "Order Count" } },
                    new SqlCatalogObject { Schema = "sales", Name = "Orders", Kind = SqlCatalogObjectKind.Table, Columns = { "OrderId", "CustomerId", "Total" } },
                    new SqlCatalogObject { Schema = "sales", Name = "usp_Report", Kind = SqlCatalogObjectKind.Procedure },
                    new SqlCatalogObject { Schema = "dbo", Name = "vCustomers", Kind = SqlCatalogObjectKind.View, Columns = { "Name" } },
                }
            };
        }

        private static SqlCompletionResult Complete(string textWithCaret)
        {
            int caret = textWithCaret.IndexOf('|');
            return SqlCompletionProvider.GetCompletions(textWithCaret.Remove(caret, 1), caret, Catalog());
        }

        [Test]
        public void Offers_keywords_objects_and_columns_of_referenced_tables()
        {
            SqlCompletionResult result = Complete("SELECT c| FROM dbo.Customers");
            var texts = result.Items.Select(i => i.InsertText).ToList();

            Assert.That(texts, Does.Contain("CustomerId"));
            Assert.That(texts, Does.Contain("Customers"));
            Assert.That(texts, Does.Contain("CASE"));
            Assert.That(texts.IndexOf("CustomerId"), Is.LessThan(texts.IndexOf("CASE")), "columns come first");
            Assert.That(result.ReplaceStart, Is.EqualTo(7));
            Assert.That(result.ReplaceLength, Is.EqualTo(1));
        }

        [Test]
        public void After_an_alias_offers_that_tables_columns()
        {
            SqlCompletionResult result = Complete("SELECT o.| FROM dbo.Customers c JOIN sales.Orders AS o ON o.CustomerId = c.CustomerId");

            Assert.That(result.Items.Select(i => i.InsertText), Is.EqualTo(new[] { "OrderId", "CustomerId", "Total" }));
            Assert.That(result.Items.All(i => i.Kind == SqlCompletionKind.Column), Is.True);
        }

        [Test]
        public void After_a_schema_offers_its_objects()
        {
            SqlCompletionResult result = Complete("EXEC sales.u|");

            Assert.That(result.Items.Select(i => i.InsertText), Is.EqualTo(new[] { "usp_Report" }));
            Assert.That(result.Items[0].Kind, Is.EqualTo(SqlCompletionKind.Procedure));
        }

        [Test]
        public void After_schema_and_table_offers_columns_quoted_when_needed()
        {
            SqlCompletionResult result = Complete("SELECT dbo.Customers.| FROM dbo.Customers");

            Assert.That(result.Items.Select(i => i.InsertText), Is.EqualTo(new[] { "CustomerId", "Name", "[Order Count]" }));
        }

        [Test]
        public void Offers_declared_variables()
        {
            SqlCompletionResult result = Complete("DECLARE @count int, @name sysname; SELECT @c|");

            Assert.That(result.Items.Select(i => i.InsertText), Is.EqualTo(new[] { "@count" }));
            Assert.That(result.ReplaceLength, Is.EqualTo(2));
        }

        [TestCase("SELECT 'c|' FROM dbo.Customers")]
        [TestCase("SELECT 1 -- c|")]
        [TestCase("SELECT 1 /* c| */")]
        public void Offers_nothing_inside_strings_and_comments(string text)
        {
            Assert.That(Complete(text).Items, Is.Empty);
        }

        [Test]
        public void Only_tables_of_the_current_batch_contribute_columns()
        {
            SqlCompletionResult result = Complete("SELECT * FROM sales.Orders\nGO\nSELECT T|");

            Assert.That(result.Items.Select(i => i.InsertText), Does.Not.Contain("Total"));
        }

        [TestCase("Name", "Name")]
        [TestCase("Order Count", "[Order Count]")]
        [TestCase("select", "[select]")]
        [TestCase("a]b", "[a]]b]")]
        [TestCase("1st", "[1st]")]
        public void Quotes_names_that_need_it(string name, string expected)
        {
            Assert.That(SqlCompletionProvider.Quote(name), Is.EqualTo(expected));
        }

        [Test]
        public void Never_offers_more_than_the_limit()
        {
            SqlCompletionCatalog catalog = Catalog();
            for (int i = 0; i < 500; i++)
            {
                catalog.Objects.Add(new SqlCatalogObject { Schema = "dbo", Name = "T" + i, Kind = SqlCatalogObjectKind.Table });
            }

            SqlCompletionResult result = SqlCompletionProvider.GetCompletions("SELECT ", 7, catalog);

            Assert.That(result.Items.Count, Is.EqualTo(SqlCompletionProvider.MaxItems));
        }
    }

    [TestFixture]
    public class SqlSecretMaskerTests
    {
        [TestCase("CREATE LOGIN app WITH PASSWORD = N'S3cret!x', CHECK_POLICY = ON", "S3cret!x")]
        [TestCase("ALTER LOGIN app WITH PASSWORD = 'n3w!Pass' OLD_PASSWORD = '0ld!Pass'", "n3w!Pass", "0ld!Pass")]
        [TestCase("CREATE LOGIN app WITH PASSWORD = 0x0200AABBCCDD HASHED", "0x0200AABBCCDD")]
        [TestCase("CREATE CREDENTIAL c WITH IDENTITY = 'user', SECRET = 'k3y-value'", "k3y-value")]
        [TestCase("CREATE MASTER KEY ENCRYPTION BY PASSWORD = 'Master!Key1'", "Master!Key1")]
        [TestCase("DECLARE @pwd nvarchar(128) = N'Var!Secret1'; SET @UserPassword = 'Set!Secret2'", "Var!Secret1", "Set!Secret2")]
        [TestCase("EXEC sp_addlogin 'app', 'Proc!Secret1', 'master'", "Proc!Secret1")]
        [TestCase("EXEC sys.sp_setapprole 'role', N'Role!Secret'", "Role!Secret")]
        [TestCase("EXEC dbo.Connect @ApiToken = 'tok-123456'", "tok-123456")]
        [TestCase("SELECT * FROM OPENROWSET('MSOLEDBSQL', 'Server=s;Uid=u;Pwd=Conn!Secret;', 'SELECT 1')", "Conn!Secret")]
        public void Masks_secrets(string sql, params string[] secrets)
        {
            string masked = SqlSecretMasker.Mask(sql);

            foreach (string secret in secrets)
            {
                Assert.That(masked, Does.Not.Contain(secret));
            }

            Assert.That(masked, Does.Contain("******"));
        }

        [TestCase("SELECT * FROM dbo.Users WHERE Name = 'alice' AND Role = 'admin'")]
        [TestCase("CREATE CREDENTIAL c WITH IDENTITY = 'user'")]
        [TestCase("UPDATE t SET Description = 'password reset' WHERE id = 1")]
        public void Leaves_ordinary_literals(string sql)
        {
            Assert.That(SqlSecretMasker.Mask(sql), Is.EqualTo(sql));
        }

        [Test]
        public void Stops_masking_procedure_arguments_at_the_next_statement()
        {
            string masked = SqlSecretMasker.Mask("EXEC sp_password 'old', 'new', 'u'; SELECT 'visible'");

            Assert.That(masked, Does.Contain("'visible'"));
            Assert.That(masked, Does.Not.Contain("'new'"));
        }
    }
}
