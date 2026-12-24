using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KeyGlide.Core;
using KeyGlide.Windows;

namespace KeyGlide.App;

/// <summary>A choice of action and, for those that need it, a box for the link or text,
/// a button to select an app or a button to record a shortcut.</summary>
public sealed class ActionPicker
{
    private readonly TextBox _text = new() { Padding = new Thickness(10, 5, 36, 6) }; // room for the cross
    private readonly Grid _box = new();
    // A cross inside the box, to empty it in one click.
    private readonly Button _cross = new()
    {
        Content = "✕", ToolTip = "Clear", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 4, 0), Padding = new Thickness(7, 1, 7, 1), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
    };
    private readonly Button _app = new() { Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _clear = new() { Content = "Remove app", Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _record = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private bool _recording;
    private PadButton _value;
    private bool _showing;

    public ComboBox Choice { get; }
    /// <summary>Goes under the choice. Hidden for actions that need nothing more.</summary>
    public DockPanel Argument { get; } = new() { Margin = new Thickness(0, 8, 0, 0) };

    public ActionPicker(Engine engine, PadButton initial, Action<PadButton> changed)
    {
        _value = initial;
        Choice = new ComboBox
        {
            Width = 180,
            ItemsSource = Enum.GetValues<ActionKind>().ToDictionary(k => k, PadButton.NameOf),
            SelectedValuePath = "Key", DisplayMemberPath = "Value", SelectedValue = initial.Action,
        };
        DockPanel.SetDock(_app, Dock.Left);
        Argument.Children.Add(_app);
        DockPanel.SetDock(_clear, Dock.Left);
        Argument.Children.Add(_clear);
        DockPanel.SetDock(_record, Dock.Left);
        Argument.Children.Add(_record);
        _box.Children.Add(Theme.Hinted(_text));
        _box.Children.Add(_cross);
        Argument.Children.Add(_box);
        System.Windows.Automation.AutomationProperties.SetName(_cross, "Clear");
        _cross.Click += (_, _) =>
        {
            _text.Clear(); // saved by TextChanged
            _text.Focus();
        };
        Show();

        void Stop()
        {
            if (!_recording) return;
            _recording = false;
            engine.StopRecording();
            Show();
        }
        _record.Click += (_, _) =>
        {
            if (_recording)
            {
                Stop();
                return;
            }
            _recording = engine.RecordShortcut(text =>
            {
                if (!_recording) return;
                _recording = false;
                if (text.Length > 0)
                {
                    _value = _value with { Argument = text, Label = "" };
                    changed(_value);
                }
                Show();
            });
            _record.Content = _recording ? "Press the keys now (Esc cancels)" : "Recording is not available";
            _record.Focus();
        };
        // The recorder takes every key, so it must never stay on once the user looks elsewhere.
        _record.LostKeyboardFocus += (_, _) => Stop();
        _record.Unloaded += (_, _) => Stop();

        Choice.SelectionChanged += (_, _) =>
        {
            Stop();
            _value = new PadButton((ActionKind)Choice.SelectedValue) { Hidden = _value.Hidden };
            changed(_value);
            Show();
        };
        // A typed argument replaces a selected app or built-in label, which would no longer describe it.
        _text.TextChanged += (_, _) =>
        {
            if (_showing) return;
            _value = _value with { Argument = _text.Text, Label = "" };
            changed(_value);
            ShowApp();
        };
        _clear.Click += (_, _) =>
        {
            _value = _value with { Argument = "", Label = "" };
            changed(_value);
            Show();
        };
        _app.Click += (_, _) =>
        {
            if (AppPicker.Select(Window.GetWindow(_app)) is not { } app) return;
            _value = _value with { Argument = app.Argument, Label = app.Name };
            changed(_value);
            Show();
        };
    }

    private bool IsApp => _value.Argument.StartsWith(InstalledApps.Prefix, StringComparison.OrdinalIgnoreCase);

    // An app or a link, never both: choosing one locks the other until it is removed.
    private void ShowApp()
    {
        var open = _value.Action == ActionKind.Open;
        _app.Content = IsApp ? $"App: {_value.Label}" : "Select app";
        _clear.Visibility = open && IsApp ? Visibility.Visible : Visibility.Collapsed;
        Enable(_app, !open || IsApp || _value.Argument.Length == 0);
        Enable(_text, !open || !IsApp);
        _cross.Visibility = _text.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void Enable(Control control, bool on)
    {
        control.IsEnabled = on;
        control.Opacity = on ? 1 : 0.4;
    }

    private void Show()
    {
        var kind = _value.Action;
        _showing = true;
        _text.Text = IsApp ? "" : _value.Argument;
        _showing = false;
        _text.Tag = kind switch
        {
            ActionKind.Open => "Paste or type a link",
            _ => "Type the text to insert",
        };
        _app.Visibility = kind == ActionKind.Open ? Visibility.Visible : Visibility.Collapsed;
        ShowApp();
        var shortcut = kind == ActionKind.Shortcut;
        _record.Visibility = shortcut ? Visibility.Visible : Visibility.Collapsed;
        _record.Content = _value.Argument.Length > 0 ? $"{_value.Argument}  (click to change)" : "Record shortcut";
        _box.Visibility = shortcut ? Visibility.Collapsed : Visibility.Visible;
        Argument.Visibility = kind is ActionKind.Open or ActionKind.Shortcut or ActionKind.TypeText ? Visibility.Visible : Visibility.Collapsed;
    }
}
