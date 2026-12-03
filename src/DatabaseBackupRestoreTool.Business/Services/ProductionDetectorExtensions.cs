using System;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public static class ProductionDetectorExtensions
    {
        /// <summary>
        /// Whether a database of the connected server is production: its name, the server or the instance matches a
        /// production pattern, or it is the database of a connection profile whose environment is Production.
        /// </summary>
        public static ProductionAssessment AssessDatabase(this IProductionDetector detector, ConnectionSettings settings, string databaseName)
        {
            Guard.NotNull(detector, nameof(detector));
            Guard.NotNull(settings, nameof(settings));
            ConnectionSettings candidate = settings.Clone();
            candidate.DatabaseName = databaseName;
            candidate.ProfileName = null;
            bool profileDatabase = string.Equals(settings.DatabaseName, databaseName, StringComparison.OrdinalIgnoreCase);
            candidate.Environment = profileDatabase ? settings.Environment : DatabaseEnvironment.Development;
            return detector.Assess(candidate);
        }
    }
}
