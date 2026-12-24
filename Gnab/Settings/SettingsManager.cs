using System.Text.Json;

namespace Gnab.Settings;

public static class SettingsManager
{
    public static string DefaultPath { get; } = Path.Combine(AppInfo.DataFolder, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Load(string path)
    {
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) is { } loaded)
            {
                loaded.RepairInvalidValues();
                return loaded;
            }
        }
        catch (Exception ex)
        {
            // Corrupt or unreadable settings file: fall back to defaults below.
            ErrorLog.Write(ex);
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Write beside the real file, then swap it in, so a crash or full disk midway leaves the old
        // settings intact instead of a truncated file.
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}
