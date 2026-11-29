using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public sealed class DashboardService : IDashboardService
    {
        private readonly IAppSessionContext _session;
        private readonly IWorkflowStateService _workflow;
        private readonly IApplicationDatabaseRepository _appDatabase;
        private readonly AppSettings _settings;
        private readonly AppRuntimeInfo _runtime;
        private readonly ICurrentUserService _currentUser;
        private readonly IClock _clock;
        private readonly Lazy<HostInformation> _hostInformation;
        private AppDatabaseStatus _lastAppDatabaseStatus;

        public DashboardService(
            IAppSessionContext session,
            IWorkflowStateService workflow,
            IApplicationDatabaseRepository appDatabase,
            AppSettings settings,
            AppRuntimeInfo runtime,
            ICurrentUserService currentUser,
            IClock clock)
        {
            _session = Guard.NotNull(session, nameof(session));
            _workflow = Guard.NotNull(workflow, nameof(workflow));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _settings = Guard.NotNull(settings, nameof(settings));
            _runtime = Guard.NotNull(runtime, nameof(runtime));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _clock = Guard.NotNull(clock, nameof(clock));
            _hostInformation = new Lazy<HostInformation>(BuildHostInformation, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        public event EventHandler<AppDatabaseStatusEventArgs> AppDatabaseStatusChanged;

        public async Task<DashboardSnapshot> GetSnapshotAsync(bool checkAppDatabase, CancellationToken cancellationToken)
        {
            AppDatabaseStatus appDatabase = _lastAppDatabaseStatus;
            if (checkAppDatabase || appDatabase == null)
            {
                appDatabase = await _appDatabase.GetStatusAsync(cancellationToken).ConfigureAwait(false);
                _lastAppDatabaseStatus = appDatabase;
                EventHandler<AppDatabaseStatusEventArgs> handler = AppDatabaseStatusChanged;
                if (handler != null)
                {
                    handler(this, new AppDatabaseStatusEventArgs(appDatabase));
                }
            }

            SessionState session = _session.GetSnapshot();
            return new DashboardSnapshot
            {
                Session = session,
                Steps = _workflow.Evaluate(session),
                AppDatabase = appDatabase,
                Host = _hostInformation.Value,
                GeneratedAt = _clock.Now
            };
        }

        private HostInformation BuildHostInformation()
        {
            return new HostInformation
            {
                UserName = _currentUser.UserName,
                DisplayName = _currentUser.DisplayName,
                MachineName = _currentUser.MachineName,
                OperatingSystem = EnvironmentInfo.GetOperatingSystem(),
                DotNetVersion = EnvironmentInfo.GetDotNetFrameworkVersion(),
                ProcessArchitecture = EnvironmentInfo.GetProcessArchitecture(),
                ApplicationVersion = _runtime.Version,
                ScriptsFolder = _settings.ScriptsFolder,
                LogsFolder = _settings.LogsFolder,
                ReportsFolder = _settings.ReportsFolder,
                ApplicationStartedUtc = _runtime.StartedUtc
            };
        }
    }
}
