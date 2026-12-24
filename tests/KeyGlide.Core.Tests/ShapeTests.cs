using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class ShapeTests
{
    private static PadPoint[] Path(params (double X, double Y)[] corners) =>
        [.. corners.Zip(corners.Skip(1)).SelectMany(s => Enumerable.Range(0, 10).Select(i =>
            new PadPoint(s.First.X + (s.Second.X - s.First.X) * i / 10, s.First.Y + (s.Second.Y - s.First.Y) * i / 10)))
            .Append(new PadPoint(corners[^1].X, corners[^1].Y))];

    private static readonly PadPoint[] V = Path((0, 0), (0.5, 1), (1, 0));
    private static readonly PadPoint[] Caret = Path((0, 1), (0.5, 0), (1, 1));
    private static readonly PadPoint[] Z = Path((0, 0), (1, 0), (0, 1), (1, 1));
    private static readonly PadPoint[] Line = Path((0, 0), (1, 0));

    private static Shape Shape(string id, PadPoint[] points, string? scope = null) =>
        new(id, scope, new PadButton(ActionKind.Copy), [points]);

    private static PadPoint[] Redrawn(PadPoint[] points) =>
        [.. points.Select((p, i) => new PadPoint(p.X * 0.4 + 0.3 + (i % 3 - 1) * 0.006, p.Y * 0.4 + 0.2 + (i % 2) * 0.006))];

    [Fact]
    public void Recognises_a_shape_drawn_again_smaller_elsewhere_and_shakily()
    {
        Shape[] shapes = [Shape("v", V), Shape("caret", Caret), Shape("z", Z), Shape("line", Line)];

        foreach (var shape in shapes)
            Assert.Equal(shape.Id, ShapeRecognizer.Match(Redrawn([.. shape.Samples[0]]), shapes, null)?.Id);
    }

    [Fact]
    public void Rejects_something_unlike_every_shape() =>
        Assert.Null(ShapeRecognizer.Match(Path((0, 0), (0, 1), (1, 1), (1, 0), (0, 0)), [Shape("line", Line), Shape("z", Z)], null));

    [Fact]
    public void Rejects_a_drawing_that_fits_two_shapes_equally() =>
        Assert.Null(ShapeRecognizer.Match(V, [Shape("a", V), Shape("b", V)], null));

    [Fact]
    public void An_app_shape_wins_in_its_app_and_is_ignored_elsewhere()
    {
        Shape[] shapes = [Shape("everywhere", V), Shape("browser", V, "browser")];

        Assert.Equal("browser", ShapeRecognizer.Match(V, shapes, "browser")?.Id);
        Assert.Equal("everywhere", ShapeRecognizer.Match(V, shapes, "vscode")?.Id);
    }

    [Fact]
    public void Shapes_survive_a_save_and_load()
    {
        var config = Config.Default with { Shapes = [Shape("v", V, "browser")] };

        var shape = Assert.Single(Config.Parse(config.ToJson()).Shapes);

        Assert.Equal(("v", "browser", ActionKind.Copy), (shape.Id, shape.Scope, shape.Action.Action));
        Assert.Equal(V, shape.Samples[0]);
    }

    [Fact]
    public void Removing_an_app_removes_its_shapes()
    {
        var config = Config.Default.AddApp("Photoshop");
        config = config with { Shapes = [Shape("p", V, "app:photoshop"), Shape("g", Z)] };

        Assert.Equal(["g"], config.Remove("app:photoshop").Shapes.Select(s => s.Id));
    }
}

public class StrokeTrackerTests
{
    private readonly StrokeTracker _stroke = new();

    private IReadOnlyList<PadPoint>? Touch(double x, double y, bool open = true, bool canStart = true) =>
        _stroke.Update([new Contact(0, x, y)], open, aspect: 2, (_, _) => canStart);

    private IReadOnlyList<PadPoint>? Lift(bool open = true) => _stroke.Update([], open, 2, (_, _) => true);

    [Fact]
    public void Returns_the_path_on_lift_with_the_pad_proportions()
    {
        Assert.Null(Touch(0.4, 0.5));
        Assert.Null(Touch(0.6, 0.5));

        Assert.Equal([new PadPoint(0.8, 0.5), new PadPoint(1.2, 0.5)], Lift()!);
        Assert.Null(Lift());
    }

    [Fact]
    public void A_tap_is_not_a_drawing()
    {
        Touch(0.5, 0.5);
        Touch(0.51, 0.5);

        Assert.Null(Lift());
    }

    [Fact]
    public void Ignores_a_touch_that_starts_outside_the_drawing_area()
    {
        Touch(0.4, 0.1, canStart: false);
        Touch(0.6, 0.6);

        Assert.Null(Lift());
    }

    [Fact]
    public void Closing_the_pad_or_a_second_finger_cancels()
    {
        Touch(0.4, 0.5);
        Touch(0.6, 0.5, open: false);
        Assert.Null(Lift());

        Touch(0.4, 0.5);
        _stroke.Update([new Contact(0, 0.6, 0.5), new Contact(1, 0.2, 0.2)], true, 2, (_, _) => true);
        Touch(0.8, 0.5);
        Assert.Null(Lift());
    }
}
