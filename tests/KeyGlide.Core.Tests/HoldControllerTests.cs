using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class HoldControllerTests
{
    private const int Hold = 0xA3, C = 0x43;

    private readonly HoldController _pad = new(Hold);

    private void Open()
    {
        _pad.OnKey(Hold, down: true);
        _pad.OnDelayElapsed();
    }

    [Fact]
    public void Holds_back_the_hold_key_down_and_its_repeats()
    {
        Assert.Equal(KeyVerdict.Swallow, _pad.OnKey(Hold, down: true));
        Assert.Equal(KeyVerdict.Swallow, _pad.OnKey(Hold, down: true));
        Assert.Equal(HoldState.Pending, _pad.State);
    }

    [Fact]
    public void Leaves_keys_alone_when_the_hold_key_is_up()
    {
        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(C, down: true));
        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(C, down: false));
    }

    [Fact]
    public void Replays_a_quick_tap()
    {
        _pad.OnKey(Hold, down: true);

        Assert.Equal(KeyVerdict.ReplayTap, _pad.OnKey(Hold, down: false));
        Assert.Equal(HoldState.Idle, _pad.State);
    }

    [Fact]
    public void Opens_after_the_delay_and_closes_on_release_without_replaying()
    {
        Open();
        Assert.Equal(HoldState.Open, _pad.State);

        Assert.Equal(KeyVerdict.Swallow, _pad.OnKey(Hold, down: false));
        Assert.Equal(HoldState.Idle, _pad.State);
    }

    [Fact]
    public void Opens_at_once_when_a_finger_touches()
    {
        _pad.OnKey(Hold, down: true);
        _pad.OnTouch(1, now: 10);

        Assert.Equal(HoldState.Open, _pad.State);
    }

    [Fact]
    public void Opens_at_once_if_the_finger_was_already_down()
    {
        _pad.OnTouch(1, now: 0);
        _pad.OnKey(Hold, down: true);

        Assert.Equal(HoldState.Open, _pad.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_shortcut_sends_the_hold_key_first_then_stays_out_of_the_way(bool padOpen)
    {
        _pad.OnKey(Hold, down: true);
        if (padOpen) _pad.OnDelayElapsed();

        Assert.Equal(KeyVerdict.SendHoldThenThis, _pad.OnKey(C, down: true));
        Assert.Equal(HoldState.PassThrough, _pad.State);
        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(C, down: false));
        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(Hold, down: true));
        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(Hold, down: false));
        Assert.Equal(HoldState.Idle, _pad.State);
    }

    [Fact]
    public void A_key_released_while_pending_is_not_a_shortcut()
    {
        _pad.OnKey(Hold, down: true);

        Assert.Equal(KeyVerdict.Pass, _pad.OnKey(C, down: false));
        Assert.Equal(HoldState.Pending, _pad.State);
    }

    [Theory]
    [InlineData(MouseEvent.ButtonDown)]
    [InlineData(MouseEvent.Wheel)]
    public void A_mouse_click_or_wheel_with_no_finger_is_a_shortcut_too(MouseEvent mouse)
    {
        _pad.OnKey(Hold, down: true);

        Assert.Equal(KeyVerdict.SendHoldThenThis, _pad.OnMouse(mouse, button: 1, now: 1000));
        Assert.Equal(HoldState.PassThrough, _pad.State);
    }

    [Fact]
    public void The_mouse_behaves_normally_while_no_finger_touches_the_pad()
    {
        Open();

        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.Move, 0, now: 1000));
    }

    [Fact]
    public void Blocks_the_cursor_and_clicks_while_one_finger_is_on_the_open_pad()
    {
        Open();
        _pad.OnTouch(1, now: 1000);

        Assert.Equal(KeyVerdict.Swallow, _pad.OnMouse(MouseEvent.Move, 0, now: 1001));
        Assert.Equal(KeyVerdict.Swallow, _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 1002));
        Assert.Equal(KeyVerdict.Swallow, _pad.OnMouse(MouseEvent.ButtonUp, 1, now: 1003));
    }

    [Fact]
    public void Blocks_the_click_that_a_tap_produces_just_after_the_finger_lifts()
    {
        Open();
        _pad.OnTouch(1, now: 1000);
        _pad.OnTouch(0, now: 1050);

        Assert.Equal(KeyVerdict.Swallow, _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 1100));
        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.Move, 0, now: 1050 + HoldController.LiftGraceMs + 1));
    }

    [Fact]
    public void Leaves_gestures_to_Windows_until_every_finger_lifts()
    {
        Open();
        _pad.OnTouch(1, now: 1000);
        _pad.OnTouch(2, now: 1010);
        _pad.OnTouch(1, now: 1020);

        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.Wheel, 0, now: 1021));
        Assert.Equal(HoldState.Open, _pad.State);

        _pad.OnTouch(0, now: 1030);
        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.ButtonDown, 2, now: 1040));
        Assert.Equal(HoldState.Open, _pad.State);
    }

    [Fact]
    public void A_button_up_is_blocked_only_if_its_down_was_blocked()
    {
        _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 900);
        Open();
        _pad.OnTouch(1, now: 1000);

        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.ButtonUp, 1, now: 1001));

        _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 1002);
        _pad.OnKey(Hold, down: false);
        Assert.Equal(KeyVerdict.Swallow, _pad.OnMouse(MouseEvent.ButtonUp, 1, now: 2000));
    }

    [Fact]
    public void In_mouse_mode_clicks_and_wheel_on_the_open_pad_reach_it()
    {
        Open();

        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 1000, onPad: true));
        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.Wheel, 0, now: 1001, onPad: true));
        Assert.Equal(HoldState.Open, _pad.State);
    }

    [Fact]
    public void Reset_forgets_everything()
    {
        Open();
        _pad.OnTouch(1, now: 1000);
        _pad.OnMouse(MouseEvent.ButtonDown, 1, now: 1001);

        _pad.Reset();

        Assert.Equal(HoldState.Idle, _pad.State);
        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.ButtonUp, 1, now: 1002));
        Assert.Equal(KeyVerdict.Pass, _pad.OnMouse(MouseEvent.Move, 0, now: 1003));
    }
}
