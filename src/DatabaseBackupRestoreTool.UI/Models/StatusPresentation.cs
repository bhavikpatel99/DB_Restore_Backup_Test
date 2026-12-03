using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.UI.Models
{
    /// <summary>Text and colour for a status value.</summary>
    public struct StatusDisplay
    {
        public StatusDisplay(string text, BadgeKind kind)
        {
            Text = text;
            Kind = kind;
        }

        public string Text { get; }

        public BadgeKind Kind { get; }
    }

    /// <summary>Central mapping from domain status values to UI text and colours, so every screen is consistent.</summary>
    public static class StatusPresentation
    {
        public static StatusDisplay ForWorkflowStep(WorkflowStepState state, bool isCurrent, bool isOptional)
        {
            switch (state)
            {
                case WorkflowStepState.Completed:
                    return new StatusDisplay("Completed", BadgeKind.Success);
                case WorkflowStepState.Failed:
                    return new StatusDisplay("Failed", BadgeKind.Danger);
                case WorkflowStepState.Available:
                    if (isCurrent)
                    {
                        return new StatusDisplay("Next", BadgeKind.Accent);
                    }

                    return isOptional ? new StatusDisplay("Optional", BadgeKind.Info) : new StatusDisplay("Ready", BadgeKind.Info);
                default:
                    return new StatusDisplay("Locked", BadgeKind.Neutral);
            }
        }

        public static StatusDisplay ForAppDatabase(AppDatabaseState state)
        {
            switch (state)
            {
                case AppDatabaseState.Ready:
                    return new StatusDisplay("App DB: Ready", BadgeKind.Success);
                case AppDatabaseState.NotConfigured:
                    return new StatusDisplay("App DB: Not configured", BadgeKind.Warning);
                case AppDatabaseState.NotInitialized:
                    return new StatusDisplay("App DB: Not deployed", BadgeKind.Warning);
                case AppDatabaseState.OutdatedSchema:
                    return new StatusDisplay("App DB: Update required", BadgeKind.Warning);
                case AppDatabaseState.Unreachable:
                    return new StatusDisplay("App DB: Unreachable", BadgeKind.Danger);
                default:
                    return new StatusDisplay("App DB: Checking...", BadgeKind.Neutral);
            }
        }

        public static StatusDisplay ForExecution(ExecutionOverallStatus? status)
        {
            if (!status.HasValue)
            {
                return new StatusDisplay("None", BadgeKind.Neutral);
            }

            switch (status.Value)
            {
                case ExecutionOverallStatus.Success:
                    return new StatusDisplay("SUCCESS", BadgeKind.Success);
                case ExecutionOverallStatus.Failed:
                    return new StatusDisplay("FAILED", BadgeKind.Danger);
                case ExecutionOverallStatus.PartialSuccess:
                    return new StatusDisplay("PARTIAL SUCCESS", BadgeKind.Warning);
                case ExecutionOverallStatus.Cancelled:
                    return new StatusDisplay("CANCELLED", BadgeKind.Neutral);
                case ExecutionOverallStatus.Running:
                    return new StatusDisplay("RUNNING", BadgeKind.Accent);
                case ExecutionOverallStatus.Interrupted:
                    return new StatusDisplay("INTERRUPTED", BadgeKind.Warning);
                default:
                    return new StatusDisplay("NO SCRIPTS", BadgeKind.Neutral);
            }
        }

        public static StatusDisplay ForScript(ScriptExecutionStatus status)
        {
            switch (status)
            {
                case ScriptExecutionStatus.Running:
                    return new StatusDisplay("Running", BadgeKind.Accent);
                case ScriptExecutionStatus.Passed:
                    return new StatusDisplay("Passed", BadgeKind.Success);
                case ScriptExecutionStatus.Failed:
                    return new StatusDisplay("Failed", BadgeKind.Danger);
                case ScriptExecutionStatus.Skipped:
                    return new StatusDisplay("Skipped", BadgeKind.Warning);
                default:
                    return new StatusDisplay("Pending", BadgeKind.Neutral);
            }
        }
    }
}
