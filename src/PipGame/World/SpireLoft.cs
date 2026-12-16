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
///   (0,0) on the first floor, the windward gallery, north of the leaf store: a wind of its own (GalleryFlag) and a vane
///         in each of its four parts. East over the low gap to the east ledge; swing it west and back over the high gap
///         to the north landing; swing it east and over the gap there to the west ledge and a gem hoard; and so back
/// </summary>
public static class SpireLoft
{
    public const int Above = 3;
    public const string WestFlag = "spire:west", StairFlag = "w_loft_open", KestrelFlag = "kestrel_defeated";
    public static readonly Point Landing = new(Above + 2, 2), Hall = new(Above + 1, 2), Eyrie = new(Above + 1, 1), Gantry = new(Above + 1, 3);
    public static readonly (int cx, int cy)[] Cells = { (Above + 2, 2), (Above + 1, 2), (Above + 1, 1), (Above + 1, 3) };

    /// <summary>The first floor's windward gallery, a room of its own north of the leaf store, with a wind of its own.</summary>
    public static readonly Point Gallery = new(0, 0);
    public static readonly (int cx, int cy)[] UpperCells = { (0, 0) };
    public const string GalleryFlag = "spire:gallery_west", GalleryChest = "w_gallery";

    /// <summary>Which wind blows in a room: the loft's, the gallery's, or none (null).</summary>
    public static string FlagOf(Point room) =>
        Cells.Contains((room.X, room.Y)) ? WestFlag : room == Gallery ? GalleryFlag : null;

    /// <summary>The loft's wind, or another wind given by its flag, blows west (otherwise east, as it starts).</summary>
    public static bool West(SaveData s, string flag = WestFlag) => s.Has(flag);

    /// <summary>
    /// For each wind (the loft's, the gallery's) the gaps it holds up while it blows east, and those it holds while it
    /// blows west, filled as the map is built.
    /// </summary>
    public static readonly Dictionary<string, (List<Point> east, List<Point> west)> Held = new();

    private static (List<Point> east, List<Point> west) HeldBy(string flag) =>
        Held.TryGetValue(flag, out var h) ? h : Held[flag] = (new List<Point>(), new List<Point>());

    /// <summary>Swings the whole loft's wind east or west, or another wind if its flag is given; the others never stir.</summary>
    public static void SetWest(GameWorld w, bool west, bool instant = false, string flag = WestFlag)
    {
        bool changed = West(w.Save, flag) != west;
        if (west) w.Save.Set(flag); else w.Save.Flags.Remove(flag);
        if (w.Map.Name != "windspire") return;
        Apply(w, flag, west);
        w.RebuildStatic();
        if (instant || !changed) return;
        w.App.Audio.Play("gust");
        w.Shake(0.15f);
        // a gap the wind no longer holds drops whatever walks on it
        foreach (var e in w.All<Enemy>())
            if (!e.Dead && !e.Flies && w.TileAt(e.Pos) == Tile.Sky && FlagOf(w.Map.RoomOf(e.Pos)) == flag)
            {
                e.Dead = true;
                w.Burst(new Vector3(e.Pos.X, 0.2f, e.Pos.Y), new Color(240, 246, 255), 12, 2.5f, 0.16f);
            }
    }

    private static void Apply(GameWorld w, string flag, bool west)
    {
        if (!Held.TryGetValue(flag, out var held)) return;
        foreach (var t in held.east) w.Map[t.X, t.Y] = west ? Tile.Sky : Tile.Windway;
        foreach (var t in held.west) w.Map[t.X, t.Y] = west ? Tile.Windway : Tile.Sky;
        foreach (var v in w.All<WindVent>())
            if (v.Veers && FlagOf(w.Map.RoomOf(v.Pos)) == flag) v.Facing = v.BaseFacing + (west ? MathHelper.Pi : 0);
    }

    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.Floors.Add(new Map.Floor { Name = "1F", Cells = new Rectangle(0, 0, 3, 4) });
        m.Floors.Add(new Map.Floor { Name = "2F", Cells = new Rectangle(Above, 0, 3, 4) });
        Held.Clear();
        void Gap(bool westWind, Point room, int x0, int y0, int x1, int y1, string flag = WestFlag)
        {
            d.Fill(room.X, room.Y, x0, y0, x1, y1, Tile.Windway); // (OnLoad lets go of those the wind doesn't hold)
            var list = westWind ? HeldBy(flag).west : HeldBy(flag).east;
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
        Gap(false, Hall, 9, 5, 11, 6);
        Gap(true, Hall, 3, 8, 5, 9);
        d.Add(new WindVane("w_vaneB", d.LT(Hall.X, Hall.Y, 7, 3)));
        d.Add(new WindVane("w_vaneL", d.LT(Hall.X, Hall.Y, 1, 8)));   // on the map's ledge, to call the west wind back
        d.Add(new Chest("w_map", d.LT(Hall.X, Hall.Y, 1, 4), ItemKind.DungeonMap));
        d.Add(new WindVent(d.LT(Hall.X, Hall.Y, 14, 2), WestFacing, 0.4f) { Length = 6f, Veers = true });
        d.Add(new Bat(d.LT(Hall.X, Hall.Y, 10, 3)) { Sky = true });
        d.Add(new Bat(d.LT(Hall.X, Hall.Y, 4, 5)) { Sky = true });
        d.Add(new Breakable(d.LT(Hall.X, Hall.Y, 14, 10), true));

        // ---------------- (A+1,3) the gantry: west wind to the stair down into the entrance hall
        d.Fill(Gantry.X, Gantry.Y, 10, 1, 12, 10, Tile.Sky);
        Gap(true, Gantry, 10, 5, 12, 6);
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

        // ---------------- (0,0) on the first floor, the windward gallery: north of the leaf store, with a wind of its
        // own. Three-wide chasms (too wide for the feather) split it into a west ledge, a middle strip in line with the
        // door, and an east ledge; the middle strip is cut again into the door's end and a north landing.
        //   x:  1-3 west ledge | 4-6 chasm | 7-8 middle | 9-11 chasm | 12-14 east ledge
        // The low gap east (rows 8-9) is held in an east wind, the high one east (rows 1-2) in a west wind, and the one
        // west (rows 1-2) in an east wind again. So: east to the east ledge, swing it west there, over the high gap to
        // the north landing, swing it east there, over to the west ledge and the gem hoard; and back the same way. A gust
        // carries over the chasms, so a vane across one can be swung from afar: every part of the room can swing the
        // wind the way that lets it out, with its own vane or one in line across a chasm.
        int gx = Gallery.X, gy = Gallery.Y;
        d.OpenNS(gx, gy);
        d.Fill(gx, gy, 4, 1, 6, 10, Tile.Sky);
        d.Fill(gx, gy, 9, 1, 11, 10, Tile.Sky);
        d.Fill(gx, gy, 7, 5, 8, 7, Tile.Sky);
        Gap(false, Gallery, 9, 8, 11, 9, GalleryFlag);
        Gap(true, Gallery, 9, 1, 11, 2, GalleryFlag);
        Gap(false, Gallery, 4, 1, 6, 2, GalleryFlag);
        d.Add(new WindVane("w_vaneG1", d.LT(gx, gy, 8, 8)) { Flag = GalleryFlag });    // by the door, in the middle strip's east half: stand west of it to blow east
        d.Add(new WindVane("w_vaneG2", d.LT(gx, gy, 13, 5)) { Flag = GalleryFlag });   // the east ledge, either way
        d.Add(new WindVane("w_vaneG3", d.LT(gx, gy, 8, 4)) { Flag = GalleryFlag });    // the north landing: east from here, west at the vane across the chasm
        d.Add(new WindVane("w_vaneG4", d.LT(gx, gy, 2, 4)) { Flag = GalleryFlag });    // the west ledge, in line with the landing's
        d.Add(new Chest(GalleryChest, d.LT(gx, gy, 2, 1), ItemKind.GemHoard));
        d.Add(new SignPost(d.LT(gx, gy, 13, 9), "Chalked on a beam:\n\"THE WINDWARD GALLERY. Its wind is its own, and every vane in here answers to it. A gust will carry over a gap to a vane on the other side.\""));
        d.Add(new Bat(d.LT(gx, gy, 12, 3)) { Sky = true });
        d.Add(new Breakable(d.LT(gx, gy, 14, 10), true));
        d.Add(new Breakable(d.LT(gx, gy, 1, 10), true, ItemKind.Heart));

        d.Add(new LoftWinds());
    }

    /// <summary>Each wind as it was left, and the kestrel gone if beaten.</summary>
    public static void OnLoad(GameWorld w)
    {
        foreach (var flag in Held.Keys) Apply(w, flag, West(w.Save, flag));
        w.RebuildStatic();
        if (w.Save.Has(KestrelFlag)) foreach (var k in w.All<GreatKestrel>()) k.Dead = true;
    }
}
