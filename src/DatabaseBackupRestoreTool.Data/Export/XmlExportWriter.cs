using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// XML with a &lt;Table schema=".." name=".."&gt; root and one &lt;Row&gt; per row; each column is a child element
    /// (names encoded with XmlConvert, for example Order_x0020_Date). NULL is an empty element with xsi:nil="true".
    /// Text with characters that XML 1.0 cannot hold (control characters) is written as Base64 with encoding="base64".
    /// </summary>
    public sealed class XmlExportWriter : IExportWriter
    {
        public const string XsiNamespace = "http://www.w3.org/2001/XMLSchema-instance";

        private readonly XmlWriter _writer;
        private readonly WarningCounter _warnings = new WarningCounter();
        private ExportTableContext _table;
        private string[] _elementNames;
        private bool _hadTable;

        public XmlExportWriter(Stream output, ExportFileOptions options)
        {
            Guard.NotNull(output, nameof(output));
            Guard.NotNull(options, nameof(options));
            _writer = XmlWriter.Create(output, new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = options.Indented,
                IndentChars = "  ",
                NewLineChars = "\r\n",

                // Line breaks in values are written as character references (&#xD;), so CR LF is read back as CR LF:
                // XML readers turn a raw CR LF into LF.
                NewLineHandling = NewLineHandling.Entitize,
                CloseOutput = true
            });
        }

        public IReadOnlyList<string> Warnings => _warnings.ToList();

        public void BeginTable(ExportTableContext table)
        {
            Guard.NotNull(table, nameof(table));
            if (_hadTable)
            {
                throw new InvalidOperationException("An XML file holds one table.");
            }

            _hadTable = true;
            _table = table;
            _elementNames = new string[table.Columns.Count];
            for (int i = 0; i < table.Columns.Count; i++)
            {
                _elementNames[i] = XmlConvert.EncodeLocalName(table.Columns[i].Name);
            }

            _writer.WriteStartDocument();
            _writer.WriteStartElement("Table");
            _writer.WriteAttributeString("xmlns", "xsi", null, XsiNamespace);
            _writer.WriteAttributeString("database", Safe(table.DatabaseName ?? string.Empty));
            _writer.WriteAttributeString("schema", Safe(table.Schema));
            _writer.WriteAttributeString("name", Safe(table.Name));
            _writer.WriteAttributeString("exported", DateTime.SpecifyKind(table.ExportedUtc, DateTimeKind.Utc).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        }

        public void WriteRow(object[] values)
        {
            _writer.WriteStartElement("Row");
            for (int i = 0; i < values.Length; i++)
            {
                object value = values[i];
                _writer.WriteStartElement(_elementNames[i]);
                if (value == null || value is DBNull)
                {
                    _writer.WriteAttributeString("xsi", "nil", XsiNamespace, "true");
                }
                else
                {
                    string text = ExportValueText.ToText(value, _table.Columns[i], 'T');
                    if (IsXmlSafe(text))
                    {
                        _writer.WriteString(text);
                    }
                    else
                    {
                        _writer.WriteAttributeString("encoding", "base64");
                        _writer.WriteString(Convert.ToBase64String(Encoding.UTF8.GetBytes(text)));
                        _warnings.Add("{0} text value(s) contain characters that XML cannot hold; they were written as Base64 (UTF-8) with encoding=\"base64\".");
                    }
                }

                _writer.WriteEndElement();
            }

            _writer.WriteEndElement();
        }

        public void EndTable(long rows)
        {
            _writer.WriteEndElement();
            _writer.WriteEndDocument();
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

        internal static bool IsXmlSafe(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                        continue;
                    }

                    return false;
                }

                if (!XmlConvert.IsXmlChar(c))
                {
                    return false;
                }
            }

            return true;
        }

        private static string Safe(string text)
        {
            if (IsXmlSafe(text))
            {
                return text;
            }

            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                builder.Append(XmlConvert.IsXmlChar(c) ? c : '?');
            }

            return builder.ToString();
        }
    }
}
