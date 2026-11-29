using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Common.DependencyInjection
{
    public static class CommonServiceCollectionExtensions
    {
        /// <summary>
        /// Registers Common-layer services. Settings, runtime info, the Serilog root logger and the
        /// in-memory log store are created during start-up (before the container) and passed in.
        /// </summary>
        public static IServiceCollection AddCommonServices(
            this IServiceCollection services,
            AppSettings settings,
            AppRuntimeInfo runtime,
            Serilog.ILogger rootLogger,
            InMemoryLogSink logStore)
        {
            Guard.NotNull(services, nameof(services));

            services.AddSingleton(Guard.NotNull(settings, nameof(settings)));
            services.AddSingleton(Guard.NotNull(runtime, nameof(runtime)));
            services.AddSingleton<ISensitiveDataMasker>(SensitiveDataMasker.Instance);
            services.AddSingleton<IAppLogger>(sp => new SerilogAppLogger(Guard.NotNull(rootLogger, nameof(rootLogger)), sp.GetRequiredService<ISensitiveDataMasker>()));
            services.AddSingleton<ILogEntryStore>(Guard.NotNull(logStore, nameof(logStore)));
            services.AddSingleton<ISecretProtector, DpapiSecretProtector>();
            services.AddSingleton<ICurrentUserService, WindowsCurrentUserService>();
            services.AddSingleton<IClock, SystemClock>();
            return services;
        }
    }
}
