using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Application shell: dark sidebar navigation, page header with status badges, content host for
    /// module pages and a status bar. Contains no business logic.
    /// </summary>
    public partial class MainForm : Form
    {
        private readonly INavigationService _navigation;
        private readonly IAppSessionContext _session;
        private readonly IDashboardService _dashboard;
        private readonly IStatusService _status;
        private readonly ICurrentUserService _currentUser;
        private readonly AppRuntimeInfo _runtime;
        private readonly IAppLogger _logger;
        private readonly IAuthorizationService _authorization;
        private AccessSource _lastAnnouncedSource = AccessSource.Pending;
        private readonly Dictionary<AppModule, SidebarButton> _navigationButtons = new Dictionary<AppModule, SidebarButton>();

        public MainForm(
            INavigationService navigation,
            IAppSessionContext session,
            IDashboardService dashboard,
            IStatusService status,
            ICurrentUserService currentUser,
            AppRuntimeInfo runtime,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _navigation = navigation;
            _session = session;
            _dashboard = dashboard;
            _status = status;
            _currentUser = currentUser;
            _runtime = runtime;
            _logger = logger.ForContext<MainForm>();
            _authorization = authorization;

            InitializeComponent();
            ApplyTheme();
            BuildNavigation();

            _navigation.Navigated += Navigation_Navigated;
            _session.Changed += Session_Changed;
            _dashboard.AppDatabaseStatusChanged += Dashboard_AppDatabaseStatusChanged;
            _status.StatusChanged += Status_StatusChanged;
            _authorization.Changed += Authorization_Changed;
            Disposed += (sender, e) => Unsubscribe();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            Text = AppConstants.ApplicationName;
            lblUserName.Text = _currentUser.DisplayName;
            toolTip.SetToolTip(lblUserName, _currentUser.UserName);
            UpdateAccess();
            tsslVersion.Text = "v" + _runtime.Version;
            UpdateClock();
            clockTimer.Start();
            UpdateConnectionStatus(_session.GetSnapshot());

            _navigation.AttachHost(pnlContent);
            _navigation.NavigateTo(AppModule.Dashboard);
            _logger.Information("Main window opened");
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && _navigation.Current.HasValue)
            {
                // Gives the current page (e.g. a running execution in later phases) the chance to veto closing.
                Control page = pnlContent.Controls.Cast<Control>().FirstOrDefault(c => c.Visible);
                var modulePage = page as IModulePage;
                if (modulePage != null && !modulePage.CanNavigateAway())
                {
                    e.Cancel = true;
                    return;
                }

                // Pages running work in the background (for example a script execution) are asked too.
                foreach (IApplicationCloseGuard guard in pnlContent.Controls.OfType<IApplicationCloseGuard>())
                {
                    if (!guard.CanCloseApplication())
                    {
                        e.Cancel = true;
                        return;
                    }
                }
            }

            clockTimer.Stop();
            _logger.Information("Main window closing ({Reason})", e.CloseReason);
        }

        /// <summary>
        /// Ctrl+1..Ctrl+9 and Ctrl+0 open the first ten modules in sidebar order, Ctrl+Shift+1..Ctrl+Shift+6 the others;
        /// F5 refreshes the current page.
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                _navigation.RefreshCurrent();
                return true;
            }

            Keys key = keyData & Keys.KeyCode;
            Keys modifiers = keyData & Keys.Modifiers;
            if ((modifiers == Keys.Control || modifiers == (Keys.Control | Keys.Shift)) && key >= Keys.D0 && key <= Keys.D9)
            {
                int index = key == Keys.D0 ? 9 : (int)key - (int)Keys.D1;
                if (modifiers != Keys.Control)
                {
                    index = key == Keys.D0 ? -1 : index + 10;
                }

                if (index >= 0 && index < ModuleCatalog.All.Count)
                {
                    _navigation.NavigateTo(ModuleCatalog.All[index].Module);
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ApplyTheme()
        {
            pnlSidebar.BackColor = AppTheme.SidebarBackground;
            pnlMain.BackColor = AppTheme.ContentBackground;
            pnlContent.BackColor = AppTheme.ContentBackground;
            pnlHeader.BackColor = AppTheme.Surface;
            lblPageTitle.Font = AppTheme.PageTitleFont;
            lblPageTitle.ForeColor = AppTheme.TextPrimary;
            lblPageSubtitle.ForeColor = AppTheme.TextMuted;
            statusStrip.BackColor = AppTheme.Surface;
            statusStrip.ForeColor = AppTheme.TextSecondary;
            statusStrip.Font = AppTheme.SmallFont;

            Icon windowIcon = AppIcons.Load(32);
            if (windowIcon != null)
            {
                Icon = windowIcon;
            }

            using (Icon logo = AppIcons.Load(UiScale.Px(64)))
            {
                picBrandLogo.Image = logo != null ? logo.ToBitmap() : null;
            }
        }

        /// <summary>Creates sidebar sections and buttons from <see cref="ModuleCatalog"/>.</summary>
        private void BuildNavigation()
        {
            var items = new List<Control>();
            string currentGroup = null;
            int index = 0;
            foreach (ModuleDescriptor descriptor in ModuleCatalog.All)
            {
                if (!string.Equals(descriptor.Group, currentGroup, StringComparison.Ordinal))
                {
                    currentGroup = descriptor.Group;
                    items.Add(new Label
                    {
                        Text = currentGroup,
                        Dock = DockStyle.Top,
                        Height = UiScale.Px(index == 0 ? 22 : 28),
                        Padding = new Padding(UiScale.Px(20), 0, 0, UiScale.Px(4)),
                        TextAlign = ContentAlignment.BottomLeft,
                        Font = AppTheme.SectionFont,
                        ForeColor = AppTheme.SidebarSectionText,
                        BackColor = AppTheme.SidebarBackground,
                        UseMnemonic = false
                    });
                }

                index++;
                var button = new SidebarButton
                {
                    Text = descriptor.Title,
                    IconGlyph = descriptor.IconGlyph,
                    Dock = DockStyle.Top,
                    Tag = descriptor.Module,
                    AccessibleName = descriptor.Title,
                    ShortcutText = index <= 10 ? "Ctrl+" + (index == 10 ? 0 : index).ToString(CultureInfo.InvariantCulture) : null,
                    TabIndex = index
                };
                button.Click += NavigationButton_Click;
                string tip = descriptor.Subtitle + (index > 10 ? " (Ctrl+Shift+" + (index - 10).ToString(CultureInfo.InvariantCulture) + ")" : string.Empty);
                if (descriptor.ImplementedInPhase > ModuleCatalog.CurrentPhase)
                {
                    tip += " (available from " + descriptor.PlannedPhaseText + ")";
                }

                toolTip.SetToolTip(button, tip);
                _navigationButtons[descriptor.Module] = button;
                items.Add(button);
            }

            // Dock=Top controls stack in reverse order of addition, so add the list backwards.
            pnlNavigation.SuspendLayout();
            for (int i = items.Count - 1; i >= 0; i--)
            {
                pnlNavigation.Controls.Add(items[i]);
            }

            pnlNavigation.ResumeLayout(true);
        }

        private void NavigationButton_Click(object sender, EventArgs e)
        {
            var button = (SidebarButton)sender;
            _navigation.NavigateTo((AppModule)button.Tag);
        }

        private void Navigation_Navigated(object sender, NavigatedEventArgs e)
        {
            foreach (KeyValuePair<AppModule, SidebarButton> entry in _navigationButtons)
            {
                entry.Value.IsActive = entry.Key == e.Descriptor.Module;
            }

            lblPageTitle.Text = e.Descriptor.Title;
            lblPageSubtitle.Text = e.Descriptor.Subtitle;
            Text = e.Descriptor.Title + " - " + AppConstants.ApplicationName;
        }

        private void Session_Changed(object sender, EventArgs e)
        {
            RunOnUiThread(() => UpdateConnectionStatus(_session.GetSnapshot()));
        }

        private void Dashboard_AppDatabaseStatusChanged(object sender, AppDatabaseStatusEventArgs e)
        {
            RunOnUiThread(() =>
            {
                StatusDisplay display = StatusPresentation.ForAppDatabase(e.Status.State);
                badgeAppDatabase.SetStatus(display);
                toolTip.SetToolTip(badgeAppDatabase, e.Status.Target + Environment.NewLine + e.Status.Message);
                tsslAppDatabase.Text = display.Text;
                tsslAppDatabase.ToolTipText = e.Status.Message;
            });
        }

        private void Authorization_Changed(object sender, EventArgs e)
        {
            RunOnUiThread(UpdateAccess);
        }

        /// <summary>Role in the sidebar footer; a status-bar warning when the roles are not configured or offline.</summary>
        private void UpdateAccess()
        {
            UserAccess access = _authorization.Current;
            lblUserDetail.Text = access.RoleText + "  ·  " + _currentUser.MachineName;
            string tip = _currentUser.UserName + Environment.NewLine + access.Describe();
            if (_currentUser.IsElevatedAdministrator)
            {
                tip += Environment.NewLine + "Running elevated (as administrator): not needed by this tool.";
            }

            toolTip.SetToolTip(lblUserDetail, tip);
            toolTip.SetToolTip(lblUserName, tip);
            if (access.Source == _lastAnnouncedSource)
            {
                return;
            }

            _lastAnnouncedSource = access.Source;
            if (access.Source == AccessSource.RolesNotConfigured)
            {
                _status.SetStatus("No Administrator is assigned yet: every user has full access. Assign roles on the Settings page.", BadgeKind.Warning);
            }
            else if (access.Source == AccessSource.Offline)
            {
                _status.SetStatus("Roles cannot be read from the application database: working with the offline role (" + access.RoleText + ").", BadgeKind.Warning);
            }
        }

        private void Status_StatusChanged(object sender, StatusMessageEventArgs e)
        {
            RunOnUiThread(() =>
            {
                tsslStatus.Text = e.Message;
                tsslStatus.ForeColor = e.Kind == BadgeKind.Neutral ? AppTheme.TextSecondary : AppTheme.GetBadgeForeColor(e.Kind);
            });
        }

        private void UpdateConnectionStatus(SessionState state)
        {
            if (state.IsConnected)
            {
                string target = state.ServerName + " / " + state.DatabaseName;
                badgeConnection.SetStatus(new StatusDisplay(
                    state.IsProductionDatabase ? "PRODUCTION: " + state.DatabaseName : "Connected: " + state.DatabaseName,
                    state.IsProductionDatabase ? BadgeKind.Danger : BadgeKind.Success));
                toolTip.SetToolTip(badgeConnection, target);
                tsslConnection.Text = target;
            }
            else
            {
                badgeConnection.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
                toolTip.SetToolTip(badgeConnection, "No database connection is active.");
                tsslConnection.Text = "Not connected";
            }
        }

        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            UpdateClock();
        }

        private void UpdateClock()
        {
            tsslClock.Text = DateTime.Now.ToString("ddd dd MMM yyyy  HH:mm", CultureInfo.CurrentCulture);
        }

        private void PnlHeader_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(AppTheme.Border))
            {
                e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
            }
        }

        private void PnlSidebarFooter_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(AppTheme.SidebarDivider))
            {
                e.Graphics.DrawLine(pen, 0, 0, pnlSidebarFooter.Width, 0);
            }
        }

        /// <summary>Marshals to the UI thread; ignored once the window is gone.</summary>
        private void RunOnUiThread(Action action)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            if (!InvokeRequired)
            {
                action();
                return;
            }

            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
                // Handle not created or already destroyed: nothing to update.
            }
        }

        private void Unsubscribe()
        {
            _navigation.Navigated -= Navigation_Navigated;
            _session.Changed -= Session_Changed;
            _dashboard.AppDatabaseStatusChanged -= Dashboard_AppDatabaseStatusChanged;
            _status.StatusChanged -= Status_StatusChanged;
            _authorization.Changed -= Authorization_Changed;
        }
    }
}
