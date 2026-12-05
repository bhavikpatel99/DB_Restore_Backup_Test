using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.UI.Infrastructure
{
    /// <summary>
    /// Role-based enabling of a page's buttons. The page calls <see cref="Apply"/> from its UpdateButtons method with
    /// the state it would use anyway; the gate disables what the user's role does not allow and puts the reason in the
    /// tooltip. Windows shows no tooltips for disabled controls, so the gate also watches the mouse over the parent
    /// container and shows the reason there. When the role changes (it is read in the background and refreshed periodically) the page's
    /// UpdateButtons runs again on the UI thread. The business services check the same permissions themselves, so the
    /// gate is a convenience, not the protection.
    /// </summary>
    public sealed class RoleGate : IDisposable
    {
        private readonly IAuthorizationService _authorization;
        private readonly Control _owner;
        private readonly Action _onChanged;
        private readonly Dictionary<Control, string> _originalToolTips = new Dictionary<Control, string>();
        private readonly Dictionary<Control, string> _denials = new Dictionary<Control, string>();
        private readonly HashSet<Control> _watchedParents = new HashSet<Control>();
        private Control _shownFor;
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

            string denial = Wrap(_authorization.DescribeDenial(permission));
            control.Enabled = enabled && denial == null;
            if (ToolTip != null)
            {
                ToolTip.SetToolTip(control, denial ?? original);
            }

            if (denial == null)
            {
                _denials.Remove(control);
            }
            else
            {
                _denials[control] = denial;
                WatchParent(control.Parent);
            }
        }

        private void WatchParent(Control parent)
        {
            if (parent == null || !_watchedParents.Add(parent))
            {
                return;
            }

            parent.MouseMove += Parent_MouseMove;
            parent.MouseLeave += Parent_MouseLeave;
        }

        private void Parent_MouseMove(object sender, MouseEventArgs e)
        {
            var parent = (Control)sender;
            Control hovered = null;
            string denial = null;
            foreach (KeyValuePair<Control, string> entry in _denials)
            {
                Control control = entry.Key;
                if (control.Parent == parent && control.Visible && !control.Enabled && control.Bounds.Contains(e.Location))
                {
                    hovered = control;
                    denial = entry.Value;
                    break;
                }
            }

            if (hovered == _shownFor || ToolTip == null)
            {
                return;
            }

            if (_shownFor != null)
            {
                ToolTip.Hide(parent);
            }

            _shownFor = hovered;
            if (hovered != null)
            {
                ToolTip.Show(denial, parent, new Point(hovered.Left, hovered.Bottom + 4), 8000);
            }
        }

        private void Parent_MouseLeave(object sender, EventArgs e)
        {
            if (_shownFor != null && ToolTip != null)
            {
                ToolTip.Hide((Control)sender);
            }

            _shownFor = null;
        }

        /// <summary>Breaks a long reason into lines of about 70 characters (tooltips do not wrap by themselves).</summary>
        internal static string Wrap(string text)
        {
            const int Width = 70;
            if (text == null || text.Length <= Width)
            {
                return text;
            }

            var result = new System.Text.StringBuilder();
            int lineLength = 0;
            foreach (string word in text.Split(' '))
            {
                if (lineLength > 0 && lineLength + 1 + word.Length > Width)
                {
                    result.Append(Environment.NewLine);
                    lineLength = 0;
                }
                else if (lineLength > 0)
                {
                    result.Append(' ');
                    lineLength++;
                }

                result.Append(word);
                lineLength += word.Length;
            }

            return result.ToString();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _authorization.Changed -= Authorization_Changed;
            foreach (Control parent in _watchedParents)
            {
                parent.MouseMove -= Parent_MouseMove;
                parent.MouseLeave -= Parent_MouseLeave;
            }

            _watchedParents.Clear();
            _denials.Clear();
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
