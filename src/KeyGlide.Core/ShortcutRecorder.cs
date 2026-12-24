namespace KeyGlide.Core;

/// <summary>Turns key presses into shortcut text such as "Ctrl+Shift+Esc". The result comes once every
/// key is up again, so that no stray release reaches Windows. It is empty if Esc cancelled.</summary>
public sealed class ShortcutRecorder
{
    private readonly HashSet<int> _down = [];
    private readonly List<string> _modifiers = [];
    private string? _result;

    public (bool Swallow, string? Result) Key(int key, bool down)
    {
        var modifier = key switch
        {
            0x10 or 0xA0 or 0xA1 => "Shift",
            0x11 or 0xA2 or 0xA3 => "Ctrl",
            0x12 or 0xA4 or 0xA5 => "Alt",
            0x5B or 0x5C => "Win",
            _ => null,
        };

        if (down)
        {
            _down.Add(key);
            if (modifier is not null)
            {
                if (!_modifiers.Contains(modifier)) _modifiers.Add(modifier);
            }
            else if (key == 0x1B && _modifiers.Count == 0) _result ??= "";
            else if (Keys.NameOf(key) is { } name) _result ??= string.Join('+', [.. _modifiers, name]);
            return (true, null);
        }

        if (!_down.Remove(key)) return (false, null);
        // Modifiers on their own, such as the Windows key.
        if (modifier is not null) _result ??= string.Join('+', _modifiers);
        if (_down.Count > 0) return (true, null);

        var result = _result;
        _result = null;
        _modifiers.Clear();
        return (true, result);
    }
}
