using System.ComponentModel;
using System.Diagnostics;

namespace KeyGlide.Windows;

public static class ForegroundApp
{
    // The desktop and taskbar belong to explorer.exe but are not an app the user is working in.
    private static readonly string[] ShellWindows = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    /// <summary>Process name of the window in front, without ".exe", or "" when no app is active.
    /// Only the name is read, never window titles or contents.</summary>
    public static string Name()
    {
        var window = Native.GetForegroundWindow();
        if (window == 0 || Native.GetWindowThreadProcessId(window, out var id) == 0) return "";
        var className = new char[64];
        var length = Native.GetClassName(window, className, className.Length);
        if (ShellWindows.Contains(new string(className, 0, length))) return "";
        try
        {
            using var process = Process.GetProcessById((int)id);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception) { return ""; }
    }
}
