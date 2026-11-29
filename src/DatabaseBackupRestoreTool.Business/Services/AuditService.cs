using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Audit trail: every event goes to the log file; it is also stored in dbo.AuditLog when the
    /// application database is configured. After a database write failure, database writes are paused
    /// for <see cref="RetryPause"/> so an unavailable server does not slow every user action.
    /// </summary>
    public sealed class AuditService : IAuditService
    {
        public static readonly TimeSpan RetryPause = TimeSpan.FromMinutes(2);

        private readonly IAuditLogRepository _repository;
        private readonly IAppDatabaseConnectionFactory _connectionFactory;
        private readonly ICurrentUserService _currentUser;
        private readonly AppRuntimeInfo _runtime;
        private readonly IClock _clock;
        private readonly ISensitiveDataMasker _masker;
        private readonly IAppLogger _logger;
        private DateTime _databasePausedUntilUtc = DateTime.MinValue;

        public AuditService(
            IAuditLogRepository repository,
            IAppDatabaseConnectionFactory connectionFactory,
            ICurrentUserService currentUser,
            AppRuntimeInfo runtime,
            IClock clock,
            ISensitiveDataMasker masker,
            IAppLogger logger)
        {
            _repository = Guard.NotNull(repository, nameof(repository));
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _runtime = Guard.NotNull(runtime, nameof(runtime));
            _clock = Guard.NotNull(clock, nameof(clock));
            _masker = Guard.NotNull(masker, nameof(masker));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext("Audit");
        }

        public async Task RecordAsync(string category, string action, string outcome, string details = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            var entry = new AuditEntry
            {
                EventTimeUtc = _clock.UtcNow,
                UserName = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                Category = category,
                Action = action,
                Outcome = outcome,
                Details = _masker.Mask(details),
                CorrelationId = _runtime.AppSessionId
            };

            _logger.Information("AUDIT {Category}/{Action} {Outcome} by {User}: {Details}", entry.Category, entry.Action, entry.Outcome, entry.UserName, entry.Details ?? string.Empty);

            if (!_connectionFactory.IsConfigured || _clock.UtcNow < _databasePausedUntilUtc)
            {
                return;
            }

            try
            {
                await _repository.InsertAsync(entry, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The caller cancelled; the log entry above is the audit record.
            }
            catch (Exception ex)
            {
                _databasePausedUntilUtc = _clock.UtcNow.Add(RetryPause);
                _logger.Warning("Audit entry could not be stored in the application database ({ErrorType}: {Error}). Database auditing paused for {Minutes} minutes; events continue to be logged to file.",
                    ex.GetType().Name, ex.Message, RetryPause.TotalMinutes);
            }
        }
    }
}
