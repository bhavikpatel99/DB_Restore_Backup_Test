using System;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public sealed class ActiveConnectionContext : IActiveConnectionContext
    {
        private readonly ITargetConnectionStringFactory _connectionStrings;
        private readonly ISecretProtector _protector;
        private readonly object _sync = new object();
        private ActiveConnection _current;

        public ActiveConnectionContext(ITargetConnectionStringFactory connectionStrings, ISecretProtector protector)
        {
            _connectionStrings = Guard.NotNull(connectionStrings, nameof(connectionStrings));
            _protector = Guard.NotNull(protector, nameof(protector));
        }

        public event EventHandler Changed;

        public ActiveConnection Current
        {
            get
            {
                lock (_sync)
                {
                    return _current;
                }
            }
        }

        public bool IsConnected => Current != null;

        public void Set(ActiveConnection connection)
        {
            Guard.NotNull(connection, nameof(connection));
            lock (_sync)
            {
                _current = connection;
            }

            RaiseChanged();
        }

        public void Clear()
        {
            lock (_sync)
            {
                _current = null;
            }

            RaiseChanged();
        }

        public string BuildConnectionString(ConnectionPurpose purpose)
        {
            ActiveConnection connection = Current;
            if (connection == null)
            {
                throw new InvalidOperationException("No database connection is active. Establish a connection first.");
            }

            string password = connection.Settings.AuthenticationType == SqlAuthenticationType.SqlServer && connection.ProtectedPassword != null
                ? _protector.Unprotect(connection.ProtectedPassword)
                : null;
            return _connectionStrings.Build(connection.Settings, password, purpose);
        }

        private void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
