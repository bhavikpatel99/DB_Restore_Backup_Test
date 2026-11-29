using System;
using DatabaseBackupRestoreTool.UI.Models;

namespace DatabaseBackupRestoreTool.UI.Services
{
    /// <summary>Lets any page show a short message in the main window's status bar.</summary>
    public interface IStatusService
    {
        /// <summary>Raised on the calling thread; subscribers marshal to the UI thread.</summary>
        event EventHandler<StatusMessageEventArgs> StatusChanged;

        void SetStatus(string message, BadgeKind kind = BadgeKind.Neutral);
    }

    public sealed class StatusMessageEventArgs : EventArgs
    {
        public StatusMessageEventArgs(string message, BadgeKind kind)
        {
            Message = message;
            Kind = kind;
        }

        public string Message { get; }

        public BadgeKind Kind { get; }
    }

    public sealed class StatusService : IStatusService
    {
        public event EventHandler<StatusMessageEventArgs> StatusChanged;

        public void SetStatus(string message, BadgeKind kind = BadgeKind.Neutral)
        {
            EventHandler<StatusMessageEventArgs> handler = StatusChanged;
            if (handler != null)
            {
                handler(this, new StatusMessageEventArgs(message ?? string.Empty, kind));
            }
        }
    }
}
