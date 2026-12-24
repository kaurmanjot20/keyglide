namespace KeyGlide.Core;

/// <summary>A device's reported logical range for one axis.</summary>
public readonly record struct AxisRange(int Min, int Max);

/// <summary>One contact slot as read from a report, in device units.</summary>
public readonly record struct RawContact(int Id, int X, int Y, bool Tip, bool Confidence);

public sealed record RawReport(int ContactCount, IReadOnlyList<RawContact> Contacts);

/// <summary>A finger on the pad. X and Y run from 0 to 1, from the top left.</summary>
public readonly record struct Contact(int Id, double X, double Y);

/// <summary>Joins reports into frames. The first report of a frame carries the total contact
/// count; any following reports of the same frame carry a count of zero.</summary>
public sealed class FrameAssembler(AxisRange x, AxisRange y)
{
    private readonly List<RawContact> _pending = [];
    private int _expected;

    /// <summary>Returns the touching fingers once the frame is complete, otherwise null.</summary>
    public IReadOnlyList<Contact>? Add(RawReport report)
    {
        if (report.ContactCount > 0 || _expected == 0)
        {
            _pending.Clear();
            _expected = report.ContactCount;
        }

        _pending.AddRange(report.Contacts.Take(_expected - _pending.Count));
        if (_pending.Count < _expected) return null;

        _expected = 0;
        var frame = _pending
            .Where(c => c.Tip && c.Confidence)
            .Select(c => new Contact(c.Id, Normalise(c.X, x), Normalise(c.Y, y)))
            .ToArray();
        _pending.Clear();
        return frame;
    }

    private static double Normalise(int value, AxisRange range) =>
        range.Max > range.Min ? Math.Clamp((value - range.Min) / (double)(range.Max - range.Min), 0, 1) : 0;
}
