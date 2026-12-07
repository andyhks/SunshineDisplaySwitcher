using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace SunshineDisplaySwitcher
{
    public enum TrayVisualState
    {
        IdleEnabled,
        StreamingActive,
        Paused
    }

    public static class IconHelper
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon CreateTrayIcon(TrayVisualState state, int size)
        {
            using (var bmp = new Bitmap(size, size))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color accent;
                switch (state)
                {
                    case TrayVisualState.StreamingActive:
                        accent = Color.FromArgb(16, 185, 129); // Emerald green
                        break;
                    case TrayVisualState.Paused:
                        accent = Color.FromArgb(148, 163, 184); // Slate gray
                        break;
                    default:
                        accent = Color.FromArgb(59, 130, 246); // Blue
                        break;
                }

                float s = size / 32f;

                // Back monitor (primary)
                using (var backFill = new SolidBrush(Color.FromArgb(45, 55, 72)))
                using (var backBorder = new Pen(Color.FromArgb(203, 213, 225), 1.6f * s))
                {
                    var r1 = new RectangleF(2f * s, 4f * s, 18f * s, 13f * s);
                    g.FillRectangle(backFill, r1);
                    g.DrawRectangle(backBorder, r1.X, r1.Y, r1.Width, r1.Height);
                }

                // Front monitor (second screen)
                using (var frontFill = new SolidBrush(accent))
                using (var frontBorder = new Pen(Color.White, 1.8f * s))
                {
                    var r2 = new RectangleF(10f * s, 11f * s, 19f * s, 14f * s);
                    g.FillRectangle(frontFill, r2);
                    g.DrawRectangle(frontBorder, r2.X, r2.Y, r2.Width, r2.Height);
                }

                // Monitor stand
                using (var standPen = new Pen(Color.White, 2f * s))
                {
                    g.DrawLine(standPen, 19.5f * s, 25.5f * s, 19.5f * s, 29f * s);
                    g.DrawLine(standPen, 14f * s, 29f * s, 25f * s, 29f * s);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }
}
