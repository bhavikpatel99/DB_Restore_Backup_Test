namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>Loads <see cref="AppSettings"/> from a configuration source.</summary>
    public interface IAppSettingsProvider
    {
        AppSettings Load();
    }
}
