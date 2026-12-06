using System;
using System.Data.SqlTypes;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// T-SQL literals for INSERT scripts. Values never become SQL code:
    /// <list type="bullet">
    /// <item>text is always N'...' with every quote doubled;</item>
    /// <item>numbers are written from their numeric value (invariant culture), floats with an exponent so they stay float;</item>
    /// <item>dates use ISO 8601 with a T separator, which SQL Server reads the same under every DATEFORMAT and language;</item>
    /// <item>binary is 0x followed by hexadecimal digits; NULL is NULL.</item>
    /// </list>
    /// A line inside a text value that would read as a batch separator (GO) in SSMS or sqlcmd is written with NCHAR(13)
    /// and NCHAR(10) instead of the line break, so the script cannot be split inside a value.
    /// </summary>
    public static class SqlLiteralFormatter
    {
        private const int MaxNonMaxLength = 4000;

        private static readonly Regex SeparatorLine = new Regex(@"[\r\n][ \t]*go(?=$|[\s\d;])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>True when the text holds a line that SSMS or sqlcmd would read as a GO batch separator.</summary>
        public static bool ContainsSeparatorLine(string text)
        {
            return !string.IsNullOrEmpty(text) && SeparatorLine.IsMatch(text);
        }

        /// <summary>The literal of a value read from a column.</summary>
        /// <param name="separatorSafe">False when a text value had to be written as an expression (NCHAR concatenation).</param>
        public static string Format(object value, ExportColumn column, out bool separatorSafe)
        {
            separatorSafe = true;
            if (value == null || value is DBNull)
            {
                return "NULL";
            }

            bool variant = column != null && column.TypeName == "sql_variant";
            string text = value as string;
            if (text != null)
            {
                return Text(text, out separatorSafe);
            }

            if (value is bool)
            {
                return variant ? "CAST(" + ((bool)value ? "1" : "0") + " AS bit)" : (bool)value ? "1" : "0";
            }

            if (value is byte || value is short || value is int || value is long)
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }

            if (value is decimal)
            {
                return ((decimal)value).ToString(CultureInfo.InvariantCulture);
            }

            if (value is SqlDecimal)
            {
                return ((SqlDecimal)value).ToString();
            }

            if (value is double)
            {
                return Float(((double)value).ToString("R", CultureInfo.InvariantCulture));
            }

            if (value is float)
            {
                return Float(((float)value).ToString("R", CultureInfo.InvariantCulture));
            }

            if (value is DateTime)
            {
                var date = (DateTime)value;
                if (variant)
                {
                    return "CAST('" + date.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "' AS datetime2(7))";
                }

                return "'" + ExportValueText.DateTimeText(date, column, 'T') + "'";
            }

            if (value is DateTimeOffset)
            {
                string literal = "'" + ExportValueText.ToText(value, column, 'T') + "'";
                return variant ? "CAST(" + literal + " AS datetimeoffset(7))" : literal;
            }

            if (value is TimeSpan)
            {
                string literal = "'" + ExportValueText.TimeText((TimeSpan)value, ExportValueText.ScaleOf(column, 7)) + "'";
                return variant ? "CAST(" + literal + " AS time(7))" : literal;
            }

            if (value is Guid)
            {
                string literal = "'" + ((Guid)value).ToString("D") + "'";
                return variant ? "CAST(" + literal + " AS uniqueidentifier)" : literal;
            }

            byte[] bytes = value as byte[];
            if (bytes != null)
            {
                return "0x" + ExportValueText.Hex(bytes);
            }

            return Text(Convert.ToString(value, CultureInfo.InvariantCulture), out separatorSafe);
        }

        /// <summary>N'...' with quotes doubled, or an NCHAR concatenation when a line of the value starts with GO.</summary>
        public static string Text(string text, out bool separatorSafe)
        {
            separatorSafe = true;
            if (!SeparatorLine.IsMatch(text))
            {
                return "N'" + text.Replace("'", "''") + "'";
            }

            separatorSafe = false;
            var result = new StringBuilder();
            if (text.Length > MaxNonMaxLength)
            {
                // Concatenating literals of up to 4000 characters would otherwise be cut at 4000.
                result.Append("CAST(N'' AS nvarchar(max)) + ");
            }

            var segment = new StringBuilder();
            bool first = true;
            foreach (char c in text)
            {
                if (c == '\r' || c == '\n')
                {
                    AppendSegment(result, segment, ref first);
                    result.Append(first ? string.Empty : " + ").Append(c == '\r' ? "NCHAR(13)" : "NCHAR(10)");
                    first = false;
                    continue;
                }

                segment.Append(c);
            }

            AppendSegment(result, segment, ref first);
            return result.ToString();
        }

        private static void AppendSegment(StringBuilder result, StringBuilder segment, ref bool first)
        {
            if (segment.Length == 0)
            {
                return;
            }

            result.Append(first ? string.Empty : " + ").Append("N'").Append(segment.ToString().Replace("'", "''")).Append('\'');
            segment.Clear();
            first = false;
        }

        private static string Float(string text)
        {
            return text.IndexOf('E') >= 0 || text.IndexOf('e') >= 0 ? text : text + "E0";
        }
    }
}
