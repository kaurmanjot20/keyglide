using System.Windows;
using System.Windows.Controls;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>A choice of action and, for those that need it, a box for the link, shortcut or text,
/// and a button to select an app.</summary>
public sealed class ActionPicker
{
    private readonly TextBox _text = new();
    private readonly Button _app = new() { Margin = new Thickness(0, 0, 8, 0) };
    private PadButton _value;
    private bool _showing;

    public ComboBox Choice { get; }
    /// <summary>Goes under the choice. Hidden for actions that need nothing more.</summary>
    public DockPanel Argument { get; } = new() { Margin = new Thickness(0, 8, 0, 0) };

    public ActionPicker(PadButton initial, Action<PadButton> changed)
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
        Argument.Children.Add(_text);
        Show();

        Choice.SelectionChanged += (_, _) =>
        {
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
            ActionKind.Shortcut => "Type a shortcut, for example Ctrl+Shift+Esc",
            _ => "Type the text to insert",
        };
        _app.Visibility = kind == ActionKind.Open ? Visibility.Visible : Visibility.Collapsed;
        ShowApp();
        Argument.Visibility = kind is ActionKind.Open or ActionKind.Shortcut or ActionKind.TypeText ? Visibility.Visible : Visibility.Collapsed;
    }
}
