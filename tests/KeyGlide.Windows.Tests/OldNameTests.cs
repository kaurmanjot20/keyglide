using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class OldNameTests
{
    private static string AppData() => Directory.CreateTempSubdirectory("keyglide-rename-").FullName;

    private static string Write(string appData, string app, string text)
    {
        Directory.CreateDirectory(Path.Combine(appData, app));
        var file = Path.Combine(appData, app, "config.json");
        File.WriteAllText(file, text);
        return file;
    }

    [Fact]
    public void Settings_saved_under_the_old_name_are_copied_and_the_old_file_is_kept()
    {
        var appData = AppData();
        var old = Write(appData, "PadKey", "mine");

        OldName.CopySettings(appData);

        Assert.Equal("mine", File.ReadAllText(Path.Combine(appData, "KeyGlide", "config.json")));
        Assert.True(File.Exists(old));
    }

    [Fact]
    public void Settings_already_saved_under_the_new_name_are_left_alone()
    {
        var appData = AppData();
        Write(appData, "PadKey", "old");
        var current = Write(appData, "KeyGlide", "new");

        OldName.CopySettings(appData);

        Assert.Equal("new", File.ReadAllText(current));
    }
}
