using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;

namespace DatabaseBackupRestoreTool.Business.DependencyInjection
{
    public static class BusinessServiceCollectionExtensions
    {
        /// <summary>Registers Business-layer services and validators.</summary>
        public static IServiceCollection AddBusinessServices(this IServiceCollection services)
        {
            services.AddSingleton<IAppSessionContext, AppSessionContext>();
            services.AddSingleton<IWorkflowStateService, WorkflowStateService>();
            services.AddSingleton<IDashboardService, DashboardService>();
            services.AddSingleton<IAuditService, AuditService>();
            services.AddSingleton<IValidator<AppSettings>, AppSettingsValidator>();
            return services;
        }
    }
}
