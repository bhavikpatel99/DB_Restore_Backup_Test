using System;
using System.Globalization;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>Text forms of report values shared by the writers.</summary>
    public static class ReportFormatting
    {
        public static string Display(object value, ReportColumnKind kind, TimeZoneInfo zone)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value is DateTime)
            {
                return ToZone((DateTime)value, zone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            if (value is TimeSpan)
            {
                return FormatHelper.FormatDuration((TimeSpan)value);
            }

            if (value is long || value is int)
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString("N0", CultureInfo.InvariantCulture);
            }

            var formattable = value as IFormattable;
            return formattable != null ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
        }

        /// <summary>Display text of a value of any kind (the kind is taken from its type).</summary>
        public static string DisplayValue(object value, TimeZoneInfo zone)
        {
            return Display(value, TextReportWriter.KindOf(value), zone);
        }

        /// <summary>Machine-readable form (CSV): ISO 8601 with the UTC offset, seconds with a dot, numbers without separators.</summary>
        public static string Invariant(object value, TimeZoneInfo zone)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value is DateTime)
            {
                DateTime utc = AsUtc((DateTime)value);
                TimeSpan offset = zone.GetUtcOffset(utc);
                return new DateTimeOffset(utc.Ticks + offset.Ticks, offset).ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
            }

            if (value is TimeSpan)
            {
                return ((TimeSpan)value).TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture);
            }

            var formattable = value as IFormattable;
            return formattable != null ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
        }

        public static DateTime ToZone(DateTime utc, TimeZoneInfo zone)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), zone ?? TimeZoneInfo.Local);
        }

        /// <summary>"UTC+01:00" for the zone at the given moment.</summary>
        public static string ZoneLabel(TimeZoneInfo zone, DateTime utc)
        {
            TimeSpan offset = (zone ?? TimeZoneInfo.Local).GetUtcOffset(AsUtc(utc));
            return "UTC" + (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString("hh\\:mm", CultureInfo.InvariantCulture);
        }

        private static DateTime AsUtc(DateTime value)
        {
            return value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        /// <summary>Removes characters that are not allowed in XML 1.0 (control characters except tab, CR, LF).</summary>
        public static string XmlSafe(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text ?? string.Empty;
            }

            var builder = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\t' || c == '\n' || c == '\r' || (c >= 0x20 && c <= 0xD7FF) || (c >= 0xE000 && c <= 0xFFFD))
                {
                    builder.Append(c);
                }
                else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    builder.Append(c).Append(text[++i]);
                }
            }

            return builder.ToString();
        }

        /// <summary>File name made of letters, digits, '-', '_' and '.'.</summary>
        public static string SafeFileStem(string stem)
        {
            var builder = new StringBuilder();
            foreach (char c in stem ?? string.Empty)
            {
                builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
            }

            string result = builder.ToString().Trim('_', '.');
            if (result.Length == 0)
            {
                result = "Report";
            }

            return result.Length > 120 ? result.Substring(0, 120) : result;
        }

        public static string Extension(ReportFormat format)
        {
            switch (format)
            {
                case ReportFormat.Pdf: return ".pdf";
                case ReportFormat.Excel: return ".xlsx";
                case ReportFormat.Csv: return ".csv";
                default: return ".txt";
            }
        }
    }
}
