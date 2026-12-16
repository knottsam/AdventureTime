using Microsoft.Xna.Framework;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The thirty glimmer shells hidden across every land: some in plain sight off the beaten path,
/// some under a bush, a pot, a leaf pile or a snowdrift, some only reached with the hookshot or the
/// Jump Feather. Marlo in Reedholm rewards Pip at 10, 20 and 30. Each shell is a permanent pickup
/// with the id "shell_" + its id; they're placed after a map is built, so they never change its scatter.
/// </summary>
public static class Shells
{
    public const int Total = 30;

    /// <summary>What hides a shell. Mill: nothing is placed; it drops out of Bramble Farm's windmill once the Gale Fan turns its sails (Farm.cs).</summary>
    public enum Cover { None, Bush, Pot, Leaves, Snow, Mill }

    public sealed record Spot(string Map, string Id, int X, int Y, Cover Cover = Cover.None)
    {
        public Vector2 Pos => new(X + 0.5f, Y + 0.5f);
    }

    public static readonly Spot[] All =
    {
        // Whisperwind Meadow
        new("orchard", "ow_west", 3, 22, Cover.Bush),         // the Old Orchard's south-west corner
        new("overworld", "ow_hollow", 13, 2, Cover.Bush),     // a corner of the ruin hollow
        new("overworld", "ow_glade", 43, 14),                 // a glade in the north-east woods, past a cracked boulder
        new("overworld", "ow_gap", 62, 40, Cover.Mill),       // shaken out of Bramble Farm's windmill (fan)
        new("overworld", "ow_corner", 64, 23, Cover.Bush),    // behind the barn at Bramble Farm
        new("overworld", "ow_leaves", 45, 30, Cover.Leaves),  // the east edge, under leaves (fan or bomb)
        // Frostpeak Pass
        new("frostpeak", "fp_crack", 28, 34),                 // inside the crack (jump)
        new("frostpeak", "fp_drift", 40, 2, Cover.Snow),      // the north-east corner, under snow
        new("upperslopes", "fp_ledge", 6, 8),               // the island in the Floe Tarn (jump, or swim)
        new("upperslopes", "fp_corner", 32, 5),              // the hollow behind the snow cornice on the ridge (fan)
        // Cinder Peak
        new("cinder", "cp_ring", 23, 34),                     // the rock inside the lava ring (jump)
        new("cinder", "cp_pot", 10, 47),                      // the islet in the hot pool below the lower camp (Flippers)
        new("cinder", "cp_pool", 12, 26),                     // the island in the south-west lava
        new("cinder", "cp_vault", 39, 51),                    // the ash nook by the lower camp (Gale Fan)
        // the Gale Isles
        new("galeisles", "gi_rock", 32, 36),                  // the little rock east of Landing Isle (jump)
        new("whale", "gi_north", 6, 11),                     // the cloud-whale's tail (moved here; the whale comes with two pieces of the lens)
        new("galeisles", "gi_east", 43, 13),                  // the hookshot islet in the north-east
        new("galeisles", "gi_west", 60, 11, Cover.Leaves),    // the lighthouse isle, under leaves (moved here)
        // Mossbrook Vale
        new("mossbrook", "mv_ford", 9, 15),                   // the ford's stepping stone (jump)
        new("mirewood", "mv_islet", 26, 22),                  // the Mirewood's islet off the boardwalk spur (jump; moved from the moonpetal islet)
        new("mossbrook", "mv_pond", 38, 3),                   // the grotto island (hookshot)
        new("mossbrook", "mv_village", 24, 29, Cover.Bush),   // behind Reedholm
        new("mossbrook", "mv_leaves", 45, 36, Cover.Leaves),  // the south-east corner, under leaves
        // the Rootwood Burrow
        new("burrow", "rb_pillar", 9, 18),                    // a pillar among the holes (jump)
        new("burrow", "rb_corner", 46, 1, Cover.Pot),         // a pot in the north-east room
        // the small caves
        new("foxglove", "c_foxglove", 1, 1, Cover.Pot),
        new("icicle", "c_icicle", 1, 1, Cover.Snow),
        new("smoke", "c_smoke", 23, 6),                       // between two lava channels (jump)
        new("gust", "c_gust", 1, 9, Cover.Leaves),
        new("glowworm", "c_glowworm", 1, 1, Cover.Pot),
    };

    /// <summary>Adds the shells (and whatever hides them) that belong in this map.</summary>
    public static void Place(MapDef def)
    {
        foreach (var s in All)
        {
            if (s.Map != def.Map.Name) continue;
            if (s.Cover == Cover.Mill) continue;
            def.Entities.Add(new Pickup(ItemKind.Shell, s.Pos, "shell_" + s.Id));
            switch (s.Cover)
            {
                case Cover.Bush: def.Entities.Add(new Breakable(s.Pos, false)); break;
                case Cover.Pot: def.Entities.Add(new Breakable(s.Pos, true)); break;
                case Cover.Leaves: def.Entities.Add(new LeafPile(s.Pos, null, "shell_" + s.Id)); break;
                case Cover.Snow: def.Entities.Add(new LeafPile(s.Pos, null, "shell_" + s.Id) { Snow = true }); break;
            }
        }
    }
}
