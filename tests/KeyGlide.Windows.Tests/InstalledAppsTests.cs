using KeyGlide.Windows;

namespace KeyGlide.Windows.Tests;

public class InstalledAppsTests
{
    [Fact]
    public void Lists_installed_apps_with_a_name_and_something_to_open()
    {
        var apps = InstalledApps.List();

        Assert.NotEmpty(apps);
        Assert.All(apps, app =>
        {
            Assert.NotEqual("", app.Name);
            Assert.StartsWith(InstalledApps.Prefix, app.Argument);
        });
    }

    [Fact]
    public void A_selected_app_is_opened_through_the_apps_folder() => Assert.Equal(
        ("explorer.exe", "\"shell:AppsFolder\\Some.App_x!App\""),
        InstalledApps.Command("shell:AppsFolder\\Some.App_x!App"));

    [Fact]
    public void An_app_known_by_its_file_is_started_directly()
    {
        var file = Path.GetTempFileName();

        Assert.Equal((file, ""), InstalledApps.Command(InstalledApps.Prefix + file));
    }

    [Fact]
    public void A_link_is_not_an_app() => Assert.Null(InstalledApps.Command("https://example.com"));
}
