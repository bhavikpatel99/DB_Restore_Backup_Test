using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>
    /// RFC 4180 CSV: fields in double quotes may contain the delimiter, line breaks and doubled quotes. The delimiter
    /// (comma, semicolon, tab or pipe) and the encoding (BOM, otherwise strict UTF-8, otherwise Windows-1252) are
    /// detected unless given. Values are returned as text. Streams the file: any size.
    /// </summary>
    public sealed class CsvImportReader : ImportRowReaderBase
    {
        private static readonly char[] CandidateDelimiters = { ',', ';', '\t', '|' };

        private readonly StreamReader _reader;
        private readonly char _delimiter;
        private readonly List<string> _fields = new List<string>();
        private readonly StringBuilder _field = new StringBuilder();
        private int _line = 1;
        private bool _end;

        public CsvImportReader(ImportFileOptions options)
            : base(options)
        {
            Encoding encoding = ResolveEncoding(options.FilePath, options.EncodingName);
            EffectiveOptions.EncodingName = encoding.WebName;
            _delimiter = options.Delimiter ?? DetectDelimiter(options.FilePath, encoding);
            EffectiveOptions.Delimiter = _delimiter;
            _reader = new StreamReader(options.FilePath, encoding, true, 1 << 16);

            int headerLine;
            if (!ReadRecord(out headerLine))
            {
                Columns = new ImportSourceColumn[0];
                _end = true;
                return;
            }

            if (options.HasHeaderRow)
            {
                Columns = BuildColumns(_fields.ToArray());
            }
            else
            {
                Columns = PositionalColumns(_fields.Count);
                _pending = _fields.ToArray();
                _pendingLine = headerLine;
            }
        }

        private string[] _pending;
        private int _pendingLine;

        public override bool Read()
        {
            if (_end)
            {
                return false;
            }

            string[] fields;
            int startLine;
            if (_pending != null)
            {
                fields = _pending;
                startLine = _pendingLine;
                _pending = null;
            }
            else
            {
                do
                {
                    if (!ReadRecord(out startLine))
                    {
                        _end = true;
                        Values = null;
                        return false;
                    }
                }
                while (_fields.Count == 1 && _fields[0].Length == 0);

                fields = _fields.ToArray();
            }

            RowNumber++;
            Location = "line " + startLine.ToString(CultureInfo.InvariantCulture);
            Problem = null;
            var values = new object[Columns.Count];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = i < fields.Length ? fields[i] : null;
            }

            if (fields.Length > Columns.Count && fields.Skip(Columns.Count).Any(f => f.Trim().Length > 0))
            {
                Problem = "The row has " + fields.Length + " values, but there are " + Columns.Count + " columns.";
            }
            else if (fields.Length < Columns.Count)
            {
                Problem = "The row has " + fields.Length + " value(s), but there are " + Columns.Count + " columns.";
            }

            Values = values;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _reader.Dispose();
            }
        }

        /// <summary>Reads one record into <see cref="_fields"/>. False at the end of the file.</summary>
        private bool ReadRecord(out int startLine)
        {
            _fields.Clear();
            _field.Clear();
            startLine = _line;
            int c = _reader.Read();
            if (c < 0)
            {
                return false;
            }

            bool quoted = false;
            bool fieldStarted = false;
            while (true)
            {
                if (c < 0)
                {
                    if (quoted)
                    {
                        throw new ImportFileException("A quoted field that starts on line " + startLine.ToString(CultureInfo.InvariantCulture)
                                                      + " is not closed before the end of the file.");
                    }

                    _fields.Add(_field.ToString());
                    return true;
                }

                char ch = (char)c;
                if (quoted)
                {
                    if (ch == '"')
                    {
                        if (_reader.Peek() == '"')
                        {
                            _reader.Read();
                            _field.Append('"');
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        if (ch == '\n')
                        {
                            _line++;
                        }

                        _field.Append(ch);
                    }
                }
                else if (ch == '"' && !fieldStarted)
                {
                    quoted = true;
                    fieldStarted = true;
                }
                else if (ch == _delimiter)
                {
                    _fields.Add(_field.ToString());
                    _field.Clear();
                    fieldStarted = false;
                }
                else if (ch == '\r' || ch == '\n')
                {
                    if (ch == '\r' && _reader.Peek() == '\n')
                    {
                        _reader.Read();
                    }

                    _line++;
                    _fields.Add(_field.ToString());
                    return true;
                }
                else
                {
                    // A quote inside an unquoted field is kept as text (lenient, like Excel).
                    _field.Append(ch);
                    fieldStarted = true;
                }

                c = _reader.Read();
            }
        }

        /// <summary>The named encoding, or: BOM, otherwise UTF-8 when the whole file is valid UTF-8, otherwise Windows-1252.</summary>
        internal static Encoding ResolveEncoding(string filePath, string encodingName)
        {
            if (!string.IsNullOrWhiteSpace(encodingName))
            {
                try
                {
                    return Encoding.GetEncoding(encodingName.Trim());
                }
                catch (ArgumentException)
                {
                    throw new ImportFileException("The encoding '" + encodingName + "' is not known on this computer.");
                }
            }

            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16))
            {
                var bom = new byte[4];
                int read = stream.Read(bom, 0, 4);
                if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
                {
                    return new UTF8Encoding(false);
                }

                if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
                {
                    return Encoding.Unicode;
                }

                if (read >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
                {
                    return Encoding.BigEndianUnicode;
                }

                stream.Position = 0;
                Decoder decoder = new UTF8Encoding(false, true).GetDecoder();
                var buffer = new byte[1 << 16];
                var chars = new char[(1 << 16) + 4];
                try
                {
                    int count;
                    while ((count = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        decoder.GetChars(buffer, 0, count, chars, 0, false);
                    }

                    decoder.GetChars(buffer, 0, 0, chars, 0, true);
                    return new UTF8Encoding(false);
                }
                catch (DecoderFallbackException)
                {
                    return Encoding.GetEncoding(1252);
                }
            }
        }

        /// <summary>The candidate delimiter that occurs most often (outside quotes) in the first line; comma when none does.</summary>
        internal static char DetectDelimiter(string filePath, Encoding encoding)
        {
            using (var reader = new StreamReader(filePath, encoding, true))
            {
                var counts = CandidateDelimiters.ToDictionary(d => d, d => 0);
                bool quoted = false;
                int c;
                int scanned = 0;
                while ((c = reader.Read()) >= 0 && scanned++ < 1 << 20)
                {
                    char ch = (char)c;
                    if (ch == '"')
                    {
                        quoted = !quoted;
                    }
                    else if (!quoted && (ch == '\r' || ch == '\n'))
                    {
                        if (counts.Values.Any(v => v > 0))
                        {
                            break;
                        }
                    }
                    else if (!quoted && counts.ContainsKey(ch))
                    {
                        counts[ch]++;
                    }
                }

                KeyValuePair<char, int> best = counts.OrderByDescending(p => p.Value).ThenBy(p => Array.IndexOf(CandidateDelimiters, p.Key)).First();
                return best.Value > 0 ? best.Key : ',';
            }
        }
    }
}
