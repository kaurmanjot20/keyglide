using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class PadZonesTests
{
    [Theory]
    [InlineData(0.1, 0.1, PadArea.Button, 0)]
    [InlineData(0.5, 0.2, PadArea.Button, 1)]
    [InlineData(1.0, 0.0, PadArea.Button, 2)]
    [InlineData(0.1, 0.5, PadArea.Left, 0)]
    [InlineData(0.9, 0.9, PadArea.Right, 0)]
    [InlineData(0.5, 0.9, PadArea.Bottom, 0)]
    [InlineData(0.5, 0.5, PadArea.None, 0)]
    public void Finds_what_is_under_the_pointer(double x, double y, PadArea area, int button) =>
        Assert.Equal(new PadHit(area, button), PadZones.HitTest(x, y, left: true, right: true, bottom: true));

    [Fact]
    public void Disabled_sliders_are_not_there() =>
        Assert.Equal(PadArea.None, PadZones.HitTest(0.1, 0.9, left: false, right: true, bottom: false).Area);
}
