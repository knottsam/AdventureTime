using Microsoft.Xna.Framework;

namespace PipGame.Core;

public static partial class Models
{
    // the small caves: one charm in each land
    /// <summary>The charms, in the order of <see cref="SaveData.Charms"/>.</summary>
    public static Mesh[] Charms;
    /// <summary>The cave arch dressed for each land: snow on Frostpeak, ash and embers on Cinder Peak, autumn grass on the isles.</summary>
    public static Mesh CaveMouthSnow, CaveMouthAsh, CaveMouthAutumn;

    /// <summary>The colour of each charm's stone, for its model and its icon.</summary>
    public static readonly Color[] CharmColours =
    {
        new(96, 186, 92),    // clover
        new(120, 196, 236),  // swift
        new(236, 150, 64),   // whirl
        new(236, 240, 252),  // cloud
        new(170, 72, 96),    // lodestone
        new(236, 104, 132),  // hearty
        new(112, 136, 200),  // guard
    };

    private static void BuildCaves()
    {
        CaveMouthSnow = Recolor(Arch, new() { [Pal.Stone] = new Color(150, 160, 176), [Pal.StoneDark] = new Color(112, 122, 140), [Pal.Moss] = new Color(240, 246, 252), [Pal.Gold] = new Color(150, 190, 226) });
        CaveMouthAsh = Recolor(Arch, new() { [Pal.Stone] = new Color(96, 78, 74), [Pal.StoneDark] = new Color(66, 52, 52), [Pal.Moss] = new Color(110, 96, 90), [Pal.Gold] = new Color(230, 110, 50) });
        CaveMouthAutumn = Recolor(Arch, new() { [Pal.Stone] = new Color(150, 128, 104), [Pal.StoneDark] = new Color(112, 94, 76), [Pal.Moss] = new Color(196, 170, 84), [Pal.Gold] = new Color(200, 110, 50) });
        Charms = new Mesh[CharmColours.Length];
        for (int i = 0; i < Charms.Length; i++)
        {
            // a gold locket standing on its edge, a polished stone set in the front, and a loop for the cord
            var b = new MeshBuilder();
            b.SetColor(Pal.Gold);
            b.Push(Rx(MathHelper.PiOver2) * T(0, 0.22f, 0)).Cylinder(V(0, -0.035f, 0), 0.17f, 0.17f, 0.07f, 10).Pop();
            b.Push(T(0, 0.41f, 0)).Cylinder(V(0, -0.03f, 0), 0.045f, 0.045f, 0.06f, 6).Pop();
            b.SetColor(CharmColours[i]).Sphere(V(0, 0.22f, 0.04f), V(0.11f, 0.11f, 0.06f), 8, 4);
            b.SetColor(Color.Lerp(CharmColours[i], Color.White, 0.6f)).Sphere(V(-0.035f, 0.26f, 0.085f), 0.025f, 5, 3);
            Charms[i] = b.Build();
        }
    }
}
