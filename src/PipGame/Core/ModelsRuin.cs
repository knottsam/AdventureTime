using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // the Sunken Ruin's east wing: sun shutters, their shafts of light, mirrors, the sun crystal, shades, the stone hound,
    // and the map and compass every dungeon can hide
    public static RigModel ShadeRig, HoundRig;
    public static Mesh ShutterFrame, ShutterLeaf, LightShaft, LightPool, MirrorStand, MirrorDisc, SunCrystal, SunBeam, DungeonMap, Compass;

    public static readonly Color ShadeInk = new(46, 34, 68);
    public static readonly Color Sunlight = new(255, 226, 150);

    private static void BuildRuin()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a sun shutter (faces +Z, set on the south face of a north wall): a stone surround round a window,
        // dark until the two wooden leaves swing open; each leaf is drawn hinged at its outer edge
        ShutterFrame = Part(b =>
        {
            var stone = new Color(196, 178, 146);
            b.SetColor(new Color(30, 24, 34)).Box(V(0, 0.78f, 0.01f), V(0.62f, 0.56f, 0.02f));          // the dark window
            b.SetColor(stone).Box(V(0, 1.1f, 0.05f), V(0.92f, 0.12f, 0.1f));                             // lintel
            b.SetColor(stone).Box(V(0, 0.46f, 0.06f), V(0.92f, 0.1f, 0.12f));                            // sill
            b.SetColor(stone).Box(V(-0.38f, 0.78f, 0.05f), V(0.12f, 0.56f, 0.1f));
            b.SetColor(stone).Box(V(0.38f, 0.78f, 0.05f), V(0.12f, 0.56f, 0.1f));
            b.SetColor(Pal.Gold).Pyramid(V(0, 1.16f, 0.06f), new Vector2(0.14f, 0.06f), V(0, 1.26f, 0.06f)); // a little gilt sun on the lintel
        });
        ShutterLeaf = Part(b =>
        {
            // one leaf, its hinge at x = 0, reaching to x = 0.31
            var wood = new Color(120, 86, 58);
            b.SetColor(wood).Box(V(0.155f, 0.78f, 0.1f), V(0.3f, 0.54f, 0.04f));
            b.SetColor(Pal.WoodDark).Box(V(0.155f, 0.66f, 0.125f), V(0.3f, 0.05f, 0.02f));
            b.SetColor(Pal.WoodDark).Box(V(0.155f, 0.9f, 0.125f), V(0.3f, 0.05f, 0.02f));
            b.SetColor(Pal.Gold).Box(V(0.27f, 0.78f, 0.13f), V(0.04f, 0.08f, 0.02f)); // latch
        });

        // ---- a shaft of light: a slanted beam from the window (0.8 up, at z = 0) to a pool on the floor 1.6 out; drawn see-through
        LightShaft = Part(b =>
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                float w = MathHelper.Lerp(0.56f, 1.5f, f), h = MathHelper.Lerp(0.5f, 0.12f, f);
                b.SetColor(Sunlight).Box(V(0, MathHelper.Lerp(0.78f, 0.06f, f), MathHelper.Lerp(0.05f, 1.6f, f)), V(w, h, 0.2f), false);
            }
        });
        LightPool = Part(b => b.SetColor(Sunlight).Cylinder(V(0, 0, 0), 1, 1, 0.02f, 16));

        // ---- a sun mirror: a squat stone stand holding a round bronze mirror that faces +Z
        MirrorStand = Part(b =>
        {
            b.SetColor(new Color(170, 154, 128)).Cylinder(V(0, 0, 0), 0.34f, 0.28f, 0.22f, 8);
            b.SetColor(new Color(150, 134, 112)).Cylinder(V(0, 0.22f, 0), 0.14f, 0.12f, 0.36f, 6);
            b.SetColor(Pal.WoodDark).Box(V(0, 0.62f, -0.06f), V(0.62f, 0.08f, 0.08f));            // the yoke
            b.SetColor(Pal.WoodDark).Box(V(-0.3f, 0.82f, -0.06f), V(0.06f, 0.42f, 0.08f));
            b.SetColor(Pal.WoodDark).Box(V(0.3f, 0.82f, -0.06f), V(0.06f, 0.42f, 0.08f));
        });
        MirrorDisc = Part(b =>
        {
            b.SetColor(new Color(176, 120, 60)).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, -0.04f, -0.86f), 0.3f, 0.3f, 0.06f, 12).Pop();
            b.SetColor(new Color(236, 240, 248)).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, 0.02f, -0.86f), 0.24f, 0.24f, 0.02f, 12).Pop();
            b.SetColor(Color.White).Box(V(-0.08f, 0.94f, 0.045f), V(0.12f, 0.04f, 0.01f)); // a glint
        });
        // the reflected beam, a unit long along +Z from the origin
        SunBeam = Part(b => b.SetColor(Sunlight).Box(V(0, 0, 0.5f), V(0.16f, 0.16f, 1f), false));

        // ---- the sun crystal: a golden-white crystal on a plinth, dull until a beam strikes it
        SunCrystal = Part(b =>
        {
            b.SetColor(new Color(150, 134, 112)).Cylinder(V(0, 0, 0), 0.4f, 0.34f, 0.3f, 8);
            b.SetColor(Pal.Gold).Cylinder(V(0, 0.3f, 0), 0.36f, 0.36f, 0.05f, 8);
            b.SetColor(new Color(250, 236, 190)).Pyramid(V(0, 0.36f, 0), new Vector2(0.34f, 0.34f), V(0, 1.2f, 0));
            b.SetColor(new Color(236, 214, 150)).Pyramid(V(0.16f, 0.34f, 0.08f), new Vector2(0.16f, 0.16f), V(0.26f, 0.8f, 0.12f));
            b.SetColor(new Color(236, 214, 150)).Pyramid(V(-0.15f, 0.34f, -0.06f), new Vector2(0.14f, 0.14f), V(-0.24f, 0.72f, -0.1f));
        });

        // ---- a shade (faces +Z): a hunched wisp of shadow with a hood, two pale eyes, and ragged arms and a trailing tail
        var sh = new RigModel();
        var ink2 = new Color(70, 52, 96);
        sh.Add("body", Part(s =>
        {
            s.SetColor(ShadeInk).Cylinder(V(0, -0.1f, 0), 0.36f, 0.12f, 0.6f, 9);
            s.SetColor(ShadeInk).Sphere(V(0, 0.48f, 0.02f), V(0.26f, 0.25f, 0.25f), 9, 6);           // hood
            s.SetColor(ink2).Sphere(V(0, 0.44f, 0.12f), V(0.18f, 0.17f, 0.15f), 8, 5);               // the face's dark hollow
            s.SetColor(new Color(250, 226, 150)).Sphere(V(-0.07f, 0.46f, 0.25f), V(0.045f, 0.06f, 0.03f), 5, 3);
            s.SetColor(new Color(250, 226, 150)).Sphere(V(0.07f, 0.46f, 0.25f), V(0.045f, 0.06f, 0.03f), 5, 3);
            s.SetColor(ShadeInk).Pyramid(V(0, 0.66f, -0.1f), new Vector2(0.14f, 0.12f), V(0, 0.8f, -0.3f)); // the hood's tip
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathHelper.TwoPi / 6;
                s.SetColor(i % 2 == 0 ? ShadeInk : ink2).Pyramid(V(MathF.Sin(a) * 0.3f, -0.08f, MathF.Cos(a) * 0.3f), new Vector2(0.14f, 0.1f), V(MathF.Sin(a) * 0.42f, -0.3f, MathF.Cos(a) * 0.42f)); // ragged hem
            }
        }), V(0, 0, 0));
        foreach (var (name, x) in new[] { ("armL", -1f), ("armR", 1f) })
            sh.Add(name, Part(s =>
            {
                s.SetColor(ShadeInk).Box(V(x * 0.38f, 0.22f, 0.08f), V(0.24f, 0.1f, 0.12f));
                s.SetColor(ink2).Pyramid(V(x * 0.5f, 0.22f, 0.1f), new Vector2(0.08f, 0.08f), V(x * 0.66f, 0.16f, 0.2f)); // claw
            }), V(x * 0.24f, 0.24f, 0.04f), "body");
        sh.Add("tail", Part(s =>
        {
            s.SetColor(ShadeInk).Sphere(V(0, -0.02f, -0.36f), V(0.16f, 0.1f, 0.18f), 6, 4);
            s.SetColor(ink2).Pyramid(V(0, -0.02f, -0.48f), new Vector2(0.12f, 0.08f), V(0, 0.04f, -0.78f));
        }), V(0, 0, -0.24f), "body");
        ShadeRig = sh;

        // ---- the stone hound: the wolf rig in weathered sandstone, its ruff and claws in moss, its eyes amber
        HoundRig = BuildWolfRig(new Color(176, 160, 132), new Color(146, 130, 108), new Color(118, 150, 88), new Color(255, 180, 70), false);

        // ---- the dungeon map (a rolled chart tied with a ribbon) and the compass (a brass case, its needle red)
        DungeonMap = Part(b =>
        {
            b.SetColor(new Color(236, 220, 180)).Push(Rz(MathHelper.PiOver2)).Cylinder(V(0, -0.32f, 0), 0.12f, 0.12f, 0.64f, 8).Pop();
            b.SetColor(new Color(214, 190, 140)).Push(Rz(MathHelper.PiOver2)).Cylinder(V(0, -0.34f, 0), 0.07f, 0.07f, 0.68f, 6).Pop();
            b.SetColor(new Color(200, 60, 70)).Push(Rz(MathHelper.PiOver2)).Cylinder(V(0, -0.04f, 0), 0.13f, 0.13f, 0.08f, 8).Pop();
        });
        Compass = Part(b =>
        {
            b.SetColor(new Color(200, 150, 70)).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, -0.05f, 0), 0.3f, 0.3f, 0.1f, 14).Pop();
            b.SetColor(new Color(244, 238, 222)).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, 0.05f, 0), 0.24f, 0.24f, 0.01f, 14).Pop();
            b.SetColor(new Color(210, 50, 60)).Pyramid(V(0, 0, 0.07f), new Vector2(0.08f, 0.02f), V(0, 0.2f, 0.07f));
            b.SetColor(new Color(70, 70, 90)).Pyramid(V(0, 0, 0.07f), new Vector2(0.08f, 0.02f), V(0, -0.2f, 0.07f));
            b.SetColor(new Color(200, 150, 70)).Cylinder(V(0, 0.3f, 0), 0.06f, 0.06f, 0.08f, 6);
        });
    }
}
