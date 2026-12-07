using System;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.UI.Forms;

namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>Creates the page (form) for a module.</summary>
    public interface IModuleFormFactory
    {
        Form Create(AppModule module);
    }

    /// <summary>
    /// Resolves module forms from the DI container. Modules whose phase is not delivered yet get a
    /// <see cref="ModulePlaceholderForm"/>; each later phase replaces one placeholder with its real form.
    /// </summary>
    public sealed class ModuleFormFactory : IModuleFormFactory
    {
        private readonly IServiceProvider _services;

        public ModuleFormFactory(IServiceProvider services)
        {
            _services = services;
        }

        public Form Create(AppModule module)
        {
            switch (module)
            {
                case AppModule.Dashboard:
                    return _services.GetRequiredService<DashboardForm>();
                case AppModule.DatabaseConnections:
                    return _services.GetRequiredService<DatabaseConnectionForm>();
                case AppModule.RepositoryManagement:
                    return _services.GetRequiredService<RepositoryManagementForm>();
                case AppModule.DatabaseBackup:
                    return _services.GetRequiredService<DatabaseBackupForm>();
                case AppModule.DatabaseRestore:
                    return _services.GetRequiredService<DatabaseRestoreForm>();
                case AppModule.DataImport:
                    return _services.GetRequiredService<DataImportForm>();
                case AppModule.DataExport:
                    return _services.GetRequiredService<DataExportForm>();
                case AppModule.ScriptTesting:
                    return _services.GetRequiredService<SqlScriptTestingForm>();
                case AppModule.SqlScripts:
                    return _services.GetRequiredService<SqlScriptExecutionForm>();
                case AppModule.SqlQueryEditor:
                    return _services.GetRequiredService<SqlQueryEditorForm>();
                case AppModule.DatabaseExplorer:
                    return _services.GetRequiredService<DatabaseExplorerForm>();
                case AppModule.ExecutionHistory:
                case AppModule.Reports:
                    var reports = _services.GetRequiredService<ExecutionReportForm>();
                    reports.ConfigureFor(module);
                    return reports;
                case AppModule.Settings:
                    return _services.GetRequiredService<SettingsForm>();
                default:
                    var placeholder = _services.GetRequiredService<ModulePlaceholderForm>();
                    placeholder.Configure(ModuleCatalog.Get(module));
                    return placeholder;
            }
        }
    }
}
