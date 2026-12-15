using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Windmill Spire's loft (Phase 3): a top floor of four rooms, the spire grown east only (48 to 96 wide), so nothing
/// on the first floor moved. A stair climbs from the mill floor's east end; another goes down from the gantry into the
/// entrance hall, its hatch bolted from above until someone comes down it.
///
/// The loft's wind blows east or west, the whole floor at once, as the wind vanes say: a gust from the Gale Fan across a
/// vane swings it to blow the gust's way, and every bellows up here swings with it. Across certain gaps the wind runs so
/// hard it holds Pip up (<see cref="Tile.Windway"/>), but only while it blows that gap's way, so some ways open in an
/// east wind and some in a west.
///
///   (A+2,2) the landing, over the mill's east end: the great vane, the stair down
///   (A+1,2) the crosswind hall: a gap held in an east wind to an island with a vane, then one held in a west wind to
///           the ledge with the dungeon map; doors north to the eyrie and south to the gantry off the island
///   (A+1,1) the eyrie: Windhover the great kestrel hangs over the open sky; swing the wind on it. Prize: the compass
///   (A+1,3) the gantry, over the entrance hall: a gap held in a west wind to the stair down
/// </summary>
public static class SpireLoft
{
    public const int Above = 3;
    public const string WestFlag = "spire:west", StairFlag = "w_loft_open", KestrelFlag = "kestrel_defeated";
    public static readonly Point Landing = new(Above + 2, 2), Hall = new(Above + 1, 2), Eyrie = new(Above + 1, 1), Gantry = new(Above + 1, 3);
    public static readonly (int cx, int cy)[] Cells = { (Above + 2, 2), (Above + 1, 2), (Above + 1, 1), (Above + 1, 3) };

    /// <summary>The loft's wind blows west (otherwise east, as it starts).</summary>
    public static bool West(SaveData s) => s.Has(WestFlag);

    /// <summary>Gaps the wind holds up while it blows east, and those it holds while it blows west.</summary>
    public static readonly List<Point> HeldEast = new(), HeldWest = new();

    /// <summary>Swings the whole loft's wind east or west.</summary>
    public static void SetWest(GameWorld w, bool west, bool instant = false)
    {
        bool changed = West(w.Save) != west;
        if (west) w.Save.Set(WestFlag); else w.Save.Flags.Remove(WestFlag);
        if (w.Map.Name != "windspire") return;
        Apply(w, west);
        if (instant || !changed) return;
        w.App.Audio.Play("gust");
        w.Shake(0.15f);
        // a gap the wind no longer holds drops whatever walks on it
        foreach (var e in w.All<Enemy>())
            if (!e.Dead && !e.Flies && w.TileAt(e.Pos) == Tile.Sky)
            {
                e.Dead = true;
                w.Burst(new Vector3(e.Pos.X, 0.2f, e.Pos.Y), new Color(240, 246, 255), 12, 2.5f, 0.16f);
            }
    }

    private static void Apply(GameWorld w, bool west)
    {
        foreach (var t in HeldEast) w.Map[t.X, t.Y] = west ? Tile.Sky : Tile.Windway;
        foreach (var t in HeldWest) w.Map[t.X, t.Y] = west ? Tile.Windway : Tile.Sky;
        foreach (var v in w.All<WindVent>()) if (v.Veers) v.Facing = v.BaseFacing + (west ? MathHelper.Pi : 0);
        w.RebuildStatic();
    }

    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.Floors.Add(new Map.Floor { Name = "1F", Cells = new Rectangle(0, 0, 3, 4) });
        m.Floors.Add(new Map.Floor { Name = "2F", Cells = new Rectangle(Above, 0, 3, 4) });
        HeldEast.Clear();
        HeldWest.Clear();
        void Held(List<Point> list, Point room, int x0, int y0, int x1, int y1)
        {
            d.Fill(room.X, room.Y, x0, y0, x1, y1, Tile.Windway);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) list.Add(new Point(room.X * Map.RoomW + x, room.Y * Map.RoomH + y));
        }
        float East = Entity.AngleOf(new Vector2(1, 0)), WestFacing = Entity.AngleOf(new Vector2(-1, 0));

        // ---------------- 1F: the stair up from the mill's east end, and the barred stair up in the entrance hall
        d.Add(new Stairs(d.LT(2, 2, 14, 1), false, d.L(Landing.X, Landing.Y, 14.5f, 2.6f), 0));
        d.Add(new Stairs(d.LT(1, 3, 14, 1), false, d.L(Gantry.X, Gantry.Y, 14.5f, 2.6f), 0) { IsOpen = w => w.Save.Has(StairFlag) });

        d.OpenEW(Hall.X, Hall.Y); d.OpenNS(Eyrie.X, Eyrie.Y); d.OpenNS(Hall.X, Hall.Y);

        // ---------------- (A+2,2) the landing: the great vane
        d.Add(new Stairs(d.LT(Landing.X, Landing.Y, 14, 1), true, d.L(2, 2, 14.5f, 2.6f), 0));
        d.Add(new WindVane("w_vaneA", d.LT(Landing.X, Landing.Y, 8, 8)) { Great = true });
        d.Add(new SignPost(d.LT(Landing.X, Landing.Y, 11, 3), "Painted on a sail-cloth:\n\"THE LOFT. Up here the wind blows east or west, all of it at once, as the vanes say. Where it runs hard along a gap it will hold you up; where it runs the other way, it won\x27t.\""));
        d.Add(new Goblin(d.LT(Landing.X, Landing.Y, 5, 4)) { Sky = true });
        d.Add(new Breakable(d.LT(Landing.X, Landing.Y, 1, 10), true));
        d.Add(new Breakable(d.LT(Landing.X, Landing.Y, 14, 10), true, ItemKind.Arrows));
        d.Gear(Landing.X, Landing.Y, 3.5f, 1.5f, 0.3f);
        d.Gear(Landing.X, Landing.Y, 12.5f, 10f, 0.8f);

        // ---------------- (A+1,2) the crosswind hall: east wind to the island, west wind to the map
        d.Fill(Hall.X, Hall.Y, 9, 1, 11, 10, Tile.Sky);
        d.Fill(Hall.X, Hall.Y, 3, 1, 5, 10, Tile.Sky);
        Held(HeldEast, Hall, 9, 5, 11, 6);
        Held(HeldWest, Hall, 3, 8, 5, 9);
        d.Add(new WindVane("w_vaneB", d.LT(Hall.X, Hall.Y, 7, 3)));
        d.Add(new WindVane("w_vaneL", d.LT(Hall.X, Hall.Y, 1, 8)));   // on the map's ledge, to call the west wind back
        d.Add(new Chest("w_map", d.LT(Hall.X, Hall.Y, 1, 4), ItemKind.DungeonMap));
        d.Add(new WindVent(d.LT(Hall.X, Hall.Y, 14, 2), WestFacing, 0.4f) { Length = 6f, Veers = true });
        d.Add(new Bat(d.LT(Hall.X, Hall.Y, 10, 3)) { Sky = true });
        d.Add(new Bat(d.LT(Hall.X, Hall.Y, 4, 5)) { Sky = true });
        d.Add(new Breakable(d.LT(Hall.X, Hall.Y, 14, 10), true));

        // ---------------- (A+1,3) the gantry: west wind to the stair down into the entrance hall
        d.Fill(Gantry.X, Gantry.Y, 10, 1, 12, 10, Tile.Sky);
        Held(HeldWest, Gantry, 10, 5, 12, 6);
        d.Add(new Stairs(d.LT(Gantry.X, Gantry.Y, 14, 1), true, d.L(1, 3, 14.5f, 2.6f), 0) { OnUse = w => w.Save.Set(StairFlag) });
        d.Add(new WindVent(d.LT(Gantry.X, Gantry.Y, 1, 3), East, 0f) { Length = 8f, Veers = true });
        d.Add(new WindVent(d.LT(Gantry.X, Gantry.Y, 1, 9), East, 1.9f) { Length = 8f, Veers = true });
        d.Add(new Archer(d.LT(Gantry.X, Gantry.Y, 13, 9)) { Sky = true });
        d.Add(new Slime(d.LT(Gantry.X, Gantry.Y, 5, 6)) { Sky = true });
        d.Add(new Breakable(d.LT(Gantry.X, Gantry.Y, 1, 10), true));
        d.Add(new Breakable(d.LT(Gantry.X, Gantry.Y, 14, 10), true, ItemKind.Heart));
        d.Gear(Gantry.X, Gantry.Y, 5.5f, 10f, 0.5f);

        // ---------------- (A+1,1) the eyrie: a rim of floor round the open sky, where Windhover hangs on the wind
        d.Fill(Eyrie.X, Eyrie.Y, 4, 2, 11, 7, Tile.Sky);
        var gap = new Rectangle(Eyrie.X * Map.RoomW + 4, Eyrie.Y * Map.RoomH + 2, 8, 6);
        var kestrel = new GreatKestrel(d.L(Eyrie.X, Eyrie.Y, 8, 1.6f), gap, Eyrie.X * Map.RoomW + 2.2f, Eyrie.X * Map.RoomW + 13.8f);
        d.Add(kestrel);
        d.Add(new WindVane("w_vaneC", d.LT(Eyrie.X, Eyrie.Y, 10, 9)));
        var compass = new Chest("w_compass", d.LT(Eyrie.X, Eyrie.Y, 13, 1), ItemKind.Compass, false, true);
        d.Add(compass);
        d.Add(new Breakable(d.LT(Eyrie.X, Eyrie.Y, 1, 10), true, ItemKind.Heart));
        d.Add(new Breakable(d.LT(Eyrie.X, Eyrie.Y, 14, 10), true, ItemKind.Heart));
        d.Gear(Eyrie.X, Eyrie.Y, 2.5f, 1.5f, 0.6f);
        d.Add(new Door(DoorKind.Shutter, "w_eyrieS", d.L(Eyrie.X, Eyrie.Y, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(KestrelFlag) || !kestrel.Awake,
        });
        kestrel.OnAwake = w =>
        {
            w.App.Play.Banner(kestrel.BossName, "The Great Kestrel", true);
            w.App.Audio.PlayMusic("boss");
        };
        kestrel.OnDefeated = w =>
        {
            w.Save.Set(KestrelFlag);
            compass.Reveal();
            w.App.Audio.PlayMusic("windspire");
            w.App.Audio.Play("secret");
        };
        d.Add(new Trigger(d.L(Eyrie.X, Eyrie.Y, 8, 6), null,
            w => w.CurrentRoom == Eyrie && !w.Save.Has(KestrelFlag) && !kestrel.Awake && w.Player.Pos.Y < Eyrie.Y * Map.RoomH + 9.6f,
            w => kestrel.Wake()));
        d.Add(new LoftWinds());
    }

    /// <summary>The wind as it was left, and the kestrel gone if beaten.</summary>
    public static void OnLoad(GameWorld w)
    {
        Apply(w, West(w.Save));
        if (w.Save.Has(KestrelFlag)) foreach (var k in w.All<GreatKestrel>()) k.Dead = true;
    }
}
