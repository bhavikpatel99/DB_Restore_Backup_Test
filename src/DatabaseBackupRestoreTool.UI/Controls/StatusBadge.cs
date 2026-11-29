using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>Rounded "pill" showing a status text with a coloured dot, e.g. ● Connected.</summary>
    [ToolboxItem(true)]
    [DefaultProperty("Text")]
    public class StatusBadge : Control
    {
        private BadgeKind _kind = BadgeKind.Neutral;
        private bool _showDot = true;

        public StatusBadge()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Font = AppTheme.SmallBoldFont;
            AutoSize = true;
            Text = "Status";
            Size = GetPreferredSize(Size.Empty);
        }

        [Category("Appearance")]
        [DefaultValue(BadgeKind.Neutral)]
        public BadgeKind Kind
        {
            get { return _kind; }
            set
            {
                _kind = value;
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowDot
        {
            get { return _showDot; }
            set
            {
                _showDot = value;
                AdjustSize();
                Invalidate();
            }
        }

        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [DefaultValue(true)]
        public override bool AutoSize
        {
            get { return base.AutoSize; }
            set
            {
                base.AutoSize = value;
                AdjustSize();
            }
        }

        /// <summary>Sets text and kind in one call.</summary>
        public void SetStatus(StatusDisplay display)
        {
            _kind = display.Kind;
            Text = display.Text;
            AccessibleName = display.Text;
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int dot = _showDot ? UiScale.Px(12) : 0;
            return new Size(text.Width + dot + UiScale.Px(20), text.Height + UiScale.Px(8));
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AdjustSize();
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            AdjustSize();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
            g.FillRoundedRectangle(AppTheme.GetBadgeBackColor(_kind), bounds, bounds.Height / 2F);

            int x = UiScale.Px(10);
            if (_showDot)
            {
                float size = UiScale.PxF(6);
                using (var brush = new SolidBrush(AppTheme.GetSolidColor(_kind)))
                {
                    g.FillEllipse(brush, x, (Height - size) / 2F, size, size);
                }

                x += UiScale.Px(12);
            }

            var textBounds = new Rectangle(x, 0, Width - x - UiScale.Px(8), Height);
            TextRenderer.DrawText(g, Text, Font, textBounds, AppTheme.GetBadgeForeColor(_kind),
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private void AdjustSize()
        {
            if (AutoSize)
            {
                Size = GetPreferredSize(Size.Empty);
            }
        }
    }
}
