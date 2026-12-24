namespace KeyGlide.Core;

public enum HoldState { Idle, Pending, Open, PassThrough }

public enum MouseEvent { Move, ButtonDown, ButtonUp, Wheel }

public enum KeyVerdict
{
    Pass,
    Swallow,
    /// <summary>Swallow the event, then send the hold key down followed by the event.</summary>
    SendHoldThenThis,
    /// <summary>Swallow the event, then send the hold key down and up.</summary>
    ReplayTap,
}

/// <summary>Decides what happens to keyboard and mouse events around the hold key.
/// Not thread safe: the caller serialises access.</summary>
public sealed class HoldController(int holdKey)
{
    // ponytail: fixed grace for the click a touchpad sends after a tap lifts. Tune if taps leak.
    public const int LiftGraceMs = 250;

    private readonly HashSet<int> _blockedButtons = [];
    private int _fingers;
    private bool _gesture; // two or more fingers seen since the pad was last clear
    private long _liftedAt = long.MinValue / 2;

    public HoldState State { get; private set; }

    public KeyVerdict OnKey(int key, bool down)
    {
        if (key == holdKey) return down ? HoldDown() : HoldUp();

        if (!down || State is HoldState.Idle or HoldState.PassThrough) return KeyVerdict.Pass;
        State = HoldState.PassThrough;
        return KeyVerdict.SendHoldThenThis;
    }

    public KeyVerdict OnMouse(MouseEvent mouse, int button, long now, bool onPad = false)
    {
        if (mouse == MouseEvent.ButtonUp)
            return _blockedButtons.Remove(button) ? KeyVerdict.Swallow : KeyVerdict.Pass;

        if (State is HoldState.Idle or HoldState.PassThrough) return KeyVerdict.Pass;

        // Mouse mode: the pointer is over the on-screen pad, which handles it.
        if (onPad && State == HoldState.Open) return KeyVerdict.Pass;

        if (_fingers > 0 || now - _liftedAt <= LiftGraceMs)
        {
            if (_gesture) return KeyVerdict.Pass;
            if (mouse == MouseEvent.ButtonDown) _blockedButtons.Add(button);
            return KeyVerdict.Swallow;
        }

        // No finger on the touchpad: a click or wheel is a shortcut such as Ctrl+click.
        if (mouse == MouseEvent.Move) return KeyVerdict.Pass;
        State = HoldState.PassThrough;
        return KeyVerdict.SendHoldThenThis;
    }

    /// <summary>Call for every touchpad frame with the number of fingers touching.</summary>
    public void OnTouch(int fingers, long now)
    {
        if (fingers > 0)
        {
            if (_fingers == 0) _gesture = false;
            _gesture |= fingers > 1;
            if (State == HoldState.Pending) State = HoldState.Open;
        }
        else if (_fingers > 0) _liftedAt = now;
        _fingers = fingers;
    }

    public void OnDelayElapsed()
    {
        if (State == HoldState.Pending) State = HoldState.Open;
    }

    public void Reset()
    {
        State = HoldState.Idle;
        _blockedButtons.Clear();
        _fingers = 0;
        _gesture = false;
        _liftedAt = long.MinValue / 2;
    }

    private KeyVerdict HoldDown()
    {
        if (State == HoldState.PassThrough) return KeyVerdict.Pass;
        if (State == HoldState.Idle) State = _fingers > 0 ? HoldState.Open : HoldState.Pending;
        return KeyVerdict.Swallow;
    }

    private KeyVerdict HoldUp()
    {
        var was = State;
        State = HoldState.Idle;
        return was switch
        {
            HoldState.Pending => KeyVerdict.ReplayTap,
            HoldState.Open => KeyVerdict.Swallow,
            _ => KeyVerdict.Pass,
        };
    }
}
