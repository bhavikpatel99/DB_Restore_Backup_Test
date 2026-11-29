using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace DatabaseBackupRestoreTool.UI.Theme
{
    /// <summary>Applies the application theme to standard Windows Forms controls.</summary>
    internal static class ThemeHelper
    {
        public static void StylePrimaryButton(Button button)
        {
            StyleButtonBase(button);
            button.ForeColor = Color.White;
            button.FlatAppearance.MouseOverBackColor = AppTheme.AccentHover;
            button.FlatAppearance.MouseDownBackColor = AppTheme.AccentHover;
            button.Font = AppTheme.SemiboldFont;
            TrackEnabledColors(button, AppTheme.Accent, AppTheme.AccentDisabled);
        }

        /// <summary>
        /// Flat buttons keep their back colour when disabled, which makes a disabled primary button look
        /// clickable. Switch to a muted colour whenever the button is disabled.
        /// </summary>
        private static void TrackEnabledColors(Button button, Color enabledColor, Color disabledColor)
        {
            EventHandler apply = (sender, e) =>
            {
                Color color = button.Enabled ? enabledColor : disabledColor;
                button.BackColor = color;
                button.FlatAppearance.BorderColor = color;
            };
            button.EnabledChanged += apply;
            apply(button, EventArgs.Empty);
        }

        public static void StyleSecondaryButton(Button button)
        {
            StyleButtonBase(button);
            button.BackColor = AppTheme.Surface;
            button.ForeColor = AppTheme.TextPrimary;
            button.FlatAppearance.BorderColor = AppTheme.Border;
            button.FlatAppearance.MouseOverBackColor = AppTheme.SurfaceHover;
            button.FlatAppearance.MouseDownBackColor = AppTheme.Border;
            button.Font = AppTheme.BaseFont;
        }

        public static void StyleDangerButton(Button button)
        {
            StyleButtonBase(button);
            button.ForeColor = Color.White;
            TrackEnabledColors(button, AppTheme.Danger, Color.FromArgb(252, 165, 165));
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(153, 27, 27);
            button.Font = AppTheme.SemiboldFont;
        }

        /// <summary>Flat, borderless, read-only grid with the application colours.</summary>
        public static void StyleGrid(DataGridView grid)
        {
            grid.BackgroundColor = AppTheme.Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = AppTheme.Border;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = UiScale.Px(34);
            grid.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.SurfaceHover;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppTheme.SurfaceHover;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = AppTheme.TextSecondary;
            grid.ColumnHeadersDefaultCellStyle.Font = AppTheme.SmallBoldFont;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(UiScale.Px(6), 0, 0, 0);
            grid.DefaultCellStyle.BackColor = AppTheme.Surface;
            grid.DefaultCellStyle.ForeColor = AppTheme.TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = AppTheme.AccentSoft;
            grid.DefaultCellStyle.SelectionForeColor = AppTheme.TextPrimary;
            grid.DefaultCellStyle.Font = AppTheme.BaseFont;
            grid.DefaultCellStyle.Padding = new Padding(UiScale.Px(6), 0, UiScale.Px(4), 0);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            grid.RowHeadersVisible = false;
            grid.RowTemplate.Height = UiScale.Px(30);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            EnableDoubleBuffering(grid);
        }

        /// <summary>Turns on the protected DoubleBuffered property to stop flicker on large grids.</summary>
        public static void EnableDoubleBuffering(Control control)
        {
            PropertyInfo property = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (property != null)
            {
                property.SetValue(control, true, null);
            }
        }

        private static void StyleButtonBase(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
        }
    }
}
