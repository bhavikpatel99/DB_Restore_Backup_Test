using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>
    /// JSON: an array of objects, either the whole document or found at a path such as "data.items". Each object is a
    /// record; nested objects become columns with dotted names ("address.city"); arrays are kept as JSON text. Numbers
    /// keep their exact value (long, decimal or double), true/false are booleans, null is no value.
    /// The document is parsed in memory, so the file size is limited to <see cref="MaxFileBytes"/>.
    /// </summary>
    public sealed class JsonImportReader : ImportRowReaderBase
    {
        public const long MaxFileBytes = 256L * 1024 * 1024;
        public const string RootPath = "$";
        private const int MaxFlattenDepth = 5;

        private readonly JsonDocument _document;
        private readonly List<JsonElement> _records = new List<JsonElement>();
        private readonly Dictionary<string, int> _columnIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _position = -1;

        public JsonImportReader(ImportFileOptions options)
            : base(options)
        {
            var info = new FileInfo(options.FilePath);
            if (info.Length > MaxFileBytes)
            {
                throw new ImportFileException("The JSON file is larger than " + (MaxFileBytes / (1024 * 1024)) + " MB. Split it, or convert it to CSV for very large imports.");
            }

            try
            {
                using (var stream = new FileStream(options.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16))
                {
                    _document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 64 });
                }
            }
            catch (JsonException ex)
            {
                throw new ImportFileException("The file is not valid JSON: " + ex.Message, ex);
            }

            var candidates = new List<string>();
            CollectArrays(_document.RootElement, RootPath, candidates, 0);
            Choices = candidates;

            string path = string.IsNullOrWhiteSpace(options.JsonArrayPath) ? null : options.JsonArrayPath.Trim();
            JsonElement records;
            if (path != null)
            {
                if (!TryNavigate(_document.RootElement, path, out records) || records.ValueKind != JsonValueKind.Array)
                {
                    throw new ImportFileException("The JSON path '" + path + "' does not lead to an array." + (candidates.Count > 0 ? " Arrays of records: " + string.Join(", ", candidates) + "." : string.Empty));
                }
            }
            else if (candidates.Count > 0)
            {
                path = candidates[0];
                TryNavigate(_document.RootElement, path, out records);
            }
            else if (_document.RootElement.ValueKind == JsonValueKind.Array || _document.RootElement.ValueKind == JsonValueKind.Object)
            {
                path = RootPath;
                records = _document.RootElement;
            }
            else
            {
                throw new ImportFileException("The JSON document contains no records (an array of objects is expected).");
            }

            EffectiveOptions.JsonArrayPath = path;
            if (records.ValueKind == JsonValueKind.Array)
            {
                _records.AddRange(records.EnumerateArray());
            }
            else
            {
                _records.Add(records);
                AddWarning("The JSON document is a single object; it is imported as one record.");
            }

            var names = new List<string>();
            foreach (JsonElement record in _records)
            {
                foreach (KeyValuePair<string, object> value in Flatten(record))
                {
                    if (!_columnIndex.ContainsKey(value.Key))
                    {
                        _columnIndex[value.Key] = names.Count;
                        names.Add(value.Key);
                    }
                }
            }

            Columns = names.Select((n, i) => new ImportSourceColumn(i, n)).ToArray();
        }

        public override bool Read()
        {
            _position++;
            if (_position >= _records.Count)
            {
                Values = null;
                return false;
            }

            RowNumber = _position + 1;
            Location = "record " + RowNumber.ToString(CultureInfo.InvariantCulture);
            Problem = null;
            var values = new object[Columns.Count];
            foreach (KeyValuePair<string, object> value in Flatten(_records[_position]))
            {
                values[_columnIndex[value.Key]] = value.Value;
            }

            Values = values;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _document != null)
            {
                _document.Dispose();
            }
        }

        /// <summary>Paths of arrays that contain objects, the root first, then breadth-first.</summary>
        private static void CollectArrays(JsonElement element, string path, List<string> found, int depth)
        {
            if (depth > 6)
            {
                return;
            }

            if (element.ValueKind == JsonValueKind.Array)
            {
                if (element.EnumerateArray().Any(e => e.ValueKind == JsonValueKind.Object))
                {
                    found.Add(path);
                }

                return;
            }

            if (element.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (JsonProperty property in element.EnumerateObject())
            {
                CollectArrays(property.Value, path == RootPath ? property.Name : path + "." + property.Name, found, depth + 1);
            }
        }

        private static bool TryNavigate(JsonElement root, string path, out JsonElement result)
        {
            result = root;
            if (path == RootPath || path.Length == 0)
            {
                return true;
            }

            foreach (string segment in path.Split('.'))
            {
                int index;
                if (result.ValueKind == JsonValueKind.Object && result.TryGetProperty(segment, out JsonElement child))
                {
                    result = child;
                }
                else if (result.ValueKind == JsonValueKind.Array && int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out index) && index < result.GetArrayLength())
                {
                    result = result[index];
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private static IEnumerable<KeyValuePair<string, object>> Flatten(JsonElement record)
        {
            if (record.ValueKind != JsonValueKind.Object)
            {
                return new[] { new KeyValuePair<string, object>("Value", ToValue(record)) };
            }

            var values = new List<KeyValuePair<string, object>>();
            Flatten(record, string.Empty, values, 0);
            return values;
        }

        private static void Flatten(JsonElement element, string prefix, List<KeyValuePair<string, object>> values, int depth)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                string name = prefix + property.Name;
                if (property.Value.ValueKind == JsonValueKind.Object && depth < MaxFlattenDepth)
                {
                    Flatten(property.Value, name + ".", values, depth + 1);
                }
                else
                {
                    values.Add(new KeyValuePair<string, object>(name, ToValue(property.Value)));
                }
            }
        }

        private static bool IsZeroLiteral(string raw)
        {
            foreach (char c in raw)
            {
                if (c >= '1' && c <= '9')
                {
                    return false;
                }
            }

            return true;
        }

        internal static object ToValue(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return value.GetString();
                case JsonValueKind.Number:
                    long integer;
                    decimal number;
                    if (value.TryGetInt64(out integer))
                    {
                        return integer;
                    }

                    // A number with an exponent (1.5E-300) is a floating-point value: as decimal it would be rounded
                    // (to 0 below 1E-28) without an error. Plain numbers keep their exact decimal value.
                    string raw = value.GetRawText();
                    bool exponent = raw.IndexOf('e') >= 0 || raw.IndexOf('E') >= 0;
                    if (!exponent && value.TryGetDecimal(out number) && (number != 0m || IsZeroLiteral(raw)))
                    {
                        return number;
                    }

                    return value.GetDouble();
                case JsonValueKind.True:
                    return true;
                case JsonValueKind.False:
                    return false;
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return null;
                default:
                    return value.GetRawText();
            }
        }
    }
}
