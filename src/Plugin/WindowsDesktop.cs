using System;
using System.Runtime.InteropServices;

namespace TeviFitMod
{
    // Unity can report its last framebuffer as currentResolution in borderless mode.
    // Windows display modes are in physical pixels, independent of desktop scaling.
    internal static class WindowsDesktop
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MonitorInfo
        {
            public int Size;
            public int Left, Top, Right, Bottom;
            public int WorkLeft, WorkTop, WorkRight, WorkBottom;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string Device;
        }

        [StructLayout(LayoutKind.Explicit, Size = 220)]
        struct DisplayMode
        {
            [FieldOffset(68)] public ushort Size;
            [FieldOffset(172)] public int Width;
            [FieldOffset(176)] public int Height;
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool EnumDisplaySettingsW(string device, int index, ref DisplayMode mode);

        const int Current = -1, Registry = -2;
        static string device;
        static int lastWidth, lastHeight;

        public static void Resolve(bool exclusive, ref int width, ref int height)
        {
            try
            {
                var window = GetActiveWindow();
                if (window != IntPtr.Zero)
                {
                    var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                    if (GetMonitorInfoW(MonitorFromWindow(window, 2), ref info))
                        device = info.Device;
                }
                var mode = new DisplayMode { Size = (ushort)Marshal.SizeOf(typeof(DisplayMode)) };
                // Exclusive fullscreen may temporarily change the Windows display mode.
                if ((EnumDisplaySettingsW(device, exclusive ? Registry : Current, ref mode) ||
                    EnumDisplaySettingsW(null, Current, ref mode)) && mode.Width >= 640 && mode.Height >= 360)
                {
                    lastWidth = mode.Width;
                    lastHeight = mode.Height;
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            if (lastWidth > 0 && lastHeight > 0)
            {
                width = lastWidth;
                height = lastHeight;
            }
        }
    }
}
