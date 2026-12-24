using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class ToggleTests
{
    [Fact]
    public void Everything_is_on_by_default()
    {
        Assert.True(Config.Default.Enabled);
        Assert.All(Config.Default.Layouts, l => Assert.True(l.Enabled && l.Buttons.All(b => !b.Hidden)));
    }

    [Fact]
    public void Switches_survive_a_save_and_load()
    {
        var app = Config.Default.LayoutFor("chrome");
        var config = Config.Default.With(app with { Enabled = false, Buttons = [app.Buttons[0] with { Hidden = true }, app.Buttons[1], app.Buttons[2]] })
            with { Enabled = false };

        var loaded = Config.Parse(config.ToJson());

        Assert.False(loaded.Enabled);
        Assert.False(loaded.LayoutFor("chrome").Enabled);
        Assert.Equal([true, false, false], loaded.LayoutFor("chrome").Buttons.Select(b => b.Hidden));
    }

    [Fact]
    public void Older_files_without_switches_read_as_on()
    {
        const string v2 = """
            {"Version":2,"Bottom":"Off","Layouts":[{"Id":"default","Name":"Mine","Apps":[],"Buttons":[{"Action":"Cut"}]}]}
            """;

        var config = Config.Parse(v2);

        Assert.True(config.Enabled && config.LayoutFor(null).Enabled);
    }

    [Fact]
    public void A_saved_file_gets_the_current_name_for_the_catch_all_group()
    {
        var old = Config.Default.With(Config.Default.LayoutFor(null) with { Name = "Everything else" });

        Assert.Equal("Music and other apps", Config.Parse(old.ToJson()).LayoutFor(null).Name);
    }

    [Fact]
    public void Only_apps_the_user_added_can_be_removed()
    {
        var config = Config.Default.AddApp("Photoshop");

        Assert.Equal("default", config.Remove(config.LayoutFor("photoshop").Id).LayoutFor("photoshop").Id);
        Assert.Equal("browser", config.Remove("browser").LayoutFor("chrome").Id);
    }
}
