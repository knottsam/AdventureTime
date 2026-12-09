using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>Chapter three: Cinder Peak and Ember Keep, Corvin Ashfeather's lair.</summary>
public static class Cinder
{
    public static readonly Vector2 EntryPos = new(41.4f, 25.9f);
    public static readonly Vector2 KeepExitPos = new(21.5f, 4.3f);
    public static readonly Vector2 KeepEntryPos = new(24.0f, 45.4f);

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

    // ================================================================== Cinder Peak
    public static MapDef Build()
    {
        var m = new Map("cinder", 44, 40, Tile.Ash)
        {
            Volcanic = true,
            Sky = new Color(70, 40, 44),
            Ambient = new Color(255, 236, 226),
            Music = "cinder",
            DisplayName = "Cinder Peak",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // rim of charred trees and obsidian
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (x < 2 || x >= m.W - 2 || y < 1 || y >= m.H - 2)
                m[x, y] = Hash(x, y) < 0.6f ? Tile.Tree : Tile.Boulder;
        // way back east to the meadow
        m.Fill(42, 25, 43, 26, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(43, 25, 1, 2), TargetMap = "overworld", TargetPos = Maps.WestTrailPos, TargetFacing = MathHelper.PiOver2 });

        // the keep at the summit, behind a basalt cliff
        for (int x = 2; x <= 41; x++) m[x, 8] = Tile.Cliff;
        m.Fill(20, 8, 22, 8, Tile.Path);
        m.AddProp(Models.ObsidianArch, Matrix.CreateTranslation(21.5f, 0, 2.55f));
        m[19, 2] = Tile.Solid; m[20, 2] = Tile.Solid; m[22, 2] = Tile.Solid; m[23, 2] = Tile.Solid;
        m.Warps.Add(new Warp { Area = new Rectangle(21, 2, 1, 1), TargetMap = "emberkeep", TargetPos = KeepEntryPos, TargetFacing = MathHelper.Pi });
        m.Fill(21, 3, 21, 9, Tile.Path);
        // lava pools either side of the keep path
        m.Fill(5, 3, 15, 6, Tile.Lava);
        m.Fill(27, 3, 37, 6, Tile.Lava);
        foreach (var (px, py) in new[] { (17, 4), (25, 4), (17, 7), (25, 7) })
        {
            m[px, py] = Tile.Solid;
            m.AddProp(Models.ObsidianPillar, Matrix.CreateTranslation(px + 0.5f, 0, py + 0.5f));
        }
        // an island in the west lava pool (heart piece)
        m.Fill(9, 4, 10, 5, Tile.Ash);
        E.Add(new HookPost(C(9, 4)));
        E.Add(new HookPost(C(17, 5)));
        E.Add(new Pickup(ItemKind.HeartPiece, C(10, 4), "hp_lava"));
        E.Add(new Goblin(C(18, 6)) { Fire = true });
        E.Add(new Goblin(C(24, 6)) { Fire = true });
        E.Add(new SignPost(C(19, 3) + new Vector2(0, 1), "EMBER KEEP\nTurn back, fox. - C.A."));

        // the river of lava across the middle, with one stone bridge
        for (int x = 2; x <= 41; x++)
        {
            int wobble = (int)(MathF.Sin(x * 0.5f) * 1.2f);
            for (int y = 17 + wobble; y <= 19 + wobble; y++) m[x, y] = Tile.Lava;
        }
        for (int y = 14; y <= 22; y++) { m[30, y] = Tile.Path; m[31, y] = Tile.Path; }

        // a lava pool in the south-west with an island (hookshot)
        m.Fill(6, 23, 15, 28, Tile.Lava);
        m.Fill(9, 25, 11, 26, Tile.Ash);
        E.Add(new Chest("cp_island", C(10, 25), ItemKind.Pickaxe));
        E.Add(new HookPost(C(9, 26)));
        E.Add(new HookPost(C(17, 25)));

        // a cracked boulder sealing a little cave (bombs)
        for (int x = 3; x <= 9; x++) { m[x, 30] = Tile.Boulder; m[x, 35] = Tile.Boulder; }
        for (int y = 30; y <= 35; y++) { m[3, y] = Tile.Boulder; m[9, y] = Tile.Boulder; }
        m[6, 30] = Tile.Ash;
        E.Add(new CrackedWall("cp_cave", C(6, 30), false, true));
        E.Add(new Chest("cp_cave", C(6, 33), ItemKind.FireOpal));

        // paths: entry -> camp -> bridge -> zigzag up to the keep
        m.Fill(28, 25, 43, 26, Tile.Path);
        m.Fill(30, 22, 31, 26, Tile.Path);
        m.Fill(21, 10, 31, 10, Tile.Path);
        m.Fill(30, 10, 31, 14, Tile.Path);

        // Dagny's mining camp
        E.Add(Dagny(C(36, 28) + new Vector2(0, 0.2f)));
        E.Add(new Fire(C(38, 29), true));
        foreach (var (bx, by) in new[] { (34, 30), (35, 30) })
        {
            m[bx, by] = Tile.Solid;
            m.AddProp(Models.Barrel, Matrix.CreateTranslation(bx + 0.5f, 0, by + 0.5f));
        }
        E.Add(new SignPost(C(39, 24), "CINDER PEAK\nThe ground is hot. Mind the lava!"));

        // fire vents along the climb
        E.Add(new FireVent(C(30, 12), 0));
        E.Add(new FireVent(C(31, 13), 2));
        E.Add(new FireVent(C(25, 10), 1));
        E.Add(new FireVent(C(27, 10), 3));

        // enemies
        E.Add(new Slime(C(25, 27)) { Fire = true });
        E.Add(new Slime(C(20, 31)) { Fire = true });
        E.Add(new Slime(C(14, 13)) { Fire = true });
        E.Add(new Goblin(C(35, 14)) { Fire = true });
        E.Add(new Goblin(C(10, 12)) { Fire = true });
        E.Add(new Archer(C(26, 13)) { Fire = true });
        E.Add(new Bat(C(18, 22)) { Fire = true });
        E.Add(new Bat(C(36, 20)) { Fire = true });
        E.Add(new Beetle(C(16, 34)) { Magma = true });

        // scattered charred trees and obsidian rocks
        for (int y = 9; y < m.H - 2; y++)
        for (int x = 2; x < m.W - 2; x++)
        {
            if (m[x, y] != Tile.Ash) continue;
            if (x >= 2 && x <= 10 && y >= 29 && y <= 36) continue; // cave
            if (x >= 33 && x <= 40 && y >= 24 && y <= 31) continue; // camp
            if (x >= 15 && x <= 19 && y >= 24 && y <= 28) continue; // hook approach
            bool near = false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] is Tile.Path or Tile.Lava) near = true;
            if (near) continue;
            float h = Hash(x, y, 5);
            if (h < 0.08f) m[x, y] = Tile.Tree;
            else if (h < 0.12f) m[x, y] = Tile.Boulder;
        }

        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var t = m[x, y];
            float s = 0.85f + Hash(x, y, 7) * 0.35f;
            float rot = Hash(x, y, 8) * MathHelper.TwoPi;
            var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f);
            if (t == Tile.Tree) m.AddProp(Models.CharredTree, at);
            else if (t == Tile.Boulder) m.AddProp(Models.ObsidianRock, at);
            else if (t == Tile.Ash && Hash(x, y, 9) < 0.03f) m.AddProp(Models.Crystal, Matrix.CreateScale(0.6f) * at, null, true);
        }

        def.OnLoad = w => w.Add(new LavaGlow());
        return def;
    }

    public static Npc Dagny(Vector2 pos) => new("Dagny", Models.Mole, pos, -MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (s.Has("got:galestone"))
            return new[] { "Smell that? Cool air coming down off the clouds. First proper autumn the peak's had in ages. Even the lava's sulking less." };
        if (s.Has("chapter3_done"))
            return new[]
            {
                "That storm up north's blowing ash into every tunnel I've got. Sneezed for three days straight.",
                "You're off to the sky islands? Keep your feet under you, fox. Up there, falling's a lot further than down here.",
            };
        if (s.Has("got:emberstone"))
            return new[] { "The mountain's gone quiet. Good riddance to that crow! Come dig with me some time, fox." };
        if (!s.HasBombs)
            return new[]
            {
                "Oi! A fox! Careful, the ground up here bites.",
                "A crow in a big hat flew up to Ember Keep a few days back, and the whole peak started rumbling.",
                "I keep a stash of BOMBS in there for blasting tunnels. If you find them, cracked walls won't stop you. Watch your own tail when they go off, mind.",
                "And if you're ever near the lava pool to the west... my best PICKAXE skidded onto the island in the middle. Can't swim in lava, can I?",
            };
        return new[]
        {
            "My bombs! Put them to good use. Plant one by a cracked wall and stand well back.",
            "That crow, Corvin, loves throwing fire. My old granny always said: if someone throws a fireball at you, hit it back!",
            "And if he hides behind fire of his own... well, you've got bombs now, haven't you?",
            "Oh, and if you blast that cracked boulder down south-west? There's an old seam in there. Opals, last I looked.",
        };
    });

    // ================================================================== Ember Keep
    private static readonly (int cx, int cy)[] Rooms =
    {
        (0, 3), (1, 3), (2, 3),
        (0, 2), (1, 2), (2, 2),
        (0, 1), (1, 1), (2, 1),
        (1, 0),
    };

    public static MapDef Keep()
    {
        var m = new Map("emberkeep", 48, 48, Tile.Void)
        {
            IsDungeon = true,
            FireTheme = true,
            Sky = new Color(20, 10, 12),
            Ambient = new Color(255, 232, 222),
            Music = "emberkeep",
            DisplayName = "Ember Keep",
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

        // ---------------- (1,3) entrance: two lava channels
        OpenEW(0, 3); OpenEW(1, 3); OpenNS(1, 2);
        Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "cinder", TargetPos = KeepExitPos, TargetFacing = 0 });
        Fill(1, 3, 3, 2, 4, 8, Tile.Lava);
        Fill(1, 3, 11, 2, 12, 8, Tile.Lava);
        Add(new Fire(LT(1, 3, 6, 1), true));
        Add(new Fire(LT(1, 3, 9, 1), true));
        Add(new Slime(LT(1, 3, 7, 4)) { Fire = true });
        Add(new Slime(LT(1, 3, 9, 7)) { Fire = true });
        Add(new Breakable(LT(1, 3, 1, 10), true));
        Add(new Breakable(LT(1, 3, 14, 10), true));
        Add(new SignPost(LT(1, 3, 6, 9), "Scorched into the floor:\n\"Fire answers fire. What is thrown can be returned.\""));

        // ---------------- (0,3) fire bars -> small key
        Add(new FireBar(LT(0, 3, 5, 4), 4, 1.6f));
        Add(new FireBar(LT(0, 3, 10, 7), 4, -1.3f, 2f));
        Add(new Chest("e_keyA", LT(0, 3, 12, 2), ItemKind.Key));
        Add(new Goblin(LT(0, 3, 3, 8)) { Fire = true });
        Add(new Breakable(LT(0, 3, 1, 1), true));

        // ---------------- (2,3) the gauntlet -> bombs
        var bombChest = new Chest("e_bombs", LT(2, 3, 7, 5) + new Vector2(0.5f, 0), ItemKind.BombBag, true, true);
        Add(bombChest);
        Add(new Goblin(LT(2, 3, 4, 3)) { Fire = true });
        Add(new Goblin(LT(2, 3, 11, 8)) { Fire = true });
        Add(new Beetle(LT(2, 3, 11, 3)) { Magma = true });
        Add(new Bat(LT(2, 3, 5, 8)) { Fire = true });
        Add(new Fire(LT(2, 3, 1, 1), true));
        Add(new Fire(LT(2, 3, 14, 1), true));
        Add(new Door(DoorKind.Shutter, "e_gauntletW", L(2, 3, 0.5f, 6), true) { OpenCondition = w => RoomClear(w, 2, 3) || w.Save.Has("reveal:e_bombs"), StartsOpen = true });
        Add(new Trigger(LT(2, 3, 2, 2), "reveal:e_bombs", w => RoomClear(w, 2, 3) && w.CurrentRoom == new Point(2, 3), w => bombChest.Reveal()));

        // ---------------- (1,2) the hub: cracked wall north, locked door west
        OpenEW(0, 2); OpenEW(1, 2); OpenNS(1, 1);
        Add(new CrackedWall("e_crackN", L(1, 2, 8, 0.5f), false));
        Add(new Door(DoorKind.Locked, "e_lockA", L(1, 2, 0.5f, 6), true));
        Add(new FireVent(LT(1, 2, 5, 5), 0));
        Add(new FireVent(LT(1, 2, 10, 5), 2));
        Add(new Turret(LT(1, 2, 13, 2)) { Fire = true });
        Add(new Breakable(LT(1, 2, 1, 10), true));
        Add(new Breakable(LT(1, 2, 14, 10), true));
        Add(new Breakable(LT(1, 2, 1, 1), true));
        Add(new SignPost(LT(1, 2, 9, 1) + new Vector2(0, 0.3f), "This wall is cracked from floor to ceiling.\nIt would take a blast to bring it down."));

        // ---------------- (0,2) lava lake: hookshot across -> small key
        Fill(0, 2, 3, 1, 12, 10, Tile.Lava);
        Fill(0, 2, 6, 5, 8, 6, Tile.Floor);
        Add(new HookPost(LT(0, 2, 7, 5)));
        Add(new HookPost(LT(0, 2, 1, 6)));
        Add(new HookPost(LT(0, 2, 14, 6)));
        Add(new Chest("e_keyB", LT(0, 2, 1, 3), ItemKind.Key));
        Add(new Bat(LT(0, 2, 6, 3)) { Fire = true });
        Add(new Bat(LT(0, 2, 9, 8)) { Fire = true });

        // ---------------- (2,2) magma beetle arena
        var gemChest = new Chest("e_gems", LT(2, 2, 7, 8), ItemKind.GemRed, false, true);
        Add(gemChest);
        Add(new Beetle(LT(2, 2, 4, 4)) { Magma = true });
        Add(new Beetle(LT(2, 2, 11, 7)) { Magma = true });
        Add(new Archer(LT(2, 2, 12, 2)) { Fire = true });
        T(2, 2, 7, 3, Tile.Wall); T(2, 2, 8, 3, Tile.Wall);
        Add(new Breakable(LT(2, 2, 14, 10), true, ItemKind.Bombs));
        Add(new Breakable(LT(2, 2, 1, 10), true, ItemKind.Bombs));
        Add(new Trigger(LT(2, 2, 1, 1), "reveal:e_gems", w => RoomClear(w, 2, 2) && w.CurrentRoom == new Point(2, 2), w => gemChest.Reveal()));

        // ---------------- (1,1) antechamber
        OpenEW(0, 1); OpenEW(1, 1); OpenNS(1, 0);
        foreach (var (px, py) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) T(1, 1, px, py, Tile.Wall);
        Add(new Turret(LT(1, 1, 2, 2)) { Fire = true });
        Add(new Turret(LT(1, 1, 13, 9)) { Fire = true });
        Add(new FireVent(LT(1, 1, 7, 6), 0));
        Add(new FireVent(LT(1, 1, 8, 6), 2));
        Add(new Goblin(LT(1, 1, 6, 4)) { Fire = true });
        Add(new Fire(LT(1, 1, 6, 1), true));
        Add(new Fire(LT(1, 1, 9, 1), true));
        Add(new Breakable(LT(1, 1, 1, 10), true, ItemKind.Bombs));
        Add(new Breakable(LT(1, 1, 14, 10), true));
        Add(new CrackedWall("e_crackW", L(1, 1, 0.5f, 6), true));
        Add(new Door(DoorKind.Locked, "e_lockB", L(1, 1, 15.5f, 6), true));
        Add(new Door(DoorKind.Boss, "e_boss", L(1, 1, 8, 0.5f), false));

        // ---------------- (0,1) lava moat + eye switch -> heart container
        Fill(0, 1, 1, 3, 14, 4, Tile.Lava);
        var eye = new EyeSwitch("e_eye", L(0, 1, 11.5f, 1.4f), 0) { OnShut = w => LavaBridge(w) };
        Add(eye);
        Add(new Chest("e_heart", LT(0, 1, 3, 1), ItemKind.HeartContainer));
        Add(new Bat(LT(0, 1, 5, 7)) { Fire = true });
        Add(new Bat(LT(0, 1, 10, 8)) { Fire = true });
        Add(new Fire(LT(0, 1, 1, 10), false));

        // ---------------- (2,1) fire bar + push block -> big key
        var bigKey = new Chest("e_bigkey", LT(2, 1, 4, 3) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        Add(bigKey);
        Add(new FireBar(LT(2, 1, 7, 4), 3, 1.5f));
        var block = new PushBlock(LT(2, 1, 4, 7));
        Add(block);
        var sw = new FloorSwitch("e_sw", LT(2, 1, 10, 3)) { BlockOnly = true, OnPress = w => bigKey.Reveal() };
        Add(sw);
        Add(new Turret(LT(2, 1, 13, 1)) { Fire = true });
        Add(new Goblin(LT(2, 1, 12, 9)) { Fire = true });

        // ---------------- (1,0) Corvin's throne room
        Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        foreach (var (px, py) in new[] { (2, 2), (13, 2), (2, 8), (13, 8) }) T(1, 0, px, py, Tile.Wall);
        var corvin = new Corvin(L(1, 0, 8, 3.5f));
        Add(corvin);
        foreach (var (px, py) in new[] { (1, 1), (14, 1) }) Add(new Breakable(LT(1, 0, px, py), true, ItemKind.Bombs));
        foreach (var (px, py) in new[] { (1, 10), (14, 10) }) Add(new Breakable(LT(1, 0, px, py), true, ItemKind.Heart));
        Add(new Fire(LT(1, 0, 4, 1), true));
        Add(new Fire(LT(1, 0, 11, 1), true));
        Add(new Door(DoorKind.Shutter, "e_bossS", L(1, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has("corvin_defeated") || !corvin.Awake,
        });
        Add(new BombSpring(L(1, 0, 8, 9.5f)));
        corvin.OnDefeated = w =>
        {
            w.Save.Set("corvin_defeated");
            w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 9.5f), "corvin_heart"));
            w.Add(new Pickup(ItemKind.Emberstone, corvin.Pos, "emberstone"));
            w.App.Audio.PlayMusic("emberkeep");
            w.App.Audio.Play("secret");
        };
        corvin.OnAwake = w => w.App.Play.Banner("CORVIN ASHFEATHER", "The Crow Sorcerer", true);
        Add(new Trigger(L(1, 0, 8, 6), null, w => w.CurrentRoom == new Point(1, 0) && !w.Save.Has("corvin_defeated") && w.Player.Pos.Y < 9.2f, w =>
        {
            w.App.Play.Say("Corvin", new[]
            {
                "So. The little fox who woke my guardians' treasures for me. How very kind.",
                "The Sunstone, the Snowheart... and now the Emberstone. With all three I'll rule every season!",
                "Let's see you dodge THIS!",
            }, () => corvin.Wake());
        }));

        def.OnLoad = w =>
        {
            if (w.Save.Has("eye:e_eye")) LavaBridge(w, true);
            if (w.Save.Has("corvin_defeated"))
            {
                corvin.Dead = true;
                if (!w.Save.Has("got:emberstone")) w.Add(new Pickup(ItemKind.Emberstone, corvin.Pos, "emberstone"));
                if (!w.Save.Has("got:corvin_heart")) w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 9.5f), "corvin_heart"));
            }
            if (w.Save.Has("switch:e_sw")) { block.Pos = sw.Pos; block.Locked = true; }
            var start = block.Pos;
            w.RoomEntered += room =>
            {
                if (room == new Point(2, 1) && !w.Save.Has("switch:e_sw")) block.Pos = start;
            };
            w.Add(new LavaGlow());
        };
        return def;
    }

    private static void LavaBridge(GameWorld w, bool instant = false)
    {
        var o = new Point(0, 1 * Map.RoomH);
        for (int y = 3; y <= 4; y++)
        for (int x = 7; x <= 8; x++)
            w.Map[o.X + x, o.Y + y] = Tile.Floor;
        w.RebuildStatic();
        if (!instant)
        {
            w.App.Audio.Play("secret");
            w.Shake(0.3f);
            for (int y = 3; y <= 4; y++) w.Poof(new Vector3(o.X + 8f, 0.2f, o.Y + y + 0.5f));
        }
    }
}

/// <summary>Keeps bombs coming during the final battle so Pip can always break Corvin's shield.</summary>
public sealed class BombSpring : Entity
{
    private float _t = 6f;

    public BombSpring(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.01f;
    }

    public override void Update(float dt)
    {
        if (!W.Save.HasBombs || W.Save.Bombs >= 3) return;
        if (W.All<Pickup>().Any(p => p.Kind == ItemKind.Bombs)) return;
        _t -= dt;
        if (_t <= 0)
        {
            _t = 6f;
            W.Add(new Pickup(ItemKind.Bombs, Pos) { Life = 30f });
            W.Poof(new Vector3(Pos.X, 0.3f, Pos.Y));
        }
    }

    public override void Draw(Renderer3D r) { }
}
