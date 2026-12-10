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
    }
}
