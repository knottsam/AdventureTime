using System.Text.Json;

namespace PipGame.Core;

/// <summary>Everything that persists between sessions. Saved as JSON in the user's app-data folder.</summary>
public sealed class SaveData
{
    public int MaxHp { get; set; } = 6;       // in half hearts (6 = 3 hearts)
    /// <summary>The most life Pip can ever have, in half hearts: 18 hearts (3 to start, 10 containers, 20 pieces), one row on the HUD.</summary>
    public const int HpCap = 36;
    public int Hp { get; set; } = 6;
    public int Gems { get; set; }
    public int Arrows { get; set; }
    public int MaxArrows { get; set; } = 30;
    public bool HasSword { get; set; }
    public bool HasShield { get; set; }
    public bool HasBow { get; set; }
    public bool HasHookshot { get; set; }
    public bool HasBombs { get; set; }
    public bool HasFan { get; set; }            // the Gale Fan (chapter four)
    public bool HasFeather { get; set; }        // the Jump Feather (Rootwood Burrow, Mossbrook Vale): worn, not held; Pip jumps with the Jump button
    public bool HasFlippers { get; set; }       // Ottilie's Flippers (chapter five): Pip can swim in deep water
    /// <summary>The charm Pip is wearing ("" for none). Charms are found in the small caves, one in each land; one is worn at a time.</summary>
    public string Charm { get; set; } = "";
    /// <summary>Every charm, in the order the pack lists them.</summary>
    public static readonly string[] Charms = { "clover", "swift", "whirl", "cloud", "lodestone", "hearty", "guard" };
    public bool HasCharm(string c) => Has("charm:" + c);
    [System.Text.Json.Serialization.JsonIgnore] public bool AnyCharm => Charms.Any(HasCharm);
    public bool Wearing(string c) => Charm == c;
    public int Bombs { get; set; }
    public int MaxBombs { get; set; } = 20;
    public int HeartPieces { get; set; }
    /// <summary>Healing Tonics in the pack: one is drunk automatically instead of falling. Mira sells them; there's room for MaxTonics.</summary>
    public int Tonics { get; set; }
    /// <summary>Tonic bottles Pip owns: one from the start, two once Marlo gives Pip a spare bottle for ten glimmer shells.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int MaxTonics => Has("shells:10") ? 2 : 1;
    /// <summary>Saves from before tonics were counted stored a yes or no; reading one gives the tonic back.</summary>
    public bool HasTonic { get => Tonics > 0; set { if (value && Tonics == 0) Tonics = 1; } }
    /// <summary>Glimmer shells picked up (see World.Shells).</summary>
    public int Shells { get; set; }
    /// <summary>How far along the Reedholm trading chain Pip is (see Quests.Trades): 0 not started, Quests.Trades.Length when done.</summary>
    public int TradeStep { get; set; }
    /// <summary>The Golden Shell (Marlo's reward for all thirty shells) doubles every gem.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int GemMultiplier => Has("shells:30") ? 2 : 1;
    /// <summary>Dagny forged the Ember Blade (chapter three side quest): the sword does one more damage to ordinary foes.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool HasBlade => Has("q:blade:done");
    public const int BladeCost = 100;
    public string Equipped { get; set; } = "bow";
    public Dictionary<string, int> KeyRing { get; set; } = new();
    public int Chapter { get; set; } = 1;

    // Version 1 saves stored the first dungeon's keys here; they're moved into KeyRing on load.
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

    public int Keys(string map) => KeyRing.TryGetValue(map, out var n) ? n : 0;
    public void AddKeys(string map, int n) => KeyRing[map] = Math.Max(0, Keys(map) + n);
    public bool HasBigKey(string map) => Has("bigkey:" + map);

    /// <summary>The items Pip owns, in swap order.</summary>
    public List<string> OwnedItems
    {
        get
        {
            var l = new List<string>();
            if (HasBow) l.Add("bow");
            if (HasHookshot) l.Add("hookshot");
            if (HasBombs) l.Add("bombs");
            if (HasFan) l.Add("fan");
            return l;
        }
    }

    /// <summary>The item the K / Y button uses, if Pip owns it.</summary>
    public string ActiveItem
    {
        get
        {
            var owned = OwnedItems;
            if (owned.Count == 0) return null;
            return owned.Contains(Equipped) ? Equipped : owned[0];
        }
    }

    public void CycleItem()
    {
        var owned = OwnedItems;
        if (owned.Count < 2) return;
        int i = owned.IndexOf(ActiveItem);
        Equipped = owned[(i + 1) % owned.Count];
    }

    /// <summary>
    /// What Pip has seen of each land, for the pack's map page: one character per block of
    /// <see cref="ExploreBlock"/> tiles, row by row, '1' seen and '0' not. "*" is a land seen whole.
    /// </summary>
    public Dictionary<string, string> Explored { get; set; } = new();
    public const int ExploreBlock = 4;

    public bool IsExplored(string map, int bx, int by, int blocksW) =>
        Fitted(map, blocksW) is { } s && (s == "*" || (bx >= 0 && by >= 0 && bx < blocksW && by * blocksW + bx < s.Length && s[by * blocksW + bx] == '1'));

    /// <summary>
    /// A land's record, laid out again for its new width if the land has grown since it was written.
    /// Lands only grow east and south (<see cref="World.Maps.FormerSizes"/>), so each block seen keeps
    /// its place; the rows added to the south are filled in by <see cref="Explore"/>.
    /// </summary>
    private string Fitted(string map, int blocksW)
    {
        if (!Explored.TryGetValue(map, out var s) || s == "*") return s;
        foreach (var (w, h) in World.Maps.FormerSizes.GetValueOrDefault(map, Array.Empty<(int, int)>()))
        {
            int ow = (w + ExploreBlock - 1) / ExploreBlock, oh = (h + ExploreBlock - 1) / ExploreBlock;
            if (ow == blocksW || ow * oh != s.Length) continue;
            var c = new char[blocksW * oh];
            Array.Fill(c, '0');
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                    c[y * blocksW + x] = s[y * ow + x];
            return Explored[map] = new string(c);
        }
        return s;
    }

    /// <summary>Marks a block of a land seen; true if it wasn't before.</summary>
    public bool Explore(string map, int bx, int by, int blocksW, int blocksH)
    {
        if (bx < 0 || by < 0 || bx >= blocksW || by >= blocksH) return false;
        var s = Fitted(map, blocksW);
        if (s == "*") return false;
        if (s != null && s.Length < blocksW * blocksH && s.Length % blocksW == 0) s += new string('0', blocksW * blocksH - s.Length); // grown southwards
        if (s == null || s.Length != blocksW * blocksH) s = new string('0', blocksW * blocksH); // a land that has changed shape some other way starts again
        int i = by * blocksW + bx;
        if (s[i] == '1') return false;
        var c = s.ToCharArray();
        c[i] = '1';
        Explored[map] = new string(c);
        return true;
    }

    private void Migrate()
    {
        // Saves from before the map page: a land whose dungeon or cave Pip has been in counts as seen whole.
        foreach (var (land, under) in World.Maps.Underground)
            if (!Explored.ContainsKey(land) && Flags.Any(f => under.Any(u => f.StartsWith($"room:{u}:"))))
                Explored[land] = "*";
        if (SmallKeys > 0) AddKeys("dungeon", SmallKeys);
        if (BigKey) Set("bigkey:dungeon");
        SmallKeys = 0;
        BigKey = false;
        // Games finished before chapter six existed carry on into it: that night, Corvin takes the stones.
        if (Has("got:tidestone") && Chapter < 6)
        {
            Chapter = 6;
            Set("chapter5_done");
            Set("stones_stolen");
            Cleared = false;
        }
        // Games finished before chapter five existed carry on into it.
        if (Has("got:galestone") && !Has("got:tidestone") && Chapter < 5)
        {
            Chapter = 5;
            Set("chapter4_done");
            Cleared = false;
        }
        // Games finished before chapter four existed carry on into it.
        if (Has("got:emberstone") && Chapter < 4)
        {
            Chapter = 4;
            Set("chapter3_done");
            Cleared = false;
        }
        if (Has("got:snowheart") && Chapter < 3)
        {
            Chapter = 3;
            Set("chapter2_done");
            Cleared = false;
        }
        if (Has("got:sunstone") && Chapter < 2)
        {
            Chapter = 2;
            Set("chapter1_done");
            Cleared = false;
        }
    }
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

    /// <summary>The save before the latest one, kept in case the latest is damaged.</summary>
    public static string BackupPath => SavePath + ".bak";

    public static bool Exists() => File.Exists(SavePath) || File.Exists(BackupPath);

    /// <summary>
    /// Saves safely: the new save is written to a temporary file first and then swapped in, with the
    /// old one kept as the backup, so a crash or power cut mid-save never leaves a half-written file.
    /// Returns false if the save couldn't be written.
    /// </summary>
    public bool Write()
    {
        string tmp = SavePath + ".tmp";
        try
        {
            Directory.CreateDirectory(SaveDir);
            SavedAt = DateTime.Now;
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            // A virus scanner often holds a just-written file open for a moment, which makes the swap
            // fail when saves come close together; try again briefly before giving up.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (File.Exists(SavePath)) File.Replace(tmp, SavePath, BackupPath);
                    else File.Move(tmp, SavePath);
                    return true;
                }
                catch (IOException) when (attempt < 10)
                {
                    Thread.Sleep(20);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Save failed: " + ex.Message);
            try { File.Delete(tmp); } catch { /* nothing more to do */ }
            return false;
        }
    }

    /// <summary>Loads the save, or the backup if the save is missing or damaged; null if neither loads.</summary>
    public static SaveData Read() => ReadFrom(SavePath) ?? ReadFrom(BackupPath);

    private static SaveData ReadFrom(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var d = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path));
            d?.Migrate();
            return d;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Load failed ({Path.GetFileName(path)}): " + ex.Message);
            return null;
        }
    }
}
