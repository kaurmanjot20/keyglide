namespace KeyGlide.Core;

/// <summary>Virtual-key chords, written as text such as "Ctrl+Shift+Esc".</summary>
public static class Keys
{
    public const int RightCtrl = 0xA3, LeftAlt = 0xA4;

    /// <summary>Any keyboard key except Esc.</summary>
    public static bool CanHold(int key) => key is >= 0x08 and <= 0xFE and not 0x1B;

    private const int Shift = 0x10, Ctrl = 0x11, Alt = 0x12, Win = 0x5B, Tab = 0x09;

    private static readonly Dictionary<string, int> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = Ctrl, ["Shift"] = Shift, ["Alt"] = Alt, ["Win"] = Win,
        ["Esc"] = 0x1B, ["Tab"] = Tab, ["Enter"] = 0x0D, ["Space"] = 0x20, ["Backspace"] = 0x08,
        ["Delete"] = 0x2E, ["Insert"] = 0x2D, ["Home"] = 0x24, ["End"] = 0x23,
        ["PageUp"] = 0x21, ["PageDown"] = 0x22,
        ["Left"] = 0x25, ["Up"] = 0x26, ["Right"] = 0x27, ["Down"] = 0x28,
        ["PrintScreen"] = 0x2C, ["Plus"] = 0xBB, ["Comma"] = 0xBC, ["Minus"] = 0xBD, ["Period"] = 0xBE,
        // Punctuation by its place on a US keyboard.
        ["Semicolon"] = 0xBA, ["Slash"] = 0xBF, ["Backtick"] = 0xC0, ["LeftBracket"] = 0xDB,
        ["Backslash"] = 0xDC, ["RightBracket"] = 0xDD, ["Quote"] = 0xDE,
    };

    /// <summary>The name that <see cref="Parse"/> understands for a key, or null.</summary>
    public static string? NameOf(int key) => key switch
    {
        >= '0' and <= '9' or >= 'A' and <= 'Z' => ((char)key).ToString(),
        >= 0x70 and <= 0x87 => $"F{key - 0x70 + 1}",
        _ => Named.FirstOrDefault(n => n.Value == key).Key,
    };

    /// <summary>Returns the keys in the order to press them, or null if the text is not understood.</summary>
    public static int[]? Parse(string text)
    {
        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var keys = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (Named.TryGetValue(part, out var key)) keys[i] = key;
            else if (part.Length == 1 && char.IsAsciiLetterOrDigit(part[0])) keys[i] = char.ToUpperInvariant(part[0]);
            else if (part.Length > 1 && part[0] is 'F' or 'f' && int.TryParse(part[1..], out var n) && n is >= 1 and <= 24)
                keys[i] = 0x70 + n - 1;
            else return null;
        }
        return keys;
    }

    /// <summary>The chord for a built-in action, or null if it is not done with keys.</summary>
    public static int[]? ChordFor(ActionKind action) => action switch
    {
        ActionKind.PreviousTrack => [0xB1],
        ActionKind.PlayPause => [0xB3],
        ActionKind.NextTrack => [0xB0],
        ActionKind.VolumeUp => [0xAF],
        ActionKind.VolumeDown => [0xAE],
        ActionKind.Mute => [0xAD],
        ActionKind.Screenshot => [Win, Shift, 'S'],
        ActionKind.TaskView => [Win, Tab],
        ActionKind.ShowDesktop => [Win, 'D'],
        ActionKind.Copy => [Ctrl, 'C'],
        ActionKind.Paste => [Ctrl, 'V'],
        ActionKind.Cut => [Ctrl, 'X'],
        ActionKind.Undo => [Ctrl, 'Z'],
        ActionKind.Redo => [Ctrl, 'Y'],
        ActionKind.SelectAll => [Ctrl, 'A'],
        ActionKind.NewTab => [Ctrl, 'T'],
        ActionKind.CloseTab => [Ctrl, 'W'],
        ActionKind.ReopenTab => [Ctrl, Shift, 'T'],
        ActionKind.NextTab => [Ctrl, Tab],
        ActionKind.PreviousTab => [Ctrl, Shift, Tab],
        _ => null,
    };
}
