using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KeyGlide.Core;
using KeyGlide.Windows;

namespace KeyGlide.App;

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
            if (_picking) Stop(); // clicking again cancels
            else Start();
        };
        // Moving focus elsewhere, including a click on empty space, cancels too.
        _button.LostKeyboardFocus += (_, _) => Stop();
        Unloaded += (_, _) => Stop();
    }

    private void Start()
    {
        if (Window.GetWindow(this) is not { } window) return;
        _picking = true;
        _engine.Capturing = true;
        _button.Content = "Press a key (Esc cancels)";
        _button.Focus();
        // Listen on the window, so that the key arrives wherever focus is.
        window.PreviewKeyDown += Pick;
    }

    private void Pick(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = KeyInterop.VirtualKeyFromKey(e.Key == Key.System ? e.SystemKey : e.Key);
        if (Keys.CanHold(key)) _store.Update(_store.Config with { HoldKey = key }); // Esc is not holdable
        Stop();
    }

    private void Stop()
    {
        if (!_picking) return;
        _picking = false;
        if (Window.GetWindow(this) is { } window) window.PreviewKeyDown -= Pick;
        _engine.Capturing = false;
        ShowKey();
    }

    private void ShowKey() => _button.Content = _store.Config.HoldKey switch
    {
        Keys.RightCtrl => "Right Ctrl",
        Keys.LeftAlt => "Left Alt",
        0xA5 => "Right Alt",
        0x5B => "Left Windows",
        0x5C => "Right Windows",
        var key => KeyGlide.Windows.KeyNames.CharOf(key) is { } c ? $"{c}  key" : KeyInterop.KeyFromVirtualKey(key).ToString(),
    };
}

public static class Ui
{
    public static ComboBox Choice<T>(T value, Action<T> changed, params T[] without) where T : struct, Enum
    {
        var box = new ComboBox { Width = 150, ItemsSource = Enum.GetValues<T>().Except(without).ToArray(), SelectedItem = value };
        box.SelectionChanged += (_, _) => changed((T)box.SelectedItem);
        return box;
    }

    public static CheckBox StartWithWindows() => Theme.Switch("Start with Windows (startup app)", Autostart.Enabled, on => Autostart.Enabled = on);
}
