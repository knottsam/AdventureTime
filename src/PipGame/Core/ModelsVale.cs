using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Mossbrook Vale, Reedholm and the Rootwood Burrow
    public static RigModel GulperRig;
    public static Mesh JumpFeather, Moonpetal, Otter, Hedgehog, Beaver, CaveMouth, Willow, Reeds, ReedHouse, ReedHouseAlt, Ripple;

    public static readonly Color ToadGreen = new(112, 150, 70);
    public static readonly Color ToadDark = new(78, 110, 52);

    private static void BuildVale()
    {
        // the Jump Feather: a long white plume with teal tips, the quill pointing down (-Y)
        var b = new MeshBuilder();
        b.SetColor(new Color(170, 130, 80)).Cylinder(V(0, -0.3f, 0), 0.018f, 0.012f, 0.62f, 5);
        for (int i = 0; i < 6; i++)
        {
            float y = -0.1f + i * 0.07f, w = 0.13f - MathF.Abs(i - 2.5f) * 0.025f;
            b.SetColor(i >= 4 ? new Color(110, 190, 200) : new Color(250, 248, 236));
            b.Push(Rz(0.25f) * T(-w / 2, y, 0)).Box(V(0, 0, 0), V(w, 0.06f, 0.02f)).Pop();
            b.Push(Rz(-0.25f) * T(w / 2, y, 0)).Box(V(0, 0, 0), V(w, 0.06f, 0.02f)).Pop();
        }
        b.SetColor(new Color(110, 190, 200)).Pyramid(V(0, 0.32f, 0), new Vector2(0.07f, 0.02f), V(0, 0.42f, 0));
        JumpFeather = b.Build();

        // a moonpetal: a pale flower that glows faintly blue
        b = new MeshBuilder();
        b.SetColor(new Color(90, 150, 100)).Box(V(0, -0.12f, 0), V(0.03f, 0.26f, 0.03f));
        b.SetColor(new Color(225, 235, 255));
        for (int i = 0; i < 6; i++)
        {
            b.Push(Ry(i * MathHelper.TwoPi / 6));
            b.Pyramid(V(0, 0.02f, 0), new Vector2(0.07f, 0.05f), V(0, 0.1f, 0.18f));
            b.Pop();
        }
        b.SetColor(new Color(150, 200, 255)).Sphere(V(0, 0.06f, 0), 0.06f, 6, 4);
        Moonpetal = b.Build();

        // Ottilie, the otter who keeps Reedholm's ferry
        var otter = new Color(130, 90, 60);
        Otter = Critter(otter, Pal.Cream, new Color(60, 140, 150), hb =>
        {
            hb.SetColor(otter).Sphere(V(0, 0.16f, 0), V(0.23f, 0.2f, 0.22f), 10, 6);
            hb.SetColor(Pal.Cream).Sphere(V(0, 0.1f, 0.16f), V(0.13f, 0.09f, 0.09f), 6, 4);
            hb.SetColor(Pal.Black).Sphere(V(0, 0.14f, 0.25f), V(0.045f, 0.035f, 0.03f), 5, 3);
            Eyes(hb, 0.22f, 0.19f, 0.09f);
            hb.SetColor(otter).Sphere(V(-0.17f, 0.3f, 0), 0.05f, 5, 3);
            hb.SetColor(otter).Sphere(V(0.17f, 0.3f, 0), 0.05f, 5, 3);
            hb.SetColor(new Color(250, 240, 220));
            foreach (float s in new[] { -1f, 1f })
                hb.Push(Ry(s * 0.3f) * T(s * 0.13f, 0.1f, 0.2f)).Box(V(0, 0, 0), V(0.14f, 0.01f, 0.01f)).Pop();
            hb.SetColor(new Color(240, 200, 80)).Cylinder(V(0, 0.33f, 0), 0.2f, 0.16f, 0.06f, 8); // straw hat brim
            hb.SetColor(new Color(220, 180, 70)).Cylinder(V(0, 0.38f, 0), 0.12f, 0.1f, 0.1f, 8);
        }, 0.95f, eb =>
        {
            // a long oar over one shoulder
            eb.SetColor(Pal.Wood).Push(Rz(-0.35f) * T(-0.3f, 0.1f, -0.08f)).Cylinder(V(0, 0, 0), 0.025f, 0.025f, 1.1f, 5).Pop();
            eb.SetColor(Pal.Wood).Push(Rz(-0.35f) * T(-0.3f, 0.1f, -0.08f)).Box(V(0, 1.15f, 0), V(0.14f, 0.3f, 0.03f)).Pop();
        });

        // Hazel, the hedgehog herbalist
        var hog = new Color(150, 110, 80);
        Hedgehog = Critter(new Color(200, 160, 120), Pal.Cream, new Color(120, 160, 90), hb =>
        {
            hb.SetColor(new Color(220, 180, 140)).Sphere(V(0, 0.14f, 0.04f), V(0.21f, 0.18f, 0.2f), 10, 6);
            hb.SetColor(new Color(220, 180, 140)).Pyramid(V(0, 0.1f, 0.18f), new Vector2(0.12f, 0.1f), V(0, 0.08f, 0.32f));
            hb.SetColor(Pal.Black).Sphere(V(0, 0.08f, 0.32f), 0.03f, 5, 3);
            Eyes(hb, 0.2f, 0.19f, 0.08f);
            hb.SetColor(hog);
            for (int i = 0; i < 9; i++)
            {
                float a = -1.2f + i * 0.3f;
                hb.Push(Rx(-0.5f - (i % 2) * 0.3f) * Ry(a) * T(0, 0.2f, -0.05f)).Pyramid(V(0, 0, 0), new Vector2(0.09f, 0.09f), V(0, 0.08f, -0.24f)).Pop();
            }
            hb.SetColor(new Color(240, 120, 140)).Sphere(V(0.12f, 0.3f, 0.05f), 0.05f, 5, 3); // a flower behind one ear
        }, 0.85f, eb =>
        {
            // spines down the back, and a little basket of herbs
            eb.SetColor(hog);
            for (int i = 0; i < 7; i++)
                eb.Push(Ry(-0.9f + i * 0.3f) * T(0, 0.3f, -0.18f)).Pyramid(V(0, 0, 0), new Vector2(0.1f, 0.1f), V(0, 0.05f, -0.2f)).Pop();
            eb.SetColor(Pal.Wood).Cylinder(V(0.3f, 0.2f, 0.1f), 0.1f, 0.12f, 0.12f, 7);
            eb.SetColor(new Color(110, 180, 90)).Sphere(V(0.3f, 0.34f, 0.1f), V(0.1f, 0.05f, 0.1f), 6, 3);
        });

        // Pim, the young beaver
        var beaver = new Color(150, 100, 60);
        Beaver = Critter(beaver, new Color(210, 170, 120), new Color(220, 120, 60), hb =>
        {
            hb.SetColor(beaver).Sphere(V(0, 0.16f, 0), V(0.22f, 0.2f, 0.21f), 10, 6);
            hb.SetColor(new Color(210, 170, 120)).Sphere(V(0, 0.1f, 0.15f), V(0.11f, 0.08f, 0.08f), 6, 4);
            hb.SetColor(Pal.Black).Sphere(V(0, 0.14f, 0.23f), 0.035f, 5, 3);
            hb.SetColor(Color.White).Box(V(0, 0.03f, 0.21f), V(0.07f, 0.06f, 0.02f)); // big front teeth
            Eyes(hb, 0.22f, 0.18f, 0.08f);
            hb.SetColor(beaver).Sphere(V(-0.16f, 0.3f, 0), 0.05f, 5, 3);
            hb.SetColor(beaver).Sphere(V(0.16f, 0.3f, 0), 0.05f, 5, 3);
        }, 0.75f, eb =>
        {
            eb.SetColor(new Color(90, 70, 60)).Push(Rx(-0.4f) * T(0, 0.08f, -0.32f)).Box(V(0, 0, 0), V(0.24f, 0.04f, 0.36f)).Pop(); // flat tail
        });

        // Gulper, the old toad in the burrow: a great squat body (faces +Z), built as a rig so its back
        // legs fold and kick, its throat puffs, its eyes blink and its tongue lolls out
        var toad = new RigModel();
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }
        toad.Add("body", Part(s =>
        {
            s.SetColor(ToadGreen).Sphere(V(0, 0.7f, 0), V(1.15f, 0.72f, 1.0f), 12, 7);
            s.SetColor(new Color(236, 222, 160)).Sphere(V(0, 0.48f, 0.42f), V(0.9f, 0.45f, 0.6f), 10, 6);
            s.SetColor(ToadDark);
            foreach (var (wx, wy, wz, wr) in new[] { (-0.6f, 1.15f, -0.2f, 0.16f), (0.5f, 1.2f, -0.35f, 0.13f), (0.1f, 1.35f, -0.1f, 0.12f), (-0.25f, 1.05f, -0.6f, 0.14f), (0.75f, 0.95f, 0.05f, 0.12f) })
                s.Sphere(V(wx, wy, wz), wr, 6, 4); // warts
            foreach (float x in new[] { -1f, 1f })
            {
                s.SetColor(ToadGreen).Sphere(V(x * 0.45f, 1.3f, 0.45f), V(0.26f, 0.24f, 0.24f), 8, 5);
                s.SetColor(new Color(250, 200, 60)).Sphere(V(x * 0.47f, 1.34f, 0.62f), V(0.15f, 0.14f, 0.08f), 8, 5);
                s.SetColor(Pal.Black).Box(V(x * 0.47f, 1.34f, 0.69f), V(0.18f, 0.05f, 0.02f));
            }
            s.SetColor(new Color(120, 60, 60)).Box(V(0, 0.82f, 1.0f), V(1.0f, 0.04f, 0.04f)); // the wide mouth line
        }), V(0, 0, 0));
        foreach (var (name, x) in new[] { ("lidL", -1f), ("lidR", 1f) })
            toad.Add(name, Part(s => s.SetColor(ToadDark).Sphere(V(x * 0.47f, 1.36f, 0.58f), V(0.17f, 0.16f, 0.08f), 8, 5)), V(x * 0.47f, 1.36f, 0.58f), "body");
        toad.Add("throat", Part(s => s.SetColor(new Color(244, 232, 180)).Sphere(V(0, 0.55f, 0.86f), V(0.48f, 0.26f, 0.22f), 8, 5)), V(0, 0.6f, 0.75f), "body");
        toad.Add("tongue", Part(s =>
        {
            // built lying flat out of the mouth; the pose tips it down and stretches it out
            s.SetColor(new Color(240, 110, 130)).Box(V(0, 0.62f, 1.4f), V(0.26f, 0.06f, 0.9f));
            s.SetColor(new Color(240, 110, 130)).Sphere(V(0, 0.62f, 1.87f), V(0.17f, 0.07f, 0.14f), 6, 3);
        }), V(0, 0.62f, 0.95f), "body");
        foreach (var (name, x) in new[] { ("armL", -1f), ("armR", 1f) })
            toad.Add(name, Part(s =>
            {
                s.SetColor(ToadGreen).Box(V(x * 0.62f, 0.25f, 0.8f), V(0.14f, 0.36f, 0.14f));
                s.SetColor(ToadDark).Sphere(V(x * 0.62f, 0.08f, 0.88f), V(0.22f, 0.08f, 0.22f), 6, 3);
            }), V(x * 0.6f, 0.42f, 0.75f), "body");
        foreach (var (name, x) in new[] { ("thighL", -1f), ("thighR", 1f) })
        {
            // folded: the thigh runs back from the hip to the knee, the shin forward again along the side
            toad.Add(name, Part(s => s.SetColor(ToadDark).Sphere(V(x * 0.98f, 0.38f, -0.42f), V(0.3f, 0.28f, 0.48f), 8, 5)), V(x * 0.8f, 0.45f, -0.05f), "body");
            toad.Add(name.Replace("thigh", "shin"), Part(s =>
            {
                s.SetColor(ToadGreen).Sphere(V(x * 1.18f, 0.16f, -0.5f), V(0.14f, 0.14f, 0.4f), 6, 4);
                s.SetColor(ToadDark).Sphere(V(x * 1.2f, 0.05f, -0.1f), V(0.22f, 0.05f, 0.2f), 6, 3); // webbed foot
            }), V(x * 1.1f, 0.22f, -0.85f), name);
        }
        GulperRig = toad;

        // one bump of earth in a shockwave ring, long along X (the ring is drawn from many of these)
        b = new MeshBuilder();
        b.SetColor(new Color(170, 140, 100)).Sphere(V(0, 0.04f, 0), V(0.24f, 0.14f, 0.12f), 6, 3);
        b.SetColor(new Color(200, 176, 130)).Sphere(V(0.05f, 0.12f, 0), V(0.1f, 0.06f, 0.07f), 5, 3);
        Ripple = b.Build();

        // the burrow's mouth: an arch of earth wound with roots
        CaveMouth = Recolor(Arch, new() { [Pal.Stone] = new Color(120, 92, 66), [Pal.StoneDark] = new Color(96, 72, 52), [Pal.Moss] = new Color(98, 150, 72), [Pal.Gold] = new Color(140, 100, 60) });

        // a willow: a stout trunk under a drooping curtain of leaves
        b = new MeshBuilder();
        b.SetColor(new Color(110, 84, 60)).Cylinder(V(0, 0, 0), 0.22f, 0.16f, 1.3f, 7);
        b.SetColor(new Color(110, 170, 90)).Sphere(V(0, 1.45f, 0), V(0.85f, 0.45f, 0.85f), 10, 5);
        b.SetColor(new Color(96, 156, 80));
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathHelper.TwoPi / 8;
            b.Cylinder(V(MathF.Cos(a) * 0.72f, 0.45f, MathF.Sin(a) * 0.72f), 0.12f, 0.24f, 1.0f, 5);
        }
        Willow = b.Build();

        // a clump of reeds with brown heads (no outline: drawn as thin decoration)
        b = new MeshBuilder();
        for (int i = 0; i < 6; i++)
        {
            float a = i * 2.4f, r = 0.08f + (i % 3) * 0.08f, h = 0.6f + (i % 3) * 0.18f;
            var at = V(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
            b.SetColor(new Color(110, 160, 80)).Cylinder(at, 0.025f, 0.015f, h, 4);
            if (i % 2 == 0) b.SetColor(new Color(120, 80, 50)).Cylinder(at + V(0, h - 0.18f, 0), 0.04f, 0.04f, 0.16f, 5);
        }
        Reeds = b.Build();

        // Reedholm's thatched cottages
        ReedHouse = BuildHouse(new Color(200, 170, 100), new Color(226, 208, 170));
        ReedHouseAlt = BuildHouse(new Color(160, 130, 80), new Color(236, 224, 196));
    }
}
