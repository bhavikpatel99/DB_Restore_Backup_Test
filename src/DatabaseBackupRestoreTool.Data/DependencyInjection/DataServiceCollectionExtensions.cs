using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Explorer;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Data.Preferences;
using DatabaseBackupRestoreTool.Data.QueryHistory;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.Schema;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Data.DependencyInjection
{
    public static class DataServiceCollectionExtensions
    {
        /// <summary>Registers Data-layer repositories and connection factories.</summary>
        public static IServiceCollection AddDataServices(this IServiceCollection services)
        {
            services.AddSingleton<IAppDatabaseConnectionFactory, AppDatabaseConnectionFactory>();
            services.AddSingleton<IApplicationDatabaseRepository, ApplicationDatabaseRepository>();
            services.AddSingleton<IAuditLogRepository, AuditLogRepository>();
            services.AddSingleton<IConnectionProfileRepository, ConnectionProfileRepository>();
            services.AddSingleton<ITargetConnectionStringFactory, TargetConnectionStringFactory>();
            services.AddSingleton<ISqlServerProbe, SqlServerProbe>();
            services.AddSingleton<IRepositoryProfileRepository, RepositoryProfileRepository>();
            services.AddSingleton<IGitRepositoryProvider, GitHubRepositoryProvider>();
            services.AddSingleton<IGitProviderFactory, GitProviderFactory>();
            services.AddSingleton<ILocalScriptStore, LocalScriptStore>();
            services.AddSingleton<ISqlScriptAnalyzer, SqlScriptAnalyzer>();
            services.AddSingleton<ISqlScriptExecutor, SqlScriptExecutor>();
            services.AddSingleton<IExecutionHistoryRepository, ExecutionHistoryRepository>();
            services.AddSingleton<ISqlBackupOperations, SqlBackupOperations>();
            services.AddSingleton<IBackupHistoryRepository, BackupHistoryRepository>();
            services.AddSingleton<ISqlRestoreOperations, SqlRestoreOperations>();
            services.AddSingleton<IRestoreHistoryRepository, RestoreHistoryRepository>();
            services.AddSingleton<ISqlObjectInspector, SqlObjectInspector>();
            services.AddSingleton<ITestRunRepository, TestRunRepository>();
            services.AddSingleton<IUserPreferencesStore, UserPreferencesStore>();
            services.AddSingleton<ISecurityRepository, SecurityRepository>();
            services.AddSingleton<IDataOperationRepository, DataOperationRepository>();
            services.AddSingleton<ITableDefinitionReader, SqlTableDefinitionReader>();
            services.AddSingleton<ISqlTableExporter, SqlTableExporter>();
            services.AddSingleton<IExportWriterFactory, ExportWriterFactory>();
            services.AddSingleton<IImportFileReaderFactory, ImportFileReaderFactory>();
            services.AddSingleton<ISqlTableImporter, SqlTableImporter>();
            services.AddSingleton<ISqlQueryAnalyzer, SqlQueryAnalyzer>();
            services.AddSingleton<ISqlQuerySessionFactory, SqlQuerySessionFactory>();
            services.AddSingleton<ISqlCatalogReader, SqlCatalogReader>();
            services.AddSingleton<ILocalQueryHistoryStore, LocalQueryHistoryStore>();
            services.AddSingleton<ISqlDatabaseBrowser, SqlDatabaseBrowser>();
            services.AddSingleton<ISqlTablePageReader, SqlTablePageReader>();
            services.AddSingleton<ISqlTableEditor, SqlTableEditor>();
            return services;
        }
    }
}
