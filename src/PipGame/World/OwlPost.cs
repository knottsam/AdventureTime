using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Old Pell's owl post: a perch in each land, near where Pip arrives. Using one marks it found; once Pell
/// has told Pip about his owls (or Pip is past chapter two), any found perch flies him to any other.
/// </summary>
public static class OwlPost
{
    /// <summary>Each land's perch, by tile; Pip lands on the tile south of it, facing north.</summary>
    public static readonly (string Land, Point Tile, string Name)[] Perches =
    {
        ("overworld", new Point(20, 33), "Bramblewick"),
        ("frostpeak", new Point(8, 27), "Frostpeak Pass"),
        ("cinder", new Point(36, 23), "Cinder Peak"),
        ("galeisles", new Point(28, 34), "The Gale Isles"),
        ("mossbrook", new Point(30, 4), "Mossbrook Vale"),
    };

    /// <summary>Set when Pell first tells Pip about his owls.</summary>
    public const string KnownFlag = "owl_post";
    public static string FoundFlag(string land) => "perch:" + land;

    /// <summary>Whether the owls will carry Pip: Pell has told him, or (in a save from before the perches) he's past Frostpeak.</summary>
    public static bool Known(SaveData s) => s.Has(KnownFlag) || s.Chapter >= 3;

    public static Vector2 PerchPos(string land) => Perches.First(p => p.Land == land).Tile.ToVector2() + new Vector2(0.5f, 0.5f);
    public static Vector2 Landing(string land) => PerchPos(land) + new Vector2(0, 1);
    public static string Name(string land) => Perches.First(p => p.Land == land).Name;

    /// <summary>Adds a land's perch as its map is built.</summary>
    public static void Place(MapDef def)
    {
        foreach (var p in Perches)
            if (p.Land == def.Map.Name)
                def.Entities.Add(new OwlPerch(p.Land, PerchPos(p.Land)));
    }

    /// <summary>What Pell adds the first time Pip talks to him.</summary>
    public static readonly string[] PellLines =
    {
        "Hoo, one more thing. My owls roost on old perches all over these lands, one perch in each.",
        "Stop at a perch and they'll know you've been. Then any perch you've found will fly you to any other.",
        "There's one just up the trail from where you came in. Hoo! Saves the knees.",
    };
}
