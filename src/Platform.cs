using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
namespace LumaPane {
    internal sealed class ForegroundCodex
    {
        internal const string PackageFamily = "OpenAI.Codex_2p2nqsd0c76g0";
        private readonly long startedAfter;
        private IntPtr cachedWindow;
        private uint cachedPid;
        private long cachedStart;

        public ForegroundCodex(long startedAfter) { this.startedAfter = startedAfter; }
        public bool IsCurrent(IntPtr hwnd) { return cachedStart > 0 && hwnd == cachedWindow; }

        public bool TryGet(out long instance, out IntPtr window, out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            instance = 0;
            window = GetForegroundWindow();
            if (!IsUsable(window)) return false;
            uint pid;
            if (GetWindowThreadProcessId(window, out pid) == 0 || pid == 0) return false;
            if (window != cachedWindow || pid != cachedPid)
            {
                cachedWindow = window;
                cachedPid = pid;
                cachedStart = ReadIdentity(window, pid);
            }
            if (cachedStart <= startedAfter) return false;
            int cloaked;
            if (DwmGetWindowAttribute(window, 14, out cloaked, 4) != 0 || cloaked != 0) return false;
            NativeRect frame;
            if (DwmGetWindowAttribute(window, 9, out frame, 16) != 0 && !GetWindowRect(window, out frame)) return false;
            var visible = Rectangle.FromLTRB(frame.Left, frame.Top, frame.Right, frame.Bottom);
            bounds = Rectangle.Intersect(visible, SystemInformation.VirtualScreen);
            if (bounds.Width < 340 || bounds.Height < 240 ||
                (long)bounds.Width * bounds.Height > 36000000) return false;
            instance = cachedStart;
            return IsUsable(window);
        }

        internal static bool IsUsable(IntPtr window)
        {
            return window != IntPtr.Zero && window == GetForegroundWindow() && IsWindowVisible(window) && !IsIconic(window);
        }

        private static long ReadIdentity(IntPtr window, uint pid)
        {
            // Reject owned popups and tool windows before opening a query-only process handle.
            if (GetWindow(window, 4) != IntPtr.Zero || (GetWindowLong(window, -20) & 0x80) != 0) return 0;
            var className = new StringBuilder(128);
            if (GetClassName(window, className, className.Capacity) == 0 || className.ToString() != "Chrome_WidgetWin_1") return 0;
            IntPtr process = OpenProcess(0x1000, false, pid);
            if (process == IntPtr.Zero) return 0;
            try
            {
                uint length = 128;
                var name = new StringBuilder((int)length);
                if (GetPackageFamilyName(process, ref length, name) != 0 ||
                    (!String.Equals(name.ToString(), PackageFamily, StringComparison.OrdinalIgnoreCase) && name.ToString() != "OpenAI.CodexBeta_2p2nqsd0c76g0"))
                    return 0;
                long creation, exit, kernel, user;
                return GetProcessTimes(process, out creation, out exit, out kernel, out user) ? creation : 0;
            }
            finally { CloseHandle(process); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int length);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, uint size);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect value, uint size);
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")] private static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetPackageFamilyName(IntPtr process, ref uint length, StringBuilder name);
    }
}
namespace LumaPane {
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string ValueName = "LumaPane";
        private static readonly object Missing = new object();
        private enum State { Absent, Owned, Foreign }

        public static bool IsEnabled(string exePath)
        {
            var command = Command(exePath);
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                return key != null && Read(key, command) == State.Owned;
        }

        public static void SetEnabled(string exePath, bool enabled)
        {
            var command = Command(exePath);
            if (enabled && !File.Exists(Path.GetFullPath(exePath)))
                throw new FileNotFoundException("The assistant executable could not be found.", exePath);

            PersistenceLock.Run("run", delegate
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null)
                    {
                        if (!enabled) return;
                        throw new IOException("The current user's Windows Run key is unavailable.");
                    }

                    var existing = Read(key, command);
                    if (existing == State.Foreign)
                        throw new IOException("The startup entry has a different value and was left unchanged.");
                    var desired = enabled ? State.Owned : State.Absent;
                    if (existing == desired) return;
                    if (Read(key, command) != existing)
                        throw new IOException("The startup entry changed concurrently and was left unchanged.");

                    if (enabled) key.SetValue(ValueName, command, RegistryValueKind.String);
                    else key.DeleteValue(ValueName, true);

                    if (Read(key, command) != desired)
                        throw new IOException("The startup entry changed after the operation. Check Windows startup settings.");
                }
            });
        }

        internal static string Command(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath) || exePath.IndexOf('"') >= 0)
                throw new ArgumentException("An absolute executable path is required.", "exePath");
            foreach (char c in exePath)
                if (char.IsControl(c)) throw new ArgumentException("Invalid executable path.", "exePath");

            bool driveRooted = exePath.Length >= 3 && exePath[1] == ':' &&
                (exePath[2] == '\\' || exePath[2] == '/');
            if (!driveRooted && !exePath.StartsWith(@"\\", StringComparison.Ordinal))
                throw new ArgumentException("An absolute executable path is required.", "exePath");
            var absolute = Path.GetFullPath(exePath);
            if (!string.Equals(Path.GetExtension(absolute), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The startup target must be an executable.", "exePath");
            return "\"" + absolute + "\" --startup";
        }

        internal static bool OwnsValue(string expectedCommand, object value, RegistryValueKind kind)
        {
            return kind == RegistryValueKind.String && string.Equals(expectedCommand, value as string, StringComparison.Ordinal);
        }

        private static State Read(RegistryKey key, string command)
        {
            var value = key.GetValue(ValueName, Missing, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (!ReferenceEquals(value, Missing))
                return OwnsValue(command, value, key.GetValueKind(ValueName)) ? State.Owned : State.Foreign;

            // GetValue can return the default for unsupported registry value kinds, which are foreign.
            foreach (var name in key.GetValueNames())
                if (string.Equals(name, ValueName, StringComparison.OrdinalIgnoreCase)) return State.Foreign;
            return State.Absent;
        }
    }

    internal static class PersistenceLock
    {
        internal static void Run(string purpose, Action work)
        {
            using (var mutex = new Mutex(false, @"Local\LumaPane-" + purpose))
            {
                bool locked = false;
                try
                {
                    try { locked = mutex.WaitOne(TimeSpan.FromSeconds(4)); }
                    catch (AbandonedMutexException) { locked = true; }
                    if (!locked) throw new IOException("The assistant is busy updating settings.");
                    work();
                }
                finally
                {
                    if (locked) mutex.ReleaseMutex();
                }
            }
        }
    }
}
