namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Why a target connection is opened; affects pooling and the initial database.</summary>
    public enum ConnectionPurpose
    {
        /// <summary>Connection test: no pooling, so every test really authenticates against the server.</summary>
        Test,

        /// <summary>Normal work (script execution, backup): pooled.</summary>
        Work,

        /// <summary>Server-level browsing (list databases): connects to master, no pooling.</summary>
        ServerBrowse
    }
}
