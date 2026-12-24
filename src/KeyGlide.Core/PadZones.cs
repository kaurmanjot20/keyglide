namespace KeyGlide.Core;

public enum PadArea { None, Button, Left, Right, Bottom }

public readonly record struct PadHit(PadArea Area, int Button = 0);

public static class PadZones
{
    /// <summary>A button needs a still tap, so only the sliders claim a moving finger.</summary>
    public static bool CanDrawFrom(PadArea area) => area is PadArea.None or PadArea.Button;

    /// <summary>What a pointer at x, y (0 to 1) is over. Buttons win over sliders in the top corners.</summary>
    public static PadHit HitTest(double x, double y, bool left, bool right, bool bottom, bool mediaRow = false)
    {
        var column = Math.Clamp((int)(x * Layout.ButtonCount), 0, Layout.ButtonCount - 1);
        if (y <= ButtonRow.Height) return new PadHit(PadArea.Button, column);
        if (mediaRow && y >= 1 - SliderTracker.BottomHeight) return new PadHit(PadArea.Button, Layout.ButtonCount + column);
        if (left && x <= SliderTracker.EdgeWidth) return new PadHit(PadArea.Left);
        if (right && x >= 1 - SliderTracker.EdgeWidth) return new PadHit(PadArea.Right);
        return new PadHit(bottom && y >= 1 - SliderTracker.BottomHeight ? PadArea.Bottom : PadArea.None);
    }
}
