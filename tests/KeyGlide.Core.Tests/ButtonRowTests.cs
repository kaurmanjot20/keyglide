using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class ButtonRowTests
{
    private readonly ButtonRow _row = new();

    private int? Touch(double x, double y, long now = 0, bool open = true, int id = 0) =>
        _row.Update([new Contact(id, x, y)], open, buttons: 3, now);

    private int? Lift(long now = 100, bool open = true) => _row.Update([], open, buttons: 3, now);

    [Theory]
    [InlineData(0.01, 0)]
    [InlineData(0.5, 1)]
    [InlineData(1.0, 2)]
    public void A_tap_in_the_top_row_presses_that_button_on_lift(double x, int button)
    {
        Assert.Null(Touch(x, 0.1));

        Assert.Equal(button, Lift());
        Assert.Null(Lift());
    }

    [Fact]
    public void A_tap_below_the_row_presses_nothing()
    {
        Touch(0.5, ButtonRow.Height + 0.05);

        Assert.Null(Lift());
    }

    [Theory]
    [InlineData(0.55, 0.1)]
    [InlineData(0.5, 0.15)]
    public void Moving_cancels_the_tap_even_if_the_finger_comes_back(double x, double y)
    {
        Touch(0.5, 0.1);
        Touch(x, y);
        Touch(0.5, 0.1);

        Assert.Null(Lift());
    }

    [Fact]
    public void Resting_too_long_is_not_a_tap()
    {
        Touch(0.5, 0.1, now: 0);

        Assert.Null(Lift(now: ButtonRow.MaxTapMs + 1));
    }

    [Fact]
    public void A_second_finger_cancels_until_all_lift()
    {
        Touch(0.5, 0.1);
        _row.Update([new Contact(0, 0.5, 0.1), new Contact(1, 0.8, 0.1)], true, 3, 10);
        Touch(0.5, 0.1);

        Assert.Null(Lift());

        Touch(0.5, 0.1, now: 200);
        Assert.Equal(1, Lift(now: 250));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void The_pad_must_be_open_from_touch_to_lift(bool openAtTouch, bool openAtLift)
    {
        Touch(0.5, 0.1, open: openAtTouch);
        Touch(0.5, 0.1);

        Assert.Null(Lift(open: openAtLift));
    }
}
