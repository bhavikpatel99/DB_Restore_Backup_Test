using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>
    /// An unexpected error as shown to the user: a short error ID that is also written to the log (so support can find
    /// the entry), the masked message, and masked details that the user can copy. Passwords, tokens and connection
    /// string secrets never reach the dialog or the clipboard.
    /// </summary>
    public sealed class ErrorReport
    {
        private ErrorReport()
        {
        }

        /// <summary>"E-20261204-153012-7F3A": local time plus 4 random hex digits.</summary>
        public string ErrorId { get; private set; }

        public DateTime OccurredUtc { get; private set; }

        public string Title { get; private set; }

        /// <summary>Masked one-line explanation.</summary>
        public string Message { get; private set; }

        /// <summary>Masked text for "Copy details": ID, versions, exception type, message and stack trace.</summary>
        public string Details { get; private set; }

        public string ExceptionType { get; private set; }

        /// <summary>True when the application must close (unhandled background-thread exception).</summary>
        public bool IsFatal { get; private set; }

        public static ErrorReport Create(string title, Exception exception, ISensitiveDataMasker masker, string applicationVersion, bool isFatal, DateTime? nowUtc = null)
        {
            Guard.NotNull(masker, nameof(masker));
            DateTime occurred = nowUtc ?? DateTime.UtcNow;
            string id = NewErrorId(occurred.ToLocalTime());
            Exception root = exception;
            while (root is AggregateException && root.InnerException != null)
            {
                root = root.InnerException;
            }

            string message = masker.Mask(root == null ? "Unknown error." : FirstLine(root.Message));
            var details = new StringBuilder();
            details.Append("Error ID:     ").AppendLine(id);
            details.Append("Time:         ").AppendLine(occurred.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture));
            details.Append("Version:      ").AppendLine(applicationVersion ?? "unknown");
            details.Append("Windows:      ").AppendLine(SafeEnvironment(EnvironmentInfo.GetOperatingSystem));
            details.Append(".NET:         ").AppendLine(SafeEnvironment(EnvironmentInfo.GetDotNetFrameworkVersion));
            details.Append("Severity:     ").AppendLine(isFatal ? "Fatal (the application closes)" : "Recovered");
            details.AppendLine();
            details.AppendLine(masker.Mask(exception == null ? "No exception information." : exception.ToString()));

            return new ErrorReport
            {
                ErrorId = id,
                OccurredUtc = occurred,
                Title = string.IsNullOrWhiteSpace(title) ? "Unexpected error" : title,
                Message = message,
                Details = details.ToString().TrimEnd(),
                ExceptionType = exception == null ? "Unknown" : (root ?? exception).GetType().FullName,
                IsFatal = isFatal
            };
        }

        public static string NewErrorId(DateTime localTime)
        {
            var random = new byte[2];
            using (var generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(random);
            }

            return "E-" + localTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + random[0].ToString("X2", CultureInfo.InvariantCulture) + random[1].ToString("X2", CultureInfo.InvariantCulture);
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "Unknown error.";
            }

            text = text.Trim();
            int end = text.IndexOfAny(new[] { '\r', '\n' });
            string line = end >= 0 ? text.Substring(0, end) : text;
            return line.Length > 500 ? line.Substring(0, 500) + "..." : line;
        }

        private static string SafeEnvironment(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception)
            {
                return "unknown";
            }
        }
    }
}
