using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class LooseMatchTests
{
    private static readonly Shape[] All =
        [.. Letters.Names.Select(n => new Shape(n.ToString(), null, new PadButton(ActionKind.Copy), Letters.Samples(n)))];

    // Every letter drawn differently from its template must still be read as that letter.
    private static void EveryLetterSurvives(Func<IReadOnlyList<PadPoint>, IEnumerable<PadPoint>> change)
    {
        var wrong = new List<string>();
        foreach (var shape in All)
        {
            var got = ShapeRecognizer.Match([.. change(shape.Samples[0])], All, null)?.Id;
            if (got != shape.Id) wrong.Add($"{shape.Id} read as {got ?? "nothing"}");
        }
        Assert.Empty(wrong);
    }

    [Theory]
    [InlineData(1.8, 1.0)] // wide
    [InlineData(1.0, 1.6)] // tall
    public void Proportions_do_not_matter(double x, double y) =>
        EveryLetterSurvives(path => path.Select(p => new PadPoint(p.X * x, p.Y * y)));

    [Theory]
    [InlineData(15)]
    [InlineData(-15)]
    public void A_tilted_letter_counts(double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        EveryLetterSurvives(path => path.Select(p => new PadPoint(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos)));
    }

    [Fact]
    public void Either_end_can_be_the_start() => EveryLetterSurvives(path => path.Reverse());

    [Fact]
    public void A_straight_line_is_still_not_a_letter()
    {
        PadPoint[] line = [.. Enumerable.Range(0, 20).Select(i => new PadPoint(i / 20.0, i / 200.0))];

        Assert.Null(ShapeRecognizer.Match(line, All, null));
    }

    [Fact]
    public void A_circle_is_only_ever_an_O()
    {
        var o = All.Single(s => s.Id == "O").Samples[0];

        Assert.Null(ShapeRecognizer.Match(o, [.. All.Where(s => s.Id != "O")], null));
    }
}
