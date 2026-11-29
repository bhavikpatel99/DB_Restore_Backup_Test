using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>
    /// One row of the vertical workflow stepper: numbered circle (or check mark), connector line,
    /// title, hint and a state pill. Clickable when the step is not locked.
    /// </summary>
    [ToolboxItem(true)]
    public class WorkflowStepItem : Control
    {
        private int _stepNumber = 1;
        private string _title = "Step";
        private string _hint = string.Empty;
        private WorkflowStepState _state = WorkflowStepState.Locked;
        private bool _isCurrent;
        private bool _isOptional;
        private bool _isFirst;
        private bool _isLast;
        private bool _isHovered;

        /// <summary>Width (96-DPI pixels) below which the state pill is omitted.</summary>
        private const int MinimumWidthForPill = 400;

        public WorkflowStepItem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = AppTheme.Surface;
            Height = UiScale.Px(38);
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        [Category("Data")]
        [DefaultValue(1)]
        public int StepNumber
        {
            get { return _stepNumber; }
            set { _stepNumber = value; UpdateAccessibility(); Invalidate(); }
        }

        [Category("Data")]
        [DefaultValue("Step")]
        public string Title
        {
            get { return _title; }
            set { _title = value ?? string.Empty; UpdateAccessibility(); Invalidate(); }
        }

        [Category("Data")]
        [DefaultValue("")]
        public string Hint
        {
            get { return _hint; }
            set { _hint = value ?? string.Empty; Invalidate(); }
        }

        [Category("Data")]
        [DefaultValue(WorkflowStepState.Locked)]
        public WorkflowStepState State
        {
            get { return _state; }
            set
            {
                _state = value;
                Cursor = value == WorkflowStepState.Locked ? Cursors.Default : Cursors.Hand;
                UpdateAccessibility();
                Invalidate();
            }
        }

        [Category("Data")]
        [DefaultValue(false)]
        public bool IsCurrent
        {
            get { return _isCurrent; }
            set { _isCurrent = value; UpdateAccessibility(); Invalidate(); }
        }

        [Category("Data")]
        [DefaultValue(false)]
        public bool IsOptional
        {
            get { return _isOptional; }
            set { _isOptional = value; Invalidate(); }
        }

        [Category("Layout")]
        [DefaultValue(false)]
        public bool IsFirst
        {
            get { return _isFirst; }
            set { _isFirst = value; Invalidate(); }
        }

        [Category("Layout")]
        [DefaultValue(false)]
        public bool IsLast
        {
            get { return _isLast; }
            set { _isLast = value; Invalidate(); }
        }

        /// <summary>Raised when the user activates a step that is not locked (click, Enter or Space).</summary>
        public event EventHandler StepActivated;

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

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Activate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                Activate();
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color background = _isCurrent ? AppTheme.AccentSoft : (_isHovered && _state != WorkflowStepState.Locked ? AppTheme.SurfaceHover : BackColor);
            g.Clear(background);

            int circleSize = UiScale.Px(22);
            int circleLeft = UiScale.Px(10);
            int circleTop = (Height - circleSize) / 2;
            int centerX = circleLeft + circleSize / 2;

            using (var linePen = new Pen(AppTheme.Border, UiScale.PxF(2)))
            {
                if (!_isFirst)
                {
                    g.DrawLine(linePen, centerX, 0, centerX, circleTop);
                }

                if (!_isLast)
                {
                    g.DrawLine(linePen, centerX, circleTop + circleSize, centerX, Height);
                }
            }

            DrawCircle(g, new Rectangle(circleLeft, circleTop, circleSize, circleSize));

            // The state pill is drawn only when there is enough room; the circle colour and the hint
            // line already convey the state in narrow layouts.
            StatusDisplay status = StatusPresentation.ForWorkflowStep(_state, _isCurrent, _isOptional);
            int textRight = Width - UiScale.Px(8);
            if (Width >= UiScale.Px(MinimumWidthForPill))
            {
                Size pillText = TextRenderer.MeasureText(status.Text, AppTheme.SmallBoldFont, Size.Empty, TextFormatFlags.NoPadding);
                int pillWidth = pillText.Width + UiScale.Px(16);
                int pillHeight = pillText.Height + UiScale.Px(6);
                var pill = new Rectangle(Width - pillWidth - UiScale.Px(10), (Height - pillHeight) / 2, pillWidth, pillHeight);
                g.FillRoundedRectangle(AppTheme.GetBadgeBackColor(status.Kind), pill, pill.Height / 2F);
                TextRenderer.DrawText(g, status.Text, AppTheme.SmallBoldFont, pill, AppTheme.GetBadgeForeColor(status.Kind),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                textRight = pill.Left - UiScale.Px(8);
            }

            int textLeft = circleLeft + circleSize + UiScale.Px(10);
            int textWidth = Math.Max(10, textRight - textLeft);
            bool locked = _state == WorkflowStepState.Locked;
            var titleBounds = new Rectangle(textLeft, UiScale.Px(2), textWidth, Height / 2 - UiScale.Px(2));
            var hintBounds = new Rectangle(textLeft, Height / 2 + UiScale.Px(1), textWidth, Height / 2 - UiScale.Px(1));
            TextRenderer.DrawText(g, _title, AppTheme.SemiboldFont, titleBounds, locked ? AppTheme.TextMuted : AppTheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _hint, AppTheme.SmallFont, hintBounds, _state == WorkflowStepState.Failed ? AppTheme.Danger : AppTheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (_isCurrent)
            {
                using (var accent = new SolidBrush(AppTheme.Accent))
                {
                    g.FillRectangle(accent, 0, 0, UiScale.Px(3), Height);
                }
            }

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = ClientRectangle;
                focus.Inflate(-UiScale.Px(2), -UiScale.Px(2));
                ControlPaint.DrawFocusRectangle(g, focus);
            }
        }

        private void DrawCircle(Graphics g, Rectangle circle)
        {
            Color fill;
            Color outline;
            Color text;
            switch (_state)
            {
                case WorkflowStepState.Completed:
                    fill = AppTheme.Success; outline = AppTheme.Success; text = Color.White;
                    break;
                case WorkflowStepState.Failed:
                    fill = AppTheme.Danger; outline = AppTheme.Danger; text = Color.White;
                    break;
                case WorkflowStepState.Available:
                    fill = _isCurrent ? AppTheme.Accent : AppTheme.Surface;
                    outline = AppTheme.Accent;
                    text = _isCurrent ? Color.White : AppTheme.Accent;
                    break;
                default:
                    fill = AppTheme.Surface; outline = AppTheme.Border; text = AppTheme.TextMuted;
                    break;
            }

            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(outline, UiScale.PxF(1.5F)))
            {
                g.FillEllipse(brush, circle);
                g.DrawEllipse(pen, circle);
            }

            if (_state == WorkflowStepState.Completed)
            {
                // Check mark drawn with lines so it does not depend on an icon font.
                using (var pen = new Pen(Color.White, UiScale.PxF(2.2F)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    float x = circle.X;
                    float y = circle.Y;
                    float s = circle.Width;
                    g.DrawLines(pen, new[]
                    {
                        new PointF(x + s * 0.28F, y + s * 0.52F),
                        new PointF(x + s * 0.44F, y + s * 0.68F),
                        new PointF(x + s * 0.73F, y + s * 0.36F)
                    });
                }

                return;
            }

            string label = _state == WorkflowStepState.Failed ? "!" : _stepNumber.ToString(CultureInfo.CurrentCulture);
            TextRenderer.DrawText(g, label, AppTheme.SmallBoldFont, circle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void Activate()
        {
            if (_state == WorkflowStepState.Locked)
            {
                return;
            }

            EventHandler handler = StepActivated;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void UpdateAccessibility()
        {
            StatusDisplay status = StatusPresentation.ForWorkflowStep(_state, _isCurrent, _isOptional);
            AccessibleName = string.Format(CultureInfo.CurrentCulture, "Step {0}: {1} - {2}", _stepNumber, _title, status.Text);
        }
    }
}
