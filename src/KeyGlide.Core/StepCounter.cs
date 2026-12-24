namespace KeyGlide.Core;

/// <summary>Turns continuous movement into whole steps, keeping the remainder.</summary>
public sealed class StepCounter
{
    private double _carried;

    public int Add(double delta, double stepSize)
    {
        _carried += delta;
        var steps = (int)(_carried / stepSize);
        _carried -= steps * stepSize;
        return steps;
    }

    public void Reset() => _carried = 0;
}
