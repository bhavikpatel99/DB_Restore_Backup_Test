using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>Registry of all modules and the workflow-step-to-module mapping.</summary>
    public static class ModuleCatalog
    {
        /// <summary>Phase delivered by this build; modules from later phases show a placeholder page.</summary>
        public const int CurrentPhase = 12;

        public static readonly IReadOnlyList<ModuleDescriptor> All = new[]
        {
            new ModuleDescriptor(AppModule.Dashboard, "WORKSPACE", "Dashboard",
                "Workflow progress, connection status and recent activity.",
                Glyphs.Home, 1, "Phase 1", "DashboardForm", new string[0]),

            new ModuleDescriptor(AppModule.DatabaseConnections, "WORKSPACE", "Database Connections",
                "Configure, test and save SQL Server connection profiles.",
                Glyphs.Link, 2, "Phase 2", "DatabaseConnectionForm", new[]
                {
                    "Server, instance or port, database and authentication type",
                    "SQL Server and Windows Authentication",
                    "Encryption and Trust Server Certificate options",
                    "Test Connection: version, server, database and duration",
                    "Make Connection: save reusable profiles; switch between them",
                    "Passwords encrypted with Windows DPAPI - never stored in plain text"
                }),

            new ModuleDescriptor(AppModule.DatabaseExplorer, "WORKSPACE", "Database Explorer",
                "Browse the structure and data of the connected server's databases.",
                Glyphs.TreeFolder, 13, "Phase 13", "DatabaseExplorerForm", new[]
                {
                    "Tree view: server, databases, tables, views, procedures, functions, triggers, schemas",
                    "Table tabs: data, columns, keys, indexes, constraints, dependencies, properties",
                    "Paged data with search, filter, sort, copy and export of selected records",
                    "Explicit edit mode with validation and parameterized INSERT / UPDATE / DELETE",
                    "Confirmation before bulk changes"
                }),

            new ModuleDescriptor(AppModule.RepositoryManagement, "SCRIPTS", "Repository Management",
                "Connect to GitHub and choose the repository, branch and script folder.",
                Glyphs.Library, 3, "Phase 3", "RepositoryManagementForm", new[]
                {
                    "GitHub provider (extensible to other providers)",
                    "Repository URL or owner/name; private repositories via access token",
                    "Test repository connection; list repositories and branches",
                    "Select the folder that contains the SQL scripts",
                    "Show the current commit SHA and last synchronisation time",
                    "Access tokens encrypted with Windows DPAPI"
                }),

            new ModuleDescriptor(AppModule.SqlScripts, "SCRIPTS", "SQL Scripts",
                "Download, review, select and execute SQL scripts.",
                Glyphs.Code, 4, "Phases 4 and 5", "SqlScriptExecutionForm", new[]
                {
                    "Download scripts to DatabaseScripts\\Repository\\Branch, preserving folders",
                    "Search, preview, select all / deselect all, compare with repository",
                    "Never overwrite locally modified files without confirmation",
                    "Execution grid: status, execution time, rows affected, error",
                    "Run Selected, Run All, Stop Execution, Clear Results, View Logs",
                    "GO batch separators, deterministic and configurable order",
                    "Stop on First Failure / Continue on Failure"
                }),

            new ModuleDescriptor(AppModule.SqlQueryEditor, "SCRIPTS", "SQL Query Editor",
                "Write and run queries against the connected database.",
                Glyphs.Edit, 12, "Phase 12", "SqlQueryEditorForm", new[]
                {
                    "Syntax highlighting, line numbers, formatting, find and replace, completion",
                    "Multiple query tabs, query history, open and save .sql files",
                    "Execute, Execute Selected, Execute Current Batch, Execute All, Cancel",
                    "Multiple result sets with status, duration, rows and SQL errors",
                    "Read-only mode, confirmation of destructive statements, configurable timeout"
                }),

            new ModuleDescriptor(AppModule.DataImport, "DATA", "Data Import",
                "Import Excel, CSV, JSON, XML or SQL INSERT files into a table.",
                Glyphs.Import, 10, "Phase 10", "DataImportForm", new[]
                {
                    "Excel (.xlsx, .xls), CSV, JSON, XML and SQL INSERT scripts",
                    "Preview, automatic and manual column mapping, validation report",
                    "Insert Only, Update Existing, Insert or Update, Replace Data",
                    "SqlBulkCopy in batches, transactions and rollback, import history"
                }),

            new ModuleDescriptor(AppModule.DataExport, "DATA", "Data Export",
                "Export tables to Excel, CSV, JSON, XML or SQL INSERT scripts.",
                Glyphs.Export, 11, "Phase 11", "DataExportForm", new[]
                {
                    "One or several tables, selected columns, filters and sorting",
                    "Excel (.xlsx), CSV, JSON, XML and SQL INSERT scripts",
                    "Structure and data, structure only or data only",
                    "Streaming for large tables, progress and a completion report"
                }),

            new ModuleDescriptor(AppModule.DatabaseBackup, "DATA", "Database Backup",
                "Create and verify Full, Differential and Transaction Log backups.",
                Glyphs.Save, 6, "Phase 6", "DatabaseBackupForm", new[]
                {
                    "Full, Differential and Transaction Log backups",
                    "Destination validated from the SQL Server service's point of view",
                    "Automatic pre-execution backup option",
                    "Names like RecruitmentDB_20261129_131500_PreExecution.bak",
                    "Progress, logs, backup history and RESTORE VERIFYONLY"
                }),

            new ModuleDescriptor(AppModule.DatabaseRestore, "DATA", "Database Restore",
                "Validate backups and restore them, preferably to a separate test database.",
                Glyphs.Restore, 7, "Phase 7", "DatabaseRestoreForm", new[]
                {
                    "Browse, validate and inspect backup files (HEADERONLY / FILELISTONLY)",
                    "Restore to a separate test database (e.g. RecruitmentDB_Test)",
                    "Explicit confirmation before overwriting a database",
                    "Production restore protection and active-connection checks",
                    "Restore progress and post-restore verification"
                }),

            new ModuleDescriptor(AppModule.SchemaComparison, "TOOLS", "Schema Comparison",
                "Compare two databases and generate a synchronization script.",
                Glyphs.Sync, 14, "Phase 14", "DatabaseSchemaComparisonForm", new[]
                {
                    "Two databases on one server or on two SQL Server instances",
                    "Tables, columns, data types, keys, indexes, views, procedures, functions, triggers",
                    "Only in source, only in target, different, identical",
                    "Synchronization script for review; never executed automatically"
                }),

            new ModuleDescriptor(AppModule.DatabaseObjectManager, "TOOLS", "Database Object Manager",
                "Stored procedures, views, functions and triggers.",
                Glyphs.Manage, 15, "Phase 15", "DatabaseObjectManagerForm", new[]
                {
                    "List, search and view definitions",
                    "Execute stored procedures with parameters, output parameters and return values",
                    "Export definitions and compare them between databases",
                    "Generate CREATE or ALTER scripts"
                }),

            new ModuleDescriptor(AppModule.ScriptTesting, "TOOLS", "Script Testing",
                "Run test scripts and object checks against a test database.",
                Glyphs.Diagnostic, 8, "Phase 8", "SqlScriptTestingForm", new[]
                {
                    "Select a test database, individual test scripts or run all",
                    "Object existence checks and stored-procedure tests",
                    "Expected versus actual result comparison",
                    "Detailed pass/fail results",
                    "Destructive tests blocked on production databases"
                }),

            new ModuleDescriptor(AppModule.ExecutionHistory, "RESULTS", "Execution History",
                "Browse and search previous execution sessions.",
                Glyphs.History, 9, "Phase 9", "ExecutionReportForm", new[]
                {
                    "All execution sessions stored in the application database",
                    "Search by date, database, repository or status",
                    "Open any previous report and its logs"
                }),

            new ModuleDescriptor(AppModule.Reports, "RESULTS", "Reports",
                "Execution reports with PDF, Excel, CSV and TXT exports.",
                Glyphs.Document, 9, "Phase 9", "ExecutionReportForm", new[]
                {
                    "Execution summary and script-level results",
                    "SUCCESS / FAILED / PARTIAL SUCCESS / CANCELLED / NO SCRIPTS",
                    "Export to PDF and Excel; logs to CSV and TXT",
                    "Detailed log viewer"
                }),

            new ModuleDescriptor(AppModule.Settings, "SYSTEM", "Settings",
                "Roles, production protection policy, audit log, security check and configuration.",
                Glyphs.Settings, 10, "the security baseline (completed in Phase 16)", "SettingsForm", new[]
                {
                    "Role-based access: Viewer, Developer, DBA, Administrator",
                    "Production protection policy and backup requirement",
                    "Audit log search and retention",
                    "Security self-check and configuration overview"
                })
        };

        public static ModuleDescriptor Get(AppModule module)
        {
            return All.First(m => m.Module == module);
        }

        /// <summary>Module where the user performs the given workflow step.</summary>
        public static AppModule GetModuleForStep(WorkflowStepId step)
        {
            switch (step)
            {
                case WorkflowStepId.EnterConnectionDetails:
                case WorkflowStepId.TestConnection:
                case WorkflowStepId.EstablishConnection:
                    return AppModule.DatabaseConnections;
                case WorkflowStepId.SelectRepository:
                case WorkflowStepId.SelectBranch:
                case WorkflowStepId.SelectScriptFolder:
                    return AppModule.RepositoryManagement;
                case WorkflowStepId.DownloadScripts:
                case WorkflowStepId.ReviewAndSelectScripts:
                case WorkflowStepId.ExecuteScripts:
                    return AppModule.SqlScripts;
                case WorkflowStepId.TakeBackup:
                    return AppModule.DatabaseBackup;
                case WorkflowStepId.TestDatabase:
                    return AppModule.ScriptTesting;
                default:
                    return AppModule.Reports;
            }
        }
    }
}
