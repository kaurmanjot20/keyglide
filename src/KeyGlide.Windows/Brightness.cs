using System.Management;

namespace KeyGlide.Windows;

/// <summary>Built-in screen brightness through WMI.
/// Writes are slow, so they run in the background and only the newest is kept.</summary>
public static class Brightness
{
    private static readonly object Gate = new();
    private static int? _pending;
    private static bool _writing;

    /// <summary>0 to 1, or null when the screen does not support it (most external monitors).</summary>
    public static double? Get()
    {
        try
        {
            using var search = Search("WmiMonitorBrightness");
            foreach (var monitor in search.Get())
                return (byte)monitor["CurrentBrightness"] / 100.0;
        }
        catch (ManagementException) { }
        return null;
    }

    public static void Set(double level)
    {
        lock (Gate)
        {
            _pending = (int)Math.Round(Math.Clamp(level, 0, 1) * 100);
            if (_writing) return;
            _writing = true;
        }
        Task.Run(Write);
    }

    private static void Write()
    {
        while (true)
        {
            int percent;
            lock (Gate)
            {
                if (_pending is not { } next)
                {
                    _writing = false;
                    return;
                }
                percent = next;
                _pending = null;
            }

            try
            {
                using var search = Search("WmiMonitorBrightnessMethods");
                foreach (ManagementObject monitor in search.Get())
                    monitor.InvokeMethod("WmiSetBrightness", [0u, (byte)percent]); // timeout, percent
                BrightnessFlyout.Show();
            }
            catch (ManagementException) { } // unsupported or gone; the slider has no effect
        }
    }

    private static ManagementObjectSearcher Search(string type) =>
        new(@"root\wmi", $"SELECT * FROM {type} WHERE Active=TRUE");
}
