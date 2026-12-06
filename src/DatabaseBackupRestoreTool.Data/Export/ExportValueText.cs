using System;
using System.Data.SqlTypes;
using System.Globalization;
using System.Text;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// Culture-independent text forms of exported values, so that the files read back the same on any computer
    /// (and by the Data Import module):
    /// <list type="bullet">
    /// <item>numbers with a dot and no thousands separators; decimals exactly as stored (up to 38 digits);
    /// float and real in round-trip form;</item>
    /// <item>dates as ISO 8601 (yyyy-MM-dd, time with the column's fraction digits);</item>
    /// <item>bit as true/false; uniqueidentifier in the 8-4-4-4-12 form; binary as 0x followed by hexadecimal digits.</item>
    /// </list>
    /// </summary>
    public static class ExportValueText
    {
        /// <summary>The text of a non-null value. <paramref name="dateTimeSeparator"/> is ' ' (CSV) or 'T' (JSON, XML).</summary>
        public static string ToText(object value, ExportColumn column, char dateTimeSeparator)
        {
            if (value == null || value is DBNull)
            {
                return null;
            }

            string text = value as string;
            if (text != null)
            {
                return text;
            }

            if (value is bool)
            {
                return (bool)value ? "true" : "false";
            }

            if (value is DateTime)
            {
                return DateTimeText((DateTime)value, column, dateTimeSeparator);
            }

            if (value is DateTimeOffset)
            {
                var offset = (DateTimeOffset)value;
                return offset.ToString("yyyy-MM-dd" + dateTimeSeparator + "HH:mm:ss" + Fraction(ScaleOf(column, 7)), CultureInfo.InvariantCulture)
                       + (dateTimeSeparator == ' ' ? " " : string.Empty) + offset.ToString("zzz", CultureInfo.InvariantCulture);
            }

            if (value is TimeSpan)
            {
                return TimeText((TimeSpan)value, ScaleOf(column, 7));
            }

            if (value is Guid)
            {
                return ((Guid)value).ToString("D");
            }

            byte[] bytes = value as byte[];
            if (bytes != null)
            {
                return "0x" + Hex(bytes);
            }

            if (value is double)
            {
                return ((double)value).ToString("R", CultureInfo.InvariantCulture);
            }

            if (value is float)
            {
                return ((float)value).ToString("R", CultureInfo.InvariantCulture);
            }

            if (value is SqlDecimal)
            {
                return ((SqlDecimal)value).ToString();
            }

            var formattable = value as IFormattable;
            return formattable != null ? formattable.ToString(null, CultureInfo.InvariantCulture) : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        /// <summary>True for numbers (written unquoted in JSON and as numeric cells in Excel).</summary>
        public static bool IsNumber(object value)
        {
            return value is byte || value is short || value is int || value is long || value is decimal || value is double || value is float || value is SqlDecimal;
        }

        public static string DateTimeText(DateTime value, ExportColumn column, char separator)
        {
            string type = column == null ? "datetime2" : column.TypeName;
            switch (type)
            {
                case "date":
                    return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                case "smalldatetime":
                    return value.ToString("yyyy-MM-dd" + separator + "HH:mm:ss", CultureInfo.InvariantCulture);
                case "datetime":
                    return value.ToString("yyyy-MM-dd" + separator + "HH:mm:ss.fff", CultureInfo.InvariantCulture);
                default:
                    return value.ToString("yyyy-MM-dd" + separator + "HH:mm:ss" + Fraction(ScaleOf(column, 7)), CultureInfo.InvariantCulture);
            }
        }

        public static string TimeText(TimeSpan value, int scale)
        {
            var text = new StringBuilder(value.ToString("hh\\:mm\\:ss", CultureInfo.InvariantCulture));
            if (scale > 0)
            {
                long ticks = value.Ticks % TimeSpan.TicksPerSecond;
                text.Append('.').Append(ticks.ToString("0000000", CultureInfo.InvariantCulture).Substring(0, Math.Min(7, scale)));
            }

            return text.ToString();
        }

        /// <summary>Upper-case hexadecimal digits without a prefix.</summary>
        public static string Hex(byte[] bytes)
        {
            const string Digits = "0123456789ABCDEF";
            var text = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                text.Append(Digits[b >> 4]).Append(Digits[b & 0xF]);
            }

            return text.ToString();
        }

        internal static int ScaleOf(ExportColumn column, int fallback)
        {
            if (column == null)
            {
                return fallback;
            }

            switch (column.TypeName)
            {
                case "datetime2":
                case "datetimeoffset":
                case "time":
                    return Math.Max(0, Math.Min(7, column.Scale));
                default:
                    return fallback;
            }
        }

        private static string Fraction(int scale)
        {
            return scale <= 0 ? string.Empty : "." + new string('f', Math.Min(7, scale));
        }
    }
}
