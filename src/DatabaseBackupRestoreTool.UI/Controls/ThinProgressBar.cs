using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>Slim, themed progress indicator for summary displays.</summary>
    [ToolboxItem(true)]
    public class ThinProgressBar : Control
    {
        private int _value;
        private int _maximum = 100;
        private Color _barColor = AppTheme.Accent;

        public ThinProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Height = 6;
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        [Category("Behavior")]
        [DefaultValue(0)]
        public int Value
        {
            get { return _value; }
            set
            {
                _value = Math.Max(0, Math.Min(value, _maximum));
                AccessibleDescription = string.Format("{0} of {1}", _value, _maximum);
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(100)]
        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = Math.Max(1, value);
                Value = _value;
            }
        }

        [Category("Appearance")]
        public Color BarColor
        {
            get { return _barColor; }
            set
            {
                _barColor = value;
                Invalidate();
            }
        }

        private bool ShouldSerializeBarColor()
        {
            return _barColor != AppTheme.Accent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = Height / 2F;
            g.FillRoundedRectangle(AppTheme.Border, new RectangleF(0, 0, Width - 1, Height - 1), radius);
            float width = (Width - 1) * (_value / (float)_maximum);
            if (width >= 1F)
            {
                g.FillRoundedRectangle(_barColor, new RectangleF(0, 0, Math.Max(width, Height), Height - 1), radius);
            }
        }
    }
}
