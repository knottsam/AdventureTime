using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // The Windmill Spire's loft: the wind vanes that swing the whole floor's wind, the barred stair, and the great kestrel
    public static Mesh VaneMast, VanePennant, StairBarred;
    public static RigModel KestrelRig;

    public static readonly Color KestrelRust = new(188, 98, 58), KestrelGrey = new(128, 140, 164), KestrelBuff = new(238, 210, 166), KestrelDark = new(62, 46, 44);

    private static void BuildKestrel()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a wind vane: a stone foot, a tall pole with a gilt ball, and (drawn turned to point downwind) a long pennant
        VaneMast = Part(b =>
        {
            b.SetColor(new Color(150, 146, 150)).Cylinder(V(0, 0, 0), 0.42f, 0.36f, 0.24f, 8);
            b.SetColor(new Color(176, 172, 176)).Cylinder(V(0, 0.24f, 0), 0.3f, 0.3f, 0.06f, 8);
            b.SetColor(new Color(132, 92, 60)).Cylinder(V(0, 0.3f, 0), 0.07f, 0.06f, 2.0f, 6);
            b.SetColor(new Color(150, 106, 70)).Box(V(0, 1.2f, 0), V(0.5f, 0.06f, 0.06f));            // a crossbar
            b.SetColor(new Color(240, 200, 96)).Sphere(V(0, 2.36f, 0), 0.11f, 8, 5);                   // the gilt ball
        });
        // the pennant streams along +X from the pole: two colours, tapering, with a swallow-tail
        VanePennant = Part(b =>
        {
            for (int i = 0; i < 5; i++)
            {
                float h = 0.34f - i * 0.05f;
                b.SetColor(i % 2 == 0 ? new Color(206, 72, 60) : new Color(244, 226, 190));
                b.Box(V(0.14f + i * 0.26f, 2.12f - i * 0.03f, 0), V(0.27f, h, 0.04f));
            }
            b.SetColor(new Color(206, 72, 60));
            b.Pyramid(V(1.42f, 2.0f, 0), new Vector2(0.04f, 0.04f), V(1.7f, 2.06f, 0));
            b.Pyramid(V(1.42f, 1.92f, 0), new Vector2(0.04f, 0.04f), V(1.7f, 1.86f, 0));
        });

        // ---- boards nailed across a stair up, its hatch bolted from above
        StairBarred = Part(b =>
        {
            var plank = new Color(140, 100, 66);
            b.SetColor(plank).Push(Rz(0.25f)).Box(V(0, 0.42f, 0.32f), V(1.0f, 0.12f, 0.06f)).Pop();
            b.SetColor(new Color(124, 88, 58)).Push(Rz(-0.2f)).Box(V(0, 0.62f, 0.2f), V(1.0f, 0.12f, 0.06f)).Pop();
            b.SetColor(new Color(90, 90, 100)).Box(V(-0.36f, 0.44f, 0.36f), V(0.05f, 0.05f, 0.03f));
            b.SetColor(new Color(90, 90, 100)).Box(V(0.36f, 0.62f, 0.24f), V(0.05f, 0.05f, 0.03f));
        });

        // ---- the great kestrel (faces +Z): a rust back flecked dark, a buff breast, a blue-grey head and tail with a black
        // band, a dark moustache under each eye and a hooked beak; long pointed wings that beat on pivots at the shoulders.
        var k = new RigModel();
        k.Add("body", Part(m =>
        {
            m.SetColor(KestrelRust).Sphere(V(0, 0, 0), V(0.22f, 0.19f, 0.36f), 10, 6);
            m.SetColor(KestrelBuff).Sphere(V(0, -0.06f, 0.06f), V(0.17f, 0.14f, 0.28f), 9, 5);
            m.SetColor(KestrelDark);
            for (int i = 0; i < 5; i++) m.Box(V((i % 2 == 0 ? -0.08f : 0.08f), 0.18f, -0.18f + i * 0.09f), V(0.06f, 0.03f, 0.04f), false); // flecks on the back
            for (int i = 0; i < 3; i++) m.Box(V((i - 1) * 0.07f, -0.16f, 0.1f + (i % 2) * 0.06f), V(0.04f, 0.02f, 0.03f), false);     // and on the breast
        }), V(0, 0, 0));
        k.Add("head", Part(m =>
        {
            m.SetColor(KestrelGrey).Sphere(V(0, 0.14f, 0.38f), V(0.15f, 0.14f, 0.15f), 9, 5);
            m.SetColor(new Color(246, 240, 228)).Sphere(V(0, 0.08f, 0.46f), V(0.11f, 0.08f, 0.08f), 7, 4);   // a pale throat
            m.SetColor(KestrelDark).Box(V(-0.12f, 0.08f, 0.44f), V(0.03f, 0.1f, 0.04f));                     // the moustache stripes
            m.SetColor(KestrelDark).Box(V(0.12f, 0.08f, 0.44f), V(0.03f, 0.1f, 0.04f));
            m.SetColor(new Color(250, 214, 90)).Box(V(-0.1f, 0.18f, 0.46f), V(0.06f, 0.06f, 0.06f));         // eyes ringed yellow
            m.SetColor(new Color(250, 214, 90)).Box(V(0.1f, 0.18f, 0.46f), V(0.06f, 0.06f, 0.06f));
            m.SetColor(new Color(30, 24, 26)).Box(V(-0.115f, 0.18f, 0.48f), V(0.04f, 0.04f, 0.04f));
            m.SetColor(new Color(30, 24, 26)).Box(V(0.115f, 0.18f, 0.48f), V(0.04f, 0.04f, 0.04f));
            m.SetColor(new Color(250, 210, 90)).Box(V(0, 0.15f, 0.52f), V(0.08f, 0.05f, 0.04f));              // the cere
            m.SetColor(new Color(64, 66, 76)).Pyramid(V(0, 0.12f, 0.53f), new Vector2(0.07f, 0.06f), V(0, 0.05f, 0.62f)); // the hooked beak
        }), V(0, 0.06f, 0.28f), "body");
        foreach (var (name, side) in new[] { ("wingL", -1f), ("wingR", 1f) })
            k.Add(name, Part(m =>
            {
                m.SetColor(KestrelRust).Sphere(V(side * 0.42f, 0.06f, 0), V(0.42f, 0.045f, 0.2f), 10, 4);
                m.SetColor(KestrelDark).Sphere(V(side * 0.86f, 0.05f, -0.08f), V(0.3f, 0.04f, 0.12f), 8, 3);   // the dark flight feathers
                m.SetColor(KestrelBuff).Sphere(V(side * 0.36f, 0.02f, 0.04f), V(0.3f, 0.03f, 0.14f), 8, 3);    // the pale underside
                m.SetColor(KestrelDark);
                for (int i = 0; i < 3; i++) m.Box(V(side * (0.22f + i * 0.14f), 0.1f, -0.02f + (i % 2) * 0.05f), V(0.05f, 0.02f, 0.04f), false);
            }), V(side * 0.14f, 0.06f, 0.06f), "body");
        k.Add("tail", Part(m =>
        {
            m.SetColor(KestrelGrey).Sphere(V(0, 0.02f, -0.54f), V(0.12f, 0.03f, 0.26f), 8, 3);
            m.SetColor(new Color(36, 30, 32)).Box(V(0, 0.03f, -0.7f), V(0.2f, 0.05f, 0.06f));                   // the black band
            m.SetColor(new Color(246, 242, 232)).Box(V(0, 0.03f, -0.76f), V(0.16f, 0.04f, 0.04f));              // and the pale tip
        }), V(0, 0.02f, -0.3f), "body");
        k.Add("legs", Part(m =>
        {
            m.SetColor(new Color(244, 200, 80));
            m.Cylinder(V(-0.07f, -0.3f, 0.06f), 0.03f, 0.03f, 0.16f, 5);
            m.Cylinder(V(0.07f, -0.3f, 0.06f), 0.03f, 0.03f, 0.16f, 5);
            m.SetColor(new Color(40, 36, 38));
            for (int i = -1; i <= 1; i++)
            {
                m.Box(V(-0.07f + i * 0.03f, -0.31f, 0.1f), V(0.02f, 0.02f, 0.07f));
                m.Box(V(0.07f + i * 0.03f, -0.31f, 0.1f), V(0.02f, 0.02f, 0.07f));
            }
        }), V(0, -0.14f, 0.06f), "body");
        KestrelRig = k;
    }
}
