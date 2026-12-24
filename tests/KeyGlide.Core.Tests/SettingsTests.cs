using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_match_the_plan()
    {
        var config = Config.Default;

        Assert.Equal((SliderRole.Brightness, SliderRole.Volume, SliderRole.Media), (config.Left, config.Right, config.Bottom));
        Assert.Equal((0xA3, OverlayMode.Full, true, false, false),
            (config.HoldKey, config.Overlay, config.PauseInFullScreen, config.MouseMode, config.SetupDone));
    }

    [Fact]
    public void Settings_survive_a_save_and_load()
    {
        var config = Config.Default with
        {
            Left = SliderRole.Off, Right = SliderRole.Scroll, HoldKey = 0x5B, Overlay = OverlayMode.Minimal,
            PauseInFullScreen = false, MouseMode = true, SetupDone = true,
        };

        var loaded = Config.Parse(config.ToJson());

        Assert.Equal(config with { Layouts = loaded.Layouts, Shapes = loaded.Shapes }, loaded);
    }

    [Fact]
    public void Reads_a_version_1_file_and_upgrades_it()
    {
        const string v1 = """
            {"Version":1,"Bottom":"Scroll","Layouts":[{"Id":"default","Name":"Mine","Apps":[],"Buttons":[{"Action":"Cut"},{"Action":"Copy"},{"Action":"Paste"}]}]}
            """;

        var config = Config.Parse(v1);

        Assert.Equal(3, config.Version);
        Assert.Equal(SliderRole.Scroll, config.Bottom);
        Assert.Equal(SliderRole.Volume, config.Right);
        Assert.Equal(ActionKind.Cut, config.LayoutFor(null).Buttons[0].Action);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0x01)]
    [InlineData(0x1B)]
    [InlineData(999)]
    public void An_unusable_hold_key_falls_back_to_right_ctrl(int key)
    {
        var json = (Config.Default with { HoldKey = key }).ToJson();

        Assert.Equal(0xA3, Config.Parse(json).HoldKey);
    }
}
