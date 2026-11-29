using System;
using System.Globalization;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>Display formatting for sizes, durations and identifiers.</summary>
    public static class FormatHelper
    {
        private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB" };

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0)
            {
                return "-";
            }

            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < SizeUnits.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return unit == 0
                ? string.Format(CultureInfo.CurrentCulture, "{0} {1}", bytes, SizeUnits[unit])
                : string.Format(CultureInfo.CurrentCulture, "{0:0.##} {1}", size, SizeUnits[unit]);
        }

        public static string FormatDuration(TimeSpan duration)
        {
            if (duration < TimeSpan.Zero)
            {
                duration = TimeSpan.Zero;
            }

            if (duration.TotalSeconds < 1)
            {
                return string.Format(CultureInfo.CurrentCulture, "{0} ms", (int)duration.TotalMilliseconds);
            }

            if (duration.TotalMinutes < 1)
            {
                return string.Format(CultureInfo.CurrentCulture, "{0:0.0} s", duration.TotalSeconds);
            }

            if (duration.TotalHours < 1)
            {
                return string.Format(CultureInfo.CurrentCulture, "{0}m {1:00}s", duration.Minutes, duration.Seconds);
            }

            return string.Format(CultureInfo.CurrentCulture, "{0}h {1:00}m {2:00}s", (int)duration.TotalHours, duration.Minutes, duration.Seconds);
        }

        /// <summary>Shortens a Git commit SHA to the conventional 7 characters.</summary>
        public static string ShortSha(string sha)
        {
            if (string.IsNullOrWhiteSpace(sha))
            {
                return "-";
            }

            return sha.Length <= 7 ? sha : sha.Substring(0, 7);
        }
    }
}
