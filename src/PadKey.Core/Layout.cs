using System.Text.Json;
using System.Text.Json.Serialization;

namespace PadKey.Core;

public enum ActionKind
{
    PreviousTrack, PlayPause, NextTrack, VolumeUp, VolumeDown, Mute,
    Lock, Sleep, Screenshot, TaskView, ShowDesktop,
    Copy, Paste, Cut, Undo, Redo, SelectAll,
    NewTab, CloseTab, ReopenTab, NextTab, PreviousTab,
    Open, Shortcut, TypeText,
}

public enum BottomSlider { Off, Seek, Scroll }

/// <summary>Argument is the app, file or link to open, the shortcut, or the text to type.</summary>
public sealed record PadButton(ActionKind Action, string Argument = "", string Label = "")
{
    [JsonIgnore]
    public string Caption =>
        Label.Length > 0 ? Label
        : Action == ActionKind.Shortcut && Argument.Length > 0 ? Argument
        : string.Concat(Action.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? $" {char.ToLower(c)}" : $"{c}"));
}

/// <summary>Apps lists the process names the buttons apply to.</summary>
public sealed record Layout(string Id, string Name, IReadOnlyList<string> Apps, IReadOnlyList<PadButton> Buttons)
{
    public const int ButtonCount = 3;
}

public sealed record Config(int Version, BottomSlider Bottom, IReadOnlyList<Layout> Layouts)
{
    private const int CurrentVersion = 1;
    private const string DefaultId = "default";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Config Default { get; } = new(CurrentVersion, BottomSlider.Off,
    [
        new(DefaultId, "Everything else", [],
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

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Throws <see cref="InvalidDataException"/> for anything it cannot read.</summary>
    public static Config Parse(string json)
    {
        Config? config;
        try { config = JsonSerializer.Deserialize<Config>(json, Json); }
        catch (JsonException e) { throw new InvalidDataException("The settings file is damaged.", e); }

        if (config is not { Version: CurrentVersion, Layouts: not null }
            || config.Layouts.Any(l => l is not { Id: not null, Name: not null, Apps: not null, Buttons: not null }))
            throw new InvalidDataException("The settings file is damaged or from a newer version.");

        var fallback = Default.LayoutFor(null);
        var layouts = config.Layouts.Select(l => l with
        {
            Buttons = [.. Enumerable.Range(0, Layout.ButtonCount).Select(i =>
                l.Buttons.ElementAtOrDefault(i) is { } b
                    ? b with { Argument = b.Argument ?? "", Label = b.Label ?? "" }
                    : fallback.Buttons[i])],
        }).ToList();
        if (layouts.All(l => l.Id != DefaultId)) layouts.Insert(0, fallback);

        return config with { Layouts = layouts };
    }
}
