using PipGame.Core;

namespace PipGame.World;

/// <summary>
/// The completion tracker: what there is to find and how much of it Pip has, for the pack's Progress page
/// and the title screen's save summary. Heart Pieces, glimmer shells, Old Song verses, side quests, charms
/// and the dungeons' maps and compasses, each counted from the save's flags, and all but quests and charms
/// broken down by the land they're found in (the Vault of Seasons on a row of its own). The collect
/// script checks these lists against what is really out in the world.
/// </summary>
public static class Completion
{
    /// <summary>A Heart Piece: the row it's found or earned in, and the flag set once Pip has it.</summary>
    public sealed record Piece(string Row, string Flag, bool FromQuest = false);

    /// <summary>
    /// All twenty-one Heart Pieces. Out in the world a pickup sets "got:" and its id and a chest "chest:" and
    /// its id; a quest's piece counts where the quest is done. Fen's piece is the marsh's old one, so its flag
    /// is "got:hp_marsh" whichever way an older save came by it.
    /// </summary>
    public static readonly Piece[] HeartPieces =
    {
        new("overworld", "got:hp_nook"), new("overworld", "got:hp_vpond"), new("overworld", "got:hp_deeppond"), new("overworld", "got:hp_pond"),
        new("overworld", "q:lure:done", true),
        new("frostpeak", "got:hp_lake"), new("frostpeak", "got:hp_crevasse"), new("frostpeak", "got:hp_spring"), new("frostpeak", "got:hp_drift"),
        new("frostpeak", "q:lily:done", true), new("frostpeak", "q:purse:done", true),
        new("cinder", "got:hp_lava"), new("cinder", "got:hp_lavaring"),
        new("cinder", "q:pick:done", true),
        new("galeisles", "chest:gi_islet"), new("galeisles", "chest:gi_hook"),
        new("galeisles", "q:kite:done", true),
        new("mossbrook", "chest:s_heart"),
        new("mossbrook", "got:hp_marsh", true), new("mossbrook", "q:petal:done", true),
        new("vault", "got:hp_orchard"),
    };

    /// <summary>The dungeons with a map and a compass to find (<see cref="Map.MapChest"/>).</summary>
    public static readonly string[] MapDungeons = { "dungeon", "burrow", "icetemple", "emberkeep", "windspire", "sanctum" };

    /// <summary>The tracker's rows: the five lands, then the Vault of Seasons.</summary>
    public static readonly string[] Rows = { "overworld", "frostpeak", "cinder", "galeisles", "mossbrook", "vault" };

    public static string RowName(string row) => row switch
    {
        "overworld" => "Whisperwind Meadow",
        "frostpeak" => "Frostpeak Pass",
        "cinder" => "Cinder Peak",
        "galeisles" => "The Gale Isles",
        "mossbrook" => "Mossbrook Vale",
        _ => "Vault of Seasons",
    };

    /// <summary>The row a map's finds count in: the land it's in or under, the Vault on its own.</summary>
    public static string RowOf(string map) => map == "vault" ? "vault" : Maps.LandOf(map);

    /// <summary>Whether Pip has been to a row's place yet; until then the page names it "???".</summary>
    public static bool Known(SaveData s, string row) => row == "vault" ? s.Has("visited_vault") : s.Explored.ContainsKey(row);

    public readonly record struct Count(int Found, int Total)
    {
        public bool Complete => Total > 0 && Found >= Total;
        public static Count operator +(Count a, Count b) => new(a.Found + b.Found, a.Total + b.Total);
    }

    private static Count Of<T>(IEnumerable<T> things, Func<T, bool> found)
    {
        int n = 0, f = 0;
        foreach (var t in things) { n++; if (found(t)) f++; }
        return new Count(f, n);
    }

    public static Count Hearts(SaveData s, string row = null) => Of(HeartPieces.Where(p => row == null || p.Row == row), p => s.Has(p.Flag));
    public static Count ShellCount(SaveData s, string row = null) => Of(Shells.All.Where(x => row == null || RowOf(x.Map) == row), x => s.Has("got:shell_" + x.Id));
    public static Count Verses(SaveData s, string row = null) => Of(Story.Stones.Where(x => row == null || RowOf(x.Map) == row), x => Story.HasVerse(s, x.Verse));

    /// <summary>Maps and compasses: two to find in each dungeon that has them.</summary>
    public static Count MapsAndCompasses(SaveData s, string row = null) =>
        Of(MapDungeons.Where(d => row == null || RowOf(d) == row).SelectMany(d => new[] { "map:" + d, "compass:" + d }), s.Has);

    public static Count QuestCount(SaveData s) => Of(Quests.All(s), q => q.Done);
    public static Count Charms(SaveData s) => Of(SaveData.Charms, s.HasCharm);

    /// <summary>Everything together.</summary>
    public static Count All(SaveData s) => Hearts(s) + ShellCount(s) + Verses(s) + MapsAndCompasses(s) + QuestCount(s) + Charms(s);

    /// <summary>How much of the game is found, as a whole percentage; 100 only once every last thing is.</summary>
    public static int Percent(SaveData s)
    {
        var a = All(s);
        if (a.Complete) return 100;
        return Math.Min(99, a.Found * 100 / a.Total);
    }
}
