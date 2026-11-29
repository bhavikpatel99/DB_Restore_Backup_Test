namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>Implemented by forms hosted in the main window's content area.</summary>
    public interface IModulePage
    {
        /// <summary>Called on the UI thread each time the page becomes visible.</summary>
        void OnNavigatedTo();

        /// <summary>
        /// Return false to keep the user on the page (for example while scripts are executing).
        /// The page is responsible for telling the user why.
        /// </summary>
        bool CanNavigateAway();
    }
}
