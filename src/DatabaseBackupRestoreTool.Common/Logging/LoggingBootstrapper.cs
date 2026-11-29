using System;
using System.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>Builds the Serilog pipeline: a daily rolling text file plus the in-memory sink for the UI.</summary>
    public static class LoggingBootstrapper
    {
        public const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] ({AppSessionId}) [{SourceContext}] {Message:lj}{NewLine}{Exception}";

        public static Logger CreateLogger(AppSettings settings, AppRuntimeInfo runtime, ILogEventSink inMemorySink)
        {
            Guard.NotNull(settings, nameof(settings));
            Guard.NotNull(runtime, nameof(runtime));

            LogEventLevel level;
            if (!Enum.TryParse(settings.MinimumLogLevel, true, out level))
            {
                level = LogEventLevel.Information;
            }

            LoggerConfiguration configuration = new LoggerConfiguration()
                .MinimumLevel.Is(level)
                .Enrich.WithProperty("AppSessionId", runtime.AppSessionId.ToString("N").Substring(0, 8))
                .Enrich.WithProperty(Serilog.Core.Constants.SourceContextPropertyName, "App")
                .WriteTo.File(
                    path: Path.Combine(settings.LogsFolder, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: settings.LogRetentionDays,
                    fileSizeLimitBytes: 50L * 1024 * 1024,
                    rollOnFileSizeLimit: true,
                    shared: true,
                    outputTemplate: OutputTemplate);

            if (inMemorySink != null)
            {
                configuration = configuration.WriteTo.Sink(inMemorySink);
            }

            return configuration.CreateLogger();
        }
    }
}
