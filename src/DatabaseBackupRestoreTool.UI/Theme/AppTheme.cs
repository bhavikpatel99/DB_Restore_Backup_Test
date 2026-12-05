using System.Drawing;
using DatabaseBackupRestoreTool.UI.Models;

namespace DatabaseBackupRestoreTool.UI.Theme
{
    /// <summary>
    /// Single source of colours, fonts and icon glyphs for the whole application.
    /// Colours follow a slate/blue palette with WCAG AA contrast for text on its background.
    /// </summary>
    internal static class AppTheme
    {
        // Sidebar
        public static readonly Color SidebarBackground = Color.FromArgb(15, 23, 42);
        public static readonly Color SidebarHover = Color.FromArgb(24, 34, 54);
        public static readonly Color SidebarActive = Color.FromArgb(30, 41, 59);
        public static readonly Color SidebarText = Color.FromArgb(203, 213, 225);
        public static readonly Color SidebarTextActive = Color.White;
        public static readonly Color SidebarSectionText = Color.FromArgb(100, 116, 139);
        public static readonly Color SidebarAccent = Color.FromArgb(59, 130, 246);
        public static readonly Color SidebarDivider = Color.FromArgb(30, 41, 59);

        // Content surfaces
        public static readonly Color ContentBackground = Color.FromArgb(241, 245, 249);
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceHover = Color.FromArgb(248, 250, 252);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);

        // Text
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        public static readonly Color TextSecondary = Color.FromArgb(71, 85, 105);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);

        // Accent and semantic colours
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentSoft = Color.FromArgb(239, 246, 255);
        public static readonly Color AccentDisabled = Color.FromArgb(147, 180, 245);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Info = Color.FromArgb(2, 132, 199);
        public static readonly Color Neutral = Color.FromArgb(148, 163, 184);

        // Fonts (created once; never dispose)
        public const string FontFamilyName = "Segoe UI";
        public static readonly Font BaseFont = new Font(FontFamilyName, 9F, FontStyle.Regular);
        public static readonly Font SmallFont = new Font(FontFamilyName, 8.25F, FontStyle.Regular);
        public static readonly Font SmallBoldFont = new Font(FontFamilyName, 8.25F, FontStyle.Bold);
        public static readonly Font SectionFont = new Font(FontFamilyName, 7.5F, FontStyle.Bold);
        public static readonly Font SemiboldFont = new Font("Segoe UI Semibold", 9F, FontStyle.Regular);
        public static readonly Font HeadingFont = new Font("Segoe UI Semibold", 11.25F, FontStyle.Regular);
        public static readonly Font PageTitleFont = new Font("Segoe UI Semibold", 15.75F, FontStyle.Regular);
        public static readonly Font KpiValueFont = new Font("Segoe UI Semibold", 14.25F, FontStyle.Regular);
        public static readonly Font MonospaceFont = new Font("Consolas", 9.75F, FontStyle.Regular);

        /// <summary>Icon font shipped with Windows 10/11. When missing, glyphs are simply not drawn.</summary>
        public const string IconFontName = "Segoe MDL2 Assets";
        public static readonly Font IconFont = new Font(IconFontName, 12F, FontStyle.Regular);
        public static readonly Font IconFontLarge = new Font(IconFontName, 20F, FontStyle.Regular);
        public static readonly Font IconFontHuge = new Font(IconFontName, 36F, FontStyle.Regular);
        public static readonly bool HasIconFont = string.Equals(IconFont.Name, IconFontName, System.StringComparison.OrdinalIgnoreCase);

        public static Color GetBadgeBackColor(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Success: return Color.FromArgb(220, 252, 231);
                case BadgeKind.Warning: return Color.FromArgb(254, 243, 199);
                case BadgeKind.Danger: return Color.FromArgb(254, 226, 226);
                case BadgeKind.Info: return Color.FromArgb(224, 242, 254);
                case BadgeKind.Accent: return Color.FromArgb(219, 234, 254);
                default: return Color.FromArgb(238, 242, 247);
            }
        }

        public static Color GetBadgeForeColor(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Success: return Color.FromArgb(21, 128, 61);
                case BadgeKind.Warning: return Color.FromArgb(180, 83, 9);
                case BadgeKind.Danger: return Color.FromArgb(185, 28, 28);
                case BadgeKind.Info: return Color.FromArgb(3, 105, 161);
                case BadgeKind.Accent: return Color.FromArgb(29, 78, 216);
                default: return Color.FromArgb(71, 85, 105);
            }
        }

        /// <summary>Strong colour of a kind (accent bars, progress, dots).</summary>
        public static Color GetSolidColor(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Success: return Success;
                case BadgeKind.Warning: return Warning;
                case BadgeKind.Danger: return Danger;
                case BadgeKind.Info: return Info;
                case BadgeKind.Accent: return Accent;
                default: return Neutral;
            }
        }
    }

    /// <summary>Segoe MDL2 Assets code points used by the application.</summary>
    internal static class Glyphs
    {
        public const string Home = "";
        public const string Link = "";
        public const string Library = "";
        public const string Code = "";
        public const string Save = "";
        public const string Restore = "";
        public const string Diagnostic = "";
        public const string History = "";
        public const string Document = "";
        public const string Settings = "";
        public const string Play = "";
        public const string Refresh = "";
        public const string Folder = "";
        public const string Contact = "";
        public const string Info = "";
        public const string Warning = "";
        public const string CheckMark = "";
        public const string Shield = "";
        public const string Lock = "";
        public const string TreeFolder = "";
        public const string Edit = "";
        public const string Import = "";
        public const string Export = "";
        public const string Sync = "";
        public const string Manage = "";
    }
}
