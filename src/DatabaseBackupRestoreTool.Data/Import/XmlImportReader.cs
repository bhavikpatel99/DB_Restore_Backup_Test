using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>
    /// XML: each occurrence of the record element (for example &lt;Customer&gt;) is a record. Its attributes and child
    /// elements are the columns; nested elements get dotted names ("Address.City"). An element with xsi:nil="true" is
    /// no value; a missing element is no value; an empty element is empty text.
    /// The file is streamed (several passes): any size. DTDs and external entities are refused.
    /// </summary>
    public sealed class XmlImportReader : ImportRowReaderBase
    {
        private const string XsiNamespace = "http://www.w3.org/2001/XMLSchema-instance";
        private const int MaxFlattenDepth = 3;

        private readonly string _filePath;
        private readonly string _recordName;
        private readonly int _recordDepth;
        private readonly Dictionary<string, int> _columnIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        private XmlReader _reader;
        private bool _repeatedWarned;
        private int _currentLine;

        public XmlImportReader(ImportFileOptions options)
            : base(options)
        {
            _filePath = options.FilePath;
            Dictionary<string, Candidate> candidates = Scan();
            Choices = candidates.Values.OrderByDescending(c => c.Count).ThenBy(c => c.Depth).Select(c => c.Name).ToArray();

            string wanted = string.IsNullOrWhiteSpace(options.XmlRowElement) ? null : options.XmlRowElement.Trim();
            Candidate chosen;
            if (wanted != null)
            {
                if (!candidates.TryGetValue(wanted, out chosen))
                {
                    chosen = FindDeeper(wanted);
                    if (chosen == null)
                    {
                        throw new ImportFileException("The XML file has no element named '" + wanted + "'.");
                    }
                }
            }
            else
            {
                chosen = candidates.Values.OrderByDescending(c => c.Count).ThenBy(c => c.Depth).FirstOrDefault();
                if (chosen == null)
                {
                    throw new ImportFileException("The XML file contains no records: the root element has no child elements.");
                }
            }

            _recordName = chosen.Name;
            _recordDepth = chosen.Depth;
            EffectiveOptions.XmlRowElement = _recordName;

            var names = new List<string>();
            using (XmlReader reader = CreateReader())
            {
                foreach (XElement record in Records(reader))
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
            }

            Columns = names.Select((n, i) => new ImportSourceColumn(i, n)).ToArray();
            _reader = CreateReader();
            _records = Records(_reader).GetEnumerator();
        }

        private readonly IEnumerator<XElement> _records;

        public override bool Read()
        {
            if (!_records.MoveNext())
            {
                Values = null;
                return false;
            }

            RowNumber++;
            Location = "record " + RowNumber.ToString(CultureInfo.InvariantCulture) + (_currentLine > 0 ? " (line " + _currentLine.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty);
            Problem = null;
            var values = new object[Columns.Count];
            foreach (KeyValuePair<string, object> value in Flatten(_records.Current))
            {
                int index;
                if (_columnIndex.TryGetValue(value.Key, out index))
                {
                    values[index] = value.Value;
                }
            }

            Values = values;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _records?.Dispose();
                _reader?.Dispose();
            }
        }

        private XmlReader CreateReader()
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                CloseInput = true
            };
            try
            {
                return XmlReader.Create(new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16), settings);
            }
            catch (XmlException ex)
            {
                throw new ImportFileException("The file is not valid XML: " + ex.Message, ex);
            }
        }

        /// <summary>Counts the elements at depth 1 and 2 (children and grandchildren of the root).</summary>
        private Dictionary<string, Candidate> Scan()
        {
            var counts = new Dictionary<string, Candidate>(StringComparer.Ordinal);
            try
            {
                using (XmlReader reader = CreateReader())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType != XmlNodeType.Element || reader.Depth < 1 || reader.Depth > 2)
                        {
                            continue;
                        }

                        Candidate candidate;
                        if (!counts.TryGetValue(reader.LocalName, out candidate))
                        {
                            candidate = new Candidate { Name = reader.LocalName, Depth = reader.Depth };
                            counts[reader.LocalName] = candidate;
                        }

                        if (candidate.Depth == reader.Depth)
                        {
                            candidate.Count++;
                        }
                    }
                }
            }
            catch (XmlException ex)
            {
                throw new ImportFileException("The file is not valid XML: " + ex.Message, ex);
            }

            // A single wrapper element at depth 1 (for example <Customers> around the records) is not a record.
            foreach (Candidate wrapper in counts.Values.Where(c => c.Depth == 1 && c.Count == 1).ToArray())
            {
                if (counts.Values.Any(c => c.Depth == 2 && c.Count > 1))
                {
                    counts.Remove(wrapper.Name);
                }
            }

            return counts;
        }

        private Candidate FindDeeper(string name)
        {
            try
            {
                using (XmlReader reader = CreateReader())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.LocalName == name)
                        {
                            return new Candidate { Name = name, Depth = reader.Depth, Count = 1 };
                        }
                    }
                }
            }
            catch (XmlException ex)
            {
                throw new ImportFileException("The file is not valid XML: " + ex.Message, ex);
            }

            return null;
        }

        private IEnumerable<XElement> Records(XmlReader reader)
        {
            reader.MoveToContent();
            while (!reader.EOF)
            {
                XElement record = null;
                try
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.Depth == _recordDepth && reader.LocalName == _recordName)
                    {
                        var lineInfo = reader as IXmlLineInfo;
                        _currentLine = lineInfo != null && lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0;
                        record = (XElement)XNode.ReadFrom(reader);
                    }
                    else
                    {
                        reader.Read();
                    }
                }
                catch (XmlException ex)
                {
                    throw new ImportFileException("The file is not valid XML: " + ex.Message, ex);
                }

                if (record != null)
                {
                    yield return record;
                }
            }
        }

        private IEnumerable<KeyValuePair<string, object>> Flatten(XElement record)
        {
            var values = new List<KeyValuePair<string, object>>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (!record.HasElements && !record.Attributes().Any(IsDataAttribute))
            {
                values.Add(new KeyValuePair<string, object>("Value", IsNil(record) ? null : record.Value));
                return values;
            }

            Flatten(record, string.Empty, values, seen, 0);
            return values;
        }

        private void Flatten(XElement element, string prefix, List<KeyValuePair<string, object>> values, HashSet<string> seen, int depth)
        {
            foreach (XAttribute attribute in element.Attributes().Where(IsDataAttribute))
            {
                Add(prefix + XmlConvert.DecodeName(attribute.Name.LocalName), attribute.Value, values, seen);
            }

            foreach (XElement child in element.Elements())
            {
                // Names such as Order_x0020_Date (XmlConvert-encoded, as the Data Export writes them) are decoded.
                string name = prefix + XmlConvert.DecodeName(child.Name.LocalName);
                if ((child.HasElements || child.Attributes().Any(IsDataAttribute)) && depth < MaxFlattenDepth)
                {
                    Flatten(child, name + ".", values, seen, depth + 1);
                }
                else if (child.HasElements)
                {
                    Add(name, string.Concat(child.Nodes().Select(n => n.ToString())), values, seen);
                }
                else
                {
                    Add(name, IsNil(child) ? null : child.Value, values, seen);
                }
            }
        }

        private void Add(string name, object value, List<KeyValuePair<string, object>> values, HashSet<string> seen)
        {
            if (!seen.Add(name))
            {
                if (!_repeatedWarned)
                {
                    _repeatedWarned = true;
                    AddWarning("Some records repeat an element (for example '" + name + "'); only the first occurrence is imported.");
                }

                return;
            }

            values.Add(new KeyValuePair<string, object>(name, value));
        }

        private static bool IsDataAttribute(XAttribute attribute)
        {
            return !attribute.IsNamespaceDeclaration && attribute.Name.NamespaceName != XsiNamespace;
        }

        private static bool IsNil(XElement element)
        {
            XAttribute nil = element.Attribute(XName.Get("nil", XsiNamespace));
            return nil != null && (nil.Value == "true" || nil.Value == "1");
        }

        private sealed class Candidate
        {
            public string Name { get; set; }

            public int Depth { get; set; }

            public int Count { get; set; }
        }
    }
}
