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
            services.AddSingleton<IAuthorizationService, AuthorizationService>();
            services.AddSingleton<ISecurityAdministrationService, SecurityAdministrationService>();
            services.AddSingleton<IValidator<AppSettings>, AppSettingsValidator>();
            services.AddSingleton<IProductionDetector, ProductionDetector>();
            services.AddSingleton<IActiveConnectionContext, ActiveConnectionContext>();
            services.AddSingleton<IConnectionService, ConnectionService>();
            services.AddSingleton<IActiveRepositoryContext, ActiveRepositoryContext>();
            services.AddSingleton<IRepositoryService, RepositoryService>();
            services.AddSingleton<IScriptWorkspaceService, ScriptWorkspaceService>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton<IRestoreService, RestoreService>();
            services.AddSingleton<ITestingService, TestingService>();
            services.AddSingleton<IScriptExecutionService, ScriptExecutionService>();
            services.AddSingleton<IReportService, ReportService>();
            services.AddSingleton<IDataImportService, DataImportService>();
            services.AddSingleton<IDataExportService, DataExportService>();
            services.AddSingleton<IQueryEditorService, QueryEditorService>();
            services.AddSingleton<IDatabaseExplorerService, DatabaseExplorerService>();
            return services;
        }
    }
}
