namespace KeyGlide.Windows;

/// <summary>The apps in the Start menu, Store apps included, as Windows itself lists them.</summary>
public static class InstalledApps
{
    public const string Prefix = @"shell:AppsFolder\";

    public static IReadOnlyList<(string Name, string Argument)> List()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        var apps = new List<(string Name, string Argument)>();
        foreach (var item in shell.NameSpace("shell:AppsFolder").Items())
        {
            string name = item.Name, id = item.Path;
            // The folder also holds web links from installers, which are not apps.
            if (name.Length > 0 && !id.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                apps.Add((name, Prefix + id));
        }
        return [.. apps.DistinctBy(a => a.Name).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>How to start a selected app, or null if the argument is not one.</summary>
    public static (string File, string Arguments)? Command(string argument)
    {
        if (!argument.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var id = argument[Prefix.Length..];
        return Path.IsPathFullyQualified(id) && System.IO.File.Exists(id) ? (id, "") : ("explorer.exe", $"\"{argument}\"");
    }
}
