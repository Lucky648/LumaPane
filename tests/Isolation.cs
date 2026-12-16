using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LumaPane
{
    internal static partial class OverlayProbe
    {
        private const uint DesktopReadObjects = 0x0001;
        private const uint DesktopCreateWindow = 0x0002;
        private const uint DesktopWriteObjects = 0x0080;
        private const int UoiName = 2;
        private const int GwlExstyle = -20;
        private const int WsExTransparent = 0x00000020;
        private const int WsExToolwindow = 0x00000080;
        private const int WsExLayered = 0x00080000;
        private const int WsExNoactivate = 0x08000000;
        private const int WmNchittest = 0x0084;
        private const int WmMouseactivate = 0x0021;
        private const int Httransparent = -1;
        private const int MaNoactivate = 3;

        [STAThread]
        public static int Main()
        {
            try
            {
                int status = 77;
                Exception workerFailure = null;
                var worker = new Thread(() =>
                {
                    try { status = CheckPrivateDesktop(); }
                    catch (Exception ex) { workerFailure = ex; }
                });
                worker.SetApartmentState(ApartmentState.STA);
                worker.Start();
                worker.Join();
                if (workerFailure != null) throw new InvalidOperationException("Native probe failed.", workerFailure);
                return status;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: " + ex);
                return 1;
            }
        }

        private static int CheckPrivateDesktop()
        {
            IntPtr original = GetThreadDesktop(GetCurrentThreadId());
            string originalName = GetDesktopName(original);
            if (originalName == null)
                return Skip("cannot identify the current desktop");

            string privateName = "StarlightProbe_" + Guid.NewGuid().ToString("N");
            IntPtr desktop = CreateDesktop(privateName, null, IntPtr.Zero, 0,
                DesktopReadObjects | DesktopCreateWindow | DesktopWriteObjects, IntPtr.Zero);
            if (desktop == IntPtr.Zero)
                return Skip("cannot create a private desktop: Win32 " + Marshal.GetLastWin32Error());

            try
            {
                // Bind this thread only; never switch the user's input desktop.
                if (!SetThreadDesktop(desktop))
                    return Skip("cannot enter the private desktop: Win32 " + Marshal.GetLastWin32Error());
                string actualName = GetDesktopName(GetThreadDesktop(GetCurrentThreadId()));
                if (!String.Equals(actualName, privateName, StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(actualName, originalName, StringComparison.OrdinalIgnoreCase))
                    return Skip("cannot verify desktop isolation");

                CheckOverlay();
                return 0;
            }
            finally
            {
                // The OS closes our private desktop handle on process exit if WinForms still owns thread windows.
                if (SetThreadDesktop(original))
                    CloseDesktop(desktop);
            }
        }
        private static string GetDesktopName(IntPtr desktop)
        {
            var name = new StringBuilder(256);
            uint required;
            if (desktop != IntPtr.Zero && GetUserObjectInformation(desktop, UoiName, name, 512, out required))
                return name.ToString();
            return null;
        }

        private static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }

        private static int Skip(string reason)
        {
            Console.WriteLine("SKIP: private desktop probe; " + reason + ".");
            return 77;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDesktop(uint threadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateDesktop(string name, string device, IntPtr mode, uint flags, uint access, IntPtr attributes);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetThreadDesktop(IntPtr desktop);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder info, uint length, out uint required);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rectangle);

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetFocus();

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
    }
}
