using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // The story thread: the Old Song's carved stones, Corvin's black feathers, and the memory in the Vault
    public static Mesh SongStone, SongStoneGlyphs, BlackFeather, YoungCrowBody, YoungCrowHead, YoungCrowWing, BareTree, OldNest;

    public static readonly Color SongStoneGrey = new(150, 146, 156), SongStoneDark = new(108, 104, 118), SongGlyph = new(236, 214, 150),
        CrowBlack = new(46, 40, 58), CrowSheen = new(76, 66, 102);

    private static void BuildStory()
    {
        // ---- a song stone: a rounded standing slab on a low plinth, carved with lines of verse that glow
        // faintly once read (the glyphs are a mesh of their own, drawn in gold over the stone), with moss at its foot
        var b = new MeshBuilder();
        b.SetColor(SongStoneDark).Box(V(0, 0.07f, 0), V(0.74f, 0.14f, 0.42f));
        b.SetColor(SongStoneGrey).Box(V(0, 0.52f, 0), V(0.56f, 0.8f, 0.24f));
        b.SetColor(SongStoneGrey).Push(Rx(MathHelper.PiOver2) * T(0, 0.92f, 0.12f)).Cylinder(V(0, 0, 0), 0.28f, 0.28f, 0.24f, 10).Pop(); // its rounded head
        b.SetColor(new Color(98, 132, 72)).Sphere(V(-0.24f, 0.13f, 0.14f), V(0.16f, 0.07f, 0.1f), 6, 3);
        b.SetColor(new Color(98, 132, 72)).Sphere(V(0.28f, 0.12f, -0.1f), V(0.12f, 0.06f, 0.1f), 6, 3);
        SongStone = b.Build();

        b = new MeshBuilder();
        b.SetColor(SongGlyph);
        // four short lines of marks on the face (+Z), like words, and a little sun-and-spiral at the top
        float[][] lines = { new[] { -0.18f, -0.06f, 0.06f, 0.16f }, new[] { -0.2f, -0.02f, 0.12f }, new[] { -0.16f, 0.0f, 0.1f, 0.19f }, new[] { -0.19f, -0.07f, 0.08f } };
        for (int i = 0; i < lines.Length; i++)
            foreach (float x in lines[i])
                b.Box(V(x, 0.74f - i * 0.12f, 0.125f), V(0.08f, 0.035f, 0.012f), false);
        b.Sphere(V(0, 0.98f, 0.13f), V(0.06f, 0.06f, 0.012f), 8, 3);
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathHelper.Pi / 3;
            b.Box(V(MathF.Cos(a) * 0.1f, 0.98f + MathF.Sin(a) * 0.1f, 0.128f), V(0.03f, 0.03f, 0.01f), false);
        }
        SongStoneGlyphs = b.Build();

        // ---- a black feather lying on the floor, quill to the south-west, with a dull purple sheen
        b = new MeshBuilder();
        b.SetColor(CrowBlack);
        b.Quad(V(-0.06f, 0.03f, -0.34f), V(0.07f, 0.03f, -0.3f), V(0.05f, 0.03f, 0.22f), V(-0.04f, 0.03f, 0.24f), Vector3.Up);
        b.SetColor(CrowSheen);
        b.Quad(V(0.0f, 0.035f, -0.32f), V(0.06f, 0.035f, -0.28f), V(0.04f, 0.035f, 0.1f), V(0.0f, 0.035f, 0.12f), Vector3.Up);
        b.SetColor(new Color(196, 190, 176)).Box(V(0, 0.03f, 0.28f), V(0.02f, 0.02f, 0.16f));
        BlackFeather = b.Build();

        // ---- the young crow of the memory: small and round, no hat, a short beak, pale eyes
        b = new MeshBuilder();
        b.SetColor(CrowBlack).Sphere(V(0, 0.3f, 0), V(0.2f, 0.22f, 0.24f), 9, 6);
        b.SetColor(CrowSheen).Sphere(V(0, 0.32f, 0.06f), V(0.15f, 0.16f, 0.16f), 8, 5);
        b.SetColor(CrowBlack).Pyramid(V(0, 0.28f, -0.18f), new Vector2(0.18f, 0.06f), V(0, 0.22f, -0.42f)); // tail
        b.SetColor(new Color(120, 104, 70)).Box(V(-0.07f, 0.04f, 0.02f), V(0.03f, 0.09f, 0.03f));
        b.SetColor(new Color(120, 104, 70)).Box(V(0.07f, 0.04f, 0.02f), V(0.03f, 0.09f, 0.03f));
        YoungCrowBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(CrowBlack).Sphere(V(0, 0.1f, 0), V(0.14f, 0.13f, 0.14f), 8, 5);
        b.SetColor(new Color(90, 84, 92)).Pyramid(V(0, 0.08f, 0.11f), new Vector2(0.07f, 0.06f), V(0, 0.06f, 0.26f));
        b.SetColor(new Color(220, 220, 236)).Box(V(-0.07f, 0.14f, 0.11f), V(0.04f, 0.04f, 0.02f));
        b.SetColor(new Color(220, 220, 236)).Box(V(0.07f, 0.14f, 0.11f), V(0.04f, 0.04f, 0.02f));
        YoungCrowHead = b.Build();

        b = new MeshBuilder();
        b.SetColor(CrowBlack);
        b.TriDir(V(0, 0, 0), V(0.32f, -0.22f, -0.12f), V(0.06f, -0.3f, -0.02f), Vector3.Forward);
        b.TriDir(V(0, 0, 0), V(0.32f, -0.22f, -0.12f), V(0.06f, -0.3f, -0.02f), Vector3.Backward);
        YoungCrowWing = b.Build();

        // ---- a bare tree with one long branch reaching out east, for the young crow to call from
        b = new MeshBuilder();
        var bark = new Color(92, 80, 78);
        b.SetColor(bark).Cylinder(V(0, 0, 0), 0.22f, 0.12f, 1.9f, 7);
        b.Push(Rz(-1.15f) * T(0.06f, 1.35f, 0)).Cylinder(V(0, 0, 0), 0.08f, 0.04f, 1.2f, 6).Pop();     // the long branch, east
        b.Push(Rz(0.7f) * T(-0.05f, 1.6f, 0.02f)).Cylinder(V(0, 0, 0), 0.06f, 0.02f, 0.7f, 5).Pop();
        b.Push(Rx(0.6f) * T(0, 1.75f, 0.04f)).Cylinder(V(0, 0, 0), 0.05f, 0.02f, 0.6f, 5).Pop();
        b.Push(Rx(-0.7f) * T(0, 1.2f, -0.04f)).Cylinder(V(0, 0, 0), 0.05f, 0.02f, 0.5f, 5).Pop();
        foreach (float a in new[] { 0.4f, 2.3f, 4.2f })
            b.Push(Ry(a) * Rz(1.3f) * T(0, 0.12f, 0)).Cylinder(V(0, 0, 0), 0.07f, 0.02f, 0.45f, 5).Pop();   // roots
        BareTree = b.Build();

        // ---- an old nest of twigs, long empty
        b = new MeshBuilder();
        b.SetColor(new Color(124, 98, 70)).Cylinder(V(0, 0, 0), 0.2f, 0.3f, 0.14f, 9);
        b.SetColor(new Color(84, 66, 50)).Cylinder(V(0, 0.1f, 0), 0.18f, 0.22f, 0.05f, 9);
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.9f;
            b.SetColor(new Color(140, 112, 80)).Push(Ry(a) * T(0, 0.1f, 0.24f) * Rz(0.2f)).Box(V(0, 0, 0), V(0.32f, 0.025f, 0.025f)).Pop();
        }
        OldNest = b.Build();
    }
}
