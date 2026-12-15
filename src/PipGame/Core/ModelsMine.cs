using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Dagny's mine, the lower camp and its crew (Cinder Peak's newer ground)
    public static RigModel CrawlerRig;
    public static Mesh MineCart, RailHalf, RailCorner, RailBuffer, Trestle, LeverBase, LeverArm, PointsArrow, Headframe, AshCloud, Flint, Cobble, Rubble, MineTimber;

    public static readonly Color Obsidian = new(58, 50, 66);
    public static readonly Color Ember = new(255, 140, 60);
    public static readonly Color CrawlerBelly = new(214, 150, 112);
    public static readonly Color Rust = new(150, 86, 60);

    private static void BuildMine()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a rock crawler (faces +Z): a soft tan belly under three plates of obsidian, seams glowing like
        // embers; a small head with orange eyes; four stubby legs. Curled, it's a ball (its own part).
        var c = new RigModel();
        c.Add("body", Part(s =>
        {
            s.SetColor(CrawlerBelly).Sphere(V(0, 0.28f, 0), V(0.32f, 0.17f, 0.5f), 9, 5);
            for (int i = -2; i <= 2; i++) // ridges across the belly
                s.SetColor(new Color(190, 128, 96)).Box(V(0, 0.13f, i * 0.16f), V(0.36f, 0.03f, 0.05f));
        }), V(0, 0.3f, 0));
        foreach (var (name, z, rx, ry, rz) in new[] { ("shellR", -0.3f, 0.4f, 0.3f, 0.26f), ("shellM", 0.02f, 0.44f, 0.33f, 0.25f), ("shellF", 0.3f, 0.4f, 0.29f, 0.23f) })
            c.Add(name, Part(s =>
            {
                s.SetColor(Obsidian).Sphere(V(0, 0.36f, z), V(rx, ry, rz), 10, 6);
                s.SetColor(Ember).Box(V(0, 0.36f + ry * 0.55f, z - rz * 0.85f), V(rx * 1.2f, 0.04f, 0.05f)); // the glowing seam behind it
                for (int k = -1; k <= 1; k++)
                    s.SetColor(new Color(96, 86, 104)).Pyramid(V(k * 0.16f, 0.36f + ry * 0.88f, z), new Vector2(0.09f, 0.1f), V(k * 0.18f, 0.36f + ry + 0.1f, z - 0.03f));
            }), V(0, 0.3f, z), "body");
        c.Add("head", Part(s =>
        {
            s.SetColor(CrawlerBelly).Sphere(V(0, 0.27f, 0.58f), V(0.17f, 0.14f, 0.15f), 8, 5);
            s.SetColor(Obsidian).Sphere(V(0, 0.34f, 0.55f), V(0.18f, 0.08f, 0.14f), 8, 4); // a little helmet
            s.SetColor(Ember).Sphere(V(-0.08f, 0.29f, 0.7f), 0.035f, 5, 3);
            s.SetColor(Ember).Sphere(V(0.08f, 0.29f, 0.7f), 0.035f, 5, 3);
            s.SetColor(new Color(90, 70, 70)).Pyramid(V(-0.05f, 0.2f, 0.7f), new Vector2(0.03f, 0.03f), V(-0.03f, 0.16f, 0.8f));
            s.SetColor(new Color(90, 70, 70)).Pyramid(V(0.05f, 0.2f, 0.7f), new Vector2(0.03f, 0.03f), V(0.03f, 0.16f, 0.8f));
        }), V(0, 0.3f, 0.45f), "body");
        foreach (var (name, x, z) in new[] { ("fl", -0.28f, 0.25f), ("fr", 0.28f, 0.25f), ("hl", -0.28f, -0.25f), ("hr", 0.28f, -0.25f) })
            c.Add(name, Part(s =>
            {
                s.SetColor(new Color(80, 66, 70)).Box(V(x, 0.11f, z), V(0.09f, 0.22f, 0.1f));
                s.SetColor(new Color(60, 50, 54)).Box(V(x, 0.02f, z + 0.03f), V(0.12f, 0.04f, 0.14f));
            }), V(x, 0.22f, z), "body");
        c.Add("ball", Part(s =>
        {
            s.SetColor(Obsidian).Sphere(V(0, 0, 0), 0.42f, 10, 7);
            s.SetColor(Ember).Cylinder(V(0, -0.02f, 0), 0.425f, 0.425f, 0.04f, 12);              // a glowing seam round it...
            s.SetColor(Ember).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, -0.02f, 0), 0.425f, 0.425f, 0.04f, 12).Pop(); // ...and over it, so the roll shows
            for (int k = 0; k < 6; k++)
            {
                float a = k * MathHelper.TwoPi / 6;
                var p = V(MathF.Cos(a) * 0.3f, MathF.Sin(a) * 0.3f, 0.28f);
                s.SetColor(new Color(96, 86, 104)).Pyramid(p, new Vector2(0.08f, 0.08f), p * 1.35f);
            }
        }), V(0, 0.42f, 0));
        CrawlerRig = c;

        // ---- the mine cart (faces +Z): an iron tub on four wheels
        var b = new MeshBuilder();
        b.SetColor(Rust).Box(V(0, 0.32f, 0), V(0.86f, 0.08f, 1.0f));
        b.SetColor(Rust).Box(V(-0.43f, 0.55f, 0), V(0.07f, 0.46f, 1.0f));
        b.SetColor(Rust).Box(V(0.43f, 0.55f, 0), V(0.07f, 0.46f, 1.0f));
        b.SetColor(new Color(130, 74, 52)).Box(V(0, 0.55f, 0.5f), V(0.86f, 0.46f, 0.07f));
        b.SetColor(new Color(130, 74, 52)).Box(V(0, 0.55f, -0.5f), V(0.86f, 0.46f, 0.07f));
        // the iron rim round the open top
        b.SetColor(Pal.Steel).Box(V(-0.46f, 0.8f, 0), V(0.08f, 0.05f, 1.08f)).Box(V(0.46f, 0.8f, 0), V(0.08f, 0.05f, 1.08f));
        b.SetColor(Pal.Steel).Box(V(0, 0.8f, -0.52f), V(0.96f, 0.05f, 0.08f)).Box(V(0, 0.8f, 0.52f), V(0.96f, 0.05f, 0.08f));
        b.SetColor(new Color(52, 40, 38)).Box(V(0, 0.37f, 0), V(0.78f, 0.02f, 0.92f));   // the dark floor of the tub
        foreach (float x in new[] { -0.4f, 0.4f })
            foreach (float z in new[] { -0.32f, 0.32f })
                b.SetColor(new Color(60, 56, 60)).Push(Rz(MathHelper.PiOver2) * T(x, 0.16f, z)).Cylinder(V(0, -0.05f, 0), 0.14f, 0.14f, 0.1f, 8).Pop();
        MineCart = b.Build();

        // ---- rails: half a tile of track from the middle of a tile towards +Z, a buffer at a line's end,
        // and a timber trestle under track that runs over a drop
        b = new MeshBuilder();
        b.SetColor(new Color(110, 80, 60)).Box(V(0, 0.03f, 0.25f), V(0.76f, 0.05f, 0.14f));
        b.SetColor(Pal.Steel).Box(V(-0.24f, 0.08f, 0.25f), V(0.06f, 0.06f, 0.52f));
        b.SetColor(Pal.Steel).Box(V(0.24f, 0.08f, 0.25f), V(0.06f, 0.06f, 0.52f));
        RailHalf = b.Build();
        RailCorner = BuildRailCorner();
        b = new MeshBuilder();
        b.SetColor(new Color(110, 80, 60)).Box(V(0, 0.22f, 0.44f), V(0.8f, 0.3f, 0.12f));
        b.SetColor(Pal.Red).Box(V(0, 0.32f, 0.5f), V(0.6f, 0.08f, 0.02f));
        RailBuffer = b.Build();
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, -0.02f, 0), V(0.9f, 0.08f, 0.9f));
        b.SetColor(Pal.WoodDark).Box(V(-0.36f, -0.9f, 0), V(0.1f, 1.8f, 0.1f));
        b.SetColor(Pal.WoodDark).Box(V(0.36f, -0.9f, 0), V(0.1f, 1.8f, 0.1f));
        b.SetColor(Pal.WoodDark).Push(Rz(0.9f) * T(0, -0.8f, 0)).Box(V(0, 0, 0), V(0.06f, 1.0f, 0.06f)).Pop();
        Trestle = b.Build();

        // ---- the points lever: a post with a lever arm (its own mesh, drawn thrown one way or the other),
        // and an arrow painted on the junction to show which way the cart will go
        b = new MeshBuilder();
        b.SetColor(new Color(70, 64, 70)).Box(V(0, 0.12f, 0), V(0.5f, 0.24f, 0.36f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.4f, 0), V(0.12f, 0.36f, 0.12f));
        LeverBase = b.Build();
        b = new MeshBuilder();
        b.SetColor(Pal.Steel).Box(V(0, 0.4f, 0), V(0.06f, 0.8f, 0.06f));
        b.SetColor(Pal.Red).Sphere(V(0, 0.82f, 0), 0.1f, 6, 4);
        LeverArm = b.Build();
        b = new MeshBuilder();
        b.SetColor(Pal.Gold).Box(V(0, 0.12f, 0.05f), V(0.12f, 0.03f, 0.4f));
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.12f, 0.25f), new Vector2(0.32f, 0.03f), V(0, 0.12f, 0.45f));
        PointsArrow = b.Build();

        // ---- the mine's headframe: a timber shed three tiles square, open at the front (+Z), over the shaft,
        // with the winding wheel up on an A-frame of beams
        b = new MeshBuilder();
        var timber = new Color(120, 80, 56);
        b.SetColor(new Color(30, 22, 20)).Box(V(0, 0.02f, -0.2f), V(2.4f, 0.04f, 2.2f));   // the dark shaft mouth
        b.SetColor(timber).Box(V(0, 0.9f, -1.35f), V(2.7f, 1.8f, 0.14f));
        b.SetColor(timber).Box(V(-1.35f, 0.9f, 0), V(0.14f, 1.8f, 2.7f));
        b.SetColor(timber).Box(V(1.35f, 0.9f, 0), V(0.14f, 1.8f, 2.7f));
        b.SetColor(timber).Box(V(-0.95f, 0.9f, 1.35f), V(0.8f, 1.8f, 0.14f));
        b.SetColor(timber).Box(V(0.95f, 0.9f, 1.35f), V(0.8f, 1.8f, 0.14f));
        b.SetColor(Pal.WoodDark).Box(V(0, 1.95f, 1.35f), V(2.9f, 0.3f, 0.18f));
        b.SetColor(new Color(90, 80, 84)).Box(V(0, 2.15f, 0), V(3.0f, 0.14f, 3.0f));
        foreach (float x in new[] { -1.0f, 1.0f })
            b.SetColor(Pal.WoodDark).Push(Rz(-x * 0.3f) * T(x * 0.55f, 3.0f, 0)).Box(V(0, 0, 0), V(0.16f, 1.8f, 0.16f)).Pop();
        b.SetColor(Pal.Steel).Push(Rx(MathHelper.PiOver2) * T(0, 3.75f, 0)).Cylinder(V(0, -0.06f, 0), 0.55f, 0.55f, 0.12f, 12).Pop();
        b.SetColor(Pal.WoodDark).Push(Rx(MathHelper.PiOver2) * T(0, 3.75f, 0)).Cylinder(V(0, -0.08f, 0), 0.12f, 0.12f, 0.16f, 6).Pop();
        Headframe = b.Build();

        // ---- a cloud of ash settled in a gap: heaped grey puffs (a gust of the Gale Fan clears it)
        b = new MeshBuilder();
        foreach (var (x, y, z, r) in new[] { (0f, 0.4f, 0f, 0.5f), (-0.35f, 0.3f, 0.1f, 0.34f), (0.35f, 0.32f, -0.05f, 0.36f), (0.05f, 0.72f, 0.05f, 0.32f), (-0.15f, 0.2f, 0.35f, 0.28f) })
            b.SetColor(new Color(128, 118, 120)).Sphere(V(x, y, z), r, 8, 5);
        b.SetColor(new Color(160, 150, 150)).Sphere(V(0.1f, 0.55f, 0.25f), 0.24f, 7, 4);
        AshCloud = b.Build();

        // ---- a pit prop: timbers framing the mine's walls
        b = new MeshBuilder();
        b.SetColor(timber).Box(V(-0.4f, 0.8f, 0), V(0.14f, 1.6f, 0.14f));
        b.SetColor(timber).Box(V(0.4f, 0.8f, 0), V(0.14f, 1.6f, 0.14f));
        b.SetColor(Pal.WoodDark).Box(V(0, 1.6f, 0), V(1.0f, 0.14f, 0.18f));
        MineTimber = b.Build();

        // ---- Dagny's crew, moles in hard hats like hers
        var moleFur = new Color(110, 90, 100);
        void MoleHead(MeshBuilder hb, Color hat)
        {
            hb.SetColor(moleFur).Sphere(V(0, 0.16f, 0), V(0.25f, 0.21f, 0.24f), 10, 6);
            hb.SetColor(new Color(255, 160, 170)).Sphere(V(0, 0.12f, 0.24f), V(0.08f, 0.07f, 0.07f), 6, 4);
            hb.SetColor(Pal.Black).Box(V(-0.08f, 0.22f, 0.21f), V(0.05f, 0.03f, 0.02f));
            hb.SetColor(Pal.Black).Box(V(0.08f, 0.22f, 0.21f), V(0.05f, 0.03f, 0.02f));
            hb.SetColor(hat).Sphere(V(0, 0.34f, 0), V(0.26f, 0.12f, 0.26f), 10, 4);
            hb.SetColor(new Color(255, 250, 200)).Box(V(0, 0.36f, 0.25f), V(0.1f, 0.08f, 0.04f));
        }
        // Flint, the foreman: a red hat, a grey beard, a clipboard
        Flint = Critter(moleFur, new Color(220, 180, 170), new Color(120, 110, 100), hb =>
        {
            MoleHead(hb, new Color(200, 70, 60));
            hb.SetColor(new Color(200, 200, 205)).Pyramid(V(0, 0.06f, 0.18f), new Vector2(0.2f, 0.08f), V(0, -0.18f, 0.22f));
        }, 0.95f, eb =>
        {
            eb.SetColor(Pal.Wood).Box(V(0.26f, 0.3f, 0.18f), V(0.2f, 0.26f, 0.03f));
            eb.SetColor(Color.White).Box(V(0.26f, 0.3f, 0.2f), V(0.16f, 0.2f, 0.01f));
        });
        // Cobble, the camp cook: a white apron and a ladle
        Cobble = Critter(moleFur, new Color(220, 180, 170), new Color(160, 120, 80), hb => MoleHead(hb, Pal.Gold), 0.92f, eb =>
        {
            eb.SetColor(Color.White).Box(V(0, 0.22f, 0.24f), V(0.32f, 0.34f, 0.04f));
            eb.SetColor(Pal.Steel).Push(Rz(0.25f) * T(0.3f, 0.2f, 0.12f)).Box(V(0, 0.2f, 0), V(0.04f, 0.4f, 0.04f)).Sphere(V(0, 0, 0.02f), V(0.08f, 0.05f, 0.08f), 6, 3).Pop();
        });
        // Rubble, Dagny's nephew: young, dusty, a hat too big for him
        Rubble = Critter(moleFur, new Color(220, 180, 170), new Color(90, 130, 170), hb =>
        {
            MoleHead(hb, new Color(250, 220, 90));
            hb.SetColor(new Color(150, 140, 130)).Sphere(V(0.12f, 0.06f, 0.2f), 0.04f, 4, 3); // a smudge of dust
        }, 0.75f);
    }

    /// <summary>
    /// A tile of track turning a corner, from the +Z edge to the +X edge, matching the half rails' gauge and height: a short
    /// straight from each edge and a tight curve between, so its middle passes close by the tile's centre, where a cart turns.
    /// </summary>
    private static Mesh BuildRailCorner()
    {
        const float R = 0.3f, Gauge = 0.24f, Y = 0.08f, W = 0.06f;
        var b = new MeshBuilder();
        var sleeper = new Color(110, 80, 60);
        // sleepers: one on each straight, one across the middle of the curve
        b.SetColor(sleeper).Box(V(0, 0.03f, 0.4f), V(0.76f, 0.05f, 0.14f));
        b.SetColor(sleeper).Box(V(0.4f, 0.03f, 0), V(0.14f, 0.05f, 0.76f));
        var mid = new Vector2(R, R) - new Vector2(R, R) * MathF.Sqrt(0.5f);
        b.SetColor(sleeper).Push(Ry(-MathHelper.PiOver4) * T(mid.X, 0, mid.Y)).Box(V(0, 0.03f, 0), V(0.76f, 0.05f, 0.14f)).Pop();
        foreach (float side in new[] { -1f, 1f })
        {
            // the straights from each edge to where the curve starts
            b.SetColor(Pal.Steel).Box(V(side * Gauge, Y, (R + 0.5f) / 2), V(W, W, 0.5f - R + 0.01f));
            b.SetColor(Pal.Steel).Box(V((R + 0.5f) / 2, Y, side * Gauge), V(0.5f - R + 0.01f, W, W));
            // the curve, round (R, R): the outer rail (side -1) wide, the inner one tight
            float rho = R - side * Gauge;
            const int Steps = 6;
            for (int i = 0; i < Steps; i++)
            {
                float t0 = MathHelper.PiOver2 * i / Steps, t1 = MathHelper.PiOver2 * (i + 1) / Steps;
                var p0 = new Vector2(R - rho * MathF.Cos(t0), R - rho * MathF.Sin(t0));
                var p1 = new Vector2(R - rho * MathF.Cos(t1), R - rho * MathF.Sin(t1));
                var d = p1 - p0;
                var m = (p0 + p1) / 2;
                b.SetColor(Pal.Steel).Push(Ry(MathF.Atan2(d.X, d.Y)) * T(m.X, 0, m.Y)).Box(V(0, Y, 0), V(W, W, d.Length() + 0.02f)).Pop();
            }
        }
        return b.Build();
    }
}
