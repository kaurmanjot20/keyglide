using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class LetterTests
{
    private static List<Shape> All() =>
        [.. Letters.Names.Select(n => new Shape(n.ToString(), null, new PadButton(ActionKind.Copy), Letters.Samples(n)))];

    [Fact]
    public void Offers_the_one_stroke_letters() => Assert.Equal("CLMNOSUVWZ", string.Concat(Letters.Names));

    [Fact]
    public void Each_letter_is_recognised_among_all_the_others_when_drawn_small_and_shakily()
    {
        var shapes = All();
        var wrong = new List<string>();
        foreach (var shape in shapes)
        foreach (var sample in shape.Samples)
        {
            PadPoint[] drawn = [.. sample.Select((p, i) => new PadPoint(p.X * 0.35 + 0.5 + (i % 3 - 1) * 0.006, p.Y * 0.35 + 0.3 + (i % 2) * 0.006))];
            var got = ShapeRecognizer.Match(drawn, shapes, null)?.Id;
            if (got != shape.Id) wrong.Add($"{shape.Id} read as {got ?? "nothing"}");
        }
        Assert.Empty(wrong);
    }

    [Fact]
    public void An_O_can_be_drawn_either_way_round() => Assert.Equal(2, Letters.Samples('O').Count);
}
