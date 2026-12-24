using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class ConfigTests
{
    [Theory]
    [InlineData("chrome", "browser")]
    [InlineData("MSEDGE", "browser")]
    [InlineData("Code", "vscode")]
    [InlineData("WINWORD", "office")]
    [InlineData("notepad", "text")]
    [InlineData("something-else", "default")]
    [InlineData(null, "default")]
    public void Picks_the_layout_for_the_app_in_front(string? app, string id) =>
        Assert.Equal(id, Config.Default.LayoutFor(app).Id);

    [Fact]
    public void Every_layout_has_three_buttons() =>
        Assert.All(Config.Default.Layouts, l => Assert.Equal(Layout.ButtonCount, l.Buttons.Count));

    [Fact]
    public void Survives_a_save_and_load()
    {
        var edited = Config.Default.LayoutFor("chrome") with
        {
            Buttons = [new(ActionKind.Shortcut, "Ctrl+L", "Address bar"), new(ActionKind.Copy), new(ActionKind.TypeText, "héllo")],
        };
        var config = Config.Default.With(edited) with { Bottom = SliderRole.Seek };

        var loaded = Config.Parse(config.ToJson());

        Assert.Equal(SliderRole.Seek, loaded.Bottom);
        Assert.Equal(edited.Buttons, loaded.LayoutFor("chrome").Buttons);
        Assert.Equal(config.Layouts.Count, loaded.Layouts.Count);
    }

    [Fact]
    public void A_new_app_gets_its_own_copy_of_the_default_buttons()
    {
        var config = Config.Default.AddApp("Photoshop");

        var layout = config.LayoutFor("photoshop");
        Assert.Equal("Photoshop", layout.Name);
        Assert.Equal(config.LayoutFor(null).Buttons, layout.Buttons);
        Assert.Same(config, config.AddApp("photoshop"));
    }

    [Fact]
    public void Trims_or_fills_to_three_buttons_and_restores_a_missing_default()
    {
        const string json = """
            {"Version":1,"Bottom":"Off","Layouts":[{"Id":"a","Name":"A","Apps":["a"],"Buttons":[{"Action":"Cut"}]}]}
            """;

        var config = Config.Parse(json);

        Assert.Equal([ActionKind.Cut, ActionKind.PlayPause, ActionKind.NextTrack], config.LayoutFor("a").Buttons.Select(b => b.Action));
        Assert.Equal("default", config.LayoutFor(null).Id);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"Version":99,"Layouts":[]}""")]
    [InlineData("""{"Version":1}""")]
    [InlineData("""{"Version":1,"Layouts":[{"Id":"a","Name":"A","Apps":[],"Buttons":[{"Action":"Explode"}]}]}""")]
    public void Rejects_files_it_cannot_read(string json) => Assert.Throws<InvalidDataException>(() => Config.Parse(json));

    [Theory]
    [InlineData(ActionKind.PreviousTab, "", "", "Previous tab")]
    [InlineData(ActionKind.Shortcut, "Ctrl+S", "", "Ctrl+S")]
    [InlineData(ActionKind.Shortcut, "Ctrl+S", "Save", "Save")]
    public void Captions_are_readable(ActionKind action, string argument, string label, string caption) =>
        Assert.Equal(caption, new PadButton(action, argument, label).Caption);
}
