using System.Windows;
using System.Windows.Controls;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>A choice of action and, for those that need it, a box for the link or text,
/// a button to select an app or a button to record a shortcut.</summary>
public sealed class ActionPicker
{
    private readonly TextBox _text = new();
    private readonly Button _app = new() { Margin = new Thickness(0, 0, 8, 0) };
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
        DockPanel.SetDock(_record, Dock.Left);
        Argument.Children.Add(_record);
        Argument.Children.Add(_text);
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
        _app.Click += (_, _) =>
        {
            if (AppPicker.Select(Window.GetWindow(_app)) is not { } app) return;
            _value = _value with { Argument = app.Argument, Label = app.Name };
            changed(_value);
            Show();
        };
    }

    private bool IsApp => _value.Argument.StartsWith(InstalledApps.Prefix, StringComparison.OrdinalIgnoreCase);

    private void ShowApp() => _app.Content = IsApp ? $"App: {_value.Label}" : "Select app";

    private void Show()
    {
        var kind = _value.Action;
        _showing = true;
        _text.Text = IsApp ? "" : _value.Argument;
        _showing = false;
        _text.Tag = kind switch
        {
            ActionKind.Open => "Or paste or type a link, for example https://youtube.com",
            _ => "Type the text to insert",
        };
        _app.Visibility = kind == ActionKind.Open ? Visibility.Visible : Visibility.Collapsed;
        ShowApp();
        var shortcut = kind == ActionKind.Shortcut;
        _record.Visibility = shortcut ? Visibility.Visible : Visibility.Collapsed;
        _record.Content = _value.Argument.Length > 0 ? $"{_value.Argument}  (click to change)" : "Record shortcut";
        _text.Visibility = shortcut ? Visibility.Collapsed : Visibility.Visible;
        Argument.Visibility = kind is ActionKind.Open or ActionKind.Shortcut or ActionKind.TypeText ? Visibility.Visible : Visibility.Collapsed;
    }
}
