using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // the Glacier Temple's grown Undercroft: cold braziers a burning arrow lights, frost crystals that refreeze a room,
    // a block of ice that floats as a raft when thawed, and the ice serpent that lives in the lair's pool
    public static Mesh ColdBrazier, FrostCap, FrostCrystal, IceFloe, IceRaft, SerpentFin, SerpentShade;
    public static RigModel SerpentRig;

    public static readonly Color SerpentBack = new(64, 112, 152), SerpentScale = new(112, 166, 196), SerpentBelly = new(214, 232, 236), SerpentCrest = new(222, 244, 255);

    private static void BuildThaw()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a cold brazier: a stone bowl on a short stem, rimed with frost; lit, the usual flame burns in it
        ColdBrazier = Part(b =>
        {
            b.SetColor(Pal.RockDark).Cylinder(V(0, 0, 0), 0.3f, 0.24f, 0.2f, 8);
            b.SetColor(Pal.Rock).Cylinder(V(0, 0.2f, 0), 0.24f, 0.44f, 0.22f, 10);
            b.SetColor(new Color(44, 40, 46)).Cylinder(V(0, 0.41f, 0), 0.38f, 0.38f, 0.01f, 10);   // the dark bowl
            b.SetColor(new Color(120, 96, 80)).Box(V(-0.08f, 0.44f, 0.02f), V(0.42f, 0.06f, 0.09f)); // charred sticks
            b.SetColor(new Color(100, 80, 66)).Push(Ry(1.2f)).Box(V(0, 0.45f, 0), V(0.4f, 0.06f, 0.09f)).Pop();
        });
        FrostCap = Part(b =>
        {
            b.SetColor(new Color(236, 248, 255)).Sphere(V(0, 0.44f, 0), V(0.34f, 0.1f, 0.34f), 9, 4);
            b.SetColor(new Color(200, 232, 250)).Pyramid(V(0.1f, 0.48f, -0.08f), new Vector2(0.08f, 0.08f), V(0.12f, 0.7f, -0.1f));
            b.SetColor(new Color(200, 232, 250)).Pyramid(V(-0.14f, 0.48f, 0.1f), new Vector2(0.06f, 0.06f), V(-0.16f, 0.64f, 0.12f));
        });

        // ---- a frost crystal: a tall pale-blue shard on a stone foot, a smaller one leaning on it
        FrostCrystal = Part(b =>
        {
            b.SetColor(Pal.RockDark).Cylinder(V(0, 0, 0), 0.34f, 0.3f, 0.16f, 8);
            b.SetColor(new Color(170, 220, 250)).Cylinder(V(0, 0.16f, 0), 0.2f, 0.16f, 0.7f, 6);
            b.SetColor(new Color(220, 244, 255)).Pyramid(V(0, 0.86f, 0), new Vector2(0.3f, 0.3f), V(0, 1.3f, 0));
            b.SetColor(new Color(150, 206, 240)).Push(Rz(0.5f) * Matrix.CreateTranslation(0.2f, 0.16f, 0.06f))
                .Cylinder(V(0, 0, 0), 0.1f, 0.06f, 0.42f, 5).Pyramid(V(0, 0.42f, 0), new Vector2(0.14f, 0.14f), V(0, 0.62f, 0)).Pop();
        });

        // ---- a block of ice: as a block on the ice, a clear cube with a frosted top; afloat, the same cube sunk low
        IceFloe = Part(b =>
        {
            b.SetColor(new Color(170, 218, 244)).Box(V(0, 0.42f, 0), V(0.94f, 0.84f, 0.94f));
            b.SetColor(new Color(226, 246, 255)).Box(V(0, 0.85f, 0), V(0.8f, 0.04f, 0.8f));
            b.SetColor(new Color(214, 240, 255)).Box(V(-0.3f, 0.45f, 0.471f), V(0.08f, 0.6f, 0.01f), false);   // glints
            b.SetColor(new Color(214, 240, 255)).Box(V(0.471f, 0.5f, 0.2f), V(0.01f, 0.5f, 0.08f), false);
        });
        IceRaft = Part(b =>
        {
            b.SetColor(new Color(170, 218, 244)).Box(V(0, -0.16f, 0), V(0.96f, 0.36f, 0.96f));
            b.SetColor(new Color(226, 246, 255)).Box(V(0, 0.03f, 0), V(0.84f, 0.02f, 0.84f));
            b.SetColor(new Color(196, 232, 250)).Box(V(0.3f, 0.05f, -0.25f), V(0.2f, 0.02f, 0.14f));
        });

        // ---- the ice serpent (faces +Z): a long neck rearing up out of the water in three bends, a narrow horned head
        // with a frill of ice, and a lower jaw that drops open to breathe frost. Built as a rig.
        var s = new RigModel();
        void Neck(MeshBuilder m, float y0, float len, float r0, float r1)
        {
            m.SetColor(SerpentScale).Cylinder(V(0, y0, 0), r0, r1, len, 9);
            m.SetColor(SerpentBelly).Cylinder(V(0, y0, r0 * 0.45f), r0 * 0.62f, r1 * 0.62f, len, 7);     // the pale throat
            m.SetColor(SerpentBack).Cylinder(V(0, y0, -r0 * 0.4f), r0 * 0.66f, r1 * 0.66f, len, 7);                // a dark stripe down its back
            m.SetColor(SerpentCrest).Pyramid(V(0, y0 + len * 0.45f, -r0 * 0.8f), new Vector2(0.05f, 0.16f), V(0, y0 + len * 0.6f, -r0 - 0.22f)); // a spine of ice
        }
        s.Add("neck0", Part(m => Neck(m, -0.6f, 1.3f, 0.34f, 0.3f)), V(0, 0, 0));
        s.Add("neck1", Part(m => Neck(m, 0.7f, 0.7f, 0.3f, 0.26f)), V(0, 0.7f, 0), "neck0");
        s.Add("neck2", Part(m => Neck(m, 1.4f, 0.6f, 0.26f, 0.23f)), V(0, 1.4f, 0), "neck1");
        s.Add("head", Part(m =>
        {
            m.SetColor(SerpentBack).Sphere(V(0, 2.16f, 0.12f), V(0.38f, 0.3f, 0.5f), 10, 6);
            m.SetColor(SerpentScale).Sphere(V(0, 2.1f, 0.26f), V(0.34f, 0.24f, 0.46f), 10, 6);
            m.SetColor(SerpentScale).Pyramid(V(0, 2.1f, 0.6f), new Vector2(0.42f, 0.28f), V(0, 2.06f, 1.12f));   // the long snout
            m.SetColor(SerpentBelly).Box(V(0, 1.98f, 0.5f), V(0.3f, 0.04f, 0.5f));                                 // the upper lip
            m.SetColor(new Color(150, 240, 255)).Box(V(-0.24f, 2.3f, 0.4f), V(0.09f, 0.09f, 0.12f));              // pale glowing eyes
            m.SetColor(new Color(150, 240, 255)).Box(V(0.24f, 2.3f, 0.4f), V(0.09f, 0.09f, 0.12f));
            foreach (float x in new[] { -1f, 1f })
            {
                m.SetColor(SerpentCrest).Pyramid(V(x * 0.18f, 2.36f, -0.02f), new Vector2(0.11f, 0.13f), V(x * 0.42f, 2.82f, -0.5f)); // horns
                m.SetColor(new Color(176, 222, 246)).Pyramid(V(x * 0.26f, 2.12f, -0.06f), new Vector2(0.04f, 0.2f), V(x * 0.5f, 2.2f, -0.24f)); // the frill
            }
            m.SetColor(Color.White);
            for (int i = 0; i < 3; i++) m.Pyramid(V(-0.12f + i * 0.12f, 1.97f, 0.66f), new Vector2(0.04f, 0.04f), V(-0.12f + i * 0.12f, 1.88f, 0.66f)); // fangs
        }), V(0, 2.0f, 0), "neck2");
        s.Add("jaw", Part(m =>
        {
            m.SetColor(SerpentBelly).Sphere(V(0, 1.93f, 0.34f), V(0.22f, 0.07f, 0.4f), 8, 4);
            m.SetColor(new Color(90, 70, 110)).Box(V(0, 1.97f, 0.36f), V(0.26f, 0.02f, 0.5f));                  // the mouth
        }), V(0, 1.98f, 0.04f), "head");
        SerpentRig = s;

        // under the water: three spines cutting the surface, and the dark shape of it seen through the ice
        SerpentFin = Part(m =>
        {
            for (int i = 0; i < 3; i++)
                m.SetColor(i == 0 ? SerpentCrest : new Color(180, 226, 246)).Pyramid(V(0, -0.05f, -i * 0.55f), new Vector2(0.08f, 0.3f - i * 0.06f), V(0, 0.32f - i * 0.07f, -i * 0.55f - 0.18f));
        });
        SerpentShade = Part(m =>
        {
            m.SetColor(new Color(60, 90, 120)).Sphere(V(0, 0.01f, 0), V(0.4f, 0.01f, 0.6f), 8, 2);
            m.SetColor(new Color(60, 90, 120)).Sphere(V(0.2f, 0.01f, -0.9f), V(0.3f, 0.01f, 0.5f), 8, 2);
            m.SetColor(new Color(60, 90, 120)).Sphere(V(-0.1f, 0.01f, -1.7f), V(0.22f, 0.01f, 0.45f), 8, 2);
        });
    }
}
