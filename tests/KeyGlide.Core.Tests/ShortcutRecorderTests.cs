using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class ShortcutRecorderTests
{
    private const int LCtrl = 0xA2, LShift = 0xA0, LWin = 0x5B, Esc = 0x1B, Enter = 0x0D, Slash = 0xBF, VolumeUp = 0xAF;

    private readonly ShortcutRecorder _recorder = new();

    private string? Type(params int[] keys)
    {
        string? result = null;
        foreach (var key in keys) result ??= _recorder.Key(key, down: true).Result;
        foreach (var key in keys.Reverse()) result ??= _recorder.Key(key, down: false).Result;
        return result;
    }

    [Theory]
    [InlineData("Ctrl+Shift+Esc", new[] { LCtrl, LShift, Esc })]
    [InlineData("Win+D", new[] { LWin, (int)'D' })]
    [InlineData("Ctrl+Slash", new[] { LCtrl, Slash })]
    [InlineData("F5", new[] { 0x74 })]
    [InlineData("Win", new[] { LWin })]
    public void Records_what_was_pressed(string expected, int[] keys)
    {
        Assert.Equal(expected, Type(keys));
        Assert.NotNull(Keys.Parse(expected));
    }

    [Fact]
    public void Waits_until_every_key_is_released()
    {
        Assert.Null(_recorder.Key(LCtrl, true).Result);
        Assert.Null(_recorder.Key('T', true).Result);
        Assert.Null(_recorder.Key('T', false).Result);
        Assert.Equal("Ctrl+T", _recorder.Key(LCtrl, false).Result);
    }

    [Fact]
    public void Escape_alone_cancels() => Assert.Equal("", Type(Esc));

    [Fact]
    public void A_key_it_cannot_name_is_ignored() => Assert.Null(Type(VolumeUp));

    [Fact]
    public void The_release_of_a_key_pressed_before_recording_passes_through() =>
        Assert.Equal((false, (string?)null), _recorder.Key(Enter, down: false));
}
