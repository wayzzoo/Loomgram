using System;
using System.Runtime.InteropServices;

namespace Loomgram
{
    internal sealed class WindowShape
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Point { public int X, Y; }

        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Rect bounds);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out Rect bounds);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref Point origin);
        [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int x, int y, int right, int bottom, int w, int h);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int x, int y, int right, int bottom);
        [DllImport("gdi32.dll")] private static extern int CombineRgn(IntPtr dest, IntPtr first, IntPtr second, int mode);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr region);

        private Rect previous;
        private int lastRadius;
        private bool updating;

        private static bool Extend(IntPtr region, int left, int top, int right, int bottom)
        {
            var strip = CreateRectRgn(left, top, right, bottom);
            if (strip == IntPtr.Zero) return false;
            const int union = 2;
            int result = CombineRgn(region, region, strip, union);
            DeleteObject(strip);
            return result != 0;
        }

        public void Update(IntPtr hwnd)
        {
            if (updating || IsIconic(hwnd)) return;
            updating = true;
            try
            {
                if (IsZoomed(hwnd))
                {
                    if (lastRadius != 0 && SetWindowRgn(hwnd, IntPtr.Zero, true) != 0)
                        lastRadius = 0;
                    return;
                }
                Rect window, client;
                if (!GetWindowRect(hwnd, out window) || !GetClientRect(hwnd, out client)) return;
                int radius = (int)Math.Round(GetDpiForWindow(hwnd) * 20.0 / 96);
                if (radius <= 0 || client.Right <= radius * 2 || client.Bottom <= radius * 2) return;
                var origin = new Point();
                if (!ClientToScreen(hwnd, ref origin)) return;
                client.Left = origin.X - window.Left;
                client.Top = origin.Y - window.Top;
                client.Right += client.Left;
                client.Bottom += client.Top;
                if (lastRadius == radius && client.Equals(previous)) return;

                var region = CreateRoundRectRgn(client.Left, client.Top, client.Right + 1,
                    client.Bottom + 1, radius * 2, radius * 2);
                if (region == IntPtr.Zero) return;
                // Keep the invisible resize borders along the straight edges.
                if (!Extend(region, 0, client.Top + radius, window.Right - window.Left, client.Bottom - radius) ||
                    !Extend(region, client.Left + radius, 0, client.Right - radius, window.Bottom - window.Top) ||
                    SetWindowRgn(hwnd, region, true) == 0)
                {
                    DeleteObject(region);
                    return;
                }
                previous = client;
                lastRadius = radius;
            }
            finally { updating = false; }
        }
    }
}
