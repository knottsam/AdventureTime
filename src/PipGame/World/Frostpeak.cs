using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>Chapter two: Frostpeak Pass and the Glacier Temple.</summary>
public static class Frostpeak
{
    public static readonly Vector2 SnowDriftPos = new(9.5f, 30.5f);
    public static readonly Vector2 EntryPos = new(2.6f, 29.5f);
    public static readonly Vector2 TempleExitPos = new(22.5f, 4.3f);
    public static readonly Vector2 TempleEntryPos = new(24.0f, 45.4f);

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

    // ================================================================== Frostpeak Pass
    public static MapDef Build()
    {
        var m = new Map("frostpeak", Lodge.FrostW, Lodge.FrostH, Tile.Snow)
        {
            Snowy = true,
            Sky = new Color(176, 204, 236),
            Ambient = new Color(240, 244, 255),
            Music = "frostpeak",
            DisplayName = "Frostpeak Pass",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // snowy forest rim
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (x < 2 || x >= m.W - 2 || y < 1 || y >= m.H - 2 || x == Lodge.OldW - 2 || x == Lodge.OldW - 1) // and the pass's old east edge, still woods
                m[x, y] = Hash(x, y) < 0.55f ? Tile.Pine : Tile.Tree;
        // way back to the meadow (west)
        m.Fill(0, 28, 1, 30, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(0, 28, 1, 3), TargetMap = "overworld", TargetPos = Maps.EastTrailPos, TargetFacing = -MathHelper.PiOver2 });

        // summit plateau with the temple, behind a cliff band
        for (int x = 2; x <= 41; x++) m[x, 8] = Tile.Cliff;
        m.Fill(31, 8, 33, 8, Tile.Path);
        m.Fill(31, 9, 33, 9, Tile.Path);
        m.AddProp(Models.IceArch, Matrix.CreateTranslation(22.5f, 0, 2.55f));
        m[20, 2] = Tile.Solid; m[21, 2] = Tile.Solid; m[23, 2] = Tile.Solid; m[24, 2] = Tile.Solid;
        m.Warps.Add(new Warp { Area = new Rectangle(22, 2, 1, 1), TargetMap = "icetemple", TargetPos = TempleEntryPos, TargetFacing = MathHelper.Pi });
        m.Fill(22, 3, 22, 7, Tile.Path);
        m.Fill(22, 6, 33, 6, Tile.Path);
        m.Fill(33, 6, 33, 7, Tile.Path);
        foreach (var (px, py) in new[] { (18, 4), (26, 4), (18, 7), (26, 7) })
        {
            m[px, py] = Tile.Solid;
            m.AddProp(Models.IcePillar, Matrix.CreateTranslation(px + 0.5f, 0, py + 0.5f));
        }
        foreach (var (sx, sy) in new[] { (11, 4), (36, 3) })
        {
            m[sx, sy] = Tile.Solid;
            m.AddProp(Models.Snowman, Matrix.CreateRotationY(0.3f) * Matrix.CreateTranslation(sx + 0.5f, 0, sy + 0.5f));
        }
        E.Add(new Goblin(C(16, 5), true));
        E.Add(new Goblin(C(29, 4), true));
        E.Add(new Archer(C(22, 5) + new Vector2(2, 0), true));
        E.Add(new SignPost(C(20, 4), "THE GLACIER TEMPLE\nWithin sleeps Shiverclaw, keeper of the Snowheart. Its shell turns any blade."));

        // a hidden ledge over a crevasse (west), reached with the hookshot
        m.Fill(2, 12, 11, 14, Tile.Pit);
        for (int y = 9; y <= 11; y++) m[12, y] = Tile.Pine;
        for (int y = 12; y <= 14; y++) m[12, y] = Tile.Pine;
        E.Add(new Chest("fp_ledge", C(5, 10), ItemKind.Purse));
        E.Add(new HookPost(C(8, 10)));
        E.Add(new HookPost(C(4, 16)));

        // frozen lake in the middle
        for (int y = 14; y <= 26; y++)
        for (int x = 14; x <= 34; x++)
        {
            float dx = (x + 0.5f - 24.5f) / 9.2f, dy = (y + 0.5f - 20.5f) / 5.4f;
            if (dx * dx + dy * dy < 1f) m[x, y] = Tile.Ice;
        }
        foreach (var (bx, by) in new[] { (21, 19), (28, 21), (24, 17), (18, 21) })
            m[bx, by] = Tile.Boulder;
        E.Add(new Pickup(ItemKind.HeartPiece, C(31, 19), "hp_lake"));

        // the path: camp -> around the lake -> up the east side -> summit
        m.Fill(2, 29, 14, 29, Tile.Path);
        m.Fill(14, 27, 14, 29, Tile.Path);
        m.Fill(14, 27, 36, 27, Tile.Path);
        m.Fill(36, 10, 36, 27, Tile.Path);
        m.Fill(32, 10, 36, 10, Tile.Path);

        // Pell's camp
        m.Fill(9, 32, 11, 33, Tile.Solid);
        m.AddProp(Models.Tent, Matrix.CreateTranslation(10.5f, 0, 33f));
        E.Add(new Fire(C(13, 32), true));
        E.Add(Pell(C(12, 30) + new Vector2(0.4f, 0.3f)));
        E.Add(new SignPost(C(5, 27), "FROSTPEAK PASS\nThe Glacier Temple lies at the summit. Mind the ice!"));

        // a snowy patch ringed by a crack in the ice (south, below the lake): a jump across (heart piece)
        for (int y = 31; y <= 35; y++)
            for (int x = 27; x <= 31; x++)
                m[x, y] = x == 27 || x == 31 || y == 31 || y == 35 ? Tile.Pit : Tile.Snow;
        E.Add(new Pickup(ItemKind.HeartPiece, C(29, 33), "hp_crevasse"));

        // a warm spring that never freezes, with a rock in the middle too far to jump to (heart piece, for a swimmer)
        m.Fill(26, 15, 30, 19, Tile.Water);
        m[28, 17] = Tile.Snow;
        E.Add(new Pickup(ItemKind.HeartPiece, C(28, 17), "hp_spring"));
        E.Add(new SignPost(C(25, 17), "THE WARM SPRING\nIt never freezes, even in deep winter. Too deep to wade."));

        // east ridge
        for (int y = 12; y <= 24; y++)
            for (int x = 39; x <= 41; x++)
                m[x, y] = Tile.Cliff;

        // enemies
        E.Add(new Slime(C(14, 23), true));
        E.Add(new Slime(C(31, 25), true));
        E.Add(new Slime(C(20, 12), true));
        E.Add(new Goblin(C(34, 19), true));
        E.Add(new Goblin(C(28, 12), true));
        E.Add(new Bat(C(9, 21)));
        E.Add(new Bat(C(35, 14)));
        E.Add(new Bat(C(19, 16)));
        E.Add(new Archer(C(37, 11), true));
        foreach (var (bx, by) in new[] { (6, 34), (7, 34), (16, 33), (30, 30), (31, 30) })
            E.Add(new Breakable(C(bx, by), false));

        // scattered snowy trees and boulders, avoiding the path, lake and crevasse
        for (int y = 9; y < m.H - 2; y++)
        for (int x = 2; x < Lodge.OldW - 2; x++) // the old pass only: the lodge scatters its own ground
        {
            if (m[x, y] != Tile.Snow) continue;
            if (y >= 27 && y <= 30 && x <= 15) continue;
            if (x >= 8 && x <= 14 && y >= 29 && y <= 35) continue; // camp
            if (x >= 2 && x <= 12 && y >= 9 && y <= 17) continue;  // ledge & crevasse approach
            if (x >= 25 && x <= 33 && y >= 29 && y <= 37) continue; // the ringed patch
            bool nearPath = false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] == Tile.Path || m[x + dx, y + dy] == Tile.Ice) nearPath = true;
            if (nearPath) continue;
            if (E.Any(e => e is Enemy && (int)e.Pos.X == x && (int)e.Pos.Y == y)) continue; // never on top of a foe
            float h = Hash(x, y, 5);
            if (h < 0.09f) m[x, y] = Tile.Pine;
            else if (h < 0.12f) m[x, y] = Tile.Tree;
            else if (h < 0.135f) m[x, y] = Tile.Boulder;
        }

        // a quiet corner in the south-east where a frost lily grows
        m.Fill(37, 33, 41, 37, Tile.Snow);
        E.Add(new Pickup(ItemKind.FrostLily, C(40, 36), "lily"));

        // the Icicle Grotto, in the cliff above Pell's ledge (only the hookshot gets you there)
        Caves.Mouth(m, "icicle");

        // Hoarfrost Lodge and the woods east of the old edge
        Lodge.Grow(m, E);

        SnowProps(m);

        def.OnLoad = w =>
        {
            Lodge.OnLoad(w);
            w.Add(new Snowfall());
            // a drift by Pell's tent that has never melted: only a strong wind will shift it (heart piece)
            if (w.Save.Has("got:hp_drift")) return;
            if (w.Save.Has("leaves:fp_drift")) w.Add(new Pickup(ItemKind.HeartPiece, SnowDriftPos, "hp_drift"));
            else w.Add(new LeafPile(SnowDriftPos, null, "fp_drift") { Snow = true, OnBlown = ww => ww.Add(new Pickup(ItemKind.HeartPiece, SnowDriftPos, "hp_drift")) });
        };
        return def;
    }

    /// <summary>One prop for each snowy pine, tree and boulder, and a few frosted tufts (Frostpeak and the Upper Slopes).</summary>
    public static void SnowProps(Map m)
    {
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var t = m[x, y];
            float s = 0.85f + Hash(x, y, 7) * 0.35f;
            float rot = Hash(x, y, 8) * MathHelper.TwoPi;
            var jitter = new Vector3((Hash(x, y, 11) - 0.5f) * 0.25f, 0, (Hash(x, y, 12) - 0.5f) * 0.25f);
            var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(new Vector3(x + 0.5f, 0, y + 0.5f) + jitter);
            if (t == Tile.Pine) m.AddProp(Models.SnowPine, at);
            else if (t == Tile.Tree) m.AddProp(Models.SnowTree, at);
            else if (t == Tile.Boulder) m.AddProp(Models.SnowBoulder, Matrix.CreateScale(0.9f + Hash(x, y, 7) * 0.2f) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
            else if (t == Tile.Snow && Hash(x, y, 9) < 0.05f)
                m.AddProp(Models.GrassTuft, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f), new Color(200, 220, 230), false);
        }
    }

    public static Npc Pell(Vector2 pos) => new("Old Pell", Models.Owl, pos, 0, w => Story.WithAside(w, PellLines(w), w.Save.Chapter == 2, Story.PellAside, Story.PellLine));

    private static string[] PellLines(GameWorld w)
    {
        var s = w.Save;
        if (Vault.ColourGone(s) && s.Has("got:galestone"))
            return new[] { "Hoo. The snow's gone grey, and the wind's stopped dead. The mountain doesn't like it, Pip. It wants its seasons back." };
        if (s.Has("got:galestone"))
            return new[] { "Hoo! Feel that wind turn. Autumn, then winter, right on time. The mountain likes its seasons in the proper order." };
        if (s.Has("chapter3_done") && !s.Has("got:hp_drift"))
            return new[]
            {
                "Hoo. Storm owl up in the clouds, is it? I knew one once. Terrible temper. Lovely feathers.",
                "Funny thing: that drift by my tent hasn't melted since the day the temple woke. Packed hard as stone. No spade will shift it.",
                s.HasFan ? "But a good strong wind might. Is that a fan in your pack?" : "It'd take a proper gale to blow it away, I reckon.",
            };
        if (s.Has("chapter3_done"))
            return new[] { "Hoo! You blew my old drift clean away. If you meet that storm owl, give it a gust from me." };
        if (s.Has("got:snowheart"))
            return new[] { "Hoo! The mountain breathes easy again. Spring will come to Frostpeak after all." };
        if (!s.HasHookshot)
            return new[]
            {
                "Hoo, hoo. A fox! Not many climb Frostpeak these days.",
                "Ever since Shiverclaw woke, the temple has been breathing out this frost. It'll smother your meadow before long.",
                "They say a HOOKSHOT lies inside the temple. Fire its chain at wooden posts and it'll reel you right across a chasm.",
                "And the frozen lake? Once you get sliding on ice, you keep sliding. Tread gently.",
                "Oh, and years ago I dropped my PURSE on a ledge over the crevasse to the west. Couldn't reach it. If you ever can, I'd be grateful.",
            };
        if (!s.HasBigKey("icetemple"))
            return new[]
            {
                "Ah, the hookshot! Try it on that old post by the crevasse to the west. I dropped a purse up on that ledge years ago.",
                "Press {Swap} to switch between your bow and the hookshot.",
            };
        return new[]
        {
            "Going to face Shiverclaw? Listen close.",
            "Its crystal shell turns aside swords and arrows. But when it rears up, there's an iron ring beneath its shell.",
            "Hook that ring and pull! Flip it over, and its belly is soft as snow.",
        };
    }

    // ================================================================== the Glacier Temple
    /// <summary>How many room cells east of the temple its lower floor, the Undercroft, lies.</summary>
    public const int Below = 3;
    /// <summary>Set once Pip has climbed from the Undercroft into the hookshot room, lifting the lid off that stair.</summary>
    public const string UndercroftOpenFlag = "i_undercroft_open";

    public static MapDef Temple()
    {
        // two floors: the temple (cells 0-2) and, three cells east, the Undercroft below it, each
        // basement room under the room above it (so a hole in the chasm hall drops straight down)
        var m = new Map("icetemple", 96, 48, Tile.Void)
        {
            IsDungeon = true,
            IceTheme = true,
            Sky = new Color(12, 18, 32),
            Ambient = new Color(232, 238, 252),
            Music = "icetemple",
            DisplayName = "The Glacier Temple",
        };
        m.Floors.Add(new Map.Floor { Name = "1F", Cells = new Rectangle(0, 0, 3, 4) });
        m.Floors.Add(new Map.Floor { Name = "B1", Cells = new Rectangle(Below, 0, 3, 4) });
        var d = new RoomBuilder(m, RoomBuilder.StandardRooms.Concat(new[] { (Below + 0, 2), (Below + 1, 2), (Below + 2, 2) }).Concat(Undercroft.Cells).ToArray());
        var def = d.Def;

        // ---------------- (1,3) entrance
        d.OpenEW(0, 3); d.OpenEW(1, 3); d.OpenNS(1, 2);
        d.Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "frostpeak", TargetPos = TempleExitPos, TargetFacing = 0 });
        d.Fill(1, 3, 4, 3, 11, 7, Tile.Ice);
        d.T(1, 3, 4, 8, Tile.Wall); d.T(1, 3, 11, 8, Tile.Wall);
        d.Add(new Fire(d.LT(1, 3, 3, 2), true));
        d.Add(new Fire(d.LT(1, 3, 12, 2), true));
        d.Add(new Slime(d.LT(1, 3, 5, 5), true));
        d.Add(new Slime(d.LT(1, 3, 10, 4), true));
        d.Add(new Breakable(d.LT(1, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 10), true));
        d.Add(new SignPost(d.LT(1, 3, 6, 9), "Frost-carved words:\n\"On ice, what moves keeps moving. Let the walls do the stopping.\""));

        // ---------------- (0,3) sliding block on ice -> small key
        var keyA = new Chest("i_keyA", d.LT(0, 3, 6, 4), ItemKind.Key, false, true);
        d.Add(keyA);
        d.Fill(0, 3, 2, 2, 13, 9, Tile.Ice);
        d.T(0, 3, 12, 7, Tile.Wall);
        d.T(0, 3, 11, 2, Tile.Wall);
        d.T(0, 3, 13, 2, Tile.Wall);
        var blockA = new PushBlock(d.LT(0, 3, 3, 7));
        d.Add(blockA);
        var swA = new FloorSwitch("i_swA", d.LT(0, 3, 11, 3)) { BlockOnly = true, OnPress = w => keyA.Reveal() };
        d.Add(swA);
        d.Add(new Bat(d.LT(0, 3, 7, 5)));
        d.Add(new Fire(d.LT(0, 3, 1, 1), false));

        // ---------------- (2,3) crystal turrets, and the frozen moat (built with the Undercroft's thaw)
        d.Add(new Turret(d.LT(2, 3, 3, 2)));
        d.Add(new Turret(d.LT(2, 3, 12, 2)));
        d.Add(new Goblin(d.LT(2, 3, 6, 7), true)); // clear of the frozen moat (Undercroft.Build)
        d.T(2, 3, 5, 5, Tile.Wall); d.T(2, 3, 10, 5, Tile.Wall);
        var gemChest = new Chest("i_gems", d.LT(2, 3, 7, 8), ItemKind.GemRed, false, true);
        d.Add(gemChest);
        d.Add(new Trigger(d.LT(2, 3, 1, 1), "reveal:i_gems", w => d.RoomClear(w, 2, 3) && w.CurrentRoom == new Point(2, 3), w => gemChest.Reveal()));
        d.Add(new Breakable(d.LT(2, 3, 7, 10), true)); // clear of the moat's ring

        // ---------------- (1,2) chasm hall: hookshot across to the north ledge
        d.OpenEW(0, 2); d.OpenEW(1, 2); d.OpenNS(1, 1);
        d.Fill(1, 2, 1, 3, 14, 4, Tile.Pit);
        d.Add(new HookPost(d.LT(1, 2, 5, 1)));
        d.Add(new HookPost(d.LT(1, 2, 10, 7)));
        d.Add(new Bat(d.LT(1, 2, 4, 6)));
        d.Add(new Bat(d.LT(1, 2, 11, 8)));
        d.Add(new Breakable(d.LT(1, 2, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 10), true));
        d.Add(new Fire(d.LT(1, 2, 1, 1), false));
        d.Add(new Fire(d.LT(1, 2, 14, 1), false));
        d.Add(new Door(DoorKind.Locked, "i_lockA", d.L(1, 2, 0.5f, 6), true));

        // ---------------- (0,2) hookshot room
        var hookChest = new Chest("i_hookshot", d.LT(0, 2, 7, 5) + new Vector2(0.5f, 0), ItemKind.Hookshot, true, true);
        d.Add(hookChest);
        d.Add(new Goblin(d.LT(0, 2, 3, 3), true));
        d.Add(new Goblin(d.LT(0, 2, 12, 8), true));
        d.Add(new Archer(d.LT(0, 2, 3, 8), true));
        d.Add(new Fire(d.LT(0, 2, 1, 1), true));
        d.Add(new Fire(d.LT(0, 2, 14, 1), true));
        d.Add(new Door(DoorKind.Shutter, "i_hookE", d.L(0, 2, 15.5f, 6), true) { OpenCondition = w => d.RoomClear(w, 0, 2) || w.Save.Has("reveal:i_hookshot"), StartsOpen = true });
        d.Add(new Trigger(d.LT(0, 2, 2, 2), "reveal:i_hookshot", w => d.RoomClear(w, 0, 2) && w.CurrentRoom == new Point(0, 2), w => hookChest.Reveal()));
        // a stair down to the Undercroft, sealed with a stone lid until Pip climbs up to it from below
        d.Add(new Stairs(d.LT(0, 2, 3, 1), true, d.L(Below + 0, 2, 3.5f, 2.6f), 0) { IsOpen = w => w.Save.Has(UndercroftOpenFlag) });

        // ---------------- (2,2) ice rink -> the stair down
        d.Fill(2, 2, 1, 1, 14, 10, Tile.Ice);
        d.Fill(2, 2, 1, 5, 2, 6, Tile.Floor); // landing by the door
        d.Fill(2, 2, 11, 1, 13, 3, Tile.Floor);
        d.T(2, 2, 5, 3, Tile.Wall); d.T(2, 2, 5, 4, Tile.Wall); d.T(2, 2, 9, 6, Tile.Wall); d.T(2, 2, 9, 7, Tile.Wall);
        d.T(2, 2, 6, 8, Tile.Pit); d.T(2, 2, 7, 8, Tile.Pit); d.T(2, 2, 12, 6, Tile.Pit); d.T(2, 2, 13, 6, Tile.Pit); d.T(2, 2, 10, 3, Tile.Pit); d.T(2, 2, 10, 2, Tile.Pit);
        d.Add(new Slime(d.LT(2, 2, 7, 4), true));
        d.Add(new Slime(d.LT(2, 2, 11, 9), true));
        // where the key once lay, a stair goes down to the Undercroft
        d.Add(new Stairs(d.LT(2, 2, 12, 1), true, d.L(Below + 2, 2, 12.5f, 2.6f), 0));

        // ================ B1, the Undercroft: three caverns under the middle row, each under the room above it
        // the chasm hall's chasm is a hole straight down into the drop cavern
        m.Drops.Add(new Map.Drop { Area = new Rectangle(1 * Map.RoomW + 1, 2 * Map.RoomH + 3, 14, 2), Offset = new Vector2(Below * Map.RoomW, 0) });
        d.OpenEW(Below + 0, 2); d.OpenEW(Below + 1, 2);

        // ---------------- (B+2,2) the stair cavern, under the rink
        d.Add(new Stairs(d.LT(Below + 2, 2, 12, 1), false, d.L(2, 2, 12.5f, 2.6f), 0));
        d.Fill(Below + 2, 2, 2, 7, 7, 10, Tile.Ice);
        d.T(Below + 2, 2, 9, 3, Tile.Wall); d.T(Below + 2, 2, 9, 4, Tile.Wall);
        d.Add(new Goblin(d.LT(Below + 2, 2, 5, 4), true));
        d.Add(new Goblin(d.LT(Below + 2, 2, 11, 8), true));
        d.Add(new Bat(d.LT(Below + 2, 2, 7, 6)));
        d.Add(new Fire(d.LT(Below + 2, 2, 1, 1), true));
        d.Add(new Fire(d.LT(Below + 2, 2, 14, 10), true));
        d.Add(new Breakable(d.LT(Below + 2, 2, 14, 1), true));

        // ---------------- (B+1,2) the drop cavern, under the chasm hall: a snowdrift catches whoever falls
        d.Fill(Below + 1, 2, 1, 3, 14, 4, Tile.Snow);
        d.Fill(Below + 1, 2, 3, 7, 12, 9, Tile.Ice);
        d.T(Below + 1, 2, 4, 8, Tile.Wall); d.T(Below + 1, 2, 11, 8, Tile.Wall);
        d.Add(new Slime(d.LT(Below + 1, 2, 6, 7), true));
        d.Add(new Slime(d.LT(Below + 1, 2, 10, 6), true));
        d.Add(new Fire(d.LT(Below + 1, 2, 1, 1), true));
        d.Add(new Fire(d.LT(Below + 1, 2, 14, 1), true));
        d.Add(new SignPost(d.LT(Below + 1, 2, 5, 10), "Scratched into the ice:\n\"Fell down here too, did you? The stair up is east. The way on is west. South, the old meltwater halls.\""));

        // ---------------- (B+0,2) the hook gallery, under the hookshot room: hook across for the key,
        // then climb the stair, whose lid lifts away from below, into the hookshot room
        d.Fill(Below + 0, 2, 6, 1, 9, 10, Tile.Pit);
        d.Add(new HookPost(d.LT(Below + 0, 2, 4, 6)));
        d.Add(new HookPost(d.LT(Below + 0, 2, 11, 4)));
        d.Add(new Chest("i_keyB", d.LT(Below + 0, 2, 2, 8), ItemKind.Key));
        d.Add(new Stairs(d.LT(Below + 0, 2, 3, 1), false, d.L(0, 2, 3.5f, 2.6f), 0) { OnUse = w => w.Save.Set(UndercroftOpenFlag) });
        d.Add(new Bat(d.LT(Below + 0, 2, 7, 3)));
        d.Add(new Bat(d.LT(Below + 0, 2, 8, 8)));
        d.Add(new Fire(d.LT(Below + 0, 2, 14, 1), true));
        d.Add(new Fire(d.LT(Below + 0, 2, 14, 10), true));

        // ---------------- (1,1) antechamber
        d.OpenEW(0, 1); d.OpenEW(1, 1); d.OpenNS(1, 0);
        foreach (var (px, py) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) d.T(1, 1, px, py, Tile.Wall);
        d.Add(new Turret(d.LT(1, 1, 2, 2)));
        d.Add(new Turret(d.LT(1, 1, 13, 9)));
        d.Add(new Goblin(d.LT(1, 1, 8, 5), true));
        d.Add(new Bat(d.LT(1, 1, 6, 7)));
        d.Add(new Fire(d.LT(1, 1, 6, 1), true));
        d.Add(new Fire(d.LT(1, 1, 9, 1), true));
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true));
        d.Add(new Door(DoorKind.Locked, "i_lockB", d.L(1, 1, 15.5f, 6), true));
        d.Add(new Door(DoorKind.Boss, "i_boss", d.L(1, 1, 8, 0.5f), false));

        // ---------------- (0,1) the chasm island -> heart container
        d.Fill(0, 1, 6, 1, 10, 10, Tile.Pit);
        d.Fill(0, 1, 1, 1, 5, 2, Tile.Pit);
        d.Fill(0, 1, 1, 9, 5, 10, Tile.Pit);
        d.Add(new HookPost(d.LT(0, 1, 4, 5)));
        d.Add(new HookPost(d.LT(0, 1, 12, 6)));
        d.Add(new Chest("i_heart", d.LT(0, 1, 2, 4), ItemKind.HeartContainer));
        d.Add(new Bat(d.LT(0, 1, 8, 3)));
        d.Add(new Bat(d.LT(0, 1, 8, 8)));

        // ---------------- (2,1) big key: slide the block onto the switch
        var bigKey = new Chest("i_bigkey", d.LT(2, 1, 4, 7) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        d.Add(bigKey);
        d.Fill(2, 1, 2, 2, 13, 9, Tile.Ice);
        d.T(2, 1, 11, 3, Tile.Wall);
        d.T(2, 1, 10, 9, Tile.Wall);
        var blockB = new PushBlock(d.LT(2, 1, 4, 3));
        d.Add(blockB);
        var swB = new FloorSwitch("i_swB", d.LT(2, 1, 10, 8)) { BlockOnly = true, OnPress = w => bigKey.Reveal() };
        d.Add(swB);
        d.Add(new Turret(d.LT(2, 1, 13, 1)));
        d.Add(new Turret(d.LT(2, 1, 1, 10)));

        // ---------------- (1,0) Shiverclaw's den
        d.Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        foreach (var (px, py) in new[] { (2, 2), (13, 2), (2, 8), (13, 8) }) d.T(1, 0, px, py, Tile.Wall);
        var crab = new Crab(d.L(1, 0, 8, 4.5f));
        d.Add(crab);
        foreach (var (px, py) in new[] { (1, 1), (14, 1), (1, 10), (14, 10) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Heart));
        d.Add(new Fire(d.LT(1, 0, 4, 1), true));
        d.Add(new Fire(d.LT(1, 0, 11, 1), true));
        var restoreLair = d.BossLair(crab, "crab_defeated", "i_bossS", "Keeper of the Snowheart", "icetemple",
            ItemKind.Snowheart, "snowheart", d.L(1, 0, 3.5f, 9.5f), "crab_heart");

        Undercroft.Build(d, m);

        def.OnLoad = w =>
        {
            restoreLair(w);
            Undercroft.OnLoad(w);
            if (w.Save.Has("switch:i_swA")) { blockA.Pos = swA.Pos; blockA.Locked = true; }
            if (w.Save.Has("switch:i_swB")) { blockB.Pos = swB.Pos; blockB.Locked = true; }
            var startA = blockA.Pos;
            var startB = blockB.Pos;
            w.RoomEntered += room =>
            {
                if (room == new Point(0, 3) && !w.Save.Has("switch:i_swA")) blockA.Pos = startA;
                if (room == new Point(2, 1) && !w.Save.Has("switch:i_swB")) blockB.Pos = startB;
            };
        };
        return def;
    }
}
