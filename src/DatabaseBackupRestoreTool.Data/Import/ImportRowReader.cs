using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>A file that cannot be read (or not with the chosen options). The message is meant for the user.</summary>
    public sealed class ImportFileException : Exception
    {
        public ImportFileException(string message)
            : base(message)
        {
        }

        public ImportFileException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// Values a reader returns besides null, strings and typed values: the SQL keyword DEFAULT, and expressions of an
    /// INSERT script that are not literal values (they are never evaluated).
    /// </summary>
    public sealed class ImportSpecialValue
    {
        public static readonly ImportSpecialValue Default = new ImportSpecialValue(null);

        private ImportSpecialValue(string expression)
        {
            Expression = expression;
        }

        /// <summary>The SQL text of an unsupported expression; null for <see cref="Default"/>.</summary>
        public string Expression { get; }

        public bool IsDefault => Expression == null;

        public static ImportSpecialValue Unsupported(string expression)
        {
            return new ImportSpecialValue(string.IsNullOrEmpty(expression) ? "?" : expression);
        }

        public override string ToString()
        {
            return IsDefault ? "DEFAULT" : Expression;
        }
    }

    /// <summary>
    /// Reads the records of an import file one at a time. Values are null (no value), strings (text formats), typed
    /// values where the format has types (Excel numbers, dates and booleans; JSON numbers and booleans; SQL literals) or
    /// an <see cref="ImportSpecialValue"/>.
    /// </summary>
    public interface IImportRowReader : IDisposable
    {
        IReadOnlyList<ImportSourceColumn> Columns { get; }

        /// <summary>Moves to the next record. False at the end of the file.</summary>
        bool Read();

        /// <summary>Values of the current record, one per column.</summary>
        object[] Values { get; }

        /// <summary>1-based number of the current record.</summary>
        long RowNumber { get; }

        /// <summary>Where the current record is in the file, for messages ("line 12", "row 13", "record 5").</summary>
        string Location { get; }

        /// <summary>A structural problem of the current record (for example too many fields), or null.</summary>
        string Problem { get; }

        /// <summary>Notes about the whole file (ignored statements, empty column names, ...).</summary>
        IReadOnlyList<string> Warnings { get; }

        /// <summary>The options with detected values filled in.</summary>
        ImportFileOptions EffectiveOptions { get; }

        /// <summary>Choices the file offers: sheets (Excel), record elements (XML), arrays (JSON), tables (SQL).</summary>
        IReadOnlyList<string> Choices { get; }
    }

    /// <summary>Shared state of the readers.</summary>
    public abstract class ImportRowReaderBase : IImportRowReader
    {
        private readonly List<string> _warnings = new List<string>();

        protected ImportRowReaderBase(ImportFileOptions options)
        {
            EffectiveOptions = options.Clone();
        }

        public IReadOnlyList<ImportSourceColumn> Columns { get; protected set; } = new ImportSourceColumn[0];

        public object[] Values { get; protected set; }

        public long RowNumber { get; protected set; }

        public string Location { get; protected set; }

        public string Problem { get; protected set; }

        public IReadOnlyList<string> Warnings => _warnings;

        public ImportFileOptions EffectiveOptions { get; }

        public IReadOnlyList<string> Choices { get; protected set; } = new string[0];

        public abstract bool Read();

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
        }

        protected void AddWarning(string warning)
        {
            if (_warnings.Count < 50 && !_warnings.Contains(warning))
            {
                _warnings.Add(warning);
            }
        }

        /// <summary>Column names from a header: blanks become Column{n}, duplicates get _2, _3 ...</summary>
        protected IReadOnlyList<ImportSourceColumn> BuildColumns(IReadOnlyList<string> names)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var columns = new List<ImportSourceColumn>();
            int blanks = 0;
            int duplicates = 0;
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i] == null ? string.Empty : names[i].Trim();
                if (name.Length == 0)
                {
                    name = "Column" + (i + 1).ToString(CultureInfo.InvariantCulture);
                    blanks++;
                }

                string unique = name;
                for (int n = 2; used.Contains(unique); n++)
                {
                    unique = name + "_" + n.ToString(CultureInfo.InvariantCulture);
                }

                if (unique != name)
                {
                    duplicates++;
                }

                used.Add(unique);
                columns.Add(new ImportSourceColumn(i, unique));
            }

            if (blanks > 0)
            {
                AddWarning(blanks + " column(s) without a name were named Column1, Column2, ... by position.");
            }

            if (duplicates > 0)
            {
                AddWarning(duplicates + " duplicate column name(s) were renamed with _2, _3, ...");
            }

            return columns;
        }

        protected static IReadOnlyList<ImportSourceColumn> PositionalColumns(int count)
        {
            return Enumerable.Range(0, count).Select(i => new ImportSourceColumn(i, "Column" + (i + 1).ToString(CultureInfo.InvariantCulture))).ToArray();
        }
    }
}
