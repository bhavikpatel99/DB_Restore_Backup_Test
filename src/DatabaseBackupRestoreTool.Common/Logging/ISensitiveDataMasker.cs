namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>Removes secrets (passwords, tokens, credentials in URLs) from free text.</summary>
    public interface ISensitiveDataMasker
    {
        /// <summary>Returns <paramref name="text"/> with every recognised secret replaced; null stays null.</summary>
        string Mask(string text);
    }
}
