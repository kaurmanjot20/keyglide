namespace KeyGlide.Core;

/// <summary>A point of a drawing, in units of the pad height, so that proportions are true.</summary>
public readonly record struct PadPoint(double X, double Y);

/// <summary>A drawing the user taught. Scope is a layout ID, or null for every app.</summary>
public sealed record Shape(string Id, string? Scope, PadButton Action, IReadOnlyList<IReadOnlyList<PadPoint>> Samples);

/// <summary>Compares a drawing with the user's own samples, after the $1 recogniser of Wobbrock,
/// Wilson and Li (2007). Proportions, a small tilt and which end the stroke starts from are forgiven. A
/// large turn is not, so an arrow up and an arrow down stay different.
/// Runs on the PC; nothing is sent anywhere.</summary>
public static class ShapeRecognizer
{
    // ponytail: tuning values. Loosen Threshold if good drawings are rejected, tighten if wrong ones pass.
    public const double Threshold = 0.2, Margin = 1.3;
    private const int Points = 64;

    public static Shape? Match(IReadOnlyList<PadPoint> drawing, IEnumerable<Shape> shapes, string? layoutId)
    {
        var drawn = Variants(drawing);
        var close = shapes
            .Where(s => s.Scope is null || s.Scope == layoutId)
            .Select(s => (Shape: s, Distance: s.Samples.Min(sample => Best(drawn, Normalise(sample)))))
            .Where(c => c.Distance <= Threshold)
            .OrderBy(c => c.Distance)
            .ToList();
        if (close.Count == 0) return null;

        // A shape made for this app beats a general one that fits about as well.
        var best = close[0];
        var own = close.Where(c => c.Shape.Scope is not null && c.Distance <= best.Distance * Margin).ToList();
        if (own.Count > 0) (best, close) = (own[0], own);

        var ambiguous = close.Count > 1 && close[1].Distance <= best.Distance * Margin;
        return ambiguous ? null : best.Shape;
    }

    /// <summary>True if two drawings would be taken for the same shape.</summary>
    public static bool Alike(IReadOnlyList<PadPoint> a, IReadOnlyList<PadPoint> b) =>
        Best(Variants(a), Normalise(b)) <= Threshold;

    // A closed loop and an open shape are never the same, however close their points run.
    private static double Best(IEnumerable<PadPoint[]> drawn, PadPoint[] sample) => drawn
        .Where(d => Math.Abs(Length(d[0], d[^1]) - Length(sample[0], sample[^1])) <= 0.5)
        .Select(d => Distance(d, sample))
        .DefaultIfEmpty(double.MaxValue)
        .Min();

    // The drawing as it is, tilted a little each way, and each of those from the other end.
    private static List<PadPoint[]> Variants(IReadOnlyList<PadPoint> drawing)
    {
        var variants = new List<PadPoint[]>();
        foreach (var degrees in (int[])[0, -10, 10, -20, 20])
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var turned = Normalise([.. drawing.Select(p => new PadPoint(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos))]);
            variants.Add(turned);
            variants.Add([.. turned.Reverse()]);
        }
        return variants;
    }

    private static double Distance(PadPoint[] a, PadPoint[] b) =>
        a.Zip(b).Average(p => Length(p.First, p.Second));

    private static double Length(PadPoint a, PadPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    // Evenly spaced points, centred, stretched to a square. Something nearly straight is scaled
    // evenly instead, because stretching it would turn its wobble into a shape.
    private static PadPoint[] Normalise(IReadOnlyList<PadPoint> path)
    {
        var total = path.Zip(path.Skip(1)).Sum(p => Length(p.First, p.Second));
        var result = new PadPoint[Points];
        var (segment, before) = (0, 0.0);
        for (var i = 0; i < Points; i++)
        {
            var target = total * i / (Points - 1);
            while (segment < path.Count - 2 && before + Length(path[segment], path[segment + 1]) < target)
            {
                before += Length(path[segment], path[segment + 1]);
                segment++;
            }
            var (from, to) = (path[segment], path[Math.Min(segment + 1, path.Count - 1)]);
            var length = Length(from, to);
            var t = length > 0 ? Math.Clamp((target - before) / length, 0, 1) : 0;
            result[i] = new PadPoint(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
        }

        var (cx, cy) = (result.Average(p => p.X), result.Average(p => p.Y));
        var (w, h) = (result.Max(p => p.X) - result.Min(p => p.X), result.Max(p => p.Y) - result.Min(p => p.Y));
        var size = Math.Max(w, h);
        if (size <= 0) size = 1;
        var (sx, sy) = IsStraight(result, cx, cy) ? (size, size) : (w, h);
        return [.. result.Select(p => new PadPoint((p.X - cx) / sx, (p.Y - cy) / sy))];
    }

    // Narrow in its own direction, whichever way it is turned (the ratio of the principal axes).
    private static bool IsStraight(PadPoint[] points, double cx, double cy)
    {
        var (xx, yy, xy) = (points.Average(p => (p.X - cx) * (p.X - cx)), points.Average(p => (p.Y - cy) * (p.Y - cy)),
            points.Average(p => (p.X - cx) * (p.Y - cy)));
        var spread = Math.Sqrt((xx - yy) * (xx - yy) + 4 * xy * xy);
        return xx + yy - spread < 0.04 * (xx + yy + spread);
    }
}

/// <summary>Collects one finger's path while the pad is open.</summary>
public sealed class StrokeTracker
{
    public const double MinLength = 0.15; // of the pad height; shorter is a tap or a wobble

    private readonly List<PadPoint> _path = [];
    private bool _touching, _ignored;

    public IReadOnlyList<PadPoint> Current => _ignored ? [] : _path;

    /// <summary>Call for every touch frame. Returns the finished drawing when the finger lifts.</summary>
    public IReadOnlyList<PadPoint>? Update(IReadOnlyList<Contact> contacts, bool padOpen, double aspect, Func<double, double, bool> canStart)
    {
        if (contacts.Count == 0)
        {
            var length = _path.Zip(_path.Skip(1)).Sum(p => Math.Sqrt(Math.Pow(p.First.X - p.Second.X, 2) + Math.Pow(p.First.Y - p.Second.Y, 2)));
            PadPoint[]? finished = !_ignored && padOpen && length >= MinLength ? [.. _path] : null;
            _path.Clear();
            _touching = _ignored = false;
            return finished;
        }

        var c = contacts[0];
        if (!_touching) _ignored = !canStart(c.X, c.Y);
        _touching = true;
        _ignored |= !padOpen || contacts.Count > 1;
        if (!_ignored) _path.Add(new PadPoint(c.X * aspect, c.Y));
        return null;
    }
}
