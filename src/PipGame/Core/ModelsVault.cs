using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // chapter six: the Vault of Seasons under the Sunken Ruin
    public static Mesh Stairway, SeasonDial, StoneDais, SailPost;

    public static readonly Color VaultGold = new(214, 178, 96);
    public static readonly Color VaultSlate = new(96, 92, 112);

    private static void BuildVault()
    {
        // a stair going down through the floor: a stone kerb round a dark well, the steps fading into the dark.
        // Two tiles square, centred on the origin, descending northwards (-Z).
        var b = new MeshBuilder();
        b.SetColor(new Color(16, 12, 22)).Box(V(0, 0.012f, 0), V(2f, 0.012f, 2f));
        for (int i = 0; i < 4; i++)
        {
            float z = 0.75f - i * 0.42f;
            var c = Color.Lerp(new Color(150, 140, 160), new Color(30, 26, 38), i / 3.5f);
            b.SetColor(c).Box(V(0, 0.03f, z), V(1.7f, 0.02f, 0.3f));
        }
        var kerb = new Color(178, 166, 150);
        b.SetColor(kerb).Box(V(-0.95f, 0.11f, 0), V(0.18f, 0.22f, 2.1f));
        b.SetColor(kerb).Box(V(0.95f, 0.11f, 0), V(0.18f, 0.22f, 2.1f));
        b.SetColor(Color.Lerp(kerb, Color.Black, 0.15f)).Box(V(0, 0.11f, -0.98f), V(2.1f, 0.22f, 0.16f));
        Stairway = b.Build();

        // the great season dial set into the floor of the Dial Hall: a gold ring on slate, four sockets
        // (north spring, east summer, south autumn, west winter) and a hub for the crystal
        b = new MeshBuilder();
        b.SetColor(VaultGold).Cylinder(V(0, 0, 0), 2.3f, 2.3f, 0.03f, 24);
        b.SetColor(VaultSlate).Cylinder(V(0, 0.005f, 0), 2.05f, 2.05f, 0.03f, 24);
        b.SetColor(Color.Lerp(VaultSlate, Color.Black, 0.2f)).Cylinder(V(0, 0.01f, 0), 1.2f, 1.2f, 0.03f, 20);
        b.SetColor(VaultGold).Cylinder(V(0, 0.015f, 0), 0.6f, 0.6f, 0.03f, 16);
        for (int i = 0; i < 4; i++)
        {
            float a = i * MathHelper.PiOver2;
            var p = V(MathF.Sin(a) * 1.62f, 0.01f, -MathF.Cos(a) * 1.62f);
            b.SetColor(VaultGold).Cylinder(p, 0.34f, 0.3f, 0.08f, 10);
            b.SetColor(new Color(40, 34, 50)).Cylinder(p + V(0, 0.02f, 0), 0.24f, 0.24f, 0.07f, 10);
            // a spoke out from the hub to each socket
            b.SetColor(Color.Lerp(VaultGold, VaultSlate, 0.4f)).Push(Matrix.CreateRotationY(-a)).Box(V(0, 0.04f, -0.92f), V(0.1f, 0.02f, 0.62f)).Pop();
        }
        SeasonDial = b.Build();

        // a low stone dais a stone rests on
        b = new MeshBuilder();
        b.SetColor(new Color(170, 160, 176)).Cylinder(V(0, 0, 0), 0.8f, 0.72f, 0.12f, 12);
        b.SetColor(VaultGold).Cylinder(V(0, 0.12f, 0), 0.5f, 0.5f, 0.02f, 12);
        StoneDais = b.Build();

        // the post and hub the great sails turn on (the sails are PinwheelSails, scaled up)
        b = new MeshBuilder();
        b.SetColor(new Color(130, 92, 60)).Box(V(0, 1.05f, 0), V(0.3f, 2.1f, 0.3f));
        b.SetColor(new Color(110, 76, 50)).Box(V(0, 0.1f, 0), V(0.7f, 0.2f, 0.7f));
        b.SetColor(VaultGold).Cylinder(V(0, 1.9f, 0.1f), 0.2f, 0.2f, 0.2f, 10);
        SailPost = b.Build();

        BuildGuardians();
        BuildOrchard();
        BuildSeasonbound();
        BuildCrowSweeper();
    }
}

public static partial class Models
{
    // the vault's four wing guardians (+Z is forward)
    public static Mesh ThornrootBase, ThornrootPetal, ThornrootHeart, SlagHead, SlagHeadCracked, SlagSegment, SlagMound, HollowhatHat;
    public static RigModel HollowhatRig;

    private static void BuildGuardians()
    {
        // Thornroot: a knot of roots and a thick thorny stem; the bud's five petals are drawn one by one so they can open
        var bark = new Color(104, 76, 56);
        var thorn = new Color(220, 210, 170);
        var b = new MeshBuilder();
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathHelper.TwoPi / 6 + 0.3f;
            b.SetColor(Color.Lerp(bark, Color.Black, 0.15f)).Push(Matrix.CreateRotationY(a)).Box(V(0, 0.12f, 0.75f), V(0.26f, 0.22f, 0.9f)).Pop();
        }
        b.SetColor(bark).Cylinder(V(0, 0, 0), 0.55f, 0.35f, 1.3f, 8);
        b.SetColor(new Color(96, 140, 70)).Cylinder(V(0, 1.15f, 0), 0.42f, 0.38f, 0.16f, 8);
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathHelper.TwoPi / 8;
            float y = 0.3f + (i % 3) * 0.3f;
            var p = V(MathF.Sin(a) * 0.48f, y, MathF.Cos(a) * 0.48f);
            b.SetColor(thorn).Pyramid(p, new Vector2(0.1f, 0.1f), p + V(MathF.Sin(a) * 0.3f, 0.08f, MathF.Cos(a) * 0.3f));
        }
        ThornrootBase = b.Build();
        b = new MeshBuilder();
        b.SetColor(new Color(110, 170, 80)).Pyramid(V(0, 0, -0.32f), new Vector2(0.52f, 0.16f), V(0, 1.0f, -0.04f));
        b.SetColor(new Color(220, 120, 160)).Pyramid(V(0, 0.55f, -0.22f), new Vector2(0.28f, 0.08f), V(0, 0.98f, -0.06f));
        b.SetColor(thorn).Pyramid(V(0, 0.45f, -0.3f), new Vector2(0.08f, 0.08f), V(0, 0.55f, -0.55f));
        ThornrootPetal = b.Build();
        b = new MeshBuilder();
        b.SetColor(new Color(255, 170, 200)).Sphere(V(0, 0, 0), 0.32f, 10, 6);
        b.SetColor(new Color(255, 236, 140)).Sphere(V(0, 0.16f, 0.12f), 0.14f, 8, 4);
        ThornrootHeart = b.Build();

        // Slagwyrm: a blunt rock head with glowing seams and a gaping jaw; the same head split open and glowing; a body hump; an ember mound
        var slag = new Color(70, 58, 60);
        var glow = new Color(255, 150, 60);
        foreach (bool cracked in new[] { false, true })
        {
            b = new MeshBuilder();
            b.SetColor(slag).Sphere(V(0, 0.45f, 0), V(0.62f, 0.48f, 0.7f), 10, 6);
            b.SetColor(Color.Lerp(slag, Color.Black, 0.25f)).Box(V(0, 0.15f, 0.35f), V(0.8f, 0.16f, 0.7f));
            b.SetColor(glow).Box(V(0, 0.3f, 0.55f), V(0.7f, 0.08f, 0.4f));
            foreach (float x in new[] { -1f, 1f })
            {
                b.SetColor(new Color(255, 220, 120)).Sphere(V(0.3f * x, 0.68f, 0.5f), 0.08f, 5, 3);
                b.SetColor(Color.Lerp(slag, Color.Black, 0.3f)).Pyramid(V(0.35f * x, 0.8f, -0.1f), new Vector2(0.2f, 0.2f), V(0.5f * x, 1.15f, -0.4f));
            }
            b.SetColor(cracked ? glow : Color.Lerp(glow, slag, 0.55f));
            b.Box(V(0, 0.93f, -0.05f), V(0.08f, 0.04f, 0.9f));
            b.Box(V(-0.3f, 0.75f, 0.1f), V(0.5f, 0.04f, 0.06f));
            if (cracked)
            {
                b.Box(V(0.32f, 0.6f, -0.2f), V(0.06f, 0.5f, 0.06f));
                b.Box(V(-0.4f, 0.45f, -0.3f), V(0.06f, 0.4f, 0.06f));
            }
            if (cracked) SlagHeadCracked = b.Build(); else SlagHead = b.Build();
        }
        b = new MeshBuilder();
        b.SetColor(slag).Sphere(V(0, 0.4f, 0), V(0.5f, 0.42f, 0.5f), 8, 5);
        b.SetColor(Color.Lerp(glow, slag, 0.4f)).Box(V(0, 0.4f, 0), V(1.02f, 0.06f, 0.12f));
        SlagSegment = b.Build();
        b = new MeshBuilder();
        b.SetColor(new Color(90, 70, 66)).Sphere(V(0, 0, 0), V(0.7f, 0.18f, 0.7f), 8, 3);
        b.SetColor(glow).Sphere(V(0.15f, 0.1f, 0.1f), V(0.22f, 0.08f, 0.16f), 6, 3);
        b.SetColor(glow).Sphere(V(-0.25f, 0.08f, -0.2f), V(0.14f, 0.06f, 0.12f), 6, 3);
        SlagMound = b.Build();

        // Old Hollowhat (faces +Z), on the rig: a hollow log body on two straw-bound stick legs, straw arms,
        // a sackcloth head with a face that can go wide-eyed, and its great pointed hat (a part of its own,
        // and the same hat as a loose mesh for when the wind has it)
        void Hat(MeshBuilder hb, float y)
        {
            hb.SetColor(new Color(150, 80, 50)).Cylinder(V(0, y, 0), 0.95f, 0.9f, 0.08f, 14);
            hb.SetColor(new Color(170, 92, 56)).Cylinder(V(0, y + 0.08f, 0), 0.42f, 0.32f, 0.22f, 10);
            hb.SetColor(new Color(240, 190, 80)).Cylinder(V(0, y + 0.08f, 0), 0.44f, 0.44f, 0.1f, 10);
            hb.SetColor(new Color(170, 92, 56)).Pyramid(V(0, y + 0.3f, 0), new Vector2(0.62f, 0.62f), V(0.15f, y + 1.15f, -0.2f));
            hb.SetColor(new Color(232, 118, 62)).Box(V(0.45f, y + 0.13f, 0.3f), V(0.25f, 0.04f, 0.12f));
        }
        Mesh HPart(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }
        var straw = new Color(200, 170, 90);
        var stick = new Color(110, 84, 60);
        var hole = new Color(40, 28, 24);
        var hh = new RigModel();
        hh.Add("body", HPart(s =>
        {
            s.SetColor(new Color(140, 100, 66)).Cylinder(V(0, 0.35f, 0), 0.42f, 0.36f, 0.85f, 9);
            s.SetColor(hole).Cylinder(V(0, 0.55f, 0.32f), 0.15f, 0.15f, 0.3f, 7);                 // the knothole
            s.SetColor(new Color(118, 84, 56)).Cylinder(V(0, 0.78f, 0), 0.43f, 0.43f, 0.06f, 9);   // a band of bark
            s.SetColor(straw).Pyramid(V(-0.2f, 1.18f, 0.05f), new Vector2(0.12f, 0.1f), V(-0.32f, 1.32f, 0.12f)); // straw poking out at the neck
            s.SetColor(straw).Pyramid(V(0.22f, 1.18f, -0.02f), new Vector2(0.12f, 0.1f), V(0.34f, 1.3f, -0.1f));
        }), V(0, 0.4f, 0));
        foreach (var (name, x) in new[] { ("legL", -1f), ("legR", 1f) })
            hh.Add(name, HPart(s =>
            {
                s.SetColor(stick).Box(V(0.15f * x, 0.2f, 0), V(0.08f, 0.44f, 0.08f));
                s.SetColor(straw).Cylinder(V(0.15f * x, 0.24f, 0), 0.07f, 0.07f, 0.06f, 6);        // a binding of straw
                s.SetColor(straw).Pyramid(V(0.15f * x, 0.05f, 0.02f), new Vector2(0.16f, 0.14f), V(0.15f * x, -0.02f, 0.16f)); // a tuft for a foot
            }), V(0.15f * x, 0.42f, 0), "body");
        foreach (var (name, x) in new[] { ("armL", -1f), ("armR", 1f) })
            hh.Add(name, HPart(s =>
            {
                s.SetColor(straw).Box(V(0.62f * x, 1.0f, 0), V(0.55f, 0.1f, 0.1f));
                s.SetColor(stick).Cylinder(V(0.5f * x, 0.96f, 0), 0.065f, 0.065f, 0.08f, 6);       // tied at the elbow
                s.SetColor(straw).Pyramid(V(0.88f * x, 1.0f, 0), new Vector2(0.14f, 0.14f), V(1.12f * x, 0.92f, 0.06f));
                s.SetColor(straw).Pyramid(V(0.88f * x, 1.0f, 0), new Vector2(0.1f, 0.1f), V(1.08f * x, 1.1f, -0.04f));
            }), V(0.34f * x, 1.0f, 0), "body");
        hh.Add("acorn", HPart(s =>
        {
            // the acorn it holds up before a volley
            s.SetColor(new Color(150, 96, 48)).Sphere(V(1.06f, 1.02f, 0.06f), V(0.12f, 0.15f, 0.12f), 7, 5);
            s.SetColor(new Color(96, 70, 44)).Sphere(V(1.06f, 1.12f, 0.06f), V(0.13f, 0.07f, 0.13f), 7, 3);
            s.SetColor(new Color(96, 70, 44)).Box(V(1.06f, 1.21f, 0.06f), V(0.03f, 0.07f, 0.03f));
        }), V(1.06f, 1.02f, 0.06f), "armR");
        hh.Add("head", HPart(s =>
        {
            s.SetColor(new Color(210, 186, 140)).Sphere(V(0, 1.3f, 0), V(0.34f, 0.32f, 0.32f), 9, 5);
            s.SetColor(new Color(170, 140, 96)).Box(V(0, 1.12f, 0), V(0.3f, 0.06f, 0.3f));          // tied off at the neck
            s.SetColor(new Color(150, 120, 84)).Box(V(0.22f, 1.42f, 0.24f), V(0.02f, 0.12f, 0.02f)); // a stitched patch
            s.SetColor(new Color(150, 120, 84)).Box(V(0.22f, 1.42f, 0.24f), V(0.12f, 0.02f, 0.02f));
        }), V(0, 1.12f, 0), "body");
        hh.Add("eyes", HPart(s =>
        {
            s.SetColor(hole).Box(V(-0.12f, 1.36f, 0.3f), V(0.1f, 0.1f, 0.04f));
            s.SetColor(hole).Box(V(0.12f, 1.36f, 0.3f), V(0.1f, 0.1f, 0.04f));
        }), V(0, 1.36f, 0.3f), "head");
        hh.Add("mouth", HPart(s => s.SetColor(hole).Box(V(0, 1.18f, 0.3f), V(0.24f, 0.05f, 0.04f))), V(0, 1.18f, 0.3f), "head");
        hh.Add("hat", HPart(s => Hat(s, 1.55f)), V(0, 1.55f, 0), "head");
        HollowhatRig = hh;
        HollowhatHat = HPart(s => Hat(s, 0));

        BuildRimefang();
    }

    /// <summary>
    /// Rimefang: a great white wolf with an icy blue ruff, built as a rig so it can trot, crouch,
    /// lunge, skid and sprawl. Lean and long in the body, on long legs, with a long snout, tall ears
    /// and a big bushy tail. Every part is built where it sits in the standing pose.
    /// </summary>
    public static RigModel RimefangRig;

    private static void BuildRimefang() => RimefangRig = BuildWolfRig(new Color(236, 240, 248), new Color(206, 216, 232), new Color(150, 200, 250), new Color(120, 200, 255), true);

    /// <summary>
    /// A wolf rig: Rimefang (with its icy ruff and hackles), or a smaller snow wolf of Frostpeak (a shaggy ruff of
    /// its own fur), drawn scaled down. Both have the same parts in the same order, so they share poses.
    /// </summary>
    private static RigModel BuildWolfRig(Color fur, Color shade, Color ice, Color eye, bool icy)
    {
        var rig = new RigModel();
        Mesh M(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        rig.Add("body", M(b =>
        {
            b.SetColor(fur).Sphere(V(0, 1.02f, 0.28f), V(0.36f, 0.38f, 0.5f), 10, 6);  // deep chest
            b.SetColor(fur).Sphere(V(0, 1.06f, -0.38f), V(0.28f, 0.29f, 0.5f), 10, 6); // lean loins
            b.SetColor(shade).Sphere(V(0, 0.86f, -0.05f), V(0.24f, 0.18f, 0.5f), 8, 4); // belly
            for (int i = 0; i < 7; i++)
            {
                // the icy ruff round the neck
                float a = -1.2f + i * 0.4f;
                var p = V(MathF.Sin(a) * 0.36f, 1.12f + MathF.Cos(a) * 0.2f, 0.5f);
                if (icy) b.SetColor(ice).Pyramid(p, new Vector2(0.15f, 0.15f), p + V(MathF.Sin(a) * 0.22f, 0.24f, -0.28f));
                else b.SetColor(ice).Sphere(p + V(MathF.Sin(a) * 0.06f, 0.04f, -0.06f), V(0.13f, 0.14f, 0.13f), 6, 4); // a shaggy ruff
            }
            for (int i = 0; i < (icy ? 3 : 0); i++)
            {
                // frost hackles down the spine
                var p = V(0, 1.3f - i * 0.03f, 0.05f - i * 0.28f);
                b.SetColor(ice).Pyramid(p, new Vector2(0.1f, 0.14f), p + V(0, 0.2f - i * 0.04f, -0.18f));
            }
        }), V(0, 1.0f, 0));

        rig.Add("head", M(b =>
        {
            b.SetColor(fur).Sphere(V(0, 1.26f, 0.68f), V(0.22f, 0.26f, 0.24f), 8, 5);  // neck
            b.SetColor(fur).Sphere(V(0, 1.42f, 0.92f), V(0.25f, 0.23f, 0.26f), 8, 5);  // skull
            b.SetColor(fur).Sphere(V(-0.17f, 1.34f, 0.9f), V(0.1f, 0.12f, 0.12f), 6, 4); // cheek fluff
            b.SetColor(fur).Sphere(V(0.17f, 1.34f, 0.9f), V(0.1f, 0.12f, 0.12f), 6, 4);
            b.SetColor(Color.Lerp(fur, ice, 0.25f)).Box(V(0, 1.37f, 1.22f), V(0.2f, 0.15f, 0.42f)); // long snout
            b.SetColor(fur).Box(V(0, 1.45f, 1.08f), V(0.16f, 0.06f, 0.2f));                        // the bridge of the nose
            b.SetColor(Pal.Black).Box(V(0, 1.41f, 1.44f), V(0.11f, 0.08f, 0.05f));
            b.SetColor(eye).Sphere(V(-0.13f, 1.49f, 1.1f), 0.05f, 4, 3);
            b.SetColor(eye).Sphere(V(0.13f, 1.49f, 1.1f), 0.05f, 4, 3);
            b.SetColor(Pal.Black).Box(V(-0.13f, 1.55f, 1.1f), V(0.1f, 0.025f, 0.05f)); // brows
            b.SetColor(Pal.Black).Box(V(0.13f, 1.55f, 1.1f), V(0.1f, 0.025f, 0.05f));
        }), V(0, 1.2f, 0.6f), "body");

        rig.Add("jaw", M(b =>
        {
            b.SetColor(shade).Box(V(0, 1.26f, 1.18f), V(0.16f, 0.07f, 0.36f));
            b.SetColor(new Color(170, 60, 70)).Box(V(0, 1.3f, 1.16f), V(0.12f, 0.02f, 0.28f)); // mouth
            foreach (float x in new[] { -0.05f, 0.05f })
                b.SetColor(Color.White).Pyramid(V(x, 1.3f, 1.3f), new Vector2(0.03f, 0.03f), V(x, 1.36f, 1.3f)); // fangs
        }), V(0, 1.3f, 1.02f), "head");

        foreach (var (name, x) in new[] { ("earL", -0.13f), ("earR", 0.13f) })
            rig.Add(name, M(b =>
            {
                b.SetColor(fur).Pyramid(V(x, 1.58f, 0.86f), new Vector2(0.15f, 0.09f), V(x * 1.3f, 1.95f, 0.82f));
                b.SetColor(ice).Pyramid(V(x, 1.6f, 0.9f), new Vector2(0.08f, 0.02f), V(x * 1.25f, 1.84f, 0.87f));
            }), V(x, 1.6f, 0.86f), "head");

        foreach (var (name, x, z, hind) in new[] { ("fl", -0.21f, 0.42f, false), ("fr", 0.21f, 0.42f, false), ("hl", -0.2f, -0.55f, true), ("hr", 0.2f, -0.55f, true) })
        {
            float top = hind ? 0.98f : 1.0f;
            rig.Add(name + "_up", M(b =>
            {
                if (hind) b.SetColor(fur).Sphere(V(x, 0.82f, z + 0.03f), V(0.15f, 0.26f, 0.21f), 8, 5); // haunch
                b.SetColor(fur).Box(V(x, (top + 0.5f) / 2, z), V(0.17f, top - 0.5f, 0.2f));
            }), V(x, top, z), "body");
            rig.Add(name + "_lo", M(b =>
            {
                b.SetColor(fur).Box(V(x, 0.29f, z), V(0.12f, 0.44f, 0.13f));
                b.SetColor(shade).Box(V(x, 0.05f, z + 0.05f), V(0.17f, 0.1f, 0.24f)); // paw
                foreach (float cx in new[] { -0.05f, 0f, 0.05f })
                    b.SetColor(ice).Box(V(x + cx, 0.03f, z + 0.18f), V(0.03f, 0.04f, 0.05f)); // claws
            }), V(x, 0.5f, z), name + "_up");
        }

        rig.Add("tail", M(b =>
        {
            b.SetColor(fur).Sphere(V(0, 1.08f, -1.02f), V(0.16f, 0.16f, 0.3f), 8, 5);
            b.SetColor(fur).Sphere(V(0, 0.98f, -1.32f), V(0.21f, 0.21f, 0.32f), 8, 5);
            b.SetColor(ice).Sphere(V(0, 0.9f, -1.62f), V(0.13f, 0.13f, 0.15f), 6, 4);
        }), V(0, 1.12f, -0.8f), "body");

        return rig;
    }
}

public static partial class Models
{
    // the Sleeping Orchard's trees: a gnarled trunk and bare branches; a white canopy (tinted by the season); the great tree's golden fruit
    public static Mesh OrchardTrunk, OrchardCanopy, OrchardFruit;

    private static void BuildOrchard()
    {
        var wood = new Color(110, 84, 66);
        var b = new MeshBuilder();
        b.SetColor(wood).Cylinder(V(0, 0, 0), 0.22f, 0.16f, 1.2f, 7);
        foreach (var (a, tilt) in new[] { (0.3f, 0.7f), (2.4f, 0.6f), (4.3f, 0.8f) })
            b.SetColor(Color.Lerp(wood, Color.Black, 0.1f)).Push(Matrix.CreateRotationX(tilt) * Matrix.CreateRotationY(a) * Matrix.CreateTranslation(0, 1.05f, 0)).Cylinder(V(0, 0, 0), 0.09f, 0.05f, 0.6f, 5).Pop();
        OrchardTrunk = b.Build();
        b = new MeshBuilder();
        b.SetColor(Color.White).Sphere(V(0, 1.55f, 0), V(0.75f, 0.5f, 0.75f), 10, 5);
        b.SetColor(Color.White).Sphere(V(0.4f, 1.4f, 0.25f), V(0.42f, 0.36f, 0.42f), 8, 4);
        b.SetColor(Color.White).Sphere(V(-0.35f, 1.45f, -0.3f), V(0.45f, 0.36f, 0.42f), 8, 4);
        OrchardCanopy = b.Build();
        b = new MeshBuilder();
        foreach (var (x, y, z) in new[] { (0.5f, 1.25f, 0.5f), (-0.55f, 1.3f, 0.35f), (0.1f, 1.2f, 0.7f) })
            b.SetColor(new Color(255, 196, 70)).Sphere(V(x, y, z), 0.11f, 6, 4);
        OrchardFruit = b.Build();
    }
}

public static partial class Models
{
    // Corvin, Seasonbound: his water orbs in the tide phase, a white ward shard (tinted by the season) and an empty stone socket
    public static Mesh WaterOrb, WardShard, CoreSocket;

    private static void BuildSeasonbound()
    {
        var b = new MeshBuilder();
        b.SetColor(new Color(90, 160, 230)).Sphere(V(0, 0, 0), 0.3f, 8, 5);
        b.SetColor(new Color(190, 230, 255)).Sphere(V(0.06f, 0.08f, 0.08f), 0.15f, 6, 4);
        b.SetColor(new Color(120, 190, 240)).Push(Matrix.CreateRotationX(-0.6f)).Cylinder(V(0, 0.12f, 0), 0.16f, 0, 0.32f, 6).Pop();
        WaterOrb = b.Build();
        b = new MeshBuilder();
        b.SetColor(Color.White).Pyramid(V(0, 0, 0), new Vector2(0.14f, 0.14f), V(0, 0.32f, 0));
        b.SetColor(Color.White).Pyramid(V(0, 0, 0), new Vector2(0.14f, 0.14f), V(0, -0.2f, 0));
        WardShard = b.Build();
        b = new MeshBuilder();
        b.SetColor(new Color(150, 142, 160)).Cylinder(V(0, 0, 0), 0.34f, 0.3f, 0.36f, 8);
        b.SetColor(VaultGold).Cylinder(V(0, 0.36f, 0), 0.36f, 0.36f, 0.05f, 8);
        b.SetColor(new Color(40, 34, 50)).Cylinder(V(0, 0.41f, 0), 0.2f, 0.2f, 0.01f, 8);
        CoreSocket = b.Build();
    }
}

public static partial class Models
{
    // Corvin after the game: a small crow (his eyes no longer red) leaning on a broom, for Bramblewick's square
    public static Mesh CrowSweeper;

    private static void BuildCrowSweeper()
    {
        var cloak = new Color(70, 40, 90);
        var cloakDark = new Color(50, 28, 66);
        var feather = new Color(40, 36, 50);
        var b = new MeshBuilder();
        b.Push(Matrix.CreateScale(0.6f));
        b.SetColor(cloak).Cylinder(V(0, 0, 0), 0.48f, 0.2f, 1.0f, 9);
        b.SetColor(cloakDark).Cylinder(V(0, 0, 0), 0.5f, 0.46f, 0.12f, 9);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.55f, 0), 0.32f, 0.3f, 0.06f, 9);
        b.SetColor(feather).Sphere(V(0.36f, 0.62f, 0), V(0.12f, 0.3f, 0.2f), 6, 4); // folded wings
        b.SetColor(feather).Sphere(V(-0.36f, 0.62f, 0), V(0.12f, 0.3f, 0.2f), 6, 4);
        b.Push(Matrix.CreateRotationX(0.2f) * Matrix.CreateTranslation(0, 1.08f, 0.04f)); // head a little bowed
        b.SetColor(feather).Sphere(V(0, 0.18f, 0), V(0.24f, 0.22f, 0.24f), 9, 6);
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.14f, 0.18f), new Vector2(0.12f, 0.1f), V(0, 0.08f, 0.45f));
        b.SetColor(new Color(30, 24, 36)).Box(V(-0.1f, 0.24f, 0.2f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(new Color(30, 24, 36)).Box(V(0.1f, 0.24f, 0.2f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(cloakDark).Cylinder(V(0, 0.34f, 0), 0.42f, 0.4f, 0.05f, 10);
        b.SetColor(cloak).Push(Matrix.CreateRotationX(-0.25f) * Matrix.CreateTranslation(0, 0.36f, -0.02f)).Cylinder(V(0, 0, 0), 0.22f, 0.0f, 0.6f, 8).Pop();
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.38f, 0), 0.23f, 0.22f, 0.05f, 8);
        b.Pop();
        b.Pop();
        // the broom, held out in front and to the side
        b.Push(Matrix.CreateRotationZ(-0.35f) * Matrix.CreateRotationX(0.3f) * Matrix.CreateTranslation(0.3f, 0, 0.32f));
        b.SetColor(new Color(150, 110, 70)).Cylinder(V(0, 0.12f, 0), 0.03f, 0.03f, 0.85f, 6);
        b.SetColor(new Color(214, 184, 110)).Cylinder(V(0, 0, 0), 0.13f, 0.05f, 0.2f, 7);
        b.Pop();
        CrowSweeper = b.Build();
    }
}
