using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PadKey.Core;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Shows the hold key and lets the user press a new one.</summary>
public sealed class KeyPicker : StackPanel
{
    private readonly Button _button = new() { MinWidth = 150 };
    private readonly Engine _engine;
    private readonly SettingsStore _store;
    private bool _picking;

    public KeyPicker(Engine engine, SettingsStore store)
    {
        (_engine, _store) = (engine, store);
        Orientation = Orientation.Horizontal;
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
        var key => PadKey.Windows.Keyboard.CharOf(key) is { } c ? $"{c}  key" : KeyInterop.KeyFromVirtualKey(key).ToString(),
    };
}

public static class Ui
{
    public static ComboBox Choice<T>(T value, Action<T> changed) where T : struct, Enum
    {
        var box = new ComboBox { Width = 150, ItemsSource = Enum.GetValues<T>(), SelectedItem = value };
        box.SelectionChanged += (_, _) => changed((T)box.SelectedItem);
        return box;
    }

    public static CheckBox StartWithWindows() => Theme.Switch("Start with Windows", Autostart.Enabled, on => Autostart.Enabled = on);
}
