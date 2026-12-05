using System;
using System.Threading;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.UI.Forms;

namespace DatabaseBackupRestoreTool.UI.Infrastructure
{
    /// <summary>
    /// Last-resort handling of unexpected exceptions: logs the masked exception with an error ID and shows it in an
    /// <see cref="ErrorDialog"/>. Only one error dialog is shown at a time, and an identical error repeated within a few
    /// seconds is only logged, so a failing timer or paint handler cannot flood the screen with dialogs.
    /// </summary>
    public static class ErrorReporter
    {
        private static readonly TimeSpan RepeatWindow = TimeSpan.FromSeconds(5);
        private static readonly object Sync = new object();

        private static IAppLogger _logger;
        private static ISensitiveDataMasker _masker = SensitiveDataMasker.Instance;
        private static string _version;
        private static string _logsFolder;
        private static int _showing;
        private static string _lastSignature;
        private static DateTime _lastShownUtc;
        private static int _suppressed;

        public static void Configure(IAppLogger logger, ISensitiveDataMasker masker, string version, string logsFolder)
        {
            _logger = logger;
            _masker = masker ?? SensitiveDataMasker.Instance;
            _version = version;
            _logsFolder = logsFolder;
        }

        /// <summary>Errors that were only logged because a dialog was already open or the same error repeated.</summary>
        public static int SuppressedCount => Volatile.Read(ref _suppressed);

        /// <summary>Logs the error and, unless suppressed, shows it. Returns the report (with its error ID).</summary>
        public static ErrorReport Report(string title, Exception exception, bool isFatal)
        {
            ErrorReport report = ErrorReport.Create(title, exception, _masker, _version, isFatal);
            try
            {
                if (_logger != null)
                {
                    if (isFatal)
                    {
                        _logger.Fatal(exception, "{Title} - error {ErrorId}", report.Title, report.ErrorId);
                    }
                    else
                    {
                        _logger.Error(exception, "{Title} - error {ErrorId}", report.Title, report.ErrorId);
                    }
                }
            }
            catch (Exception)
            {
                // Logging must never turn an error report into a second failure.
            }

            if (!ShouldShow(report))
            {
                Interlocked.Increment(ref _suppressed);
                return report;
            }

            try
            {
                string message = isFatal
                    ? "A fatal error occurred and the application must close. Work that was running may not have completed.\r\n\r\n" + report.Message
                    : "An unexpected error occurred. The application continues, but the last action may not have completed.\r\n\r\n" + report.Message;
                ErrorDialog.ShowError(ErrorDialog.FindOwner(), report.Title, message, report.ErrorId, report.Details, _logsFolder, isFatal);
            }
            catch (Exception)
            {
                // The UI may be unusable (fatal errors, shutdown): fall back to a plain message box.
                try
                {
                    MessageBox.Show(report.Message + "\r\n\r\nError ID: " + report.ErrorId, report.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception)
                {
                    // Nothing more can be done; the log has the details.
                }
            }
            finally
            {
                Interlocked.Exchange(ref _showing, 0);
            }

            return report;
        }

        private static bool ShouldShow(ErrorReport report)
        {
            if (report.IsFatal)
            {
                Interlocked.Exchange(ref _showing, 1);
                return true;
            }

            if (Interlocked.CompareExchange(ref _showing, 1, 0) != 0)
            {
                return false;
            }

            string signature = report.ExceptionType + "|" + report.Message;
            lock (Sync)
            {
                DateTime now = DateTime.UtcNow;
                if (signature == _lastSignature && now - _lastShownUtc < RepeatWindow)
                {
                    Interlocked.Exchange(ref _showing, 0);
                    return false;
                }

                _lastSignature = signature;
                _lastShownUtc = now;
            }

            return true;
        }
    }
}
