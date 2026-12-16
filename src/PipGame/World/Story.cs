using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The story thread that runs under the chapters. The Old Song, carved verse by verse on twelve stones,
/// one in every dungeon and the rest hidden out in the lands: its early verses tell of the stones and the
/// year, its last ones of a young crow who called for the seasons and was never answered. Read, a verse
/// sets "verse:N" and shows on the pack's Old Song page in the song's order; all twelve open the quiet
/// room in the Vault of Seasons (<see cref="Vault.MemoryRoom"/>). And glimpses of Corvin before his
/// chapter and after it: a crow on a pillar by the ruin's arch, black feathers by two beaten guardians, a crow by
/// Pell's camp and one over the flood, and a line each from Pell and Ottilie. Everything here is placed
/// after a map is built, like the shells, so it never changes a map's scatter.
/// </summary>
public static class Story
{
    public const int VerseCount = 12;

    /// <summary>The Old Song, verse by verse, in the song's order.</summary>
    public static readonly string[] Verses =
    {
        "Five stones were set beneath the hill\nto keep the year from standing still.",
        "The Sunstone woke the spring with light,\nand every field grew green and bright.",
        "The Emberstone brought summer round,\nwarm as bread on the baking ground.",
        "The Galestone blew the autumn in,\nto gold the leaves and fill the bin.",
        "The Snowheart laid the winter deep,\nand hushed the land and let it sleep.",
        "The Tidestone turned the wheel of rain,\nand brought the year around again.",
        "Beneath the ruin, in the dark,\nthe Vault keeps every season's mark.",
        "No one can call a season near;\neach comes in turn, and comes each year.",
        "There was a crow, so young and small,\nwho climbed the hill to make his call.",
        "He called for spring when snow lay deep;\nhe called for summer in his sleep.",
        "He called all winter, cold and grey,\nbut every season kept away.",
        "Nothing came when the young crow cried.\nRemember him, who called, and tried.",
    };

    public static string VerseFlag(int verse) => "verse:" + verse;
    public static bool HasVerse(SaveData s, int verse) => s.Has(VerseFlag(verse));
    public static int Found(SaveData s) => Enumerable.Range(1, VerseCount).Count(v => HasVerse(s, v));
    public static bool AllFound(SaveData s) => Found(s) == VerseCount;

    /// <summary>Set once the memory in the Vault's quiet room has played.</summary>
    public const string MemoryFlag = "v_memory";

    /// <summary>Where each verse's stone stands: its map, tile and a word on where for the tests.</summary>
    public sealed record Spot(int Verse, string Map, int X, int Y, string Where)
    {
        public Vector2 Pos => new(X + 0.5f, Y + 0.5f);
    }

    public static readonly Spot[] Stones =
    {
        new(1, "dungeon", 20, 37, "the Sunken Ruin's entrance hall, by the north wall"),
        new(2, "burrow", 28, 15, "the Rootwood Burrow"),
        new(3, "emberkeep", 17, 37, "Ember Keep's entrance hall, in its north-west corner"),
        new(4, "windspire", 17, 37, "the Windmill Spire's entrance hall, in its north-west corner"),
        new(5, "icetemple", 20, 37, "the Glacier Temple's entrance hall, by the north wall"),
        new(6, "sanctum", 28, 45, "the Mirewood Sanctum"),
        new(7, "overworld", 8, 49, "a nook in the meadow's south-west woods"),
        new(8, "frostpeak", 37, 2, "Frostpeak's north edge"),
        new(9, "cinder", 40, 5, "a high corner of Cinder Peak"),
        new(10, "galeisles", 62, 10, "the lighthouse isle"),
        new(11, "mossbrook", 7, 5, "inside a ring of rocks in Mossbrook's north-west"),
        new(12, "vault", 33, 21, "the Vault's Threshold, in its south-west corner"),
    };

    // the glimpses' flags
    public const string ArchCrow = "glimpse:arch", RuinFeather = "glimpse:ruin_feather", PassCrow = "glimpse:pass",
        PellAside = "glimpse:pell", SpireFeather = "glimpse:spire_feather", FloodCrow = "glimpse:flood", OttilieAside = "glimpse:ottilie";

    public static void Place(MapDef def)
    {
        foreach (var s in Stones)
            if (s.Map == def.Map.Name) def.Entities.Add(new SongStone(s.Verse, s.Pos));
        var e = def.Entities;
        switch (def.Map.Name)
        {
            case "overworld":
                // chapter one: a crow in a pointed hat, sat on a broken pillar by the ruin's arch, watching Pip come
                e.Add(new WatchingCrow(new Vector2(29.5f, 3.5f), 1.73f, ArchCrow, s => !s.Has("boss_defeated")));
                break;
            case "dungeon":
                // after Gravelmaw: a black feather by the dais, where someone watched the fight
                e.Add(new BlackFeather(new Vector2(27.5f, 4.5f), 0.7f, RuinFeather, s => s.Has("boss_defeated"),
                    "A long black feather lies by the dais, far too big for any bird in the meadow. It smells faintly of smoke.",
                    "Somebody was watching the fight. Pip tucks the feather away, and doesn't quite know why."));
                break;
            case "frostpeak":
                // chapter two: a crow on the snow below Pell's camp, by the way up from the meadow
                e.Add(new WatchingCrow(new Vector2(6.5f, 25.5f), 0, PassCrow, s => s.Chapter == 2));
                break;
            case "windspire":
                // after Stormwing, with Corvin beaten in chapter three: he's still about
                e.Add(new BlackFeather(new Vector2(26.5f, 8.5f), -0.4f, SpireFeather, s => s.Has("stormwing_defeated"),
                    "A black feather, caught against a gear. The same smoky smell as the one in the Sunken Ruin.",
                    "Whoever dropped it was up here after the owl fell, and in no hurry to leave."));
                break;
            case "mossbrook":
                // chapter five: a crow wheeling high over the flood by Reedholm
                e.Add(new WatchingCrow(new Vector2(22f, 16.4f), 1.4f, 2.4f, FloodCrow, s => s.Chapter == 5 && !s.Has("got:tidestone"), 4f));
                break;
        }
    }

    /// <summary>Adds an aside to an NPC's lines the first time they're spoken while <paramref name="when"/> holds.</summary>
    public static string[] WithAside(GameWorld w, string[] lines, bool when, string flag, string aside)
    {
        if (!when || w.Save.Has(flag)) return lines;
        w.Save.Set(flag);
        return lines.Append(aside).ToArray();
    }

    public const string PellLine = "Hoo. Funny thing: a crow came up the pass a while back. Hat like a candle snuffer. Asked if I knew the OLD SONG, the one about the five stones. Said he'd been looking for the verses for years.";
    public const string OttilieLine = "There's been a crow about since the water came up. Big black thing in a pointed hat, wheeling over the flood like he was looking for something. Gave me the shivers.";
}
