using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // stairs between a dungeon's floors, one tile each, the steps running north (-Z)
    public static Mesh StairDown, StairUp, StairLid;

    private static void BuildFloors()
    {
        // down: a dark well with steps fading into it, a kerb on three sides
        var b = new MeshBuilder();
        b.SetColor(new Color(14, 16, 26)).Box(V(0, 0.012f, 0), V(1f, 0.012f, 1f));
        for (int i = 0; i < 3; i++)
        {
            float z = 0.32f - i * 0.26f;
            var c = Color.Lerp(new Color(170, 182, 200), new Color(30, 34, 50), i / 2.5f);
            b.SetColor(c).Box(V(0, 0.03f, z), V(0.8f, 0.02f, 0.2f));
        }
        var kerb = new Color(196, 206, 222);
        b.SetColor(kerb).Box(V(-0.47f, 0.1f, 0), V(0.1f, 0.2f, 1f));
        b.SetColor(kerb).Box(V(0.47f, 0.1f, 0), V(0.1f, 0.2f, 1f));
        b.SetColor(Color.Lerp(kerb, Color.Black, 0.15f)).Box(V(0, 0.1f, -0.47f), V(1f, 0.2f, 0.1f));
        StairDown = b.Build();

        // up: four pale steps climbing north into the wall, with low cheeks either side
        b = new MeshBuilder();
        for (int i = 0; i < 4; i++)
        {
            float h = 0.14f * (i + 1), z = 0.36f - i * 0.24f;
            var c = Color.Lerp(new Color(206, 214, 228), new Color(150, 160, 182), i / 3f);
            b.SetColor(c).Box(V(0, h / 2, z), V(0.8f, h, 0.24f));
        }
        var cheek = new Color(170, 178, 196);
        b.SetColor(cheek).Box(V(-0.45f, 0.32f, -0.06f), V(0.1f, 0.64f, 0.96f));
        b.SetColor(cheek).Box(V(0.45f, 0.32f, -0.06f), V(0.1f, 0.64f, 0.96f));
        StairUp = b.Build();

        // a stairwell sealed with a stone lid (from below it lifts away)
        b = new MeshBuilder();
        b.SetColor(kerb).Box(V(0, 0.1f, 0), V(1f, 0.2f, 1f));
        b.SetColor(new Color(150, 158, 178)).Box(V(0, 0.21f, 0), V(0.8f, 0.03f, 0.8f));
        b.SetColor(new Color(96, 102, 122)).Box(V(0, 0.24f, 0), V(0.3f, 0.03f, 0.08f));
        StairLid = b.Build();
    }
}
