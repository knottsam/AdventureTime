using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // The Gale Isles & the Windmill Spire
    public static Mesh SkySlime, SkyGoblin, SkyArcher, HawkBody, HawkWing, KiteShield, GustSwirl, PinwheelPost, PinwheelSails,
        LeafPile, GaleFan, Galestone, KiteStand, WindmillTower, AutumnTree, AutumnTreeRed, Hare, WindVent, Gear, StormwingBody, StormwingWing, StormwingHead, Feather, KiteToy, SnowDrift;

    public static readonly Color SkyBlue = new(150, 200, 250);
    public static readonly Color Canvas = new(250, 244, 226);

    private static void BuildGale()
    {
        SkySlime = Recolor(Slime, new() { [Pal.Slime] = new Color(236, 240, 255), [new Color(170, 240, 150)] = SkyBlue });
        var skySkin = new Color(240, 200, 110);
        SkyGoblin = Recolor(Goblin, new() { [Pal.Goblin] = skySkin, [Pal.Leaf] = new Color(80, 150, 220), [new Color(130, 90, 60)] = new Color(70, 90, 140) });
        SkyArcher = Recolor(Archer, new() { [new Color(150, 110, 200)] = skySkin, [new Color(60, 90, 60)] = new Color(220, 120, 60), [new Color(80, 110, 70)] = new Color(70, 90, 140) });
        HawkBody = Recolor(BatBody, new() { [new Color(110, 130, 190)] = new Color(150, 100, 60) });
        HawkWing = Recolor(BatWing, new() { [new Color(150, 200, 240)] = new Color(230, 200, 150) });

        // Kite shield: a diamond board facing +Z
        var b = new MeshBuilder();
        b.SetColor(new Color(70, 90, 140));
        b.Quad(V(0, 0.32f, 0), V(0.2f, 0.06f, 0), V(0, -0.3f, 0), V(-0.2f, 0.06f, 0), Vector3.Backward);
        b.Quad(V(0, 0.32f, -0.03f), V(-0.2f, 0.06f, -0.03f), V(0, -0.3f, -0.03f), V(0.2f, 0.06f, -0.03f), Vector3.Forward);
        b.SetColor(Pal.Gold).Box(V(0, 0.02f, 0.01f), V(0.06f, 0.5f, 0.02f));
        b.SetColor(Pal.Gold).Box(V(0, 0.08f, 0.01f), V(0.3f, 0.05f, 0.02f));
        KiteShield = b.Build();

        // Gust swirl: three swept arcs in the XY plane (faces +Z)
        b = new MeshBuilder();
        b.SetColor(new Color(230, 245, 255));
        for (int arc = 0; arc < 3; arc++)
        {
            float a0 = arc * MathHelper.TwoPi / 3;
            for (int i = 0; i < 5; i++)
            {
                float t0 = a0 + i * 0.32f, t1 = t0 + 0.32f;
                float r0 = 0.22f + i * 0.05f, r1 = r0 + 0.05f;
                float w = 0.05f + i * 0.012f;
                var p0 = V(MathF.Cos(t0) * r0, MathF.Sin(t0) * r0, 0);
                var p1 = V(MathF.Cos(t1) * r1, MathF.Sin(t1) * r1, 0);
                var q0 = V(MathF.Cos(t0) * (r0 + w), MathF.Sin(t0) * (r0 + w), 0);
                var q1 = V(MathF.Cos(t1) * (r1 + w), MathF.Sin(t1) * (r1 + w), 0);
                b.Quad(p0, p1, q1, q0, Vector3.Backward);
                b.Quad(p0, q0, q1, p1, Vector3.Forward);
            }
        }
        GustSwirl = b.Build();

        // Pinwheel post: a striped pole with a little cap
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.22f, 0.2f, 0.16f, 8);
        b.SetColor(Canvas).Cylinder(V(0, 0.16f, 0), 0.06f, 0.05f, 0.9f, 6);
        b.SetColor(Pal.Red).Cylinder(V(0, 0.4f, 0), 0.065f, 0.065f, 0.12f, 6);
        b.SetColor(Pal.Red).Cylinder(V(0, 0.7f, 0), 0.06f, 0.06f, 0.12f, 6);
        b.SetColor(Pal.Gold).Sphere(V(0, 1.05f, 0.06f), 0.08f, 6, 4);
        PinwheelPost = b.Build();

        // Pinwheel sails: four bent vanes around +Z
        b = new MeshBuilder();
        var vanes = new[] { Pal.Red, Pal.Gold, SkyBlue, new Color(120, 200, 120) };
        for (int i = 0; i < 4; i++)
        {
            b.Push(Matrix.CreateRotationZ(i * MathHelper.PiOver2));
            b.SetColor(vanes[i]);
            b.TriDir(V(0, 0, 0), V(0.5f, 0.05f, 0), V(0.42f, 0.36f, 0.08f), Vector3.Backward);
            b.TriDir(V(0, 0, 0), V(0.42f, 0.36f, 0.08f), V(0.5f, 0.05f, 0), Vector3.Forward);
            b.Pop();
        }
        b.SetColor(Pal.Gold).Sphere(V(0, 0, 0.03f), 0.07f, 6, 4);
        PinwheelSails = b.Build();

        // Leaf pile: a heap of autumn leaves
        b = new MeshBuilder();
        b.SetColor(new Color(214, 120, 50)).Sphere(V(0, 0.12f, 0), V(0.45f, 0.2f, 0.42f), 8, 5);
        b.SetColor(new Color(236, 170, 60)).Sphere(V(-0.18f, 0.22f, 0.1f), V(0.22f, 0.12f, 0.2f), 6, 4);
        b.SetColor(new Color(190, 70, 50)).Sphere(V(0.2f, 0.2f, -0.08f), V(0.2f, 0.12f, 0.22f), 6, 4);
        b.SetColor(new Color(236, 170, 60)).Sphere(V(0.12f, 0.3f, 0.15f), V(0.1f, 0.06f, 0.1f), 5, 3);
        LeafPile = b.Build();

        // Gale Fan: a folding paper fan on a short handle (blade in the XY plane)
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, -0.08f, 0), V(0.04f, 0.18f, 0.04f));
        for (int i = 0; i < 6; i++)
        {
            float a0 = -0.9f + i * 0.3f, a1 = a0 + 0.3f;
            b.SetColor(i % 2 == 0 ? SkyBlue : Canvas);
            var c0 = V(MathF.Sin(a0) * 0.06f, MathF.Cos(a0) * 0.06f, 0);
            var c1 = V(MathF.Sin(a1) * 0.06f, MathF.Cos(a1) * 0.06f, 0);
            var e0 = V(MathF.Sin(a0) * 0.32f, MathF.Cos(a0) * 0.32f, 0);
            var e1 = V(MathF.Sin(a1) * 0.32f, MathF.Cos(a1) * 0.32f, 0);
            b.Quad(c0, c1, e1, e0, Vector3.Forward);
            b.Quad(c0, e0, e1, c1, Vector3.Backward);
        }
        b.SetColor(Pal.Gold).Sphere(V(0, 0, 0.01f), 0.04f, 6, 4);
        GaleFan = b.Build();

        // Galestone: a pale blue gem ringed by a swirl
        b = new MeshBuilder();
        b.SetColor(new Color(170, 220, 255));
        b.Pyramid(V(0, 0, 0), new Vector2(0.38f, 0.38f), V(0, 0.42f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.38f, 0.38f), V(0, -0.42f, 0));
        b.SetColor(Color.White).Sphere(V(0, 0, 0), 0.17f, 6, 4);
        b.SetColor(Canvas).Push(Matrix.CreateRotationX(MathHelper.PiOver2)).Cylinder(V(0, -0.02f, 0), 0.34f, 0.34f, 0.04f, 10, caps: false).Pop();
        Galestone = b.Build();

        // Kite stand: a pole with a diamond kite tied to it
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.05f, 0.04f, 1.6f, 6);
        b.Push(Matrix.CreateRotationZ(0.3f) * T(0.35f, 1.75f, 0));
        b.SetColor(Color.White);
        b.Quad(V(0, 0.4f, 0), V(0.25f, 0.08f, 0), V(0, -0.38f, 0), V(-0.25f, 0.08f, 0), Vector3.Backward);
        b.Quad(V(0, 0.4f, 0), V(-0.25f, 0.08f, 0), V(0, -0.38f, 0), V(0.25f, 0.08f, 0), Vector3.Forward);
        b.SetColor(Pal.Gold).Box(V(0, 0.01f, 0.01f), V(0.03f, 0.7f, 0.02f));
        b.SetColor(SkyBlue).Box(V(0.02f, -0.5f, 0), V(0.08f, 0.04f, 0.02f));
        b.SetColor(Pal.Gold).Box(V(-0.03f, -0.62f, 0), V(0.08f, 0.04f, 0.02f));
        b.Pop();
        KiteStand = b.Build();

        // Windmill tower: a tall tapering stone mill with a door facing +Z (sails are drawn separately)
        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Cylinder(V(0, 0, 0), 2.6f, 1.9f, 4.4f, 10);
        b.SetColor(Canvas).Cylinder(V(0, 1.4f, 0), 2.38f, 2.32f, 0.3f, 10);
        b.SetColor(Pal.Roof).Cylinder(V(0, 4.4f, 0), 2.15f, 0.0f, 1.6f, 10);
        b.SetColor(Pal.WoodDark).Box(V(0, 0.75f, 2.4f), V(1.1f, 1.5f, 0.5f));
        b.SetColor(Pal.Black).Box(V(0, 0.7f, 2.64f), V(0.8f, 1.3f, 0.05f));
        b.SetColor(Pal.WoodDark).Box(V(0, 4.2f, 1.85f), V(0.4f, 0.4f, 0.4f));
        b.SetColor(SkyBlue).Box(V(-1.0f, 2.6f, 1.95f), V(0.4f, 0.5f, 0.1f));
        b.SetColor(SkyBlue).Box(V(1.0f, 2.6f, 1.95f), V(0.4f, 0.5f, 0.1f));
        WindmillTower = b.Build();

        var orange = new Color(232, 140, 50);
        var orangeLight = new Color(248, 180, 70);
        AutumnTree = Recolor(Tree, new() { [Pal.Leaf] = orange, [Pal.LeafLight] = orangeLight, [Pal.Red] = new Color(200, 80, 50) });

        // Wind vent: a stone bellows housing with a round mouth facing +Z (its sails are drawn separately)
        b = new MeshBuilder();
        b.SetColor(new Color(150, 168, 190)).Box(V(0, 0.5f, 0), V(0.96f, 1.0f, 0.9f));
        b.SetColor(new Color(240, 236, 226)).Box(V(0, 1.04f, 0), V(1.02f, 0.1f, 0.96f));
        b.SetColor(Pal.WoodDark).Push(Matrix.CreateRotationX(MathHelper.PiOver2) * T(0, 0.55f, 0.44f)).Cylinder(V(0, 0, 0), 0.42f, 0.42f, 0.06f, 10).Pop();
        b.SetColor(new Color(40, 50, 70)).Push(Matrix.CreateRotationX(MathHelper.PiOver2) * T(0, 0.55f, 0.47f)).Cylinder(V(0, 0, 0), 0.34f, 0.34f, 0.02f, 10).Pop();
        WindVent = b.Build();

        // Gear: a big wooden cog lying flat, for dungeon decoration
        b = new MeshBuilder();
        b.SetColor(Pal.Wood).Cylinder(V(0, 0, 0), 0.8f, 0.8f, 0.16f, 12);
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0.16f, 0), 0.22f, 0.22f, 0.06f, 8);
        for (int i = 0; i < 10; i++)
        {
            b.Push(Ry(i * MathHelper.TwoPi / 10));
            b.SetColor(Pal.Wood).Box(V(0, 0.08f, 0.9f), V(0.2f, 0.16f, 0.24f));
            b.Pop();
        }
        Gear = b.Build();

        // Stormwing: a great slate-grey storm owl. Body (origin at the feet), head and one wing (the right; mirror for the left)
        var slate = new Color(96, 108, 136);
        var slateDark = new Color(70, 80, 106);
        var pale = new Color(214, 222, 236);
        b = new MeshBuilder();
        b.SetColor(slate).Sphere(V(0, 0.75f, 0), V(0.62f, 0.7f, 0.55f), 12, 7);
        b.SetColor(pale).Sphere(V(0, 0.68f, 0.24f), V(0.42f, 0.52f, 0.34f), 10, 6);
        for (int i = 0; i < 4; i++)
            b.SetColor(slateDark).Box(V(-0.15f + i * 0.1f, 0.55f + (i % 2) * 0.18f, 0.56f), V(0.05f, 0.08f, 0.03f));
        b.SetColor(Pal.Gold);
        foreach (var sx in new[] { -0.2f, 0.2f })
        {
            b.Box(V(sx, 0.06f, 0.1f), V(0.1f, 0.12f, 0.12f));
            b.Pyramid(V(sx - 0.06f, 0.02f, 0.18f), new Vector2(0.04f, 0.04f), V(sx - 0.08f, 0.0f, 0.3f));
            b.Pyramid(V(sx + 0.06f, 0.02f, 0.18f), new Vector2(0.04f, 0.04f), V(sx + 0.08f, 0.0f, 0.3f));
        }
        b.SetColor(slateDark).Pyramid(V(0, 0.3f, -0.4f), new Vector2(0.4f, 0.1f), V(0, 0.05f, -0.8f)); // tail
        StormwingBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(slate).Sphere(V(0, 0.2f, 0), V(0.46f, 0.4f, 0.42f), 12, 7);
        b.SetColor(pale).Sphere(V(0, 0.16f, 0.2f), V(0.36f, 0.3f, 0.24f), 10, 6);
        foreach (var sx in new[] { -0.15f, 0.15f })
        {
            b.SetColor(new Color(255, 214, 70)).Sphere(V(sx, 0.22f, 0.4f), V(0.12f, 0.12f, 0.05f), 8, 5);
            b.SetColor(Pal.Black).Sphere(V(sx, 0.22f, 0.44f), V(0.06f, 0.07f, 0.02f), 6, 4);
            b.SetColor(Color.White).Box(V(sx + 0.03f, 0.26f, 0.46f), V(0.025f, 0.025f, 0.01f));
            // ear tufts
            b.SetColor(slateDark).Pyramid(V(sx * 2.0f, 0.48f, 0), new Vector2(0.14f, 0.1f), V(sx * 2.6f, 0.86f, -0.06f));
        }
        b.SetColor(slateDark).Box(V(0, 0.36f, 0.36f), V(0.42f, 0.06f, 0.06f)); // stern brow
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.12f, 0.42f), new Vector2(0.09f, 0.08f), V(0, 0.0f, 0.54f));
        // a crackle of lightning in the crest
        b.SetColor(new Color(255, 240, 120)).Box(V(0, 0.62f, 0), V(0.05f, 0.18f, 0.05f));
        StormwingHead = b.Build();

        b = new MeshBuilder();
        for (int i = 0; i < 5; i++)
        {
            float x0 = i * 0.32f, x1 = x0 + 0.38f;
            b.SetColor(i % 2 == 0 ? slate : slateDark);
            var a0 = V(x0, 0, -0.25f + i * 0.02f);
            var a1 = V(x1, 0.04f, -0.25f + (i + 1) * 0.02f);
            var c1 = V(x1, 0.04f, 0.32f - i * 0.05f);
            var c0 = V(x0, 0, 0.34f - i * 0.04f);
            b.Quad(a0, a1, c1, c0, Vector3.Up);
            b.Quad(a0, c0, c1, a1, Vector3.Down);
            b.SetColor(pale);
            b.TriDir(V(x0 + 0.1f, 0, -0.25f), V(x0 + 0.3f, 0, -0.25f), V(x0 + 0.24f, 0, -0.55f + i * 0.04f), Vector3.Up);
            b.TriDir(V(x0 + 0.1f, 0, -0.25f), V(x0 + 0.24f, 0, -0.55f + i * 0.04f), V(x0 + 0.3f, 0, -0.25f), Vector3.Down);
        }
        StormwingWing = b.Build();

        // Feather dart: points along +Z
        b = new MeshBuilder();
        b.SetColor(pale);
        b.Quad(V(0, -0.08f, -0.22f), V(0, 0.08f, -0.22f), V(0, 0.05f, 0.18f), V(0, -0.05f, 0.18f), Vector3.Right);
        b.Quad(V(0, -0.08f, -0.22f), V(0, -0.05f, 0.18f), V(0, 0.05f, 0.18f), V(0, 0.08f, -0.22f), Vector3.Left);
        b.SetColor(slateDark).Box(V(0, 0, 0), V(0.025f, 0.025f, 0.5f));
        b.SetColor(new Color(255, 240, 120)).Pyramid(V(0, 0, 0.25f), new Vector2(0.05f, 0.05f), V(0, 0, 0.36f));
        Feather = b.Build();

        // Bryn's prize kite, the Comet: a little diamond kite with a ribbon tail, lying on its side for pickups
        b = new MeshBuilder();
        b.Push(Matrix.CreateRotationX(-0.5f) * Matrix.CreateScale(1.5f));
        b.SetColor(new Color(80, 150, 220));
        b.Quad(V(0, 0.34f, 0), V(0.22f, 0.08f, 0), V(0, -0.3f, 0), V(-0.22f, 0.08f, 0), Vector3.Backward);
        b.Quad(V(0, 0.34f, 0), V(-0.22f, 0.08f, 0), V(0, -0.3f, 0), V(0.22f, 0.08f, 0), Vector3.Forward);
        b.SetColor(Pal.Gold).Box(V(0, 0.02f, 0.01f), V(0.03f, 0.62f, 0.02f));
        b.SetColor(Pal.Gold).Box(V(0, 0.08f, 0.01f), V(0.42f, 0.03f, 0.02f));
        b.SetColor(Color.White).Pyramid(V(0, 0.14f, 0.02f), new Vector2(0.1f, 0.02f), V(0, 0.26f, 0.02f));
        for (int i = 0; i < 3; i++)
            b.SetColor(i % 2 == 0 ? Pal.Red : Pal.Gold).Box(V(0.03f * (i % 2 == 0 ? 1 : -1), -0.38f - i * 0.1f, 0), V(0.09f, 0.04f, 0.02f));
        b.Pop();
        KiteToy = b.Build();

        SnowDrift = Recolor(LeafPile, new() { [new Color(214, 120, 50)] = new Color(236, 244, 252), [new Color(236, 170, 60)] = Color.White, [new Color(190, 70, 50)] = new Color(214, 228, 244) });
        AutumnTreeRed = Recolor(Tree, new() { [Pal.Leaf] = new Color(200, 70, 60), [Pal.LeafLight] = new Color(236, 110, 70), [Pal.Red] = Pal.Gold });

        // Bryn: a hare kite-flyer with a scarf and goggles
        var hare = new Color(210, 180, 140);
        Hare = Critter(hare, Pal.Cream, new Color(80, 150, 220), hb =>
        {
            hb.SetColor(hare).Sphere(V(0, 0.18f, 0), V(0.23f, 0.21f, 0.22f), 10, 6);
            hb.SetColor(Pal.Cream).Sphere(V(0, 0.1f, 0.17f), V(0.1f, 0.07f, 0.07f), 6, 4);
            hb.SetColor(Pal.Pink).Sphere(V(0, 0.14f, 0.23f), 0.03f, 5, 3);
            Eyes(hb, 0.22f, 0.19f, 0.09f);
            hb.SetColor(new Color(120, 90, 60)).Box(V(0, 0.3f, 0.12f), V(0.4f, 0.05f, 0.18f));
            hb.SetColor(SkyBlue).Box(V(-0.09f, 0.33f, 0.21f), V(0.1f, 0.08f, 0.03f));
            hb.SetColor(SkyBlue).Box(V(0.09f, 0.33f, 0.21f), V(0.1f, 0.08f, 0.03f));
            hb.Push(Rz(0.12f) * T(-0.09f, 0.34f, -0.04f));
            hb.SetColor(hare).Sphere(V(0, 0.28f, 0), V(0.06f, 0.28f, 0.04f), 6, 4);
            hb.SetColor(Pal.Pink).Sphere(V(0, 0.28f, 0.03f), V(0.035f, 0.22f, 0.02f), 5, 3);
            hb.Pop();
            hb.Push(Rz(-0.25f) * T(0.09f, 0.34f, -0.04f));
            hb.SetColor(hare).Sphere(V(0, 0.28f, 0), V(0.06f, 0.28f, 0.04f), 6, 4);
            hb.SetColor(Pal.Pink).Sphere(V(0, 0.28f, 0.03f), V(0.035f, 0.22f, 0.02f), 5, 3);
            hb.Pop();
        }, 0.9f, eb =>
        {
            eb.SetColor(Pal.Red).Cylinder(V(0, 0.5f, 0), 0.2f, 0.2f, 0.08f, 8);
            eb.SetColor(Pal.Red).Box(V(-0.12f, 0.38f, -0.2f), V(0.08f, 0.24f, 0.04f));
        });
    }
}
