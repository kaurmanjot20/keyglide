using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class AutostartTests
{
    [Theory]
    [InlineData(null, false)]                  // never touched in Task Manager
    [InlineData(new byte[] { 2, 0, 0 }, false)] // switched on there
    [InlineData(new byte[] { 3, 0, 0 }, true)]  // switched off there
    public void Knows_when_Task_Manager_has_switched_the_entry_off(byte[]? approval, bool off) =>
        Assert.Equal(off, Autostart.SwitchedOffByWindows(approval));
}
