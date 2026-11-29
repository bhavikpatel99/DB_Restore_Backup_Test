using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace DatabaseBackupRestoreTool.UI.Theme
{
    /// <summary>Loads the application icon embedded in the executable at a requested size.</summary>
    internal static class AppIcons
    {
        private const string ResourceName = "DatabaseBackupRestoreTool.UI.Resources.AppIcon.ico";

        /// <summary>Returns the closest icon image to <paramref name="size"/> pixels, or null if unavailable. Caller disposes.</summary>
        public static Icon Load(int size)
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                {
                    return stream == null ? null : new Icon(stream, size, size);
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException)
            {
                return null;
            }
        }
    }
}
