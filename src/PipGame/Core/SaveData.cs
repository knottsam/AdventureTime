using System.Text.Json;

namespace PipGame.Core;

/// <summary>Everything that persists between sessions. Saved as JSON in the user's app-data folder.</summary>
public sealed class SaveData
{
    public int MaxHp { get; set; } = 6;       // in half hearts (6 = 3 hearts)
    public int Hp { get; set; } = 6;
    public int Gems { get; set; }
    public int Arrows { get; set; }
    public int MaxArrows { get; set; } = 30;
    public bool HasSword { get; set; }
    public bool HasShield { get; set; }
    public bool HasBow { get; set; }
    public int SmallKeys { get; set; }
    public bool BigKey { get; set; }
    public bool Cleared { get; set; }
    public HashSet<string> Flags { get; set; } = new();
    public string Map { get; set; } = "overworld";
    public float X { get; set; } = -1;
    public float Z { get; set; } = -1;
    public double PlayTime { get; set; }
    public DateTime SavedAt { get; set; }

    public bool Has(string flag) => Flags.Contains(flag);
    public void Set(string flag) => Flags.Add(flag);

    public static string SaveDir
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("PIP_SAVE_DIR");
            if (!string.IsNullOrEmpty(env)) return env;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PipAndTheSunkenRuin");
        }
    }

    public static string SavePath => Path.Combine(SaveDir, "save1.json");

    public static bool Exists() => File.Exists(SavePath);

    public void Write()
    {
        try
        {
            Directory.CreateDirectory(SaveDir);
            SavedAt = DateTime.Now;
            File.WriteAllText(SavePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Console.WriteLine("Save failed: " + ex.Message);
        }
    }

    public static SaveData Read()
    {
        try
        {
            if (!Exists()) return null;
            return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception ex)
        {
            Console.WriteLine("Load failed: " + ex.Message);
            return null;
        }
    }
}
