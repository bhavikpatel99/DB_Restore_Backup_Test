using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// A JSON array with one object per row: column names as properties, numbers as JSON numbers (decimals exactly as
    /// stored, floats in round-trip form), bit as true/false, NULL as null, dates as ISO 8601 text and binary as "0x..."
    /// text. UTF-8 without BOM. Written with System.Text.Json's Utf8JsonWriter (streaming).
    /// </summary>
    public sealed class JsonExportWriter : IExportWriter
    {
        private readonly Stream _output;
        private readonly Utf8JsonWriter _writer;
        private ExportTableContext _table;
        private JsonEncodedText[] _names;
        private bool _hadTable;

        public JsonExportWriter(Stream output, ExportFileOptions options)
        {
            _output = Guard.NotNull(output, nameof(output));
            Guard.NotNull(options, nameof(options));
            _writer = new Utf8JsonWriter(output, new JsonWriterOptions
            {
                Indented = options.Indented,
                // Keeps letters of every language readable; the file is data, not HTML.
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
        }

        public IReadOnlyList<string> Warnings => new string[0];

        public void BeginTable(ExportTableContext table)
        {
            Guard.NotNull(table, nameof(table));
            if (_hadTable)
            {
                throw new InvalidOperationException("A JSON file holds one table.");
            }

            _hadTable = true;
            _table = table;
            _names = new JsonEncodedText[table.Columns.Count];
            for (int i = 0; i < _names.Length; i++)
            {
                _names[i] = JsonEncodedText.Encode(table.Columns[i].Name, JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
            }

            _writer.WriteStartArray();
        }

        public void WriteRow(object[] values)
        {
            _writer.WriteStartObject();
            for (int i = 0; i < values.Length; i++)
            {
                ExportColumn column = _table.Columns[i];
                object value = values[i];
                if (value == null || value is DBNull)
                {
                    _writer.WriteNull(_names[i]);
                }
                else if (value is bool)
                {
                    _writer.WriteBoolean(_names[i], (bool)value);
                }
                else if (value is byte || value is short || value is int || value is long)
                {
                    _writer.WriteNumber(_names[i], Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture));
                }
                else if (ExportValueText.IsNumber(value))
                {
                    // decimal, SqlDecimal, float and real: the exact invariant text is a valid JSON number.
                    _writer.WritePropertyName(_names[i]);
                    _writer.WriteRawValue(ExportValueText.ToText(value, column, 'T'), true);
                }
                else
                {
                    _writer.WriteString(_names[i], ExportValueText.ToText(value, column, 'T'));
                }
            }

            _writer.WriteEndObject();
            if (_writer.BytesPending > 65536)
            {
                _writer.Flush();
            }
        }

        public void EndTable(long rows)
        {
            _writer.WriteEndArray();
            _writer.Flush();
        }

        public void Complete()
        {
            _writer.Flush();
            _output.Flush();
        }

        public void Dispose()
        {
            _writer.Dispose();
            _output.Dispose();
        }
    }
}
