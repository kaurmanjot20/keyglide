using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class FrameAssemblerTests
{
    private static FrameAssembler Assembler() => new(new AxisRange(0, 1000), new AxisRange(100, 600));

    private static RawContact Touch(int id, int x = 500, int y = 350, bool tip = true, bool confidence = true) =>
        new(id, x, y, tip, confidence);

    [Fact]
    public void Normalises_using_device_ranges()
    {
        var frame = Assembler().Add(new RawReport(1, [Touch(3, x: 250, y: 600)]));

        Assert.Equal([new Contact(3, 0.25, 1.0)], frame!);
    }

    [Fact]
    public void Clamps_positions_outside_the_reported_range()
    {
        var frame = Assembler().Add(new RawReport(1, [Touch(0, x: 1200, y: 0)]));

        Assert.Equal([new Contact(0, 1.0, 0.0)], frame!);
    }

    [Fact]
    public void Assembles_a_frame_split_across_reports()
    {
        var assembler = Assembler();

        Assert.Null(assembler.Add(new RawReport(3, [Touch(0)])));
        Assert.Null(assembler.Add(new RawReport(0, [Touch(1)])));
        var frame = assembler.Add(new RawReport(0, [Touch(2)]));

        Assert.Equal([0, 1, 2], frame!.Select(c => c.Id));
    }

    [Fact]
    public void Ignores_unused_slots_beyond_the_contact_count()
    {
        var frame = Assembler().Add(new RawReport(1, [Touch(4), Touch(0, 0, 0)]));

        Assert.Equal([4], frame!.Select(c => c.Id));
    }

    [Fact]
    public void Drops_lifted_and_low_confidence_contacts()
    {
        var frame = Assembler().Add(new RawReport(3,
            [Touch(0, tip: false), Touch(1, confidence: false), Touch(2)]));

        Assert.Equal([2], frame!.Select(c => c.Id));
    }

    [Fact]
    public void A_new_frame_discards_an_unfinished_one()
    {
        var assembler = Assembler();
        assembler.Add(new RawReport(2, [Touch(0)]));

        var frame = assembler.Add(new RawReport(1, [Touch(7)]));

        Assert.Equal([7], frame!.Select(c => c.Id));
    }

    [Fact]
    public void Zero_count_with_nothing_pending_is_an_empty_frame()
    {
        var frame = Assembler().Add(new RawReport(0, [Touch(0)]));

        Assert.Empty(frame!);
    }
}
