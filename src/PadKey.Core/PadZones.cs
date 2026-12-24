namespace PadKey.Core;

public enum PadArea { None, Button, Left, Right, Bottom }

public readonly record struct PadHit(PadArea Area, int Button = 0);

public static class PadZones
{
    /// <summary>What a pointer at x, y (0 to 1) is over. Buttons win over sliders in the top corners.</summary>
    public static PadHit HitTest(double x, double y, bool left, bool right, bool bottom)
    {
        if (y <= ButtonRow.Height)
            return new PadHit(PadArea.Button, Math.Clamp((int)(x * Layout.ButtonCount), 0, Layout.ButtonCount - 1));
        if (left && x <= SliderTracker.EdgeWidth) return new PadHit(PadArea.Left);
        if (right && x >= 1 - SliderTracker.EdgeWidth) return new PadHit(PadArea.Right);
        return new PadHit(bottom && y >= 1 - SliderTracker.BottomHeight ? PadArea.Bottom : PadArea.None);
    }
}
