using System;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Business.Services
{
    public sealed class AppSessionContext : IAppSessionContext
    {
        private readonly object _sync = new object();
        private SessionState _state = new SessionState();

        public event EventHandler Changed;

        public SessionState GetSnapshot()
        {
            lock (_sync)
            {
                return _state.Clone();
            }
        }

        public void Update(Action<SessionState> mutation)
        {
            Guard.NotNull(mutation, nameof(mutation));
            lock (_sync)
            {
                SessionState working = _state.Clone();
                mutation(working);
                _state = working;
            }

            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
