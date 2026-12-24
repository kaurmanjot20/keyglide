using KeyGlide.Core;

namespace KeyGlide.Core.Tests;

public class KeysTests
{
    [Theory]
    [InlineData("Ctrl+C", new[] { 0x11, 0x43 })]
    [InlineData(" ctrl + shift + esc ", new[] { 0x11, 0x10, 0x1B })]
    [InlineData("Win+Alt+7", new[] { 0x5B, 0x12, 0x37 })]
    [InlineData("F5", new[] { 0x74 })]
    [InlineData("F24", new[] { 0x87 })]
    [InlineData("Ctrl+Plus", new[] { 0x11, 0xBB })]
    public void Parses_shortcuts(string text, int[] keys) => Assert.Equal(keys, Keys.Parse(text));

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Banana")]
    [InlineData("F25")]
    public void Rejects_what_it_does_not_understand(string text) => Assert.Null(Keys.Parse(text));

    [Fact]
    public void Every_action_is_a_chord_or_handled_separately()
    {
        ActionKind[] separate = [ActionKind.Lock, ActionKind.Sleep, ActionKind.Open, ActionKind.Shortcut, ActionKind.TypeText];

        foreach (var action in Enum.GetValues<ActionKind>())
            Assert.Equal(!separate.Contains(action), Keys.ChordFor(action) is not null);
    }
}
