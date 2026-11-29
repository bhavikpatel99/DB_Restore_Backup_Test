using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>
    /// Navigation button for the dark sidebar: icon glyph, label, hover state and an accent bar for the
    /// active module. Derives from <see cref="Button"/> so keyboard access (Tab, Enter, Space) and
    /// accessibility work as usual.
    /// </summary>
    [ToolboxItem(true)]
    public class SidebarButton : Button
    {
        private bool _isActive;
        private bool _isHovered;
        private string _iconGlyph = string.Empty;

        public SidebarButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = AppTheme.SidebarBackground;
            ForeColor = AppTheme.SidebarText;
            Font = AppTheme.BaseFont;
            Cursor = Cursors.Hand;
            Height = UiScale.Px(40);
            TextAlign = ContentAlignment.MiddleLeft;
            UseVisualStyleBackColor = false;
        }

        [Category("Appearance")]
        [DefaultValue("")]
        public string IconGlyph
        {
            get { return _iconGlyph; }
            set
            {
                _iconGlyph = value ?? string.Empty;
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(false)]
        public bool IsActive
        {
            get { return _isActive; }
            set
            {
                if (_isActive == value)
                {
                    return;
                }

                _isActive = value;
                AccessibleDescription = value ? "Current page" : null;
                Invalidate();
            }
        }

        /// <summary>Optional keyboard shortcut text drawn at the right, e.g. "Ctrl+1".</summary>
        [Category("Appearance")]
        [DefaultValue(null)]
        public string ShortcutText { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            Color background = _isActive ? AppTheme.SidebarActive : (_isHovered ? AppTheme.SidebarHover : AppTheme.SidebarBackground);
            g.Clear(background);

            if (_isActive)
            {
                using (var accent = new SolidBrush(AppTheme.SidebarAccent))
                {
                    g.FillRectangle(accent, 0, UiScale.Px(6), UiScale.Px(4), Height - UiScale.Px(12));
                }
            }

            Color foreground = _isActive ? AppTheme.SidebarTextActive : AppTheme.SidebarText;
            int textLeft = UiScale.Px(20);
            if (AppTheme.HasIconFont && _iconGlyph.Length > 0)
            {
                var iconBounds = new Rectangle(UiScale.Px(18), 0, UiScale.Px(24), Height);
                TextRenderer.DrawText(g, _iconGlyph, AppTheme.IconFont, iconBounds, _isActive ? AppTheme.SidebarAccent : foreground,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                textLeft = UiScale.Px(52);
            }

            int rightReserve = 0;
            if (!string.IsNullOrEmpty(ShortcutText) && (_isHovered || Focused))
            {
                Size shortcutSize = TextRenderer.MeasureText(ShortcutText, AppTheme.SmallFont);
                rightReserve = shortcutSize.Width + UiScale.Px(12);
                var shortcutBounds = new Rectangle(Width - rightReserve, 0, shortcutSize.Width, Height);
                TextRenderer.DrawText(g, ShortcutText, AppTheme.SmallFont, shortcutBounds, AppTheme.SidebarSectionText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding);
            }

            var textBounds = new Rectangle(textLeft, 0, Width - textLeft - rightReserve - UiScale.Px(8), Height);
            TextRenderer.DrawText(g, Text, _isActive ? AppTheme.SemiboldFont : Font, textBounds, foreground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = ClientRectangle;
                focus.Inflate(-UiScale.Px(3), -UiScale.Px(3));
                ControlPaint.DrawFocusRectangle(g, focus, foreground, background);
            }
        }
    }
}
