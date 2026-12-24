namespace PadKey.Core;

/// <summary>Ready-made one-stroke letters, so that nothing has to be taught. Written the usual way:
/// direction and starting point matter to the recogniser.</summary>
public static class Letters
{
    private static readonly SortedDictionary<char, IReadOnlyList<IReadOnlyList<PadPoint>>> All = new()
    {
        ['C'] = [Arc(0.5, 0.5, -45, -315)],
        ['L'] = [Line(0, 0, 0, 1, 0.7, 1)],
        ['M'] = [Line(0, 1, 0, 0, 0.5, 0.6, 1, 0, 1, 1)],
        ['N'] = [Line(0, 1, 0, 0, 0.8, 1, 0.8, 0)],
        // Anticlockwise and clockwise, both from the top.
        ['O'] = [Arc(0.5, 0.5, -90, -450), Arc(0.5, 0.5, -90, 270)],
        ['S'] = [[.. Arc(0.5, 0.25, -30, -270, 0.25), .. Arc(0.5, 0.75, -90, 150, 0.25)]],
        ['U'] = [[new(0, 0), .. Arc(0.4, 0.6, 180, 0, 0.4), new(0.8, 0)]],
        ['V'] = [Line(0, 0, 0.4, 1, 0.8, 0)],
        ['W'] = [Line(0, 0, 0.25, 1, 0.5, 0.35, 0.75, 1, 1, 0)],
        ['Z'] = [Line(0, 0, 0.9, 0, 0, 1, 0.9, 1)],
    };

    public static IReadOnlyList<char> Names => [.. All.Keys];

    public static IReadOnlyList<IReadOnlyList<PadPoint>> Samples(char name) => All[name];

    // Straight strokes through the corners given as x, y pairs.
    private static PadPoint[] Line(params double[] xy)
    {
        var corners = Enumerable.Range(0, xy.Length / 2).Select(i => new PadPoint(xy[2 * i], xy[2 * i + 1])).ToArray();
        return [.. corners.Zip(corners.Skip(1)).SelectMany(s => Enumerable.Range(0, 8).Select(i =>
            new PadPoint(s.First.X + (s.Second.X - s.First.X) * i / 8, s.First.Y + (s.Second.Y - s.First.Y) * i / 8))), corners[^1]];
    }

    // Degrees run clockwise from the right, because y points down.
    private static PadPoint[] Arc(double cx, double cy, double from, double to, double radius = 0.5) =>
        [.. Enumerable.Range(0, 25).Select(i =>
        {
            var angle = (from + (to - from) * i / 24) * Math.PI / 180;
            return new PadPoint(Math.Round(cx + radius * Math.Cos(angle), 3), Math.Round(cy + radius * Math.Sin(angle), 3));
        })];
}
