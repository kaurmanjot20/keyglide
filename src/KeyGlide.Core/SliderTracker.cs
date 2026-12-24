namespace KeyGlide.Core;

public enum Edge { Left, Right, Bottom }

/// <summary>Movement of an edge slider. Delta is a fraction of the pad, positive upwards or rightwards.</summary>
public readonly record struct SliderStep(Edge Edge, double Delta, bool Started);

/// <summary>Turns touch frames into slider movement. A slide must begin in an edge zone and move
/// mostly up or down, so a finger passing through an edge does nothing.</summary>
public enum SlideStatus { NoTouch, PadClosed, StartedOutsideZone, WaitingForMovement, MovedSideways, Sliding, TwoFingers }

public sealed class SliderTracker
{
    // ponytail: tuning values, fixed until settings exist.
    public const double EdgeWidth = 0.22, BottomHeight = 0.2, StartDistance = 0.03;

    private int? _id;
    private Edge? _side;       // candidates at touch-down; a bottom corner has both
    private bool _bottom;
    private Edge? _edge;       // the engaged slider
    private double _x, _y;     // origin until engaged, then the last position
    private bool _engaged;
    private bool _multiple;    // two or more fingers seen since the pad was last clear

    public bool LeftEnabled { get; set; } = true;
    public bool RightEnabled { get; set; } = true;
    public bool BottomEnabled { get; set; }

    /// <summary>What the last frame did, for diagnostics.</summary>
    public SlideStatus Status { get; private set; }

    /// <summary>Where the current touch began, 0 to 1 from the left.</summary>
    public double StartX { get; private set; }

    /// <summary>Call for every touch frame, open or not, so that touch-down positions are known.</summary>
    public SliderStep? Update(IReadOnlyList<Contact> contacts, bool padOpen)
    {
        if (contacts.Count != 1)
        {
            _multiple = contacts.Count > 1;
            _id = null;
            Status = _multiple ? SlideStatus.TwoFingers : SlideStatus.NoTouch;
            return null;
        }
        if (_multiple)
        {
            Status = SlideStatus.TwoFingers;
            return null;
        }

        var c = contacts[0];
        if (c.Id != _id)
        {
            _id = c.Id;
            StartX = c.X;
            Status = SlideStatus.WaitingForMovement;
            _side = LeftEnabled && c.X <= EdgeWidth ? Edge.Left
                : RightEnabled && c.X >= 1 - EdgeWidth ? Edge.Right : null;
            _bottom = BottomEnabled && c.Y >= 1 - BottomHeight;
            (_x, _y, _engaged) = (c.X, c.Y, false);
        }

        if (!padOpen)
        {
            (_x, _y, _engaged) = (c.X, c.Y, false);
            Status = SlideStatus.PadClosed;
            return null;
        }
        if (_side is null && !_bottom)
        {
            // A wrong-way swipe keeps its status for the rest of the touch.
            if (Status != SlideStatus.MovedSideways) Status = SlideStatus.StartedOutsideZone;
            return null;
        }

        var (across, up) = (c.X - _x, _y - c.Y);
        var started = false;
        if (!_engaged)
        {
            Status = SlideStatus.WaitingForMovement;
            if (Math.Max(Math.Abs(across), Math.Abs(up)) < StartDistance) return null;

            var picked = Math.Abs(up) > Math.Abs(across) ? _side : _bottom ? Edge.Bottom : null;
            if (picked is null)
            {
                (_side, _bottom) = (null, false);
                Status = SlideStatus.MovedSideways;
                return null;
            }
            _edge = picked;
            _engaged = started = true;
        }

        var edge = _edge!.Value;
        var delta = edge == Edge.Bottom ? across : up;
        (_x, _y) = (c.X, c.Y);
        Status = SlideStatus.Sliding;
        return new SliderStep(edge, delta, started);
    }
}
