using System.Collections.Generic;
using DatabaseBackupRestoreTool.Business.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>Evaluates the 12-step workflow from the session state (pure logic, no I/O).</summary>
    public interface IWorkflowStateService
    {
        IReadOnlyList<WorkflowStepStatus> Evaluate(SessionState state);
    }
}
