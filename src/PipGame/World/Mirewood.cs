using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Mirewood, Mossbrook Vale's drowned forest down the brook from Reedholm: a map of its own, reached by Ottilie's
/// ferry from the new ferry stop at Reedholm (Phase 2). Mossy islands and old boardwalks over deep water, willows and
/// drowned stumps standing in it, and marsh lights that drift over the water and tug the unwary off the planks into it.
///
/// The errand: Fen the kingfisher, who fishes from the ferry stop, lost the old ferry route's three lanterns to the marsh
/// lights. Relight them: one on the north-west island, over a gap only the hookshot crosses; one in a hollow on the
/// north-east island, its way blocked by a cracked boulder (bombs); and one on an islet out in the open water (the Flippers). A lit
/// lantern keeps the lights away. The reward is the Heart Piece that used to sit on the reeds in Mossbrook's marsh
/// ("hp_marsh"), so the count stays at 21 and an old save that took it there gets gems instead.
///
///   the landing (south-west), where the ferry ties up; a boardwalk east to the middle island, a spur off it with an
///   islet a hop away (a glimmer shell, the Jump Feather); a boardwalk north to the north island; west of it, over four
///   tiles of water, the hook island; east, a boardwalk to the root island and its hollow; south-east, the lantern islet
/// </summary>
public static class Mirewood
{
    public const int W = 44, H = 30;
    public static readonly Vector2 ArrivalPos = new(6.0f, 25.5f);
    /// <summary>The ferry at the landing (along Z, in the inlet), and Reedholm's at the end of its jetty (along X).</summary>
    public static readonly Vector2 LandingFerryPos = new(4.0f, 25.5f), ReedholmFerryPos = new(19.0f, 14.75f);
    /// <summary>Where the ferry puts Pip down at Reedholm: on the jetty.</summary>
    public static readonly Vector2 JettyPos = new(19.0f, 16.6f);

    public static readonly Rectangle Landing = new(3, 21, 9, 6), Middle = new(16, 20, 6, 6), North = new(15, 8, 10, 6),
        HookIsland = new(4, 4, 7, 9), RootIsland = new(29, 4, 10, 10), LanternIslet = new(34, 20, 2, 2);
    /// <summary>The hollow in the root island, ringed with mossy rocks, its way in blocked by a cracked boulder (bombs).</summary>
    public static readonly Rectangle Hollow = new(33, 4, 5, 5);
    public static readonly Point HollowGap = new(35, 8), ShellIslet = new(26, 22);
    public const string RootsId = "mw_roots";

    public static readonly string[] LanternIds = { "mw_lamp_hook", "mw_lamp_roots", "mw_lamp_isle" };
    public const string LanternStart = "q:lanterns:start", LanternDone = "q:lanterns:done";
    public static string LitFlag(string id) => "lantern:" + id;
    public static int Lit(SaveData s) => LanternIds.Count(id => s.Has(LitFlag(id)));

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

    private static void Fill(Map m, Rectangle r, Tile t) => m.Fill(r.X, r.Y, r.Right - 1, r.Bottom - 1, t);

    public static MapDef Build()
    {
        var m = new Map("mirewood", W, H, Tile.Water)
        {
            Sky = new Color(150, 196, 200),
            Ambient = new Color(226, 246, 226),
            Music = "mossbrook",
            DisplayName = "The Mirewood",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // a rim of old trees all round
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
                if (x < 2 || x >= m.W - 2 || y < 2 || y >= m.H - 2)
                    m[x, y] = Hash(x, y, 31) < 0.6f ? Tile.Tree : Tile.Pine;

        // ---- the landing, where the ferry ties up in a little inlet
        Fill(m, Landing, Tile.Grass);
        m.Fill(3, 24, 4, 27, Tile.Water);
        E.Add(new Ferry(LandingFerryPos, 0, false));
        E.Add(new SignPost(C(9, 22), "THE MIREWOOD\nKeep to the boardwalks. Whatever the lights say."));
        E.Add(new Breakable(C(10, 25), false));
        E.Add(new Breakable(C(11, 21), true));

        // ---- east to the middle island, and a spur off it to the shell's islet, a hop away
        m.Fill(12, 23, 15, 24, Tile.Boardwalk);
        Fill(m, Middle, Tile.Grass);
        m.Fill(22, 22, 24, 22, Tile.Boardwalk);
        m[ShellIslet.X, ShellIslet.Y] = Tile.Grass;

        // ---- north to the north island
        m.Fill(18, 14, 19, 19, Tile.Boardwalk);
        Fill(m, North, Tile.Grass);
        E.Add(new SignPost(C(21, 9), "Carved in a post, half rotted:\n\"FERRY LANTERNS: WEST ISLE, ROOT ISLE, AND THE ISLET IN THE DEEP. KEEP THEM LIT.\""));

        // ---- the hook island, west over four tiles of water: a post on each side
        Fill(m, HookIsland, Tile.Grass);
        E.Add(new HookPost(C(9, 11)));    // on the island: hook it from the north island
        E.Add(new HookPost(C(16, 11)));   // on the north island: hook it back
        E.Add(new FerryLantern(LanternIds[0], C(7, 6)));
        E.Add(new Chest("mw_hoard", C(5, 10), ItemKind.GemHoard));
        foreach (var (tx, ty) in new[] { (4, 4), (10, 4), (4, 7) }) m[tx, ty] = Tile.Tree;

        // ---- the root island, east along a boardwalk, and the hollow in it, ringed with mossy rocks, its way in choked with a cracked one
        m.Fill(25, 10, 28, 11, Tile.Boardwalk);
        Fill(m, RootIsland, Tile.Grass);
        for (int x = Hollow.X; x < Hollow.Right; x++) { m[x, Hollow.Y] = Tile.Boulder; m[x, Hollow.Bottom - 1] = Tile.Boulder; }
        for (int y = Hollow.Y; y < Hollow.Bottom; y++) { m[Hollow.X, y] = Tile.Boulder; m[Hollow.Right - 1, y] = Tile.Boulder; }
        m[HollowGap.X, HollowGap.Y] = Tile.Grass;
        E.Add(new CrackedWall(RootsId, C(HollowGap.X, HollowGap.Y), false, true));
        E.Add(new FerryLantern(LanternIds[1], C(35, 5)));

        // ---- the lantern islet, out in the open water: only a swimmer gets there
        Fill(m, LanternIslet, Tile.Grass);
        E.Add(new FerryLantern(LanternIds[2], C(35, 20)));

        // ---- marsh lights over the water by the boardwalks, and a couple of slimes on the islands
        E.Add(new MarshLight(C(14, 21)));
        E.Add(new MarshLight(C(21, 16)));
        E.Add(new MarshLight(C(27, 13)));
        E.Add(new MarshLight(C(31, 19)));
        E.Add(new Slime(C(20, 11)));
        E.Add(new Slime(C(31, 11)));

        // ---- willows standing in the water and drowned stumps, clear of the islands, the boardwalks and the way
        // across to anything (two tiles from any dry ground: so they never block a hop, a hookshot or a swim ashore)
        bool NearDry(int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = x + dx, ty = y + dy;
                    if (tx < 2 || ty < 2 || tx >= m.W - 2 || ty >= m.H - 2) continue;
                    if (m[tx, ty] != Tile.Water) return true;
                }
            return false;
        }
        var stumps = new List<Point>();
        for (int y = 3; y < m.H - 3; y++)
            for (int x = 3; x < m.W - 3; x++)
            {
                if (m[x, y] != Tile.Water || NearDry(x, y, 2)) continue;
                if (E.Any(e => MathF.Abs(e.Pos.X - 0.5f - x) <= 1.6f && MathF.Abs(e.Pos.Y - 0.5f - y) <= 1.6f)) continue;
                float h = Hash(x, y, 32);
                if (h < 0.07f) m[x, y] = Tile.Tree;
                else if (h < 0.12f) stumps.Add(new Point(x, y));
            }
        foreach (var p in stumps) m[p.X, p.Y] = Tile.Solid;

        // ---- a few trees on the bigger islands, clear of the ways across them
        for (int y = 2; y < m.H - 2; y++)
            for (int x = 2; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Grass) continue;
                bool open = false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (m[x + dx, y + dy] is Tile.Water or Tile.Boardwalk) open = true;
                if (open || Hollow.Contains(x, y)) continue;
                if (E.Any(e => MathF.Abs(e.Pos.X - 0.5f - x) <= 1.6f && MathF.Abs(e.Pos.Y - 0.5f - y) <= 1.6f)) continue;
                if (Shells.All.Any(sp => sp.Map == m.Name && Math.Abs(sp.X - x) <= 1 && Math.Abs(sp.Y - y) <= 1)) continue;
                if (Hash(x, y, 33) < 0.12f) m[x, y] = Tile.Tree;
            }

        // ---- props: willows and old trees, stumps, reeds along the shores
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
            {
                var t = m[x, y];
                float s = 0.85f + Hash(x, y, 7) * 0.35f;
                float rot = Hash(x, y, 8) * MathHelper.TwoPi;
                var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f);
                if (t == Tile.Tree) m.AddProp(Hash(x, y, 9) < 0.7f ? Models.Willow : Models.Tree, at, new Color(170, 210, 160));
                else if (t == Tile.Pine) m.AddProp(Models.PineTree, at, new Color(170, 200, 170));
                else if (t == Tile.Boulder) m.AddProp(Models.Boulder, at, new Color(190, 210, 180));
                else if (t == Tile.Solid && stumps.Contains(new Point(x, y))) m.AddProp(Models.DrownedStump, at);
                else if (t == Tile.Grass)
                {
                    bool shore = false;
                    for (int d = 0; d < 4; d++)
                    {
                        var (dx, dy) = Map.Dir4(d);
                        if (m[x + dx, y + dy] == Tile.Water) shore = true;
                    }
                    if (shore && Hash(x, y, 11) < 0.45f)
                        m.AddProp(Models.Reeds, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.3f + Hash(x, y, 12) * 0.4f, 0, y + 0.3f + Hash(x, y, 13) * 0.4f), null, false);
                }
            }
        return def;
    }

    // ================================================================== Fen, at Reedholm's ferry stop

    public static Npc Fen(Vector2 pos) => new("Fen", Models.Fen, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has(Vault.HomeFlag))
            return new[] { "Green willows, brown water, a blue kingfisher. Everything the right colour again. I caught a perch this morning just to look at it." };
        if (Vault.ColourGone(s))
            return new[] { "Even the fish have gone grey. You can't tell a perch from a pike. Not that they're biting." };
        if (s.Has(LanternDone))
            return new[] { "The ferry lanterns are burning every night now. The lights keep their distance, and I keep my catch.", "Ottilie says it's the best the ferry's run in years." };
        if (s.Has(LanternStart))
        {
            int n = Lit(s);
            return new[]
            {
                n == 0 ? "Three lanterns: the west isle, over a gap no plank crosses; the root isle's hollow, walled in by a cracked boulder; and the islet out in the deep."
                    : $"{n} of the three lanterns lit! I saw the glow from here.",
                "Mind the marsh lights. They'll tug you towards the deep. Lean into it with your shield, or snuff them with a gust or an arrow and give them a good whack.",
            };
        }
        return new[] { "Mind the jetty, it's slippy." };
    });
}
