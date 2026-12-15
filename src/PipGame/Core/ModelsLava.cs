using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Ember Keep's lava works: the cooling valves that drain or flood the whole basement, and the magma salamander
    public static Mesh ValvePipe, ValveWheel, SalamanderBack;
    public static RigModel SalamanderRig;

    public static readonly Color MagmaCrust = new(70, 50, 48), MagmaGlow = new(255, 140, 50), MagmaBelly = new(232, 128, 56);

    private static void BuildLava()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a cooling valve: an iron pipe up out of the floor, a flange, and a red wheel on top (spun about Y)
        ValvePipe = Part(b =>
        {
            b.SetColor(Pal.RockDark).Box(V(0, 0.04f, 0), V(0.7f, 0.08f, 0.7f));
            b.SetColor(new Color(92, 88, 96)).Cylinder(V(0, 0.08f, 0), 0.13f, 0.12f, 0.7f, 8);
            b.SetColor(new Color(120, 114, 122)).Cylinder(V(0, 0.4f, 0), 0.2f, 0.2f, 0.08f, 8);       // the flange
            b.SetColor(new Color(92, 88, 96)).Push(Rz(MathHelper.PiOver2) * Matrix.CreateTranslation(0.5f, 0.3f, 0))
                .Cylinder(V(0, 0, 0), 0.09f, 0.09f, 0.5f, 6).Pop();                                         // a pipe off to the side
            b.SetColor(new Color(220, 210, 190)).Cylinder(V(0, 0.56f, 0.14f), 0.08f, 0.08f, 0.02f, 8);  // a gauge
        });
        ValveWheel = Part(b =>
        {
            var red = new Color(196, 62, 44);
            b.SetColor(new Color(120, 114, 122)).Cylinder(V(0, -0.04f, 0), 0.07f, 0.07f, 0.1f, 6);
            for (int i = 0; i < 10; i++)
            {
                float a = i * MathHelper.TwoPi / 10;
                b.SetColor(red).Push(Ry(-a)).Box(V(0.32f, 0, 0), V(0.08f, 0.07f, 0.22f)).Pop();
            }
            for (int i = 0; i < 4; i++) b.SetColor(new Color(160, 50, 38)).Push(Ry(i * MathHelper.PiOver2)).Box(V(0.16f, 0, 0), V(0.3f, 0.05f, 0.05f)).Pop();
            b.SetColor(new Color(232, 196, 120)).Box(V(0.32f, 0.07f, 0), V(0.06f, 0.08f, 0.06f));          // a brass knob to show it turning
        });

        // ---- the magma salamander (faces +Z): a long low body in a shell of cooled crust with lava glowing in its
        // cracks, a broad flat head with a jaw that drops open to spit, four splayed legs and a heavy tail. A rig.
        var s = new RigModel();
        s.Add("body", Part(m =>
        {
            m.SetColor(MagmaCrust).Sphere(V(0, 0.34f, 0), V(0.36f, 0.25f, 0.64f), 10, 6);
            m.SetColor(MagmaBelly).Sphere(V(0, 0.24f, 0.02f), V(0.3f, 0.14f, 0.56f), 9, 4);
            m.SetColor(MagmaGlow);
            for (int i = 0; i < 4; i++) m.Box(V((i % 2 == 0 ? -1 : 1) * 0.12f, 0.57f, -0.36f + i * 0.24f), V(0.22f, 0.03f, 0.05f), false); // cracks of glowing lava
            m.SetColor(new Color(52, 38, 38));
            for (int i = 0; i < 5; i++) m.Pyramid(V(0, 0.54f, -0.44f + i * 0.22f), new Vector2(0.1f, 0.12f), V(0, 0.74f - Math.Abs(i - 2) * 0.04f, -0.5f + i * 0.22f)); // the crest
        }), V(0, 0.3f, 0));
        s.Add("head", Part(m =>
        {
            m.SetColor(MagmaCrust).Sphere(V(0, 0.4f, 0.84f), V(0.28f, 0.17f, 0.32f), 9, 5);
            m.SetColor(MagmaCrust).Pyramid(V(0, 0.38f, 1.02f), new Vector2(0.4f, 0.22f), V(0, 0.34f, 1.24f));
            m.SetColor(new Color(255, 210, 80)).Box(V(-0.16f, 0.54f, 0.86f), V(0.08f, 0.07f, 0.1f));        // eyes like embers
            m.SetColor(new Color(255, 210, 80)).Box(V(0.16f, 0.54f, 0.86f), V(0.08f, 0.07f, 0.1f));
            m.SetColor(MagmaGlow).Box(V(0, 0.56f, 0.72f), V(0.14f, 0.03f, 0.18f), false);
        }), V(0, 0.36f, 0.56f), "body");
        s.Add("jaw", Part(m =>
        {
            m.SetColor(MagmaBelly).Sphere(V(0, 0.3f, 0.86f), V(0.24f, 0.07f, 0.3f), 8, 4);
            m.SetColor(new Color(255, 200, 90)).Box(V(0, 0.34f, 0.88f), V(0.3f, 0.02f, 0.36f));              // the fire in its mouth
        }), V(0, 0.32f, 0.6f), "head");
        s.Add("tail", Part(m =>
        {
            m.SetColor(MagmaCrust).Push(Rx(-MathHelper.PiOver2) * Matrix.CreateTranslation(0, 0.3f, -0.5f)).Cylinder(V(0, 0, 0), 0.22f, 0.04f, 1.1f, 8).Pop();
            m.SetColor(MagmaGlow).Box(V(0, 0.46f, -0.8f), V(0.04f, 0.03f, 0.3f), false);
        }), V(0, 0.3f, -0.5f), "body");
        foreach (var (name, x, z) in new[] { ("legFL", -1f, 1f), ("legFR", 1f, 1f), ("legBL", -1f, -1f), ("legBR", 1f, -1f) })
            s.Add(name, Part(m =>
            {
                m.SetColor(MagmaCrust).Box(V(x * 0.42f, 0.18f, z * 0.36f), V(0.14f, 0.28f, 0.14f));
                m.SetColor(new Color(58, 42, 40)).Box(V(x * 0.5f, 0.03f, z * 0.36f + 0.06f), V(0.2f, 0.06f, 0.22f));
            }), V(x * 0.3f, 0.28f, z * 0.36f), "body");
        SalamanderRig = s;

        // swimming: just its crusted back and its two ember eyes above the lava
        SalamanderBack = Part(m =>
        {
            m.SetColor(MagmaCrust).Sphere(V(0, -0.02f, 0), V(0.32f, 0.12f, 0.6f), 8, 3);
            m.SetColor(new Color(52, 38, 38));
            for (int i = 0; i < 4; i++) m.Pyramid(V(0, 0.06f, -0.36f + i * 0.22f), new Vector2(0.08f, 0.1f), V(0, 0.22f, -0.4f + i * 0.22f));
            m.SetColor(new Color(255, 210, 80)).Box(V(-0.14f, 0.06f, 0.78f), V(0.08f, 0.07f, 0.1f));
            m.SetColor(new Color(255, 210, 80)).Box(V(0.14f, 0.06f, 0.78f), V(0.08f, 0.07f, 0.1f));
        });
    }
}
