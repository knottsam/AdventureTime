using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Hoarfrost Lodge, in the ground Frostpeak Pass grew into east of its old edge: the snow hares' log house
/// and hot springs, the snow wolves in the woods where Flurry the leveret is lost, and the cable car up to the
/// Upper Slopes (its wind wheel froze; the Gale Fan frees it). The Upper Slopes are a map of their own: the
/// Floe Tarn (the Jump Feather, or the Flippers) and a gully on the ridge choked by a snow cornice (the fan).
/// </summary>
public static class Lodge
{
    /// <summary>Frostpeak's size before it grew: everything in it kept its place.</summary>
    public const int OldW = 44;
    public const int FrostW = 68, FrostH = 40;

    /// <summary>The station's platform tile, the car's tile behind it (the warp), and where Pip comes back out.</summary>
    public static readonly Point StationMouth = new(60, 14);
    public static readonly Point CarTile = new(60, 13);
    public static readonly Vector2 StationExitPos = new(60.5f, 16.2f);
    public const string CableWheelId = "fp_cable";
    public static readonly Vector2 CableWheelPos = new(57.5f, 16.5f);

    public static readonly Vector2 LodgeDoor = new(52.5f, 23.6f);
    public static readonly Vector2 FlurryLostPos = new(63.5f, 34.5f);
    public static readonly Vector2 FlurryHomePos = new(51.2f, 23.7f);

    public const string LeveretStart = "q:leveret:start", LeveretHome = "q:leveret:home", LeveretDone = "q:leveret:done";

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

    private static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ salt * 83492791);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    private static Tile Woods(int x, int y, int salt) => Hash(x, y, salt) < 0.6f ? Tile.Pine : Tile.Tree;

    private static bool NearPath(Map m, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] is Tile.Path or Tile.Water or Tile.Ice) return true;
        return false;
    }

    /// <summary>Lays out the lodge, the springs, the station and the eastern woods. Called after Frostpeak's own scatter.</summary>
    public static void Grow(Map m, List<Entity> E)
    {
        // the lodge's own music, everywhere past the belt of woods on the old east edge
        m.MusicAreas.Add((new Rectangle(OldW + 1, 0, m.W - OldW - 1, m.H), "lodge"));

        // ---- the north of the new ground is thick woods; the cable runs up over them
        for (int y = 1; y <= 10; y++)
            for (int x = OldW; x < m.W - 2; x++)
                m[x, y] = Woods(x, y, 40);

        // ---- the way in: through the old edge of woods, south of the ridge
        m.Fill(36, 28, 48, 29, Tile.Path);
        E.Add(new SignPost(C(45, 30), "EAST: Hoarfrost Lodge\nHot baths, warm beds, soup. Wolves NOT welcome."));
        // the yard path past the lodge, and on north to the cable car
        m.Fill(47, 24, 48, 29, Tile.Path);
        m.Fill(47, 24, 61, 25, Tile.Path);
        m.Fill(60, 15, 60, 25, Tile.Path);
        // a trail off south-east into the woods
        m.Fill(57, 26, 57, 33, Tile.Path);
        m.Fill(57, 33, 60, 33, Tile.Path);

        // ---- the lodge, smoke curling from its chimney
        m.Fill(51, 20, 53, 22, Tile.Solid);
        m.AddProp(Models.Lodge, Matrix.CreateTranslation(52.5f, 0, 21.5f));
        E.Add(new Steam(new Vector2(53.3f, 21.0f), 2.95f, 0.15f, 5, new Color(220, 220, 226)));
        E.Add(Juniper(new Vector2(53.6f, 23.5f)));
        foreach (var (bx, by) in new[] { (49, 22), (50, 22), (55, 22) })
            E.Add(new Breakable(C(bx, by), true));

        // ---- the hot springs below the yard, rimmed with stones, Old Fennel soaking in the nearer pool
        m.Fill(50, 27, 55, 30, Tile.Water);
        for (int x = 49; x <= 56; x++) m[x, 31] = Tile.Solid;
        for (int y = 27; y <= 30; y++) { m[49, y] = Tile.Solid; m[56, y] = Tile.Solid; }
        for (int x = 49; x <= 56; x++)
            for (int y = 26; y <= 31; y++)
                if (m[x, y] == Tile.Solid)
                    m.AddProp(Models.SpringRock, Matrix.CreateRotationY(Hash(x, y, 41) * 6) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
        E.Add(new Steam(new Vector2(51.5f, 28.8f), 0.05f, 2.4f, 7, new Color(240, 244, 250)));
        E.Add(new Steam(new Vector2(54.2f, 29.2f), 0.05f, 2.4f, 7, new Color(240, 244, 250)));
        E.Add(Fennel(new Vector2(52.5f, 27.35f)));
        E.Add(new SignPost(C(48, 26), "THE HOT SPRINGS\nWarm as toast, all year round. Please leave the towels."));

        // ---- the cable car station, the wind wheel that works it, and the cable away up the mountain
        m.Fill(59, 12, 61, 14, Tile.Solid);
        m[CarTile.X, CarTile.Y] = Tile.Path;
        m[StationMouth.X, StationMouth.Y] = Tile.Path;
        m.AddProp(Models.CableStation, Matrix.CreateTranslation(60.5f, 0, 13.5f));
        m.Warps.Add(new Warp { Area = new Rectangle(CarTile.X, CarTile.Y, 1, 1), TargetMap = "upperslopes", TargetPos = SlopesArrival, TargetFacing = MathHelper.Pi });
        E.Add(Birch(new Vector2(62.2f, 16.8f)));
        E.Add(new SignPost(C(58, 14), "CABLE CAR TO THE UPPER SLOPES\nCLOSED till the wheel thaws. Sorry! - Birch"));
        foreach (int py in new[] { 9, 4 })
        {
            m[60, py] = Tile.Solid;
            m.AddProp(Models.CablePylon, Matrix.CreateTranslation(60.5f, 0, py + 0.5f));
        }
        foreach (float side in new[] { -0.45f, 0.45f })
        {
            var pts = new[] { new Vector3(60.5f + side, 2.9f, 12.4f), new Vector3(60.5f + side, 3.12f, 9.5f), new Vector3(60.5f + side, 3.12f, 4.5f), new Vector3(60.5f + side, 3.6f, -1f) };
            for (int i = 0; i + 1 < pts.Length; i++)
                m.AddProp(Models.Cube, Models.CableSpan(pts[i], pts[i + 1]), Models.CableGrey, false);
        }

        // ---- the snow wolves' woods, where Flurry wandered off to
        var (wa, wb) = SnowWolf.Pair(C(58, 35), C(61, 31));
        E.Add(wa);
        E.Add(wb);

        // ---- scatter the eastern woods: thick at the edges, thin round the lodge, clear on the paths and round the clearing
        for (int y = 11; y < m.H - 2; y++)
            for (int x = OldW; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Snow || NearPath(m, x, y)) continue;
                if (x >= 48 && x <= 57 && y >= 19 && y <= 32) continue;     // the lodge and springs
                if (x >= 56 && x <= 64 && y >= 11 && y <= 19) continue;     // the station and the wind wheel
                float dx = x + 0.5f - FlurryLostPos.X, dy = y + 0.5f - FlurryLostPos.Y;
                if (dx * dx + dy * dy < 9) continue;                         // the clearing
                if (E.Any(e => e is Enemy && (int)e.Pos.X == x && (int)e.Pos.Y == y)) continue;
                bool edge = x >= m.W - 5 || y >= m.H - 5 || y <= 13;
                float h = Hash(x, y, 42);
                if (h < (edge ? 0.42f : 0.13f)) m[x, y] = Woods(x, y, 43);
                else if (h < (edge ? 0.44f : 0.145f)) m[x, y] = Tile.Boulder;
            }
    }

    /// <summary>The lodge as it is in this save: the wind wheel and the car, and where Flurry is.</summary>
    public static void OnLoad(GameWorld w)
    {
        var s = w.Save;
        var car = new CableCar(C(StationMouth.X, StationMouth.Y), new Vector3(60.5f, 2.2f, 13.4f), new Vector3(60.05f, 3.0f, 10.9f), 0, false);
        w.Add(car);
        w.Add(new Pinwheel(CableWheelId, CableWheelPos, 0) { Stuck = true, OnSpin = ww => car.Start() });
        bool home = s.Has(LeveretHome);
        w.Add(new Leveret(home ? FlurryHomePos : FlurryLostPos, home, FlurryHomePos));
    }

    // ================================================================== the snow hares

    public static Npc Juniper(Vector2 pos) => new("Juniper", Models.Juniper, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has(Vault.HomeFlag))
            return new[] { "Colour in the snow again! The springs are steaming blue and gold. I could cry." };
        if (Vault.ColourGone(s))
            return new[] { "The springs have gone cold and grey, Pip. First time in a hundred years. Father's sulking in the bathhouse." };
        if (s.Has("got:snowheart"))
            return new[] { "The temple's quiet now, thanks to you. Soup's on, if you're hungry. It's always on." };
        return new[] { "Welcome to Hoarfrost Lodge! Mind the wolves on your way home, and come back when you're frozen." };
    });

    public static Npc Fennel(Vector2 pos) => new("Old Fennel", Models.Fennel, pos, 0, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "Cold. Grey and cold. I'm not getting out, mind. I'm a stubborn old hare." };
        if (s.Has(LeveretDone))
            return new[] { "Our Flurry, safe and sound. I owe you a soak, young fox. Any time. Bring your own towel." };
        if (s.Has(LeveretStart) && !s.Has(LeveretHome))
            return new[] { "Flurry's out in the woods with those wolves about, and my knees won't take me. Find her, would you?" };
        if (s.Has(CableCar.Flag))
            return new[] { "The car's running again! I rode it up in my towel. Birch nearly fell off the platform." };
        return new[]
        {
            "Ahhh. Eighty winters on this mountain, and the springs have never once gone cold.",
            "Shiverclaw, the temple, the frost... none of it reaches in here. Hop in, if you like. No? Suit yourself.",
        };
    });

    public static Npc Birch(Vector2 pos) => new("Birch", Models.Birch, pos, -MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (s.Has(CableCar.Flag))
            return s.Has("leaves:fp_cornice")
                ? new[] { "You blew the cornice off the old gully! I used to hide up there as a leveret." }
                : new[]
                {
                    "She's running sweet as a nut. All aboard for the Upper Slopes!",
                    "Up top there's a gully in the ridge, choked with snow. Every spring a gale used to scour it clean. Haven't had a gale like that in years.",
                };
        if (Vault.ColourGone(s))
            return new[] { "Even the cable's gone grey. Not that it'll turn. That wheel's frozen harder than ever." };
        if (s.HasFan)
            return new[] { "What's that, a fan? A FAN! Give the wind wheel a good blast, would you? If anything'll shift the ice, that will." };
        return new[]
        {
            "This is the cable car to the Upper Slopes. Or it was. The wind wheel froze solid the winter the temple woke.",
            "The car's stuck halfway up the line. No wind on this mountain's been strong enough to turn the wheel since. It'd take a proper gale.",
        };
    });

    public static string[] FlurryHomeLines(GameWorld w)
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "My scarf went grey. I liked it blue. Can you make it blue again?" };
        if (s.Has(CableCar.Flag))
            return new[] { "Grandpa rode the cable car in his TOWEL. Everyone saw." };
        return new[] { "I'm not going near the woods ever again. Well. Not till tomorrow." };
    }

    // ================================================================== the Upper Slopes

    public const int SlopesW = 40, SlopesH = 32;
    public static readonly Vector2 SlopesArrival = new(20.5f, 6.6f);
    /// <summary>The Floe Tarn's water, and its island (where a glimmer shell is).</summary>
    public static readonly Rectangle Tarn = new(3, 5, 12, 13);
    public static readonly Rectangle TarnIsland = new(5, 7, 3, 3);
    /// <summary>The floes across the tarn, each two by two, a jump apart: from the east shore to the island.</summary>
    public static readonly Point[] Floes = { new(12, 11), new(9, 11), new(9, 8) };
    /// <summary>The gully in the ridge, choked by the snow cornice; the hollow behind it.</summary>
    public static readonly Point Gully = new(32, 9);
    public static readonly Rectangle Hollow = new(30, 4, 5, 4);

    /// <summary>
    /// The Upper Slopes: where the cable car comes up, high above the pass. The Floe Tarn, broken ice on deep
    /// water, with a glimmer shell on its island (the Jump Feather across the floes, or the Flippers); a
    /// ridge with a hollow behind a snow cornice (another shell, for the Gale Fan); a pair of snow wolves; and
    /// a long open slope east of the station.
    /// </summary>
    public static MapDef Slopes()
    {
        var m = new Map("upperslopes", SlopesW, SlopesH, Tile.Snow)
        {
            Snowy = true,
            Sky = new Color(176, 204, 236),
            Ambient = new Color(240, 244, 255),
            Music = "frostpeak",
            DisplayName = "The Upper Slopes",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
                if (x < 2 || x >= m.W - 2 || y < 2 || y >= m.H - 2)
                    m[x, y] = Woods(x, y, 50);

        // ---- the top station at the head of the slopes (its mouth faces south, down them), the car waiting in it, the cable away over the woods
        m.Fill(19, 3, 21, 5, Tile.Solid);
        m[20, 4] = Tile.Path;
        m[20, 5] = Tile.Path;
        m.AddProp(Models.CableStation, Matrix.CreateTranslation(20.5f, 0, 3.5f));
        m.AddProp(Models.Gondola, Matrix.CreateTranslation(20.5f, 2.2f, 3.4f));
        m.Warps.Add(new Warp { Area = new Rectangle(20, 4, 1, 1), TargetMap = "frostpeak", TargetPos = StationExitPos, TargetFacing = 0 });
        foreach (float side in new[] { -0.45f, 0.45f })
            m.AddProp(Models.Cube, Models.CableSpan(new Vector3(20.5f + side, 2.9f, 2.4f), new Vector3(20.5f + side, 3.4f, -1f)), Models.CableGrey, false);
        m.Fill(20, 6, 20, 17, Tile.Path);
        E.Add(new SignPost(C(22, 7), "THE UPPER SLOPES\nAll of Frostpeak lies below. On a clear day you can see the meadow."));

        // ---- the Floe Tarn, west: deep water, broken ice, an island
        m.Fill(Tarn.Left, Tarn.Top, Tarn.Right - 1, Tarn.Bottom - 1, Tile.Water);
        foreach (var (cx, cy) in new[] { (Tarn.Left, Tarn.Top), (Tarn.Right - 1, Tarn.Top), (Tarn.Left, Tarn.Bottom - 1), (Tarn.Right - 1, Tarn.Bottom - 1) })
            m[cx, cy] = Tile.Snow;
        m.Fill(TarnIsland.Left, TarnIsland.Top, TarnIsland.Right - 1, TarnIsland.Bottom - 1, Tile.Snow);
        foreach (var f in Floes)
            m.Fill(f.X, f.Y, f.X + 1, f.Y + 1, Tile.Ice);
        m.Fill(15, 12, 19, 12, Tile.Path);
        m.Fill(19, 12, 19, 17, Tile.Path);
        E.Add(new SignPost(C(16, 10), "THE FLOE TARN\nThe ice broke up long ago. The floes drift, but never far."));

        // ---- the ridge, east, with its hollow and the gully choked by a cornice of snow
        m.Fill(28, 2, 36, 10, Tile.Cliff);
        m.Fill(Hollow.Left, Hollow.Top, Hollow.Right - 1, Hollow.Bottom - 1, Tile.Snow);
        m[Gully.X, Gully.Y - 1] = Tile.Snow;
        m[Gully.X, Gully.Y] = Tile.Snow;
        m[Gully.X, Gully.Y + 1] = Tile.Snow;
        m.Fill(21, 17, 32, 17, Tile.Path);
        m.Fill(32, 12, 32, 17, Tile.Path);

        // ---- the wolves, and a couple of frost slimes
        var (wa, wb) = SnowWolf.Pair(C(26, 13), C(28, 20));
        E.Add(wa);
        E.Add(wb);
        E.Add(new Slime(C(13, 22), true));
        E.Add(new Slime(C(30, 25), true));

        // ---- pines on the slopes, thin, kept off the paths, the shore, the ridge's foot and the open run east
        for (int y = 2; y < m.H - 2; y++)
            for (int x = 2; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Snow || NearPath(m, x, y)) continue;
                if (x >= 17 && x <= 23 && y <= 9) continue;                   // round the station
                if (x >= 27 && x <= 37 && y >= 10 && y <= 13) continue;       // the ridge's foot
                if (x >= 29 && x <= 35 && y <= 9) continue;                   // the hollow
                if (x >= 2 && x <= 15 && y >= 3 && y <= 18) continue;         // the tarn's shore
                if (E.Any(e => e is Enemy && (int)e.Pos.X == x && (int)e.Pos.Y == y)) continue;
                float h = Hash(x, y, 51);
                bool run = x >= 24;
                if (h < (run ? 0.04f : 0.14f)) m[x, y] = Woods(x, y, 52);
                else if (h < (run ? 0.045f : 0.155f)) m[x, y] = Tile.Boulder;
            }

        Frostpeak.SnowProps(m);

        def.OnLoad = w =>
        {
            w.Add(new Snowfall());
            w.Add(new LeafPile(C(Gully.X, Gully.Y + 1), null, "fp_cornice") { Snow = true, Size = 2.3f });
        };
        return def;
    }
}
