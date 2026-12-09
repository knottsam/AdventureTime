using System.Text.Json;

namespace PipGame.Core;

/// <summary>Player preferences, kept separate from the save slot.</summary>
public sealed class Settings
{
    public float MusicVolume { get; set; } = 0.55f;
    public float SfxVolume { get; set; } = 0.8f;
    public bool Rumble { get; set; } = true;

    private static string PathFor => System.IO.Path.Combine(SaveData.SaveDir, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(PathFor)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFor)) ?? new Settings();
        }
        catch
        {
            // fall back to defaults
        }
        return new Settings();
    }

    public void Write()
    {
        try
        {
            Directory.CreateDirectory(SaveData.SaveDir);
            File.WriteAllText(PathFor, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // not fatal
        }
    }
}
