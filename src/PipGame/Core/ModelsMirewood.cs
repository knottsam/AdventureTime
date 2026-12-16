using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // the Mirewood (Mossbrook Vale's drowned forest) and Reedholm's ferry stop
    public static RigModel MarshLightRig;
    public static Mesh Punt, FerryLantern, LanternGlass, Fen, FisherHut, DrownedStump;

    public static readonly Color MarshGlow = new(190, 240, 170);
    public static readonly Color MarshCore = new(246, 255, 214);
    public static readonly Color LanternGold = new(255, 214, 120);

    private static void BuildMirewood()
    {
        Mesh Part(Action<MeshBuilder> build) { var mb = new MeshBuilder(); build(mb); return mb.Build(); }

        // ---- a marsh light (faces +Z): a soft glowing wisp, a bright heart in a paler glow, three motes circling it and a
        // tail of light trailing behind; the motes reach out when it beckons
        var ml = new RigModel();
        ml.Add("glow", Part(s =>
        {
            s.SetColor(MarshGlow).Sphere(V(0, 0, 0), V(0.26f, 0.3f, 0.26f), 10, 6);
            s.SetColor(new Color(150, 210, 140)).Sphere(V(0, 0.2f, -0.06f), V(0.12f, 0.14f, 0.12f), 6, 4);
        }), V(0, 0, 0));
        ml.Add("core", Part(s =>
        {
            s.SetColor(MarshCore).Sphere(V(0, 0, 0.04f), 0.15f, 8, 5);
            s.SetColor(new Color(70, 110, 80)).Box(V(-0.06f, 0.02f, 0.18f), V(0.04f, 0.06f, 0.02f)); // two sleepy eyes
            s.SetColor(new Color(70, 110, 80)).Box(V(0.06f, 0.02f, 0.18f), V(0.04f, 0.06f, 0.02f));
        }), V(0, 0, 0), "glow");
        foreach (var (name, a) in new[] { ("moteA", 0f), ("moteB", 2.1f), ("moteC", 4.2f) })
            ml.Add(name, Part(s => s.SetColor(MarshCore).Sphere(V(MathF.Cos(a) * 0.42f, MathF.Sin(a * 2) * 0.08f, MathF.Sin(a) * 0.42f), 0.06f, 5, 3)), V(0, 0, 0), "glow");
        ml.Add("tail", Part(s =>
        {
            s.SetColor(MarshGlow).Sphere(V(0, -0.08f, -0.3f), V(0.12f, 0.1f, 0.16f), 6, 4);
            s.SetColor(new Color(160, 220, 150)).Sphere(V(0, -0.12f, -0.5f), V(0.07f, 0.06f, 0.1f), 5, 3);
        }), V(0, 0, -0.18f), "glow");
        MarshLightRig = ml;

        // ---- the ferry: a flat-bottomed punt (long along Z), a pole laid along it, a lantern hook at the bow
        var b = new MeshBuilder();
        var hull = new Color(132, 92, 58);
        b.SetColor(hull).Box(V(0, 0.02f, 0), V(1.1f, 0.16f, 2.4f));
        b.SetColor(Pal.WoodDark).Box(V(-0.52f, 0.16f, 0), V(0.08f, 0.2f, 2.4f));
        b.SetColor(Pal.WoodDark).Box(V(0.52f, 0.16f, 0), V(0.08f, 0.2f, 2.4f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.16f, 1.17f), V(1.1f, 0.2f, 0.08f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.16f, -1.17f), V(1.1f, 0.2f, 0.08f));
        b.SetColor(Pal.Wood).Box(V(0, 0.22f, 0.5f), V(1.0f, 0.05f, 0.24f));     // a seat
        b.SetColor(new Color(190, 160, 110)).Push(Rx(0.04f)).Box(V(0.32f, 0.2f, -0.1f), V(0.05f, 0.05f, 2.6f)).Pop(); // the pole
        b.SetColor(Pal.WoodDark).Box(V(0, 0.45f, 1.12f), V(0.04f, 0.5f, 0.04f));
        b.SetColor(LanternGold).Box(V(0, 0.62f, 1.2f), V(0.12f, 0.14f, 0.12f));
        Punt = b.Build();

        // ---- a ferry lantern: a crooked post with an arm, the lantern hung from it (its glass drawn apart, lit or dark)
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.1f, 0.08f, 1.5f, 6);
        b.SetColor(Pal.WoodDark).Box(V(0.18f, 1.45f, 0), V(0.42f, 0.07f, 0.07f));
        b.SetColor(new Color(70, 60, 64)).Box(V(0.34f, 1.36f, 0), V(0.02f, 0.14f, 0.02f));
        b.SetColor(new Color(70, 60, 64)).Box(V(0.34f, 1.25f, 0), V(0.1f, 0.05f, 0.1f));     // the lantern's little cap (small, so the glass shows from above)...
        b.SetColor(new Color(70, 60, 64)).Box(V(0.34f, 0.89f, 0), V(0.34f, 0.05f, 0.34f));   // ...and its foot
        foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            b.SetColor(new Color(70, 60, 64)).Box(V(0.34f + x * 0.14f, 1.07f, z * 0.14f), V(0.035f, 0.34f, 0.035f));
        b.SetColor(new Color(90, 130, 80)).Sphere(V(0, 0.05f, 0), V(0.22f, 0.08f, 0.22f), 6, 3); // moss round its foot
        FerryLantern = b.Build();
        LanternGlass = Part(s => s.SetColor(LanternGold).Box(V(0, 0, 0), V(0.26f, 0.32f, 0.26f)));

        // ---- a drowned stump: a broken trunk standing in the water, moss and a shelf fungus on it
        b = new MeshBuilder();
        b.SetColor(new Color(96, 84, 70)).Cylinder(V(0, -0.2f, 0), 0.34f, 0.26f, 1.0f, 7);
        b.SetColor(new Color(120, 104, 84)).Cylinder(V(0, 0.8f, 0), 0.26f, 0.12f, 0.22f, 7);
        b.SetColor(Pal.Moss).Sphere(V(0.08f, 0.3f, 0.2f), V(0.22f, 0.12f, 0.16f), 6, 3);
        b.SetColor(new Color(230, 200, 140)).Sphere(V(-0.26f, 0.55f, 0.06f), V(0.14f, 0.04f, 0.12f), 6, 3);
        DrownedStump = b.Build();

        // ---- Fen the kingfisher, who fishes from Reedholm's ferry stop: blue back, orange breast, a long dark bill
        var blue = new Color(60, 150, 210);
        var orange = new Color(236, 140, 60);
        Fen = Critter(blue, orange, new Color(110, 140, 100), hb =>
        {
            hb.SetColor(blue).Sphere(V(0, 0.16f, 0), V(0.22f, 0.2f, 0.22f), 10, 6);
            hb.SetColor(orange).Sphere(V(0, 0.08f, 0.1f), V(0.17f, 0.1f, 0.14f), 8, 4);   // orange cheeks and throat
            hb.SetColor(Color.White).Box(V(-0.16f, 0.12f, 0.12f), V(0.05f, 0.06f, 0.05f));
            hb.SetColor(Color.White).Box(V(0.16f, 0.12f, 0.12f), V(0.05f, 0.06f, 0.05f));
            Eyes(hb, 0.2f, 0.19f, 0.09f);
            hb.SetColor(new Color(40, 40, 48)).Pyramid(V(0, 0.15f, 0.2f), new Vector2(0.07f, 0.06f), V(0, 0.12f, 0.56f)); // the long bill
            hb.SetColor(new Color(220, 200, 140)).Cylinder(V(0, 0.32f, 0), 0.26f, 0.2f, 0.06f, 8);                     // a wide straw hat
            hb.SetColor(new Color(220, 200, 140)).Cylinder(V(0, 0.38f, 0), 0.15f, 0.12f, 0.1f, 8);
        }, 0.8f, eb =>
        {
            // a fishing rod over one shoulder, its line hanging
            eb.SetColor(Pal.Wood).Push(Rx(-0.7f) * T(0.3f, 0.35f, 0.1f)).Box(V(0, 0.5f, 0), V(0.03f, 1.1f, 0.03f)).Pop();
            eb.SetColor(Color.White).Box(V(0.3f, 0.75f, 0.85f), V(0.01f, 0.5f, 0.01f));
        });
        FisherHut = Recolor(ReedHouseAlt, new() { [new Color(160, 130, 80)] = new Color(112, 146, 104) }); // its thatch grown green with moss
    }
}
