using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The ground Cinder Peak grew into south of Dagny's camp: the lower camp where her crew of moles work, the
/// headframe over her mine, a hot pool with an islet (the Flippers) and a nook choked with settled ash (the
/// Gale Fan), and rock crawlers. The mine is a map of its own, three rooms in a row: carts ride the rails
/// over the drops and the lava, a points lever sets which way they go, and at the bottom Dagny's nephew
/// Rubble is trapped behind a cave-in (bombs).
/// </summary>
public static class Mine
{
    /// <summary>Cinder Peak's size before it grew (south only): everything in it kept its place.</summary>
    public const int OldH = 40;
    public const int CinderW = 44, CinderH = 56;

    /// <summary>The headframe's shaft (the warp into the mine), and where Pip comes back out.</summary>
    public static readonly Point Shaft = new(25, 42);
    public static readonly Vector2 ExitPos = new(25.5f, 44.6f);
    public static readonly Vector2 InsidePos = new(8.0f, 9.6f);

    /// <summary>The hot pool and its islet (a glimmer shell; the Flippers).</summary>
    public static readonly Rectangle HotPool = new(8, 45, 5, 5);
    public static readonly Point Islet = new(10, 47);
    /// <summary>The ash nook, its gap choked with settled ash (the Gale Fan), and a shell inside.</summary>
    public static readonly Rectangle Nook = new(35, 48, 7, 6);
    public static readonly Point NookGap = new(38, 48);
    public const string AshId = "cp_ash";

    public static readonly Vector2 RubbleCampPos = new(34.3f, 46.7f);
    /// <summary>Rubble's alcove behind the cave-in, in the mine's third room.</summary>
    public static readonly Point CaveIn = new(2 * 16 + 12, 2);
    public const string CaveInId = "mn_cavein";

    public const string RubbleStart = "q:rubble:start", RubbleFree = "q:rubble:free", RubbleDone = "q:rubble:done";

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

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

    /// <summary>Lays out the new ground south of the old rim. Called after Cinder Peak's own scatter, before its props.</summary>
    public static void Grow(Map m, List<Entity> E)
    {
        // ---- the old south rim stays, with a gap for the path down
        for (int y = OldH - 2; y < OldH; y++)
            for (int x = 2; x < m.W - 2; x++)
                m[x, y] = Hash(x, y) < 0.6f ? Tile.Tree : Tile.Boulder;
        m.Fill(30, 27, 31, 45, Tile.Path);
        m.Fill(25, 44, 31, 45, Tile.Path);
        E.Add(new SignPost(C(33, 40), "SOUTH: THE LOWER CAMP\nDagny's mine. Hard hats MUST be worn. - Flint"));

        // ---- the headframe over the shaft
        m.Fill(24, 41, 26, 43, Tile.Solid);
        m[Shaft.X, Shaft.Y] = Tile.Path;
        m[Shaft.X, Shaft.Y + 1] = Tile.Path;
        m.AddProp(Models.Headframe, Matrix.CreateTranslation(25.5f, 0, 42.5f));
        m.Warps.Add(new Warp { Area = new Rectangle(Shaft.X, Shaft.Y, 1, 1), TargetMap = "mine", TargetPos = InsidePos, TargetFacing = MathHelper.Pi });
        E.Add(Flint(new Vector2(27.4f, 43.6f)));
        // a cart left out on a stub of track, and the spoil heap
        foreach (int x in new[] { 21, 22, 23 }) m.Rails.Add(new Point(x, 44));
        m.Fill(21, 44, 22, 44, Tile.Solid);
        m.AddProp(Models.MineCart, Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(21.6f, 0.05f, 44.5f));

        // ---- the lower camp: Cobble's cook fire, barrels
        E.Add(Cobble(new Vector2(35.6f, 44.5f)));
        E.Add(new Fire(C(37, 45), true));
        foreach (var (bx, by) in new[] { (34, 42), (35, 42), (39, 43) })
        {
            m[bx, by] = Tile.Solid;
            m.AddProp(Models.Barrel, Matrix.CreateTranslation(bx + 0.5f, 0, by + 0.5f));
        }
        E.Add(new Breakable(C(40, 44), true));
        E.Add(new Breakable(C(33, 47), true));

        // ---- the hot pool, rimmed with rocks, an islet in its middle; open to the east
        m.Fill(HotPool.X - 1, HotPool.Y - 1, HotPool.Right, HotPool.Bottom, Tile.Boulder);
        m.Fill(HotPool.X, HotPool.Y, HotPool.Right - 1, HotPool.Bottom - 1, Tile.Water);
        m[Islet.X, Islet.Y] = Tile.Ash;
        m[HotPool.Right, Islet.Y] = Tile.Ash;
        E.Add(new Steam(new Vector2(9.0f, 46.0f), 0.05f, 1.6f, 6, new Color(236, 226, 222)));
        E.Add(new Steam(new Vector2(12.0f, 49.0f), 0.05f, 1.6f, 6, new Color(236, 226, 222)));
        E.Add(new SignPost(C(15, 46), "THE HOT POOL\nToo deep to stand, too hot to boil an egg. Lovely for the feet."));

        // ---- the ash nook: a ring of rocks, its one gap choked with settled ash
        for (int x = Nook.X; x < Nook.Right; x++) { m[x, Nook.Y] = Tile.Boulder; m[x, Nook.Bottom - 1] = Tile.Boulder; }
        for (int y = Nook.Y; y < Nook.Bottom; y++) { m[Nook.X, y] = Tile.Boulder; m[Nook.Right - 1, y] = Tile.Boulder; }
        m.Fill(Nook.X + 1, Nook.Y + 1, Nook.Right - 2, Nook.Bottom - 2, Tile.Ash);
        m[NookGap.X, NookGap.Y] = Tile.Ash;
        E.Add(new LeafPile(C(NookGap.X, NookGap.Y), null, AshId) { Ash = true, Size = 1.3f });

        // ---- rock crawlers
        E.Add(new RockCrawler(C(20, 49)));
        E.Add(new RockCrawler(C(28, 51)));

        // ---- a sparse scatter of charred trees and rocks over the rest
        for (int y = OldH; y < m.H - 2; y++)
            for (int x = 2; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Ash) continue;
                if (x >= 6 && x <= 16 && y >= 43 && y <= 51) continue;            // the hot pool
                if (x >= 34 && x <= 42 && y >= 41 && y <= 54) continue;           // the camp and the nook
                if (x >= 20 && x <= 28 && y >= 40 && y <= 46) continue;           // the headframe
                bool near = false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (m[x + dx, y + dy] is Tile.Path or Tile.Water) near = true;
                if (near || E.Any(e => e is Enemy && MathF.Abs(e.Pos.X - 0.5f - x) <= 1.1f && MathF.Abs(e.Pos.Y - 0.5f - y) <= 1.1f)) continue;
                bool edge = y >= m.H - 4 || x <= 3 || x >= m.W - 4;
                float h = Hash(x, y, 61);
                if (h < (edge ? 0.3f : 0.06f)) m[x, y] = Tile.Tree;
                else if (h < (edge ? 0.36f : 0.1f)) m[x, y] = Tile.Boulder;
            }
        RailProps(m);
    }

    /// <summary>Cinder Peak as it is in this save: Rubble back at camp once he's free.</summary>
    public static void OnLoad(GameWorld w)
    {
        if (w.Save.Has(RubbleFree)) w.Add(Rubble(RubbleCampPos, 0));
    }

    // ================================================================== rails

    /// <summary>Lays track through the given corners, each leg straight.</summary>
    public static void Rail(Map m, params Point[] corners)
    {
        for (int i = 0; i + 1 < corners.Length; i++)
        {
            var a = corners[i];
            var b = corners[i + 1];
            int dx = Math.Sign(b.X - a.X), dy = Math.Sign(b.Y - a.Y);
            for (var p = a; ; p = new Point(p.X + dx, p.Y + dy))
            {
                m.Rails.Add(p);
                if (p == b) break;
            }
        }
    }

    /// <summary>
    /// The track's props: half a tile of rail towards each neighbour, a curve where the line turns a corner, a buffer at
    /// each end, a trestle over a drop. At points (a junction and the tile its trunk comes from), the line runs straight
    /// on from the trunk, and curves from it into any branch at right angles.
    /// </summary>
    public static void RailProps(Map m, IEnumerable<(Point junction, Point trunk)> points = null)
    {
        var trunks = (points ?? Enumerable.Empty<(Point, Point)>()).ToDictionary(t => t.Item1, t => t.Item2);
        foreach (var p in m.Rails)
        {
            var at = Matrix.CreateTranslation(p.X + 0.5f, 0, p.Y + 0.5f);
            var n = MineCart.Neighbours(m, p).ToList();
            Point Dir(Point q) => new(q.X - p.X, q.Y - p.Y);
            bool Opposite(Point a, Point b) => Dir(a).X == -Dir(b).X && Dir(a).Y == -Dir(b).Y;
            void Half(Point q) => m.AddProp(Models.RailHalf, Matrix.CreateRotationY(MathF.Atan2(q.X - p.X, q.Y - p.Y)) * at);
            if (n.Count == 2 && !Opposite(n[0], n[1]))
                m.AddProp(Models.RailCorner, CornerTurn(Dir(n[0]), Dir(n[1])) * at);
            else if (n.Count >= 3 && trunks.TryGetValue(p, out var trunk) && n.Contains(trunk))
            {
                foreach (var q in n.Where(q => q != trunk))
                {
                    if (Opposite(q, trunk)) { Half(q); Half(trunk); }
                    else m.AddProp(Models.RailCorner, CornerTurn(Dir(trunk), Dir(q)) * at);
                }
            }
            else
                foreach (var q in n) Half(q);
            if (n.Count == 1)
            {
                float away = MathF.Atan2(p.X - n[0].X, p.Y - n[0].Y);
                m.AddProp(Models.RailHalf, Matrix.CreateRotationY(away) * at);
                m.AddProp(Models.RailBuffer, Matrix.CreateRotationY(away) * at);
            }
            if (Map.IsHole(m[p.X, p.Y])) m.AddProp(Models.Trestle, at);
        }
    }

    /// <summary>The quarter turn that lays the corner piece (built from +Z to +X) between two of a tile's neighbours.</summary>
    private static Matrix CornerTurn(Point a, Point b)
    {
        for (int k = 0; k < 4; k++)
        {
            float r = k * MathHelper.PiOver2;
            // a turn of r about Y takes +Z to (sin r, cos r) and +X to (cos r, -sin r)
            var z = new Point((int)MathF.Round(MathF.Sin(r)), (int)MathF.Round(MathF.Cos(r)));
            var x = new Point((int)MathF.Round(MathF.Cos(r)), (int)MathF.Round(-MathF.Sin(r)));
            if ((z == a && x == b) || (z == b && x == a)) return Matrix.CreateRotationY(r);
        }
        return Matrix.Identity;
    }

    // ================================================================== the mine

    /// <summary>
    /// Dagny's mine: three rooms in a row, west to east. The first is split by a drop with a cart to cross it;
    /// in the second a line runs out over a deep shaft to two ledges, and a points lever on the first ledge
    /// sends the cart to the other (where the way on is); in the third a line crosses a lake of lava to an
    /// island, where Rubble is shut in behind a cave-in.
    /// </summary>
    public static MapDef Build()
    {
        var m = new Map("mine", 48, 12, Tile.Void)
        {
            IsDungeon = true,
            CaveTheme = true,
            Sky = new Color(30, 22, 18),
            Ambient = new Color(255, 236, 218),
            Music = "burrow",
            DisplayName = "Dagny's Mine",
        };
        var d = new RoomBuilder(m, new[] { (0, 0), (1, 0), (2, 0) });
        d.Fill(0, 0, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(7, 11, 2, 1), TargetMap = "cinder", TargetPos = ExitPos, TargetFacing = 0 });
        d.OpenEW(0, 0);
        d.OpenEW(1, 0);
        Point P(int cx, int lx, int ly) => new(cx * Map.RoomW + lx, ly);

        // ---------------- (0,0) the drop: a cart across it
        d.Fill(0, 0, 10, 1, 12, 10, Tile.Pit);
        Rail(m, P(0, 7, 3), P(0, 13, 3));
        d.Add(new MineCart(P(0, 7, 3)));
        d.Add(new RockCrawler(d.LT(0, 0, 4, 7)));
        d.Add(new Breakable(d.LT(0, 0, 1, 1), true));
        d.Add(new Breakable(d.LT(0, 0, 14, 10), true));
        d.Add(new SignPost(d.LT(0, 0, 5, 9), "Climb in a cart to ride it to the end of the line.\nKeep your paws inside. - Flint"));

        // ---------------- (1,0) the shaft: two ledges, a points lever
        d.Fill(1, 0, 3, 1, 14, 10, Tile.Pit);
        d.Fill(1, 0, 12, 1, 14, 2, Tile.Floor);    // the lever's ledge
        d.Fill(1, 0, 12, 5, 14, 8, Tile.Floor);    // the far ledge, by the way on
        var j = P(1, 7, 6);
        Rail(m, P(1, 2, 6), j);
        Rail(m, j, P(1, 7, 2), P(1, 12, 2));
        Rail(m, j, P(1, 12, 6));
        d.Add(new MineCart(P(1, 2, 6)));
        d.Add(new PointsLever(d.LT(1, 0, 14, 2), j, P(1, 6, 6), P(1, 7, 5), P(1, 8, 6)));
        d.Add(new Chest("mn_points", d.LT(1, 0, 13, 1), ItemKind.GemHoard));
        d.Add(new Bat(d.LT(1, 0, 9, 8)) { Fire = true });
        d.Add(new SignPost(d.LT(1, 0, 1, 9), "Points ahead. Whack the lever to change them.\nThe arrow shows the way. - Flint"));

        // ---------------- (2,0) the lava lake: Rubble's cave-in on the island
        d.Fill(2, 0, 4, 1, 14, 10, Tile.Lava);
        d.Fill(2, 0, 9, 2, 14, 5, Tile.Floor);
        d.Fill(2, 0, 11, 1, 13, 1, Tile.Floor);    // Rubble's alcove
        d.T(2, 0, 10, 1, Tile.Wall);
        d.T(2, 0, 14, 1, Tile.Wall);
        d.T(2, 0, 11, 2, Tile.Wall);
        d.T(2, 0, 13, 2, Tile.Wall);
        d.Add(new CrackedWall(CaveInId, C(CaveIn.X, CaveIn.Y), false, true));
        Rail(m, P(2, 3, 6), P(2, 8, 6), P(2, 8, 4), P(2, 10, 4));
        d.Add(new MineCart(P(2, 3, 6)));
        d.Add(new RockCrawler(d.LT(2, 0, 13, 4)));
        d.Add(new Breakable(d.LT(2, 0, 1, 1), true));
        d.Add(new Breakable(d.LT(2, 0, 2, 10), true));

        // pit props along the walls
        foreach (var (cx, lx) in new[] { (0, 3), (0, 12), (1, 5), (1, 10), (2, 2), (2, 7) })
            m.AddProp(Models.MineTimber, Matrix.CreateTranslation(cx * Map.RoomW + lx + 0.5f, 0, 0.75f));
        RailProps(m, d.Def.Entities.OfType<PointsLever>().Select(l => (l.Junction, l.Trunk)));

        d.Def.OnLoad = w =>
        {
            w.Add(new LavaGlow());
            if (!w.Save.Has(RubbleFree)) w.Add(Rubble(new Vector2(CaveIn.X + 0.5f, 1.4f), 0));
        };
        return d.Def;
    }

    // ================================================================== Dagny's crew

    public static Npc Flint(Vector2 pos) => new("Flint", Models.Flint, pos, -MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "Grey rock, grey ore, grey sky. Can't tell what's worth digging any more. I've stopped the shift." };
        if (s.Has(RubbleFree))
            return new[] { "The lad's back, and with all his whiskers. Mind the carts on your way down, fox, they don't stop for anyone." };
        if (s.Has(RubbleStart))
            return s.HasBombs
                ? new[] { "Rubble's at the very bottom, behind the fall. Carts'll take you most of the way. Blast that rock, would you?" }
                : new[] { "Rubble's behind the fall, at the very bottom. We'd need blasting powder to shift it, and Dagny keeps hers up at the keep. Or did." };
        return new[] { "Flint, foreman. This is Dagny's mine. Hard hats, fox. Hard hats." };
    });

    public static Npc Cobble(Vector2 pos) => new("Cobble", Models.Cobble, pos, MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "The stew's gone grey. Tastes the same, mind. Tastes of nothing much, as usual." };
        if (s.Has(RubbleFree))
            return new[] { "Rubble ate three bowls and fell asleep in the fourth. Bless him." };
        if (s.Has(RubbleStart))
            return new[] { "I've kept a bowl hot for Rubble. If he's not back by supper, I'm going down there with my ladle." };
        return new[]
        {
            "Rock stew! No rocks in it. That's just what we call it.",
            "Mind the crawlers on your way about. They curl up and come at you like a boulder. Catch one on a shield and over it goes, soft side up.",
        };
    });

    public static Npc Rubble(Vector2 pos, float facing) => new("Rubble", Models.Rubble, pos, facing, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "Everything's gone grey! Even Aunt Dagny's hat. She says it's still red underneath." };
        return new[]
        {
            "Aunt Dagny says I'm not to go down the mine on my own till I'm older. Fair enough, really.",
            "The carts are the best bit, though. Whoosh!",
        };
    });
}
