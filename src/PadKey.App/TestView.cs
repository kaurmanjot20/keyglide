using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Live view of the pad, for checking the touchpad and recording report samples.</summary>
public sealed class TestView : DockPanel
{
    private readonly Engine _engine;
    private readonly SettingsStore _store;
    private readonly TextBlock _info = new() { TextWrapping = TextWrapping.Wrap, FontFamily = new System.Windows.Media.FontFamily("Consolas") };
    private readonly TextBox _scratch = new() { Height = 48, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Text = "Type, select and copy here to test shortcuts.", Margin = new Thickness(0, 8, 0, 8) };
    private readonly Button _record = new() { Content = "Start recording", Padding = new Thickness(12, 4, 12, 4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
    private readonly PadView _pad = new();
    private readonly Stopwatch _clock = new();
    private StreamWriter? _recording;
    private byte[]? _recordingDevice;
    private string _saved = "";

    public TestView(Engine engine, SettingsStore store)
    {
        (_engine, _store) = (engine, store);
        Margin = new Thickness(12);
        foreach (var child in new UIElement[] { _info, _scratch, _record })
        {
            SetDock(child, Dock.Top);
            Children.Add(child);
        }
        Children.Add(new Viewbox { Child = _pad });
        _record.Click += (_, _) => ToggleRecording();
    }

    public void Attach()
    {
        _engine.Updated += Refresh;
        _engine.RawReport += Record;
        Refresh();
    }

    public void Detach()
    {
        _engine.Updated -= Refresh;
        _engine.RawReport -= Record;
        _recording?.Dispose();
        _recording = null;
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
            $"Fingers: {_engine.Contacts.Count}   " + string.Join("  ", _engine.Contacts.Select(c => $"{c.Id}: {c.X:0.00},{c.Y:0.00}")),
            _saved.Length > 0 ? _saved : " ");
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

    private void Record(TouchpadDevice device, byte[] report)
    {
        // A recording holds one device's descriptor, so it only takes that device's reports.
        if (_recording is not null && ReferenceEquals(_recordingDevice, device.Preparsed))
            Recording.WriteReport(_recording, _clock.ElapsedMilliseconds, report);
    }

    private void ToggleRecording()
    {
        if (_recording is not null)
        {
            var path = ((FileStream)_recording.BaseStream).Name;
            _recording.Dispose();
            _recording = null;
            _record.Content = "Start recording";
            _saved = $"Saved {path}";
        }
        else if (_engine.Device is { } device)
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PadKey", "recordings");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"touch-{DateTime.Now:yyyyMMdd-HHmmss}.txt");

            _recording = new StreamWriter(file);
            _recordingDevice = device.Preparsed;
            Recording.WriteHeader(_recording, device.Preparsed);
            _clock.Restart();
            _record.Content = "Stop recording";
            _saved = $"Recording to {file}";
        }
        Refresh();
    }
}
