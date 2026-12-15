using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // The Mirewood Sanctum's sunken wing: Siltclaw the giant crayfish (the floodgates reuse the burrow's sluice wheel)
    public static RigModel CrayfishRig;
    public static Mesh SealBand;

    public static readonly Color CrayShell = new(168, 72, 50), CrayDark = new(104, 44, 34), CrayBelly = new(230, 176, 124);

    private static void BuildCrayfish()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- the giant crayfish (faces +Z): a ridged shell, eyes on stalks and long feelers, two great claws on
        // jointed arms (each with a pincer that opens), a segmented tail ending in a fan, and four pairs of thin legs.
        var c = new RigModel();
        c.Add("body", Part(m =>
        {
            m.SetColor(CrayShell).Sphere(V(0, 0.32f, 0.1f), V(0.34f, 0.24f, 0.5f), 10, 6);
            m.SetColor(CrayBelly).Sphere(V(0, 0.22f, 0.1f), V(0.28f, 0.12f, 0.44f), 9, 4);
            m.SetColor(CrayDark).Box(V(0, 0.55f, 0.1f), V(0.06f, 0.03f, 0.8f), false);                           // the ridge down its back
            for (int i = 0; i < 3; i++) m.SetColor(CrayDark).Box(V(0, 0.5f, -0.18f + i * 0.2f), V(0.5f, 0.03f, 0.04f), false);
        }), V(0, 0.3f, 0));
        c.Add("head", Part(m =>
        {
            m.SetColor(CrayShell).Sphere(V(0, 0.34f, 0.62f), V(0.24f, 0.16f, 0.2f), 8, 5);
            m.SetColor(CrayShell).Pyramid(V(0, 0.38f, 0.74f), new Vector2(0.14f, 0.1f), V(0, 0.36f, 0.92f));      // the beak of its shell
            foreach (float s in new[] { -1f, 1f })
            {
                m.SetColor(CrayDark).Cylinder(V(s * 0.1f, 0.44f, 0.72f), 0.03f, 0.03f, 0.12f, 5);                   // eye stalks
                m.SetColor(new Color(24, 20, 22)).Sphere(V(s * 0.1f, 0.58f, 0.72f), 0.05f, 6, 4);
                m.SetColor(CrayDark).Push(Rx(1.2f) * Ry(s * 0.35f) * Matrix.CreateTranslation(s * 0.06f, 0.4f, 0.8f))
                    .Cylinder(V(0, 0, 0), 0.015f, 0.008f, 1.1f, 4).Pop();                                               // the long feelers
            }
        }), V(0, 0.34f, 0.5f), "body");
        foreach (var (name, s) in new[] { ("clawL", -1f), ("clawR", 1f) })
        {
            c.Add(name, Part(m =>
            {
                m.SetColor(CrayShell).Push(Ry(s * 0.5f) * Matrix.CreateTranslation(s * 0.28f, 0.3f, 0.5f)).Push(Rx(MathHelper.PiOver2))
                    .Cylinder(V(0, 0, 0), 0.07f, 0.06f, 0.42f, 6).Pop().Pop();                                          // the arm
                m.SetColor(CrayShell).Sphere(V(s * 0.46f, 0.3f, 0.98f), V(0.17f, 0.11f, 0.26f), 8, 5);                 // the claw's fixed jaw
                m.SetColor(CrayDark).Pyramid(V(s * 0.46f, 0.3f, 1.16f), new Vector2(0.14f, 0.1f), V(s * 0.44f, 0.29f, 1.36f));
                for (int i = 0; i < 3; i++) m.SetColor(new Color(236, 214, 170)).Box(V(s * (0.4f + i * 0.03f), 0.4f, 0.9f + i * 0.08f), V(0.03f, 0.03f, 0.03f), false); // knobbles
            }), V(s * 0.24f, 0.3f, 0.46f), "body");
            c.Add(name == "clawL" ? "pinL" : "pinR", Part(m =>
            {
                m.SetColor(CrayShell).Sphere(V(s * 0.6f, 0.3f, 1.1f), V(0.07f, 0.08f, 0.22f), 6, 4);                  // the pincer that opens
                m.SetColor(CrayDark).Pyramid(V(s * 0.6f, 0.3f, 1.24f), new Vector2(0.07f, 0.07f), V(s * 0.56f, 0.3f, 1.38f));
            }), V(s * 0.56f, 0.3f, 0.9f), name);
        }
        c.Add("tail", Part(m =>
        {
            for (int i = 0; i < 4; i++)
            {
                float z = -0.42f - i * 0.17f, w = 0.26f - i * 0.03f;
                m.SetColor(i % 2 == 0 ? CrayShell : new Color(156, 66, 46)).Sphere(V(0, 0.28f - i * 0.02f, z), V(w, 0.12f - i * 0.01f, 0.11f), 8, 4);
            }
            m.SetColor(CrayBelly).Sphere(V(0, 0.2f, -0.62f), V(0.18f, 0.06f, 0.3f), 8, 3);                            // the soft underside
            foreach (float a in new[] { -0.6f, 0f, 0.6f })
                m.SetColor(new Color(150, 62, 44)).Push(Ry(a) * Matrix.CreateTranslation(0, 0.22f, -1.06f))
                    .Sphere(V(0, 0, -0.12f), V(0.08f, 0.03f, 0.16f), 6, 3).Pop();                                         // the fan
        }), V(0, 0.3f, -0.36f), "body");
        c.Add("legs", Part(m =>
        {
            m.SetColor(CrayDark);
            for (int i = 0; i < 4; i++)
                foreach (float s in new[] { -1f, 1f })
                    m.Push(Rz(s * 0.9f) * Matrix.CreateTranslation(s * 0.24f, 0.24f, 0.34f - i * 0.16f)).Cylinder(V(0, -0.36f, 0), 0.02f, 0.025f, 0.36f, 4).Pop();
        }), V(0, 0.24f, 0.1f), "body");
        CrayfishRig = c;

        // ---- a red-painted bar across a floodgate wheel's posts, shown while the gates are shut
        SealBand = Part(b =>
        {
            b.SetColor(new Color(196, 62, 48)).Box(V(0, 0.52f, -0.05f), V(0.86f, 0.12f, 0.16f));
            b.SetColor(new Color(90, 90, 100)).Box(V(0, 0.52f, 0.04f), V(0.14f, 0.16f, 0.04f));
        });
    }
}
