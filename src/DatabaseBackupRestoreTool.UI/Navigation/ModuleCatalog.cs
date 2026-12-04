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
        public const int CurrentPhase = 10;

        public static readonly IReadOnlyList<ModuleDescriptor> All = new[]
        {
            new ModuleDescriptor(AppModule.Dashboard, "OVERVIEW", "Dashboard",
                "Workflow progress, connection status and recent activity.",
                Glyphs.Home, 1, "Phase 1", "DashboardForm", new string[0]),

            new ModuleDescriptor(AppModule.DatabaseConnections, "WORKFLOW", "Database Connections",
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

            new ModuleDescriptor(AppModule.RepositoryManagement, "WORKFLOW", "Repository Management",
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

            new ModuleDescriptor(AppModule.SqlScripts, "WORKFLOW", "SQL Scripts",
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

            new ModuleDescriptor(AppModule.DatabaseBackup, "DATABASE", "Database Backup",
                "Create and verify Full, Differential and Transaction Log backups.",
                Glyphs.Save, 6, "Phase 6", "DatabaseBackupForm", new[]
                {
                    "Full, Differential and Transaction Log backups",
                    "Destination validated from the SQL Server service's point of view",
                    "Automatic pre-execution backup option",
                    "Names like RecruitmentDB_20261129_131500_PreExecution.bak",
                    "Progress, logs, backup history and RESTORE VERIFYONLY"
                }),

            new ModuleDescriptor(AppModule.DatabaseRestore, "DATABASE", "Database Restore",
                "Validate backups and restore them, preferably to a separate test database.",
                Glyphs.Restore, 7, "Phase 7", "DatabaseRestoreForm", new[]
                {
                    "Browse, validate and inspect backup files (HEADERONLY / FILELISTONLY)",
                    "Restore to a separate test database (e.g. RecruitmentDB_Test)",
                    "Explicit confirmation before overwriting a database",
                    "Production restore protection and active-connection checks",
                    "Restore progress and post-restore verification"
                }),

            new ModuleDescriptor(AppModule.ScriptTesting, "DATABASE", "Script Testing",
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
                Glyphs.Settings, 10, "Phase 10", "SettingsForm", new[]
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
