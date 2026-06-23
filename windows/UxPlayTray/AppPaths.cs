using System.IO;
using System.Text.Json;

namespace CyCast;

public sealed class AppSettings
{
    public string ServerName { get; set; } = Environment.MachineName;
    public bool AutoStartServer { get; set; } = true;
    public string? Msys2Ucrt64Bin { get; set; }
    public int HlsPlayerVersion { get; set; } = 3;
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static AppSettings Current { get; private set; } = Load();

    public static void Save(AppSettings settings)
    {
        Current = settings;
        File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(settings, JsonOptions));
    }

    private static AppSettings Load()
    {
        try
        {
            if (!File.Exists(AppPaths.SettingsFile))
            {
                return new AppSettings();
            }

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile)) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }
}

public static class AppPaths
{
    public static string DataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CyCast");

    public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");

    public static string ServerLogFile => Path.Combine(DataDirectory, "server.log");

    public static string AppDirectory => AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    public static string UxPlayExecutable => Path.Combine(AppDirectory, "uxplay-server.exe");

    public static string ResolveMsys2Root()
    {
        var bin = ResolveMsys2Bin();
        if (string.IsNullOrEmpty(bin))
        {
            return string.Empty;
        }

        return Directory.GetParent(bin)?.FullName ?? string.Empty;
    }

    public static string ResolveMsys2Bin()
    {
        var configured = SettingsStore.Current.Msys2Ucrt64Bin;
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
        {
            return configured;
        }

        var candidates = new[]
        {
            @"C:\msys64\ucrt64\bin",
            @"C:\msys64\mingw64\bin",
        };

        foreach (var candidate in candidates)
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return string.Empty;
    }
}
