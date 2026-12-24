using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Diagnostic window: finger positions, report recording and the hold key.</summary>
public sealed class MainWindow : Window
{
    private static readonly Brush[] Colors =
        [Brushes.DeepSkyBlue, Brushes.Orange, Brushes.LimeGreen, Brushes.HotPink, Brushes.Gold];

    private readonly TouchpadInput _input = new();
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBlock _readout = new() { FontFamily = new FontFamily("Consolas"), MinHeight = 90 };
    private readonly Button _record = new() { Content = "Start recording (R)", Padding = new Thickness(12, 4, 12, 4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 8) };
    private readonly Canvas _pad = new() { Background = new SolidColorBrush(Color.FromRgb(30, 34, 40)), ClipToBounds = false };
    private readonly Grid _padHost = new();
    private IReadOnlyList<Contact> _contacts = [];
    private double _aspect = 1.6;
    private StreamWriter? _recording;
    private byte[]? _recordingDevice;
    private readonly Stopwatch _clock = new();
    private static readonly (string Name, int Key)[] HoldKeys =
        [("Right Ctrl", HoldKeyHook.RightCtrl), ("Left Windows", HoldKeyHook.LeftWin), ("Right Windows", HoldKeyHook.RightWin)];
    private readonly ComboBox _holdKey = new() { Width = 140, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock _padState = new() { FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 4), Text = "Pad: closed" };
    private readonly TextBox _scratch = new() { Height = 48, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Text = "Type, select and copy here to test shortcuts." };
    private readonly Border _frame = new() { BorderThickness = new Thickness(4), BorderBrush = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private HoldKeyHook? _hook;
    private readonly SliderTracker _sliders = new();
    private readonly TextBlock _level = new() { FontSize = 16, Margin = new Thickness(0, 0, 0, 4), Text = "Left edge: brightness. Right edge: volume." };
    private double? _value; // level being adjusted by the current slide
    private bool _readingLevel;
    private readonly ButtonRow _buttons = new();
    private readonly StepCounter _steps = new(), _volumeSteps = new();
    private readonly ButtonEditor _editor = new();
    private readonly TextBlock _appLine = new() { Margin = new Thickness(0, 0, 0, 4) };
    private readonly string _ownName = Process.GetCurrentProcess().ProcessName;
    private string? _app, _seen;
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly TextBlock _slideStatus = new() { Margin = new Thickness(0, 0, 0, 4), Text = "Slider: no touch" };

    public MainWindow()
    {
        Title = "PadKey: touchpad test";
        Width = 1100;
        Height = 820;

        foreach (var (name, _) in HoldKeys) _holdKey.Items.Add(name);
        _holdKey.SelectedIndex = 0;
        var holdRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = "Hold key: ", VerticalAlignment = VerticalAlignment.Center }, _holdKey } };
        var top = new StackPanel { Children = { _status, holdRow, _padState, _appLine, _level, _slideStatus, _scratch, _record, _readout } };
        DockPanel.SetDock(top, Dock.Top);
        var editor = new ScrollViewer { Content = _editor, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(editor, Dock.Right);
        _sliders.BottomEnabled = _editor.Config.Bottom != BottomSlider.Off;
        _editor.Changed += () =>
        {
            _sliders.BottomEnabled = _editor.Config.Bottom != BottomSlider.Off;
            Draw();
        };
        _frame.Child = _pad;
        _padHost.Children.Add(_frame);
        Content = new DockPanel { Margin = new Thickness(16), Children = { editor, top, _padHost } };

        _watch.Tick += (_, _) => WatchApps();
        _watch.Start();
        _record.Click += (_, _) => ToggleRecording();
        KeyDown += (_, e) => { if (e.Key == Key.R && !e.IsRepeat && e.OriginalSource is not TextBox) ToggleRecording(); };
        _holdKey.SelectionChanged += (_, _) => { if (_hook is not null) _hook.HoldKey = HoldKeys[_holdKey.SelectedIndex].Key; };
        _padHost.SizeChanged += (_, _) => Draw();
        SourceInitialized += (_, _) => Start();
        Closed += (_, _) =>
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _watch.Stop();
            _hook?.Dispose();
            _recording?.Dispose();
        };
    }

    private void Start()
    {
        var source = (HwndSource)PresentationSource.FromVisual(this)!;
        source.AddHook((nint _, int message, nint wParam, nint lParam, ref bool _) =>
        {
            _input.ProcessMessage(message, wParam, lParam);
            return 0; // not marked handled: WM_INPUT must still reach DefWindowProc
        });
        _input.Report += OnReport;
        _input.DevicesChanged += () => { _contacts = []; _hook?.Touch(0); _sliders.Update([], false); _buttons.Update([], false, Layout.ButtonCount, 0); ShowDevice(); };
        StartHook();

        if (_input.Register(source.Handle)) ShowDevice();
        else _status.Text = "Windows refused the raw input registration. Restart the app.";
    }

    private void StartHook()
    {
        try
        {
            _hook = new HoldKeyHook(HoldKeys[_holdKey.SelectedIndex].Key);
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            _padState.Text = $"Hold key unavailable: {e.Message}";
            return;
        }
        _hook.StateChanged += state => Dispatcher.BeginInvoke(() => ShowPadState(state));
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => _hook?.Reset();

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Suspend or PowerModes.Resume) _hook?.Reset();
    }

    /// <summary>Selects the buttons of the app in front. PadKey's own window is ignored, so the
    /// last app's buttons stay on show and can be edited.</summary>
    private void FollowApp(string app)
    {
        if (app == _ownName || app == _app) return;
        _app = app;
        _editor.Show(app);
        _appLine.Text = $"In front: {(app.Length > 0 ? app : "no app")}. Buttons: {_editor.Selected.Name}";
    }

    // An app must stay in front for two ticks, so passing through the taskbar or Alt+Tab is ignored.
    private void WatchApps()
    {
        var app = ForegroundApp.Name();
        if (app == _seen) FollowApp(app);
        _seen = app;
    }

    private void ShowPadState(HoldState state)
    {
        if (state is HoldState.Pending or HoldState.Open) FollowApp(ForegroundApp.Name());
        _padState.Text = state switch
        {
            HoldState.Pending => "Pad: waiting",
            HoldState.Open => "Pad: OPEN",
            HoldState.PassThrough => "Pad: closed (shortcut)",
            _ => "Pad: closed",
        };
        _frame.BorderBrush = state == HoldState.Open ? Brushes.LimeGreen : Brushes.Transparent;
    }

    private void ShowDevice()
    {
        var device = _input.FirstDevice;
        _record.IsEnabled = device is not null || _recording is not null;
        _status.Text = device is null
            ? "No precision touchpad found. PadKey needs a Windows Precision Touchpad for this mode."
            : "Precision touchpad found. Touch it: each finger shows as a circle.";
        if (device is not null) _aspect = device.AspectRatio;
        Draw();
    }

    private void OnReport(TouchpadDevice device, byte[] report)
    {
        // A recording holds one device's descriptor, so it only takes that device's reports.
        if (_recording is not null && ReferenceEquals(_recordingDevice, device.Preparsed))
            Recording.WriteReport(_recording, _clock.ElapsedMilliseconds, report);

        if (device.Add(report) is not { } contacts) return;
        _contacts = contacts;
        _hook?.Touch(contacts.Count);
        var open = _hook?.PadOpen == true;
        if (_buttons.Update(contacts, open, Layout.ButtonCount, Environment.TickCount64) is { } pressed) Press(pressed);
        var step = _sliders.Update(contacts, open);
        ShowSlideStatus();
        if (step is { } slide) Slide(slide);
        _aspect = device.AspectRatio;
        Draw();
    }

    private void Press(int index)
    {
        var button = _editor.Selected.Buttons[index];
        // Outside the input message: opening an app or sleeping can pump messages.
        Dispatcher.BeginInvoke(() => _level.Text = $"Button {index + 1}: {Actions.Run(button) ?? button.Caption}");
    }

    private void ShowSlideStatus() => _slideStatus.Text = "Slider: " + _sliders.Status switch
    {
        SlideStatus.PadClosed => "pad closed (hold the key)",
        SlideStatus.StartedOutsideZone => $"touch started outside the shaded strips (x {_sliders.StartX:0.00})",
        SlideStatus.WaitingForMovement => "in a strip, move up or down",
        SlideStatus.MovedSideways => "ignored, the finger moved sideways first",
        SlideStatus.Sliding => "sliding",
        SlideStatus.TwoFingers => "ignored, two fingers",
        _ => "no touch",
    };

    private void Slide(SliderStep step)
    {
        if (step.Edge == Edge.Bottom)
        {
            SlideBottom(step);
            return;
        }

        if (step.Edge == Edge.Right)
        {
            SlideVolume(step);
            return;
        }

        // Reading a level pumps window messages, so more touch frames can arrive before it returns.
        if (_readingLevel) return;
        if (step.Started)
        {
            _readingLevel = true;
            try { _value = Brightness.Get(); }
            finally { _readingLevel = false; }
        }
        if (_value is not { } value)
        {
            _level.Text = "Brightness: not supported on this device";
            return;
        }

        _value = value = Math.Clamp(value + step.Delta, 0, 1);
        Brightness.Set(value);
        _level.Text = $"Brightness: {value:P0}";
    }

    // Volume keys move 2% each and make Windows show its own volume popup.
    private void SlideVolume(SliderStep step)
    {
        if (step.Started) _volumeSteps.Reset();
        var presses = _volumeSteps.Add(step.Delta, 0.02);
        for (var i = 0; i < Math.Abs(presses); i++)
            Actions.Press(Keys.ChordFor(presses > 0 ? ActionKind.VolumeUp : ActionKind.VolumeDown)!);
        _level.Text = "Volume";
    }

    private void SlideBottom(SliderStep step)
    {
        if (step.Started) _steps.Reset();
        var mode = _editor.Config.Bottom;
        if (mode == BottomSlider.Seek)
        {
            var presses = _steps.Add(step.Delta, 0.06);
            for (var i = 0; i < Math.Abs(presses); i++) Actions.Press([presses > 0 ? 0x27 : 0x25]); // Right, Left
        }
        else if (mode == BottomSlider.Scroll && _steps.Add(step.Delta, 0.02) is var notches and not 0)
            Actions.ScrollHorizontally(notches * 40);
        _level.Text = $"Bottom: {mode}";
    }

    private void ToggleRecording()
    {
        if (_recording is not null)
        {
            var path = ((FileStream)_recording.BaseStream).Name;
            _recording.Dispose();
            _recording = null;
            _record.Content = "Start recording (R)";
            _status.Text = $"Saved {path}";
            return;
        }

        if (_input.FirstDevice is not { } device) return;
        var folder = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PadKey", "recordings");
        Directory.CreateDirectory(folder);
        var file = System.IO.Path.Combine(folder, $"touch-{DateTime.Now:yyyyMMdd-HHmmss}.txt");

        _recording = new StreamWriter(file);
        _recordingDevice = device.Preparsed;
        Recording.WriteHeader(_recording, device.Preparsed);
        _clock.Restart();
        _record.Content = "Stop recording (R)";
        _status.Text = $"Recording to {file}";
    }

    private void Draw()
    {
        var (availableWidth, availableHeight) = (_padHost.ActualWidth, _padHost.ActualHeight);
        if (availableWidth <= 40 || availableHeight <= 40) return;

        // Margin keeps the border and circles at the edges fully visible.
        var width = Math.Min(availableWidth - 40, (availableHeight - 40) * _aspect);
        _pad.Width = width;
        _pad.Height = width / _aspect;
        _pad.Children.Clear();

        foreach (var left in new[] { 0, _pad.Width * (1 - SliderTracker.EdgeWidth) })
        {
            var zone = new Rectangle { Width = _pad.Width * SliderTracker.EdgeWidth, Height = _pad.Height, Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)) };
            Canvas.SetLeft(zone, left);
            _pad.Children.Add(zone);
        }

        var layout = _editor.Selected;
        var buttonWidth = _pad.Width / layout.Buttons.Count;
        for (var i = 0; i < layout.Buttons.Count; i++)
        {
            var label = new Border
            {
                Width = buttonWidth,
                Height = _pad.Height * ButtonRow.Height,
                BorderBrush = Brushes.SlateGray,
                BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = layout.Buttons[i].Caption, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            Canvas.SetLeft(label, i * buttonWidth);
            _pad.Children.Add(label);
        }
        if (_editor.Config.Bottom != BottomSlider.Off)
        {
            var strip = new Rectangle { Width = _pad.Width, Height = _pad.Height * SliderTracker.BottomHeight, Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)) };
            Canvas.SetTop(strip, _pad.Height - strip.Height);
            _pad.Children.Add(strip);
        }

        foreach (var contact in _contacts)
        {
            var dot = new Ellipse { Width = 36, Height = 36, Stroke = Colors[contact.Id % Colors.Length], StrokeThickness = 4 };
            Canvas.SetLeft(dot, contact.X * _pad.Width - 18);
            Canvas.SetTop(dot, contact.Y * _pad.Height - 18);
            _pad.Children.Add(dot);
        }

        _readout.Text = $"Fingers: {_contacts.Count}\n" + string.Join("\n",
            _contacts.Select(c => $"id {c.Id}: x {c.X:0.000}  y {c.Y:0.000}"));
    }
}
