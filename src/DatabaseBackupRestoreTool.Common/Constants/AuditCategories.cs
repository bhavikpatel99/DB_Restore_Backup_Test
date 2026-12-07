namespace DatabaseBackupRestoreTool.Common.Constants
{
    /// <summary>Category values used for audit-log entries.</summary>
    public static class AuditCategories
    {
        public const string Application = "Application";
        public const string Connection = "Connection";
        public const string Repository = "Repository";
        public const string Scripts = "Scripts";
        public const string Execution = "Execution";
        public const string Backup = "Backup";
        public const string Restore = "Restore";
        public const string Testing = "Testing";
        public const string Report = "Report";
        public const string Security = "Security";
        public const string DataImport = "DataImport";
        public const string DataExport = "DataExport";
        public const string Query = "Query";
        public const string DatabaseExplorer = "DatabaseExplorer";
    }

    /// <summary>Outcome values used for audit-log entries.</summary>
    public static class AuditOutcomes
    {
        public const string Success = "Success";
        public const string Failure = "Failure";
        public const string Info = "Info";
    }
}
