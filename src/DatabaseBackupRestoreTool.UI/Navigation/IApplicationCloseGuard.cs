namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>
    /// Implemented by module pages that run long operations in the background (they keep running when the user
    /// navigates to another page). Every open page is asked before the application closes.
    /// </summary>
    public interface IApplicationCloseGuard
    {
        /// <summary>Returns false to keep the application open (the page has told the user why).</summary>
        bool CanCloseApplication();
    }
}
