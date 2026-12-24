using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class LevelTests
{
    // Writes the current level back, so running the test changes nothing visible.
    [Fact]
    public async Task Brightness_still_reads_after_a_write()
    {
        if (Brightness.Get() is not { } level) return; // external monitor

        Brightness.Set(level);
        await Task.Delay(1000);

        Assert.Equal(level, Brightness.Get());
        Assert.Equal(level, Brightness.Get());
    }
}
