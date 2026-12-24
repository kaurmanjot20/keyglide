using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class StepCounterTests
{
    [Fact]
    public void Carries_the_remainder_between_frames()
    {
        var steps = new StepCounter();

        Assert.Equal(0, steps.Add(0.03, 0.05));
        Assert.Equal(1, steps.Add(0.03, 0.05));
        Assert.Equal(-2, steps.Add(-0.12, 0.05));

        steps.Reset();
        Assert.Equal(0, steps.Add(0.04, 0.05));
    }
}
