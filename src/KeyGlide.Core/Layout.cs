using System.Text.Json;
using System.Text.Json.Serialization;

namespace KeyGlide.Core;

public enum ActionKind
{
    PreviousTrack, PlayPause, NextTrack, VolumeUp, VolumeDown, Mute,
    Lock, Sleep, Screenshot, TaskView, ShowDesktop,
    Copy, Paste, Cut, Undo, Redo, SelectAll,
    NewTab, CloseTab, ReopenTab, NextTab, PreviousTab,
    Open, Shortcut, TypeText,
}

public enum SliderRole { Off, Brightness, Volume, Seek, Scroll, Media }

public enum OverlayMode { Full, Minimal, Off }

/// <summary>Argument is the app, file or link to open, the shortcut, or the text to type.</summary>
public sealed record PadButton(ActionKind Action, string Argument = "", string Label = "")
{
    /// <summary>A hidden button is not shown and does nothing.</summary>
    public bool Hidden { get; init; }

    [JsonIgnore]
    public string Caption =>
        Label.Length > 0 ? Label
        : Action == ActionKind.Shortcut && Argument.Length > 0 ? Argument
        : NameOf(Action);

    public static string NameOf(ActionKind action) => action switch
    {
        ActionKind.PlayPause => "Play or pause",
        ActionKind.Open => "Open app or link",
        ActionKind.Shortcut => "Keyboard shortcut",
        _ => string.Concat(action.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? $" {char.ToLower(c)}" : $"{c}")),
    };
}

/// <summary>Apps lists the process names the buttons apply to.</summary>
public sealed record Layout(string Id, string Name, IReadOnlyList<string> Apps, IReadOnlyList<PadButton> Buttons)
{
    public const int ButtonCount = 3;

    /// <summary>When false the hold key stays a normal key while one of these apps is in front.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Added by the user, so it can be removed.</summary>
    [JsonIgnore]
    public bool IsCustom => Id.StartsWith("app:", StringComparison.Ordinal);
}

public sealed record Config(int Version, SliderRole Bottom, IReadOnlyList<Layout> Layouts)
{
    /// <summary>Buttons on the bottom edge that are the same in every app.</summary>
    public static IReadOnlyList<PadButton> MediaButtons { get; } =
        [new(ActionKind.PreviousTrack), new(ActionKind.PlayPause), new(ActionKind.NextTrack)];

    /// <summary>Drawings the user taught, each with its action.</summary>
    public IReadOnlyList<Shape> Shapes { get; init; } = [];

    /// <summary>The media row is left out where the app's own buttons already play and pause.</summary>
    public bool HasMediaRow(Layout layout) =>
        Bottom == SliderRole.Media && !layout.Buttons.Any(b => b is { Action: ActionKind.PlayPause, Hidden: false });

    /// <summary>The master switch.</summary>
    public bool Enabled { get; init; } = true;
    public SliderRole Left { get; init; } = SliderRole.Brightness;
    public SliderRole Right { get; init; } = SliderRole.Volume;
    public int HoldKey { get; init; } = Keys.RightCtrl;
    public OverlayMode Overlay { get; init; } = OverlayMode.Full;
    public bool PauseInFullScreen { get; init; } = true;
    /// <summary>Use the on-screen mouse pad even if there is a precision touchpad.</summary>
    public bool MouseMode { get; init; }
    public bool SetupDone { get; init; }

    private const int CurrentVersion = 3;
    private const string DefaultId = "default";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Config Default { get; } = new(CurrentVersion, SliderRole.Media,
    [
        new(DefaultId, "Music and other apps", [],
            [new(ActionKind.PreviousTrack), new(ActionKind.PlayPause), new(ActionKind.NextTrack)]),
        new("browser", "Web browsers", ["chrome", "msedge", "firefox", "brave", "opera"],
            [new(ActionKind.PreviousTab), new(ActionKind.NewTab), new(ActionKind.NextTab)]),
        new("vscode", "VS Code", ["code"],
            [new(ActionKind.Shortcut, "Ctrl+P", "Go to file"), new(ActionKind.Shortcut, "Ctrl+S", "Save"), new(ActionKind.Shortcut, "Ctrl+Shift+P", "Commands")]),
        new("office", "Word, Excel, PowerPoint", ["winword", "excel", "powerpnt"],
            [new(ActionKind.Undo), new(ActionKind.Shortcut, "Ctrl+S", "Save"), new(ActionKind.Redo)]),
        new("text", "Notepad and File Explorer", ["notepad", "notepad++", "explorer"],
            [new(ActionKind.Copy), new(ActionKind.Paste), new(ActionKind.Undo)]),
    ]);

    public Layout LayoutFor(string? app) =>
        Layouts.FirstOrDefault(l => l.Apps.Contains(app, StringComparer.OrdinalIgnoreCase))
        ?? Layouts.First(l => l.Id == DefaultId);

    /// <summary>Replaces the layout with the same ID, or adds it.</summary>
    public Config With(Layout layout) => this with
    {
        Layouts = Layouts.Any(l => l.Id == layout.Id)
            ? [.. Layouts.Select(l => l.Id == layout.Id ? layout : l)]
            : [.. Layouts, layout],
    };

    /// <summary>Gives an app without its own buttons a copy of the default ones.</summary>
    public Config AddApp(string app) => LayoutFor(app).Id != DefaultId
        ? this
        : With(new Layout("app:" + app.ToLowerInvariant(), app, [app], LayoutFor(null).Buttons));

    public Config Remove(string id)
    {
        var layouts = Layouts.Where(l => l.Id != id || !l.IsCustom).ToList();
        return this with { Layouts = layouts, Shapes = [.. Shapes.Where(s => s.Scope is null || layouts.Any(l => l.Id == s.Scope))] };
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Throws <see cref="InvalidDataException"/> for anything it cannot read.</summary>
    public static Config Parse(string json)
    {
        Config? config;
        try { config = JsonSerializer.Deserialize<Config>(json, Json); }
        catch (JsonException e) { throw new InvalidDataException("The settings file is damaged.", e); }

        if (config is not { Version: >= 1 and <= CurrentVersion, Layouts: not null }
            || config.Layouts.Any(l => l is not { Id: not null, Name: not null, Apps: not null, Buttons: not null }))
            throw new InvalidDataException("The settings file is damaged or from a newer version.");

        var fallback = Default.LayoutFor(null);
        var layouts = config.Layouts.Select(l => l with
        {
            Name = l.Id == DefaultId ? fallback.Name : l.Name, // not editable, so follow the app's wording
            Buttons = [.. Enumerable.Range(0, Layout.ButtonCount).Select(i =>
                l.Buttons.ElementAtOrDefault(i) is { } b
                    ? b with { Argument = b.Argument ?? "", Label = b.Label ?? "" }
                    : fallback.Buttons[i])],
        }).ToList();
        if (layouts.All(l => l.Id != DefaultId)) layouts.Insert(0, fallback);

        return config with
        {
            Version = CurrentVersion,
            // Skip damaged shapes rather than refuse the whole file.
            Shapes = [.. (config.Shapes ?? []).Where(s => s is { Id: not null, Action: not null, Samples.Count: > 0 }
                && s.Samples.All(sample => sample is { Count: > 1 }))],
            // Before version 3 "off" was only the default, so those files get the new media row.
            Bottom = config is { Version: < 3, Bottom: SliderRole.Off } ? SliderRole.Media : config.Bottom,
            Left = config.Left == SliderRole.Media ? SliderRole.Off : config.Left,
            Right = config.Right == SliderRole.Media ? SliderRole.Off : config.Right,
            Layouts = layouts,
            HoldKey = Keys.CanHold(config.HoldKey) ? config.HoldKey : Keys.RightCtrl,
        };
    }
}
