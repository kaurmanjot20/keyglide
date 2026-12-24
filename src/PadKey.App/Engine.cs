using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Everything that runs while PadKey sits in the tray: input, pad state, sliders,
/// buttons, the app in front and the overlay. All members are used on the UI thread.</summary>
public sealed class Engine : IDisposable
{
    private readonly SettingsStore _store;
    private readonly TouchpadInput _input = new();
    private readonly SliderTracker _sliders = new();
    private readonly ButtonRow _buttons = new();
    private readonly StepCounter _steps = new();
    private readonly StrokeTracker _stroke = new();
    private Action<IReadOnlyList<PadPoint>>? _teach;
    private readonly OverlayWindow _overlay = new();
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly string _ownName = Process.GetCurrentProcess().ProcessName;
    private HoldKeyHook? _hook;
    private HwndSource? _window;
    private string? _seen;
    private double? _brightness; // level being adjusted
    private bool _readingLevel, _hasBrightness, _capturing;

    public IReadOnlyList<Contact> Contacts { get; private set; } = [];
    public double Aspect { get; private set; } = 1.6;
    public HoldState State { get; private set; }
    public string App { get; private set; } = "";
    public bool HasTouchpad { get; private set; }
    public string Message { get; private set; } = "";
    public SlideStatus SlideStatus => _sliders.Status;
    public double SlideStartX => _sliders.StartX;
    public bool MouseMode => _store.Config.MouseMode || !HasTouchpad;
    public Layout Layout => _store.Config.LayoutFor(App);

    /// <summary>Anything shown on screen may have changed.</summary>
    public event Action? Updated;
    public event Action<string>? AppChanged;
    public event Action<TouchpadDevice, byte[]>? RawReport;
    public event Action? TouchpadChanged;

    public TouchpadDevice? Device => _input.FirstDevice;

    /// <summary>The path being drawn, and the name of the last recognised shape.</summary>
    public IReadOnlyList<PadPoint> Trail => _stroke.Current;
    public string Recognised { get; private set; } = "";

    /// <summary>While set, drawings go here and nothing on the pad does anything else.</summary>
    public Action<IReadOnlyList<PadPoint>>? Teach
    {
        get => _teach;
        set { _teach = value; ApplyPause(); ShowOverlay(); }
    }

    public Engine(SettingsStore store)
    {
        _store = store;
        _overlay.Clicked += OnOverlayClick;
        _overlay.Wheel += OnOverlayWheel;
    }

    /// <summary>Set while a new hold key is being picked, so that the key reaches the window.</summary>
    public bool Capturing
    {
        set { _capturing = value; ApplyPause(); }
    }

    /// <summary>Asks for a shortcut to be pressed. An empty result means Esc. False if there is no hook.</summary>
    public bool RecordShortcut(Action<string> recorded)
    {
        if (_hook is null) return false;
        _hook.Record(text => _overlay.Dispatcher.BeginInvoke(() => recorded(text)));
        return true;
    }

    public void StopRecording() => _hook?.Record(null);

    public void Start()
    {
        _hasBrightness = Brightness.Get() is not null;
        try
        {
            _hook = new HoldKeyHook(_store.Config.HoldKey);
            _hook.StateChanged += state => _overlay.Dispatcher.BeginInvoke(() => OnState(state));
        }
        catch (Win32Exception e)
        {
            Message = $"The hold key is not available: {e.Message}";
        }

        // An invisible window to receive raw input.
        _window = new HwndSource(new HwndSourceParameters("PadKey input") { Width = 0, Height = 0, WindowStyle = 0 });
        _window.AddHook((nint _, int message, nint wParam, nint lParam, ref bool _) =>
        {
            _input.ProcessMessage(message, wParam, lParam);
            return 0; // not marked handled: WM_INPUT must still reach DefWindowProc
        });
        _input.Report += OnReport;
        _input.DevicesChanged += OnDevicesChanged;
        if (!_input.Register(_window.Handle)) Message = "Windows refused the raw input registration. Restart PadKey.";
        OnDevicesChanged();

        _store.Changed += Apply;
        Apply();
        _watch.Tick += (_, _) => { ApplyPause(); Watch(); };
        _watch.Start();
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _watch.Stop();
        _hook?.Dispose();
        _window?.Dispose();
        _overlay.Close();
    }

    public SliderRole Role(SliderRole role) => role == SliderRole.Brightness && !_hasBrightness ? SliderRole.Off : role;

    private void Apply()
    {
        var config = _store.Config;
        if (_hook is not null && _hook.HoldKey != config.HoldKey) _hook.HoldKey = config.HoldKey;
        _sliders.LeftEnabled = Role(config.Left) != SliderRole.Off;
        _sliders.RightEnabled = Role(config.Right) != SliderRole.Off;
        _sliders.BottomEnabled = Role(config.Bottom) is not (SliderRole.Off or SliderRole.Media);
        ApplyPause();
        ShowOverlay();
        Updated?.Invoke();
    }

    private void ApplyPause()
    {
        if (_hook is not null)
            _hook.Paused = _capturing || (_teach is null && (!_store.Config.Enabled || !Layout.Enabled
                || (_store.Config.PauseInFullScreen && FullScreen.Active())));
    }

    private void OnDevicesChanged()
    {
        HasTouchpad = _input.FirstDevice is not null;
        if (_input.FirstDevice is { } device) Aspect = device.AspectRatio;
        Contacts = [];
        _hook?.Touch(0);
        _sliders.Update([], false);
        _buttons.Update([], false, Layout.ButtonCount, 0);
        TouchpadChanged?.Invoke();
        ShowOverlay();
        Updated?.Invoke();
    }

    private void OnReport(TouchpadDevice device, byte[] report)
    {
        RawReport?.Invoke(device, report);
        if (device.Add(report) is not { } contacts) return;
        Contacts = contacts;
        Aspect = device.AspectRatio;

        // In mouse mode the touchpad only moves the cursor.
        if (!MouseMode)
        {
            _hook?.Touch(contacts.Count);
            var open = _hook?.PadOpen == true;
            if (contacts.Count > 0 && Trail.Count == 0) Recognised = "";
            var drawing = _stroke.Update(contacts, open, Aspect, (x, y) => PadZones.CanDrawFrom(Hit(x, y).Area));

            if (_teach is { } teach)
            {
                if (drawing is not null) teach(drawing);
            }
            else
            {
                if (_buttons.Update(contacts, open, Layout.ButtonCount, Environment.TickCount64, HasMediaRow) is { } pressed)
                    Press(pressed);
                if (_sliders.Update(contacts, open) is { } step) Slide(step);
                if (drawing is not null) Recognise(drawing);
            }
        }
        _overlay.Refresh(this, _store.Config);
        Updated?.Invoke();
    }

    private void OnState(HoldState state)
    {
        State = state;
        if (state != HoldState.Open) Recognised = "";
        if (state is HoldState.Pending or HoldState.Open) Follow(ForegroundApp.Name());
        ShowOverlay();
        Updated?.Invoke();
    }

    private void ShowOverlay()
    {
        var config = _store.Config;
        // Mouse mode cannot work without something to click, so "off" does not apply there.
        var mode = MouseMode && config.Overlay == OverlayMode.Off ? OverlayMode.Full : config.Overlay;
        if (_teach is not null) mode = OverlayMode.Full; // the trail has to be visible
        if (State != HoldState.Open || mode == OverlayMode.Off)
        {
            _overlay.Hide();
            if (_hook is not null) _hook.PadBounds = null;
            return;
        }

        var bounds = _overlay.Open(this, config, mode, clickable: MouseMode);
        if (_hook is not null) _hook.PadBounds = MouseMode ? bounds : null;
    }

    // An app must stay in front for two ticks, so passing through the taskbar or Alt+Tab is ignored.
    private void Watch()
    {
        var app = ForegroundApp.Name();
        if (app == _seen) Follow(app);
        _seen = app;
    }

    // PadKey's own windows are ignored, so the last app's buttons stay.
    private void Follow(string app)
    {
        if (app == _ownName || app == App) return;
        App = app;
        ApplyPause();
        AppChanged?.Invoke(app);
        Updated?.Invoke();
    }

    private void Press(int index)
    {
        // Indexes past the app's own buttons are the media row.
        var button = index < Layout.ButtonCount ? Layout.Buttons[index] : Config.MediaButtons[index - Layout.ButtonCount];
        if (!button.Hidden) Run(button, $"Button {index + 1}");
    }

    private void Recognise(IReadOnlyList<PadPoint> drawing)
    {
        var shapes = _store.Config.Shapes;
        if (shapes.Count == 0) return;

        var shape = ShapeRecognizer.Match(drawing, shapes, Layout.Id);
        Recognised = shape?.Action.Caption ?? "Not recognised";
        if (shape is not null) Run(shape.Action, "Shape");
    }

    // Outside the input message: opening an app or sleeping can pump messages.
    private void Run(PadButton button, string source) => _overlay.Dispatcher.BeginInvoke(() =>
    {
        var error = Actions.Run(button);
        Message = $"{source}: {error ?? button.Caption}";
        if (error is not null) Recognised = error;
        _overlay.Refresh(this, _store.Config);
        Updated?.Invoke();
    });

    private void Slide(SliderStep step)
    {
        var config = _store.Config;
        var role = Role(step.Edge switch { Edge.Left => config.Left, Edge.Right => config.Right, _ => config.Bottom });
        if (step.Started) _steps.Reset();

        switch (role)
        {
            case SliderRole.Brightness:
                ChangeBrightness(step.Delta, reread: step.Started);
                break;
            case SliderRole.Volume:
                // Volume keys move 2% each and make Windows show its own popup.
                Repeat(_steps.Add(step.Delta, 0.02), ActionKind.VolumeUp, ActionKind.VolumeDown);
                break;
            case SliderRole.Seek:
                var presses = _steps.Add(step.Delta, 0.06);
                for (var i = 0; i < Math.Abs(presses); i++) Actions.Press([presses > 0 ? 0x27 : 0x25]); // Right, Left
                break;
            case SliderRole.Scroll:
                if (_steps.Add(step.Delta, 0.02) is var notches and not 0)
                    Actions.Scroll(notches * 40, horizontal: step.Edge == Edge.Bottom);
                break;
        }
    }

    private static void Repeat(int count, ActionKind up, ActionKind down)
    {
        for (var i = 0; i < Math.Abs(count); i++) Actions.Press(Keys.ChordFor(count > 0 ? up : down)!);
    }

    private void ChangeBrightness(double delta, bool reread)
    {
        // Reading the level pumps window messages, so more input can arrive before it returns.
        if (_readingLevel) return;
        if (reread)
        {
            _readingLevel = true;
            try { _brightness = Brightness.Get(); }
            finally { _readingLevel = false; }
        }
        if (_brightness is not { } level) return;

        _brightness = level = Math.Clamp(level + delta, 0, 1);
        Brightness.Set(level);
    }

    private bool HasMediaRow => _store.Config.HasMediaRow(Layout);

    private PadHit Hit(double x, double y)
    {
        var config = _store.Config;
        return PadZones.HitTest(x, y, Role(config.Left) != SliderRole.Off, Role(config.Right) != SliderRole.Off,
            Role(config.Bottom) is not (SliderRole.Off or SliderRole.Media), HasMediaRow);
    }

    private void OnOverlayClick(double x, double y)
    {
        if (Hit(x, y) is { Area: PadArea.Button } hit) Press(hit.Button);
    }

    // One wheel notch over a slider. Scroll uses arrow keys here: an injected wheel
    // would land on the pad itself, which is under the pointer.
    private void OnOverlayWheel(double x, double y, int direction)
    {
        var config = _store.Config;
        var area = Hit(x, y).Area;
        var role = Role(area switch { PadArea.Left => config.Left, PadArea.Right => config.Right, PadArea.Bottom => config.Bottom, _ => SliderRole.Off });
        var up = direction > 0;

        switch (role)
        {
            case SliderRole.Brightness:
                ChangeBrightness(up ? 0.05 : -0.05, reread: true);
                break;
            case SliderRole.Volume:
                Repeat(direction, ActionKind.VolumeUp, ActionKind.VolumeDown);
                break;
            case SliderRole.Seek:
                Actions.Press([up ? 0x27 : 0x25]);
                break;
            case SliderRole.Scroll:
                Actions.Press([area == PadArea.Bottom ? (up ? 0x27 : 0x25) : (up ? 0x26 : 0x28)]);
                break;
        }
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => _hook?.Reset();

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Suspend or PowerModes.Resume) _hook?.Reset();
    }
}
