using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // chapter five: swimming, the flood, the Mirewood Sanctum
    public static Mesh SwimRing, Flippers, Tidestone, SanctumFront;

    public static readonly Color MireStone = new(116, 134, 120);
    public static readonly Color MireStoneDark = new(84, 100, 90);
    public static readonly Color MireMoss = new(96, 150, 84);
    public static readonly Color TideBlue = new(90, 190, 210);

    private static void BuildMire()
    {
        // a ring of foam round a swimmer
        var b = new MeshBuilder();
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathHelper.TwoPi / 10;
            b.SetColor(i % 2 == 0 ? new Color(236, 246, 255) : new Color(200, 228, 246));
            b.Sphere(V(MathF.Cos(a) * 0.42f, 0, MathF.Sin(a) * 0.42f), V(0.12f, 0.03f, 0.08f), 5, 2);
        }
        SwimRing = b.Build();

        // Ottilie's spare flippers: two webbed green feet, side by side, toes forward (+Z)
        b = new MeshBuilder();
        foreach (float x in new[] { -0.13f, 0.13f })
        {
            b.SetColor(new Color(70, 170, 120)).Box(V(x, 0.02f, 0.04f), V(0.16f, 0.04f, 0.34f));
            b.SetColor(new Color(90, 200, 140)).Pyramid(V(x, 0.02f, 0.2f), new Vector2(0.2f, 0.04f), V(x, 0.02f, 0.34f));
            b.SetColor(new Color(50, 130, 96)).Box(V(x, 0.07f, -0.06f), V(0.12f, 0.08f, 0.12f));
        }
        Flippers = b.Build();

        // the Tidestone: a sea-green teardrop with a swirl of pale blue
        b = new MeshBuilder();
        b.SetColor(TideBlue).Sphere(V(0, 0.18f, 0), V(0.2f, 0.22f, 0.2f), 10, 6);
        b.SetColor(TideBlue).Pyramid(V(0, 0.34f, 0), new Vector2(0.18f, 0.18f), V(0, 0.56f, 0));
        b.SetColor(new Color(210, 245, 250)).Sphere(V(-0.07f, 0.24f, 0.14f), V(0.05f, 0.08f, 0.04f), 5, 3);
        b.SetColor(new Color(40, 120, 150)).Sphere(V(0.06f, 0.1f, 0.15f), V(0.06f, 0.04f, 0.04f), 5, 3);
        Tidestone = b.Build();

        // the Mirewood Sanctum's front: a mossy stone shrine four tiles wide and five deep, risen
        // from the marsh, with a dark doorway in the middle of the south face. Origin at its centre.
        b = new MeshBuilder();
        b.SetColor(MireStone).Box(V(0, 0.95f, -0.3f), V(4f, 1.9f, 4.4f));
        b.SetColor(MireStoneDark).Box(V(0, 0.175f, -0.3f), V(4.2f, 0.35f, 4.6f));
        b.SetColor(MireMoss).Box(V(0, 2.02f, -0.3f), V(4.3f, 0.25f, 4.7f));
        b.SetColor(MireStone).Pyramid(V(0, 2.15f, -0.3f), new Vector2(3.6f, 3.9f), V(0, 3.4f, -0.3f));
        b.SetColor(MireMoss).Pyramid(V(0, 2.9f, -0.3f), new Vector2(1.3f, 1.4f), V(0, 3.45f, -0.3f));
        // columns either side of the door, and the door itself
        foreach (float x in new[] { -1.25f, 1.25f })
        {
            b.SetColor(MireStoneDark).Cylinder(V(x, 0, 2.0f), 0.26f, 0.22f, 2.1f, 8);
            b.SetColor(MireMoss).Box(V(x, 2.14f, 2.0f), V(0.6f, 0.18f, 0.6f));
        }
        b.SetColor(new Color(30, 40, 40)).Box(V(0, 0.725f, 1.92f), V(1.7f, 1.45f, 0.06f));
        b.SetColor(MireStoneDark).Box(V(0, 1.59f, 1.96f), V(2.1f, 0.28f, 0.14f));
        b.SetColor(TideBlue).Sphere(V(0, 1.85f, 2.05f), V(0.16f, 0.16f, 0.06f), 8, 4);
        // drips of weed down the walls
        foreach (var (x, h) in new[] { (-1.85f, 0.9f), (-1.65f, 0.4f), (1.85f, 1.1f), (1.65f, 0.55f) })
            b.SetColor(MireMoss).Box(V(x, 1.9f - h / 2, 1.92f), V(0.16f, h, 0.05f));
        SanctumFront = b.Build();

        BuildMireFoes();
    }

    public static Mesh TideBase, TideGem, MudCrab, Pike, PikeFin, Snapjaw, SnapjawFlipped, DredgeHead, DredgeSegment, DredgeTail;

    private static void BuildMireFoes()
    {
        // a tide crystal: a carved stone post with a long crystal on top (the crystal is tinted by the water level)
        var b = new MeshBuilder();
        b.SetColor(MireStoneDark).Cylinder(V(0, 0, 0), 0.36f, 0.3f, 0.5f, 8);
        b.SetColor(MireMoss).Cylinder(V(0, 0.5f, 0), 0.32f, 0.3f, 0.06f, 8);
        b.SetColor(MireStone).Cylinder(V(0, 0.56f, 0), 0.22f, 0.16f, 0.12f, 6);
        TideBase = b.Build();
        b = new MeshBuilder();
        b.SetColor(Color.White).Pyramid(V(0, 0.95f, 0), new Vector2(0.28f, 0.28f), V(0, 0.68f, 0));
        b.SetColor(Color.White).Pyramid(V(0, 0.95f, 0), new Vector2(0.28f, 0.28f), V(0, 1.45f, 0));
        TideGem = b.Build();

        // a mud crab: a wide brown shell, stalk eyes and two big claws, scuttling sideways
        var shell = new Color(150, 100, 70);
        b = new MeshBuilder();
        b.SetColor(shell).Sphere(V(0, 0.24f, 0), V(0.36f, 0.16f, 0.28f), 10, 5);
        b.SetColor(new Color(190, 140, 96)).Sphere(V(0, 0.18f, 0.06f), V(0.3f, 0.08f, 0.22f), 8, 3);
        foreach (float x in new[] { -1f, 1f })
        {
            b.SetColor(shell).Cylinder(V(0.1f * x, 0.32f, 0.18f), 0.025f, 0.02f, 0.16f, 4);
            b.SetColor(Pal.Black).Sphere(V(0.1f * x, 0.5f, 0.18f), 0.045f, 5, 3);
            b.SetColor(new Color(200, 110, 80)).Sphere(V(0.42f * x, 0.22f, 0.26f), V(0.13f, 0.09f, 0.15f), 6, 3);
            b.SetColor(new Color(220, 140, 100)).Pyramid(V(0.42f * x, 0.24f, 0.36f), new Vector2(0.12f, 0.06f), V(0.38f * x, 0.24f, 0.5f));
            for (int k = 0; k < 3; k++)
                b.SetColor(shell).Box(V(0.36f * x, 0.08f, -0.12f + k * 0.12f), V(0.22f, 0.04f, 0.04f));
        }
        MudCrab = b.Build();

        // a pike: a long silver-green fish (+Z forward), and the fin that shows when it's under water
        b = new MeshBuilder();
        b.SetColor(new Color(120, 160, 120)).Sphere(V(0, 0, 0), V(0.16f, 0.16f, 0.5f), 8, 5);
        b.SetColor(new Color(220, 230, 200)).Sphere(V(0, -0.05f, 0.05f), V(0.12f, 0.1f, 0.42f), 6, 3);
        b.SetColor(new Color(90, 130, 96)).Pyramid(V(0, 0, -0.45f), new Vector2(0.05f, 0.3f), V(0, 0, -0.75f));
        b.SetColor(new Color(90, 130, 96)).Pyramid(V(0, 0.12f, -0.1f), new Vector2(0.03f, 0.2f), V(0, 0.32f, -0.2f));
        b.SetColor(Pal.Black).Sphere(V(-0.1f, 0.05f, 0.32f), 0.035f, 4, 3);
        b.SetColor(Pal.Black).Sphere(V(0.1f, 0.05f, 0.32f), 0.035f, 4, 3);
        b.SetColor(Color.White).Pyramid(V(0, -0.04f, 0.46f), new Vector2(0.14f, 0.04f), V(0, -0.04f, 0.56f));
        Pike = b.Build();
        b = new MeshBuilder();
        b.SetColor(new Color(90, 130, 96)).Pyramid(V(0, 0, 0), new Vector2(0.04f, 0.3f), V(0, 0.28f, -0.12f));
        PikeFin = b.Build();

        // Snapjaw: a huge snapping turtle with a ridged, weedy shell and a hooked beak (+Z forward)
        var sjShell = new Color(96, 110, 70);
        var sjSkin = new Color(150, 150, 110);
        b = new MeshBuilder();
        b.SetColor(sjShell).Sphere(V(0, 0.55f, -0.05f), V(0.95f, 0.5f, 1.0f), 12, 6);
        b.SetColor(new Color(70, 84, 52));
        for (int i = 0; i < 4; i++) b.Pyramid(V(0, 0.95f, -0.6f + i * 0.38f), new Vector2(0.22f, 0.22f), V(0, 1.2f, -0.6f + i * 0.38f));
        b.SetColor(MireMoss).Box(V(-0.5f, 0.75f, 0.2f), V(0.3f, 0.12f, 0.5f));
        b.SetColor(new Color(170, 160, 120)).Box(V(0, 0.2f, -0.05f), V(1.9f, 0.18f, 1.9f));
        b.SetColor(sjSkin).Sphere(V(0, 0.45f, 1.05f), V(0.36f, 0.3f, 0.4f), 8, 5);
        b.SetColor(new Color(70, 60, 50)).Pyramid(V(0, 0.4f, 1.35f), new Vector2(0.3f, 0.22f), V(0, 0.3f, 1.58f));
        b.SetColor(new Color(240, 200, 60)).Sphere(V(-0.2f, 0.6f, 1.25f), 0.07f, 5, 3);
        b.SetColor(new Color(240, 200, 60)).Sphere(V(0.2f, 0.6f, 1.25f), 0.07f, 5, 3);
        foreach (var (x, z) in new[] { (-0.85f, 0.6f), (0.85f, 0.6f), (-0.85f, -0.7f), (0.85f, -0.7f) })
            b.SetColor(sjSkin).Sphere(V(x, 0.18f, z), V(0.24f, 0.18f, 0.26f), 6, 3);
        b.SetColor(sjSkin).Pyramid(V(0, 0.3f, -1.0f), new Vector2(0.2f, 0.16f), V(0, 0.25f, -1.4f));
        Snapjaw = b.Build();
        // on its back: shell down, pale belly and kicking legs up
        b = new MeshBuilder();
        b.SetColor(sjShell).Sphere(V(0, 0.45f, -0.05f), V(0.95f, 0.45f, 1.0f), 12, 6);
        b.SetColor(new Color(210, 196, 140)).Box(V(0, 0.92f, -0.05f), V(1.7f, 0.1f, 1.7f));
        b.SetColor(new Color(180, 168, 120));
        for (int i = 0; i < 3; i++) b.Box(V(0, 0.98f, -0.6f + i * 0.55f), V(1.5f, 0.04f, 0.08f));
        foreach (var (x, z) in new[] { (-0.8f, 0.6f), (0.8f, 0.6f), (-0.8f, -0.7f), (0.8f, -0.7f) })
            b.SetColor(sjSkin).Sphere(V(x, 1.1f, z), V(0.18f, 0.26f, 0.18f), 6, 3);
        b.SetColor(sjSkin).Sphere(V(0, 0.75f, 1.15f), V(0.3f, 0.26f, 0.34f), 8, 4);
        SnapjawFlipped = b.Build();

        // Dredgemaw: a vast moss-green eel; the head (+Z forward), body segments and a finned tail
        var eel = new Color(70, 110, 80);
        var eelBelly = new Color(190, 200, 140);
        b = new MeshBuilder();
        b.SetColor(eel).Sphere(V(0, 0.55f, 0), V(0.75f, 0.6f, 0.95f), 12, 6);
        b.SetColor(eelBelly).Sphere(V(0, 0.35f, 0.25f), V(0.6f, 0.35f, 0.7f), 10, 4);
        b.SetColor(new Color(120, 40, 50)).Box(V(0, 0.42f, 0.88f), V(0.9f, 0.12f, 0.1f));
        b.SetColor(Color.White);
        foreach (float x in new[] { -0.3f, -0.1f, 0.1f, 0.3f }) b.Pyramid(V(x, 0.48f, 0.9f), new Vector2(0.08f, 0.05f), V(x, 0.36f, 0.92f));
        b.SetColor(new Color(250, 210, 70)).Sphere(V(-0.38f, 0.85f, 0.55f), 0.13f, 6, 4);
        b.SetColor(new Color(250, 210, 70)).Sphere(V(0.38f, 0.85f, 0.55f), 0.13f, 6, 4);
        b.SetColor(Pal.Black).Box(V(-0.4f, 0.86f, 0.66f), V(0.05f, 0.16f, 0.04f));
        b.SetColor(Pal.Black).Box(V(0.4f, 0.86f, 0.66f), V(0.05f, 0.16f, 0.04f));
        b.SetColor(MireMoss);
        foreach (float x in new[] { -0.75f, 0.75f }) b.Pyramid(V(x, 0.7f, -0.2f), new Vector2(0.08f, 0.5f), V(x * 1.4f, 0.95f, -0.5f));
        b.SetColor(new Color(110, 150, 100)).Pyramid(V(0, 1.1f, -0.2f), new Vector2(0.1f, 0.6f), V(0, 1.45f, -0.5f));
        DredgeHead = b.Build();
        b = new MeshBuilder();
        b.SetColor(eel).Sphere(V(0, 0.45f, 0), V(0.55f, 0.48f, 0.6f), 10, 5);
        b.SetColor(eelBelly).Sphere(V(0, 0.22f, 0), V(0.45f, 0.22f, 0.5f), 8, 3);
        b.SetColor(new Color(110, 150, 100)).Pyramid(V(0, 0.85f, 0), new Vector2(0.08f, 0.5f), V(0, 1.15f, -0.15f));
        DredgeSegment = b.Build();
        b = new MeshBuilder();
        b.SetColor(eel).Sphere(V(0, 0.35f, 0), V(0.35f, 0.32f, 0.45f), 8, 4);
        b.SetColor(new Color(110, 150, 100)).Pyramid(V(0, 0.35f, -0.3f), new Vector2(0.06f, 0.9f), V(0, 0.4f, -1.0f));
        DredgeTail = b.Build();
    }
}
