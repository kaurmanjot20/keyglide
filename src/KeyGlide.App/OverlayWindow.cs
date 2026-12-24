using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using KeyGlide.Core;
using KeyGlide.Windows;

namespace KeyGlide.App;

/// <summary>The pad on screen. It never takes focus. It ignores the mouse unless in mouse mode.</summary>
public sealed class OverlayWindow : Window
{
    private readonly PadView _pad = new();
    private OverlayMode _mode;

    /// <summary>Position on the pad, 0 to 1.</summary>
    public event Action<double, double>? Clicked;
    /// <summary>Position on the pad and +1 or -1.</summary>
    public event Action<double, double, int>? Wheel;

    public OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Title = "KeyGlide pad";
        Content = new Viewbox { Child = _pad };

        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(
            (nint _, int message, nint _, nint _, ref bool handled) =>
            {
                if (message != 0x0021 /* WM_MOUSEACTIVATE */) return 0;
                handled = true;
                return 3; // MA_NOACTIVATE
            });
        _pad.MouseLeftButtonUp += (_, e) => Report(e, (x, y) => Clicked?.Invoke(x, y));
        _pad.MouseWheel += (_, e) => Report(e, (x, y) => Wheel?.Invoke(x, y, Math.Sign(e.Delta)));
    }

    /// <summary>Shows the pad on the active monitor and returns its area in physical pixels.</summary>
    public (int Left, int Top, int Right, int Bottom) Open(Engine engine, Config config, OverlayMode mode, bool clickable)
    {
        _mode = mode;
        Opacity = clickable ? 0.96 : 0.85;
        _pad.Draw(engine, config, mode == OverlayMode.Minimal);

        var window = new WindowInteropHelper(this).EnsureHandle();
        OverlayPlacement.SetStyle(window, clickThrough: !clickable);
        OverlayPlacement.Place(window, _pad.Width, _pad.Height);
        Show();
        // Again, in case the move to another monitor changed the scaling.
        return OverlayPlacement.Place(window, _pad.Width, _pad.Height);
    }

    public void Refresh(Engine engine, Config config)
    {
        if (IsVisible) _pad.Draw(engine, config, _mode == OverlayMode.Minimal);
    }

    private void Report(MouseEventArgs e, Action<double, double> report)
    {
        var point = e.GetPosition(_pad);
        // The minimal pad is only the button rows: top first, then media if present.
        var y = _mode != OverlayMode.Minimal ? point.Y / _pad.Height : point.Y < PadView.MinimalHeight ? 0 : 1;
        report(point.X / _pad.Width, y);
    }
}
