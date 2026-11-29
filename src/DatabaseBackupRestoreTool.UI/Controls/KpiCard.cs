using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>Dashboard key-figure card: caption, large value, detail line and an icon.</summary>
    [ToolboxItem(true)]
    public class KpiCard : CardPanel
    {
        private readonly Label _caption;
        private readonly Label _value;
        private readonly Label _detail;
        private readonly Label _icon;

        public KpiCard()
        {
            Padding = new Padding(UiScale.Px(18), UiScale.Px(12), UiScale.Px(12), UiScale.Px(6));

            _detail = CreateLabel(AppTheme.SmallFont, AppTheme.TextMuted, UiScale.Px(32));
            _detail.TextAlign = ContentAlignment.TopLeft;
            _value = CreateLabel(AppTheme.KpiValueFont, AppTheme.TextPrimary, UiScale.Px(30));
            _caption = CreateLabel(AppTheme.SmallBoldFont, AppTheme.TextSecondary, UiScale.Px(18));
            _icon = new Label
            {
                Dock = DockStyle.Right,
                Width = UiScale.Px(36),
                Font = AppTheme.IconFontLarge,
                ForeColor = AppTheme.Accent,
                TextAlign = ContentAlignment.TopRight,
                Visible = AppTheme.HasIconFont,
                AccessibleRole = AccessibleRole.Graphic
            };

            // Docking is applied in reverse order of addition: icon (right), caption, value, detail.
            Controls.Add(_detail);
            Controls.Add(_value);
            Controls.Add(_caption);
            Controls.Add(_icon);

            Caption = "Caption";
            Value = "-";
            Detail = string.Empty;
        }

        [Category("Appearance")]
        public string Caption
        {
            get { return _caption.Text; }
            set { _caption.Text = (value ?? string.Empty).ToUpperInvariant(); }
        }

        [Category("Appearance")]
        public string Value
        {
            get { return _value.Text; }
            set { _value.Text = value; }
        }

        [Category("Appearance")]
        public string Detail
        {
            get { return _detail.Text; }
            set { _detail.Text = value; }
        }

        /// <summary>Segoe MDL2 Assets glyph shown at the top right.</summary>
        [Category("Appearance")]
        public string IconGlyph
        {
            get { return _icon.Text; }
            set { _icon.Text = value; }
        }

        [Category("Appearance")]
        public Color ValueColor
        {
            get { return _value.ForeColor; }
            set { _value.ForeColor = value; }
        }

        [Category("Appearance")]
        public Color IconColor
        {
            get { return _icon.ForeColor; }
            set { _icon.ForeColor = value; }
        }

        private bool ShouldSerializeValueColor()
        {
            return _value.ForeColor != AppTheme.TextPrimary;
        }

        private bool ShouldSerializeIconColor()
        {
            return _icon.ForeColor != AppTheme.Accent;
        }

        private static Label CreateLabel(Font font, Color color, int height)
        {
            return new Label
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = height,
                Font = font,
                ForeColor = color,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
        }
    }
}
