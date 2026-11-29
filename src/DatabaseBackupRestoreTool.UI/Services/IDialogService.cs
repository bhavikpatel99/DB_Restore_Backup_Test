namespace DatabaseBackupRestoreTool.UI.Services
{
    /// <summary>Consistent message boxes and confirmations, always owned by the main window.</summary>
    public interface IDialogService
    {
        void ShowInfo(string title, string message);

        void ShowWarning(string title, string message);

        /// <summary>Shows an error; <paramref name="details"/> (already masked) is appended for support purposes.</summary>
        void ShowError(string title, string message, string details = null);

        /// <summary>Yes/No question; the default button is No.</summary>
        bool Confirm(string title, string message);
    }
}
