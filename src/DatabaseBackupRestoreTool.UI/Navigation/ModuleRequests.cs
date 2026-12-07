namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>Something a page is asked to show when another page navigates to it (a table, a script).</summary>
    public abstract class ModuleRequest
    {
    }

    /// <summary>Open a table of a database of the active server (Data Import, Data Export).</summary>
    public sealed class OpenTableRequest : ModuleRequest
    {
        public string DatabaseName { get; set; }

        public string Schema { get; set; }

        public string Table { get; set; }

        public string FullName => Schema + "." + Table;
    }

    /// <summary>Open a script in a new Query Editor tab. The script is never run automatically.</summary>
    public sealed class OpenQueryRequest : ModuleRequest
    {
        public string DatabaseName { get; set; }

        public string Script { get; set; }
    }

    /// <summary>Implemented by pages that accept a <see cref="ModuleRequest"/>.</summary>
    public interface IModuleRequestTarget
    {
        /// <summary>
        /// Called on the UI thread before <see cref="IModulePage.OnNavigatedTo"/>. The page applies the request when its data
        /// is loaded, or tells the user why it cannot (for example while an operation is running).
        /// </summary>
        void Accept(ModuleRequest request);
    }
}
