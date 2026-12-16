using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The small caves: one in each land, two rooms each, with a charm at the back. Every cave's
/// way in needs an item (bombs, the hookshot, the Jump Feather or the Gale Fan), and its rooms
/// are built round that land's item too.
/// </summary>
public static class Caves
{
    public sealed record Cave(string Name, string Title, string Outside, int X, int Y)
    {
        /// <summary>Where Pip comes back out: just in front of the cave mouth.</summary>
        public Vector2 ExitPos => new(X + 0.5f, Y + 1.65f);
    }

    /// <summary>Every cave, with the land it's in and the tile of its mouth there.</summary>
    public static readonly Cave[] All =
    {
        new("foxglove", "Foxglove Cave", "overworld", 5, 11),
        new("icicle", "Icicle Grotto", "frostpeak", 9, 8),
        new("smoke", "The Smoke Hole", "cinder", 38, 8),
        new("gust", "Gust Hollow", "galeisles", 40, 24),
        new("glowworm", "Glowworm Grotto", "mossbrook", 40, 2),
    };

    /// <summary>Where Pip stands on coming into any cave, by the entrance in its first room.</summary>
    public static readonly Vector2 InsidePos = new(8.0f, 9.6f);

    public static bool Is(string name) => All.Any(c => c.Name == name);
    public static Cave Get(string name) => All.First(c => c.Name == name);

    /// <summary>
    /// Cuts a cave mouth into a land: a little rock face two tiles deep and five wide, an earthen
    /// arch, and the warp inside. Call it before the land scatters its trees and rocks.
    /// </summary>
    public static void Mouth(Map m, string cave)
    {
        var c = Get(cave);
        int x = c.X, y = c.Y;
        for (int cx = x - 2; cx <= x + 2; cx++) { m[cx, y - 1] = Tile.Cliff; m[cx, y] = Tile.Cliff; }
        m[x - 1, y] = Tile.Solid;
        m[x + 1, y] = Tile.Solid;
        m[x, y] = Tile.Path;
        var arch = c.Outside switch { "frostpeak" => Models.CaveMouthSnow, "cinder" => Models.CaveMouthAsh, "galeisles" => Models.CaveMouthAutumn, _ => Models.CaveMouth };
        m.AddProp(arch, Matrix.CreateTranslation(x + 0.5f, 0, y + 0.55f));
        m.Warps.Add(new Warp { Area = new Rectangle(x, y, 1, 1), TargetMap = cave, TargetPos = InsidePos, TargetFacing = MathHelper.Pi });
    }

    public static MapDef Build(string name) => name switch
    {
        "foxglove" => Foxglove(),
        "icicle" => Icicle(),
        "smoke" => Smoke(),
        "gust" => Gust(),
        _ => Glowworm(),
    };

    /// <summary>Two rooms side by side (or the rooms given), the way out in the south wall of the first.</summary>
    private static RoomBuilder Start(string name, string music, Action<Map> theme, (int, int)[] rooms = null)
    {
        var c = Get(name);
        rooms ??= new[] { (0, 0), (1, 0) };
        var m = new Map(name, 32, rooms.Max(r => r.Item2 + 1) * Map.RoomH, Tile.Void) { IsDungeon = true, Music = music, DisplayName = c.Title };
        theme(m);
        var d = new RoomBuilder(m, rooms);
        d.Fill(0, 0, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(7, 11, 2, 1), TargetMap = c.Outside, TargetPos = c.ExitPos, TargetFacing = 0 });
        return d;
    }

    private static void Earthy(Map m) { m.CaveTheme = true; m.Sky = new Color(30, 22, 18); m.Ambient = new Color(255, 240, 222); }

    /// <summary>A chest that appears once the back room is cleared.</summary>
    private static void PrizeOnClear(RoomBuilder d, string id, ItemKind charm, int lx, int ly)
    {
        var chest = new Chest(id, d.LT(1, 0, lx, ly), charm, false, true);
        d.Add(chest);
        d.Add(new Trigger(d.LT(1, 0, 2, 2), "reveal:" + id, w => d.RoomClear(w, 1, 0) && w.CurrentRoom == new Point(1, 0), w => chest.Reveal()));
    }

    /// <summary>Foxglove Cave's guardian beaten: the charm's chest shows and the shortcut back to the entrance opens.</summary>
    public const string GravelbackFlag = "fc:gravelback";

    // ---------------- the meadow: behind a cracked boulder (bombs). Four rooms in a loop:
    //   (0,0) the way in; bomb the east wall through to (1,0), the goblins' hall, which opens south once cleared
    //   (1,1) the rubble hall: bomb the rubble across it for the small key, unlock the west door
    //   (0,1) Gravelback's hollow: the charm, and a shutter north back into the first room once the snail is beaten
    private static MapDef Foxglove()
    {
        var d = Start("foxglove", "burrow", Earthy, new[] { (0, 0), (1, 0), (0, 1), (1, 1) });
        d.M.BossAt = new Point(0, 1);
        d.OpenEW(0, 0);
        d.Add(new CrackedWall("fc_wall", d.L(0, 0, 15.5f, 6), true));
        d.Fill(0, 0, 2, 2, 3, 3, Tile.Pit);
        d.Add(new Slime(d.LT(0, 0, 5, 5)));
        d.Add(new Slime(d.LT(0, 0, 11, 4)));
        d.Add(new Bat(d.LT(0, 0, 8, 3)));
        d.Add(new Breakable(d.LT(0, 0, 1, 10), true));
        d.Add(new Breakable(d.LT(0, 0, 14, 10), true));
        d.Add(new Breakable(d.LT(0, 0, 14, 1), true));
        d.Add(new SignPost(d.LT(0, 0, 4, 9), "Foxgloves grow round the mouth of this cave.\nA cold draught blows through the cracks in the east wall."));
        // the shortcut: a shutter in the south wall, off to the side of the way out, that lifts once the snail is beaten
        d.Fill(0, 0, 11, 11, 12, 11, Tile.Floor);
        d.Fill(0, 1, 11, 0, 12, 0, Tile.Floor);
        d.Add(new Door(DoorKind.Shutter, "fc_short", d.L(0, 0, 12, 11.5f), false) { Low = true, StartsOpen = false, OpenCondition = w => w.Save.Has(GravelbackFlag) });

        // (1,0) the goblins' hall: clear it and its south shutter opens
        d.Add(new Goblin(d.LT(1, 0, 6, 4)));
        d.Add(new Goblin(d.LT(1, 0, 10, 8)));
        d.Add(new Archer(d.LT(1, 0, 12, 2)));
        d.Add(new Breakable(d.LT(1, 0, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 0, 1, 1), true));
        d.OpenNS(1, 0);
        d.Add(new Door(DoorKind.Shutter, "fc_hallS", d.L(1, 0, 8, 11.5f), false) { Low = true, StartsOpen = false, OpenCondition = w => w.Save.Has("fc:hall_clear") });
        d.Add(new Trigger(d.LT(1, 0, 2, 2), "fc:hall_clear", w => w.CurrentRoom == new Point(1, 0) && d.RoomClear(w, 1, 0), _ => { }));

        // (1,1) the rubble hall: a shelf of rock across it, the key beyond a cracked boulder in the one gap
        d.Fill(1, 1, 1, 8, 14, 8, Tile.Wall);
        d.T(1, 1, 8, 8, Tile.Floor);
        d.Add(new CrackedWall("fc_rubble", d.LT(1, 1, 8, 8), false, true));
        d.Add(new Chest("fc_key", d.LT(1, 1, 12, 10), ItemKind.Key));
        d.Add(new Breakable(d.LT(1, 1, 2, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 3, 10), true));
        d.Add(new Beetle(d.LT(1, 1, 4, 4)));
        d.Add(new Slime(d.LT(1, 1, 12, 5)));
        d.Add(new Bat(d.LT(1, 1, 11, 2)));
        d.Add(new SignPost(d.LT(1, 1, 4, 1), "A rockfall filled this hall long ago.\nSomething glints behind the rubble."));
        d.OpenEW(0, 1);
        d.Add(new Door(DoorKind.Locked, "fc_lock", d.L(1, 1, 0.5f, 6), true));

        // (0,1) Gravelback's hollow
        var snail = new Gravelback(d.L(0, 1, 6, 5.5f));
        d.Add(snail);
        var charm = new Chest("fc_charm", d.LT(0, 1, 4, 5), ItemKind.CharmClover, false, true);
        d.Add(charm);
        d.Add(new Breakable(d.LT(0, 1, 1, 1), true));
        d.Add(new Breakable(d.LT(0, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(0, 1, 14, 10), true));
        d.Add(new Door(DoorKind.Shutter, "fc_lairE", d.L(0, 1, 15.5f, 6), true) { StartsOpen = true, OpenCondition = w => w.Save.Has(GravelbackFlag) || !snail.Awake });
        snail.OnAwake = w =>
        {
            w.App.Play.Banner(snail.BossName, "Keeper of Foxglove Cave", true);
            w.App.Audio.PlayMusic("boss");
        };
        snail.OnDefeated = w =>
        {
            w.Save.Set(GravelbackFlag);
            charm.Reveal();
            w.App.Audio.PlayMusic("burrow");
        };
        d.Add(new Trigger(d.L(0, 1, 8, 6), null,
            w => w.CurrentRoom == new Point(0, 1) && !w.Save.Has(GravelbackFlag) && w.Player.Pos.X < 13.2f,
            w => snail.Wake()));
        d.Def.OnLoad = w => { if (w.Save.Has(GravelbackFlag)) snail.Dead = true; };
        return d.Def;
    }

    // ---------------- Frostpeak: off Pell's ledge (hookshot); hook over a chasm, then the frost foes
    private static MapDef Icicle()
    {
        var d = Start("icicle", "icetemple", m => { m.IceTheme = true; m.Sky = new Color(12, 18, 32); m.Ambient = new Color(232, 238, 252); });
        d.OpenEW(0, 0);
        d.Fill(0, 0, 10, 1, 12, 10, Tile.Pit);
        d.Add(new HookPost(d.LT(0, 0, 14, 7)));  // hook east from the near side...
        d.Add(new HookPost(d.LT(0, 0, 8, 4)));   // ...and west to come back
        d.Fill(0, 0, 1, 1, 5, 3, Tile.Ice);
        d.Add(new Slime(d.LT(0, 0, 4, 7), true));
        d.Add(new Slime(d.LT(0, 0, 3, 2), true));
        d.Add(new SignPost(d.LT(0, 0, 5, 9), "Icicles hang over a crack too wide to jump.\nSomeone drove a post into the far side..."));

        d.Fill(1, 0, 1, 1, 14, 3, Tile.Ice);
        d.Add(new Slime(d.LT(1, 0, 5, 5), true));
        d.Add(new Goblin(d.LT(1, 0, 10, 7), true));
        d.Add(new Bat(d.LT(1, 0, 11, 3)));
        PrizeOnClear(d, "ig_charm", ItemKind.CharmSwift, 8, 8);
        return d.Def;
    }

    // ---------------- Cinder Peak: over a lava moat (Jump Feather); fire bars, then lava to hop across
    private static MapDef Smoke()
    {
        var d = Start("smoke", "emberkeep", m => { m.FireTheme = true; m.Sky = new Color(20, 10, 12); m.Ambient = new Color(255, 232, 222); });
        d.OpenEW(0, 0);
        d.Add(new FireBar(d.LT(0, 0, 4, 4), 3, 1.5f));
        d.Add(new FireBar(d.LT(0, 0, 11, 4), 3, -1.3f, MathHelper.Pi));
        d.Add(new Slime(d.LT(0, 0, 12, 8)) { Fire = true });
        d.Add(new Slime(d.LT(0, 0, 3, 8)) { Fire = true });

        // the back room: a floor of lava with three rock pillars, one hop apart
        d.Fill(1, 0, 4, 1, 10, 10, Tile.Lava);
        foreach (int x in new[] { 5, 7, 9 }) d.Fill(1, 0, x, 3, x, 8, Tile.Floor);
        d.Add(new SignPost(d.LT(1, 0, 2, 8), "The old smelters crossed on the pillars.\nThey must have been good at jumping."));
        d.Add(new Chest("sh_charm", d.LT(1, 0, 13, 5), ItemKind.CharmWhirl));
        return d.Def;
    }

    // ---------------- the Gale Isles: under a leaf drift (Gale Fan); a pinwheel works the gate
    private static MapDef Gust()
    {
        var d = Start("gust", "windspire", m => { m.WindTheme = true; m.Sky = new Color(120, 176, 226); m.Ambient = new Color(255, 250, 240); });
        d.OpenEW(0, 0);
        d.Add(new Pinwheel("gh_gate", d.LT(0, 0, 8, 2)));
        d.Add(new Door(DoorKind.Shutter, "gh_gateE", d.L(0, 0, 15.5f, 6), true) { StartsOpen = false, OpenCondition = w => w.Save.Has("pinwheel:gh_gate") });
        d.Fill(0, 0, 1, 1, 3, 3, Tile.Sky);
        d.Fill(0, 0, 12, 8, 14, 10, Tile.Sky);
        d.Add(new Slime(d.LT(0, 0, 5, 6)) { Sky = true });
        d.Add(new Slime(d.LT(0, 0, 11, 5)) { Sky = true });
        d.Add(new SignPost(d.LT(0, 0, 5, 9), "The gate turns with the pinwheel.\nNo wind gets in here, though."));

        d.Fill(1, 0, 5, 4, 6, 7, Tile.Sky);
        d.Fill(1, 0, 10, 4, 11, 7, Tile.Sky);
        d.Add(new Goblin(d.LT(1, 0, 8, 3)) { Sky = true });
        d.Add(new Goblin(d.LT(1, 0, 8, 9)) { Sky = true });
        d.Add(new Bat(d.LT(1, 0, 13, 2)) { Sky = true });
        PrizeOnClear(d, "gh_charm", ItemKind.CharmCloud, 8, 6);
        return d.Def;
    }

    // ---------------- Mossbrook Vale: on an island in a pond (hookshot); shoot the eye to open the gate
    private static MapDef Glowworm()
    {
        var d = Start("glowworm", "burrow", Earthy);
        d.OpenEW(0, 0);
        d.Add(new EyeSwitch("gg_eye", d.L(0, 0, 8, 1.4f), 0));
        d.Add(new Door(DoorKind.Shutter, "gg_gateE", d.L(0, 0, 15.5f, 6), true) { StartsOpen = false, OpenCondition = w => w.Save.Has("eye:gg_eye") });
        d.Add(new Slime(d.LT(0, 0, 4, 5)));
        d.Add(new Slime(d.LT(0, 0, 12, 4)));
        d.Add(new SignPost(d.LT(0, 0, 4, 9), "Glowworms light the roof.\nAn old stone eye watches the gate."));

        d.Fill(1, 0, 3, 3, 4, 4, Tile.Pit);
        d.Fill(1, 0, 11, 7, 12, 8, Tile.Pit);
        d.Add(new Goblin(d.LT(1, 0, 6, 7)));
        d.Add(new Beetle(d.LT(1, 0, 10, 3)));
        d.Add(new Archer(d.LT(1, 0, 13, 9)));
        PrizeOnClear(d, "gg_charm", ItemKind.CharmLodestone, 8, 5);
        return d.Def;
    }
}
