namespace KeyGlide.Core;

/// <summary>Detects taps on the row of buttons along the top of the pad. A tap starts in a button,
/// stays put and lifts quickly, all with the pad open. Movement makes it a slide instead.</summary>
public sealed class ButtonRow
{
    // ponytail: tuning values, fixed until settings exist.
    public const double Height = 0.25;
    public const long MaxTapMs = 600;

    private int? _id;
    private int? _button;   // null: this touch can no longer press anything
    private double _x, _y;
    private long _downAt;
    private bool _multiple;

    /// <summary>Call for every touch frame. Returns the index of the button tapped, if any.</summary>
    public int? Update(IReadOnlyList<Contact> contacts, bool padOpen, int buttons, long now, bool bottomRow = false)
    {
        if (contacts.Count == 0)
        {
            var pressed = padOpen && now - _downAt <= MaxTapMs ? _button : null;
            (_id, _button, _multiple) = (null, null, false);
            return pressed;
        }

        _multiple |= contacts.Count > 1;
        if (_multiple)
        {
            _button = null;
            return null;
        }

        var c = contacts[0];
        if (c.Id != _id)
        {
            (_id, _x, _y, _downAt) = (c.Id, c.X, c.Y, now);
            var column = Math.Min((int)(c.X * buttons), buttons - 1);
            _button = !padOpen ? null
                : c.Y <= Height ? column
                : bottomRow && c.Y >= 1 - SliderTracker.BottomHeight ? buttons + column // numbered after the top row
                : null;
        }
        else if (!padOpen || Math.Max(Math.Abs(c.X - _x), Math.Abs(c.Y - _y)) >= SliderTracker.StartDistance)
            _button = null;

        return null;
    }
}
