using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>White rounded panel with a subtle border: the basic building block of every screen.</summary>
    [ToolboxItem(true)]
    public class CardPanel : Panel
    {
        private int _cornerRadius = 8;
        private Color _borderColor = AppTheme.Border;
        private Color _accentColor = Color.Empty;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Surface;
            Padding = new Padding(16);
        }

        [Category("Appearance")]
        [DefaultValue(8)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = value < 0 ? 0 : value;
                Invalidate();
            }
        }

        [Category("Appearance")]
        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        /// <summary>Optional coloured strip on the left edge (Color.Empty = none).</summary>
        [Category("Appearance")]
        public Color AccentColor
        {
            get { return _accentColor; }
            set
            {
                _accentColor = value;
                Invalidate();
            }
        }

        private bool ShouldSerializeBorderColor()
        {
            return _borderColor != AppTheme.Border;
        }

        private void ResetBorderColor()
        {
            BorderColor = AppTheme.Border;
        }

        private bool ShouldSerializeAccentColor()
        {
            return _accentColor != Color.Empty;
        }

        private void ResetAccentColor()
        {
            AccentColor = Color.Empty;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : AppTheme.ContentBackground);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float radius = UiScale.PxF(_cornerRadius);
            var bounds = new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F);
            using (GraphicsPath path = GraphicsExtensions.CreateRoundedRectangle(bounds, radius))
            {
                using (var fill = new SolidBrush(BackColor))
                {
                    g.FillPath(fill, path);
                }

                if (_accentColor != Color.Empty)
                {
                    Region previous = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    using (var accent = new SolidBrush(_accentColor))
                    {
                        g.FillRectangle(accent, 0, 0, UiScale.Px(4), Height);
                    }

                    g.Clip = previous;
                }

                using (var pen = new Pen(_borderColor))
                {
                    g.DrawPath(pen, path);
                }
            }
        }
    }
}
