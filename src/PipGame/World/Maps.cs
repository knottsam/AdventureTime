using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>Builds the game's two maps: the Whisperwind overworld (with Bramblewick village) and the Sunken Ruin.</summary>
public static class Maps
{
    public static readonly Vector2 NewGameStart = new(16.5f, 40.6f);
    public const float NewGameFacing = MathHelper.Pi; // facing north
    public static readonly Vector2 RuinExitPos = new(24.5f, 4.2f);
    public static readonly Vector2 DungeonEntryPos = new(24.0f, 45.4f);
    /// <summary>Chapter six: the stair down to the Vault of Seasons, in the ruin's entrance hall (tiles 28-29, 40-41), and where Pip comes back up.</summary>
    public static readonly Rectangle RuinStair = new(28, 40, 2, 2);
    public static readonly Vector2 RuinStairExit = new(29f, 43.2f);

    public static MapDef Build(string name)
    {
        var def = BuildMap(name);
        Shells.Place(def);
        OwlPost.Place(def);
        Story.Place(def);
        return def;
    }

    private static MapDef BuildMap(string name) => name switch
    {
        "dungeon" => Dungeon(),
        "frostpeak" => Frostpeak.Build(),
        "icetemple" => Frostpeak.Temple(),
        "cinder" => Cinder.Build(),
        "emberkeep" => Cinder.Keep(),
        "galeisles" => Gale.Build(),
        "windspire" => Gale.Spire(),
        "mossbrook" => Mossbrook.Build(),
        "burrow" => Mossbrook.Burrow(),
        "sanctum" => Sanctum.Build(),
        "vault" => Vault.Build(),
        "orchard" => Farm.Orchard(),
        "upperslopes" => Lodge.Slopes(),
        "whale" => Aerie.WhaleBuild(),
        "mirewood" => Mirewood.Build(),
        "mine" => Mine.Build(),
        _ when Caves.Is(name) => Caves.Build(name),
        _ => Overworld(),
    };

    public static Vector2 DefaultSpawn(string name) => name switch
    {
        "dungeon" => DungeonEntryPos,
        "frostpeak" => Frostpeak.EntryPos,
        "icetemple" => Frostpeak.TempleEntryPos,
        "cinder" => Cinder.EntryPos,
        "emberkeep" => Cinder.KeepEntryPos,
        "galeisles" => Gale.EntryPos,
        "windspire" => Gale.SpireEntryPos,
        "mossbrook" => Mossbrook.EntryPos,
        "burrow" => Mossbrook.BurrowEntryPos,
        "sanctum" => Sanctum.EntryPos,
        "vault" => Vault.EntryPos,
        "orchard" => Farm.OrchardEntryPos,
        "upperslopes" => Lodge.SlopesArrival,
        "whale" => Aerie.WhaleArrival,
        "mirewood" => Mirewood.ArrivalPos,
        "mine" => Mine.InsidePos,
        _ when Caves.Is(name) => Caves.InsidePos,
        _ => NewGameStart,
    };

    public static float DefaultFacing(string name) => name switch
    {
        "frostpeak" => MathHelper.PiOver2,
        "cinder" => -MathHelper.PiOver2,
        "mossbrook" => 0,
        "mirewood" => MathHelper.PiOver2,
        "orchard" => -MathHelper.PiOver2,
        _ => MathHelper.Pi,
    };

    public static bool IsDungeonMap(string name) => name is "dungeon" or "icetemple" or "emberkeep" or "windspire" or "burrow" or "sanctum" or "vault" or "mine" || Caves.Is(name);

    /// <summary>The five outdoor lands: the ones the pack's map page shows.</summary>
    public static readonly string[] Lands = { "overworld", "frostpeak", "cinder", "galeisles", "mossbrook" };

    /// <summary>The dungeons and caves whose doors open onto each land.</summary>
    public static readonly Dictionary<string, string[]> Underground = new()
    {
        ["overworld"] = new[] { "dungeon", "vault", "foxglove", "orchard" },
        ["frostpeak"] = new[] { "icetemple", "icicle", "upperslopes" },
        ["cinder"] = new[] { "emberkeep", "smoke", "mine" },
        ["galeisles"] = new[] { "windspire", "gust", "whale" },
        ["mossbrook"] = new[] { "burrow", "sanctum", "glowworm", "mirewood" },
    };

    /// <summary>The land a map is in or under (itself for a land).</summary>
    public static string LandOf(string map) => Lands.Contains(map) ? map : Underground.FirstOrDefault(kv => kv.Value.Contains(map)).Key ?? "overworld";

    /// <summary>Every map in the game, for the tests that visit them all.</summary>
    public static readonly string[] All = { "overworld", "orchard", "dungeon", "frostpeak", "icetemple", "upperslopes", "cinder", "emberkeep", "mine", "galeisles", "windspire", "whale", "mossbrook", "mirewood", "burrow", "sanctum", "vault", "foxglove", "icicle", "smoke", "gust", "glowworm" };

    /// <summary>Beside the village well: where the sky road rises in chapter four.</summary>
    public static readonly Point SkyRoadTile = new(22, 38);
    public static readonly Vector2 SkyRoadLanding = new(22.5f, 39.5f);

    /// <summary>Each dungeon's boss door. Every dungeon puts it in the north wall of room (1,1).</summary>
    public static string BossDoorId(string map) => map switch
    {
        "dungeon" => "d_boss",
        "icetemple" => "i_boss",
        "emberkeep" => "e_boss",
        "windspire" => "w_boss",
        "sanctum" => "s_boss",
        "vault" => "v_boss",
        _ => null,
    };

    /// <summary>In front of the boss door, between the two braziers, facing it.</summary>
    public static readonly Vector2 BossCheckpointPos = new(1 * Map.RoomW + 8f, 1 * Map.RoomH + 2.6f);

    /// <summary>In front of a map's boss door. The Vault of Seasons has its great door in room (2,1); the others in (1,1).</summary>
    public static Vector2 BossCheckpoint(string map) => map == "vault" ? Vault.BossCheckpointPos : BossCheckpointPos;

    /// <summary>
    /// Where Pip comes back on this map after a game over or when loading a save. Once a dungeon's
    /// boss door has been unlocked, that's just outside it rather than back at the entrance.
    /// </summary>
    public static Vector2 RespawnPos(string map, SaveData save)
    {
        var door = BossDoorId(map);
        return door != null && save.Has("door:" + door) ? BossCheckpoint(map) : DefaultSpawn(map);
    }
    /// <summary>Whisperwind Meadow's size. It grew from 48 by 44 to the east and south (Bramble Farm), so nothing that was there moved.</summary>
    public const int MeadowW = 68, MeadowH = 56;

    /// <summary>The sizes a land had before it grew (only ever to the east and south), so the map page can keep what an older save had seen.</summary>
    public static readonly Dictionary<string, (int W, int H)[]> FormerSizes = new() { ["overworld"] = new[] { (48, 44) }, ["frostpeak"] = new[] { (44, 40) }, ["cinder"] = new[] { (44, 40) }, ["galeisles"] = new[] { (48, 44) } };

    public static readonly Vector2 WestTrailPos = new(1.6f, 25.9f);
    /// <summary>Arriving back from the Old Orchard, at the meadow end of the north-west trail.</summary>
    public static readonly Vector2 OrchardTrailPos = new(1.8f, 4.0f);
    public static readonly Vector2 EastTrailPos = new(44.0f, 19.9f);
    /// <summary>Arriving back from Mossbrook Vale, at the south edge of the village.</summary>
    public static readonly Vector2 SouthTrailPos = new(27.0f, MeadowH - 1.8f);
    /// <summary>The ford on the south road, flooded until chapter one is over: south of where the track from Bramble Farm joins the road, so the farm is no way round it.</summary>
    public static readonly Rectangle SouthFord = new(26, 46, 2, 2);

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

    // ================================================================== overworld
    private static MapDef Overworld()
    {
        var m = new Map("overworld", MeadowW, MeadowH, Tile.Grass)
        {
            Sky = new Color(150, 214, 250),
            Music = "overworld",
            DisplayName = "Whisperwind Meadow",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // ---- forest rim, and the meadow's first edge (48 by 44), kept as a belt of woods between it and Bramble Farm
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (x < 2 || x >= m.W - 2 || y < 2 || y >= m.H - 2 || y <= 11 || (x is 46 or 47 && y <= 43) || (y is 42 or 43 && x <= 47))
                m[x, y] = Hash(x, y) < 0.5f ? Tile.Tree : Tile.Pine;

        // ---- the ruin hollow (north): a cliff-ringed courtyard
        for (int y = 1; y <= 11; y++)
        for (int x = 12; x <= 35; x++)
        {
            bool edge = y == 1 || y == 11 || x == 12 || x == 35;
            m[x, y] = edge ? Tile.Cliff : Tile.Grass;
        }
        m.Fill(18, 2, 30, 10, Tile.RuinFloor);
        m.Fill(23, 11, 25, 11, Tile.Path);
        // arch at the north wall: tile 24 is the way in
        m.AddProp(Models.Arch, Matrix.CreateTranslation(24.5f, 0, 2.55f));
        m[22, 2] = Tile.Solid; m[23, 2] = Tile.Solid; m[25, 2] = Tile.Solid; m[26, 2] = Tile.Solid;
        m.Warps.Add(new Warp { Area = new Rectangle(24, 2, 1, 1), TargetMap = "dungeon", TargetPos = DungeonEntryPos, TargetFacing = MathHelper.Pi });
        foreach (var (px, py) in new[] { (15, 4), (32, 4), (15, 8), (32, 8), (19, 3), (29, 3) })
        {
            m[px, py] = Tile.Solid;
            m.AddProp(Models.Pillar, Matrix.CreateTranslation(px + 0.5f, 0, py + 0.5f));
        }
        foreach (var (px, py) in new[] { (21, 9), (27, 9) })
        {
            m[px, py] = Tile.Solid;
            m.AddProp(Models.Statue, Matrix.CreateRotationY(0) * Matrix.CreateTranslation(px + 0.5f, 0, py + 0.5f));
        }
        // broken rubble
        foreach (var (px, py) in new[] { (14, 6), (33, 6), (17, 10), (31, 10) })
        {
            m[px, py] = Tile.Boulder;
        }
        E.Add(new Pickup(ItemKind.Lure, C(30, 9), "lure"));
        E.Add(new SignPost(C(25, 9) + new Vector2(0.6f, 0), "THE SUNKEN RUIN\nThe guardian Gravelmaw keeps the Sunstone safe below. Those who enter... watch its eye."));
        E.Add(new Goblin(C(20, 6)));
        E.Add(new Goblin(C(28, 6)));
        E.Add(new Archer(C(24, 5)));

        // ---- the meadow (middle)
        // main path north-south
        m.Fill(23, 12, 24, 41, Tile.Path);
        // pond (west)
        for (int y = 13; y <= 23; y++)
        for (int x = 3; x <= 13; x++)
        {
            float dx = (x + 0.5f - 8.5f) / 4.6f, dy = (y + 0.5f - 18f) / 3.8f;
            if (dx * dx + dy * dy < 1f) m[x, y] = Tile.Water;
        }
        foreach (var (lx, ly) in new[] { (6, 17), (11, 19), (10, 16), (7, 20) })
            m.AddProp(Models.Lilypad, Matrix.CreateRotationY(lx) * Matrix.CreateTranslation(lx + 0.5f, -0.26f, ly + 0.5f), outline: false);

        // (the pond's heart piece, once on an island here, is in the Old Orchard now, across the brook)

        // east wood with a hidden clearing
        for (int y = 12; y <= 27; y++)
        for (int x = 37; x <= 45; x++)
        {
            float dcx = x + 0.5f - 41.5f, dcy = y + 0.5f - 19.5f;
            bool clearing = dcx * dcx + dcy * dcy < 6.5f;
            bool trail = (y == 22 && x <= 40) || (x == 40 && y >= 20 && y <= 22);
            if (!clearing && !trail && Hash(x, y, 3) < 0.78f) m[x, y] = Hash(x, y, 4) < 0.6f ? Tile.Pine : Tile.Tree;
        }
        E.Add(new Chest("ow_clearing", C(41, 19), ItemKind.GemHoard));
        // a nook behind a cracked boulder north of the clearing (heart piece)
        for (int y = 12; y <= 16; y++)
        for (int x = 42; x <= 45; x++)
            m[x, y] = Tile.Pine;
        m.Fill(43, 13, 44, 14, Tile.Grass);
        m.Fill(42, 15, 42, 17, Tile.Grass);
        m[43, 15] = Tile.Grass;
        E.Add(new CrackedWall("ow_nook", C(42, 16), false, true));
        E.Add(new Pickup(ItemKind.HeartPiece, C(44, 13), "hp_nook"));
        m.AddProp(Models.Stump, Matrix.CreateTranslation(42.5f, 0, 21.5f));
        m[42, 21] = Tile.Solid;
        // the east trail to Frostpeak, sealed by ice until the Sunstone is found; thick woods beyond it
        // cover the ground north of Bramble Farm, so there's no way round the ice
        for (int y = 12; y <= 21; y++)
            for (int x = 48; x < m.W - 2; x++)
                m[x, y] = Hash(x, y) < 0.5f ? Tile.Tree : Tile.Pine;
        m.Fill(43, 19, 47, 20, Tile.Path);
        for (int x = 43; x <= 47; x++)
        {
            m[x, 18] = Hash(x, 18) < 0.5f ? Tile.Tree : Tile.Pine;
            m[x, 21] = Hash(x, 21) < 0.5f ? Tile.Tree : Tile.Pine;
        }
        E.Add(new IceBarrier(new Vector2(45.5f, 20f)));
        m.Warps.Add(new Warp { Area = new Rectangle(47, 19, 1, 2), TargetMap = "frostpeak", TargetPos = Frostpeak.EntryPos, TargetFacing = MathHelper.PiOver2 });
        E.Add(new SignPost(C(39, 19), "EAST: Frostpeak Pass\nThe old road to the Glacier Temple."));
        m.AddProp(Models.Mushroom, Matrix.CreateTranslation(39.7f, 0, 18.6f), outline: true);
        m.AddProp(Models.Mushroom, Matrix.CreateScale(0.7f) * Matrix.CreateTranslation(42.6f, 0, 17.8f), outline: true);

        // the old west trail to Cinder Peak, blocked by a rockfall until the volcano wakes;
        // the rocks fill the gap in the forest rim (x 0 and 1), so there is no way round them
        m.Fill(0, 25, 9, 26, Tile.Path);
        E.Add(new CrackedWall("ow_westrock_a", new Vector2(1.5f, 25.5f), false, true));
        E.Add(new CrackedWall("ow_westrock_b", new Vector2(1.5f, 26.5f), false, true));
        m.Warps.Add(new Warp { Area = new Rectangle(0, 25, 1, 2), TargetMap = "cinder", TargetPos = Cinder.EntryPos, TargetFacing = -MathHelper.PiOver2 });
        E.Add(new SignPost(C(7, 24), "WEST: Cinder Peak\nThe old volcano. Sleeping, they say."));

        // scattered boulders and tree clumps in the meadow
        foreach (var (bx, by) in new[] { (16, 13), (31, 14), (20, 21), (34, 24), (14, 27), (28, 27), (35, 17) })
            m[bx, by] = Tile.Boulder;
        foreach (var (tx, ty) in new[] { (17, 23), (18, 23), (30, 19), (13, 12), (34, 12), (33, 12), (21, 12), (26, 12) })
            m[tx, ty] = Tile.Tree;

        // cuttable bushes
        foreach (var (bx, by) in new[] { (18, 15), (19, 15), (29, 22), (30, 22), (30, 23), (14, 24), (15, 24), (27, 17), (33, 21), (11, 26) })
            E.Add(new Breakable(C(bx, by), false));

        // meadow enemies
        E.Add(new Slime(C(17, 18)));
        E.Add(new Slime(C(28, 15)));
        E.Add(new Slime(C(20, 26)));
        E.Add(new Slime(C(31, 26)));
        E.Add(new Goblin(C(13, 15)));
        E.Add(new Goblin(C(33, 15)));
        E.Add(new Beetle(C(30, 17)));
        E.Add(new SignPost(C(25, 14), "NORTH: The Sunken Ruin\nSOUTH: Bramblewick Village"));

        // ---- Bramblewick village (south)
        for (int x = 2; x <= 45; x++)
        {
            if (x >= 22 && x <= 25) continue;
            m[x, 29] = Tile.Fence;
        }
        foreach (int bx in new[] { 22, 23, 24, 25 })
            E.Add(new Breakable(C(bx, 29), false));
        E.Add(new Trigger(C(24, 30), "brambles_cut",
            w => !w.All<Breakable>().Any(b => b.Pos.Y > 29 && b.Pos.Y < 30 && b.Pos.X > 22 && b.Pos.X < 26), w => { }));

        m.Fill(7, 35, 40, 35, Tile.Path);
        m.Fill(16, 40, 23, 40, Tile.Path);

        AddHouse(m, 10, 33, Models.House);
        AddHouse(m, 37, 33, Models.HouseAlt);
        AddHouse(m, 16, 38, Models.House);
        AddHouse(m, 30, 32, Models.HouseAlt);
        // well
        m[20, 37] = Tile.Solid;
        m.AddProp(Models.Well, Matrix.CreateTranslation(20.5f, 0, 37.5f));
        // village pond
        m.Fill(31, 38, 34, 40, Tile.Water);
        m.AddProp(Models.Lilypad, Matrix.CreateTranslation(32.5f, -0.26f, 39.5f), outline: false);
        // barrels by the shop
        foreach (var (bx, by) in new[] { (39, 34), (40, 34) })
        {
            m[bx, by] = Tile.Solid;
            m.AddProp(Models.Barrel, Matrix.CreateTranslation(bx + 0.5f, 0, by + 0.5f));
        }
        // fence round the vegetable patch
        for (int x = 4; x <= 7; x++) m[x, 39] = Tile.Fence;
        foreach (var (fx, fy) in new[] { (5, 38), (6, 38), (5, 37), (6, 37) })
            m.AddProp(Models.GrassTuft, Matrix.CreateScale(1.5f) * Matrix.CreateTranslation(fx + 0.5f, 0, fy + 0.5f), new Color(120, 220, 90), false);
        foreach (var (px, py) in new[] { (35, 36), (36, 36) })
            E.Add(new Breakable(C(px, py), true));

        // the south road to Mossbrook Vale (its ford floods until chapter one is over)
        m.Fill(26, 36, 27, m.H - 1, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(26, m.H - 1, 2, 1), TargetMap = "mossbrook", TargetPos = Mossbrook.EntryPos, TargetFacing = 0 });
        E.Add(new SignPost(C(25, 39), "SOUTH: Mossbrook Vale\nThe ford floods every spring. Wait for it to go down."));
        // a rock in the middle of the village pond, a jump from the bank (heart piece)
        m[33, 39] = Tile.Grass;
        E.Add(new Pickup(ItemKind.HeartPiece, C(33, 39), "hp_vpond"));
        // a deep pond in the east field (its heart piece is under the hill at Bramble Farm now, past the mill race)
        m.Fill(41, 36, 45, 40, Tile.Water);
        // the lane east to Bramble Farm, through the belt of woods
        m.Fill(41, 35, 47, 35, Tile.Path);
        m.Fill(46, 34, 47, 34, Tile.Grass);

        Farm.Grow(m, E);

        // the trail north-west out of the meadow to the Old Orchard, past Foxglove Cave
        m.Fill(9, 3, 10, 12, Tile.Path);
        m.Fill(0, 3, 10, 4, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(0, 3, 1, 2), TargetMap = "orchard", TargetPos = Farm.OrchardEntryPos, TargetFacing = -MathHelper.PiOver2 });
        E.Add(new SignPost(C(11, 12), "NORTH-WEST: The Old Orchard\nThe first trees in the meadow. Mind the brook."));

        E.Add(new SignPost(C(26, 30) + new Vector2(0.2f, 0.3f), "Path north blocked by brambles.\nSomeone with a blade could cut through..."));
        E.Add(new SignPost(C(25, 36), "BRAMBLEWICK VILLAGE\nPop. 5 (and one fox)"));

        // villagers
        E.Add(Npcs.Elder(C(10, 35) + new Vector2(0, 0.3f)));
        E.Add(Npcs.Shopkeeper(C(37, 35) + new Vector2(0, 0.3f)));
        E.Add(Npcs.Fisher(C(30, 39) + new Vector2(0.3f, 0)));
        E.Add(Npcs.Kid(C(21, 31)));

        // Foxglove Cave, in the woods west of the ruin hollow, sealed by a cracked boulder (bombs)
        Caves.Mouth(m, "foxglove");
        m[5, 12] = Tile.Grass;
        E.Add(new CrackedWall("ow_foxglove", C(5, 12), false, true));

        // ---- decoration: flowers and grass tufts on open grass
        for (int y = 2; y < m.H - 2; y++)
        for (int x = 2; x < m.W - 2; x++)
        {
            if (m[x, y] != Tile.Grass) continue;
            float h = Hash(x, y, 9);
            if (h < 0.07f)
            {
                m[x, y] = Tile.Flowers;
                var col = Hash(x, y, 2) < 0.33f ? new Color(255, 140, 170) : Hash(x, y, 2) < 0.66f ? Color.White : new Color(255, 220, 90);
                for (int k = 0; k < 3; k++)
                    m.AddProp(Models.Flower, Matrix.CreateTranslation(x + 0.2f + Hash(x, y, k + 10) * 0.6f, 0, y + 0.2f + Hash(x, y, k + 20) * 0.6f), col, false);
            }
            else if (h < 0.2f)
            {
                m.AddProp(Models.GrassTuft, Matrix.CreateRotationY(h * 40) * Matrix.CreateTranslation(x + 0.3f + Hash(x, y, 5) * 0.4f, 0, y + 0.3f + Hash(x, y, 6) * 0.4f), null, false);
            }
        }

        // ---- trees: one prop per tree tile, slightly varied
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var t = m[x, y];
            float s = 0.85f + Hash(x, y, 7) * 0.35f;
            float rot = Hash(x, y, 8) * MathHelper.TwoPi;
            var jitter = new Vector3((Hash(x, y, 11) - 0.5f) * 0.25f, 0, (Hash(x, y, 12) - 0.5f) * 0.25f);
            var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(new Vector3(x + 0.5f, 0, y + 0.5f) + jitter);
            if (t == Tile.Tree) m.AddProp(Models.Tree, at);
            else if (t == Tile.Pine) m.AddProp(Models.PineTree, at);
            else if (t == Tile.Boulder) m.AddProp(Models.Boulder, Matrix.CreateScale(0.9f + Hash(x, y, 7) * 0.2f) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
            else if (t == Tile.Fence)
            {
                // a fence running north-south turns its rails that way
                bool upright = m[x, y - 1] == Tile.Fence || m[x, y + 1] == Tile.Fence;
                bool across = m[x - 1, y] == Tile.Fence || m[x + 1, y] == Tile.Fence;
                m.AddProp(Models.Fence, (upright && !across ? Matrix.CreateRotationY(MathHelper.PiOver2) : Matrix.Identity) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
            }
        }

        def.OnLoad = w =>
        {
            // the chapter-three earthquake shook the west rockfall loose
            // after the game: the five stones on show by the well, and a small crow with a broom
            if (w.Save.Has(Vault.HomeFlag))
            {
                w.Add(new CoreSockets(new[] { new Vector2(18.7f, 36.9f), new Vector2(19.4f, 36.2f), new Vector2(20.5f, 35.8f), new Vector2(21.6f, 36.2f), new Vector2(22.3f, 36.9f) }, _ => true));
                w.Add(Npcs.Sweeper(new Vector2(19.0f, 39.2f)));
            }
            if (w.Save.Has("chapter2_done"))
                foreach (var c in w.All<CrackedWall>().ToList()) if (c.Pos.X < 5) c.Dead = true;
            // chapter four: the sky road beside the well, up to the Gale Isles
            if (w.Save.Has("chapter3_done"))
            {
                w.Add(new Updraught(C(SkyRoadTile.X, SkyRoadTile.Y)));
                w.Map.Warps.Add(new Warp { Area = new Rectangle(SkyRoadTile.X, SkyRoadTile.Y, 1, 1), TargetMap = "galeisles", TargetPos = Gale.EntryPos, TargetFacing = MathHelper.Pi });
                AddLeafDrifts(w);
            }
            // after the Galestone, autumn finally reaches the meadow
            if (w.Save.Has("got:galestone"))
            {
                w.Map.Autumnal = true;
                int i = 0;
                foreach (var p in w.Map.Props)
                    if (p.Mesh == Models.Tree) p.Mesh = i++ % 3 == 0 ? Models.AutumnTreeRed : Models.AutumnTree;
                w.RebuildStatic();
            }
            // the spring flood fills the ford on the south road until chapter one is over
            if (!w.Save.Has("chapter1_done"))
            {
                for (int y = SouthFord.Top; y < SouthFord.Bottom; y++)
                    for (int x = SouthFord.Left; x < SouthFord.Right; x++)
                        w.Map[x, y] = Tile.Water;
                w.RebuildStatic();
            }
            // brambles stay cut once Pip has the sword and has cleared them before
            if (w.Save.Has("brambles_cut"))
                foreach (var b in w.All<Breakable>().Where(b => b.Pos.Y > 29 && b.Pos.Y < 30).ToList())
                    b.Dead = true;
            Farm.OnLoad(w);
        };
        return def;
    }

    /// <summary>Where Bryn's kite came down, in the ruin hollow.</summary>
    public static readonly Vector2 KiteDrift = new(33.5f, 9.5f);

    /// <summary>Chapter four: the storm strips the meadow's trees, leaving leaf drifts about. One hides Bryn's kite.</summary>
    private static void AddLeafDrifts(GameWorld w)
    {
        var s = w.Save;
        foreach (var (x, y, drop) in new (int, int, ItemKind?)[]
        {
            (15, 9, null), (20, 10, ItemKind.GemBlue), (29, 10, null), (14, 3, ItemKind.Heart),   // the hollow
            (19, 24, ItemKind.GemGreen), (29, 20, null), (17, 33, null), (34, 28, ItemKind.GemBlue), // the meadow
        })
            if (!Map.IsSolid(w.Map[x, y])) w.Add(new LeafPile(C(x, y), drop, $"ow_drift{x}_{y}"));
        if (s.Has("got:kite")) return;
        if (s.Has("leaves:ow_kite")) w.Add(new Pickup(ItemKind.Kite, KiteDrift, "kite"));
        else w.Add(new LeafPile(KiteDrift, null, "ow_kite") { OnBlown = ww => ww.Add(new Pickup(ItemKind.Kite, KiteDrift, "kite")) });
    }

    private static void AddHouse(Map m, int ax, int ay, Mesh mesh)
    {
        m.Fill(ax - 1, ay - 1, ax + 1, ay + 1, Tile.Solid);
        m.AddProp(mesh, Matrix.CreateTranslation(ax + 0.5f, 0, ay + 0.5f));
    }

    // ================================================================== the Sunken Ruin

    private static MapDef Dungeon()
    {
        var m = new Map("dungeon", 64, 48, Tile.Void) // grew east from 48 wide for the sunlit wing (RuinWing)
        {
            IsDungeon = true,
            Sky = new Color(18, 14, 24),
            Ambient = new Color(225, 215, 235),
            Music = "dungeon",
            DisplayName = "The Sunken Ruin",
        };
        var d = new RoomBuilder(m, RoomBuilder.StandardRooms.Concat(RuinWing.Cells).ToArray());
        RuinWing.Build(d, m);

        Door NorthDoor(int cx, int cy, DoorKind k, string id) => new(k, id, d.L(cx, cy, 8, 0.5f), false);
        Door EastDoor(int cx, int cy, DoorKind k, string id) => new(k, id, d.L(cx, cy, 15.5f, 6), true);

        // ---------------- (1,3)+(2,3) the great hall: one room two screens wide, the entrance at its west end
        // and the push-block puzzle at its east end; two pairs of pillars stand where a wall once split it
        d.BigRoom(1, 3, 2, 1);
        d.Fill(1, 3, 15, 2, 15, 3, Tile.Wall); d.Fill(2, 3, 0, 2, 0, 3, Tile.Wall);
        d.Fill(1, 3, 15, 8, 15, 9, Tile.Wall); d.Fill(2, 3, 0, 8, 0, 9, Tile.Wall);
        d.OpenEW(0, 3); d.OpenNS(1, 2);
        d.Fill(1, 3, 7, 11, 8, 11, Tile.Floor); // way out
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "overworld", TargetPos = RuinExitPos, TargetFacing = 0 });
        d.Fill(1, 3, 7, 1, 8, 10, Tile.Carpet);
        d.Add(new Fire(d.LT(1, 3, 3, 2), true));
        d.Add(new Fire(d.LT(1, 3, 12, 2), true));
        d.T(1, 3, 4, 8, Tile.Wall); d.T(1, 3, 11, 8, Tile.Wall);
        d.Add(new Slime(d.LT(1, 3, 4, 5)));
        d.Add(new Slime(d.LT(1, 3, 11, 5)));
        d.Add(new Breakable(d.LT(1, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 10), true));
        d.Add(new SignPost(d.LT(1, 3, 6, 9), "Carved into the stone:\n\"The guardian's eye opens after it strikes. Only an arrow can close it.\""));

        // the hall's east end: push-block puzzle -> small key
        var keyChestA = new Chest("d_keyA", d.LT(2, 3, 7, 8), ItemKind.Key, false, true);
        d.Add(keyChestA);
        d.T(2, 3, 8, 3, Tile.Wall); d.T(2, 3, 8, 4, Tile.Wall); d.T(2, 3, 11, 7, Tile.Wall);
        d.T(2, 3, 3, 2, Tile.Wall); d.T(2, 3, 3, 8, Tile.Wall);
        var blockA = new PushBlock(d.LT(2, 3, 5, 5));
        d.Add(blockA);
        var swA = new FloorSwitch("d_swA", d.LT(2, 3, 11, 2)) { BlockOnly = true, OnPress = w => keyChestA.Reveal() };
        d.Add(swA);
        d.Add(new Goblin(d.LT(2, 3, 12, 9)));
        d.Add(new Fire(d.LT(2, 3, 1, 1), false));
        d.Add(new Fire(d.LT(2, 3, 14, 1), false));

        // ---------------- (0,3) west hall: locked door north
        d.Add(new Goblin(d.LT(0, 3, 5, 4)));
        d.Add(new Goblin(d.LT(0, 3, 9, 7)));
        d.Add(new Breakable(d.LT(0, 3, 1, 1), true));
        d.Add(new Breakable(d.LT(0, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(0, 3, 2, 10), true));
        d.T(0, 3, 4, 3, Tile.Wall); d.T(0, 3, 11, 3, Tile.Wall); d.T(0, 3, 4, 8, Tile.Wall); d.T(0, 3, 11, 8, Tile.Wall);
        d.OpenNS(0, 2);
        d.Add(NorthDoor(0, 3, DoorKind.Locked, "d_lockA"));

        // ---------------- (0,2) bow room: shutters close until the room is clear
        d.OpenEW(0, 2);
        var bowChest = new Chest("d_bow", d.LT(0, 2, 7, 5) + new Vector2(0.5f, 0), ItemKind.Bow, true, true);
        d.Add(bowChest);
        d.Add(new Goblin(d.LT(0, 2, 3, 3)));
        d.Add(new Goblin(d.LT(0, 2, 12, 3)));
        d.Add(new Beetle(d.LT(0, 2, 7, 8)));
        d.Add(new Fire(d.LT(0, 2, 1, 1), true));
        d.Add(new Fire(d.LT(0, 2, 14, 1), true));
        d.Add(new Fire(d.LT(0, 2, 1, 10), false));
        d.Add(new Fire(d.LT(0, 2, 14, 10), false));
        d.Add(new Door(DoorKind.Shutter, "d_bowE", d.L(0, 2, 15.5f, 6), true) { OpenCondition = w => d.RoomClear(w, 0, 2) || w.Save.Has("reveal:d_bow"), StartsOpen = true });
        d.Add(new Door(DoorKind.Shutter, "d_bowS", d.L(0, 2, 8, 11.5f), false) { Low = true, OpenCondition = w => d.RoomClear(w, 0, 2) || w.Save.Has("reveal:d_bow"), StartsOpen = true });
        d.Add(new Trigger(d.LT(0, 2, 2, 2), "reveal:d_bow", w => d.RoomClear(w, 0, 2) && w.CurrentRoom == new Point(0, 2), w => bowChest.Reveal()));

        // ---------------- (1,2) bridge room: shoot the eye to raise a bridge over the chasm
        d.OpenEW(1, 2); d.OpenNS(1, 1);
        d.Fill(1, 2, 1, 3, 14, 4, Tile.Pit);
        var eyeBridge = new EyeSwitch("d_eyeBridge", d.L(1, 2, 4.5f, 1.4f), 0)
        {
            OnShut = w => RaiseBridge(w),
        };
        d.Add(eyeBridge);
        d.Add(new Slime(d.LT(1, 2, 4, 8)));
        d.Add(new Slime(d.LT(1, 2, 11, 9)));
        d.Add(new Breakable(d.LT(1, 2, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 8), true));
        d.Add(new Fire(d.LT(1, 2, 11, 1), false));
        d.Add(new Fire(d.LT(1, 2, 1, 1), false));

        // ---------------- (2,2) archers' gallery -> small key
        var keyChestB = new Chest("d_keyB", d.LT(2, 2, 7, 8), ItemKind.Key, false, true);
        d.Add(keyChestB);
        d.T(2, 2, 4, 5, Tile.Wall); d.T(2, 2, 11, 5, Tile.Wall); d.T(2, 2, 7, 3, Tile.Wall); d.T(2, 2, 8, 3, Tile.Wall);
        d.Add(new Archer(d.LT(2, 2, 3, 2)));
        d.Add(new Archer(d.LT(2, 2, 12, 2)));
        d.Add(new Slime(d.LT(2, 2, 10, 8)));
        d.Add(new Breakable(d.LT(2, 2, 14, 10), true));
        d.Add(new Trigger(d.LT(2, 2, 1, 1), "reveal:d_keyB", w => d.RoomClear(w, 2, 2) && w.CurrentRoom == new Point(2, 2), w => keyChestB.Reveal()));

        // ---------------- (1,1) antechamber
        d.OpenEW(0, 1); d.OpenEW(1, 1); d.OpenNS(1, 0);
        foreach (var (px, py) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) d.T(1, 1, px, py, Tile.Wall);
        d.Add(new Goblin(d.LT(1, 1, 7, 4)));
        d.Add(new Archer(d.LT(1, 1, 3, 2)));
        d.Add(new Goblin(d.LT(1, 1, 12, 6)));
        d.Add(new Fire(d.LT(1, 1, 6, 1), true));
        d.Add(new Fire(d.LT(1, 1, 9, 1), true));
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 1, 1), true));
        d.Add(EastDoor(1, 1, DoorKind.Locked, "d_lockB"));
        d.Add(NorthDoor(1, 1, DoorKind.Boss, "d_boss"));

        // ---------------- (0,1) heart room: push the block onto the switch
        var heartChest = new Chest("d_heart", d.LT(0, 1, 11, 3), ItemKind.HeartContainer, false, true);
        d.Add(heartChest);
        d.T(0, 1, 5, 4, Tile.Wall); d.T(0, 1, 5, 5, Tile.Wall); d.T(0, 1, 2, 6, Tile.Pit); d.T(0, 1, 1, 6, Tile.Pit);
        d.Fill(0, 1, 8, 7, 12, 8, Tile.Pit);
        var blockB = new PushBlock(d.LT(0, 1, 7, 6));
        d.Add(blockB);
        d.Add(new FloorSwitch("d_swB", d.LT(0, 1, 3, 3)) { BlockOnly = true, OnPress = w => heartChest.Reveal() });
        d.Add(new Beetle(d.LT(0, 1, 11, 5)));
        d.Add(new Beetle(d.LT(0, 1, 4, 9)));
        d.Add(new Fire(d.LT(0, 1, 1, 1), false));

        // ---------------- (2,1) twin eyes -> big key
        var bigKeyChest = new Chest("d_bigkey", d.LT(2, 1, 7, 6) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        d.Add(bigKeyChest);
        d.Fill(2, 1, 2, 3, 5, 4, Tile.Pit);
        d.Fill(2, 1, 10, 3, 13, 4, Tile.Pit);
        EyeSwitch eyeL = null, eyeR = null;
        bool BothShut(GameWorld w) => eyeL.Shut && eyeR.Shut;
        eyeL = new EyeSwitch("d_eyeL", d.L(2, 1, 3.5f, 1.4f), 0) { ReopenAfter = 5f, Solved = BothShut };
        eyeR = new EyeSwitch("d_eyeR", d.L(2, 1, 12.5f, 1.4f), 0) { ReopenAfter = 5f, Solved = BothShut };
        d.Add(eyeL);
        d.Add(eyeR);
        d.Add(new Trigger(d.LT(2, 1, 1, 1), "reveal:d_bigkey", w => BothShut(w), w => bigKeyChest.Reveal()));
        d.Add(new Slime(d.LT(2, 1, 4, 8)));
        d.Add(new Slime(d.LT(2, 1, 11, 8)));
        d.Add(new Breakable(d.LT(2, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(2, 1, 14, 10), true));
        d.Add(new Fire(d.LT(2, 1, 7, 1), false));
        d.Add(new Fire(d.LT(2, 1, 8, 1), false));

        // ---------------- (1,0) the guardian's lair
        d.Fill(1, 0, 3, 2, 12, 10, Tile.Carpet);
        foreach (var (px, py) in new[] { (2, 2), (13, 2), (2, 8), (13, 8) }) d.T(1, 0, px, py, Tile.Wall);
        var golem = new Golem(d.L(1, 0, 8, 4.5f));
        d.Add(golem);
        foreach (var (px, py) in new[] { (1, 1), (14, 1), (1, 10), (14, 10) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Arrows));
        d.Add(new Fire(d.LT(1, 0, 4, 1), true));
        d.Add(new Fire(d.LT(1, 0, 11, 1), true));
        d.Add(new ArrowSpring(d.L(1, 0, 8, 9.5f)));
        var restoreLair = d.BossLair(golem, "boss_defeated", "d_bossS", "Guardian of the Sunken Ruin", "dungeon",
            ItemKind.Sunstone, "sunstone", d.L(1, 0, 6, 7), "boss_heart");

        d.Def.OnLoad = w =>
        {
            if (w.Save.Has("eye:d_eyeBridge")) RaiseBridge(w, true);
            // chapter six: Corvin went down through the floor of the entrance hall, and the stair he opened stays open
            if (w.Save.Has(Vault.StolenFlag))
            {
                w.Add(new Stairway(new Vector2(RuinStair.Center.X, RuinStair.Center.Y)));
                w.Map.Warps.Add(new Warp { Area = RuinStair, TargetMap = "vault", TargetPos = Vault.EntryPos, TargetFacing = MathHelper.Pi });
            }
            restoreLair(w);
            RuinWing.OnLoad(w);
            if (w.Save.Has("switch:d_swA")) { blockA.Pos = swA.Pos; blockA.Locked = true; }
            if (w.Save.Has("switch:d_swB")) { blockB.Pos = d.LT(0, 1, 3, 3); blockB.Locked = true; }
            // reset unsolved push blocks when re-entering their room
            var startA = blockA.Pos;
            var startB = blockB.Pos;
            w.RoomEntered += room =>
            {
                if (room == new Point(1, 3) && !w.Save.Has("switch:d_swA")) blockA.Pos = startA;
                if (room == new Point(0, 1) && !w.Save.Has("switch:d_swB")) blockB.Pos = startB;
            };
        };
        return d.Def;
    }

    private static void RaiseBridge(GameWorld w, bool instant = false)
    {
        var o = new Point(1 * Map.RoomW, 2 * Map.RoomH);
        for (int y = 3; y <= 4; y++)
        for (int x = 7; x <= 8; x++)
            w.Map[o.X + x, o.Y + y] = Tile.Floor;
        w.RebuildStatic();
        if (!instant)
        {
            w.App.Audio.Play("secret");
            w.Shake(0.3f);
            for (int y = 3; y <= 4; y++)
                w.Poof(new Vector3(o.X + 8f, 0.2f, o.Y + y + 0.5f));
        }
    }
}

/// <summary>Keeps a trickle of arrows coming during the boss fight so the hero can't run dry.</summary>
public sealed class ArrowSpring : Entity
{
    private float _t = 8f;

    public ArrowSpring(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.01f;
    }

    public override void Update(float dt)
    {
        if (!W.Save.HasBow || W.Save.Arrows >= 3) return;
        if (W.All<Pickup>().Any(p => p.Kind == ItemKind.Arrows)) return;
        _t -= dt;
        if (_t <= 0)
        {
            _t = 8f;
            var p = new Pickup(ItemKind.Arrows, Pos) { Life = 30f };
            W.Add(p);
            W.Poof(new Vector3(Pos.X, 0.3f, Pos.Y));
        }
    }

    public override void Draw(Renderer3D r) { }
}
