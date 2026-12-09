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
        var m = new Map("frostpeak", 44, 40, Tile.Snow)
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
            if (x < 2 || x >= m.W - 2 || y < 1 || y >= m.H - 2)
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
        for (int x = 2; x < m.W - 2; x++)
        {
            if (m[x, y] != Tile.Snow) continue;
            if (y >= 27 && y <= 30 && x <= 15) continue;
            if (x >= 8 && x <= 14 && y >= 29 && y <= 35) continue; // camp
            if (x >= 2 && x <= 12 && y >= 9 && y <= 17) continue;  // ledge & crevasse approach
            bool nearPath = false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] == Tile.Path || m[x + dx, y + dy] == Tile.Ice) nearPath = true;
            if (nearPath) continue;
            float h = Hash(x, y, 5);
            if (h < 0.09f) m[x, y] = Tile.Pine;
            else if (h < 0.12f) m[x, y] = Tile.Tree;
            else if (h < 0.135f) m[x, y] = Tile.Boulder;
        }

        // a quiet corner in the south-east where a frost lily grows
        m.Fill(37, 33, 41, 37, Tile.Snow);
        E.Add(new Pickup(ItemKind.FrostLily, C(40, 36), "lily"));

        // props for trees/boulders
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

        def.OnLoad = w =>
        {
            w.Add(new Snowfall());
            // a drift by Pell's tent that has never melted: only a strong wind will shift it (heart piece)
            if (w.Save.Has("got:hp_drift")) return;
            if (w.Save.Has("leaves:fp_drift")) w.Add(new Pickup(ItemKind.HeartPiece, SnowDriftPos, "hp_drift"));
            else w.Add(new LeafPile(SnowDriftPos, null, "fp_drift") { Snow = true, OnBlown = ww => ww.Add(new Pickup(ItemKind.HeartPiece, SnowDriftPos, "hp_drift")) });
        };
        return def;
    }

    public static Npc Pell(Vector2 pos) => new("Old Pell", Models.Owl, pos, 0, w =>
    {
        var s = w.Save;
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
                "Press Q (RB on a gamepad) to switch between your bow and the hookshot.",
            };
        return new[]
        {
            "Going to face Shiverclaw? Listen close.",
            "Its crystal shell turns aside swords and arrows. But when it rears up, there's an iron ring beneath its shell.",
            "Hook that ring and pull! Flip it over, and its belly is soft as snow.",
        };
    });

    // ================================================================== the Glacier Temple
    private static readonly (int cx, int cy)[] Rooms =
    {
        (0, 3), (1, 3), (2, 3),
        (0, 2), (1, 2), (2, 2),
        (0, 1), (1, 1), (2, 1),
        (1, 0),
    };

    public static MapDef Temple()
    {
        var m = new Map("icetemple", 48, 48, Tile.Void)
        {
            IsDungeon = true,
            IceTheme = true,
            Sky = new Color(12, 18, 32),
            Ambient = new Color(232, 238, 252),
            Music = "icetemple",
            DisplayName = "The Glacier Temple",
        };
        var def = new MapDef { Map = m };
        Vector2 O(int cx, int cy) => new(cx * Map.RoomW, cy * Map.RoomH);
        Vector2 L(int cx, int cy, float lx, float ly) => O(cx, cy) + new Vector2(lx, ly);
        Vector2 LT(int cx, int cy, int lx, int ly) => O(cx, cy) + new Vector2(lx + 0.5f, ly + 0.5f);
        void T(int cx, int cy, int lx, int ly, Tile t) => m[cx * Map.RoomW + lx, cy * Map.RoomH + ly] = t;
        void Fill(int cx, int cy, int x0, int y0, int x1, int y1, Tile t)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                T(cx, cy, x, y, t);
        }
        void Add(Entity e) => def.Entities.Add(e);
        void OpenNS(int cx, int cyTop)
        {
            Fill(cx, cyTop, 7, 11, 8, 11, Tile.Floor);
            Fill(cx, cyTop + 1, 7, 0, 8, 0, Tile.Floor);
        }
        void OpenEW(int cxLeft, int cy)
        {
            Fill(cxLeft, cy, 15, 5, 15, 6, Tile.Floor);
            Fill(cxLeft + 1, cy, 0, 5, 0, 6, Tile.Floor);
        }
        bool RoomClear(GameWorld w, int cx, int cy)
        {
            var r = new Point(cx, cy);
            foreach (var e in w.All<Enemy>())
                if (e.CountsForClear && w.Map.RoomOf(e.Pos) == r) return false;
            return true;
        }

        foreach (var (cx, cy) in Rooms)
        {
            Fill(cx, cy, 0, 0, 15, 11, Tile.Wall);
            Fill(cx, cy, 0, 11, 15, 11, Tile.WallLow);
            Fill(cx, cy, 1, 1, 14, 10, Tile.Floor);
        }

        // ---------------- (1,3) entrance
        OpenEW(0, 3); OpenEW(1, 3); OpenNS(1, 2);
        Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "frostpeak", TargetPos = TempleExitPos, TargetFacing = 0 });
        Fill(1, 3, 4, 3, 11, 7, Tile.Ice);
        T(1, 3, 4, 8, Tile.Wall); T(1, 3, 11, 8, Tile.Wall);
        Add(new Fire(LT(1, 3, 3, 2), true));
        Add(new Fire(LT(1, 3, 12, 2), true));
        Add(new Slime(LT(1, 3, 5, 5), true));
        Add(new Slime(LT(1, 3, 10, 4), true));
        Add(new Breakable(LT(1, 3, 1, 10), true));
        Add(new Breakable(LT(1, 3, 14, 10), true));
        Add(new SignPost(LT(1, 3, 6, 9), "Frost-carved words:\n\"On ice, what moves keeps moving. Let the walls do the stopping.\""));

        // ---------------- (0,3) sliding block on ice -> small key
        var keyA = new Chest("i_keyA", LT(0, 3, 6, 4), ItemKind.Key, false, true);
        Add(keyA);
        Fill(0, 3, 2, 2, 13, 9, Tile.Ice);
        T(0, 3, 12, 7, Tile.Wall);
        T(0, 3, 11, 2, Tile.Wall);
        T(0, 3, 13, 2, Tile.Wall);
        var blockA = new PushBlock(LT(0, 3, 3, 7));
        Add(blockA);
        var swA = new FloorSwitch("i_swA", LT(0, 3, 11, 3)) { BlockOnly = true, OnPress = w => keyA.Reveal() };
        Add(swA);
        Add(new Bat(LT(0, 3, 7, 5)));
        Add(new Fire(LT(0, 3, 1, 1), false));

        // ---------------- (2,3) crystal turrets
        Add(new Turret(LT(2, 3, 3, 2)));
        Add(new Turret(LT(2, 3, 12, 2)));
        Add(new Goblin(LT(2, 3, 9, 7), true));
        T(2, 3, 5, 5, Tile.Wall); T(2, 3, 10, 5, Tile.Wall);
        var gemChest = new Chest("i_gems", LT(2, 3, 7, 8), ItemKind.GemRed, false, true);
        Add(gemChest);
        Add(new Trigger(LT(2, 3, 1, 1), "reveal:i_gems", w => RoomClear(w, 2, 3) && w.CurrentRoom == new Point(2, 3), w => gemChest.Reveal()));
        Add(new Breakable(LT(2, 3, 14, 10), true));

        // ---------------- (1,2) chasm hall: hookshot across to the north ledge
        OpenEW(0, 2); OpenEW(1, 2); OpenNS(1, 1);
        Fill(1, 2, 1, 3, 14, 4, Tile.Pit);
        Add(new HookPost(LT(1, 2, 5, 1)));
        Add(new HookPost(LT(1, 2, 10, 7)));
        Add(new Bat(LT(1, 2, 4, 6)));
        Add(new Bat(LT(1, 2, 11, 8)));
        Add(new Breakable(LT(1, 2, 1, 10), true));
        Add(new Breakable(LT(1, 2, 14, 10), true));
        Add(new Fire(LT(1, 2, 1, 1), false));
        Add(new Fire(LT(1, 2, 14, 1), false));
        Add(new Door(DoorKind.Locked, "i_lockA", L(1, 2, 0.5f, 6), true));

        // ---------------- (0,2) hookshot room
        var hookChest = new Chest("i_hookshot", LT(0, 2, 7, 5) + new Vector2(0.5f, 0), ItemKind.Hookshot, true, true);
        Add(hookChest);
        Add(new Goblin(LT(0, 2, 3, 3), true));
        Add(new Goblin(LT(0, 2, 12, 8), true));
        Add(new Archer(LT(0, 2, 3, 8), true));
        Add(new Fire(LT(0, 2, 1, 1), true));
        Add(new Fire(LT(0, 2, 14, 1), true));
        Add(new Door(DoorKind.Shutter, "i_hookE", L(0, 2, 15.5f, 6), true) { OpenCondition = w => RoomClear(w, 0, 2) || w.Save.Has("reveal:i_hookshot"), StartsOpen = true });
        Add(new Trigger(LT(0, 2, 2, 2), "reveal:i_hookshot", w => RoomClear(w, 0, 2) && w.CurrentRoom == new Point(0, 2), w => hookChest.Reveal()));

        // ---------------- (2,2) ice rink -> small key
        Fill(2, 2, 1, 1, 14, 10, Tile.Ice);
        Fill(2, 2, 1, 5, 2, 6, Tile.Floor); // landing by the door
        Fill(2, 2, 11, 1, 13, 3, Tile.Floor);
        T(2, 2, 5, 3, Tile.Wall); T(2, 2, 5, 4, Tile.Wall); T(2, 2, 9, 6, Tile.Wall); T(2, 2, 9, 7, Tile.Wall);
        T(2, 2, 6, 8, Tile.Pit); T(2, 2, 7, 8, Tile.Pit); T(2, 2, 12, 6, Tile.Pit); T(2, 2, 13, 6, Tile.Pit); T(2, 2, 10, 3, Tile.Pit); T(2, 2, 10, 2, Tile.Pit);
        Add(new Chest("i_keyB", LT(2, 2, 12, 2), ItemKind.Key));
        Add(new Slime(LT(2, 2, 7, 4), true));
        Add(new Slime(LT(2, 2, 11, 9), true));

        // ---------------- (1,1) antechamber
        OpenEW(0, 1); OpenEW(1, 1); OpenNS(1, 0);
        foreach (var (px, py) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) T(1, 1, px, py, Tile.Wall);
        Add(new Turret(LT(1, 1, 2, 2)));
        Add(new Turret(LT(1, 1, 13, 9)));
        Add(new Goblin(LT(1, 1, 8, 5), true));
        Add(new Bat(LT(1, 1, 6, 7)));
        Add(new Fire(LT(1, 1, 6, 1), true));
        Add(new Fire(LT(1, 1, 9, 1), true));
        Add(new Breakable(LT(1, 1, 1, 10), true));
        Add(new Breakable(LT(1, 1, 14, 10), true));
        Add(new Door(DoorKind.Locked, "i_lockB", L(1, 1, 15.5f, 6), true));
        Add(new Door(DoorKind.Boss, "i_boss", L(1, 1, 8, 0.5f), false));

        // ---------------- (0,1) the chasm island -> heart container
        Fill(0, 1, 6, 1, 10, 10, Tile.Pit);
        Fill(0, 1, 1, 1, 5, 2, Tile.Pit);
        Fill(0, 1, 1, 9, 5, 10, Tile.Pit);
        Add(new HookPost(LT(0, 1, 4, 5)));
        Add(new HookPost(LT(0, 1, 12, 6)));
        Add(new Chest("i_heart", LT(0, 1, 2, 4), ItemKind.HeartContainer));
        Add(new Bat(LT(0, 1, 8, 3)));
        Add(new Bat(LT(0, 1, 8, 8)));

        // ---------------- (2,1) big key: slide the block onto the switch
        var bigKey = new Chest("i_bigkey", LT(2, 1, 4, 7) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        Add(bigKey);
        Fill(2, 1, 2, 2, 13, 9, Tile.Ice);
        T(2, 1, 11, 3, Tile.Wall);
        T(2, 1, 10, 9, Tile.Wall);
        var blockB = new PushBlock(LT(2, 1, 4, 3));
        Add(blockB);
        var swB = new FloorSwitch("i_swB", LT(2, 1, 10, 8)) { BlockOnly = true, OnPress = w => bigKey.Reveal() };
        Add(swB);
        Add(new Turret(LT(2, 1, 13, 1)));
        Add(new Turret(LT(2, 1, 1, 10)));

        // ---------------- (1,0) Shiverclaw's den
        Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        foreach (var (px, py) in new[] { (2, 2), (13, 2), (2, 8), (13, 8) }) T(1, 0, px, py, Tile.Wall);
        var crab = new Crab(L(1, 0, 8, 4.5f));
        Add(crab);
        foreach (var (px, py) in new[] { (1, 1), (14, 1), (1, 10), (14, 10) }) Add(new Breakable(LT(1, 0, px, py), true, ItemKind.Heart));
        Add(new Fire(LT(1, 0, 4, 1), true));
        Add(new Fire(LT(1, 0, 11, 1), true));
        Add(new Door(DoorKind.Shutter, "i_bossS", L(1, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has("crab_defeated") || !crab.Awake,
        });
        crab.OnDefeated = w =>
        {
            w.Save.Set("crab_defeated");
            w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 9.5f), "crab_heart"));
            w.Add(new Pickup(ItemKind.Snowheart, crab.Pos, "snowheart"));
            w.App.Audio.PlayMusic("icetemple");
            w.App.Audio.Play("secret");
        };
        crab.OnAwake = w => w.App.Play.Banner("SHIVERCLAW", "Keeper of the Snowheart", true);
        Add(new Trigger(L(1, 0, 8, 6), null, w => w.CurrentRoom == new Point(1, 0) && !w.Save.Has("crab_defeated") && w.Player.Pos.Y < 9.2f, w => crab.Wake()));

        def.OnLoad = w =>
        {
            if (w.Save.Has("crab_defeated"))
            {
                crab.Dead = true;
                if (!w.Save.Has("got:snowheart")) w.Add(new Pickup(ItemKind.Snowheart, crab.Pos, "snowheart"));
                if (!w.Save.Has("got:crab_heart")) w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 9.5f), "crab_heart"));
            }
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
