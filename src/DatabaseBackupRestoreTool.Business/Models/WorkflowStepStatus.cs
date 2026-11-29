using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Evaluated state of one workflow step for display.</summary>
    public sealed class WorkflowStepStatus
    {
        public WorkflowStepId StepId { get; set; }

        public int Number => (int)StepId;

        public string Title { get; set; }

        public string Description { get; set; }

        public WorkflowStepState State { get; set; }

        /// <summary>True for the first step that is available but not yet completed ("do this next").</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Optional steps (backup, testing) never block later steps.</summary>
        public bool IsOptional { get; set; }

        /// <summary>Short status text, e.g. "Connected to SQL01 / RecruitmentDB" or "Complete step 3 first".</summary>
        public string Hint { get; set; }
    }
}
