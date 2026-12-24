using System.ComponentModel;
using System.Diagnostics;
using KeyGlide.Core;

namespace KeyGlide.Windows;

/// <summary>Carries out button and slider actions. All input is tagged so our own hooks ignore it.
/// Arguments may contain private text and are never logged.</summary>
public static class Actions
{
    /// <summary>Returns null on success, otherwise a message to show.</summary>
    public static string? Run(PadButton button)
    {
        if (Keys.ChordFor(button.Action) is { } chord) return Press(chord);

        switch (button.Action)
        {
            case ActionKind.Lock:
                return Native.LockWorkStation() ? null : "Windows refused to lock.";
            case ActionKind.Sleep:
                return Native.SetSuspendState(false, false, false) ? null : "Windows refused to sleep.";
            case ActionKind.Shortcut:
                return Keys.Parse(button.Argument) is { } keys ? Press(keys) : "Shortcut not understood. Example: Ctrl+Shift+Esc";
            case ActionKind.TypeText:
                return Type(button.Argument);
            case ActionKind.Open:
                if (string.IsNullOrWhiteSpace(button.Argument)) return "Nothing to open: enter an app, file or link.";
                return Open(button.Argument.Trim().Trim('"'));
            default:
                return "Unknown action.";
        }
    }

    private static string? Open(string target)
    {
        try
        {
            if (InstalledApps.Command(target) is { } app) Start(app.File, app.Arguments);
            else Start(target);
            return null;
        }
        catch (Win32Exception e)
        {
            // Many apps, Spotify among them, can only be found by their Start menu name.
            var link = FindInStartMenu(target,
            [
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            ]);
            if (link is null) return $"Could not open: {e.Message}";
            try
            {
                Start(link);
                return null;
            }
            catch (Win32Exception second) { return $"Could not open: {second.Message}"; }
        }

        static void Start(string file, string arguments = "") =>
            Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true })?.Dispose();
    }

    // ponytail: shortcuts only. Store apps have none; list shell:AppsFolder if one is ever needed.
    public static string? FindInStartMenu(string name, IEnumerable<string> roots) => roots
        .Where(Directory.Exists)
        .SelectMany(root => Directory.EnumerateFiles(root, "*.lnk",
            new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        .FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase));

    public static void Scroll(int amount, bool horizontal) => Send(
    [
        new Native.Input
        {
            Type = Native.InputMouse,
            MouseData = amount,
            MouseFlags = horizontal ? Native.MouseeventfHWheel : Native.MouseeventfWheel,
            MouseExtraInfo = Native.Tag,
        },
    ]);

    /// <summary>Presses the keys in order, then releases them in reverse.</summary>
    public static string? Press(int[] keys) => Send(
    [
        .. keys.Select(k => Key(k, up: false)),
        .. keys.Reverse<int>().Select(k => Key(k, up: true)),
    ]);

    private static string? Type(string text)
    {
        if (text.Length == 0) return "Nothing to type.";
        var inputs = new List<Native.Input>();
        foreach (var c in text.ReplaceLineEndings("\n"))
        {
            if (c == '\n')
            {
                inputs.Add(Key(0x0D, up: false));
                inputs.Add(Key(0x0D, up: true));
                continue;
            }
            foreach (var up in new[] { false, true })
                inputs.Add(new Native.Input
                {
                    Type = Native.InputKeyboard,
                    ScanCode = c,
                    KeyFlags = Native.KeyeventfUnicode | (up ? Native.KeyeventfKeyUp : 0),
                    KeyExtraInfo = Native.Tag,
                });
        }
        return Send([.. inputs]);
    }

    private static Native.Input Key(int key, bool up)
    {
        // Navigation, Windows and media keys are "extended"; without the flag Shift+arrows misbehave.
        var extended = key is >= 0x21 and <= 0x28 or 0x2C or 0x2D or 0x2E or 0x5B or >= 0xAD and <= 0xB3;
        return new Native.Input
        {
            Type = Native.InputKeyboard,
            VirtualKey = (ushort)key,
            ScanCode = (ushort)Native.MapVirtualKey((uint)key, 0),
            KeyFlags = (extended ? Native.LlkhfExtended : 0) | (up ? Native.KeyeventfKeyUp : 0),
            KeyExtraInfo = Native.Tag,
        };
    }

    private static string? Send(Native.Input[] inputs) =>
        Native.SendInput((uint)inputs.Length, inputs, System.Runtime.InteropServices.Marshal.SizeOf<Native.Input>()) == inputs.Length
            ? null
            : "Windows blocked the input.";
}
