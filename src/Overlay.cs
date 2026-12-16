using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LumaPane
{
    internal sealed class OverlayForm : Form
    {
        private Surface surface;
        private bool shown;
        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x00080000 | 0x00000020 | 0x00000080 | 0x08000000;
                return p;
            }
        }

        [DllImport("user32.dll")] private static extern int GetWindowLongW(IntPtr handle, int index);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr handle);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr handle, uint command);
        private IntPtr winter;
        private long nextWinterCheck;
        private void Place()
        {
            long time = System.Diagnostics.Stopwatch.GetTimestamp();
            if (shown && time < nextWinterCheck) return;
            nextWinterCheck = time + System.Diagnostics.Stopwatch.Frequency / 3;
            bool promote = !shown || (GetWindowLongW(Handle, -20) & 8) == 0;
            if (promote && !SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0053))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            shown = true;
            winter = Native.FindWindow(null, "Codex Daily Animation");
            if (winter == IntPtr.Zero || !IsWindowVisible(winter) ||
                (GetWindowLongW(winter, -20) & 8) == 0) return;
            // Touch only our own window. Keep the existing effect above it.
            IntPtr cursor = winter;
            for (int i = 0; i < 128 && cursor != IntPtr.Zero; i++)
            {
                cursor = GetWindow(cursor, 3);
                if (cursor != Handle) continue;
                if (!SetWindowPos(Handle, winter, 0, 0, 0, 0, 0x0013))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                break;
            }
        }
        public void Present(Rectangle bounds, double opacity, Action<Graphics> draw)
        {
            if (opacity <= 0 || bounds.Width <= 0 || bounds.Height <= 0) { Withdraw(); return; }
            byte alpha = (byte)Math.Round(Math.Min(1, opacity) * 255);
            if (surface == null || surface.Width != bounds.Width || surface.Height != bounds.Height)
            {
                if (surface != null) surface.Dispose();
                surface = null;
                surface = new Surface(bounds.Width, bounds.Height);
            }
            using (Graphics g = Graphics.FromImage(surface.Pixels))
                draw(g);

            var position = new Point(bounds.X, bounds.Y);
            var size = new Size(bounds.Width, bounds.Height);
            var zero = Point.Empty;
            var blend = new Blend { Alpha = alpha, Format = 1 };
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref size, surface.Dc,
                ref zero, 0, ref blend, 2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            Place();
        }

        public void Withdraw()
        {
            if (shown && IsHandleCreated)
                SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0010 | 0x0080 | 0x0001 | 0x0002 | 0x0004);
            shown = false;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0084) { message.Result = new IntPtr(-1); return; }
            if (message.Msg == 0x0021) { message.Result = new IntPtr(3); return; }
            base.WndProc(ref message);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && surface != null) { surface.Dispose(); surface = null; }
            base.Dispose(disposing);
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend { public byte Operation, Flags, Alpha, Format; }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, Bits;
            public uint Compression, ImageSize;
            public int XPels, YPels;
            public uint Colors, Important;
        }

        private sealed class Surface : IDisposable
        {
            public readonly int Width, Height;
            public IntPtr Dc;
            public Bitmap Pixels;
            private IntPtr nativeBitmap, previousBitmap;

            public Surface(int width, int height)
            {
                Width = width; Height = height;
                try
                {
                    Dc = CreateCompatibleDC(IntPtr.Zero);
                    if (Dc == IntPtr.Zero) throw new InvalidOperationException("无法创建动画画布。");
                    var info = new BitmapInfo { Size = 40, Width = width, Height = -height, Planes = 1, Bits = 32 };
                    IntPtr data;
                    nativeBitmap = CreateDIBSection(Dc, ref info, 0, out data, IntPtr.Zero, 0);
                    if (nativeBitmap == IntPtr.Zero || data == IntPtr.Zero)
                        throw new InvalidOperationException("无法分配动画画布。");
                    previousBitmap = SelectObject(Dc, nativeBitmap);
                    if (previousBitmap == IntPtr.Zero || previousBitmap == new IntPtr(-1))
                        throw new InvalidOperationException("无法绑定动画画布。");
                    Pixels = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, data);
                }
                catch { Dispose(); throw; }
            }

            public void Dispose()
            {
                if (Pixels != null) { Pixels.Dispose(); Pixels = null; }
                if (previousBitmap != IntPtr.Zero && previousBitmap != new IntPtr(-1)) SelectObject(Dc, previousBitmap);
                if (nativeBitmap != IntPtr.Zero) DeleteObject(nativeBitmap);
                if (Dc != IntPtr.Zero) DeleteDC(Dc);
                previousBitmap = nativeBitmap = Dc = IntPtr.Zero;
            }
        }

        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr item);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr destDc, ref Point dest, ref Size size, IntPtr srcDc, ref Point src, int key, ref Blend blend, uint flags);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    }
}
