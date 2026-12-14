using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Hoarfrost Lodge, the cable car and the Upper Slopes (Frostpeak's newer ground)
    public static RigModel SnowWolfRig;
    public static Mesh Juniper, Fennel, Birch, Flurry, Lodge, CableStation, CablePylon, Gondola, PlatformBar, SpringRock;

    public static readonly Color CableGrey = new(70, 70, 80);

    private static void BuildLodge()
    {
        // a snow wolf: Rimefang's build, smaller (drawn scaled), in grey with a pale shaggy ruff and amber eyes
        SnowWolfRig = BuildWolfRig(new Color(176, 180, 192), new Color(214, 216, 224), new Color(236, 236, 240), new Color(240, 180, 60), false);

        // the snow hares: white, with black-tipped ears
        var fur = new Color(246, 246, 250);
        void HareHead(MeshBuilder hb, float tiltL, float tiltR)
        {
            hb.SetColor(fur).Sphere(V(0, 0.18f, 0), V(0.23f, 0.21f, 0.22f), 10, 6);
            hb.SetColor(Pal.Cream).Sphere(V(0, 0.1f, 0.17f), V(0.1f, 0.07f, 0.07f), 6, 4);
            hb.SetColor(Pal.Pink).Sphere(V(0, 0.14f, 0.23f), 0.03f, 5, 3);
            Eyes(hb, 0.22f, 0.19f, 0.09f);
            foreach (var (x, tilt) in new[] { (-0.09f, tiltL), (0.09f, tiltR) })
            {
                hb.Push(Rz(tilt) * T(x, 0.34f, -0.04f));
                hb.SetColor(fur).Sphere(V(0, 0.26f, 0), V(0.06f, 0.26f, 0.04f), 6, 4);
                hb.SetColor(Pal.Pink).Sphere(V(0, 0.24f, 0.03f), V(0.035f, 0.19f, 0.02f), 5, 3);
                hb.SetColor(Pal.Black).Sphere(V(0, 0.47f, 0), V(0.045f, 0.07f, 0.035f), 5, 3); // the black tip
                hb.Pop();
            }
        }
        // Juniper, who keeps the lodge: a red knitted jumper and a white apron, a ladle in one paw
        var jumper = new Color(190, 70, 70);
        Juniper = Critter(fur, Pal.Cream, jumper, hb => HareHead(hb, 0.12f, -0.2f), 0.95f, eb =>
        {
            eb.SetColor(Color.White).Box(V(0, 0.22f, 0.25f), V(0.34f, 0.34f, 0.04f));
            eb.SetColor(Pal.Steel).Push(Rz(0.25f) * T(0.3f, 0.2f, 0.12f)).Box(V(0, 0.2f, 0), V(0.04f, 0.4f, 0.04f)).Sphere(V(0, 0, 0.02f), V(0.08f, 0.05f, 0.08f), 6, 3).Pop();
        });
        // Old Fennel, Juniper's father, up to his shoulders in the hot spring with a towel on his head
        var towel = new Color(120, 170, 220);
        var b = new MeshBuilder();
        b.Push(T(0, -0.42f, 0));
        b.SetColor(fur).Sphere(V(0, 0.42f, 0), V(0.3f, 0.2f, 0.26f), 9, 5);
        b.Push(T(0, 0.5f, 0));
        HareHead(b, 0.7f, -0.7f); // ears flopped out sideways under the towel
        b.SetColor(towel).Box(V(0, 0.42f, -0.02f), V(0.32f, 0.08f, 0.28f));
        b.SetColor(Color.White).Box(V(0, 0.42f, -0.02f), V(0.33f, 0.02f, 0.06f));
        b.SetColor(new Color(220, 220, 228)).Box(V(0, 0.1f, 0.24f), V(0.16f, 0.05f, 0.04f)); // a fine white moustache
        b.Pop();
        b.Pop();
        Fennel = b.Build();
        // Birch, who runs the cable car: a woolly hat with a bobble, a scarf, and a big spanner
        var hat = new Color(70, 120, 90);
        Birch = Critter(fur, Pal.Cream, new Color(110, 90, 70), hb =>
        {
            HareHead(hb, 0.05f, -0.1f);
            hb.SetColor(hat).Cylinder(V(0, 0.3f, -0.02f), 0.2f, 0.16f, 0.14f, 8);
            hb.SetColor(Color.White).Sphere(V(0, 0.48f, -0.02f), 0.06f, 5, 3);
        }, 1.02f, eb =>
        {
            eb.SetColor(hat).Cylinder(V(0, 0.5f, 0), 0.21f, 0.21f, 0.08f, 8);
            eb.SetColor(hat).Box(V(0.13f, 0.38f, 0.2f), V(0.08f, 0.22f, 0.04f));
            eb.SetColor(Pal.Steel).Push(Rz(-0.4f) * T(-0.32f, 0.12f, 0.1f)).Box(V(0, 0.22f, 0), V(0.05f, 0.42f, 0.03f)).Box(V(0, 0.46f, 0), V(0.14f, 0.08f, 0.03f)).Pop();
        });
        // Flurry, the youngest: small, round, a blue scarf
        Flurry = Critter(fur, Pal.Cream, new Color(90, 150, 220), hb => HareHead(hb, 0.25f, -0.15f), 0.58f, eb =>
        {
            eb.SetColor(new Color(90, 150, 220)).Cylinder(V(0, 0.5f, 0), 0.2f, 0.2f, 0.08f, 8);
            eb.SetColor(new Color(90, 150, 220)).Box(V(-0.12f, 0.38f, -0.2f), V(0.08f, 0.24f, 0.04f));
        });

        // the lodge: a log house with snow on its roof (its chimney smokes; that's an entity)
        Lodge = Recolor(BuildHouse(new Color(240, 244, 252), new Color(150, 100, 70)), new() { [Pal.WoodDark] = new Color(110, 70, 50) });

        // a stone for the hot springs' rim
        b = new MeshBuilder();
        b.SetColor(new Color(140, 140, 150)).Sphere(V(0, 0.12f, 0), V(0.42f, 0.24f, 0.4f), 7, 4);
        b.SetColor(new Color(240, 244, 252)).Sphere(V(0.04f, 0.26f, -0.02f), V(0.28f, 0.1f, 0.26f), 6, 3);
        SpringRock = b.Build();

        // a cable-car station: a timber shed three tiles square, open at the front (+Z), the great wheel
        // that hauls the cable lying flat on its roof
        var wood = new Color(150, 100, 70);
        var dark = new Color(100, 66, 48);
        b = new MeshBuilder();
        foreach (var (px, pz) in new[] { (-1.35f, -1.35f), (1.35f, -1.35f), (-1.35f, 1.35f), (1.35f, 1.35f) })
            b.SetColor(dark).Box(V(px, 1.2f, pz), V(0.22f, 2.4f, 0.22f));
        b.SetColor(wood).Box(V(0, 0.9f, -1.35f), V(2.7f, 1.8f, 0.14f));   // the back wall
        b.SetColor(wood).Box(V(-1.35f, 0.9f, 0), V(0.14f, 1.8f, 2.7f));  // the sides
        b.SetColor(wood).Box(V(1.35f, 0.9f, 0), V(0.14f, 1.8f, 2.7f));
        b.SetColor(wood).Box(V(-0.95f, 0.9f, 1.35f), V(0.8f, 1.8f, 0.14f)); // the front, either side of the mouth
        b.SetColor(wood).Box(V(0.95f, 0.9f, 1.35f), V(0.8f, 1.8f, 0.14f));
        b.SetColor(dark).Box(V(0, 2.0f, 1.35f), V(2.9f, 0.4f, 0.18f));      // the lintel
        b.SetColor(new Color(236, 242, 250)).Box(V(0, 2.32f, 0), V(3.2f, 0.24f, 3.2f)); // the snowy roof
        b.SetColor(dark).Cylinder(V(0, 2.44f, -0.2f), 0.18f, 0.18f, 0.5f, 8);           // the wheel's hub
        b.SetColor(CableGrey).Cylinder(V(0, 2.84f, -0.2f), 1.05f, 1.05f, 0.12f, 14);    // the wheel
        b.SetColor(wood).Cylinder(V(0, 2.83f, -0.2f), 0.9f, 0.9f, 0.14f, 14);
        CableStation = b.Build();

        // a pylon: a tall post with a crossarm, the cable riding on it
        b = new MeshBuilder();
        b.SetColor(CableGrey).Box(V(0, 1.5f, 0), V(0.22f, 3.0f, 0.22f));
        b.SetColor(CableGrey).Box(V(0, 3.0f, 0), V(0.9f, 0.14f, 0.18f));
        b.SetColor(new Color(236, 242, 250)).Box(V(0, 3.1f, 0), V(0.92f, 0.06f, 0.2f));
        b.SetColor(dark).Box(V(0, 0.1f, 0), V(0.6f, 0.2f, 0.6f));
        CablePylon = b.Build();

        // the car: a little red cabin with windows, hanging from its grip on the cable (its top at the origin)
        b = new MeshBuilder();
        b.SetColor(CableGrey).Box(V(0, -0.4f, 0), V(0.08f, 0.8f, 0.08f));
        b.SetColor(CableGrey).Box(V(0, -0.02f, 0), V(0.18f, 0.12f, 0.4f));
        b.SetColor(new Color(200, 60, 55)).Box(V(0, -1.35f, 0), V(1.1f, 1.1f, 0.9f));
        b.SetColor(new Color(236, 242, 250)).Box(V(0, -0.78f, 0), V(1.2f, 0.1f, 1.0f));
        b.SetColor(new Color(170, 215, 245)).Box(V(0, -1.2f, 0.46f), V(0.8f, 0.45f, 0.02f));
        b.SetColor(new Color(170, 215, 245)).Box(V(0, -1.2f, -0.46f), V(0.8f, 0.45f, 0.02f));
        b.SetColor(new Color(170, 215, 245)).Box(V(0.56f, -1.2f, 0), V(0.02f, 0.45f, 0.6f));
        b.SetColor(new Color(170, 215, 245)).Box(V(-0.56f, -1.2f, 0), V(0.02f, 0.45f, 0.6f));
        b.SetColor(new Color(150, 40, 40)).Box(V(0, -1.92f, 0), V(1.14f, 0.06f, 0.94f));
        Gondola = b.Build();

        // the bar across the platform while the car is stuck: a striped pole on two posts
        b = new MeshBuilder();
        b.SetColor(dark).Box(V(-0.45f, 0.4f, 0), V(0.1f, 0.8f, 0.1f));
        b.SetColor(dark).Box(V(0.45f, 0.4f, 0), V(0.1f, 0.8f, 0.1f));
        for (int i = 0; i < 4; i++)
            b.SetColor(i % 2 == 0 ? new Color(200, 60, 55) : Color.White).Box(V(-0.36f + i * 0.24f, 0.7f, 0), V(0.24f, 0.1f, 0.08f));
        PlatformBar = b.Build();
    }

    /// <summary>A length of cable between two points, as a prop transform for <see cref="Cube"/>.</summary>
    public static Matrix CableSpan(Vector3 a, Vector3 b)
    {
        var d = b - a;
        float len = d.Length();
        float yaw = MathF.Atan2(d.X, d.Z), pitch = -MathF.Asin(d.Y / len);
        return Matrix.CreateScale(0.05f, 0.05f, len) * Matrix.CreateRotationX(pitch) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation((a + b) / 2);
    }
}
