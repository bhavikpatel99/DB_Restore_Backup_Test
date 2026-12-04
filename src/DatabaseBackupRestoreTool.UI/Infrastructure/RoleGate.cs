using System;
using System.Collections.Generic;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.UI.Infrastructure
{
    /// <summary>
    /// Role-based enabling of a page's buttons. The page calls <see cref="Apply"/> from its UpdateButtons method with
    /// the state it would use anyway; the gate disables what the user's role does not allow and puts the reason in the
    /// tooltip. When the role changes (it is read in the background and refreshed periodically) the page's
    /// UpdateButtons runs again on the UI thread. The business services check the same permissions themselves, so the
    /// gate is a convenience, not the protection.
    /// </summary>
    public sealed class RoleGate : IDisposable
    {
        private readonly IAuthorizationService _authorization;
        private readonly Control _owner;
        private readonly Action _onChanged;
        private readonly Dictionary<Control, string> _originalToolTips = new Dictionary<Control, string>();
        private bool _disposed;

        public RoleGate(IAuthorizationService authorization, Control owner, Action onChanged)
        {
            _authorization = authorization;
            _owner = owner;
            _onChanged = onChanged;
            _authorization.Changed += Authorization_Changed;
        }

        /// <summary>Tooltip component of the page (set after InitializeComponent); the denial reason is shown there.</summary>
        public ToolTip ToolTip { get; set; }

        public bool Allows(AppPermission permission)
        {
            return _authorization.Has(permission);
        }

        /// <summary>Sets <c>Enabled</c> to <paramref name="enabled"/> when the role allows the permission, otherwise false with the reason as tooltip.</summary>
        public void Apply(Control control, AppPermission permission, bool enabled)
        {
            if (control == null)
            {
                return;
            }

            string original;
            if (!_originalToolTips.TryGetValue(control, out original))
            {
                original = ToolTip == null ? null : ToolTip.GetToolTip(control);
                _originalToolTips[control] = original;
            }

            string denial = _authorization.DescribeDenial(permission);
            control.Enabled = enabled && denial == null;
            if (ToolTip != null)
            {
                ToolTip.SetToolTip(control, denial ?? original);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _authorization.Changed -= Authorization_Changed;
        }

        private void Authorization_Changed(object sender, EventArgs e)
        {
            if (_disposed || _owner.IsDisposed || !_owner.IsHandleCreated || _onChanged == null)
            {
                return;
            }

            try
            {
                _owner.BeginInvoke(new Action(() =>
                {
                    if (!_disposed && !_owner.IsDisposed)
                    {
                        _onChanged();
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // The window is closing.
            }
        }
    }
}
