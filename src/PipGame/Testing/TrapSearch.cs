using Microsoft.Xna.Framework;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Testing;

/// <summary>
/// Looks for places Pip can get into but not out of. It models how Pip moves around a map:
/// walking between open tiles, and the hookshot, which pulls Pip one-way to the tile in front
/// of a post. A trap is a tile Pip can reach from the map's start but from which Pip can't
/// get back to the start. (Walking is two-way, so only the hookshot can make one.)
/// With <c>jump</c>, Pip can also hop with the Jump Feather to any tile up to two away (straight or
/// diagonal) over water and holes but not over anything solid; a jump is two-way too.
/// With <c>swim</c>, Pip has the Flippers: deep water is open on maps that allow swimming, though
/// he can neither jump nor fire the hookshot from it.
/// Things Pip can clear or open eventually (doors, cracked walls, push blocks, pots, leaf
/// piles, ice barriers, ordinary enemies) count as passable; everything else solid blocks.
/// </summary>
public static class TrapSearch
{
    public sealed class Trap
    {
        public List<Point> Tiles = new();
        public Point EnteredFrom;   // where the hookshot was fired from to get in
        public override string ToString() =>
            $"{Tiles.Count} tile(s) around {Tiles[0]} (reached by hookshot from {EnteredFrom}): {string.Join(" ", Tiles.Take(8))}{(Tiles.Count > 8 ? " ..." : "")}";
    }

    /// <summary>How much of the map the last search covered, for the log.</summary>
    public static string LastStats = "";

    /// <summary>Every tile the last search found Pip could reach from the start.</summary>
    public static HashSet<Point> LastReach = new();

    private static readonly Point[] Dirs = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

    /// <summary>Things that stay put for good: Pip can neither walk through them nor clear them.</summary>
    private static bool Permanent(Entity e) => !e.Dead && e switch
    {
        Chest => true,       // even a hidden chest: once revealed it stands there
        HookPost => true,
        Npc or SignPost or EyeSwitch or Fire or FireBar or Pinwheel or WindVent or Turret => true,
        _ => false,
    };

    public static List<Trap> Find(GameWorld w, Vector2 startPos, bool jump = false, bool swim = false)
    {
        var m = w.Map;
        var blocked = new HashSet<Point>();
        var posts = new List<Point>();
        foreach (var e in w.Entities)
        {
            if (e is HookPost && !e.Dead) posts.Add(new Point((int)e.Pos.X, (int)e.Pos.Y));
            if (!Permanent(e)) continue;
            var h = e.CollHalf;
            for (int y = (int)(e.Pos.Y - h.Y - 1); y <= (int)(e.Pos.Y + h.Y + 1); y++)
            for (int x = (int)(e.Pos.X - h.X - 1); x <= (int)(e.Pos.X + h.X + 1); x++)
                if (MathF.Abs(e.Pos.X - (x + 0.5f)) < h.X + 0.3f && MathF.Abs(e.Pos.Y - (y + 0.5f)) < h.Y + 0.3f)
                    blocked.Add(new Point(x, y));
        }
        var postSet = posts.ToHashSet();

        bool swimHere = swim && m.Swimmable;
        bool Wet(Point p) => swimHere && m[p.X, p.Y] == Tile.Water;
        bool Stand(Point p) => p.X >= 0 && p.Y >= 0 && p.X < m.W && p.Y < m.H
            && (!Map.IsSolid(m[p.X, p.Y]) || Wet(p)) && !Map.IsHole(m[p.X, p.Y]) && m[p.X, p.Y] != Tile.Void && !blocked.Contains(p);

        // every move: walks both ways, hookshot pulls one way
        var forward = new Dictionary<Point, List<Point>>();
        var hookFrom = new Dictionary<(Point, Point), bool>();
        void Edge(Point a, Point b, bool hook)
        {
            if (!forward.TryGetValue(a, out var l)) forward[a] = l = new List<Point>();
            l.Add(b);
            if (hook) hookFrom[(a, b)] = true;
        }
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var p = new Point(x, y);
            if (!Stand(p)) continue;
            foreach (var d in Dirs)
            {
                var q = new Point(x + d.X, y + d.Y);
                if (Stand(q)) Edge(p, q, false);
                if (Wet(p)) continue; // swimming: no hookshot
                // the chain: up to 8 tiles, over holes, stopped by walls, trees and solid things
                for (int k = 1; k <= 8; k++)
                {
                    var t = new Point(x + d.X * k, y + d.Y * k);
                    if (t.X < 0 || t.Y < 0 || t.X >= m.W || t.Y >= m.H) break;
                    if (m.IsDungeon && m.RoomOf(new Vector2(t.X + 0.5f, t.Y + 0.5f)) != m.RoomOf(new Vector2(x + 0.5f, y + 0.5f))) break;
                    if (postSet.Contains(t))
                    {
                        var land = new Point(t.X - d.X, t.Y - d.Y);
                        if (k > 1 && Stand(land)) Edge(p, land, true);
                        break;
                    }
                    if (Map.BlocksProjectiles(m[t.X, t.Y]) || blocked.Contains(t)) break;
                }
            }
            if (jump && !Wet(p))
                for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < 2) continue;   // next door: walking covers it
                    var q = new Point(x + dx, y + dy);
                    if (!Stand(q) || (m.IsDungeon && m.RoomOf(new Vector2(q.X + 0.5f, q.Y + 0.5f)) != m.RoomOf(new Vector2(x + 0.5f, y + 0.5f)))) continue;
                    if (JumpClear(x, y, dx, dy)) Edge(p, q, false);
                }
        }

        // a hop passes over water and holes, never over walls, trees, fences or anything that stays put;
        // Pip's whole body sweeps along it, so he can't slip between two things that only touch at a corner
        bool JumpClear(int x, int y, int dx, int dy)
        {
            const float r = 0.29f;
            for (int i = 1; i < 16; i++)
            {
                float cx = x + 0.5f + dx * i / 16f, cy = y + 0.5f + dy * i / 16f;
                foreach (var (ox, oy) in new[] { (-r, -r), (r, -r), (-r, r), (r, r) })
                {
                    int tx = (int)MathF.Floor(cx + ox), ty = (int)MathF.Floor(cy + oy);
                    var t = m[tx, ty];
                    if ((Map.IsSolid(t) && t != Tile.Water) || t == Tile.Void || blocked.Contains(new Point(tx, ty))) return false;
                }
            }
            return true;
        }

        // stairs: stepping onto one puts Pip by the other end (each end is its own one-way move);
        // a drop: walking into one of its holes lands Pip on the floor below
        Point TileOf(Vector2 v) => new((int)MathF.Floor(v.X), (int)MathF.Floor(v.Y));
        foreach (var st in w.Entities.OfType<Stairs>())
            if (!st.Dead && st.Open && Stand(TileOf(st.Pos)) && Stand(TileOf(st.To))) Edge(TileOf(st.Pos), TileOf(st.To), false);
        foreach (var dr in m.Drops)
            for (int y = dr.Area.Top; y < dr.Area.Bottom; y++)
            for (int x = dr.Area.Left; x < dr.Area.Right; x++)
            {
                if (!Map.IsDrop(m[x, y])) continue;
                var land = TileOf(new Vector2(x + 0.5f, y + 0.5f) + dr.Offset);
                if (!Stand(land)) continue;
                foreach (var d in Dirs)
                {
                    var n = new Point(x + d.X, y + d.Y);
                    if (Stand(n)) Edge(n, land, false);
                }
            }

        // a mine cart: from beside any end of its line, a ride to beside any other (the points lever sends it either way)
        var carted = new HashSet<Point>();
        foreach (var cart in w.Entities.OfType<MineCart>())
        {
            if (cart.Dead || !carted.Add(cart.Tile)) continue;
            var ends = MineCart.Ends(m, cart.Tile);
            var access = new List<Point>();
            foreach (var end in ends)
                foreach (var d in Dirs)
                {
                    var n = new Point(end.X + d.X, end.Y + d.Y);
                    if (Stand(n) && !m.Rails.Contains(n)) access.Add(n);
                }
            foreach (var a in access)
                foreach (var b in access)
                    if (a != b) Edge(a, b, false);
        }

        var start = new Point((int)startPos.X, (int)startPos.Y);
        if (!Stand(start))
            foreach (var d in Dirs)
                if (Stand(new Point(start.X + d.X, start.Y + d.Y))) { start = new Point(start.X + d.X, start.Y + d.Y); break; }

        // reachable from the start
        var reach = Flood(start, p => forward.TryGetValue(p, out var l) ? l : (IEnumerable<Point>)Array.Empty<Point>());
        // able to get back to the start (the same moves, followed backwards)
        var backward = new Dictionary<Point, List<Point>>();
        foreach (var (a, l) in forward)
            foreach (var b in l)
            {
                if (!backward.TryGetValue(b, out var bl)) backward[b] = bl = new List<Point>();
                bl.Add(a);
            }
        var home = Flood(start, p => backward.TryGetValue(p, out var l) ? l : (IEnumerable<Point>)Array.Empty<Point>());

        LastReach = reach;
        LastStats = $"{reach.Count} tiles reachable, {hookFrom.Count} hookshot moves";

        // trapped tiles, grouped into walkable pockets
        var trapped = reach.Where(p => !home.Contains(p)).ToHashSet();
        var traps = new List<Trap>();
        var seen = new HashSet<Point>();
        foreach (var p in trapped.OrderBy(p => p.Y).ThenBy(p => p.X))
        {
            if (!seen.Add(p)) continue;
            var trap = new Trap();
            var q = new Queue<Point>();
            q.Enqueue(p);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                trap.Tiles.Add(c);
                foreach (var d in Dirs)
                {
                    var n = new Point(c.X + d.X, c.Y + d.Y);
                    if (trapped.Contains(n) && seen.Add(n)) q.Enqueue(n);
                }
            }
            // which hookshot shot leads in from outside the pocket
            var pocket = trap.Tiles.ToHashSet();
            foreach (var ((a, b), _) in hookFrom)
                if (pocket.Contains(b) && !pocket.Contains(a) && reach.Contains(a)) { trap.EnteredFrom = a; break; }
            traps.Add(trap);
        }
        return traps;
    }

    private static HashSet<Point> Flood(Point start, Func<Point, IEnumerable<Point>> next)
    {
        var seen = new HashSet<Point> { start };
        var q = new Queue<Point>();
        q.Enqueue(start);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in next(c))
                if (seen.Add(n)) q.Enqueue(n);
        }
        return seen;
    }
}
