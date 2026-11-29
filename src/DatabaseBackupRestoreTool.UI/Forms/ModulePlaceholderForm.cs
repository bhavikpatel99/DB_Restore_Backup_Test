using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Shown for modules whose screen is delivered in a later phase. It confirms that navigation,
    /// layout and theming work, and tells the user what the module will do and when.
    /// </summary>
    public partial class ModulePlaceholderForm : Form, IModulePage
    {
        private readonly INavigationService _navigation;
        private readonly IStatusService _status;
        private ModuleDescriptor _descriptor;

        public ModulePlaceholderForm(INavigationService navigation, IStatusService status)
        {
            _navigation = navigation;
            _status = status;
            InitializeComponent();
            ApplyTheme();
        }

        /// <summary>Fills the page with the module's description. Must be called before the page is shown.</summary>
        public void Configure(ModuleDescriptor descriptor)
        {
            _descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Text = descriptor.Title;
            lblIcon.Text = AppTheme.HasIconFont ? descriptor.IconGlyph : string.Empty;
            lblIcon.Visible = AppTheme.HasIconFont;
            lblTitle.Text = descriptor.Title;
            badgePhase.SetStatus(new StatusDisplay("Planned for " + descriptor.PlannedPhaseText, BadgeKind.Info));
            badgeForm.SetStatus(new StatusDisplay(descriptor.FormName, BadgeKind.Neutral));
            lblDescription.Text = descriptor.Subtitle + Environment.NewLine + Environment.NewLine
                + "This screen is delivered in " + descriptor.PlannedPhaseText
                + ". In Phase 1 this page confirms navigation, layout and theming.";
            lblFeatures.Text = string.Join(Environment.NewLine, descriptor.PlannedFeatures.Select(f => "•   " + f));
        }

        public void OnNavigatedTo()
        {
            if (_descriptor != null)
            {
                _status.SetStatus(_descriptor.Title + " will be available in " + _descriptor.PlannedPhaseText + ".", BadgeKind.Info);
            }
        }

        public bool CanNavigateAway()
        {
            return true;
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(760), UiScale.Px(540));
            BackColor = AppTheme.ContentBackground;
            tlpRoot.BackColor = AppTheme.ContentBackground;
            lblIcon.Font = AppTheme.IconFontHuge;
            lblIcon.ForeColor = AppTheme.Accent;
            lblTitle.Font = AppTheme.PageTitleFont;
            lblTitle.ForeColor = AppTheme.TextPrimary;
            lblDescription.ForeColor = AppTheme.TextSecondary;
            lblFeaturesHeader.Font = AppTheme.SemiboldFont;
            lblFeaturesHeader.ForeColor = AppTheme.TextPrimary;
            lblFeatures.ForeColor = AppTheme.TextSecondary;
            ThemeHelper.StylePrimaryButton(btnBackToDashboard);
        }

        private void BtnBackToDashboard_Click(object sender, EventArgs e)
        {
            _navigation.NavigateTo(AppModule.Dashboard);
        }
    }
}
