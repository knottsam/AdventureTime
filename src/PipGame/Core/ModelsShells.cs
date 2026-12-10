using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // glimmer shells, the Golden Shell, and Marlo the tortoise who collects them
    public static Mesh Shell, GoldenShell, Tortoise;

    /// <summary>A scallop shell standing on its hinge, facing +Z and leaning back: seven ribs fanned out, pearly pink and cream.</summary>
    private static Mesh ScallopShell(Color a, Color b2, Color hinge)
    {
        var b = new MeshBuilder();
        b.Push(Rx(-0.6f)); // leaning back, so its face catches the eye from above
        for (int i = 0; i < 7; i++)
        {
            float ang = (i - 3) * 0.26f;
            b.SetColor(i % 2 == 0 ? a : b2);
            b.Push(Rz(ang) * T(0, 0.05f, 0)).Box(V(0, 0.1f, 0), V(0.075f, 0.2f, 0.035f)).Pop();
        }
        b.SetColor(hinge).Box(V(0, 0.03f, 0), V(0.12f, 0.06f, 0.05f));
        b.SetColor(Color.White).Sphere(V(-0.05f, 0.2f, 0.03f), 0.022f, 5, 3);
        b.Pop();
        return b.Build();
    }

    private static void BuildShells()
    {
        Shell = ScallopShell(new Color(250, 200, 214), new Color(252, 236, 226), new Color(214, 150, 176));
        GoldenShell = ScallopShell(new Color(250, 214, 90), new Color(255, 240, 160), new Color(210, 150, 50));

        // Marlo: an old tortoise in a sea-blue waistcoat, a domed shell on his back and a net bag of shells at his side
        var skin = new Color(140, 160, 100);
        var shellTop = new Color(130, 96, 60);
        Tortoise = Critter(skin, new Color(226, 214, 160), new Color(70, 130, 170), hb =>
        {
            hb.SetColor(skin).Sphere(V(0, 0.12f, 0.06f), V(0.19f, 0.16f, 0.22f), 10, 6);
            Eyes(hb, 0.17f, 0.24f, 0.08f);
            hb.SetColor(new Color(120, 140, 86)).Box(V(0, 0.05f, 0.26f), V(0.14f, 0.02f, 0.04f)); // a wide old smile
            // round spectacles
            hb.SetColor(Pal.Gold).Box(V(0, 0.18f, 0.29f), V(0.06f, 0.015f, 0.01f));
            hb.SetColor(new Color(200, 230, 240)).Box(V(-0.085f, 0.17f, 0.285f), V(0.09f, 0.08f, 0.01f));
            hb.SetColor(new Color(200, 230, 240)).Box(V(0.085f, 0.17f, 0.285f), V(0.09f, 0.08f, 0.01f));
        }, 0.9f, eb =>
        {
            eb.SetColor(shellTop).Sphere(V(0, 0.36f, -0.2f), V(0.34f, 0.3f, 0.22f), 10, 6);
            eb.SetColor(new Color(176, 136, 84));
            foreach (var (x, y) in new[] { (0f, 0.5f), (-0.17f, 0.36f), (0.17f, 0.36f), (0f, 0.24f) })
                eb.Sphere(V(x, y, -0.36f), V(0.09f, 0.08f, 0.04f), 6, 3);
            // the net bag, with a shell peeping out
            eb.SetColor(new Color(220, 210, 180)).Sphere(V(0.33f, 0.18f, 0.12f), V(0.11f, 0.12f, 0.1f), 6, 4);
            eb.SetColor(new Color(250, 200, 214)).Sphere(V(0.33f, 0.3f, 0.12f), V(0.06f, 0.05f, 0.03f), 5, 3);
        });
    }
}
