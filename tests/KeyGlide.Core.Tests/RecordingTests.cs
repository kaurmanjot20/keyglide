using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class RecordingTests
{
    [Fact]
    public void Round_trips_descriptor_and_reports()
    {
        var text = new StringWriter();
        Recording.WriteHeader(text, [1, 2, 3]);
        Recording.WriteReport(text, 5, [0xAA, 0x00]);
        Recording.WriteReport(text, 13, [0xBB]);

        var (preparsed, reports) = Recording.Read(new StringReader(text.ToString()));

        Assert.Equal([1, 2, 3], preparsed);
        Assert.Equal([5L, 13L], reports.Select(r => r.Milliseconds));
        Assert.Equal([0xAA, 0x00], reports[0].Bytes);
        Assert.Equal([0xBB], reports[1].Bytes);
    }

    [Fact]
    public void Rejects_an_unknown_version()
    {
        Assert.Throws<InvalidDataException>(() => Recording.Read(new StringReader("keyglide-recording 99 AQID")));
    }
}
