using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // Aerie, the lighthouse isle and the cloud-whale (the Gale Isles' newer ground)
    public static RigModel SpriteRig;
    public static Mesh Lighthouse, LampGlass, LampBeam, LensPiece, AerieHouse, DockPost, Tamsin, Wick, Morrow, CloudBank, CloudWhale,
        WhaleHead, WhaleFluke, WhaleFin, Barnacles, Blowhole, RainCloud;

    public static readonly Color WhaleSkin = new(132, 156, 196);
    public static readonly Color WhaleBelly = new(226, 232, 244);
    public static readonly Color SpriteWhite = new(236, 242, 252);
    public static readonly Color LensBlue = new(180, 230, 255);

    private static void BuildAerie()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a storm sprite (faces +Z): a puff of storm cloud with a cross little face and two wispy arms,
        // riding a whirl of wind (its own part, gone when a gust strips it away)
        var sp = new RigModel();
        var grey = new Color(176, 186, 208);
        sp.Add("body", Part(s =>
        {
            s.SetColor(SpriteWhite).Sphere(V(0, 0, 0), V(0.3f, 0.26f, 0.27f), 10, 6);
            s.SetColor(grey).Sphere(V(-0.2f, 0.1f, -0.06f), 0.17f, 7, 4);
            s.SetColor(grey).Sphere(V(0.2f, 0.12f, -0.04f), 0.16f, 7, 4);
            s.SetColor(SpriteWhite).Sphere(V(0.02f, 0.22f, -0.04f), 0.17f, 7, 4);
            s.SetColor(new Color(60, 70, 100)).Box(V(-0.09f, 0.04f, 0.25f), V(0.06f, 0.08f, 0.04f)); // eyes
            s.SetColor(new Color(60, 70, 100)).Box(V(0.09f, 0.04f, 0.25f), V(0.06f, 0.08f, 0.04f));
            s.SetColor(new Color(60, 70, 100)).Push(Rz(0.4f)).Box(V(-0.1f, 0.13f, 0.25f), V(0.1f, 0.025f, 0.03f)).Pop(); // a cross frown
            s.SetColor(new Color(60, 70, 100)).Push(Rz(-0.4f)).Box(V(0.1f, 0.13f, 0.25f), V(0.1f, 0.025f, 0.03f)).Pop();
            s.SetColor(new Color(250, 210, 90)).Pyramid(V(0, -0.2f, 0.05f), new Vector2(0.08f, 0.05f), V(0.03f, -0.42f, 0.08f)); // a spark of lightning under it
        }), V(0, 0, 0));
        foreach (var (name, x) in new[] { ("armL", -1f), ("armR", 1f) })
            sp.Add(name, Part(s =>
            {
                s.SetColor(SpriteWhite).Sphere(V(x * 0.36f, -0.02f, 0.04f), V(0.11f, 0.07f, 0.08f), 6, 4);
                s.SetColor(grey).Sphere(V(x * 0.46f, 0.02f, 0.06f), 0.06f, 5, 3);
            }), V(x * 0.26f, 0, 0), "body");
        sp.Add("tail", Part(s =>
        {
            s.SetColor(grey).Sphere(V(0, -0.05f, -0.3f), V(0.1f, 0.08f, 0.12f), 6, 4);
            s.SetColor(grey).Sphere(V(0.05f, -0.02f, -0.42f), 0.06f, 5, 3);
        }), V(0, 0, -0.22f), "body");
        sp.Add("whirl", Part(s =>
        {
            // two rings of short wisps running round it, one a little above the other, with gaps between
            foreach (var (r, y, n) in new[] { (0.52f, -0.16f, 14), (0.44f, 0.04f, 12) })
                for (int i = 0; i < n; i++)
                {
                    if (i % 4 == 3) continue;
                    float a = i * MathHelper.TwoPi / n;
                    s.SetColor(i % 2 == 0 ? Color.White : new Color(200, 226, 250))
                        .Push(Ry(-a) * T(MathF.Cos(a) * r, y + MathF.Sin(a * 2) * 0.03f, MathF.Sin(a) * r))
                        .Box(V(0, 0, 0), V(0.035f, 0.03f, r * MathHelper.TwoPi / n * 0.95f)).Pop();
                }
        }), V(0, 0, 0));
        SpriteRig = sp;

        // ---- the lighthouse: a white tower with red bands on a stone foot, the lamp room on top, a door facing +Z
        var b = new MeshBuilder();
        b.SetColor(Pal.Stone).Cylinder(V(0, 0, 0), 1.45f, 1.4f, 0.5f, 12);
        for (int i = 0; i < 4; i++)
        {
            float y0 = 0.5f + i * 0.9f, r0 = 1.2f - i * 0.12f, r1 = 1.2f - (i + 1) * 0.12f;
            b.SetColor(i % 2 == 0 ? new Color(248, 246, 240) : new Color(200, 70, 60)).Cylinder(V(0, y0, 0), r0, r1, 0.9f, 12);
        }
        b.SetColor(new Color(70, 60, 64)).Cylinder(V(0, 4.1f, 0), 0.95f, 0.95f, 0.12f, 12);        // the gallery
        for (int i = 0; i < 12; i++)
        {
            float a = i * MathHelper.TwoPi / 12;
            b.SetColor(new Color(70, 60, 64)).Box(V(MathF.Cos(a) * 0.9f, 4.4f, MathF.Sin(a) * 0.9f), V(0.04f, 0.5f, 0.04f));
        }
        b.SetColor(new Color(70, 60, 64)).Cylinder(V(0, 4.22f, 0), 0.6f, 0.6f, 0.1f, 10);
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathHelper.TwoPi / 6;
            b.SetColor(new Color(70, 60, 64)).Box(V(MathF.Cos(a) * 0.58f, 4.75f, MathF.Sin(a) * 0.58f), V(0.06f, 0.95f, 0.06f));
        }
        b.SetColor(new Color(200, 70, 60)).Cylinder(V(0, 5.2f, 0), 0.75f, 0.05f, 0.6f, 10);       // the cap
        b.SetColor(Pal.Gold).Sphere(V(0, 5.85f, 0), 0.08f, 5, 3);
        b.SetColor(Pal.WoodDark).Box(V(0, 0.55f, 1.2f), V(0.6f, 1.0f, 0.12f));                   // the door
        b.SetColor(Pal.Gold).Sphere(V(0.18f, 0.55f, 1.27f), 0.04f, 4, 3);
        b.SetColor(new Color(80, 120, 170)).Box(V(0, 2.4f, 1.05f), V(0.24f, 0.34f, 0.08f));       // a window
        Lighthouse = b.Build();
        // the lamp's glass (drawn lit or dark) and the beam it throws
        LampGlass = Part(s => s.SetColor(new Color(255, 240, 180)).Sphere(V(0, 0, 0), 0.38f, 9, 6));
        LampBeam = Part(s =>
        {
            s.SetColor(new Color(255, 248, 210)).Pyramid(V(0, 0, 7f), new Vector2(1.4f, 0.6f), V(0, 0, 0.3f));
        });

        // ---- a piece of the lighthouse lens: a curved wedge of pale blue glass in a brass rim
        b = new MeshBuilder();
        b.SetColor(LensBlue).Sphere(V(0, 0, 0), V(0.24f, 0.22f, 0.07f), 8, 5);
        b.SetColor(Color.White).Sphere(V(-0.07f, 0.07f, 0.05f), V(0.06f, 0.05f, 0.02f), 5, 3);
        b.SetColor(Pal.Gold).Box(V(0, -0.2f, 0), V(0.4f, 0.05f, 0.1f));
        b.SetColor(Pal.Gold).Box(V(-0.21f, 0, 0), V(0.04f, 0.36f, 0.1f));
        b.SetColor(Pal.Gold).Box(V(0.21f, 0, 0), V(0.04f, 0.36f, 0.1f));
        LensPiece = b.Build();

        // ---- Aerie: kite-makers' cottages in sailcloth blue, and the dock's mooring posts
        AerieHouse = Recolor(BuildHouse(new Color(90, 150, 210), Canvas), new() { [Pal.WoodDark] = new Color(150, 110, 70) });
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.12f, 0.1f, 0.9f, 6);
        b.SetColor(new Color(220, 200, 150)).Cylinder(V(0, 0.55f, 0), 0.14f, 0.14f, 0.12f, 6);  // rope wound round it
        b.SetColor(Pal.Red).Box(V(0, 0.95f, 0), V(0.18f, 0.1f, 0.04f));
        DockPost = b.Build();

        // ---- the folk: Tamsin the kite-maker and Wick her son (brown hares, like Bryn), and Morrow the old heron who keeps the light
        var hare = new Color(200, 168, 128);
        void HareHead(MeshBuilder hb, float tiltL, float tiltR)
        {
            hb.SetColor(hare).Sphere(V(0, 0.18f, 0), V(0.23f, 0.21f, 0.22f), 10, 6);
            hb.SetColor(Pal.Cream).Sphere(V(0, 0.1f, 0.17f), V(0.1f, 0.07f, 0.07f), 6, 4);
            hb.SetColor(Pal.Pink).Sphere(V(0, 0.14f, 0.23f), 0.03f, 5, 3);
            Eyes(hb, 0.22f, 0.19f, 0.09f);
            foreach (var (x, tilt) in new[] { (-0.09f, tiltL), (0.09f, tiltR) })
            {
                hb.Push(Rz(tilt) * T(x, 0.34f, -0.04f));
                hb.SetColor(hare).Sphere(V(0, 0.26f, 0), V(0.06f, 0.26f, 0.04f), 6, 4);
                hb.SetColor(Pal.Pink).Sphere(V(0, 0.24f, 0.03f), V(0.035f, 0.19f, 0.02f), 5, 3);
                hb.Pop();
            }
        }
        Tamsin = Critter(hare, Pal.Cream, new Color(230, 150, 60), hb =>
        {
            HareHead(hb, 0.1f, -0.15f);
            hb.SetColor(new Color(240, 220, 120)).Box(V(0, 0.32f, 0.02f), V(0.42f, 0.05f, 0.06f)); // a headscarf band
        }, 0.95f, eb =>
        {
            // a half-made kite under one arm, a needle and thread in the other paw
            eb.Push(Ry(0.4f) * Rz(0.6f) * T(-0.36f, 0.42f, 0.12f));
            eb.SetColor(Canvas).Quad(V(0, 0.28f, 0), V(0.18f, 0.04f, 0), V(0, -0.26f, 0), V(-0.18f, 0.04f, 0), Vector3.Backward);
            eb.SetColor(Canvas).Quad(V(0, 0.28f, 0), V(-0.18f, 0.04f, 0), V(0, -0.26f, 0), V(0.18f, 0.04f, 0), Vector3.Forward);
            eb.SetColor(Pal.WoodDark).Box(V(0, 0.01f, 0.01f), V(0.02f, 0.5f, 0.02f));
            eb.Pop();
            eb.SetColor(Pal.Steel).Box(V(0.3f, 0.3f, 0.18f), V(0.02f, 0.14f, 0.02f));
        });
        Wick = Critter(hare, Pal.Cream, new Color(90, 170, 120), hb =>
        {
            HareHead(hb, 0.3f, -0.05f);
            hb.SetColor(SkyBlue).Box(V(-0.09f, 0.3f, 0.2f), V(0.1f, 0.07f, 0.03f));   // goggles pushed up, like Bryn's
            hb.SetColor(SkyBlue).Box(V(0.09f, 0.3f, 0.2f), V(0.1f, 0.07f, 0.03f));
            hb.SetColor(new Color(120, 90, 60)).Box(V(0, 0.3f, 0.12f), V(0.4f, 0.04f, 0.16f));
        }, 0.7f, eb =>
        {
            eb.SetColor(Pal.Red).Push(Rz(0.3f) * T(0.3f, 0.7f, 0.05f));
            eb.Quad(V(0, 0.16f, 0), V(0.1f, 0.02f, 0), V(0, -0.14f, 0), V(-0.1f, 0.02f, 0), Vector3.Backward);
            eb.Quad(V(0, 0.16f, 0), V(-0.1f, 0.02f, 0), V(0, -0.14f, 0), V(0.1f, 0.02f, 0), Vector3.Forward);
            eb.Pop();
        });
        // Morrow: a tall grey heron in an oilskin coat, a long yellow bill, a lamp-keeper's cap
        b = new MeshBuilder();
        var heron = new Color(170, 178, 190);
        var oilskin = new Color(230, 190, 60);
        b.SetColor(new Color(220, 170, 60)).Box(V(-0.08f, 0.2f, 0), V(0.04f, 0.4f, 0.04f));        // thin legs
        b.SetColor(new Color(220, 170, 60)).Box(V(0.08f, 0.2f, 0), V(0.04f, 0.4f, 0.04f));
        b.SetColor(oilskin).Cylinder(V(0, 0.38f, 0), 0.26f, 0.18f, 0.55f, 8);
        b.SetColor(heron).Sphere(V(0, 0.95f, 0.02f), V(0.2f, 0.16f, 0.2f), 8, 5);
        b.SetColor(heron).Push(Rx(-0.25f)).Cylinder(V(0, 1.0f, 0.3f), 0.07f, 0.06f, 0.42f, 6).Pop();          // the long neck
        b.SetColor(Color.White).Sphere(V(0, 1.45f, 0.18f), V(0.12f, 0.11f, 0.13f), 8, 5);
        b.SetColor(Pal.Black).Box(V(-0.07f, 1.48f, 0.26f), V(0.03f, 0.04f, 0.03f));
        b.SetColor(Pal.Black).Box(V(0.07f, 1.48f, 0.26f), V(0.03f, 0.04f, 0.03f));
        b.SetColor(new Color(240, 200, 70)).Pyramid(V(0, 1.43f, 0.28f), new Vector2(0.07f, 0.06f), V(0, 1.38f, 0.62f));   // the bill
        b.SetColor(new Color(40, 50, 80)).Cylinder(V(0, 1.53f, 0.16f), 0.13f, 0.13f, 0.09f, 8);                         // cap
        b.SetColor(new Color(40, 50, 80)).Box(V(0, 1.54f, 0.3f), V(0.18f, 0.03f, 0.1f));
        b.SetColor(Pal.Black).Pyramid(V(0, 1.5f, 0.06f), new Vector2(0.03f, 0.03f), V(0, 1.42f, -0.22f));               // the crest plume
        Morrow = b.Build();

        // ---- a bank of cloud settled in a gap (a gust of the Gale Fan clears it), and the rain cloud over the lake
        CloudBank = Recolor(AshCloud, new() { [new Color(128, 118, 120)] = new Color(236, 242, 252), [new Color(160, 150, 150)] = Color.White });
        b = new MeshBuilder();
        foreach (var (x, y, z, r) in new[] { (0f, 0f, 0f, 0.7f), (-0.7f, -0.1f, 0.1f, 0.5f), (0.7f, -0.05f, -0.1f, 0.55f), (0.2f, 0.35f, 0.1f, 0.45f), (-0.3f, 0.25f, -0.2f, 0.4f) })
            b.SetColor(new Color(206, 214, 232)).Sphere(V(x, y, z), r, 8, 5);
        RainCloud = b.Build();

        // ---- the cloud-whale: a great pale-blue whale of the upper air, cloud trailing from its fins
        b = new MeshBuilder();
        b.SetColor(WhaleSkin).Sphere(V(0, 0, 0), V(2.2f, 1.6f, 6.0f), 14, 8);
        b.SetColor(WhaleBelly).Sphere(V(0, -0.5f, 0.6f), V(1.9f, 1.1f, 5.0f), 12, 6);
        b.SetColor(WhaleSkin).Sphere(V(0, 0.15f, 4.6f), V(2.0f, 1.45f, 2.0f), 12, 7);
        b.SetColor(Pal.Black).Sphere(V(-1.7f, 0.2f, 4.9f), 0.22f, 6, 4);
        b.SetColor(Pal.Black).Sphere(V(1.7f, 0.2f, 4.9f), 0.22f, 6, 4);
        b.SetColor(Color.White).Sphere(V(-1.82f, 0.28f, 5.0f), 0.07f, 4, 3);
        b.SetColor(Color.White).Sphere(V(1.82f, 0.28f, 5.0f), 0.07f, 4, 3);
        for (int i = 0; i < 5; i++) b.SetColor(new Color(170, 186, 214)).Box(V(0, -0.9f, 2.0f + i * 0.6f), V(2.6f, 0.05f, 0.08f)); // belly grooves
        foreach (float x in new[] { -1f, 1f })
            b.SetColor(WhaleSkin).Push(Rz(x * 0.4f) * T(x * 2.4f, -0.4f, 1.8f)).Sphere(V(0, 0, 0), V(1.4f, 0.14f, 0.6f), 8, 4).Pop();
        b.SetColor(WhaleSkin).Push(T(0, 0.1f, -6.2f)).Sphere(V(-1.0f, 0, 0), V(1.3f, 0.14f, 0.55f), 8, 4).Sphere(V(1.0f, 0, 0), V(1.3f, 0.14f, 0.55f), 8, 4).Pop();
        foreach (var (x, y, z, r) in new[] { (-3.4f, -0.5f, 1.2f, 0.6f), (3.4f, -0.5f, 1.2f, 0.6f), (-2.2f, 0.1f, -6.6f, 0.5f), (2.2f, 0.1f, -6.6f, 0.5f), (0f, 0.2f, -7.0f, 0.55f) })
            b.SetColor(Color.White).Sphere(V(x, y, z), r, 7, 4);
        b.SetColor(new Color(100, 120, 160)).Box(V(0, 1.55f, 2.6f), V(0.3f, 0.05f, 0.18f)); // the blowhole
        CloudWhale = b.Build();
        // the parts of it standing out round its back, on its own map: head, flukes, a fin
        b = new MeshBuilder();
        b.SetColor(WhaleSkin).Sphere(V(0, -0.7f, 0), V(2.6f, 1.8f, 3.4f), 12, 7);
        b.SetColor(WhaleBelly).Sphere(V(0, -1.4f, 0.4f), V(2.2f, 1.0f, 2.8f), 10, 5);
        b.SetColor(Pal.Black).Sphere(V(-1.6f, -0.5f, 1.6f), 0.28f, 6, 4);
        b.SetColor(Pal.Black).Sphere(V(1.6f, -0.5f, 1.6f), 0.28f, 6, 4);
        b.SetColor(Color.White).Sphere(V(-1.74f, -0.4f, 1.72f), 0.09f, 4, 3);
        b.SetColor(Color.White).Sphere(V(1.74f, -0.4f, 1.72f), 0.09f, 4, 3);
        b.SetColor(new Color(90, 110, 150)).Push(Ry(0)).Box(V(0, -1.2f, 2.9f), V(2.8f, 0.06f, 0.5f)).Pop();   // the long smile
        WhaleHead = b.Build();
        WhaleFluke = Part(s =>
        {
            s.SetColor(WhaleSkin).Sphere(V(-1.4f, 0, 0), V(1.8f, 0.18f, 0.8f), 9, 4);
            s.SetColor(WhaleSkin).Sphere(V(1.4f, 0, 0), V(1.8f, 0.18f, 0.8f), 9, 4);
            s.SetColor(Color.White).Sphere(V(-2.6f, 0.05f, -0.4f), 0.5f, 6, 4);
            s.SetColor(Color.White).Sphere(V(2.6f, 0.05f, -0.4f), 0.5f, 6, 4);
        });
        WhaleFin = Part(s =>
        {
            s.SetColor(WhaleSkin).Sphere(V(0, 0, 0), V(0.7f, 0.15f, 1.9f), 8, 4);
            s.SetColor(Color.White).Sphere(V(0.2f, -0.05f, 1.7f), 0.45f, 6, 4);
            s.SetColor(Color.White).Sphere(V(-0.1f, 0, 2.2f), 0.35f, 6, 4);
        });
        // barnacles crusting the whale's back, and its blowhole
        Barnacles = Part(s =>
        {
            foreach (var (x, z, r, h) in new[] { (0f, 0f, 0.26f, 0.4f), (-0.24f, 0.18f, 0.18f, 0.3f), (0.22f, -0.16f, 0.2f, 0.32f), (0.1f, 0.26f, 0.14f, 0.24f) })
            {
                s.SetColor(new Color(214, 210, 196)).Cylinder(V(x, 0, z), r, r * 0.6f, h, 7);
                s.SetColor(new Color(90, 96, 110)).Cylinder(V(x, h - 0.01f, z), r * 0.45f, r * 0.45f, 0.02f, 6);
            }
        });
        Blowhole = Part(s =>
        {
            s.SetColor(new Color(110, 130, 170)).Cylinder(V(0, 0, 0), 0.48f, 0.4f, 0.12f, 10);
            s.SetColor(new Color(50, 60, 90)).Cylinder(V(0, 0.12f, 0), 0.26f, 0.26f, 0.01f, 8);
        });
    }
}
