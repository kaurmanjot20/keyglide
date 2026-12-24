using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Shows the hold key and lets the user press a new one.</summary>
public sealed class KeyPicker : StackPanel
{
    private readonly Button _button = new() { Padding = new Thickness(12, 4, 12, 4) };
    private readonly Engine _engine;
    private readonly SettingsStore _store;
    private bool _picking;

    public KeyPicker(Engine engine, SettingsStore store)
    {
        (_engine, _store) = (engine, store);
        Orientation = Orientation.Horizontal;
        Children.Add(new TextBlock { Text = "Hold key: ", VerticalAlignment = VerticalAlignment.Center });
        Children.Add(_button);
        ShowKey();

        _button.Click += (_, _) =>
        {
            _picking = true;
            _engine.Capturing = true;
            _button.Content = "Press the key you want (Esc cancels)";
        };
        _button.PreviewKeyDown += (_, e) =>
        {
            if (!_picking) return;
            e.Handled = true;
            var key = KeyInterop.VirtualKeyFromKey(e.Key == Key.System ? e.SystemKey : e.Key);
            if (Keys.CanHold(key)) _store.Update(_store.Config with { HoldKey = key });
            Stop();
        };
        _button.LostKeyboardFocus += (_, _) => Stop();
        Unloaded += (_, _) => Stop();
    }

    private void Stop()
    {
        if (!_picking) return;
        _picking = false;
        _engine.Capturing = false;
        ShowKey();
    }

    private void ShowKey() => _button.Content = _store.Config.HoldKey switch
    {
        Keys.RightCtrl => "Right Ctrl",
        0x5B => "Left Windows",
        0x5C => "Right Windows",
        var key => KeyInterop.KeyFromVirtualKey(key).ToString(),
    } + "  (change)";
}

public static class Ui
{
    public static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 10, 0, 0) };
        box.Click += (_, _) => changed(box.IsChecked == true);
        return box;
    }

    public static StackPanel Choice<T>(string text, T value, Action<T> changed) where T : struct, Enum
    {
        var box = new ComboBox { Width = 160, ItemsSource = Enum.GetValues<T>(), SelectedItem = value };
        box.SelectionChanged += (_, _) => changed((T)box.SelectedItem);
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 10, 0, 0),
            Children = { new TextBlock { Text = text, Width = 110, VerticalAlignment = VerticalAlignment.Center }, box },
        };
    }

    public static CheckBox StartWithWindows() => Check("Start PadKey with Windows", Autostart.Enabled, on => Autostart.Enabled = on);
}
