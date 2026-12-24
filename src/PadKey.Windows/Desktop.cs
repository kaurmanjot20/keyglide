using Microsoft.Win32;

namespace PadKey.Windows;

public static class OverlayPlacement
{
    private const int GwlExStyle = -20;
    private const nint Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;

    /// <summary>Makes a window unfocusable and hidden from Alt+Tab, and optionally click-through.</summary>
    public static void SetStyle(nint window, bool clickThrough)
    {
        var style = (Native.GetWindowLongPtr(window, GwlExStyle) | ToolWindow | NoActivate) & ~Transparent;
        Native.SetWindowLongPtr(window, GwlExStyle, clickThrough ? style | Transparent : style);
    }

    /// <summary>Puts the window at the bottom centre of the monitor holding the active window.
    /// Width and height are in 96 DPI units; the result is in physical pixels.</summary>
    public static (int Left, int Top, int Right, int Bottom) Place(nint window, double width, double height)
    {
        var monitor = Native.MonitorFromWindow(Native.GetForegroundWindow(), 2 /* nearest */);
        var info = new Native.MonitorInfo { Size = 40 };
        Native.GetMonitorInfo(monitor, ref info);
        var scale = Native.GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? dpi / 96.0 : 1;

        var work = info.Work;
        // Shrink to fit small or heavily scaled screens.
        var fit = Math.Min(1, Math.Min((work.Right - work.Left) * 0.9 / (width * scale), (work.Bottom - work.Top) * 0.9 / (height * scale)));
        var (w, h) = ((int)(width * scale * fit), (int)(height * scale * fit));
        var (x, y) = (work.Left + (work.Right - work.Left - w) / 2, work.Bottom - h - (int)(16 * scale));
        Native.SetWindowPos(window, -1 /* topmost */, x, y, w, h, 0x0010 /* no activate */);
        return (x, y, x + w, y + h);
    }
}

public static class FullScreen
{
    /// <summary>True during a full-screen app, game or presentation.</summary>
    public static bool Active() =>
        Native.SHQueryUserNotificationState(out var state) == 0 && state is 2 or 3 or 4;
}

/// <summary>Start with Windows, through the current user's Run key.</summary>
public static class Autostart
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "PadKey";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Run);
            return key?.GetValue(Name) is not null;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(Run);
            if (value) key.SetValue(Name, $"\"{Environment.ProcessPath}\" --tray");
            else key.DeleteValue(Name, throwOnMissingValue: false);
        }
    }
}
