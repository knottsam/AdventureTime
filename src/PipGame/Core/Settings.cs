using System.Text.Json;

namespace PipGame.Core;

/// <summary>Player preferences, kept separate from the save slot.</summary>
public sealed class Settings
{
    public float MusicVolume { get; set; } = 0.55f;
    public float SfxVolume { get; set; } = 0.8f;
    public bool Rumble { get; set; } = true;
    /// <summary>Action name to key names (see <see cref="Bindings"/>).</summary>
    public Dictionary<string, List<string>> KeyBindings { get; set; } = Bindings.DefaultKeys();
    /// <summary>Action name to gamepad button names (see <see cref="Bindings"/>).</summary>
    public Dictionary<string, List<string>> PadBindings { get; set; } = Bindings.DefaultPad();

    private static string PathFor => System.IO.Path.Combine(SaveData.SaveDir, "settings.json");

    public static Settings Load()
    {
        var s = new Settings();
        try
        {
            if (File.Exists(PathFor)) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFor)) ?? new Settings();
        }
        catch
        {
            // fall back to defaults
        }
        s.KeyBindings ??= new();
        s.PadBindings ??= new();
        Bindings.Complete(s.KeyBindings, Bindings.DefaultKeys());
        Bindings.Complete(s.PadBindings, Bindings.DefaultPad());
        return s;
    }

    public void ResetBindings()
    {
        KeyBindings = Bindings.DefaultKeys();
        PadBindings = Bindings.DefaultPad();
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
