using System;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.GitHub;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public sealed class ActiveRepositoryContext : IActiveRepositoryContext
    {
        private readonly ISecretProtector _protector;
        private readonly object _sync = new object();
        private ActiveRepository _current;

        public ActiveRepositoryContext(ISecretProtector protector)
        {
            _protector = Guard.NotNull(protector, nameof(protector));
        }

        public event EventHandler Changed;

        public ActiveRepository Current
        {
            get
            {
                lock (_sync)
                {
                    return _current;
                }
            }
        }

        public bool HasRepository => Current != null;

        public void Set(ActiveRepository repository)
        {
            Guard.NotNull(repository, nameof(repository));
            lock (_sync)
            {
                _current = repository;
            }

            Raise();
        }

        public void Clear()
        {
            lock (_sync)
            {
                _current = null;
            }

            Raise();
        }

        public GitApiContext CreateApiContext()
        {
            ActiveRepository repository = Current;
            if (repository == null)
            {
                throw new InvalidOperationException("No repository is selected. Select a repository, branch and script folder first.");
            }

            return new GitApiContext(repository.Settings.ApiBaseUrl,
                repository.ProtectedToken == null ? null : _protector.Unprotect(repository.ProtectedToken));
        }

        private void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
