using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Schema;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// A T-SQL script: optional CREATE statements, then INSERT ... VALUES statements with up to
    /// <see cref="ExportFileOptions.RowsPerInsert"/> rows each and a GO line after every
    /// <see cref="ExportFileOptions.StatementsPerBatch"/> statements; foreign keys at the end.
    /// <list type="bullet">
    /// <item>Values are literals from <see cref="SqlLiteralFormatter"/> (escaped, culture-independent); names are quoted.</item>
    /// <item>Computed, rowversion and generated columns are left out of the INSERT (SQL Server fills them).</item>
    /// <item>With <see cref="ExportFileOptions.KeepIdentityValues"/> the identity column is inserted between
    /// SET IDENTITY_INSERT ON and OFF; otherwise it is left out and the target generates new values.</item>
    /// </list>
    /// The script does not choose the database (no USE) and does not drop anything. The tool never runs it.
    /// UTF-8 with BOM, CRLF line ends.
    /// </summary>
    public sealed class SqlInsertExportWriter : IExportWriter
    {
        private readonly StreamWriter _writer;
        private readonly ExportFileOptions _options;
        private readonly string _producer;
        private readonly WarningCounter _warnings = new WarningCounter();
        private readonly List<string> _foreignKeys = new List<string>();
        private readonly StringBuilder _line = new StringBuilder(1024);

        private ExportTableContext _table;
        private int[] _insertColumns;
        private string _insertPrefix;
        private string _tableName;
        private bool _identityInsert;
        private bool _identityOn;
        private bool _headerWritten;
        private int _rowsInStatement;
        private int _statementsInBatch;

        public SqlInsertExportWriter(Stream output, ExportFileOptions options, string producer)
        {
            Guard.NotNull(output, nameof(output));
            _options = Guard.NotNull(options, nameof(options));
            _producer = string.IsNullOrEmpty(producer) ? "Database Backup Restore Tool" : producer;
            _writer = new StreamWriter(output, new UTF8Encoding(true), 65536) { NewLine = "\r\n" };
        }

        public IReadOnlyList<string> Warnings => _warnings.ToList();

        public void BeginTable(ExportTableContext table)
        {
            Guard.NotNull(table, nameof(table));
            if (_table != null)
            {
                throw new InvalidOperationException("End the previous table first.");
            }

            _table = table;
            if (!_headerWritten)
            {
                WriteHeader(table);
                _headerWritten = true;
            }

            _tableName = TableScriptGenerator.QuoteName(table.Schema, table.Name);
            _writer.WriteLine();
            _writer.WriteLine("-- ------------------------------------------------------------------------------");
            _writer.WriteLine("-- " + Comment(_tableName) + (table.IncludeData && table.FilterDescription != null ? "  (filtered: " + Comment(table.FilterDescription) + ")" : string.Empty));
            _writer.WriteLine("-- ------------------------------------------------------------------------------");

            if (table.StructureBatches != null)
            {
                foreach (string note in table.StructureNotes ?? new string[0])
                {
                    _writer.WriteLine("-- Note: " + Comment(note));
                }

                foreach (string batch in table.StructureBatches)
                {
                    _writer.WriteLine(batch);
                    _writer.WriteLine("GO");
                }
            }

            if (table.ForeignKeyBatches != null)
            {
                _foreignKeys.AddRange(table.ForeignKeyBatches);
            }

            var included = new List<int>();
            var left = new List<string>();
            for (int i = 0; i < table.Columns.Count; i++)
            {
                ExportColumn column = table.Columns[i];
                if (!column.CanInsert || (column.IsIdentity && !_options.KeepIdentityValues))
                {
                    left.Add(column.Name);
                    continue;
                }

                included.Add(i);
            }

            _insertColumns = included.ToArray();
            _identityInsert = _options.KeepIdentityValues && included.Any(i => table.Columns[i].IsIdentity);
            _insertPrefix = "INSERT INTO " + _tableName + " (" + string.Join(", ", included.Select(i => TableScriptGenerator.QuoteName(table.Columns[i].Name))) + ") VALUES";
            if (table.IncludeData && left.Count > 0)
            {
                _writer.WriteLine("-- Not inserted (filled by SQL Server" + (_options.KeepIdentityValues ? string.Empty : " or new identity values") + "): " + Comment(string.Join(", ", left)));
            }

            _rowsInStatement = 0;
            _statementsInBatch = 0;
            _identityOn = false;
        }

        public void WriteRow(object[] values)
        {
            if (_insertColumns.Length == 0)
            {
                return;
            }

            if (_rowsInStatement == 0)
            {
                if (_identityInsert && !_identityOn)
                {
                    _writer.WriteLine("SET IDENTITY_INSERT " + _tableName + " ON;");
                    _identityOn = true;
                }

                _writer.Write(_insertPrefix);
                _writer.Write("\r\n    ");
            }
            else
            {
                _writer.Write(",\r\n    ");
            }

            _line.Clear();
            _line.Append('(');
            for (int i = 0; i < _insertColumns.Length; i++)
            {
                if (i > 0)
                {
                    _line.Append(", ");
                }

                int ordinal = _insertColumns[i];
                bool safe;
                _line.Append(SqlLiteralFormatter.Format(values[ordinal], _table.Columns[ordinal], out safe));
                if (!safe)
                {
                    _warnings.Add("{0} text value(s) contain a line that starts with GO; they are written with NCHAR(13) and NCHAR(10) so the script is not split there (the Data Import module reads only plain literals and refuses these rows).");
                }
            }

            _line.Append(')');
            _writer.Write(_line.ToString());
            _rowsInStatement++;
            if (_rowsInStatement >= Math.Max(1, Math.Min(ExportFileOptions.MaxRowsPerInsert, _options.RowsPerInsert)))
            {
                EndStatement();
            }
        }

        public void EndTable(long rows)
        {
            if (_rowsInStatement > 0)
            {
                EndStatement();
            }

            if (_statementsInBatch > 0)
            {
                _writer.WriteLine("GO");
                _statementsInBatch = 0;
            }

            if (_identityOn)
            {
                _writer.WriteLine("SET IDENTITY_INSERT " + _tableName + " OFF;");
                _writer.WriteLine("GO");
                _identityOn = false;
            }

            if (_table.IncludeData)
            {
                _writer.WriteLine("-- " + rows.ToString("N0", CultureInfo.InvariantCulture) + " row(s) of " + Comment(_tableName) + ".");
            }

            _writer.Flush();
            _table = null;
        }

        public void Complete()
        {
            if (_foreignKeys.Count > 0)
            {
                _writer.WriteLine();
                _writer.WriteLine("-- ------------------------------------------------------------------------------");
                _writer.WriteLine("-- Foreign keys (added only when the referenced table exists)");
                _writer.WriteLine("-- ------------------------------------------------------------------------------");
                foreach (string batch in _foreignKeys)
                {
                    _writer.WriteLine(batch);
                    _writer.WriteLine("GO");
                }
            }

            _writer.WriteLine();
            _writer.WriteLine("-- End of script.");
            _writer.Flush();
        }

        public void Dispose()
        {
            _writer.Dispose();
        }

        private void EndStatement()
        {
            _writer.WriteLine(";");
            _rowsInStatement = 0;
            _statementsInBatch++;
            if (_statementsInBatch >= Math.Max(1, _options.StatementsPerBatch))
            {
                _writer.WriteLine("GO");
                _statementsInBatch = 0;
            }
        }

        private void WriteHeader(ExportTableContext table)
        {
            _writer.WriteLine("/*");
            _writer.WriteLine("    Generated by " + Block(_producer));
            _writer.WriteLine("    Exported   : " + DateTime.SpecifyKind(table.ExportedUtc, DateTimeKind.Utc).ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture));
            _writer.WriteLine("    Source     : " + Block((table.ServerName ?? "?") + " / " + (table.DatabaseName ?? "?")));
            _writer.WriteLine();
            _writer.WriteLine("    Review this script before you run it, and run it against the intended database:");
            _writer.WriteLine("    it does not contain a USE statement. It never drops or changes existing objects;");
            _writer.WriteLine("    CREATE statements run only when the object does not exist yet.");
            _writer.WriteLine("*/");
            _writer.WriteLine("SET NOCOUNT ON;");
            _writer.WriteLine("-- The options SQL Server requires for filtered indexes, indexes on computed columns and xml or spatial");
            _writer.WriteLine("-- methods, set here because sqlcmd starts with QUOTED_IDENTIFIER OFF.");
            _writer.WriteLine("SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;");
            _writer.WriteLine("SET NUMERIC_ROUNDABORT OFF;");
            _writer.WriteLine("GO");
        }

        /// <summary>Text for a -- comment: one line.</summary>
        private static string Comment(string text)
        {
            return (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>Text inside the /* */ header: one line, and no end-of-comment marker.</summary>
        private static string Block(string text)
        {
            return Comment(text).Replace("*/", "* /").Replace("/*", "/ *");
        }
    }
}
