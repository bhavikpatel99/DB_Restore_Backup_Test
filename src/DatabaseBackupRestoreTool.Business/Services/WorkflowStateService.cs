using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Rules of the main workflow. Each step declares its prerequisites; a step is
    /// <see cref="WorkflowStepState.Locked"/> until all of them are completed. Optional steps (backup,
    /// testing) do not block later steps. The first available, not completed step is marked current.
    /// </summary>
    public sealed class WorkflowStateService : IWorkflowStateService
    {
        private static readonly IReadOnlyList<StepDefinition> Definitions = new[]
        {
            new StepDefinition(WorkflowStepId.EnterConnectionDetails, "Enter connection details",
                "Server, instance or port, database, authentication and encryption options.",
                s => s.HasConnectionDetails || s.IsConnected),

            new StepDefinition(WorkflowStepId.TestConnection, "Test the connection",
                "Validate the connection details without saving them.",
                s => s.ConnectionTestOutcome == OperationOutcome.Succeeded || s.IsConnected,
                s => s.ConnectionTestOutcome == OperationOutcome.Failed && !s.IsConnected,
                WorkflowStepId.EnterConnectionDetails),

            new StepDefinition(WorkflowStepId.EstablishConnection, "Establish and save the connection",
                "Save a reusable connection profile and connect to the database.",
                s => s.IsConnected, null, WorkflowStepId.TestConnection)
            {
                CompletedHint = s => string.Format(CultureInfo.CurrentCulture, "Connected to {0} / {1}", s.ServerName, s.DatabaseName)
            },

            new StepDefinition(WorkflowStepId.SelectRepository, "Select a Git repository",
                "Connect to GitHub and choose the repository that holds the SQL scripts.",
                s => !string.IsNullOrEmpty(s.RepositoryFullName))
            {
                CompletedHint = s => s.RepositoryFullName
            },

            new StepDefinition(WorkflowStepId.SelectBranch, "Select a branch",
                "Choose the branch to take the scripts from.",
                s => !string.IsNullOrEmpty(s.BranchName), null, WorkflowStepId.SelectRepository)
            {
                CompletedHint = s => s.BranchName
            },

            new StepDefinition(WorkflowStepId.SelectScriptFolder, "Select the SQL script folder",
                "Choose the repository folder that contains the .sql files.",
                s => !string.IsNullOrEmpty(s.ScriptFolderPath), null, WorkflowStepId.SelectBranch)
            {
                CompletedHint = s => s.ScriptFolderPath
            },

            new StepDefinition(WorkflowStepId.DownloadScripts, "Download SQL scripts",
                "Download the scripts into the local DatabaseScripts folder.",
                s => s.DownloadedScriptCount > 0, null, WorkflowStepId.SelectScriptFolder)
            {
                CompletedHint = s => string.Format(CultureInfo.CurrentCulture, "{0} script(s) at commit {1}", s.DownloadedScriptCount, FormatHelper.ShortSha(s.CommitSha))
            },

            new StepDefinition(WorkflowStepId.ReviewAndSelectScripts, "Review and select scripts",
                "Preview the scripts and select the ones to execute.",
                s => s.SelectedScriptCount > 0, null, WorkflowStepId.DownloadScripts)
            {
                CompletedHint = s => string.Format(CultureInfo.CurrentCulture, "{0} script(s) selected", s.SelectedScriptCount)
            },

            new StepDefinition(WorkflowStepId.TakeBackup, "Take a database backup",
                "Recommended: back up the database before running scripts.",
                s => s.BackupOutcome == OperationOutcome.Succeeded,
                s => s.BackupOutcome == OperationOutcome.Failed,
                WorkflowStepId.EstablishConnection)
            {
                IsOptional = true,
                CompletedHint = s => s.LastBackupFile
            },

            new StepDefinition(WorkflowStepId.ExecuteScripts, "Execute scripts",
                "Run the selected scripts or Run All, with live progress.",
                s => s.LastExecutionStatus == ExecutionOverallStatus.Success,
                s => s.LastExecutionStatus == ExecutionOverallStatus.Failed
                     || s.LastExecutionStatus == ExecutionOverallStatus.PartialSuccess
                     || s.LastExecutionStatus == ExecutionOverallStatus.Cancelled,
                WorkflowStepId.EstablishConnection, WorkflowStepId.ReviewAndSelectScripts)
            {
                CompletedHint = s => string.Format(CultureInfo.CurrentCulture, "{0} passed, {1} failed", s.LastExecutionPassed, s.LastExecutionFailed)
            },

            new StepDefinition(WorkflowStepId.TestDatabase, "Test database objects and scripts",
                "Run test scripts and object checks against a test database.",
                s => s.LastTestRunStatus == ExecutionOverallStatus.Success,
                s => s.LastTestRunStatus == ExecutionOverallStatus.Failed
                     || s.LastTestRunStatus == ExecutionOverallStatus.PartialSuccess
                     || s.LastTestRunStatus == ExecutionOverallStatus.Cancelled,
                WorkflowStepId.EstablishConnection)
            {
                IsOptional = true
            },

            new StepDefinition(WorkflowStepId.ViewReport, "View report and logs",
                "Review the execution report, export it and inspect the logs.",
                s => s.ReportViewed)
            {
                // The report is available as soon as an execution or a test run has produced results,
                // whether or not it succeeded.
                AvailabilityOverride = s => HasResults(s.LastExecutionStatus) || HasResults(s.LastTestRunStatus),
                LockedHint = "Execute scripts or run tests first"
            }
        };

        public IReadOnlyList<WorkflowStepStatus> Evaluate(SessionState state)
        {
            Guard.NotNull(state, nameof(state));

            var results = new Dictionary<WorkflowStepId, WorkflowStepStatus>();
            foreach (StepDefinition definition in Definitions)
            {
                var status = new WorkflowStepStatus
                {
                    StepId = definition.Id,
                    Title = definition.Title,
                    Description = definition.Description,
                    IsOptional = definition.IsOptional
                };

                bool prerequisitesMet = definition.AvailabilityOverride != null
                    ? definition.AvailabilityOverride(state)
                    : definition.Prerequisites.All(p => results[p].State == WorkflowStepState.Completed);

                if (definition.IsCompleted(state))
                {
                    status.State = WorkflowStepState.Completed;
                    status.Hint = definition.CompletedHint != null ? definition.CompletedHint(state) : "Completed";
                }
                else if (!prerequisitesMet)
                {
                    status.State = WorkflowStepState.Locked;
                    status.Hint = definition.LockedHint ?? "Requires step " + string.Join(", ", definition.Prerequisites.Select(p => ((int)p).ToString(CultureInfo.InvariantCulture)));
                }
                else if (definition.IsFailed != null && definition.IsFailed(state))
                {
                    status.State = WorkflowStepState.Failed;
                    status.Hint = "Last attempt failed - review and retry";
                }
                else
                {
                    status.State = WorkflowStepState.Available;
                    status.Hint = definition.IsOptional ? "Recommended" : "Ready";
                }

                results[definition.Id] = status;
            }

            List<WorkflowStepStatus> ordered = results.Values.OrderBy(s => s.Number).ToList();
            WorkflowStepStatus current = ordered.FirstOrDefault(s => !s.IsOptional && (s.State == WorkflowStepState.Available || s.State == WorkflowStepState.Failed))
                                         ?? ordered.FirstOrDefault(s => s.State == WorkflowStepState.Available || s.State == WorkflowStepState.Failed);
            if (current != null)
            {
                current.IsCurrent = true;
            }

            return ordered;
        }

        private static bool HasResults(ExecutionOverallStatus? status)
        {
            return status.HasValue && status.Value != ExecutionOverallStatus.NoScripts;
        }

        private sealed class StepDefinition
        {
            public StepDefinition(
                WorkflowStepId id,
                string title,
                string description,
                Func<SessionState, bool> isCompleted,
                Func<SessionState, bool> isFailed = null,
                params WorkflowStepId[] prerequisites)
            {
                Id = id;
                Title = title;
                Description = description;
                IsCompleted = isCompleted;
                IsFailed = isFailed;
                Prerequisites = prerequisites ?? new WorkflowStepId[0];
            }

            public WorkflowStepId Id { get; }
            public string Title { get; }
            public string Description { get; }
            public Func<SessionState, bool> IsCompleted { get; }
            public Func<SessionState, bool> IsFailed { get; }
            public WorkflowStepId[] Prerequisites { get; }
            public bool IsOptional { get; set; }
            public Func<SessionState, string> CompletedHint { get; set; }
            public Func<SessionState, bool> AvailabilityOverride { get; set; }
            public string LockedHint { get; set; }
        }
    }
}
