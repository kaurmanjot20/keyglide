using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class SliderTrackerTests
{
    private readonly SliderTracker _sliders = new();

    private SliderStep? Move(double x, double y, bool open = true, int id = 0) =>
        _sliders.Update([new Contact(id, x, y)], open);

    private void Lift() => _sliders.Update([], padOpen: true);

    [Theory]
    [InlineData(0.05, Edge.Left)]
    [InlineData(0.95, Edge.Right)]
    public void Sliding_up_an_edge_increases_that_slider(double x, Edge edge)
    {
        Move(x, 0.8);
        var step = Move(x, 0.7)!.Value;

        Assert.Equal(edge, step.Edge);
        Assert.True(step.Started);
        Assert.Equal(0.1, step.Delta, 6);

        var next = Move(x, 0.75)!.Value;
        Assert.False(next.Started);
        Assert.Equal(-0.05, next.Delta, 6);
    }

    [Theory]
    [InlineData(0.20, true)]
    [InlineData(0.80, true)]
    [InlineData(0.25, false)]
    [InlineData(0.75, false)]
    public void Edge_zones_cover_the_outer_22_percent_on_each_side(double x, bool slides)
    {
        Move(x, 0.8);

        Assert.Equal(slides, Move(x, 0.6) is not null);
    }

    [Fact]
    public void Says_why_a_touch_is_not_sliding()
    {
        Move(0.05, 0.8, open: false);
        Assert.Equal(SlideStatus.PadClosed, _sliders.Status);
        Lift();
        Assert.Equal(SlideStatus.NoTouch, _sliders.Status);
        Move(0.5, 0.8);
        Assert.Equal(SlideStatus.StartedOutsideZone, _sliders.Status);
        Lift();
        Move(0.05, 0.8);
        Assert.Equal(SlideStatus.WaitingForMovement, _sliders.Status);
        Move(0.2, 0.8);
        Assert.Equal(SlideStatus.MovedSideways, _sliders.Status);
        Lift();
        Move(0.05, 0.8);
        Move(0.05, 0.6);
        Assert.Equal(SlideStatus.Sliding, _sliders.Status);
        _sliders.Update([new Contact(0, 0.05, 0.6), new Contact(1, 0.5, 0.5)], padOpen: true);
        Assert.Equal(SlideStatus.TwoFingers, _sliders.Status);
    }

    [Fact]
    public void The_bottom_edge_slides_sideways_when_enabled()
    {
        _sliders.BottomEnabled = true;
        Move(0.5, 0.95);
        var step = Move(0.6, 0.95)!.Value;

        Assert.Equal(Edge.Bottom, step.Edge);
        Assert.Equal(0.1, step.Delta, 6);
    }

    [Fact]
    public void The_bottom_edge_does_nothing_when_off()
    {
        Move(0.5, 0.95);

        Assert.Null(Move(0.6, 0.95));
    }

    [Theory]
    [InlineData(0.05, 0.75, Edge.Left)]
    [InlineData(0.20, 0.95, Edge.Bottom)]
    public void In_a_bottom_corner_the_direction_picks_the_slider(double x, double y, Edge edge)
    {
        _sliders.BottomEnabled = true;
        Move(0.05, 0.95);

        Assert.Equal(edge, Move(x, y)!.Value.Edge);
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.95)]
    public void A_side_slider_that_is_off_does_nothing(double x)
    {
        _sliders.LeftEnabled = _sliders.RightEnabled = false;
        Move(x, 0.8);

        Assert.Null(Move(x, 0.5));
    }

    [Fact]
    public void Small_wobbles_do_nothing()
    {
        Move(0.05, 0.5);

        Assert.Null(Move(0.05, 0.5 - SliderTracker.StartDistance / 2));
    }

    [Fact]
    public void A_finger_that_starts_in_the_middle_never_drives_a_slider()
    {
        Move(0.5, 0.8);

        Assert.Null(Move(0.05, 0.6));
        Assert.Null(Move(0.05, 0.3));
    }

    [Fact]
    public void Swiping_inward_from_an_edge_is_not_a_slide()
    {
        Move(0.05, 0.5);

        Assert.Null(Move(0.3, 0.45));
        Assert.Null(Move(0.3, 0.1));
    }

    [Fact]
    public void An_engaged_slide_follows_the_finger_even_if_it_drifts_sideways()
    {
        Move(0.05, 0.8);
        Move(0.05, 0.7);

        Assert.Equal(0.2, Move(0.3, 0.5)!.Value.Delta, 6);
    }

    [Fact]
    public void Lifting_ends_the_slide()
    {
        Move(0.05, 0.8);
        Move(0.05, 0.7);
        Lift();

        Assert.Null(Move(0.5, 0.5));
        Assert.Null(Move(0.05, 0.3));
    }

    [Fact]
    public void Nothing_happens_while_the_pad_is_closed()
    {
        Move(0.05, 0.8, open: false);

        Assert.Null(Move(0.05, 0.5, open: false));
    }

    [Fact]
    public void Opening_the_pad_does_not_jump_by_movement_made_before()
    {
        Move(0.05, 0.9, open: false);
        Move(0.05, 0.5, open: false);

        Assert.Null(Move(0.05, 0.5));
        Assert.Equal(0.1, Move(0.05, 0.4)!.Value.Delta, 6);
    }

    [Fact]
    public void A_second_finger_cancels_until_all_lift()
    {
        Move(0.05, 0.8);
        _sliders.Update([new Contact(0, 0.05, 0.7), new Contact(1, 0.5, 0.5)], padOpen: true);

        Assert.Null(Move(0.05, 0.4));
        Lift();
        Move(0.05, 0.8);
        Assert.NotNull(Move(0.05, 0.6));
    }

    [Fact]
    public void A_new_finger_without_a_lift_frame_starts_over()
    {
        Move(0.5, 0.8, id: 0);
        Move(0.05, 0.8, id: 1);

        Assert.NotNull(Move(0.05, 0.6, id: 1));
    }
}
