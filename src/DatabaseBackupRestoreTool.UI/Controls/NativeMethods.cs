using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>Small Win32 helpers. All calls are optional cosmetics and fail silently off Windows.</summary>
    internal static class NativeMethods
    {
        private const int EmSetCueBanner = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>Shows grey placeholder text in an empty TextBox (also while it has focus).</summary>
        public static void SetCueBanner(TextBox textBox, string text)
        {
            if (textBox == null || Environment.OSVersion.Platform != PlatformID.Win32NT)
            {
                return;
            }

            try
            {
                SendMessage(textBox.Handle, EmSetCueBanner, (IntPtr)1, text ?? string.Empty);
            }
            catch (Exception)
            {
                // Purely cosmetic.
            }
        }
    }
}
