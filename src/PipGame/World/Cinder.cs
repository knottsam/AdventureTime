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
        var m = new Map("cinder", Mine.CinderW, Mine.CinderH, Tile.Ash)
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
        // four tiles wide, so wherever the hookshot drops Pip there is a walk to the tile east of
        // the chest, the one lined up with the shore post (17, 25) that pulls Pip back out
        m.Fill(9, 25, 12, 26, Tile.Ash);
        E.Add(new Chest("cp_island", C(11, 25), ItemKind.Pickaxe));
        E.Add(new HookPost(C(9, 26)));
        E.Add(new HookPost(C(17, 25)));

        // a cracked boulder sealing a little cave (bombs)
        for (int x = 3; x <= 9; x++) { m[x, 30] = Tile.Boulder; m[x, 35] = Tile.Boulder; }
        for (int y = 30; y <= 35; y++) { m[3, y] = Tile.Boulder; m[9, y] = Tile.Boulder; }
        m[6, 30] = Tile.Ash;
        E.Add(new CrackedWall("cp_cave", C(6, 30), false, true));
        E.Add(new Chest("cp_cave", C(6, 33), ItemKind.FireOpal));

        // Dagny's old mine shaft south of her camp, caved in (bombs): ember ore for the Ember Blade
        for (int x = 34; x <= 40; x++) { m[x, 32] = Tile.Boulder; m[x, 37] = Tile.Boulder; }
        for (int y = 32; y <= 37; y++) { m[34, y] = Tile.Boulder; m[40, y] = Tile.Boulder; }
        m[37, 32] = Tile.Ash;
        E.Add(new CrackedWall("cp_shaft", C(37, 32), false, true));
        E.Add(new Pickup(ItemKind.EmberOre, C(37, 35), "emberore"));

        // a rock in a ring of lava, south of the middle: a jump across (heart piece)
        for (int y = 31; y <= 35; y++)
            for (int x = 22; x <= 26; x++)
                m[x, y] = x == 22 || x == 26 || y == 31 || y == 35 ? Tile.Lava : Tile.Ash;
        E.Add(new Pickup(ItemKind.HeartPiece, C(24, 33), "hp_lavaring"));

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

        // scattered charred trees and obsidian rocks, kept off every enemy's spawn tile and its
        // neighbours so nothing starts the game wedged inside a tree
        var spawnTiles = new HashSet<Point>();
        foreach (var e in E.OfType<Enemy>())
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                spawnTiles.Add(new Point((int)e.Pos.X + dx, (int)e.Pos.Y + dy));
        // the Smoke Hole, in the north cliff, behind a moat of lava one jump wide (Jump Feather)
        Caves.Mouth(m, "smoke");
        m.Fill(36, 10, 40, 10, Tile.Lava);
        m[36, 9] = Tile.Lava;
        m[40, 9] = Tile.Lava;
        m.Fill(37, 9, 39, 9, Tile.Ash);
        m.Fill(35, 11, 41, 12, Tile.Ash);

        for (int y = 9; y < Mine.OldH - 2; y++)
        for (int x = 2; x < m.W - 2; x++)
        {
            if (m[x, y] != Tile.Ash) continue;
            if (spawnTiles.Contains(new Point(x, y))) continue;
            if (x >= 2 && x <= 10 && y >= 29 && y <= 36) continue; // cave
            if (x >= 33 && x <= 40 && y >= 24 && y <= 31) continue; // camp
            if (x >= 33 && x <= 41 && y >= 31 && y <= 37) continue; // mine shaft
            if (x >= 20 && x <= 28 && y >= 29 && y <= 37) continue; // the lava ring
            if (x >= 34 && x <= 42 && y >= 9 && y <= 13) continue; // the Smoke Hole's moat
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

        Mine.Grow(m, E);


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

        def.OnLoad = w => { w.Add(new LavaGlow()); Mine.OnLoad(w); };
        return def;
    }

    public static Npc Dagny(Vector2 pos) => new("Dagny", Models.Mole, pos, -MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s) && s.Has("got:galestone"))
            return new[] { "Even the lava's gone grey. Grey lava! I've dug these rocks fifty years and never seen the like." };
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
    public static MapDef Keep()
    {
        var m = new Map("emberkeep", 96, 48, Tile.Void) // grew east from 48 wide for the lava works (LavaWorks)
        {
            IsDungeon = true,
            FireTheme = true,
            Sky = new Color(20, 10, 12),
            Ambient = new Color(255, 232, 222),
            Music = "emberkeep",
            DisplayName = "Ember Keep",
        };
        var d = new RoomBuilder(m, RoomBuilder.StandardRooms.Concat(LavaWorks.UpperCells).Concat(LavaWorks.Cells).ToArray());
        var def = d.Def;

        // ---------------- (1,3) entrance: two lava channels
        d.OpenEW(0, 3); d.OpenEW(1, 3); d.OpenNS(1, 2);
        d.Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "cinder", TargetPos = KeepExitPos, TargetFacing = 0 });
        d.Fill(1, 3, 3, 2, 4, 8, Tile.Lava);
        d.Fill(1, 3, 11, 2, 12, 8, Tile.Lava);
        d.Add(new Fire(d.LT(1, 3, 6, 1), true));
        d.Add(new Fire(d.LT(1, 3, 9, 1), true));
        d.Add(new Slime(d.LT(1, 3, 7, 4)) { Fire = true });
        d.Add(new Slime(d.LT(1, 3, 9, 7)) { Fire = true });
        d.Add(new Breakable(d.LT(1, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 10), true));
        d.Add(new SignPost(d.LT(1, 3, 6, 9), "Scorched into the floor:\n\"Fire answers fire. What is thrown can be returned.\""));

        // ---------------- (0,3) fire bars -> small key
        d.Add(new FireBar(d.LT(0, 3, 5, 4), 4, 1.6f));
        d.Add(new FireBar(d.LT(0, 3, 10, 7), 4, -1.3f, 2f));
        d.Add(new Chest("e_keyA", d.LT(0, 3, 12, 2), ItemKind.Key));
        d.Add(new Goblin(d.LT(0, 3, 3, 8)) { Fire = true });
        d.Add(new Breakable(d.LT(0, 3, 1, 1), true));

        // ---------------- (2,2)+(2,3) the Cinder Pit: an arena two screens tall, split by a lava moat with
        // two bridges. Both doors shut behind Pip; when the first wave falls a second bursts in, and only
        // when that one falls do the doors open and the Bomb Bag and the red gems appear.
        d.BigRoom(2, 2, 1, 2);
        d.Fill(2, 2, 1, 10, 14, 11, Tile.Lava);
        d.Fill(2, 3, 1, 0, 14, 1, Tile.Lava);
        foreach (int bx in new[] { 3, 11 })
        {
            d.Fill(2, 2, bx, 10, bx + 1, 11, Tile.Floor);
            d.Fill(2, 3, bx, 0, bx + 1, 1, Tile.Floor);
        }
        var bombChest = new Chest("e_bombs", d.LT(2, 3, 7, 5) + new Vector2(0.5f, 0), ItemKind.BombBag, true, true);
        d.Add(bombChest);
        var gemChest = new Chest("e_gems", d.LT(2, 2, 7, 8), ItemKind.GemRed, false, true);
        d.Add(gemChest);
        d.T(2, 2, 7, 3, Tile.Wall); d.T(2, 2, 8, 3, Tile.Wall);
        // the first wave
        d.Add(new Goblin(d.LT(2, 3, 4, 3)) { Fire = true });
        d.Add(new Goblin(d.LT(2, 3, 11, 8)) { Fire = true });
        d.Add(new Beetle(d.LT(2, 3, 11, 4)) { Magma = true });
        d.Add(new Bat(d.LT(2, 3, 5, 8)) { Fire = true });
        d.Add(new Archer(d.LT(2, 2, 12, 2)) { Fire = true });
        d.Add(new Fire(d.LT(2, 3, 14, 10), true));
        d.Add(new Fire(d.LT(2, 2, 1, 1), true));
        d.Add(new Fire(d.LT(2, 2, 14, 1), true));
        d.Add(new Breakable(d.LT(2, 2, 14, 8), true, ItemKind.Bombs));
        d.Add(new Breakable(d.LT(2, 2, 1, 8), true, ItemKind.Bombs));
        var pit = new Point(2, 2);
        Enemy[] secondWave = null; // not saved: a retry after a fall in battle starts from the first wave
        bool Won(GameWorld w) => w.Save.Has("reveal:e_bombs");
        bool Cleared(GameWorld w) => d.RoomClear(w, 2, 2);
        d.Add(new Door(DoorKind.Shutter, "e_gauntletW", d.L(2, 3, 0.5f, 6), true) { OpenCondition = Won, StartsOpen = true });
        d.Add(new Door(DoorKind.Shutter, "e_pitW", d.L(2, 2, 0.5f, 6), true) { OpenCondition = Won, StartsOpen = true });
        d.Add(new Trigger(d.LT(2, 2, 2, 2), null, w => !Won(w) && secondWave == null && Cleared(w) && w.CurrentRoom == pit, w =>
        {
            secondWave = PitSecondWave();
            foreach (var e in secondWave) { w.Add(e); w.Poof(e.Pos3 + new Vector3(0, 0.3f, 0)); }
            w.Shake(0.3f);
            w.App.Audio.Play("boom");
        }));
        d.Add(new Trigger(d.LT(2, 3, 2, 2), "reveal:e_bombs", w => secondWave != null && secondWave.All(e => e.Dead) && Cleared(w) && w.CurrentRoom == pit, w =>
        {
            bombChest.Reveal();
            gemChest.Reveal();
        }));

        // ---------------- (1,2) the hub: cracked wall north, locked door west
        d.OpenEW(0, 2); d.OpenEW(1, 2); d.OpenNS(1, 1);
        d.Add(new CrackedWall("e_crackN", d.L(1, 2, 8, 0.5f), false));
        d.Add(new Door(DoorKind.Locked, "e_lockA", d.L(1, 2, 0.5f, 6), true));
        d.Add(new FireVent(d.LT(1, 2, 5, 5), 0));
        d.Add(new FireVent(d.LT(1, 2, 10, 5), 2));
        d.Add(new Turret(d.LT(1, 2, 13, 2)) { Fire = true });
        d.Add(new Breakable(d.LT(1, 2, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 2, 1, 1), true));
        d.Add(new SignPost(d.LT(1, 2, 9, 1) + new Vector2(0, 0.3f), "This wall is cracked from floor to ceiling.\nIt would take a blast to bring it down."));

        // ---------------- (0,2) lava lake: hookshot across -> small key
        d.Fill(0, 2, 3, 1, 12, 10, Tile.Lava);
        d.Fill(0, 2, 6, 5, 8, 7, Tile.Floor);
        d.Add(new HookPost(d.LT(0, 2, 7, 5)));
        d.Add(new HookPost(d.LT(0, 2, 1, 6)));
        // the return post stands below the east doorway (rows 5-6), not in it: a post in the
        // doorway would catch Pip coming through the door
        d.Add(new HookPost(d.LT(0, 2, 14, 7)));
        d.Add(new Chest("e_keyB", d.LT(0, 2, 1, 3), ItemKind.Key));
        d.Add(new Bat(d.LT(0, 2, 6, 3)) { Fire = true });
        d.Add(new Bat(d.LT(0, 2, 9, 8)) { Fire = true });


        // ---------------- (1,1) antechamber
        d.OpenEW(0, 1); d.OpenEW(1, 1); d.OpenNS(1, 0);
        foreach (var (px, py) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) d.T(1, 1, px, py, Tile.Wall);
        d.Add(new Turret(d.LT(1, 1, 2, 2)) { Fire = true });
        d.Add(new Turret(d.LT(1, 1, 13, 9)) { Fire = true });
        d.Add(new FireVent(d.LT(1, 1, 7, 6), 0));
        d.Add(new FireVent(d.LT(1, 1, 8, 6), 2));
        d.Add(new Goblin(d.LT(1, 1, 6, 4)) { Fire = true });
        d.Add(new Fire(d.LT(1, 1, 6, 1), true));
        d.Add(new Fire(d.LT(1, 1, 9, 1), true));
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true, ItemKind.Bombs));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true));
        d.Add(new CrackedWall("e_crackW", d.L(1, 1, 0.5f, 6), true));
        d.Add(new Door(DoorKind.Locked, "e_lockB", d.L(1, 1, 15.5f, 6), true));
        d.Add(new Door(DoorKind.Boss, "e_boss", d.L(1, 1, 8, 0.5f), false));

        // ---------------- (0,1) lava moat + eye switch -> heart container; north, past the bridge, the door to the slag sluice (LavaWorks)
        d.Fill(0, 1, 1, 3, 14, 4, Tile.Lava);
        var eye = new EyeSwitch("e_eye", d.L(0, 1, 11.5f, 1.4f), 0) { OnShut = w => LavaBridge(w) };
        d.Add(eye);
        d.Add(new Chest("e_heart", d.LT(0, 1, 3, 1), ItemKind.HeartContainer));
        d.Add(new Bat(d.LT(0, 1, 5, 7)) { Fire = true });
        d.Add(new Bat(d.LT(0, 1, 10, 8)) { Fire = true });
        d.Add(new Fire(d.LT(0, 1, 1, 10), false));

        // ---------------- (2,1) fire bar + push block -> big key
        var bigKey = new Chest("e_bigkey", d.LT(2, 1, 4, 3) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        d.Add(bigKey);
        d.Add(new FireBar(d.LT(2, 1, 7, 4), 3, 1.5f));
        var block = new PushBlock(d.LT(2, 1, 4, 7));
        d.Add(block);
        var sw = new FloorSwitch("e_sw", d.LT(2, 1, 10, 3)) { BlockOnly = true, OnPress = w => bigKey.Reveal() };
        d.Add(sw);
        d.Add(new Turret(d.LT(2, 1, 13, 1)) { Fire = true });
        d.Add(new Goblin(d.LT(2, 1, 12, 9)) { Fire = true });

        // ---------------- (1,0) Corvin's throne room
        d.Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        foreach (var (px, py) in new[] { (2, 2), (13, 2), (2, 8), (13, 8) }) d.T(1, 0, px, py, Tile.Wall);
        var corvin = new Corvin(d.L(1, 0, 8, 3.5f));
        d.Add(corvin);
        foreach (var (px, py) in new[] { (1, 1), (14, 1) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Bombs));
        foreach (var (px, py) in new[] { (1, 10), (14, 10) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Heart));
        d.Add(new Fire(d.LT(1, 0, 4, 1), true));
        d.Add(new Fire(d.LT(1, 0, 11, 1), true));
        d.Add(new BombSpring(d.L(1, 0, 8, 9.5f)));
        var restoreLair = d.BossLair(corvin, "corvin_defeated", "e_bossS", "The Crow Sorcerer", "emberkeep",
            ItemKind.Emberstone, "emberstone", d.L(1, 0, 3.5f, 9.5f), "corvin_heart", "Corvin", new[]
            {
                "So. The little fox who woke my guardians' treasures for me. How very kind.",
                "The Sunstone, the Snowheart... and now the Emberstone. With all three I'll rule every season!",
                "Let's see you dodge THIS!",
            });

        LavaWorks.Build(d, m);

        def.OnLoad = w =>
        {
            if (w.Save.Has("eye:e_eye")) LavaBridge(w, true);
            LavaWorks.OnLoad(w);
            restoreLair(w);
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

    /// <summary>Where the Cinder Pit's second wave bursts in: two magma beetles above the moat, a fire goblin below it.</summary>
    public static readonly Vector2[] PitSecondWaveAt =
    {
        new(2 * Map.RoomW + 4.5f, 2 * Map.RoomH + 5.5f),
        new(2 * Map.RoomW + 11.5f, 2 * Map.RoomH + 6.5f),
        new(2 * Map.RoomW + 12.5f, 3 * Map.RoomH + 8.5f),
    };

    private static Enemy[] PitSecondWave() => new Enemy[]
    {
        new Beetle(PitSecondWaveAt[0]) { Magma = true },
        new Beetle(PitSecondWaveAt[1]) { Magma = true },
        new Goblin(PitSecondWaveAt[2]) { Fire = true },
    };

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
