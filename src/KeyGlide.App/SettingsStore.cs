using System.IO;
using KeyGlide.Core;

namespace KeyGlide.App;

/// <summary>The settings in memory and in %APPDATA%\KeyGlide\config.json.</summary>
public sealed class SettingsStore
{
    private static readonly string ConfigFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyGlide", "config.json");

    public Config Config { get; private set; }

    /// <summary>Set when the file could not be read or written.</summary>
    public string Problem { get; private set; } = "";

    public event Action? Changed;

    public SettingsStore() => Config = Load();

    public void Update(Config config)
    {
        Config = config;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigFile)!);
            File.WriteAllText(ConfigFile + ".tmp", config.ToJson());
            File.Move(ConfigFile + ".tmp", ConfigFile, overwrite: true);
            Problem = "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = $"Could not save settings: {e.Message}";
        }
        Changed?.Invoke();
    }

    private Config Load()
    {
        try
        {
            return File.Exists(ConfigFile) ? Config.Parse(File.ReadAllText(ConfigFile)) : Config.Default;
        }
        catch (InvalidDataException e)
        {
            // Keep the unreadable file so that nothing the user set up is lost.
            File.Copy(ConfigFile, ConfigFile + ".bad", overwrite: true);
            Problem = $"{e.Message} Using the defaults; the old file is kept as config.json.bad.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = $"Could not read settings: {e.Message}";
        }
        return Config.Default;
    }
}
