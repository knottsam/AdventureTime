using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Sunken Ruin's east wing (Phase 3): a column of four rooms east of the great hall, an optional side route
/// opened in chapter one, so the ruin grew east only (48 to 64 wide) and no older room moved. The rooms are dark
/// until sunlight is let in: an arrow knocks open a shutter high in the north wall, light pours in, the shades
/// melt, and walkways of sun-glass show across the pits. A room once solved stays lit.
///
///   (3,0) the hound's lair: three shutters; the stone hound sets solid in their pools. Prize: the compass
///   (3,1) the mirror room: the shutter's light, turned by two mirrors onto the sun crystal, opens the lair;
///         once the hound is beaten, the bar on its west door lifts: a way back into the big-key room (2,1)
///   (3,2) twin windows: both shutters open at once. Prize: the dungeon map
///   (3,3) the dim hall: one shutter shows the walkway north; its west door opens off the great hall
/// </summary>
public static class RuinWing
{
    public const int Col = 3;
    public static readonly Point[] Rooms = { new(3, 0), new(3, 1), new(3, 2), new(3, 3) };
    public static readonly (int cx, int cy)[] Cells = { (3, 0), (3, 1), (3, 2), (3, 3) };
    public const string HoundFlag = "hound_defeated", CrystalId = "d_crystal";
    /// <summary>Set when the bar on the mirror room's west door is lifted, from the wing side, once the hound is beaten: a way back into the big-key room.</summary>
    public const string ShortcutFlag = "sun:shortcut";

    /// <summary>The flag a room sets once it is solved: lit for good.</summary>
    public static string SolvedFlag(Point room) => $"sun:dungeon:{room.X},{room.Y}";

    /// <summary>The walkways of sun-glass each room shows once it is solved, as tile rectangles inside the room.</summary>
    private static readonly Dictionary<Point, Rectangle[]> Walkways = new()
    {
        [new Point(3, 3)] = new[] { new Rectangle(7, 2, 2, 3) },
        [new Point(3, 2)] = new[] { new Rectangle(7, 2, 2, 3) },
    };

    public static bool Solved(SaveData s, Point room) => s.Has(SolvedFlag(room));

    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.BossAt = new Point(1, 0); // the guardian's lair, no longer the middle of the top row
        // ---------------- (3,3) the dim hall: in from the great hall's east end; one shutter shows the way north
        d.OpenEW(2, 3);
        d.OpenNS(Col, 2);
        d.Fill(Col, 3, 1, 2, 14, 4, Tile.Pit);
        d.Add(new SunShutter("d_sun33", d.L(Col, 3, 11.5f, 1), 0) { HeldOpen = w => Solved(w.Save, new Point(3, 3)) });
        d.Add(new SignPost(d.LT(Col, 3, 2, 9), "Carved into the stone:\n\"The old ones let the sun in through the high windows. Where it falls, the way is shown, and the shadows flee.\""));
        d.Add(new Shade(d.LT(Col, 3, 5, 8)));
        d.Add(new Shade(d.LT(Col, 3, 11, 7)));
        d.Add(new Breakable(d.LT(Col, 3, 14, 10), true));
        d.Add(new Breakable(d.LT(Col, 3, 13, 10), true));

        // ---------------- (3,2) twin windows: two shutters, both open at once; the dungeon map
        d.OpenNS(Col, 1);
        d.Fill(Col, 2, 1, 2, 14, 4, Tile.Pit);
        d.T(Col, 2, 6, 8, Tile.Wall); d.T(Col, 2, 9, 8, Tile.Wall);
        foreach (var (id, lx) in new[] { ("d_sun32a", 3.5f), ("d_sun32b", 12.5f) })
            d.Add(new SunShutter(id, d.L(Col, 2, lx, 1), 5f) { HeldOpen = w => Solved(w.Save, new Point(3, 2)) });
        d.Add(new Chest("d_map", d.LT(Col, 2, 11, 9), ItemKind.DungeonMap, false, true));
        d.Add(new Shade(d.LT(Col, 2, 3, 7)));
        d.Add(new Shade(d.LT(Col, 2, 12, 6)));
        d.Add(new Shade(d.LT(Col, 2, 8, 9)));
        d.Add(new Breakable(d.LT(Col, 2, 1, 10), true));
        d.Add(new Breakable(d.LT(Col, 2, 14, 10), true, ItemKind.Arrows));

        // ---------------- (3,1) the mirror room: the shutter's light, turned by two mirrors, onto the sun crystal
        d.OpenNS(Col, 0);
        d.Add(new SunShutter("d_sun31", d.L(Col, 1, 2.5f, 1), 6f) { Lean = 1f, HeldOpen = w => Solved(w.Save, new Point(3, 1)) });
        d.Add(new SunMirror("d_mirrorA", d.LT(Col, 1, 3, 2), 3, Vector2.UnitY));
        d.Add(new SunMirror("d_mirrorB", d.LT(Col, 1, 12, 2), 1, Vector2.UnitX));
        var crystal = new SunCrystal(CrystalId, d.LT(Col, 1, 12, 8));
        crystal.OnLit = w => Solve(w, new Point(3, 1));
        d.Add(crystal);
        foreach (var (lx, ly) in new[] { (6, 5), (9, 5), (6, 8), (9, 8) }) d.T(Col, 1, lx, ly, Tile.Wall);
        d.Add(new Door(DoorKind.Shutter, "d_sunDoor", d.L(Col, 1, 8, 0.5f), false) { StartsOpen = false, OpenCondition = w => w.Save.Has("sun:" + CrystalId) });
        d.Add(new Shade(d.LT(Col, 1, 4, 8)));
        d.Add(new Shade(d.LT(Col, 1, 11, 5)));
        d.Add(new Breakable(d.LT(Col, 1, 1, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(Col, 1, 14, 10), true));
        // the way back: a barred door west into the big-key room, lifted from this side once the hound is beaten
        d.OpenEW(2, 1);
        d.Add(new Door(DoorKind.Shutter, "d_wingW", d.L(Col, 1, 0.5f, 6), true) { StartsOpen = false, OpenCondition = w => w.Save.Has(ShortcutFlag) });
        d.Add(new Trigger(d.L(Col, 1, 2, 6), ShortcutFlag,
            w => w.CurrentRoom == new Point(Col, 1) && w.Save.Has(HoundFlag),
            w => w.App.Audio.Play("secret")));

        // ---------------- (3,0) the hound's lair: three shutters; the compass
        var hound = new StoneHound(d.L(Col, 0, 8, 5.5f));
        d.Add(hound);
        var compass = new Chest("d_compass", d.LT(Col, 0, 8, 7), ItemKind.Compass, false, true);
        d.Add(compass);
        foreach (var (id, lx) in new[] { ("d_sun30a", 3.5f), ("d_sun30b", 8f), ("d_sun30c", 12.5f) })
            d.Add(new SunShutter(id, d.L(Col, 0, lx, 1), 5f) { HeldOpen = w => w.Save.Has(HoundFlag) });
        foreach (var (lx, ly) in new[] { (1, 10), (14, 10) }) d.Add(new Breakable(d.LT(Col, 0, lx, ly), true, ItemKind.Arrows));
        d.Add(new ArrowSpring(d.L(Col, 0, 8, 9.5f)));
        d.Add(new Door(DoorKind.Shutter, "d_houndS", d.L(Col, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(HoundFlag) || !hound.Awake,
        });
        hound.OnAwake = w =>
        {
            w.App.Play.Banner(hound.BossName, "Keeper of the Sunlit Wing", true);
            w.App.Audio.PlayMusic("boss");
        };
        hound.OnDefeated = w =>
        {
            w.Save.Set(HoundFlag);
            compass.Reveal();
            Solve(w, new Point(3, 0));
            w.App.Audio.PlayMusic("dungeon");
        };
        d.Add(new Trigger(d.L(Col, 0, 8, 6), null,
            w => w.CurrentRoom == new Point(3, 0) && !w.Save.Has(HoundFlag) && w.Player.Pos.Y < 9.6f,
            w => hound.Wake()));
    }

    /// <summary>The part of the ruin's OnLoad for the wing: solved rooms stay lit, and the light is watched.</summary>
    public static void OnLoad(GameWorld w)
    {
        bool rebuilt = false;
        foreach (var room in Rooms)
        {
            if (!Solved(w.Save, room)) continue;
            rebuilt |= ShowWalkways(w, room);
            // the shades of a lit room melted long ago
            foreach (var sh in w.All<Shade>().Where(sh => w.Map.RoomOf(sh.Pos) == room).ToList()) sh.Dead = true;
        }
        if (w.Save.Has(HoundFlag)) foreach (var h in w.All<StoneHound>()) h.Dead = true;
        if (rebuilt) w.RebuildStatic();
        w.Add(new SunWing());
    }

    private static bool ShowWalkways(GameWorld w, Point room)
    {
        if (!Walkways.TryGetValue(room, out var ways)) return false;
        foreach (var r in ways)
            for (int y = r.Top; y < r.Bottom; y++)
            for (int x = r.Left; x < r.Right; x++)
                w.Map[room.X * Map.RoomW + x, room.Y * Map.RoomH + y] = Tile.Sunway;
        return true;
    }

    /// <summary>A room is solved: lit for good, and its walkways show.</summary>
    public static void Solve(GameWorld w, Point room)
    {
        if (Solved(w.Save, room)) return;
        w.Save.Set(SolvedFlag(room));
        if (ShowWalkways(w, room))
        {
            w.RebuildStatic();
            w.Shake(0.3f);
            foreach (var r in Walkways[room])
                for (int y = r.Top; y < r.Bottom; y++)
                    w.Poof(new Vector3(room.X * Map.RoomW + r.Center.X, 0.2f, room.Y * Map.RoomH + y + 0.5f));
        }
        w.App.Audio.Play("secret");
        if (room == new Point(3, 2))
            foreach (var c in w.All<Chest>().Where(c => c.Id == "d_map")) c.Reveal();
    }

    /// <summary>
    /// Watches the wing's light: how lit each room is (eased, so the sun pours in and ebbs away), the mirrors' beams,
    /// and the rooms solved by the shutters. Draws nothing.
    /// </summary>
    private sealed class SunWing : Entity
    {
        private readonly Dictionary<Point, float> _lit = new();

        public SunWing() { Radius = 0.01f; Persistent = true; } // watches every room, not just the one Pip is in

        public override void Added()
        {
            foreach (var room in Rooms) _lit[room] = Target(room);
            W.RoomDark = room => _lit.TryGetValue(room, out var l) ? 1 - l : 0;
        }

        private float Target(Point room)
        {
            if (Solved(W.Save, room)) return 1;
            float shine = 0;
            foreach (var s in W.All<SunShutter>())
                if (W.Map.RoomOf(s.Pos) == room) shine = MathF.Max(shine, s.Shine);
            return shine;
        }

        public override void Update(float dt)
        {
            foreach (var room in Rooms)
            {
                float t = Target(room), l = _lit[room];
                _lit[room] = l + (t - l) * MathF.Min(1, dt * (t > l ? 4f : 2.5f));
            }
            var shutters = W.All<SunShutter>().ToList();
            // a room solved by its shutters alone
            bool Open(string id) => shutters.Any(s => s.Id == id && s.Open);
            if (Open("d_sun33")) Solve(W, new Point(3, 3));
            if (Open("d_sun32a") && Open("d_sun32b")) Solve(W, new Point(3, 2));
            TraceBeams(shutters);
        }

        /// <summary>Sunlight on a mirror throws a beam its way, on to the next mirror or the crystal.</summary>
        private void TraceBeams(List<SunShutter> shutters)
        {
            var mirrors = W.All<SunMirror>().ToList();
            foreach (var m in mirrors) { m.Lit = false; m.BeamLength = 0; }
            var queue = new Queue<SunMirror>(mirrors.Where(m => shutters.Any(s => s.InPool(m.Pos, 0.2f))));
            foreach (var m in queue) { m.Lit = true; m.In = Vector2.UnitY; } // the sun comes down from the north wall
            var crystals = W.All<SunCrystal>().ToList();
            while (queue.Count > 0)
            {
                var m = queue.Dequeue();
                var dir = m.Out;
                float len = 0.5f;
                for (; len < 20; len += 0.1f)
                {
                    var p = m.Pos + dir * len;
                    if (Map.IsSolid(W.TileAt(p))) break;
                    var next = mirrors.FirstOrDefault(o => o != m && Vector2.Distance(o.Pos, p) < 0.4f);
                    if (next != null)
                    {
                        if (!next.Lit) { next.Lit = true; next.In = dir; queue.Enqueue(next); }
                        break;
                    }
                    var c = crystals.FirstOrDefault(o => Vector2.Distance(o.Pos, p) < 0.4f);
                    if (c != null) { c.Strike(); break; }
                }
                m.BeamLength = len;
            }
        }

        public override void Draw(Renderer3D r) { }
    }
}
