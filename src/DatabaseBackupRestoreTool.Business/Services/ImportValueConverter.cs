using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Import;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public enum ImportValueKind
    {
        /// <summary>A value of the column's .NET type (see <see cref="SqlTableImporter.ClrType"/>).</summary>
        Value,

        /// <summary>No value: null, an empty cell, or empty text (for text columns only when empty text counts as empty).</summary>
        Empty,

        /// <summary>The SQL keyword DEFAULT (SQL INSERT scripts).</summary>
        Default,

        /// <summary>The value cannot be stored in the column; see the error.</summary>
        Error
    }

    /// <summary>The result of converting one value.</summary>
    public struct ImportValueResult
    {
        public ImportValueKind Kind;

        public object Value;

        /// <summary>Why the value is invalid (Kind = Error).</summary>
        public string Error;

        /// <summary>A note about a value that was accepted with a change (rounded, time of day dropped, ...).</summary>
        public string Warning;

        public static ImportValueResult Of(object value, string warning = null)
        {
            return new ImportValueResult { Kind = ImportValueKind.Value, Value = value, Warning = warning };
        }

        public static ImportValueResult Fail(string error)
        {
            return new ImportValueResult { Kind = ImportValueKind.Error, Error = error };
        }
    }

    /// <summary>
    /// Converts values read from an import file to the .NET type of a destination column, with the checks SQL Server
    /// would apply: ranges, lengths, decimal precision, dates within the type's range. Text is parsed with the chosen
    /// culture (ISO 8601 dates and invariant numbers are always accepted) and an optional exact date format. Rounding
    /// that SQL Server would also do (decimal scale, date to date-only) is accepted with a warning.
    /// </summary>
    public sealed class ImportValueConverter
    {
        private static readonly string[] IsoDateFormats =
        {
            "yyyy-MM-dd", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
            "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.FFFFFFF", "yyyyMMdd", "yyyyMMdd HH:mm:ss", "yyyyMMdd HH:mm:ss.FFFFFFF"
        };

        private static readonly string[] IsoOffsetFormats =
        {
            "yyyy-MM-ddTHH:mmK", "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
            "yyyy-MM-dd HH:mmK", "yyyy-MM-dd HH:mm:ssK", "yyyy-MM-dd HH:mm:ss.FFFFFFFK",
            "yyyy-MM-dd HH:mm zzz", "yyyy-MM-dd HH:mm:ss zzz", "yyyy-MM-dd HH:mm:ss.FFFFFFF zzz"
        };

        private static readonly Regex OffsetSuffix = new Regex(@"(Z|[+-]\d{2}:?\d{2})$", RegexOptions.CultureInvariant);
        private static readonly Regex HexText = new Regex("^0[xX]([0-9A-Fa-f]*)$", RegexOptions.CultureInvariant);

        private static readonly DateTime SqlDateTimeMin = new DateTime(1753, 1, 1);
        private static readonly DateTime SmallDateTimeMin = new DateTime(1900, 1, 1);
        private static readonly DateTime SmallDateTimeMax = new DateTime(2079, 6, 6, 23, 59, 29);
        private const decimal MoneyMax = 922337203685477.5807m;
        private const decimal SmallMoneyMax = 214748.3647m;

        private readonly CultureInfo _culture;
        private readonly string _dateFormat;
        private readonly bool _trim;
        private readonly bool _emptyTextIsNull;
        private readonly Regex _groupedNumber;

        public ImportValueConverter(ImportFileOptions options)
        {
            Guard.NotNull(options, nameof(options));
            _culture = ResolveCulture(options.CultureName);
            _dateFormat = string.IsNullOrWhiteSpace(options.DateFormat) ? null : options.DateFormat.Trim();
            _trim = options.TrimValues;
            _emptyTextIsNull = options.EmptyTextIsNull;
            NumberFormatInfo number = _culture.NumberFormat;
            _groupedNumber = new Regex(
                @"^[+-]?\d{1,3}(" + Regex.Escape(number.NumberGroupSeparator) + @"\d{3})+(" + Regex.Escape(number.NumberDecimalSeparator) + @"\d*)?$",
                RegexOptions.CultureInvariant);
        }

        public CultureInfo Culture => _culture;

        /// <summary>The culture for a name ("" or null: invariant). Throws <see cref="ArgumentException"/> for unknown names.</summary>
        public static CultureInfo ResolveCulture(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return CultureInfo.InvariantCulture;
            }

            try
            {
                return CultureInfo.GetCultureInfo(name.Trim());
            }
            catch (CultureNotFoundException)
            {
                throw new ArgumentException("The culture '" + name + "' is not known on this computer.");
            }
        }

        /// <summary>Converts a raw value for a column. Never throws for bad data.</summary>
        public ImportValueResult Convert(object raw, TableColumnInfo column)
        {
            Guard.NotNull(column, nameof(column));
            if (raw == null || raw is DBNull)
            {
                return new ImportValueResult { Kind = ImportValueKind.Empty };
            }

            var special = raw as ImportSpecialValue;
            if (special != null)
            {
                return special.IsDefault
                    ? new ImportValueResult { Kind = ImportValueKind.Default }
                    : ImportValueResult.Fail("The value is a SQL expression, not a literal value. Only literal values can be imported.");
            }

            string text = raw as string;
            if (text != null)
            {
                string trimmed = text.Trim();
                if (trimmed.Length == 0 && (!IsTextType(column.TypeName) || _emptyTextIsNull))
                {
                    return new ImportValueResult { Kind = ImportValueKind.Empty };
                }

                if (_trim || !IsTextType(column.TypeName))
                {
                    text = trimmed;
                }

                raw = text;
            }

            try
            {
                return ConvertValue(raw, text, column);
            }
            catch (Exception ex) when (ex is OverflowException || ex is FormatException || ex is InvalidCastException || ex is ArgumentException)
            {
                return ImportValueResult.Fail(OutOfRange(column));
            }
        }

        private ImportValueResult ConvertValue(object raw, string text, TableColumnInfo column)
        {
            switch (column.TypeName)
            {
                case "char":
                case "varchar":
                case "nchar":
                case "nvarchar":
                case "text":
                case "ntext":
                    return ToText(raw, column);
                case "xml":
                    return ToXml(raw, column);
                case "hierarchyid":
                case "geometry":
                case "geography":
                    // Staged as text and converted by SQL Server on insert (see the importer).
                    return ImportValueResult.Of(text ?? System.Convert.ToString(raw, CultureInfo.InvariantCulture));
                case "bigint":
                    return ToInteger(raw, text, column, long.MinValue, long.MaxValue, v => v);
                case "int":
                    return ToInteger(raw, text, column, int.MinValue, int.MaxValue, v => (int)v);
                case "smallint":
                    return ToInteger(raw, text, column, short.MinValue, short.MaxValue, v => (short)v);
                case "tinyint":
                    return ToInteger(raw, text, column, byte.MinValue, byte.MaxValue, v => (byte)v);
                case "bit":
                    return ToBit(raw, text, column);
                case "decimal":
                case "numeric":
                    return ToDecimal(raw, text, column, column.Precision, column.Scale, null);
                case "money":
                    return ToDecimal(raw, text, column, 19, 4, MoneyMax);
                case "smallmoney":
                    return ToDecimal(raw, text, column, 10, 4, SmallMoneyMax);
                case "float":
                case "real":
                    return ToFloat(raw, text, column);
                case "date":
                case "datetime":
                case "datetime2":
                case "smalldatetime":
                    return ToDateTime(raw, text, column);
                case "datetimeoffset":
                    return ToDateTimeOffset(raw, text, column);
                case "time":
                    return ToTime(raw, text, column);
                case "uniqueidentifier":
                    return ToGuid(raw, text, column);
                case "binary":
                case "varbinary":
                case "image":
                    return ToBinary(raw, text, column);
                case "sql_variant":
                    return ImportValueResult.Of(raw);
                default:
                    return ImportValueResult.Fail("The column type " + column.TypeName + " cannot be imported.");
            }
        }

        // ------------------------------------------------------------------ text

        internal static bool IsTextType(string typeName)
        {
            switch (typeName)
            {
                case "char":
                case "varchar":
                case "nchar":
                case "nvarchar":
                case "text":
                case "ntext":
                case "xml":
                    return true;
                default:
                    return false;
            }
        }

        private static ImportValueResult ToText(object raw, TableColumnInfo column)
        {
            string value = AsText(raw);
            if (column.MaxLength >= 0 && value.Length > column.MaxLength)
            {
                return ImportValueResult.Fail("The text is " + value.Length.ToString("N0", CultureInfo.InvariantCulture) + " characters long; the column "
                                              + column.DisplayType + " holds at most " + column.MaxLength.ToString("N0", CultureInfo.InvariantCulture) + ".");
            }

            return ImportValueResult.Of(value);
        }

        private static ImportValueResult ToXml(object raw, TableColumnInfo column)
        {
            string value = AsText(raw);
            var settings = new XmlReaderSettings { ConformanceLevel = ConformanceLevel.Fragment, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            try
            {
                using (var reader = XmlReader.Create(new StringReader(value), settings))
                {
                    while (reader.Read())
                    {
                    }
                }
            }
            catch (XmlException ex)
            {
                return ImportValueResult.Fail("The value is not well-formed XML (line " + ex.LineNumber.ToString(CultureInfo.InvariantCulture) + ", position " + ex.LinePosition.ToString(CultureInfo.InvariantCulture) + ").");
            }

            return ImportValueResult.Of(value);
        }

        /// <summary>Text form of a non-text value, for text columns: invariant numbers, ISO dates, 0x hex for binary.</summary>
        private static string AsText(object raw)
        {
            string text = raw as string;
            if (text != null)
            {
                return text;
            }

            if (raw is DateTime)
            {
                var date = (DateTime)raw;
                return date.TimeOfDay == TimeSpan.Zero
                    ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : date.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture);
            }

            if (raw is double)
            {
                return ((double)raw).ToString("R", CultureInfo.InvariantCulture);
            }

            if (raw is float)
            {
                return ((float)raw).ToString("R", CultureInfo.InvariantCulture);
            }

            if (raw is bool)
            {
                return (bool)raw ? "true" : "false";
            }

            var bytes = raw as byte[];
            if (bytes != null)
            {
                return "0x" + ToHex(bytes);
            }

            var formattable = raw as IFormattable;
            return formattable != null ? formattable.ToString(null, CultureInfo.InvariantCulture) : raw.ToString();
        }

        // ------------------------------------------------------------------ numbers

        private ImportValueResult ToInteger(object raw, string text, TableColumnInfo column, long min, long max, Func<long, object> cast)
        {
            decimal number;
            if (raw is bool)
            {
                number = (bool)raw ? 1 : 0;
            }
            else if (text != null)
            {
                if (!TryParseDecimal(text, out number))
                {
                    return ImportValueResult.Fail("The value is not a whole number.");
                }
            }
            else if (!TryNumber(raw, out number))
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            if (number != decimal.Truncate(number))
            {
                return ImportValueResult.Fail("The value is not a whole number.");
            }

            if (number < min || number > max)
            {
                return ImportValueResult.Fail("The value is outside the range of " + column.DisplayType + " ("
                                              + min.ToString(CultureInfo.InvariantCulture) + " to " + max.ToString(CultureInfo.InvariantCulture) + ").");
            }

            return ImportValueResult.Of(cast((long)number));
        }

        private ImportValueResult ToBit(object raw, string text, TableColumnInfo column)
        {
            if (raw is bool)
            {
                return ImportValueResult.Of(raw);
            }

            if (text != null)
            {
                switch (text.ToUpperInvariant())
                {
                    case "1":
                    case "TRUE":
                    case "T":
                    case "YES":
                    case "Y":
                        return ImportValueResult.Of(true);
                    case "0":
                    case "FALSE":
                    case "F":
                    case "NO":
                    case "N":
                        return ImportValueResult.Of(false);
                }

                decimal parsed;
                if (TryParseDecimal(text, out parsed) && (parsed == 0 || parsed == 1))
                {
                    return ImportValueResult.Of(parsed == 1);
                }

                return ImportValueResult.Fail("The value is not a bit value (1/0, true/false, yes/no).");
            }

            decimal number;
            if (TryNumber(raw, out number) && (number == 0 || number == 1))
            {
                return ImportValueResult.Of(number == 1);
            }

            return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the bit column (use 1/0 or true/false).");
        }

        private ImportValueResult ToDecimal(object raw, string text, TableColumnInfo column, int precision, int scale, decimal? limit)
        {
            decimal number;
            if (text != null)
            {
                if (!TryParseDecimal(text, out number))
                {
                    return ImportValueResult.Fail("The value is not a number.");
                }
            }
            else if (raw is bool)
            {
                number = (bool)raw ? 1 : 0;
            }
            else if (!TryNumber(raw, out number))
            {
                return ImportValueResult.Fail(raw is double || raw is float
                    ? OutOfRange(column)
                    : "A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            string warning = null;
            decimal rounded = Math.Round(number, Math.Min(scale, 28), MidpointRounding.AwayFromZero);
            if (rounded != number)
            {
                warning = "Rounded to " + scale.ToString(CultureInfo.InvariantCulture) + " decimal place(s), as the column " + column.DisplayType + " stores.";
            }

            if (limit.HasValue)
            {
                if (rounded > limit.Value || rounded < -limit.Value - 0.0001m)
                {
                    return ImportValueResult.Fail("The value is outside the range of " + column.DisplayType + ".");
                }
            }
            else if (IntegerDigits(rounded) > precision - scale)
            {
                return ImportValueResult.Fail("The value has too many digits for " + column.DisplayType + " (at most "
                                              + (precision - scale).ToString(CultureInfo.InvariantCulture) + " before the decimal point).");
            }

            return ImportValueResult.Of(rounded, warning);
        }

        private ImportValueResult ToFloat(object raw, string text, TableColumnInfo column)
        {
            double number;
            if (text != null)
            {
                if (!TryParseDouble(text, out number))
                {
                    return ImportValueResult.Fail("The value is not a number.");
                }
            }
            else if (raw is bool)
            {
                number = (bool)raw ? 1 : 0;
            }
            else if (raw is double || raw is float || raw is decimal || raw is long || raw is int || raw is short || raw is byte)
            {
                number = System.Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            }
            else
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            if (double.IsNaN(number) || double.IsInfinity(number))
            {
                return ImportValueResult.Fail("NaN and infinity cannot be stored in SQL Server.");
            }

            if (column.TypeName == "real")
            {
                if (Math.Abs(number) > float.MaxValue)
                {
                    return ImportValueResult.Fail("The value is outside the range of real.");
                }

                return ImportValueResult.Of((float)number);
            }

            return ImportValueResult.Of(number);
        }

        private bool TryParseDecimal(string text, out decimal value)
        {
            const NumberStyles plain = NumberStyles.Float;
            if (decimal.TryParse(text, plain, _culture, out value))
            {
                return true;
            }

            // Thousands separators only where they belong (1,234,567.89): "1.5" must not become 15 in a culture that groups with dots.
            if (_groupedNumber.IsMatch(text) && decimal.TryParse(text, plain | NumberStyles.AllowThousands, _culture, out value))
            {
                return true;
            }

            if (!ReferenceEquals(_culture, CultureInfo.InvariantCulture) && _culture.NumberFormat.NumberDecimalSeparator == "."
                && decimal.TryParse(text, plain, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }

            // Scientific notation beyond decimal's exponent handling (1E-30 rounds to 0, which is what SQL Server does too).
            double asDouble;
            if (double.TryParse(text, NumberStyles.Float, _culture, out asDouble) && !double.IsNaN(asDouble) && !double.IsInfinity(asDouble)
                && Math.Abs(asDouble) < 7.9e28)
            {
                value = (decimal)asDouble;
                return true;
            }

            value = 0;
            return false;
        }

        private bool TryParseDouble(string text, out double value)
        {
            if (double.TryParse(text, NumberStyles.Float, _culture, out value))
            {
                return true;
            }

            return _groupedNumber.IsMatch(text) && double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, _culture, out value);
        }

        private static bool TryNumber(object raw, out decimal value)
        {
            try
            {
                if (raw is long || raw is int || raw is short || raw is byte || raw is decimal || raw is sbyte || raw is ushort || raw is uint || raw is ulong)
                {
                    value = System.Convert.ToDecimal(raw, CultureInfo.InvariantCulture);
                    return true;
                }

                if (raw is double || raw is float)
                {
                    double d = System.Convert.ToDouble(raw, CultureInfo.InvariantCulture);
                    if (double.IsNaN(d) || double.IsInfinity(d) || Math.Abs(d) >= 7.9e28)
                    {
                        value = 0;
                        return false;
                    }

                    value = System.Convert.ToDecimal(d, CultureInfo.InvariantCulture);
                    return true;
                }
            }
            catch (OverflowException)
            {
            }

            value = 0;
            return false;
        }

        private static int IntegerDigits(decimal value)
        {
            decimal whole = Math.Abs(decimal.Truncate(value));
            return whole == 0 ? 0 : whole.ToString(CultureInfo.InvariantCulture).Length;
        }

        // ------------------------------------------------------------------ dates and times

        private ImportValueResult ToDateTime(object raw, string text, TableColumnInfo column)
        {
            DateTime value;
            string warning = null;
            if (raw is DateTime)
            {
                value = (DateTime)raw;
            }
            else if (raw is DateTimeOffset)
            {
                value = ((DateTimeOffset)raw).DateTime;
                warning = "The time zone offset is ignored; the column " + column.DisplayType + " has no time zone.";
            }
            else if (raw is double && column.TypeName != "time")
            {
                // An Excel date stored as a serial number (cell not formatted as a date).
                double serial = (double)raw;
                if (serial < -657434 || serial > 2958465.99999999)
                {
                    return ImportValueResult.Fail("The number is not a date.");
                }

                value = DateTime.FromOADate(serial);
                warning = "The number was read as an Excel date serial number.";
            }
            else if (text != null)
            {
                bool hadOffset;
                if (!TryParseDate(text, out value, out hadOffset))
                {
                    return ImportValueResult.Fail("The value is not a date" + (_dateFormat != null ? " in the format " + _dateFormat : string.Empty)
                                                  + (ReferenceEquals(_culture, CultureInfo.InvariantCulture) ? " (use yyyy-MM-dd, or choose the file's culture)." : "."));
                }

                if (hadOffset)
                {
                    warning = "The time zone offset is ignored; the column " + column.DisplayType + " has no time zone.";
                }
            }
            else
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            value = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
            switch (column.TypeName)
            {
                case "date":
                    if (value.TimeOfDay != TimeSpan.Zero)
                    {
                        warning = "The time of day is dropped; the column date holds dates only.";
                    }

                    value = value.Date;
                    break;
                case "datetime":
                    if (value < SqlDateTimeMin)
                    {
                        return ImportValueResult.Fail("The date is before 1753-01-01, the earliest datetime value. Use datetime2 or date for older dates.");
                    }

                    break;
                case "smalldatetime":
                    if (value < SmallDateTimeMin || value > SmallDateTimeMax)
                    {
                        return ImportValueResult.Fail("The date is outside the range of smalldatetime (1900-01-01 to 2079-06-06).");
                    }

                    break;
            }

            return ImportValueResult.Of(value, warning);
        }

        private bool TryParseDate(string text, out DateTime value, out bool hadOffset)
        {
            hadOffset = false;
            const DateTimeStyles styles = DateTimeStyles.AllowWhiteSpaces;
            if (_dateFormat != null && DateTime.TryParseExact(text, _dateFormat, _culture, styles, out value))
            {
                return true;
            }

            if (DateTime.TryParseExact(text, IsoDateFormats, CultureInfo.InvariantCulture, styles, out value))
            {
                return true;
            }

            DateTimeOffset withOffset;
            if (OffsetSuffix.IsMatch(text) && DateTimeOffset.TryParseExact(text, IsoOffsetFormats, CultureInfo.InvariantCulture, styles, out withOffset))
            {
                hadOffset = true;
                value = withOffset.DateTime;
                return true;
            }

            if (_dateFormat == null && DateTime.TryParse(text, _culture, styles | DateTimeStyles.NoCurrentDateDefault, out value))
            {
                hadOffset = value.Kind != DateTimeKind.Unspecified;
                if (value.Kind == DateTimeKind.Local && DateTimeOffset.TryParse(text, _culture, styles, out withOffset))
                {
                    value = withOffset.DateTime;
                }

                return value.Year > 1 || text.IndexOfAny(new[] { '/', '-', '.' }) >= 0;
            }

            value = default(DateTime);
            return false;
        }

        private ImportValueResult ToDateTimeOffset(object raw, string text, TableColumnInfo column)
        {
            if (raw is DateTimeOffset)
            {
                return ImportValueResult.Of(raw);
            }

            if (raw is DateTime)
            {
                return ImportValueResult.Of(new DateTimeOffset(DateTime.SpecifyKind((DateTime)raw, DateTimeKind.Unspecified), TimeSpan.Zero),
                    "No time zone offset in the file; +00:00 is assumed.");
            }

            if (text == null)
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            DateTimeOffset value;
            if (OffsetSuffix.IsMatch(text) && DateTimeOffset.TryParseExact(text, IsoOffsetFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value))
            {
                return ImportValueResult.Of(value);
            }

            DateTime local;
            bool hadOffset;
            if (TryParseDate(text, out local, out hadOffset))
            {
                if (hadOffset && DateTimeOffset.TryParse(text, _culture, DateTimeStyles.AllowWhiteSpaces, out value))
                {
                    return ImportValueResult.Of(value);
                }

                return ImportValueResult.Of(new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeSpan.Zero),
                    "No time zone offset in the value; +00:00 is assumed.");
            }

            return ImportValueResult.Fail("The value is not a date and time with offset (for example 2024-05-01T13:45:00+02:00).");
        }

        private ImportValueResult ToTime(object raw, string text, TableColumnInfo column)
        {
            TimeSpan value;
            if (raw is TimeSpan)
            {
                value = (TimeSpan)raw;
            }
            else if (raw is DateTime)
            {
                // Excel time cells are dates on 1899-12-30/31.
                value = ((DateTime)raw).TimeOfDay;
            }
            else if (raw is double)
            {
                double fraction = (double)raw;
                if (fraction < 0 || fraction >= 1)
                {
                    return ImportValueResult.Fail("The number is not a time of day.");
                }

                value = TimeSpan.FromTicks((long)Math.Round(fraction * TimeSpan.TicksPerDay));
            }
            else if (text != null)
            {
                DateTime parsed;
                if (!TimeSpan.TryParseExact(text, new[] { @"hh\:mm", @"hh\:mm\:ss", @"hh\:mm\:ss\.FFFFFFF", @"h\:mm", @"h\:mm\:ss", @"h\:mm\:ss\.FFFFFFF" }, CultureInfo.InvariantCulture, out value))
                {
                    if (DateTime.TryParse(text, _culture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault, out parsed))
                    {
                        value = parsed.TimeOfDay;
                    }
                    else
                    {
                        return ImportValueResult.Fail("The value is not a time of day (use HH:mm:ss).");
                    }
                }
            }
            else
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the time column.");
            }

            if (value < TimeSpan.Zero || value >= TimeSpan.FromDays(1))
            {
                return ImportValueResult.Fail("The value is not a time of day (00:00:00 to 23:59:59.9999999).");
            }

            return ImportValueResult.Of(value);
        }

        private static string FormatDate(DateTime value)
        {
            return value.ToString(value.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ other types

        private static ImportValueResult ToGuid(object raw, string text, TableColumnInfo column)
        {
            if (raw is Guid)
            {
                return ImportValueResult.Of(raw);
            }

            var bytes = raw as byte[];
            if (bytes != null && bytes.Length == 16)
            {
                return ImportValueResult.Of(new Guid(bytes));
            }

            Guid value;
            if (text != null && Guid.TryParse(text, out value))
            {
                return ImportValueResult.Of(value);
            }

            return ImportValueResult.Fail(text != null
                ? "The value is not a uniqueidentifier (GUID)."
                : "A " + Describe(raw) + " cannot be stored in the uniqueidentifier column.");
        }

        private static ImportValueResult ToBinary(object raw, string text, TableColumnInfo column)
        {
            var bytes = raw as byte[];
            if (bytes == null && text != null)
            {
                Match hex = HexText.Match(text);
                if (hex.Success)
                {
                    string digits = hex.Groups[1].Value;
                    if (digits.Length % 2 == 1)
                    {
                        digits = "0" + digits;
                    }

                    bytes = new byte[digits.Length / 2];
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        bytes[i] = byte.Parse(digits.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    }
                }
                else
                {
                    try
                    {
                        bytes = System.Convert.FromBase64String(text);
                    }
                    catch (FormatException)
                    {
                        return ImportValueResult.Fail("Binary values must be written as 0x followed by hexadecimal digits, or as Base64.");
                    }
                }
            }

            if (bytes == null)
            {
                return ImportValueResult.Fail("A " + Describe(raw) + " cannot be stored in the " + column.DisplayType + " column.");
            }

            if (column.MaxLength >= 0 && bytes.Length > column.MaxLength)
            {
                return ImportValueResult.Fail("The value is " + bytes.Length.ToString("N0", CultureInfo.InvariantCulture) + " bytes long; the column "
                                              + column.DisplayType + " holds at most " + column.MaxLength.ToString("N0", CultureInfo.InvariantCulture) + ".");
            }

            return ImportValueResult.Of(bytes);
        }

        // ------------------------------------------------------------------ helpers

        private static string OutOfRange(TableColumnInfo column)
        {
            return "The value is outside the range of " + column.DisplayType + ".";
        }

        private static string Describe(object raw)
        {
            if (raw is bool)
            {
                return "true/false value";
            }

            if (raw is DateTime || raw is DateTimeOffset)
            {
                return "date";
            }

            if (raw is byte[])
            {
                return "binary value";
            }

            if (raw is double || raw is float || raw is decimal || raw is long || raw is int)
            {
                return "number";
            }

            return "value of type " + raw.GetType().Name;
        }

        internal static string ToHex(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                builder.Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        /// <summary>A value shortened for display (validation report only; never stored in the history).</summary>
        public static string Shorten(string text, int max)
        {
            if (text == null)
            {
                return null;
            }

            text = text.Replace("\r", " ").Replace("\n", " ");
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        /// <summary>A raw value as display text for the validation report.</summary>
        public static string Display(object raw)
        {
            if (raw == null || raw is DBNull)
            {
                return null;
            }

            return Shorten(AsText(raw is ImportSpecialValue ? raw.ToString() : raw), 80);
        }
    }
}
