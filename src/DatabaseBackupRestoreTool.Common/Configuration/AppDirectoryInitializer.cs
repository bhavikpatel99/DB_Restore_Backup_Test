using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>Creates the local folders the application writes to.</summary>
    public static class AppDirectoryInitializer
    {
        /// <summary>
        /// Ensures the data, scripts, logs and reports folders exist.
        /// Throws <see cref="System.IO.IOException"/> or <see cref="System.UnauthorizedAccessException"/> on failure.
        /// </summary>
        public static void EnsureCreated(AppSettings settings)
        {
            Guard.NotNull(settings, nameof(settings));
            PathHelper.EnsureDirectory(settings.DataRootFolder);
            PathHelper.EnsureDirectory(settings.ScriptsFolder);
            PathHelper.EnsureDirectory(settings.LogsFolder);
            PathHelper.EnsureDirectory(settings.ReportsFolder);
        }
    }
}
