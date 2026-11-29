using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DatabaseBackupRestoreTool.UI.Theme
{
    internal static class GraphicsExtensions
    {
        /// <summary>Creates a rounded-rectangle path. The caller disposes it.</summary>
        public static GraphicsPath CreateRoundedRectangle(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float diameter = Math.Min(radius * 2F, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 1F)
            {
                path.AddRectangle(bounds);
                return path;
            }

            var arc = new RectangleF(bounds.X, bounds.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundedRectangle(this Graphics graphics, Color color, RectangleF bounds, float radius)
        {
            using (GraphicsPath path = CreateRoundedRectangle(bounds, radius))
            using (var brush = new SolidBrush(color))
            {
                graphics.FillPath(brush, path);
            }
        }

        public static void DrawRoundedRectangle(this Graphics graphics, Color color, RectangleF bounds, float radius, float width = 1F)
        {
            using (GraphicsPath path = CreateRoundedRectangle(bounds, radius))
            using (var pen = new Pen(color, width))
            {
                graphics.DrawPath(pen, path);
            }
        }
    }
}
