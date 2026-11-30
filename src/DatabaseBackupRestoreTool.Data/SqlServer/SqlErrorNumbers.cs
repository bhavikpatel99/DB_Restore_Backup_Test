namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>SQL Server error numbers the application reacts to explicitly.</summary>
    public static class SqlErrorNumbers
    {
        /// <summary>Cannot open database requested by the login.</summary>
        public const int CannotOpenDatabase = 4060;

        /// <summary>Client-side command timeout.</summary>
        public const int Timeout = -2;

        /// <summary>Login failed for user.</summary>
        public const int LoginFailed = 18456;

        /// <summary>Could not find stored procedure.</summary>
        public const int StoredProcedureNotFound = 2812;

        /// <summary>Invalid object name.</summary>
        public const int InvalidObjectName = 208;

        /// <summary>The EXECUTE permission was denied.</summary>
        public const int PermissionDenied = 229;
    }
}
