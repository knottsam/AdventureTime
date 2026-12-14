using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Bramble Farm and the Old Orchard
    public static RigModel MoleRig;
    public static Mesh MoleMound, MoleHole, DirtClod, Burdock, Marigold, Tansy, Scarecrow, Barn, AppleTree, Turnip, HayBale, MillRace, MillSails;

    public static readonly Color MoleFur = new(104, 92, 106);
    public static readonly Color MolePink = new(250, 170, 176);
    public static readonly Color Soil = new(150, 112, 78);
    public static readonly Color SoilDark = new(118, 86, 60);

    private static void BuildFarm()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // a field mole (faces +Z): a round velvet body, a pointed head with a pink star of a nose, and two
        // great pink digging hands. Built as a rig so it can rise out of its hole, wind up and throw.
        var mole = new RigModel();
        mole.Add("body", Part(s =>
        {
            s.SetColor(MoleFur).Sphere(V(0, 0.36f, 0), V(0.4f, 0.36f, 0.42f), 10, 6);
            s.SetColor(new Color(120, 106, 116)).Sphere(V(0, 0.32f, 0.2f), V(0.26f, 0.24f, 0.22f), 8, 5); // paler front
            s.SetColor(MolePink).Sphere(V(-0.16f, 0.04f, 0.18f), V(0.1f, 0.05f, 0.14f), 6, 3);         // little feet
            s.SetColor(MolePink).Sphere(V(0.16f, 0.04f, 0.18f), V(0.1f, 0.05f, 0.14f), 6, 3);
            s.SetColor(MolePink).Pyramid(V(0, 0.22f, -0.38f), new Vector2(0.06f, 0.06f), V(0, 0.16f, -0.56f)); // stub of a tail
        }), V(0, 0.1f, 0));
        mole.Add("head", Part(s =>
        {
            s.SetColor(MoleFur).Sphere(V(0, 0.52f, 0.44f), V(0.24f, 0.21f, 0.24f), 9, 5);
            s.SetColor(MoleFur).Pyramid(V(0, 0.5f, 0.58f), new Vector2(0.18f, 0.14f), V(0, 0.48f, 0.78f));
            s.SetColor(MolePink);
            for (int i = 0; i < 6; i++) // the star nose: a ring of fleshy feelers
            {
                float a = i * MathHelper.TwoPi / 6;
                s.Sphere(V(MathF.Cos(a) * 0.06f, 0.48f + MathF.Sin(a) * 0.06f, 0.79f), 0.035f, 5, 3);
            }
            s.Sphere(V(0, 0.48f, 0.8f), 0.04f, 5, 3);
            s.SetColor(Pal.Black).Box(V(-0.1f, 0.6f, 0.62f), V(0.05f, 0.025f, 0.02f)); // eyes screwed up against the light
            s.SetColor(Pal.Black).Box(V(0.1f, 0.6f, 0.62f), V(0.05f, 0.025f, 0.02f));
        }), V(0, 0.5f, 0.3f), "body");
        foreach (var (name, x) in new[] { ("clawL", -1f), ("clawR", 1f) })
            mole.Add(name, Part(s =>
            {
                s.SetColor(MoleFur).Sphere(V(x * 0.36f, 0.38f, 0.22f), V(0.1f, 0.12f, 0.1f), 6, 4);
                s.SetColor(MolePink).Sphere(V(x * 0.44f, 0.28f, 0.34f), V(0.16f, 0.06f, 0.15f), 7, 4); // the broad palm
                s.SetColor(new Color(240, 236, 220));
                for (int i = -1; i <= 1; i++) // claws
                    s.Pyramid(V(x * 0.44f + i * 0.08f, 0.28f, 0.46f), new Vector2(0.04f, 0.03f), V(x * 0.44f + i * 0.09f, 0.26f, 0.56f));
            }), V(x * 0.26f, 0.42f, 0.14f), "body");
        mole.Add("clod", Part(s => s.SetColor(Soil).Sphere(V(0.44f, 0.4f, 0.36f), V(0.15f, 0.13f, 0.14f), 6, 4)), V(0.44f, 0.4f, 0.36f), "clawR");
        MoleRig = mole;

        // the ridge of earth a mole pushes up as it tunnels, and the ring of soil round its hole
        var b = new MeshBuilder();
        b.SetColor(Soil).Sphere(V(0, 0.04f, 0), V(0.42f, 0.2f, 0.46f), 8, 4);
        b.SetColor(SoilDark).Sphere(V(0.1f, 0.14f, -0.06f), V(0.2f, 0.1f, 0.2f), 6, 3);
        b.SetColor(SoilDark).Sphere(V(-0.14f, 0.1f, 0.12f), V(0.14f, 0.08f, 0.14f), 6, 3);
        MoleMound = b.Build();

        b = new MeshBuilder();
        for (int i = 0; i < 9; i++)
        {
            float a = i * MathHelper.TwoPi / 9;
            b.SetColor(i % 2 == 0 ? Soil : SoilDark).Sphere(V(MathF.Cos(a) * 0.42f, 0.03f, MathF.Sin(a) * 0.42f), V(0.16f, 0.09f, 0.16f), 5, 3);
        }
        b.SetColor(new Color(50, 36, 30)).Cylinder(V(0, 0.005f, 0), 0.34f, 0.34f, 0.01f, 10);
        MoleHole = b.Build();

        b = new MeshBuilder();
        b.SetColor(Soil).Sphere(V(0, 0, 0), V(0.16f, 0.13f, 0.15f), 6, 4);
        b.SetColor(SoilDark).Sphere(V(0.06f, 0.06f, 0.04f), 0.07f, 5, 3);
        b.SetColor(Pal.Grass).Pyramid(V(-0.04f, 0.1f, 0), new Vector2(0.04f, 0.04f), V(-0.06f, 0.22f, 0));
        DirtClod = b.Build();

        // the badgers of Bramble Farm
        var badger = new Color(110, 110, 118);
        void BadgerHead(MeshBuilder hb, float size)
        {
            hb.Push(S(size, size, size));
            hb.SetColor(badger).Sphere(V(0, 0.2f, 0), V(0.25f, 0.21f, 0.24f), 10, 6);
            hb.SetColor(Color.White).Box(V(0, 0.32f, 0.08f), V(0.1f, 0.1f, 0.32f));
            hb.SetColor(Pal.Black).Box(V(-0.14f, 0.22f, 0.12f), V(0.08f, 0.1f, 0.2f));
            hb.SetColor(Pal.Black).Box(V(0.14f, 0.22f, 0.12f), V(0.08f, 0.1f, 0.2f));
            hb.SetColor(Color.White).Sphere(V(0, 0.14f, 0.2f), V(0.1f, 0.08f, 0.08f), 6, 4);
            hb.SetColor(Pal.Black).Sphere(V(0, 0.16f, 0.27f), 0.04f, 6, 4);
            Eyes(hb, 0.22f, 0.23f, 0.12f);
            hb.SetColor(badger).Sphere(V(-0.19f, 0.36f, -0.02f), 0.065f, 6, 4);
            hb.SetColor(badger).Sphere(V(0.19f, 0.36f, -0.02f), 0.065f, 6, 4);
            hb.Pop();
        }
        var straw = new Color(236, 200, 100);
        // Burdock, the farmer: dungarees and a wide straw hat, a pitchfork over one shoulder
        Burdock = Critter(badger, Pal.Cream, new Color(80, 120, 170), hb =>
        {
            BadgerHead(hb, 1);
            hb.SetColor(straw).Cylinder(V(0, 0.36f, 0), 0.34f, 0.3f, 0.05f, 10);
            hb.SetColor(new Color(220, 182, 86)).Cylinder(V(0, 0.4f, 0), 0.16f, 0.14f, 0.14f, 8);
            hb.SetColor(Pal.Red).Cylinder(V(0, 0.4f, 0), 0.165f, 0.165f, 0.04f, 8);
        }, 1.05f, eb =>
        {
            eb.SetColor(Pal.Wood).Push(Rz(-0.3f) * T(-0.32f, 0.1f, -0.06f)).Cylinder(V(0, 0, 0), 0.025f, 0.025f, 1.1f, 5).Pop();
            eb.SetColor(Pal.Steel);
            for (int i = -1; i <= 1; i++)
                eb.Push(Rz(-0.3f) * T(-0.32f, 0.1f, -0.06f)).Box(V(i * 0.06f, 1.2f, 0), V(0.02f, 0.22f, 0.02f)).Pop();
            eb.SetColor(new Color(80, 120, 170)).Box(V(0, 0.42f, 0.2f), V(0.24f, 0.18f, 0.04f)); // the bib
        });
        // Marigold, who keeps the house and the hens: an apron and a basket of eggs
        Marigold = Critter(badger, Pal.Cream, new Color(200, 110, 140), hb =>
        {
            BadgerHead(hb, 0.96f);
            hb.SetColor(new Color(250, 220, 120)).Sphere(V(0.16f, 0.36f, 0.06f), 0.05f, 5, 3); // a marigold behind one ear
            hb.SetColor(new Color(240, 150, 50)).Sphere(V(0.16f, 0.36f, 0.1f), 0.025f, 4, 3);
        }, 1f, eb =>
        {
            eb.SetColor(Color.White).Box(V(0, 0.22f, 0.25f), V(0.36f, 0.36f, 0.04f));
            eb.SetColor(Pal.Wood).Cylinder(V(0.32f, 0.18f, 0.1f), 0.12f, 0.14f, 0.14f, 7);
            eb.SetColor(Pal.Cream).Sphere(V(0.29f, 0.33f, 0.08f), 0.05f, 5, 3);
            eb.SetColor(Pal.Cream).Sphere(V(0.36f, 0.33f, 0.13f), 0.05f, 5, 3);
        });
        // Tansy, their youngest, in a little sunhat
        Tansy = Critter(badger, Pal.Cream, new Color(250, 200, 70), hb =>
        {
            BadgerHead(hb, 1.05f);
            hb.SetColor(new Color(250, 240, 200)).Cylinder(V(0, 0.38f, 0), 0.28f, 0.26f, 0.04f, 10);
            hb.SetColor(new Color(250, 240, 200)).Sphere(V(0, 0.42f, 0), V(0.16f, 0.1f, 0.16f), 8, 4);
            hb.SetColor(new Color(110, 180, 90)).Cylinder(V(0, 0.41f, 0), 0.165f, 0.165f, 0.035f, 8);
        }, 0.72f);

        // a scarecrow: a post and crossbar, a sack head with stitched eyes, a ragged coat and a straw hat
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.8f, 0), V(0.1f, 1.6f, 0.1f));
        b.SetColor(Pal.WoodDark).Box(V(0, 1.2f, 0), V(1.2f, 0.08f, 0.08f));
        b.SetColor(new Color(120, 140, 90)).Box(V(0, 1.05f, 0), V(0.5f, 0.55f, 0.24f));
        b.SetColor(new Color(150, 90, 70)).Box(V(-0.42f, 1.2f, 0), V(0.36f, 0.18f, 0.18f));
        b.SetColor(new Color(150, 90, 70)).Box(V(0.42f, 1.2f, 0), V(0.36f, 0.18f, 0.18f));
        b.SetColor(straw);
        foreach (float x in new[] { -0.64f, 0.64f })
            for (int i = -1; i <= 1; i++)
                b.Pyramid(V(x, 1.2f, 0), new Vector2(0.05f, 0.05f), V(x + MathF.Sign(x) * 0.16f, 1.2f + i * 0.08f, 0));
        b.SetColor(new Color(214, 190, 140)).Sphere(V(0, 1.55f, 0), V(0.22f, 0.24f, 0.2f), 8, 5);
        b.SetColor(Pal.Black).Box(V(-0.08f, 1.6f, 0.19f), V(0.06f, 0.06f, 0.02f));
        b.SetColor(Pal.Black).Box(V(0.08f, 1.6f, 0.19f), V(0.06f, 0.06f, 0.02f));
        b.SetColor(Pal.Black).Box(V(0, 1.48f, 0.19f), V(0.16f, 0.02f, 0.02f));
        b.SetColor(straw).Cylinder(V(0, 1.72f, 0), 0.36f, 0.3f, 0.04f, 10);
        b.SetColor(new Color(220, 182, 86)).Cylinder(V(0, 1.75f, 0), 0.18f, 0.12f, 0.18f, 8);
        Scarecrow = b.Build();

        // the barn: a red house with a broad hay door
        Barn = BuildHouse(new Color(150, 70, 50), new Color(196, 80, 60));

        // an old apple tree: a gnarled trunk, a wide low crown and plenty of apples
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.22f, 0.15f, 0.8f, 7);
        b.Push(Rz(0.5f) * T(0.1f, 0.7f, 0)).Cylinder(V(0, 0, 0), 0.1f, 0.07f, 0.45f, 5).Pop();
        b.SetColor(new Color(90, 160, 70)).Sphere(V(0, 1.2f, 0), V(0.9f, 0.55f, 0.85f), 10, 6);
        b.SetColor(new Color(118, 190, 84)).Sphere(V(-0.25f, 1.5f, 0.1f), V(0.55f, 0.35f, 0.5f), 8, 5);
        b.SetColor(Pal.Red);
        foreach (var (x, y, z) in new[] { (0.5f, 1.1f, 0.55f), (-0.6f, 1.0f, 0.4f), (0.1f, 1.45f, 0.6f), (-0.3f, 1.2f, -0.65f), (0.7f, 1.3f, -0.3f), (-0.75f, 1.35f, -0.1f) })
            b.Sphere(V(x, y, z), 0.08f, 6, 4);
        AppleTree = b.Build();

        // a turnip in the ground: a purple-white crown and a sprout of leaves
        b = new MeshBuilder();
        b.SetColor(new Color(240, 230, 236)).Sphere(V(0, 0.06f, 0), V(0.13f, 0.1f, 0.13f), 7, 4);
        b.SetColor(new Color(170, 90, 160)).Sphere(V(0, 0.12f, 0), V(0.1f, 0.05f, 0.1f), 7, 3);
        b.SetColor(new Color(90, 170, 80));
        b.Pyramid(V(-0.04f, 0.14f, 0), new Vector2(0.08f, 0.03f), V(-0.14f, 0.42f, 0.02f));
        b.Pyramid(V(0.03f, 0.14f, 0.02f), new Vector2(0.08f, 0.03f), V(0.1f, 0.46f, 0.08f));
        b.Pyramid(V(0, 0.14f, -0.03f), new Vector2(0.08f, 0.03f), V(0.02f, 0.4f, -0.14f));
        Turnip = b.Build();

        // a round bale of hay
        b = new MeshBuilder();
        b.Push(Rz(MathHelper.PiOver2) * T(0.4f, 0.4f, 0)).SetColor(straw).Cylinder(V(0, 0, 0), 0.4f, 0.4f, 0.8f, 10).Pop();
        b.SetColor(new Color(200, 160, 70)).Box(V(0, 0.4f, 0), V(0.82f, 0.08f, 0.82f));
        HayBale = b.Build();

        // where the mill race runs into the hill: the hill carries on over the water (cliff-high, grassed
        // on top), with a ring of dressed stones round the dark mouth on its west face. Centred on the two water tiles.
        b = new MeshBuilder();
        b.SetColor(Pal.Rock).Box(V(0, 1.0f, 0), V(1.0f, 0.6f, 2.0f));
        b.SetColor(Pal.Grass).Box(V(0, 1.27f, 0), V(1.02f, 0.06f, 2.02f));
        b.SetColor(new Color(24, 26, 36)).Box(V(-0.3f, 0.55f, 0), V(0.42f, 0.5f, 1.96f));
        b.SetColor(Pal.Stone);
        for (int i = 0; i < 5; i++) b.Box(V(-0.52f, 0.82f, -0.8f + i * 0.4f), V(0.06f, 0.2f, 0.34f));
        b.SetColor(Pal.Stone).Box(V(-0.42f, 1.42f, 0), V(0.16f, 0.24f, 2.0f)); // a low parapet over the mouth, so it reads as a culvert
        b.SetColor(Pal.StoneDark).Box(V(-0.42f, 1.55f, 0), V(0.18f, 0.04f, 2.02f));
        b.SetColor(Pal.Moss).Box(V(-0.4f, 1.31f, 0.4f), V(0.3f, 0.05f, 0.8f));
        MillRace = b.Build();

        // the farm windmill's sails: four long lattice arms with canvas, turning about +Z
        b = new MeshBuilder();
        for (int i = 0; i < 4; i++)
        {
            b.Push(Rz(i * MathHelper.PiOver2 + MathHelper.PiOver4));
            b.SetColor(Pal.WoodDark).Box(V(0, 0.95f, 0), V(0.07f, 1.9f, 0.06f));
            b.SetColor(new Color(244, 234, 210)).Box(V(0.27f, 1.12f, 0.03f), V(0.46f, 1.5f, 0.02f));
            b.SetColor(new Color(226, 212, 184)).Box(V(0.27f, 1.12f, 0.045f), V(0.46f, 0.05f, 0.01f)); // a seam across the canvas
            b.Pop();
        }
        b.SetColor(Pal.WoodDark).Sphere(V(0, 0, 0.06f), 0.14f, 7, 4);
        MillSails = b.Build();
    }
}
