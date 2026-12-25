using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class FullScreenTests
{
    // The numbers are Windows' QUERY_USER_NOTIFICATION_STATE: 2 busy (a full-screen window),
    // 3 full-screen Direct3D game, 4 presentation, 5 normal.
    [Theory]
    [InlineData("SnippingTool")]
    [InlineData("ScreenClippingHost")]
    [InlineData("GameBar")]
    public void A_screen_recorder_covering_the_screen_does_not_pause(string app) =>
        Assert.False(FullScreen.Pauses(2, app));

    [Theory]
    [InlineData(2, "brave")]   // a full-screen video
    [InlineData(2, "")]
    [InlineData(3, "game")]
    [InlineData(4, "powerpnt")]
    public void Full_screen_videos_games_and_presentations_still_pause(int state, string app) =>
        Assert.True(FullScreen.Pauses(state, app));

    [Fact]
    public void A_normal_screen_does_not_pause() => Assert.False(FullScreen.Pauses(5, "brave"));
}
