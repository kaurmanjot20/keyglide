using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class MediaRowTests
{
    [Fact]
    public void The_bottom_edge_holds_media_buttons_by_default() =>
        Assert.Equal(SliderRole.Media, Config.Default.Bottom);

    [Theory]
    [InlineData(2, SliderRole.Off, SliderRole.Media)]   // never chosen in older versions
    [InlineData(2, SliderRole.Seek, SliderRole.Seek)]   // chosen, so kept
    [InlineData(3, SliderRole.Off, SliderRole.Off)]     // switched off since
    public void Older_files_get_the_media_row_unless_the_bottom_edge_was_used(int version, SliderRole saved, SliderRole expected)
    {
        var json = (Config.Default with { Version = version, Bottom = saved }).ToJson();

        Assert.Equal(expected, Config.Parse(json).Bottom);
    }

    [Fact]
    public void Side_edges_cannot_hold_media_buttons()
    {
        var json = (Config.Default with { Left = SliderRole.Media, Right = SliderRole.Media }).ToJson();

        var config = Config.Parse(json);

        Assert.Equal((SliderRole.Off, SliderRole.Off), (config.Left, config.Right));
    }

    [Theory]
    [InlineData(0.1, 3)]
    [InlineData(0.5, 4)]
    [InlineData(0.9, 5)]
    public void A_tap_on_the_bottom_row_presses_a_media_button(double x, int button)
    {
        var row = new ButtonRow();
        row.Update([new Contact(0, x, 0.95)], padOpen: true, buttons: 3, now: 0, bottomRow: true);

        Assert.Equal(button, row.Update([], true, 3, 100, bottomRow: true));
    }

    [Fact]
    public void Without_the_row_a_bottom_tap_presses_nothing()
    {
        var row = new ButtonRow();
        row.Update([new Contact(0, 0.5, 0.95)], true, 3, 0);

        Assert.Null(row.Update([], true, 3, 100));
    }

    [Fact]
    public void The_pointer_finds_media_buttons_too() =>
        Assert.Equal(new PadHit(PadArea.Button, 4), PadZones.HitTest(0.5, 0.95, true, true, bottom: false, mediaRow: true));
}
