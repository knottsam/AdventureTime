using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Foxglove Cave grown: Gravelback the great cave snail
    public static RigModel SnailRig;

    public static readonly Color SnailSkin = new(170, 156, 126), SnailSkinDark = new(128, 116, 94), SnailShell = new(138, 130, 122),
        SnailShellDark = new(96, 90, 86), Foxglove = new(196, 92, 168), FoxgloveLight = new(236, 170, 214), SnailGoo = new(156, 206, 112);

    private static void BuildFoxglove()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- the great cave snail (faces +Z): a long soft foot, a round stony shell on its back with a spiral
        // groove, moss and a clump of foxgloves growing out of it, two rings of cracks (shown as bombs split it),
        // and a head with two eye stalks and two little feelers.
        var s = new RigModel();
        s.Add("foot", Part(m =>
        {
            m.SetColor(SnailSkin).Sphere(V(0, 0.16f, 0.05f), V(0.36f, 0.16f, 0.86f), 10, 5);
            m.SetColor(SnailSkinDark).Sphere(V(0, 0.07f, 0.05f), V(0.4f, 0.07f, 0.9f), 10, 3);                    // the frill of its sole
            m.SetColor(SnailSkinDark).Pyramid(V(0, 0.12f, -0.72f), new Vector2(0.2f, 0.12f), V(0, 0.06f, -1.02f));  // the tapering tail
        }), V(0, 0.12f, 0));
        s.Add("shell", Part(m =>
        {
            m.SetColor(SnailShell).Sphere(V(0, 0.68f, -0.18f), V(0.52f, 0.5f, 0.56f), 12, 8);
            m.SetColor(SnailShellDark).Sphere(V(0, 0.66f, -0.18f), V(0.54f, 0.2f, 0.4f), 12, 4);                    // the lip where it meets the foot
            // the spiral groove, a ring of dark stones winding in towards the middle of each flank
            for (int i = 0; i < 30; i++)
            {
                float a = i * 0.42f, r = 0.4f - i * 0.011f, dy = MathF.Sin(a) * r, dz = MathF.Cos(a) * r;
                float x = 0.52f * MathF.Sqrt(MathF.Max(0, 1 - dy * dy / 0.25f - dz * dz / 0.3136f)) - 0.012f; // on the shell's curve
                foreach (float side in new[] { -1f, 1f })
                    m.SetColor(SnailShellDark).Box(V(side * x, 0.68f + dy, -0.18f + dz), V(0.05f, 0.06f, 0.06f), false);
            }
            // moss over the top, and foxgloves growing out of it
            m.SetColor(new Color(98, 132, 72)).Sphere(V(0, 1.1f, -0.2f), V(0.34f, 0.1f, 0.36f), 9, 3);
            foreach (var (x, z, h) in new[] { (-0.1f, -0.1f, 0.46f), (0.12f, -0.28f, 0.36f), (0.02f, -0.36f, 0.28f) })
            {
                m.SetColor(new Color(84, 120, 60)).Cylinder(V(x, 1.12f, z), 0.025f, 0.02f, h, 4);
                for (int b = 0; b < 4; b++)
                    m.SetColor(b % 2 == 0 ? Foxglove : FoxgloveLight).Sphere(V(x + 0.05f * (b % 2 == 0 ? 1 : -1), 1.16f + h * (0.35f + b * 0.17f), z + 0.04f), V(0.055f, 0.07f, 0.055f), 5, 3);
            }
        }), V(0, 0.3f, -0.18f), "foot");
        foreach (var (name, n) in new[] { ("crack1", 0), ("crack2", 1) })
        {
            s.Add(name, Part(m =>
            {
                // a jagged split down the shell's flank: dark stones in a zig-zag, the first on the left, the second on the right
                float side = n == 0 ? -1 : 1;
                for (int i = 0; i < 7; i++)
                {
                    float y = 1.06f - i * 0.1f, z = -0.18f + (i % 2 == 0 ? -0.06f : 0.06f) + (n == 0 ? 0.1f : -0.1f);
                    float x = side * MathF.Sqrt(MathF.Max(0.02f, 1 - MathF.Pow((y - 0.68f) / 0.5f, 2))) * 0.53f;
                    m.SetColor(new Color(40, 34, 34)).Box(V(x, y, z), V(0.05f, 0.11f, 0.05f), false);
                }
            }), V(0, 0.68f, -0.18f), "shell");
        }
        s.Add("head", Part(m =>
        {
            m.SetColor(SnailSkin).Sphere(V(0, 0.36f, 0.86f), V(0.24f, 0.22f, 0.26f), 9, 6);
            m.SetColor(SnailSkinDark).Box(V(0, 0.27f, 1.1f), V(0.18f, 0.03f, 0.03f), false);                       // its mouth
            foreach (float side in new[] { -1f, 1f })
                m.SetColor(SnailSkinDark).Push(Rx(1.0f) * Matrix.CreateTranslation(side * 0.12f, 0.3f, 1.02f)).Cylinder(V(0, 0, 0), 0.035f, 0.025f, 0.16f, 5).Pop(); // little feelers
        }), V(0, 0.3f, 0.6f), "foot");
        foreach (var (name, side) in new[] { ("stalkL", -1f), ("stalkR", 1f) })
        {
            s.Add(name, Part(m =>
            {
                m.SetColor(SnailSkin).Cylinder(V(side * 0.1f, 0.5f, 0.9f), 0.04f, 0.03f, 0.42f, 5);
                m.SetColor(new Color(240, 236, 220)).Sphere(V(side * 0.1f, 0.94f, 0.9f), 0.075f, 6, 4);
                m.SetColor(new Color(30, 26, 28)).Sphere(V(side * 0.1f, 0.95f, 0.96f), 0.04f, 5, 3);
            }), V(side * 0.1f, 0.52f, 0.9f), "head");
        }
        SnailRig = s;
    }
}
