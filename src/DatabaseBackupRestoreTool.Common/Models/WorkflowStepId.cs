namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>The twelve steps of the main application workflow, in order.</summary>
    public enum WorkflowStepId
    {
        EnterConnectionDetails = 1,
        TestConnection = 2,
        EstablishConnection = 3,
        SelectRepository = 4,
        SelectBranch = 5,
        SelectScriptFolder = 6,
        DownloadScripts = 7,
        ReviewAndSelectScripts = 8,
        TakeBackup = 9,
        ExecuteScripts = 10,
        TestDatabase = 11,
        ViewReport = 12
    }

    /// <summary>Display state of a workflow step.</summary>
    public enum WorkflowStepState
    {
        /// <summary>Prerequisite steps are not complete yet.</summary>
        Locked,

        /// <summary>The step can be performed now.</summary>
        Available,

        Completed,

        /// <summary>The last attempt of this step failed.</summary>
        Failed
    }
}
