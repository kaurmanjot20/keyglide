using KeyGlide.Core;
using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

/// <summary>Replays a recording from an ELAN precision touchpad: the four corners,
/// then two fingers, then a tap.</summary>
public class RecordedReportTests
{
    private static List<IReadOnlyList<Contact>> Frames()
    {
        using var file = File.OpenText(Path.Combine(AppContext.BaseDirectory, "Samples", "elan-two-fingers.txt"));
        var (preparsed, reports) = Recording.Read(file);
        var device = TouchpadDevice.Create(preparsed)!;
        return reports.Select(r => device.Add(r.Bytes)).OfType<IReadOnlyList<Contact>>().ToList();
    }

    [Fact]
    public void Assembles_one_and_two_finger_frames()
    {
        var counts = Frames().GroupBy(f => f.Count).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(new Dictionary<int, int> { [0] = 7, [1] = 295, [2] = 295 }, counts);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void Reaches_every_corner(double x, double y)
    {
        Assert.Contains(Frames().SelectMany(f => f), c => Math.Abs(c.X - x) < 0.12 && Math.Abs(c.Y - y) < 0.12);
    }
}
