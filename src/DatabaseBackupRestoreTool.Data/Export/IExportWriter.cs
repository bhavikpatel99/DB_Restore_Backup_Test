using System;
using System.Collections.Generic;
using System.IO;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>One table as a writer receives it.</summary>
    public sealed class ExportTableContext
    {
        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public string Schema { get; set; }

        public string Name { get; set; }

        public string FullName => Schema + "." + Name;

        /// <summary>The exported columns, in the order of the values of each row.</summary>
        public IReadOnlyList<ExportColumn> Columns { get; set; } = new ExportColumn[0];

        /// <summary>SQL scripts: CREATE batches written before the rows (no GO lines), or null for data only.</summary>
        public IReadOnlyList<string> StructureBatches { get; set; }

        /// <summary>SQL scripts: foreign keys, written after all tables of the file.</summary>
        public IReadOnlyList<string> ForeignKeyBatches { get; set; }

        /// <summary>SQL scripts: what the structure script leaves out (written as comments).</summary>
        public IReadOnlyList<string> StructureNotes { get; set; }

        /// <summary>False for structure-only scripts.</summary>
        public bool IncludeData { get; set; } = true;

        /// <summary>A short description of the filter (column names and operators, never values), or null.</summary>
        public string FilterDescription { get; set; }

        public DateTime ExportedUtc { get; set; }
    }

    /// <summary>
    /// Writes exported tables to a stream. Call <see cref="BeginTable"/>, <see cref="WriteRow"/> for each row,
    /// <see cref="EndTable"/>, then <see cref="Complete"/> once after the last table. Writers that hold one table per file
    /// (CSV, JSON, XML) refuse a second table. The writer owns the stream and closes it when disposed.
    /// </summary>
    public interface IExportWriter : IDisposable
    {
        void BeginTable(ExportTableContext table);

        /// <summary>One value per column of the table (DBNull or null for NULL).</summary>
        void WriteRow(object[] values);

        void EndTable(long rows);

        void Complete();

        /// <summary>Things the user should know (values changed or written differently), one sentence each.</summary>
        IReadOnlyList<string> Warnings { get; }
    }

    /// <summary>Creates the writer of a format.</summary>
    public interface IExportWriterFactory
    {
        /// <summary>A writer of <paramref name="format"/> on <paramref name="output"/>; it closes the stream when disposed.</summary>
        IExportWriter Create(ExportFileFormat format, Stream output, ExportFileOptions options, string producer);
    }

    public sealed class ExportWriterFactory : IExportWriterFactory
    {
        public IExportWriter Create(ExportFileFormat format, Stream output, ExportFileOptions options, string producer)
        {
            switch (format)
            {
                case ExportFileFormat.Excel:
                    return new XlsxExportWriter(output, options, producer);
                case ExportFileFormat.Csv:
                    return new CsvExportWriter(output, options);
                case ExportFileFormat.Json:
                    return new JsonExportWriter(output, options);
                case ExportFileFormat.Xml:
                    return new XmlExportWriter(output, options);
                case ExportFileFormat.SqlInsert:
                    return new SqlInsertExportWriter(output, options, producer);
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
    }

    /// <summary>Collects warnings, each once, with a count.</summary>
    internal sealed class WarningCounter
    {
        private readonly Dictionary<string, long> _counts = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly List<string> _order = new List<string>();

        public void Add(string key)
        {
            long count;
            if (!_counts.TryGetValue(key, out count))
            {
                _order.Add(key);
            }

            _counts[key] = count + 1;
        }

        /// <summary>Each warning text with {0} replaced by its count.</summary>
        public IReadOnlyList<string> ToList()
        {
            var list = new List<string>();
            foreach (string key in _order)
            {
                list.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, key, _counts[key].ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
            }

            return list;
        }
    }
}
