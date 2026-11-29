using System;
using System.Drawing;

namespace DatabaseBackupRestoreTool.UI.Theme
{
    /// <summary>
    /// DPI scaling for values used in custom painting and controls created in code. Designer-created
    /// controls are scaled automatically by AutoScaleMode.Font. The application is system-DPI aware
    /// (see app.manifest), so one factor applies to the whole session.
    /// </summary>
    internal static class UiScale
    {
        private static readonly Lazy<float> LazyFactor = new Lazy<float>(() =>
        {
            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                {
                    return Math.Max(1F, graphics.DpiX / 96F);
                }
            }
            catch (Exception)
            {
                return 1F;
            }
        });

        public static float Factor => LazyFactor.Value;

        /// <summary>Converts a 96-DPI pixel value to device pixels.</summary>
        public static int Px(int logicalPixels)
        {
            return (int)Math.Round(logicalPixels * Factor);
        }

        public static float PxF(float logicalPixels)
        {
            return logicalPixels * Factor;
        }
    }
}
