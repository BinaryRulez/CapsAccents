using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Microsoft.Win32;

namespace CapsAccents.UI
{
    /// <summary>
    /// Draws the "É" tray icon at the exact tray size: white on a dark taskbar, near-black on a light one,
    /// translucent when suspended.
    /// </summary>
    internal static class TrayIconRenderer
    {
        public static bool TaskbarIsLight()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                    if (value is int)
                        return (int)value != 0;
                }
            }
            catch (Exception)
            {
            }
            return false; // Windows 10 default: dark taskbar
        }

        public static Color GlyphColor(bool lightTaskbar, bool active)
        {
            Color color = lightTaskbar ? Color.FromArgb(28, 28, 28) : Color.White;
            return active ? color : Color.FromArgb(105, color);
        }

        public static Bitmap DrawGlyph(int size, Color color)
        {
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (var path = new GraphicsPath())
            using (FontFamily family = GetFontFamily())
            using (var brush = new SolidBrush(color))
            using (StringFormat format = StringFormat.GenericTypographic)
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                path.AddString("É", family, (int)FontStyle.Bold, 100f, PointF.Empty, format);
                RectangleF bounds = path.GetBounds();
                float scale = Math.Min(size * 0.98f / bounds.Height, size * 0.90f / bounds.Width);
                using (var matrix = new Matrix())
                {
                    matrix.Translate(-(bounds.X + bounds.Width / 2f), -(bounds.Y + bounds.Height / 2f));
                    matrix.Scale(scale, scale, MatrixOrder.Append);
                    matrix.Translate(size / 2f, size / 2f, MatrixOrder.Append);
                    path.Transform(matrix);
                }
                g.FillPath(brush, path);
            }
            return bitmap;
        }

        private static FontFamily GetFontFamily()
        {
            try
            {
                return new FontFamily("Segoe UI");
            }
            catch (ArgumentException)
            {
                return new FontFamily(GenericFontFamilies.SansSerif);
            }
        }
    }
}
