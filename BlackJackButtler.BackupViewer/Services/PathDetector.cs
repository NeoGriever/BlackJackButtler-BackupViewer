using System;
using System.IO;
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using BlackJackButtler.BackupViewer.Models;

namespace BlackJackButtler.BackupViewer.Services;

public static class PathDetector
{
    private const string ConfigFileName = "BlackJackButtler.json";

    private static readonly string ViewerConfigPath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "ViewerConfig.json");

    public static string? AutoDetect()
    {
        // Try saved path first
        var saved = LoadSavedPath();
        if (saved != null && IsValidConfigFile(saved))
            return saved;

        // Platform-specific auto-detection
        var candidate = GetDefaultPath();

        if (IsValidConfigFile(candidate))
        {
            SavePath(candidate);
            return candidate;
        }

        return null;
    }

    public static string GetDefaultPath()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "XIVLauncher", "pluginConfigs", ConfigFileName);
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, ".xlcore", "pluginConfigs", ConfigFileName);
        }
    }

    public static bool IsValidConfigFile(string path)
    {
        return File.Exists(path)
            && Path.GetFileName(path).Equals(ConfigFileName, StringComparison.OrdinalIgnoreCase);
    }

    public static string DeriveDataDir(string configFilePath)
    {
        var dir = Path.GetDirectoryName(configFilePath)!;
        return Path.Combine(dir, "BlackJackButtler");
    }

    public static void SavePath(string path)
    {
        var config = new ViewerConfig { LastPluginConfigPath = path };
        var json = JsonConvert.SerializeObject(config, Formatting.Indented);
        File.WriteAllText(ViewerConfigPath, json);
    }

    private static string? LoadSavedPath()
    {
        if (!File.Exists(ViewerConfigPath))
            return null;

        try
        {
            var json = File.ReadAllText(ViewerConfigPath);
            var config = JsonConvert.DeserializeObject<ViewerConfig>(json);
            return config?.LastPluginConfigPath;
        }
        catch
        {
            return null;
        }
    }
}
