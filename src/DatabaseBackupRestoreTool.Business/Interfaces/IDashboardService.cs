using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    public interface IDashboardService
    {
        /// <summary>
        /// Raised whenever the application database has been checked (possibly on a background thread),
        /// so that other views (header badge, status bar) can show the latest status.
        /// </summary>
        event EventHandler<AppDatabaseStatusEventArgs> AppDatabaseStatusChanged;

        /// <summary>Builds the dashboard data. When <paramref name="checkAppDatabase"/> is false the last known app-database status is reused.</summary>
        Task<DashboardSnapshot> GetSnapshotAsync(bool checkAppDatabase, CancellationToken cancellationToken);
    }

    public sealed class AppDatabaseStatusEventArgs : EventArgs
    {
        public AppDatabaseStatusEventArgs(AppDatabaseStatus status)
        {
            Status = status;
        }

        public AppDatabaseStatus Status { get; }
    }
}
