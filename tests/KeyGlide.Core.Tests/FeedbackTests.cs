using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class FeedbackTests
{
    [Fact]
    public void The_media_row_is_left_out_where_the_top_row_already_plays_and_pauses()
    {
        Assert.False(Config.Default.HasMediaRow(Config.Default.LayoutFor(null)));
        Assert.True(Config.Default.HasMediaRow(Config.Default.LayoutFor("chrome")));
    }

    [Fact]
    public void The_media_row_returns_if_play_or_pause_is_switched_off_on_top()
    {
        var layout = Config.Default.LayoutFor(null);
        var hidden = layout with { Buttons = [.. layout.Buttons.Select(b => b with { Hidden = true })] };

        Assert.True(Config.Default.HasMediaRow(hidden));
        Assert.False((Config.Default with { Bottom = SliderRole.Off }).HasMediaRow(hidden));
    }

    [Theory]
    [InlineData(PadArea.None, true)]
    [InlineData(PadArea.Button, true)] // a button needs a tap, so a moving finger there is drawing
    [InlineData(PadArea.Left, false)]
    [InlineData(PadArea.Right, false)]
    [InlineData(PadArea.Bottom, false)]
    public void A_drawing_may_start_anywhere_but_on_a_slider(PadArea area, bool expected) =>
        Assert.Equal(expected, PadZones.CanDrawFrom(area));

    [Fact]
    public void A_looser_repeat_of_a_shape_still_counts()
    {
        // A V whose second arm stops a little short, about as far off as real repeat drawings are.
        PadPoint[] taught = [.. Enumerable.Range(0, 21).Select(i => new PadPoint(i / 20.0, i <= 10 ? i / 10.0 : (20 - i) / 10.0))];
        PadPoint[] loose = [.. taught.Take(18)];

        Assert.NotNull(ShapeRecognizer.Match(loose, [new Shape("v", null, new PadButton(ActionKind.Copy), [taught])], null));
    }
}
