using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.Business.DependencyInjection;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.DependencyInjection;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Data.DependencyInjection;
using DatabaseBackupRestoreTool.UI.Forms;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;

namespace DatabaseBackupRestoreTool.UI.Infrastructure
{
    /// <summary>
    /// The only place where concrete types are wired together (Microsoft.Extensions.DependencyInjection).
    /// Each layer registers its own services through an AddXxxServices extension method.
    /// </summary>
    internal static class CompositionRoot
    {
        public static ServiceProvider Build(AppSettings settings, AppRuntimeInfo runtime, Serilog.ILogger rootLogger, InMemoryLogSink logStore)
        {
            var services = new ServiceCollection();
            services
                .AddCommonServices(settings, runtime, rootLogger, logStore)
                .AddDataServices()
                .AddBusinessServices()
                .AddUiServices();

            return services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });
        }

        private static IServiceCollection AddUiServices(this IServiceCollection services)
        {
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IStatusService, StatusService>();
            services.AddSingleton<IModuleFormFactory, ModuleFormFactory>();
            services.AddSingleton<INavigationService, NavigationService>();

            // Forms: the main window is a singleton; module pages are created once by the navigation service.
            services.AddSingleton<MainForm>();
            services.AddTransient<DashboardForm>();
            services.AddTransient<DatabaseConnectionForm>();
            services.AddTransient<RepositoryManagementForm>();
            services.AddTransient<SqlScriptExecutionForm>();
            services.AddTransient<SqlQueryEditorForm>();
            services.AddTransient<DatabaseBackupForm>();
            services.AddTransient<DatabaseRestoreForm>();
            services.AddTransient<SqlScriptTestingForm>();
            services.AddTransient<DataImportForm>();
            services.AddTransient<DataExportForm>();
            services.AddTransient<DatabaseExplorerForm>();
            services.AddTransient<ExecutionReportForm>();
            services.AddTransient<SettingsForm>();
            services.AddTransient<ModulePlaceholderForm>();
            return services;
        }
    }
}
