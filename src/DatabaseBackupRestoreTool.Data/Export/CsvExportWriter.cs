using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// CSV as RFC 4180: CRLF line ends, a field is quoted when it holds the delimiter, a quote, a line break or leading or
    /// trailing spaces, quotes are doubled. NULL is written as <see cref="ExportFileOptions.NullText"/> (empty by default)
    /// and an empty string as "" so that the two stay distinct.
    /// </summary>
    public sealed class CsvExportWriter : IExportWriter
    {
        private readonly StreamWriter _writer;
        private readonly ExportFileOptions _options;
        private readonly CountingEncoderFallback _fallback;
        private readonly WarningCounter _warnings = new WarningCounter();
        private ExportTableContext _table;
        private bool _hadTable;

        public CsvExportWriter(Stream output, ExportFileOptions options)
        {
            Guard.NotNull(output, nameof(output));
            _options = Guard.NotNull(options, nameof(options));
            _fallback = new CountingEncoderFallback();
            _writer = new StreamWriter(output, EncodingFor(options.EncodingName, _fallback), 65536) { NewLine = "\r\n" };
        }

        public IReadOnlyList<string> Warnings
        {
            get
            {
                var list = new List<string>(_warnings.ToList());
                if (_fallback.Count > 0)
                {
                    list.Add(_fallback.Count.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                             + " character(s) cannot be written in the chosen encoding and were replaced with '?'. Use UTF-8 to keep every character.");
                }

                return list;
            }
        }

        /// <summary>utf-8 (with BOM), utf-8-nobom, utf-16 or windows-1252.</summary>
        public static Encoding EncodingFor(string name, EncoderFallback fallback = null)
        {
            switch ((name ?? "utf-8").ToLowerInvariant())
            {
                case "utf-8-nobom":
                    return new UTF8Encoding(false);
                case "utf-16":
                    return new UnicodeEncoding(false, true);
                case "windows-1252":
                    return Encoding.GetEncoding(1252, fallback ?? EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
                default:
                    return new UTF8Encoding(true);
            }
        }

        public void BeginTable(ExportTableContext table)
        {
            Guard.NotNull(table, nameof(table));
            if (_hadTable)
            {
                throw new InvalidOperationException("A CSV file holds one table.");
            }

            _hadTable = true;
            _table = table;
            if (_options.IncludeHeaders)
            {
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    if (i > 0)
                    {
                        _writer.Write(_options.Delimiter);
                    }

                    WriteField(table.Columns[i].Name, false);
                }

                _writer.WriteLine();
            }
        }

        public void WriteRow(object[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    _writer.Write(_options.Delimiter);
                }

                object value = values[i];
                if (value == null || value is DBNull)
                {
                    _writer.Write(_options.NullText ?? string.Empty);
                    continue;
                }

                string text = ExportValueText.ToText(value, _table.Columns[i], ' ');
                bool isText = value is string;
                if (isText && _options.ProtectFormulas && text.Length > 0 && "=+-@\t\r".IndexOf(text[0]) >= 0)
                {
                    text = "'" + text;
                    _warnings.Add("{0} text value(s) that start with =, +, -, @ or a tab were prefixed with an apostrophe (formula protection).");
                }

                WriteField(text, isText && text.Length == 0);
            }

            _writer.WriteLine();
        }

        public void EndTable(long rows)
        {
            _writer.Flush();
        }

        public void Complete()
        {
            _writer.Flush();
        }

        public void Dispose()
        {
            _writer.Dispose();
        }

        private void WriteField(string text, bool forceQuotes)
        {
            bool quote = forceQuotes
                         || text.IndexOf(_options.Delimiter) >= 0
                         || text.IndexOf('"') >= 0
                         || text.IndexOf('\r') >= 0
                         || text.IndexOf('\n') >= 0
                         || (text.Length > 0 && (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[text.Length - 1])))
                         || (!string.IsNullOrEmpty(_options.NullText) && text == _options.NullText);
            if (!quote)
            {
                _writer.Write(text);
                return;
            }

            _writer.Write('"');
            _writer.Write(text.Replace("\"", "\"\""));
            _writer.Write('"');
        }

        /// <summary>Replaces characters the encoding cannot hold with '?' and counts them.</summary>
        private sealed class CountingEncoderFallback : EncoderFallback
        {
            public long Count;

            public override int MaxCharCount => 1;

            public override EncoderFallbackBuffer CreateFallbackBuffer()
            {
                return new Buffer(this);
            }

            private sealed class Buffer : EncoderFallbackBuffer
            {
                private readonly CountingEncoderFallback _owner;
                private int _remaining;

                public Buffer(CountingEncoderFallback owner)
                {
                    _owner = owner;
                }

                public override int Remaining => _remaining;

                public override bool Fallback(char charUnknown, int index)
                {
                    _owner.Count++;
                    _remaining = 1;
                    return true;
                }

                public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index)
                {
                    _owner.Count++;
                    _remaining = 1;
                    return true;
                }

                public override char GetNextChar()
                {
                    if (_remaining <= 0)
                    {
                        return '\0';
                    }

                    _remaining--;
                    return '?';
                }

                public override bool MovePrevious()
                {
                    if (_remaining >= 1)
                    {
                        return false;
                    }

                    _remaining++;
                    return true;
                }

                public override void Reset()
                {
                    _remaining = 0;
                }
            }
        }
    }
}
