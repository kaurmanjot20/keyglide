using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class StartMenuTests
{
    [Fact]
    public void Finds_an_app_by_its_start_menu_name()
    {
        var root = Directory.CreateTempSubdirectory("keyglide-menu-").FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "Music")).FullName;
        var link = Path.Combine(folder, "Spotify.lnk");
        File.WriteAllText(link, "");

        Assert.Equal(link, Actions.FindInStartMenu("spotify", [root]));
        Assert.Null(Actions.FindInStartMenu("spot", [root]));
        Assert.Null(Actions.FindInStartMenu("*", [root]));
    }
}
