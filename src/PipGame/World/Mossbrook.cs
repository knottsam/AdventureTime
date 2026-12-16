using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Mossbrook Vale, south of Bramblewick: a river valley with the reed village of Reedholm, a marsh
/// of stepping stones and the Rootwood Burrow, a small cave dungeon where the Jump Feather is kept.
/// The south road opens once chapter one is done.
/// </summary>
public static class Mossbrook
{
    public static readonly Vector2 EntryPos = new(27.0f, 1.6f);
    public static readonly Vector2 BurrowExitPos = new(36.5f, 32.7f);
    public static readonly Vector2 BurrowEntryPos = new(24.0f, 22.4f);
    /// <summary>The marsh islet where the moonpetal grows (Hazel's quest).</summary>
    public static readonly Vector2 MoonpetalPos = new(39.5f, 21.5f);
    /// <summary>Where Pip comes out of the Mirewood Sanctum: on the ledge before its door.</summary>
    public static readonly Vector2 SanctumExitPos = new(43.0f, 26.6f);

    private static float Hash(int x, int y, int salt = 0)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ salt * 83492791);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

    private static void AddHouse(Map m, int ax, int ay, Mesh mesh)
    {
        m.Fill(ax - 1, ay - 1, ax + 1, ay + 1, Tile.Solid);
        m.AddProp(mesh, Matrix.CreateTranslation(ax + 0.5f, 0, ay + 0.5f));
    }

    // ================================================================== Mossbrook Vale
    public static MapDef Build()
    {
        var m = new Map("mossbrook", 48, 40, Tile.Grass)
        {
            Sky = new Color(150, 214, 240),
            Music = "mossbrook",
            DisplayName = "Mossbrook Vale",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // a rim of trees all round
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (x < 2 || x >= m.W - 2 || y < 1 || y >= m.H - 2)
                m[x, y] = Hash(x, y) < 0.5f ? Tile.Tree : Tile.Pine;

        // the road north to Bramblewick
        m.Fill(26, 0, 27, 13, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(26, 0, 2, 1), TargetMap = "overworld", TargetPos = Maps.SouthTrailPos, TargetFacing = MathHelper.Pi });
        E.Add(new SignPost(C(24, 3), "MOSSBROOK VALE\nSOUTH: Reedholm, and the old Rootwood Burrow."));

        // the brook, west to east, three tiles wide
        for (int x = 2; x <= 45; x++)
        {
            int wobble = (int)(MathF.Sin(x * 0.35f) * 1.1f);
            for (int y = 14 + wobble; y <= 16 + wobble; y++) m[x, y] = Tile.Water;
        }
        // a boardwalk bridge on the road, and a little jetty by the village
        for (int y = 11; y <= 19; y++)
            for (int x = 26; x <= 27; x++)
                if (m[x, y] == Tile.Water) m[x, y] = Tile.Boardwalk;
        // the old ford: one stepping stone in the middle of the brook, a jump either side of it
        m[9, 15] = Tile.Stone;

        // ---- Reedholm, on the south bank
        m.Fill(4, 19, 27, 20, Tile.Path);
        m.Fill(26, 17, 27, 34, Tile.Path);
        AddHouse(m, 8, 23, Models.ReedHouse);
        AddHouse(m, 16, 23, Models.ReedHouseAlt);
        AddHouse(m, 12, 28, Models.ReedHouse);
        m.Fill(8, 25, 8, 25, Tile.Path);
        m.Fill(16, 25, 16, 25, Tile.Path);
        m.Fill(12, 21, 12, 26, Tile.Path);
        foreach (var (bx, by) in new[] { (20, 22), (20, 23) })
        {
            m[bx, by] = Tile.Solid;
            m.AddProp(Models.Barrel, Matrix.CreateTranslation(bx + 0.5f, 0, by + 0.5f));
        }
        // Hazel's herb patch
        for (int x = 3; x <= 6; x++) m[x, 30] = Tile.Fence;
        foreach (var (hx, hy) in new[] { (4, 28), (5, 28), (4, 29), (5, 29) })
            m.AddProp(Models.GrassTuft, Matrix.CreateScale(1.4f) * Matrix.CreateTranslation(hx + 0.5f, 0, hy + 0.5f), new Color(150, 210, 110), false);
        E.Add(Ottilie(C(21, 18)));
        E.Add(Hazel(C(6, 26)));
        E.Add(Pim(C(13, 25) + new Vector2(0.4f, 0)));
        E.Add(Marlo(C(3, 22)));
        E.Add(new SignPost(C(23, 21), "REEDHOLM\nFerry, herbs and good company."));
        // the ferry stop: a jetty into the brook with Ottilie's punt, and Fen the kingfisher's hut on the bank beside it
        m.Fill(18, 16, 19, 16, Tile.Boardwalk);
        E.Add(new Ferry(Mirewood.ReedholmFerryPos, MathHelper.PiOver2, true));
        AddHouse(m, 15, 17, Models.FisherHut);
        E.Add(Mirewood.Fen(new Vector2(17.5f, 17.7f)));
        E.Add(new SignPost(C(21, 17), "REEDHOLM FERRY\nDown the brook to the Mirewood. Ask at the jetty."));
        foreach (var (px, py) in new[] { (18, 26), (19, 26), (10, 31) })
            E.Add(new Breakable(C(px, py), true));

        // ---- the marsh (south-east): stepping stones out to an islet where the moonpetal grows
        m.Fill(31, 19, 43, 28, Tile.Water);
        foreach (var (sx, sy) in new[] { (32, 24), (34, 24), (36, 24), (36, 22), (34, 26) })
            m[sx, sy] = Tile.Stone;
        m.Fill(38, 21, 39, 22, Tile.Grass);
        E.Add(new Pickup(ItemKind.GemRed, C(34, 26), "mv_stonegem"));
        E.Add(new Pickup(ItemKind.Moonpetal, MoonpetalPos, "moonpetal"));
        // a tuft of reeds in the open marsh, three tiles from every stone and bank: a swimmer's red gem (its heart piece,
        // "hp_marsh", is Fen's reward for the Mirewood's ferry lanterns now)
        m[33, 21] = Tile.Grass;
        E.Add(new Pickup(ItemKind.GemRed, C(33, 21), "mv_reedgem"));
        E.Add(new SignPost(C(29, 23), "THE MARSH\nThe frogs cross by the stones. Frogs are good at jumping."));

        // ---- the cliff and the burrow's mouth, with a hollow in front of it
        for (int x = 29; x <= 45; x++) { m[x, 30] = Tile.Cliff; m[x, 31] = Tile.Cliff; }
        foreach (int sx in new[] { 34, 35, 37, 38 }) m[sx, 31] = Tile.Solid;
        m[36, 31] = Tile.Path;
        m.AddProp(Models.CaveMouth, Matrix.CreateTranslation(36.5f, 0, 31.55f));
        m.Warps.Add(new Warp { Area = new Rectangle(36, 31, 1, 1), TargetMap = "burrow", TargetPos = BurrowEntryPos, TargetFacing = MathHelper.Pi });
        m.Fill(26, 33, 36, 34, Tile.Path);
        m.Fill(36, 32, 36, 34, Tile.Path);
        E.Add(new SignPost(C(33, 32), "THE ROOTWOOD BURROW\nOld Gulper's house. Mind the holes."));

        // ---- a cave in the north-west, sealed by a cracked boulder (bombs)
        for (int x = 3; x <= 8; x++) { m[x, 3] = Tile.Boulder; m[x, 7] = Tile.Boulder; }
        for (int y = 3; y <= 7; y++) { m[3, y] = Tile.Boulder; m[8, y] = Tile.Boulder; }
        m[5, 7] = Tile.Grass;
        E.Add(new CrackedWall("mv_nook", C(5, 7), false, true));
        E.Add(new Chest("mv_nook", C(5, 4), ItemKind.GemHoard));

        // ---- a pond in the north-east with an island, and the Glowworm Grotto in the rock behind it (hookshot)
        m.Fill(35, 3, 45, 8, Tile.Water);
        m.Fill(38, 3, 42, 4, Tile.Grass);
        m.Fill(43, 1, 45, 2, Tile.Solid);  // rock north of the pond, so swimmers find no way round it
        Caves.Mouth(m, "glowworm");
        E.Add(new HookPost(C(42, 3)));   // on the island: hook it from the bank
        E.Add(new HookPost(C(42, 10)));  // on the bank: hook it from the island
        E.Add(new SignPost(C(39, 10), "A cave on the island!\nIf only something could pull you across."));

        // ---- foes
        E.Add(new Slime(C(16, 6)));
        E.Add(new Slime(C(34, 8)));
        E.Add(new Slime(C(32, 35)));
        E.Add(new Goblin(C(33, 11))); // clear of the owl perch's landing at (30, 5)
        E.Add(new Goblin(C(20, 10)));
        E.Add(new Archer(C(12, 10)));
        E.Add(new Beetle(C(41, 34)));
        E.Add(new Bat(C(29, 26)));

        // ---- trees, willows and rocks on open grass, clear of paths, water and the special places
        var spawnTiles = new HashSet<Point>();
        foreach (var e in E)
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                spawnTiles.Add(new Point((int)e.Pos.X + dx, (int)e.Pos.Y + dy));
        for (int y = 2; y < m.H - 2; y++)
        for (int x = 2; x < m.W - 2; x++)
        {
            if (m[x, y] != Tile.Grass || spawnTiles.Contains(new Point(x, y))) continue;
            if (x >= 2 && x <= 23 && y >= 17 && y <= 32) continue;  // Reedholm
            if (x >= 28 && x <= 45 && y >= 17 && y <= 37) continue; // the marsh and the hollow
            if (x >= 2 && x <= 9 && y >= 2 && y <= 9) continue;     // the boulder cave
            if (x >= 33 && x <= 46 && y >= 1 && y <= 11) continue;   // the pond and the grotto
            bool near = false;
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (m[x + dx, y + dy] is Tile.Path or Tile.Water or Tile.Stone or Tile.Boardwalk) near = true;
            if (near) continue;
            float h = Hash(x, y, 5);
            if (h < 0.09f) m[x, y] = Tile.Tree;
            else if (h < 0.11f) m[x, y] = Tile.Boulder;
        }

        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var t = m[x, y];
            float s = 0.85f + Hash(x, y, 7) * 0.35f;
            float rot = Hash(x, y, 8) * MathHelper.TwoPi;
            var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f);
            if (t == Tile.Tree) m.AddProp(Hash(x, y, 9) < 0.4f ? Models.Willow : Models.Tree, at);
            else if (t == Tile.Pine) m.AddProp(Models.PineTree, at);
            else if (t == Tile.Boulder) m.AddProp(Models.Boulder, at);
            else if (t == Tile.Fence) m.AddProp(Models.Fence, Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
            else if (t == Tile.Grass)
            {
                bool shore = false;
                for (int d = 0; d < 4; d++)
                {
                    var (dx, dy) = Map.Dir4(d);
                    if (m[x + dx, y + dy] == Tile.Water) shore = true;
                }
                if (shore && Hash(x, y, 11) < 0.35f && !(x >= 44 && y >= 19 && y <= 28)) m.AddProp(Models.Reeds, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.3f + Hash(x, y, 12) * 0.4f, 0, y + 0.3f + Hash(x, y, 13) * 0.4f), null, false);
                else if (Hash(x, y, 14) < 0.05f && !(x >= 44 && y >= 19 && y <= 28)) // no flowers where the flood comes
                {
                    m[x, y] = Tile.Flowers;
                    var col = Hash(x, y, 2) < 0.5f ? new Color(190, 170, 255) : Color.White;
                    for (int k = 0; k < 3; k++)
                        m.AddProp(Models.Flower, Matrix.CreateTranslation(x + 0.2f + Hash(x, y, k + 10) * 0.6f, 0, y + 0.2f + Hash(x, y, k + 20) * 0.6f), col, false);
                }
            }
        }
        def.OnLoad = w =>
        {
            if (!w.Save.Has("got:galestone")) return;
            Flood(w.Map);
            w.RebuildStatic();
        };
        return def;
    }

    /// <summary>
    /// Chapter five: the brook has burst into the marsh, drowning its east bank, and the Mirewood Sanctum
    /// has risen out of the water with a ledge before its door. Only a swimmer gets there.
    /// </summary>
    internal static void Flood(Map m)
    {
        m.Fill(44, 19, 45, 28, Tile.Water);
        m.Fill(41, 21, 44, 25, Tile.Solid);
        m.Fill(42, 25, 43, 25, Tile.Path);
        m.Fill(41, 26, 44, 26, Tile.Grass);
        m.AddProp(Models.SanctumFront, Matrix.CreateTranslation(43.0f, 0, 23.5f));
        m.Warps.Add(new Warp { Area = new Rectangle(42, 25, 2, 1), TargetMap = "sanctum", TargetPos = Sanctum.EntryPos, TargetFacing = MathHelper.Pi });
    }

    // ================================================================== Reedholm's folk
    public static Npc Ottilie(Vector2 pos) => new("Ottilie", Models.Otter, pos, 0, w => Story.WithAside(w, OttilieLines(w), w.Save.Chapter == 5 && !w.Save.Has("got:tidestone"), Story.OttilieAside, Story.OttilieLine));

    private static string[] OttilieLines(GameWorld w)
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "The water's down, but look at it. Grey as an old heron. Everything is.", "Folk up the road say a crow took the stones. If anyone can fetch them back, it's you." };
        if (s.Has("got:tidestone"))
            return new[] { "The water's gone down and the ferry's running again. First fare's free, for you. Forever, actually." };
        if (s.HasFlippers)
            return new[]
            {
                "Swim out past the moonpetal rock and you'll find the temple's door on the near side. Mind the eels.",
                "My gran used to say there were crystals in there that rule the water. Hit one, and up it comes; hit it again, and down it goes.",
            };
        if (s.Has("gulper_defeated"))
            return new[]
            {
                "You went all the way down and gave old Gulper a telling-off? Ha! The burrow's been quiet as a pond at dawn since.",
                "He's not a bad sort, really. Just grumpy when he's woken. Like my husband.",
            };
        if (s.HasFeather)
            return new[]
            {
                "That feather! I remember the burrowers who used it. They'd hop the stepping stones like it was nothing.",
                "Gulper's down at the bottom of the burrow, past a locked door. When he lands, the whole floor ripples. Be in the air when it reaches you!",
            };
        if (s.Has("visited_burrow"))
            return new[]
            {
                "Been down the burrow, have you? Then you've seen the holes. The old burrowers kept a FEATHER for crossing them.",
                "Goblins moved into the big den on the east side last winter. If anything's guarding it, it'll be them.",
            };
        return new[]
        {
            "Well, a fox! Welcome to Reedholm. I'm Ottilie. I run the ferry, when the brook's not running me.",
            "The spring flood came right up to the doorsteps this year. Took a week to go down.",
            "If you're the exploring sort, the Rootwood Burrow is in the cliff past the marsh. Old Gulper the toad lives at the bottom. Mind your toes.",
        };
    }

    public static Npc Hazel(Vector2 pos) => new("Hazel", Models.Hedgehog, pos, 0, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "My herbs have all gone grey. Not wilted, mind. Just... grey. It isn't natural, Pip.", "Take a tonic or two wherever you're going. You look like you're going somewhere." };
        if (s.Has("got:galestone") && !s.Has("got:tidestone"))
            return new[] { "All this rain! My herb patch is half under water. The mint loves it. The feverfew does not.", "If you go out to that old sanctum, take a tonic or two. Water that rises on its own is up to no good." };
        if (s.Has("got:tidestone") && s.Has("q:petal:done"))
            return new[] { "The water's gone down and my herbs are standing up again. And my moonpetal tea is the talk of the vale. Thank you, Pip." };
        if (s.Has("q:petal:done"))
            return new[] { "My moonpetal tea is the talk of the vale! Sleep like a dormouse, everyone says. Thank you, Pip." };
        return new[]
        {
            "Feverfew, nettle, a pinch of mint... oh! Hello, dear. I'm Hazel. Mind the herbs.",
            "If you ever cut yourself on an adventure, come and see me. Or Mira up the road. Her tonic's nearly as good as mine.",
        };
    });

    /// <summary>Marlo, an old tortoise who collects glimmer shells; Quests.ShellTalk hands out his rewards.</summary>
    public static Npc Marlo(Vector2 pos) => new("Marlo", Models.Tortoise, pos, MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (s.Has("shells:30"))
            return new[] { "Thirty glimmer shells, all in a row on my shelf. I count them every morning. Thank you, Pip." };
        var lines = new List<string>();
        if (Vault.ColourGone(s))
            lines.Add("Even my glimmer shells have lost their shine. I've seen strange times, Pip, but never a grey one.");
        if (s.Has("got:galestone") && !s.Has("got:tidestone"))
            lines.Add("A flood! I've seen four in my time, and this is the wettest. Good weather for shells, mind. The water turns them up.");
        lines.AddRange(new[]
        {
            $"You've found {s.Shells} of the {Shells.Total} glimmer shells. Bring me ten, twenty, all thirty, and see what this old tortoise has tucked away.",
            "They hide in all sorts of places. Under bushes, in pots, beneath leaves and snow, on rocks you have to jump or pull yourself to.",
        });
        return lines.ToArray();
    });

    public static Npc Pim(Vector2 pos) => new("Pim", Models.Beaver, pos, 0, w =>
    {
        var s = w.Save;
        if (s.HasFeather)
        {
            var tips = new List<string> { "Whoa, the JUMP FEATHER! Can I... no? Okay. Here's what I know, then." };
            if (!s.Has("got:hp_vpond")) tips.Add("My cousin in Bramblewick says there's something shiny on the little rock in the middle of the frog's pond. Hop on over!");
            if (!s.Has("got:hp_crevasse")) tips.Add("Up at Frostpeak, south of the frozen lake, there's a snowy patch ringed by a crack in the ice. Grown-ups say nobody's ever stood on it.");
            if (!s.Has("got:hp_lavaring")) tips.Add("And on Cinder Peak there's a rock in a ring of lava, south of the middle. Dagny says it's too hot to look at for long.");
            if (!s.Has("chest:gi_jump")) tips.Add("Oh, and if you ever get up to the sky islands, look east of where you land. Something's sitting on a little rock out there.");
            if (tips.Count == 1) tips.Add("You've found everything I know about! You're the best jumper in the vale. After me.");
            return tips.ToArray();
        }
        return new[]
        {
            "I'm Pim! I'm going to be the best explorer in Mossbrook. I went in the burrow once. Right up to the second hole.",
            "There's a whole den of goblins on the east side, and a great big chest. I bet there's treasure in it!",
        };
    });

    // ================================================================== the Rootwood Burrow
    public static MapDef Burrow()
    {
        var m = new Map("burrow", 96, 24, Tile.Void)
        {
            IsDungeon = true,
            CaveTheme = true,
            Sky = new Color(30, 22, 18),
            Ambient = new Color(255, 240, 222),
            Music = "burrow",
            DisplayName = "The Rootwood Burrow",
        };
        var d = new RoomBuilder(m, new[] { (0, 1), (1, 1), (2, 1), (1, 0), (2, 0) }.Concat(BurrowDeep.Cells).ToArray());
        var def = d.Def;

        // ---------------- (1,1) the entrance hall
        d.OpenEW(0, 1); d.OpenEW(1, 1); d.OpenNS(1, 0);
        d.Fill(1, 1, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 12 + 11, 2, 1), TargetMap = "mossbrook", TargetPos = BurrowExitPos, TargetFacing = 0 });
        d.Add(new Door(DoorKind.Locked, "b_lock", d.L(1, 1, 8, 0.5f), false));
        d.Fill(1, 1, 2, 2, 3, 3, Tile.Pit);
        d.Fill(1, 1, 12, 8, 13, 9, Tile.Pit);
        d.Add(new Slime(d.LT(1, 1, 5, 5)));
        d.Add(new Slime(d.LT(1, 1, 10, 4)));
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 14, 1), true));
        d.Add(new SignPost(d.LT(1, 1, 5, 9), "Scratched into a root:\n\"Gulper sleeps below. Half the floor's fallen in: mind your step.\""));

        // ---------------- (2,1) the goblins' den -> the Jump Feather
        var featherChest = new Chest("b_feather", d.LT(2, 1, 6, 5) + new Vector2(0.5f, 0), ItemKind.JumpFeather, true, true);
        d.Add(featherChest);
        d.Fill(2, 1, 12, 1, 12, 10, Tile.Pit);                     // a ditch, with something beyond it
        d.Add(new Chest("b_denGems", d.LT(2, 1, 14, 2), ItemKind.GemRed));
        d.Add(new Goblin(d.LT(2, 1, 3, 3)));
        d.Add(new Goblin(d.LT(2, 1, 10, 8)));
        d.Add(new Beetle(d.LT(2, 1, 10, 3)));
        d.Add(new Bat(d.LT(2, 1, 5, 8)));
        d.Add(new Door(DoorKind.Shutter, "b_denW", d.L(2, 1, 0.5f, 6), true) { OpenCondition = w => d.RoomClear(w, 2, 1) || w.Save.Has("reveal:b_feather"), StartsOpen = true });
        d.Add(new Trigger(d.LT(2, 1, 2, 2), "reveal:b_feather", w => d.RoomClear(w, 2, 1) && w.CurrentRoom == new Point(2, 1), w => featherChest.Reveal()));
        d.OpenNS(2, 0);

        // ---------------- (0,1) the sunken gallery: root to root over the drop -> small key
        d.Fill(0, 1, 1, 1, 14, 10, Tile.Pit);
        d.Fill(0, 1, 13, 4, 14, 7, Tile.Floor);  // the ledge by the door
        d.Fill(0, 1, 11, 4, 11, 7, Tile.Floor);
        d.Fill(0, 1, 9, 4, 9, 7, Tile.Floor);
        d.Fill(0, 1, 7, 2, 7, 7, Tile.Floor);
        d.Fill(0, 1, 1, 1, 5, 3, Tile.Floor);    // the far ledge
        d.Add(new Chest("b_key", d.LT(0, 1, 2, 2), ItemKind.Key));
        d.Add(new Bat(d.LT(0, 1, 4, 7)));
        d.Add(new SignPost(d.LT(0, 1, 14, 7), "The floor fell away long ago.\nThe old burrowers hopped from root to root."));

        // ---------------- (2,0) the root gallery: two ditches and an archer -> a gem hoard
        d.Fill(2, 0, 1, 7, 14, 7, Tile.Pit);
        d.Fill(2, 0, 1, 4, 14, 4, Tile.Pit);
        d.Add(new Chest("b_hoard", d.LT(2, 0, 8, 2), ItemKind.GemHoard));
        d.Add(new Archer(d.LT(2, 0, 3, 2)));
        d.Add(new Slime(d.LT(2, 0, 12, 5)));
        d.Add(new Breakable(d.LT(2, 0, 14, 10), true));
        d.Add(new Breakable(d.LT(2, 0, 1, 10), true));

        // ---------------- (1,0) Gulper's hollow
        d.Fill(1, 0, 1, 1, 14, 1, Tile.Water);
        var toad = new Toad(d.L(1, 0, 8, 4.6f));
        d.Add(toad);
        d.Add(new Door(DoorKind.Shutter, "b_bossS", d.L(1, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has("gulper_defeated") || !toad.Awake,
        });
        var heartPos = d.L(1, 0, 8, 3.5f);
        toad.OnDefeated = w =>
        {
            w.Save.Set("gulper_defeated");
            w.Add(new Pickup(ItemKind.HeartContainer, heartPos, "b_heart"));
            w.App.Audio.PlayMusic("burrow");
            w.App.Audio.Play("secret");
        };
        toad.OnAwake = w => w.App.Play.Banner(toad.BossName, "The Burrow's Old Toad", true);
        d.Add(new Trigger(d.L(1, 0, 8, 6), null, w => w.CurrentRoom == new Point(1, 0) && !w.Save.Has("gulper_defeated") && w.Player.Pos.Y < 9.2f, w =>
            w.App.Play.Say("Gulper", new[]
            {
                "GRRRUMPH. Who's that, clomping about in my burrow?",
                "A FOX? With the burrowers' FEATHER? Hrrrm. Let's see how high you hop, then.",
            }, () => toad.Wake())));

        BurrowDeep.Build(d, m);

        def.OnLoad = w =>
        {
            w.Save.Set("visited_burrow");
            BurrowDeep.OnLoad(w);
            if (!w.Save.Has("gulper_defeated")) return;
            toad.Dead = true;
            if (!w.Save.Has("got:b_heart")) w.Add(new Pickup(ItemKind.HeartContainer, heartPos, "b_heart"));
        };
        return def;
    }
}
