using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Glacier Temple's thaw. The Undercroft grown (Phase 3): two caverns south of the drop cavern, under the temple's entrance
/// row, so nothing on the first floor moved. Each has a cold brazier: a burning arrow (flown through a torch first), the
/// Ember Blade or a blast lights it and that room thaws, its ice floors melting to water, its frozen falls (Tile.Icefall)
/// opening and its blocks of ice floating up as rafts. A frost crystal struck with the sword freezes the room again,
/// and a raft sets fast as a block in the ice where it floats. Each room keeps its own state.
///
///   (B+1,3) the meltwater hall, under the drop cavern: slide the block of ice to the pier while it's frozen, thaw the
///           room, and ride it round through the melted fall to the ledge with the dungeon map
///   (B+0,3) Rimecoil's lair: thawing its pool wakes the ice serpent. Prize: the compass
///   (2,3) on the first floor, the frozen moat in the crystal turrets' room: slide the block down the channel while
///           it's frozen, thaw the room and ride to the island in the moat for a gem hoard; freeze it from the island and
///           push the block that sets in the ring out of the way to walk back
/// </summary>
public static class Undercroft
{
    public const int Below = Frostpeak.Below;
    public static readonly Point Hall = new(Below + 1, 3), Lair = new(Below + 0, 3);
    public static readonly (int cx, int cy)[] Cells = { (Below + 0, 3), (Below + 1, 3) };
    public const string SerpentFlag = "serpent_defeated";
    /// <summary>Where the meltwater hall's block of ice starts, in tiles inside the room.</summary>
    public static readonly Point FloeStart = new(4, 5);
    /// <summary>The first floor's frozen moat, in the crystal turrets' room, its block of ice and its prize.</summary>
    public static readonly Point Moat = new(2, 3), MoatFloeStart = new(9, 5);
    public const string MoatChest = "i_moat";

    /// <summary>The flag a room sets while thawed.</summary>
    public static string ThawFlag(Point room) => $"thaw:icetemple:{room.X},{room.Y}";
    public static bool Thawed(SaveData s, Point room) => s.Has(ThawFlag(room));

    public static Point TileOf(Vector2 p) => new((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    /// <summary>Each thawing room's tiles and what each is when frozen (ice, or a frozen fall). Filled as the map is built.</summary>
    private static readonly Dictionary<Point, List<(Point tile, Tile frozen)>> Thawing = new();

    /// <summary>Thaws or freezes one room: its tiles, and its ice blocks into rafts or back.</summary>
    public static void SetThawed(GameWorld w, Point room, bool on, bool instant = false)
    {
        bool changed = Thawed(w.Save, room) != on;
        if (on) w.Save.Set(ThawFlag(room)); else w.Save.Flags.Remove(ThawFlag(room));
        if (w.Map.Name != "icetemple") return;
        Apply(w.Map, room, on);
        if (on)
        {
            // blocks of ice on water float up as rafts
            foreach (var b in w.All<PushBlock>().Where(b => b.Model == Models.IceFloe && w.Map.RoomOf(b.Pos) == room).ToList())
            {
                var t = TileOf(b.Pos);
                if (w.Map[t.X, t.Y] != Tile.Water) continue;
                b.Dead = true;
                w.Add(new IceRaft(t));
            }
        }
        else
        {
            foreach (var raft in w.All<IceRaft>().Where(r => w.Map.RoomOf(r.Pos) == room).ToList())
            {
                raft.Dead = true;
                var t = raft.Tile;
                if (w.Map[t.X, t.Y] == Tile.Icefall) w.Map[t.X, t.Y] = Tile.Ice; // frozen in where the fall was
                w.Add(Floe(new Vector2(t.X + 0.5f, t.Y + 0.5f)));
            }
        }
        w.RebuildStatic();
        if (instant || !changed) return;
        w.App.Audio.Play(on ? "tide" : "shard");
        w.Shake(0.25f);
        w.Burst(new Vector3(room.X * Map.RoomW + 8, 0.3f, room.Y * Map.RoomH + 6), on ? new Color(170, 210, 240) : new Color(230, 246, 255), 30, 6f, 0.1f, true);
        var p = w.Player;
        if (on && w.TileAt(p.Pos) == Tile.Water) p.Plunge();
        if (!on && p.State == Player.St.Ride && w.All<IceRaft>().All(r => !r.Carrying)) p.LeaveCart(p.Pos);
        // the thaw drowns whatever walked on the ice
        if (on)
            foreach (var e in w.All<Enemy>())
                if (!e.Dead && !e.Flies && e is not IBoss && w.Map.RoomOf(e.Pos) == room && w.TileAt(e.Pos) == Tile.Water)
                {
                    e.Dead = true;
                    w.Burst(new Vector3(e.Pos.X, 0.1f, e.Pos.Y), new Color(170, 220, 240), 12, 2.5f, 0.1f);
                }
    }

    private static void Apply(Map m, Point room, bool on)
    {
        if (!Thawing.TryGetValue(room, out var tiles)) return;
        foreach (var (t, frozen) in tiles) m[t.X, t.Y] = on ? Tile.Water : frozen;
    }

    private static PushBlock Floe(Vector2 at) => new(at) { Model = Models.IceFloe };

    /// <summary>The serpent's breath freezes a path across the water.</summary>
    public static void Freeze(GameWorld w, List<Point> path)
    {
        foreach (var t in path) w.Map[t.X, t.Y] = Tile.Ice;
        w.RebuildStatic();
        foreach (var t in path) w.Burst(new Vector3(t.X + 0.5f, 0.1f, t.Y + 0.5f), new Color(230, 246, 255), 4, 2f, 0.08f, true);
    }

    /// <summary>The serpent dives and its path thaws: anyone still on it goes in.</summary>
    public static void Melt(GameWorld w, IceSerpent s)
    {
        if (s.Path.Count == 0) return;
        foreach (var t in s.Path)
        {
            if (w.Map[t.X, t.Y] == Tile.Ice) w.Map[t.X, t.Y] = Tile.Water;
            w.Burst(new Vector3(t.X + 0.5f, 0.05f, t.Y + 0.5f), new Color(170, 210, 240), 3, 1.6f, 0.08f);
        }
        s.Path.Clear();
        w.RebuildStatic();
        w.App.Audio.Play("splash", 0.6f);
        if (w.TileAt(w.Player.Pos) == Tile.Water) w.Player.Plunge();
    }

    /// <summary>Builds the two caverns into the temple (whose RoomBuilder already holds their cells).</summary>
    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        Thawing.Clear();
        void Thaw(Point room, int x0, int y0, int x1, int y1)
        {
            if (!Thawing.TryGetValue(room, out var list)) Thawing[room] = list = new();
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int tx = room.X * Map.RoomW + x, ty = room.Y * Map.RoomH + y;
                if (m[tx, ty] is Tile.Ice or Tile.Icefall) list.Add((new Point(tx, ty), m[tx, ty]));
            }
        }
        int hx = Hall.X, hy = Hall.Y, lx = Lair.X, ly = Lair.Y;

        // ---------------- (B+1,3) the meltwater hall, south of the drop cavern
        d.OpenNS(hx, 2);
        d.OpenEW(lx, ly);
        d.Fill(hx, hy, 3, 3, 14, 10, Tile.Ice);              // the basin, frozen
        d.Fill(hx, hy, 1, 3, 2, 6, Tile.Floor);              // the west walk, down to the lair's door
        d.Fill(hx, hy, 1, 7, 6, 7, Tile.Wall);               // the map's ledge, walled off...
        d.Fill(hx, hy, 6, 8, 6, 9, Tile.Wall);
        d.Fill(hx, hy, 1, 8, 5, 10, Tile.Floor);
        d.T(hx, hy, 6, 10, Tile.Icefall);                    // ...but for a frozen fall
        d.T(hx, hy, 12, 3, Tile.Floor); d.T(hx, hy, 12, 4, Tile.Floor); // the pier
        d.T(hx, hy, 13, 5, Tile.Wall);                       // a pillar that stops a sliding block by the pier
        Thaw(Hall, 1, 1, 14, 10);
        d.Add(new ColdBrazier(d.LT(hx, hy, 2, 1), Hall));
        d.Add(new Fire(d.LT(hx, hy, 5, 1), false));
        d.Add(new FrostCrystal(d.LT(hx, hy, 13, 1), Hall));
        d.Add(Floe(d.LT(hx, hy, FloeStart.X, FloeStart.Y)));
        d.Add(new Chest("i_map", d.LT(hx, hy, 2, 8), ItemKind.DungeonMap));
        d.Add(new SignPost(d.LT(hx, hy, 9, 2), "Frost-carved words:\n\"Fire wakes the water. Frost puts it back to sleep. What's frozen in place floats where it was left.\""));
        d.Add(new Bat(d.LT(hx, hy, 9, 7)));
        d.Add(new Slime(d.LT(hx, hy, 10, 9), true));
        d.Add(new Breakable(d.LT(hx, hy, 1, 1), true));

        // ---------------- (2,3) on the first floor, the crystal turrets' room: the frozen moat. An island in its east
        // half, ringed by a frozen fall, holds a gem hoard. Frozen, the fall walls it in; thawed, the moat is water. The
        // block of ice by the moat, slid onto it while frozen, floats up as a raft to ride to the island. The frost
        // crystal is on the island: freezing sets the raft fast in the ring where the fall was, and pushed out it leaves
        // the way open. The torch and the brazier stand in one column by the west door, so nothing on the island can
        // light it and thaw Pip in.
        int mx = Moat.X, my = Moat.Y;
        foreach (var x in new[] { 11, 12, 13, 14 }) d.T(mx, my, x, 5, Tile.Wall); // the moat's north wall, beside the pillar
        d.Fill(mx, my, 9, 6, 9, 9, Tile.Ice);                  // the channel the block slides down
        d.T(mx, my, 9, 10, Tile.Wall);                         // which stops it beside the island's row
        d.Fill(mx, my, 10, 6, 14, 10, Tile.Icefall);           // the frozen fall all round...
        d.Fill(mx, my, 11, 7, 13, 9, Tile.Floor);              // ...the island
        Thaw(Moat, 9, 6, 14, 10);
        d.Add(Floe(d.LT(mx, my, MoatFloeStart.X, MoatFloeStart.Y)));
        d.Add(new Fire(d.LT(mx, my, 1, 3), false));
        d.Add(new ColdBrazier(d.LT(mx, my, 1, 9), Moat));
        d.Add(new FrostCrystal(d.LT(mx, my, 13, 7), Moat));
        d.Add(new Chest(MoatChest, d.LT(mx, my, 12, 7), ItemKind.GemHoard));
        d.Add(new SignPost(d.LT(mx, my, 5, 9), "Frost-carved words:\n\"Asleep, the moat is a wall. Woken, it carries what was frozen in it. Put it back to sleep, and that sets fast where it was left.\""));

        // ---------------- (B+0,3) Rimecoil's lair: a ring of floor round a frozen pool
        d.Fill(lx, ly, 3, 3, 12, 8, Tile.Ice);
        Thaw(Lair, 3, 3, 12, 8);
        var pool = new Rectangle(lx * Map.RoomW + 3, ly * Map.RoomH + 3, 10, 6);
        var serpent = new IceSerpent(d.L(lx, ly, 8, 6), pool);
        d.Add(serpent);
        d.Add(new ColdBrazier(d.LT(lx, ly, 2, 1), Lair));
        d.Add(new Fire(d.LT(lx, ly, 6, 1), false));
        d.Add(new Fire(d.LT(lx, ly, 13, 10), true));
        var compass = new Chest("i_compass", d.LT(lx, ly, 1, 6), ItemKind.Compass, false, true);
        d.Add(compass);
        d.Add(new Breakable(d.LT(lx, ly, 1, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(lx, ly, 14, 1), true, ItemKind.Arrows));
        d.Add(new Door(DoorKind.Shutter, "i_lairE", d.L(lx, ly, 15.5f, 6), true)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(SerpentFlag) || !serpent.Awake,
        });
        serpent.OnAwake = w =>
        {
            w.App.Play.Banner(serpent.BossName, "The Undercroft's Ice Serpent", true);
            w.App.Audio.PlayMusic("boss");
        };
        serpent.OnDefeated = w =>
        {
            w.Save.Set(SerpentFlag);
            compass.Reveal();
            w.App.Audio.PlayMusic("icetemple");
            w.App.Audio.Play("secret");
        };
        d.Add(new Trigger(d.L(lx, ly, 8, 6), null,
            w => w.CurrentRoom == Lair && Thawed(w.Save, Lair) && !w.Save.Has(SerpentFlag) && !serpent.Awake,
            w => serpent.Wake()));
    }

    /// <summary>The Undercroft's part of the temple's OnLoad: rooms as they were left, the serpent's fight fresh.</summary>
    public static void OnLoad(GameWorld w)
    {
        // a fight left half done starts again from a frozen pool
        if (!w.Save.Has(SerpentFlag)) w.Save.Flags.Remove(ThawFlag(Lair));
        else foreach (var s in w.All<IceSerpent>()) s.Dead = true;
        foreach (var room in new[] { Hall, Lair, Moat })
            if (Thawed(w.Save, room)) SetThawed(w, room, true, true);
        // the hall's and the moat's blocks go back where they started each time Pip comes in, till the prize is found
        w.RoomEntered += room =>
        {
            if (room == Hall && !w.Save.Has("chest:i_map")) Reset(w, Hall, FloeStart);
            if (room == Moat && !w.Save.Has("chest:" + MoatChest)) Reset(w, Moat, MoatFloeStart);
        };
    }

    /// <summary>A room frozen again with its block back at the start (and any frozen-in gap walled by its fall again).</summary>
    private static void Reset(GameWorld w, Point room, Point start)
    {
        SetThawed(w, room, false, true);
        Apply(w.Map, room, false);
        foreach (var b in w.All<PushBlock>().Where(b => b.Model == Models.IceFloe && w.Map.RoomOf(b.Pos) == room).ToList()) b.Dead = true;
        foreach (var r in w.All<IceRaft>().Where(r => w.Map.RoomOf(r.Pos) == room).ToList()) r.Dead = true;
        w.Add(Floe(new Vector2(room.X * Map.RoomW + start.X + 0.5f, room.Y * Map.RoomH + start.Y + 0.5f)));
        w.RebuildStatic();
    }
}
