using System;
using System.Windows.Forms;

namespace DatabaseBackupRestoreTool.UI.Navigation
{
    public interface INavigationService
    {
        event EventHandler<NavigatedEventArgs> Navigated;

        AppModule? Current { get; }

        /// <summary>Sets the container that hosts module pages. Called once by the main window.</summary>
        void AttachHost(Control host);

        /// <summary>Shows the module's page; returns false when the current page refused to be left.</summary>
        bool NavigateTo(AppModule module);

        /// <summary>Shows the module's page and hands it <paramref name="request"/> (when the page accepts requests).</summary>
        bool NavigateTo(AppModule module, ModuleRequest request);

        /// <summary>Re-runs <see cref="IModulePage.OnNavigatedTo"/> on the current page.</summary>
        void RefreshCurrent();
    }

    public sealed class NavigatedEventArgs : EventArgs
    {
        public NavigatedEventArgs(ModuleDescriptor descriptor)
        {
            Descriptor = descriptor;
        }

        public ModuleDescriptor Descriptor { get; }
    }
}
