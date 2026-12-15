using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // the Rootwood Burrow's lower floor: the burrowers' sluice wheels, the spout of water they send down, the root hearts
    // the water feeds, and the patches of root that grow up out of the floor (and snag the great mole)
    public static Mesh SluiceFrame, SluiceWheel, WaterSpout, RootHeart, RootSnare;

    public static readonly Color Spring = new(110, 170, 220);

    private static void BuildRoots()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }
        var wood = new Color(132, 96, 64);

        // ---- a sluice (faces +Z, set against a wall): a stone basin, a wooden spout from the wall, and a frame holding the wheel
        SluiceFrame = Part(b =>
        {
            b.SetColor(new Color(150, 136, 114)).Box(V(0, 0.15f, 0.1f), V(1.0f, 0.3f, 0.78f));                // the basin
            b.SetColor(new Color(60, 52, 48)).Box(V(0, 0.29f, 0.1f), V(0.8f, 0.02f, 0.58f));                  // its dark inside
            b.SetColor(Pal.WoodDark).Box(V(0, 1.42f, -0.28f), V(0.26f, 0.12f, 0.46f));                         // the spout from the wall
            b.SetColor(Pal.WoodDark).Box(V(-0.36f, 0.8f, -0.05f), V(0.09f, 1.1f, 0.12f));                      // the frame's posts
            b.SetColor(Pal.WoodDark).Box(V(0.36f, 0.8f, -0.05f), V(0.09f, 1.1f, 0.12f));
        });
        // the wheel itself, spun about X at height 0.8: a hub, spokes, a rim and paddles, in light wood so it shows
        SluiceWheel = Part(b =>
        {
            var light = new Color(196, 148, 96);
            b.SetColor(wood).Push(Rz(MathHelper.PiOver2)).Cylinder(V(0, -0.34f, 0), 0.11f, 0.11f, 0.68f, 8).Pop();
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathHelper.TwoPi / 8;
                b.SetColor(wood).Push(Rx(a)).Box(V(0, 0.25f, 0), V(0.07f, 0.46f, 0.07f)).Pop();                 // a spoke
                b.SetColor(light).Push(Rx(a)).Box(V(0, 0.5f, 0), V(0.5f, 0.07f, 0.2f)).Pop();                    // its paddle
                b.SetColor(Pal.WoodDark).Push(Rx(a + MathHelper.Pi / 8)).Box(V(0, 0.47f, 0), V(0.54f, 0.05f, 0.2f)).Pop(); // the rim between
            }
        });
        // water pouring from the spout over the wheel into the basin, drawn see-through
        WaterSpout = Part(b =>
        {
            b.SetColor(Spring).Box(V(0, 0.85f, -0.02f), V(0.2f, 1.1f, 0.1f), false);
            b.SetColor(new Color(170, 210, 240)).Box(V(0, 0.31f, 0.1f), V(0.76f, 0.02f, 0.54f), false); // the basin full
        });

        // ---- a root heart: a great knotted bulb of root with a green glow at its core, roots spreading into the floor
        RootHeart = Part(b =>
        {
            var bark = new Color(120, 86, 58);
            b.SetColor(bark).Sphere(V(0, 0.5f, 0), V(0.42f, 0.5f, 0.42f), 10, 6);
            b.SetColor(new Color(100, 72, 48)).Sphere(V(0.18f, 0.7f, 0.12f), V(0.22f, 0.26f, 0.22f), 7, 4);
            b.SetColor(new Color(150, 220, 120)).Sphere(V(0, 0.55f, 0.36f), V(0.16f, 0.2f, 0.08f), 7, 4);  // the living heart, showing through a split
            for (int i = 0; i < 5; i++)
            {
                float a = i * MathHelper.TwoPi / 5 + 0.3f;
                b.SetColor(i % 2 == 0 ? bark : new Color(104, 74, 50))
                    .Push(Ry(-a)).Push(Rz(1.1f)).Cylinder(V(0, 0, 0), 0.12f, 0.04f, 0.75f, 5).Pop().Pop();
            }
            b.SetColor(new Color(96, 150, 70)).Pyramid(V(0, 0.98f, 0), new Vector2(0.12f, 0.06f), V(0.06f, 1.3f, 0)); // a shoot
        });

        // ---- a root snare: a low ring of roots arching out of the floor, about a tile across
        RootSnare = Part(b =>
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathHelper.TwoPi / 6;
                var at = V(MathF.Cos(a) * 0.42f, 0, MathF.Sin(a) * 0.42f);
                b.SetColor(i % 2 == 0 ? new Color(128, 92, 60) : new Color(106, 76, 52))
                    .Push(Rz(0.5f) * Ry(-a) * Matrix.CreateTranslation(at)).Cylinder(V(0, 0, 0), 0.08f, 0.03f, 0.55f, 5).Pop();
            }
            b.SetColor(new Color(96, 150, 70)).Box(V(0.2f, 0.04f, -0.1f), V(0.12f, 0.04f, 0.1f));
            b.SetColor(new Color(96, 150, 70)).Box(V(-0.22f, 0.04f, 0.16f), V(0.1f, 0.04f, 0.12f));
        });
    }
}
