using System.Runtime.InteropServices;

namespace WinVibe.Services;

internal static class TaskbarService
{
    private const int DefaultTaskbarHeight = 48;

    public static double GetTaskbarTop()
    {
        try
        {
            var handle = FindWindow("Shell_TrayWnd", null);
            if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect))
                return Math.Max(0, rect.Top);
        }
        catch
        {
            // Fall back to the usual Windows 11 taskbar position.
        }

        return Math.Max(0, System.Windows.SystemParameters.PrimaryScreenHeight - DefaultTaskbarHeight);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr handle, out NativeRect rect);
}