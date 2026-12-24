using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Live view of the pad, for checking the touchpad.</summary>
public sealed class TestView : DockPanel
{
    private readonly Engine _engine;
    private readonly SettingsStore _store;
    private readonly TextBlock _info = new() { TextWrapping = TextWrapping.Wrap, FontFamily = new System.Windows.Media.FontFamily("Consolas") };
    private readonly TextBox _scratch = new() { Height = 48, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Text = "Type, select and copy here to test shortcuts.", Margin = new Thickness(0, 8, 0, 8) };
    private readonly PadView _pad = new();

    public TestView(Engine engine, SettingsStore store)
    {
        (_engine, _store) = (engine, store);
        Margin = new Thickness(0);
        foreach (var child in new UIElement[] { _info, _scratch })
        {
            SetDock(child, Dock.Top);
            Children.Add(child);
        }
        Children.Add(new Viewbox { Child = _pad });
    }

    public void Attach()
    {
        _engine.Updated += Refresh;
        Refresh();
    }

    public void Detach()
    {
        _engine.Updated -= Refresh;
    }

    private void Refresh()
    {
        if (!IsVisible) return;
        _info.Text = string.Join("\n",
            _engine.HasTouchpad ? "Precision touchpad found." : "No precision touchpad found: mouse mode.",
            $"Pad: {_engine.State}   Mode: {(_engine.MouseMode ? "mouse" : "touchpad")}",
            $"App in front: {(_engine.App.Length > 0 ? _engine.App : "none")}   Buttons: {_engine.Layout.Name}",
            $"Slider: {Describe(_engine.SlideStatus)}",
            _engine.Message.Length > 0 ? _engine.Message : " ",
            $"Fingers: {_engine.Contacts.Count}   " + string.Join("  ", _engine.Contacts.Select(c => $"{c.Id}: {c.X:0.00},{c.Y:0.00}")));
        _pad.Draw(_engine, _store.Config, minimal: false);
    }

    private string Describe(SlideStatus status) => status switch
    {
        SlideStatus.PadClosed => "pad closed (hold the key)",
        SlideStatus.StartedOutsideZone => $"touch started outside the shaded strips (x {_engine.SlideStartX:0.00})",
        SlideStatus.WaitingForMovement => "in a strip, move to slide",
        SlideStatus.MovedSideways => "ignored, wrong direction first",
        SlideStatus.Sliding => "sliding",
        SlideStatus.TwoFingers => "ignored, two fingers",
        _ => "no touch",
    };
}
