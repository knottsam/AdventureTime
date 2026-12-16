using Microsoft.Xna.Framework;

namespace PipGame.Core;

/// <summary>Colour palette shared by the procedural models.</summary>
public static class Pal
{
    public static readonly Color FoxOrange = new(238, 128, 46);
    public static readonly Color FoxDark = new(176, 80, 30);
    public static readonly Color Cream = new(255, 240, 214);
    public static readonly Color Black = new(36, 28, 34);
    public static readonly Color Tunic = new(70, 160, 90);
    public static readonly Color TunicDark = new(46, 112, 66);
    public static readonly Color Leather = new(122, 78, 48);
    public static readonly Color Gold = new(250, 198, 60);
    public static readonly Color Steel = new(214, 226, 236);
    public static readonly Color Wood = new(160, 106, 60);
    public static readonly Color WoodDark = new(112, 72, 44);
    public static readonly Color Grass = new(118, 196, 92);
    public static readonly Color GrassDark = new(96, 172, 78);
    public static readonly Color Leaf = new(78, 168, 74);
    public static readonly Color LeafLight = new(112, 200, 86);
    public static readonly Color Dirt = new(214, 178, 120);
    public static readonly Color Rock = new(150, 150, 162);
    public static readonly Color RockDark = new(112, 112, 128);
    public static readonly Color Water = new(84, 170, 230);
    public static readonly Color Stone = new(150, 140, 128);
    public static readonly Color StoneDark = new(106, 98, 92);
    public static readonly Color StoneFloor = new(128, 120, 112);
    public static readonly Color Moss = new(98, 140, 72);
    public static readonly Color Roof = new(206, 82, 66);
    public static readonly Color Wall = new(250, 232, 196);
    public static readonly Color Slime = new(120, 214, 110);
    public static readonly Color Goblin = new(214, 96, 80);
    public static readonly Color Beetle = new(70, 92, 176);
    public static readonly Color Pink = new(250, 120, 150);
    public static readonly Color Red = new(232, 60, 64);
    public static readonly Color Gem = new(80, 220, 180);
    public static readonly Color Flame = new(255, 190, 60);
}

/// <summary>All of the game's 3D models, built from primitives at start-up.</summary>
public static partial class Models
{
    // Hero
    public static Mesh PipBody, PipHead, PipTail, PipLeg, PipArm, Sword, EmberBlade, Shield, Bow, ArrowMesh;
    // NPCs
    public static Mesh Elder, Shopkeeper, Fisher, Kid;
    // Enemies
    public static Mesh Slime, Goblin, GoblinSpear, Archer, BeetleBody, BeetleFlipped;
    public static Mesh GolemBody, GolemHead, GolemArm, GolemEyeOpen, GolemEyeClosed, Rock;
    // Props
    public static Mesh Tree, PineTree, BushMesh, Boulder, House, HouseAlt, Fence, FencePost, Sign, OwlPerch, PerchOwl, ChestBase, ChestLid, BigChestBase, BigChestLid,
        Pot, Torch, Flame, Flower, GrassTuft, Well, Arch, Pillar, Statue, Stump, Lilypad, Mushroom, Barrel;
    public static Mesh WallBlock, WallBlockLow, FloorTile, Door, LockedDoor, BossDoor, ShutterDoor, PushBlock, SwitchUp, SwitchDown,
        EyeSwitchOpen, EyeSwitchClosed, Brazier;
    // Pickups
    public static Mesh Heart, GemGreen, GemBlue, GemRed, Key, BigKey, HeartContainer, ArrowBundle, Sunstone, Cube, BowPickup;

    // Frostpeak & the Glacier Temple
    public static Mesh HookshotGun, HookHead, HookPost, BatBody, BatWing, Turret, IceShard, Icicle, IceBlock, Snowheart,
        FrostSlime, FrostGoblin, FrostArcher, Owl, SnowPine, SnowTree, SnowBoulder, IceArch, IcePillar, Snowman, Tent,
        CrabBody, CrabRing, CrabLeg, CrabClaw, CrabFlipped;

    // Cinder Peak & Ember Keep
    /// <summary>Breakable rock: the stone itself, and its cracks, which are drawn without outlines so they read as fissures, not sticks.</summary>
    public readonly record struct Cracked(Mesh Body, Mesh Cracks);
    public static Cracked CrackedWall, CrackedWallIce, CrackedWallFire, CrackedWallWind, CrackedBoulder, CrackedBoulderObsidian;
    public static Mesh Bomb, BombBag, FireBarHub, Fireball, Vent, FireSlime, Imp, ImpArcher, MagmaBeetle, MagmaBeetleFlipped,
        FireBatBody, FireBatWing, FireTurret, CorvinBody, CorvinWing, CorvinHead, CorvinStaff, Emberstone, Mole, CharredTree, ObsidianRock, ObsidianArch,
        ObsidianPillar, Crystal;

    // Side quests
    public static Mesh HeartPiece, Lure, FrostLily, Purse, Pickaxe, FireOpal, EmberOre;

    public static void Build()
    {
        BuildPip();
        BuildNpcs();
        BuildEnemies();
        BuildProps();
        BuildDungeon();
        BuildPickups();
        BuildFrost();
        BuildFire();
        BuildGale();
        BuildVale();
        BuildCaves();
        BuildShells();
        BuildFarm();
        BuildMire();
        BuildVault();
        BuildLodge(); // after the vault: the snow wolf is built like Rimefang
        BuildMine();
        BuildAerie(); // after the mine: its cloud bank is the ash cloud in white
        BuildRuin();
        BuildRoots();
        BuildThaw();
        BuildLava();
        BuildKestrel();
        BuildCrayfish();
        BuildMirewood(); // after the vale: the fisher's hut is a reed house
        BuildFoxglove();
        BuildStory();
        BuildFloors();
        BuildQuestItems();
    }

    private static void BuildQuestItems()
    {
        var b = new MeshBuilder();
        // a heart with one quarter outlined in gold
        b.SetColor(new Color(255, 110, 140));
        b.Sphere(V(-0.11f, 0.07f, 0), V(0.12f, 0.12f, 0.09f), 8, 5);
        b.Sphere(V(0.11f, 0.07f, 0), V(0.12f, 0.12f, 0.09f), 8, 5);
        b.Pyramid(V(0, 0.04f, 0), new Vector2(0.42f, 0.16f), V(0, -0.24f, 0));
        b.SetColor(Pal.Gold).Box(V(0, 0, 0.1f), V(0.03f, 0.4f, 0.02f));
        b.SetColor(Pal.Gold).Box(V(0, 0.02f, 0.1f), V(0.44f, 0.03f, 0.02f));
        HeartPiece = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(240, 70, 70)).Sphere(V(0, 0, 0), V(0.08f, 0.08f, 0.18f), 8, 5);
        b.SetColor(Color.White).Sphere(V(0, 0, 0.06f), V(0.085f, 0.085f, 0.08f), 8, 5);
        b.SetColor(new Color(240, 200, 60)).Pyramid(V(0, 0, -0.16f), new Vector2(0.14f, 0.02f), V(0, 0, -0.3f));
        b.SetColor(Pal.Steel).Box(V(0, -0.1f, 0.05f), V(0.02f, 0.12f, 0.02f));
        b.SetColor(Pal.Black).Sphere(V(0.06f, 0.03f, 0.12f), 0.02f, 4, 3);
        Lure = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(90, 160, 140)).Box(V(0, -0.1f, 0), V(0.03f, 0.25f, 0.03f));
        b.SetColor(new Color(220, 245, 255));
        for (int i = 0; i < 5; i++)
        {
            b.Push(Ry(i * MathHelper.TwoPi / 5) * Rz(0.0f));
            b.Pyramid(V(0, 0.05f, 0), new Vector2(0.06f, 0.06f), V(0, 0.18f, 0.16f));
            b.Pop();
        }
        b.SetColor(new Color(140, 210, 255)).Sphere(V(0, 0.08f, 0), 0.05f, 6, 4);
        FrostLily = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(130, 70, 160)).Sphere(V(0, 0, 0), V(0.18f, 0.15f, 0.16f), 8, 5);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.12f, 0), 0.08f, 0.1f, 0.06f, 8);
        b.SetColor(Pal.Gold).Sphere(V(0, -0.02f, 0.15f), 0.04f, 5, 3);
        Purse = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Wood).Box(V(0, 0, 0), V(0.04f, 0.5f, 0.04f));
        b.SetColor(Pal.Steel).Push(Rz(0.15f)).Box(V(0, 0.24f, 0), V(0.42f, 0.06f, 0.06f)).Pop();
        b.SetColor(Pal.Steel).Pyramid(V(0.2f, 0.24f, 0), new Vector2(0.06f, 0.06f), V(0.3f, 0.16f, 0));
        Pickaxe = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(255, 140, 60));
        b.Push(Ry(0.4f));
        b.Pyramid(V(0, 0, 0), new Vector2(0.22f, 0.22f), V(0, 0.2f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.22f, 0.22f), V(0, -0.2f, 0));
        b.Pop();
        b.SetColor(new Color(120, 230, 210)).Box(V(0.04f, 0.04f, 0.08f), V(0.05f, 0.06f, 0.03f));
        b.SetColor(new Color(255, 230, 140)).Box(V(-0.05f, -0.02f, 0.09f), V(0.04f, 0.05f, 0.02f));
        FireOpal = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(70, 58, 66)).Sphere(V(0, 0, 0), V(0.2f, 0.15f, 0.17f), 7, 5);
        b.SetColor(new Color(255, 150, 70));
        b.Push(Ry(0.5f)).Box(V(0, 0.02f, 0.15f), V(0.2f, 0.035f, 0.04f)).Pop();
        b.Push(Ry(-0.9f)).Box(V(0.02f, -0.03f, 0.14f), V(0.14f, 0.03f, 0.05f)).Pop();
        b.SetColor(new Color(255, 214, 120)).Pyramid(V(0.03f, 0.1f, 0.02f), new Vector2(0.08f, 0.08f), V(0.05f, 0.24f, 0.03f));
        b.SetColor(new Color(255, 214, 120)).Pyramid(V(-0.07f, 0.08f, -0.03f), new Vector2(0.06f, 0.06f), V(-0.11f, 0.19f, -0.04f));
        EmberOre = b.Build();
    }

    private static void BuildFire()
    {
        var b = new MeshBuilder();
        b.SetColor(new Color(50, 50, 70)).Sphere(V(0, 0.28f, 0), 0.28f, 10, 6);
        b.SetColor(new Color(110, 110, 140)).Sphere(V(-0.1f, 0.4f, 0.12f), 0.07f, 6, 4);
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0.52f, 0), 0.09f, 0.09f, 0.08f, 8);
        b.SetColor(Pal.Leather).Push(Rz(-0.4f) * T(0.03f, 0.58f, 0)).Cylinder(V(0, 0, 0), 0.02f, 0.02f, 0.14f, 5).Pop();
        Bomb = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Leather).Sphere(V(0, 0.1f, 0), V(0.22f, 0.18f, 0.2f), 8, 5);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.22f, 0), 0.1f, 0.1f, 0.05f, 8);
        b.SetColor(new Color(50, 50, 70)).Sphere(V(0, 0.32f, 0), 0.1f, 6, 4);
        BombBag = b.Build();

        // cracked walls in each dungeon's own stone (Map.cs gives the walls these colours)
        CrackedWall = CrackedMasonry(new Color(198, 178, 144), new Color(160, 132, 108), new Color(136, 110, 92), new Color(110, 88, 76), new Color(40, 30, 30));
        CrackedWallIce = CrackedMasonry(new Color(216, 232, 248), new Color(150, 186, 222), new Color(126, 164, 206), new Color(100, 130, 170), new Color(40, 50, 80));
        CrackedWallFire = CrackedMasonry(new Color(114, 80, 75), new Color(88, 60, 60), new Color(72, 48, 50), new Color(58, 38, 40), new Color(190, 80, 42));
        CrackedWallWind = CrackedMasonry(new Color(234, 228, 216), new Color(150, 168, 190), new Color(130, 148, 172), new Color(108, 118, 138), new Color(40, 40, 50));

        CrackedBoulder = SplitBoulder(Pal.Rock, Pal.RockDark, new Color(166, 166, 178), Pal.Moss, false, new Color(30, 24, 28));
        CrackedBoulderObsidian = SplitBoulder(new Color(56, 48, 66), new Color(40, 34, 48), new Color(72, 62, 84), new Color(110, 84, 150), true, new Color(190, 80, 42)); // a dim ember glow in the split marks it out from the plain rocks

        b = new MeshBuilder();
        b.SetColor(new Color(70, 60, 70)).Box(V(0, 0.35f, 0), V(0.7f, 0.7f, 0.7f));
        b.SetColor(Pal.Gold).Box(V(0, 0.55f, 0), V(0.74f, 0.08f, 0.74f));
        b.SetColor(new Color(255, 140, 50)).Sphere(V(0, 0.75f, 0), 0.12f, 6, 4);
        FireBarHub = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(255, 150, 40)).Sphere(V(0, 0, 0), 0.22f, 8, 5);
        b.SetColor(new Color(255, 230, 120)).Sphere(V(0, 0.02f, 0.05f), 0.13f, 6, 4);
        b.SetColor(new Color(255, 100, 30)).Push(Rx(-0.6f)).Cylinder(V(0, 0.1f, 0), 0.14f, 0, 0.3f, 6).Pop();
        Fireball = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(50, 40, 44)).Cylinder(V(0, 0, 0), 0.42f, 0.38f, 0.06f, 8);
        b.SetColor(new Color(20, 12, 14)).Cylinder(V(0, 0.01f, 0), 0.26f, 0.26f, 0.06f, 8);
        b.SetColor(new Color(255, 120, 40)).Cylinder(V(0, 0.02f, 0), 0.12f, 0.12f, 0.06f, 6);
        Vent = b.Build();

        FireSlime = Recolor(Slime, new() { [Pal.Slime] = new Color(250, 120, 60), [new Color(170, 240, 150)] = new Color(255, 220, 120) });
        var impSkin = new Color(70, 50, 60);
        Imp = Recolor(Goblin, new() { [Pal.Goblin] = impSkin, [Pal.Leaf] = new Color(240, 90, 40), [new Color(130, 90, 60)] = new Color(120, 40, 40), [Color.Yellow] = new Color(255, 160, 40) });
        ImpArcher = Recolor(Archer, new() { [new Color(150, 110, 200)] = impSkin, [new Color(60, 90, 60)] = new Color(160, 40, 40), [new Color(80, 110, 70)] = new Color(90, 40, 40), [Color.Yellow] = new Color(255, 160, 40) });
        MagmaBeetle = Recolor(BeetleBody, new() { [Pal.Beetle] = new Color(70, 40, 40), [new Color(110, 140, 220)] = new Color(255, 120, 40), [Pal.Gold] = new Color(255, 160, 60) });
        MagmaBeetleFlipped = Recolor(BeetleFlipped, new() { [Pal.Beetle] = new Color(70, 40, 40), [new Color(220, 200, 150)] = new Color(250, 150, 90) });
        FireBatBody = Recolor(BatBody, new() { [new Color(110, 130, 190)] = new Color(120, 50, 50) });
        FireBatWing = Recolor(BatWing, new() { [new Color(150, 200, 240)] = new Color(255, 130, 50) });
        FireTurret = Recolor(Turret, new() { [Ice] = new Color(255, 120, 50), [IceDeep] = new Color(220, 70, 40) });

        // Corvin Ashfeather
        var cloak = new Color(70, 40, 90);
        var cloakDark = new Color(50, 28, 66);
        var feather = new Color(40, 36, 50);
        b = new MeshBuilder();
        b.SetColor(cloak).Cylinder(V(0, 0, 0), 0.48f, 0.2f, 1.0f, 9);
        b.SetColor(cloakDark).Cylinder(V(0, 0, 0), 0.5f, 0.46f, 0.12f, 9);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.55f, 0), 0.32f, 0.3f, 0.06f, 9);
        b.SetColor(new Color(255, 120, 40)).Sphere(V(0, 0.8f, 0.2f), V(0.08f, 0.08f, 0.04f), 6, 4);
        b.SetColor(feather).Pyramid(V(0, 0.95f, -0.1f), new Vector2(0.5f, 0.2f), V(0, 1.15f, -0.3f));
        CorvinBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(feather);
        b.TriDir(V(0, 0, 0), V(0.6f, -0.5f, -0.1f), V(0.15f, -0.65f, 0.05f), Vector3.Forward);
        b.TriDir(V(0, 0, 0), V(0.6f, -0.5f, -0.1f), V(0.15f, -0.65f, 0.05f), Vector3.Backward);
        b.TriDir(V(0, 0, 0), V(0.45f, -0.25f, -0.1f), V(0.6f, -0.5f, -0.1f), Vector3.Forward);
        b.TriDir(V(0, 0, 0), V(0.45f, -0.25f, -0.1f), V(0.6f, -0.5f, -0.1f), Vector3.Backward);
        CorvinWing = b.Build();

        b = new MeshBuilder();
        b.SetColor(feather).Sphere(V(0, 0.18f, 0), V(0.24f, 0.22f, 0.24f), 9, 6);
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.14f, 0.18f), new Vector2(0.12f, 0.1f), V(0, 0.08f, 0.45f));
        b.SetColor(new Color(255, 60, 60)).Box(V(-0.1f, 0.24f, 0.2f), V(0.06f, 0.05f, 0.03f));
        b.SetColor(new Color(255, 60, 60)).Box(V(0.1f, 0.24f, 0.2f), V(0.06f, 0.05f, 0.03f));
        b.SetColor(cloakDark).Cylinder(V(0, 0.34f, 0), 0.42f, 0.4f, 0.05f, 10);  // hat brim
        b.SetColor(cloak).Push(Rx(-0.25f) * T(0, 0.36f, -0.02f)).Cylinder(V(0, 0, 0), 0.22f, 0.0f, 0.6f, 8).Pop();
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.38f, 0), 0.23f, 0.22f, 0.05f, 8);
        CorvinHead = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, -0.4f, 0), 0.035f, 0.035f, 1.4f, 6);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.95f, 0), 0.09f, 0.04f, 0.1f, 6);
        b.SetColor(new Color(255, 110, 40)).Pyramid(V(0, 1.02f, 0), new Vector2(0.12f, 0.12f), V(0, 1.25f, 0));
        CorvinStaff = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(255, 110, 50));
        b.Pyramid(V(0, 0, 0), new Vector2(0.38f, 0.38f), V(0, 0.44f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.38f, 0.38f), V(0, -0.44f, 0));
        b.SetColor(new Color(255, 230, 120)).Sphere(V(0, 0, 0), 0.17f, 6, 4);
        b.SetColor(new Color(220, 60, 40)).Push(Ry(MathHelper.PiOver4));
        b.Pyramid(V(0, 0.05f, 0), new Vector2(0.48f, 0.1f), V(0, 0.25f, 0));
        b.Pop();
        Emberstone = b.Build();

        // Dagny the mole miner
        var moleFur = new Color(110, 90, 100);
        Mole = Critter(moleFur, new Color(220, 180, 170), new Color(200, 150, 60), hb =>
        {
            hb.SetColor(moleFur).Sphere(V(0, 0.16f, 0), V(0.25f, 0.21f, 0.24f), 10, 6);
            hb.SetColor(new Color(255, 160, 170)).Sphere(V(0, 0.12f, 0.24f), V(0.08f, 0.07f, 0.07f), 6, 4);
            hb.SetColor(Pal.Black).Box(V(-0.08f, 0.22f, 0.21f), V(0.05f, 0.03f, 0.02f));
            hb.SetColor(Pal.Black).Box(V(0.08f, 0.22f, 0.21f), V(0.05f, 0.03f, 0.02f));
            hb.SetColor(Pal.Gold).Sphere(V(0, 0.34f, 0), V(0.26f, 0.12f, 0.26f), 10, 4); // hard hat
            hb.SetColor(new Color(255, 250, 200)).Box(V(0, 0.36f, 0.25f), V(0.1f, 0.08f, 0.04f));
        }, 0.9f, eb =>
        {
            eb.SetColor(Pal.WoodDark).Push(Rz(0.3f) * T(0.34f, 0.2f, 0.1f)).Cylinder(V(0, 0, 0), 0.025f, 0.025f, 0.8f, 5).Pop();
            eb.SetColor(Pal.Steel).Box(V(0.55f, 0.95f, 0.1f), V(0.35f, 0.06f, 0.06f));
        });

        b = new MeshBuilder();
        b.SetColor(new Color(50, 36, 34)).Cylinder(V(0, 0, 0), 0.15f, 0.08f, 1.5f, 6);
        b.Push(Rz(0.8f) * T(0.05f, 0.9f, 0)).Cylinder(V(0, 0, 0), 0.06f, 0.02f, 0.6f, 5).Pop();
        b.Push(Rz(-0.9f) * T(-0.05f, 1.1f, 0.02f)).Cylinder(V(0, 0, 0), 0.05f, 0.02f, 0.5f, 5).Pop();
        b.Push(Rx(0.8f) * T(0, 0.6f, 0.05f)).Cylinder(V(0, 0, 0), 0.05f, 0.02f, 0.4f, 5).Pop();
        CharredTree = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(46, 40, 56)).Sphere(V(0, 0.35f, 0), V(0.5f, 0.45f, 0.46f), 6, 4);
        b.SetColor(new Color(90, 70, 120)).Pyramid(V(0.15f, 0.5f, 0.1f), new Vector2(0.18f, 0.18f), V(0.2f, 0.95f, 0.12f));
        ObsidianRock = b.Build();

        ObsidianArch = Recolor(Arch, new() { [Pal.Stone] = new Color(60, 50, 64), [Pal.StoneDark] = new Color(40, 32, 44), [Pal.Moss] = new Color(255, 110, 40), [Pal.Gold] = new Color(255, 160, 60) });
        ObsidianPillar = Recolor(Pillar, new() { [Pal.Stone] = new Color(60, 50, 64), [Pal.StoneDark] = new Color(255, 110, 40) });

        b = new MeshBuilder();
        b.SetColor(new Color(255, 120, 50)).Cylinder(V(0, 0, 0), 0.16f, 0, 0.7f, 5);
        b.SetColor(new Color(240, 80, 40)).Push(Rz(0.5f) * T(0.12f, 0, 0)).Cylinder(V(0, 0, 0), 0.1f, 0, 0.45f, 5).Pop();
        Crystal = b.Build();
    }

    /// <summary>Copies a mesh, swapping some of its colours.</summary>
    public static Mesh Recolor(Mesh src, Dictionary<Color, Color> map)
    {
        var m = new Mesh
        {
            Positions = src.Positions,
            Normals = src.Normals,
            OutlineNormals = src.OutlineNormals,
            Bounds = src.Bounds,
            Colors = src.Colors.Select(c => map.TryGetValue(c, out var n) ? n : c).ToArray(),
        };
        return m;
    }

    public static readonly Color Ice = new(170, 225, 250);
    public static readonly Color IceDeep = new(110, 180, 230);
    public static readonly Color Snow = new(240, 246, 252);

    private static void BuildFrost()
    {
        var b = new MeshBuilder();
        // hookshot: points along +Z
        b.SetColor(Pal.RockDark).Box(V(0, 0, 0), V(0.12f, 0.12f, 0.34f));
        b.SetColor(Pal.Leather).Box(V(0, -0.1f, -0.06f), V(0.07f, 0.16f, 0.07f));
        b.SetColor(Pal.Gold).Cylinder(V(0, 0, 0.12f), 0.08f, 0.08f, 0.06f, 8);
        b.Push(Matrix.CreateRotationX(MathHelper.PiOver2) * T(0, 0, 0.2f));
        b.SetColor(Pal.Steel).Cylinder(V(0, 0, 0), 0.05f, 0.05f, 0.08f, 6);
        b.Pop();
        b.SetColor(Pal.Steel).Pyramid(V(0, 0, 0.26f), new Vector2(0.14f, 0.06f), V(0, 0, 0.36f));
        HookshotGun = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Steel).Pyramid(V(0, 0, 0), new Vector2(0.12f, 0.12f), V(0, 0, 0.22f));
        b.SetColor(Pal.Steel).Box(V(-0.08f, 0, -0.02f), V(0.05f, 0.05f, 0.14f));
        b.SetColor(Pal.Steel).Box(V(0.08f, 0, -0.02f), V(0.05f, 0.05f, 0.14f));
        b.SetColor(Pal.Gold).Box(V(0, 0, -0.06f), V(0.2f, 0.06f, 0.05f));
        HookHead = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.2f, 0.17f, 1.1f, 8);
        b.SetColor(Pal.Wood).Cylinder(V(0, 1.1f, 0), 0.2f, 0.2f, 0.06f, 8);
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0.8f, 0), 0.215f, 0.215f, 0.08f, 8);
        foreach (var a in new[] { 0f, MathHelper.PiOver2, MathHelper.Pi, -MathHelper.PiOver2 })
        {
            b.Push(Ry(a));
            b.SetColor(Pal.Gold).Box(V(0, 0.84f, 0.26f), V(0.18f, 0.18f, 0.04f));
            b.SetColor(Pal.Black).Box(V(0, 0.84f, 0.28f), V(0.08f, 0.08f, 0.02f));
            b.Pop();
        }
        HookPost = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(110, 130, 190)).Sphere(V(0, 0, 0), V(0.18f, 0.16f, 0.2f), 8, 5);
        b.SetColor(new Color(110, 130, 190)).Pyramid(V(-0.09f, 0.12f, 0.02f), new Vector2(0.07f, 0.05f), V(-0.12f, 0.27f, 0));
        b.SetColor(new Color(110, 130, 190)).Pyramid(V(0.09f, 0.12f, 0.02f), new Vector2(0.07f, 0.05f), V(0.12f, 0.27f, 0));
        b.SetColor(Color.Yellow).Box(V(-0.06f, 0.04f, 0.18f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(Color.Yellow).Box(V(0.06f, 0.04f, 0.18f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(Color.White).Pyramid(V(-0.04f, -0.05f, 0.17f), new Vector2(0.03f, 0.02f), V(-0.04f, -0.11f, 0.18f));
        b.SetColor(Color.White).Pyramid(V(0.04f, -0.05f, 0.17f), new Vector2(0.03f, 0.02f), V(0.04f, -0.11f, 0.18f));
        BatBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(150, 200, 240));
        b.TriDir(V(0, 0, -0.08f), V(0.45f, 0.05f, -0.12f), V(0, 0, 0.1f), Vector3.Up);
        b.TriDir(V(0, 0, -0.08f), V(0.45f, 0.05f, -0.12f), V(0, 0, 0.1f), Vector3.Down);
        b.TriDir(V(0.45f, 0.05f, -0.12f), V(0.3f, 0, 0.15f), V(0, 0, 0.1f), Vector3.Up);
        b.TriDir(V(0.45f, 0.05f, -0.12f), V(0.3f, 0, 0.15f), V(0, 0, 0.1f), Vector3.Down);
        BatWing = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0, 0), 0.42f, 0.36f, 0.2f, 7);
        b.SetColor(Ice).Cylinder(V(0, 0.15f, 0), 0.22f, 0.0f, 1.1f, 6);
        b.SetColor(IceDeep).Push(Rz(0.5f) * T(0.18f, 0.12f, 0)).Cylinder(V(0, 0, 0), 0.12f, 0, 0.6f, 5).Pop();
        b.SetColor(IceDeep).Push(Rz(-0.5f) * T(-0.18f, 0.12f, 0.05f)).Cylinder(V(0, 0, 0), 0.12f, 0, 0.55f, 5).Pop();
        b.SetColor(Ice).Push(Rx(0.5f) * T(0, 0.12f, 0.18f)).Cylinder(V(0, 0, 0), 0.1f, 0, 0.5f, 5).Pop();
        Turret = b.Build();

        b = new MeshBuilder();
        b.SetColor(Ice).Push(Rx(MathHelper.PiOver2)).Cylinder(V(0, -0.2f, 0), 0.07f, 0.0f, 0.45f, 5).Pop();
        IceShard = b.Build();

        b = new MeshBuilder();
        b.SetColor(Ice).Push(Rx(MathHelper.Pi)).Cylinder(V(0, -1.2f, 0), 0.28f, 0.0f, 1.2f, 6).Pop();
        Icicle = b.Build();

        b = new MeshBuilder();
        b.SetColor(Ice).Box(V(0, 0.75f, 0), V(0.95f, 1.5f, 1.0f));
        b.SetColor(Snow).Box(V(0, 1.52f, 0), V(1.0f, 0.08f, 1.05f));
        b.SetColor(IceDeep).Box(V(0.1f, 0.6f, 0.0f), V(0.5f, 0.6f, 1.02f));
        IceBlock = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(150, 230, 255));
        b.Pyramid(V(0, 0, 0), new Vector2(0.36f, 0.36f), V(0, 0.42f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.36f, 0.36f), V(0, -0.42f, 0));
        b.SetColor(Color.White).Sphere(V(0, 0, 0), 0.16f, 6, 4);
        b.SetColor(new Color(110, 190, 250)).Push(Ry(MathHelper.PiOver4));
        b.Pyramid(V(0, 0, 0), new Vector2(0.5f, 0.12f), V(0, 0.2f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.5f, 0.12f), V(0, -0.2f, 0));
        b.Pop();
        Snowheart = b.Build();

        FrostSlime = Recolor(Slime, new() { [Pal.Slime] = new Color(150, 210, 250), [new Color(170, 240, 150)] = Color.White });
        var frostSkin = new Color(120, 170, 230);
        FrostGoblin = Recolor(Goblin, new() { [Pal.Goblin] = frostSkin, [Pal.Leaf] = Snow, [new Color(130, 90, 60)] = new Color(90, 80, 120) });
        FrostArcher = Recolor(Archer, new() { [new Color(150, 110, 200)] = new Color(200, 210, 240), [new Color(60, 90, 60)] = Snow, [new Color(80, 110, 70)] = new Color(80, 110, 160) });

        // Old Pell, the snowy owl hermit
        Owl = Critter(Snow, new Color(250, 250, 240), new Color(140, 90, 160), hb =>
        {
            hb.SetColor(Snow).Sphere(V(0, 0.2f, 0), V(0.28f, 0.24f, 0.25f), 10, 6);
            hb.SetColor(Color.White).Sphere(V(-0.1f, 0.22f, 0.15f), V(0.11f, 0.11f, 0.08f), 8, 5);
            hb.SetColor(Color.White).Sphere(V(0.1f, 0.22f, 0.15f), V(0.11f, 0.11f, 0.08f), 8, 5);
            hb.SetColor(Pal.Gold).Sphere(V(-0.1f, 0.22f, 0.21f), V(0.06f, 0.06f, 0.03f), 6, 4);
            hb.SetColor(Pal.Gold).Sphere(V(0.1f, 0.22f, 0.21f), V(0.06f, 0.06f, 0.03f), 6, 4);
            hb.SetColor(Pal.Black).Sphere(V(-0.1f, 0.22f, 0.235f), V(0.03f, 0.03f, 0.01f), 5, 3);
            hb.SetColor(Pal.Black).Sphere(V(0.1f, 0.22f, 0.235f), V(0.03f, 0.03f, 0.01f), 5, 3);
            hb.SetColor(Pal.Gold).Pyramid(V(0, 0.15f, 0.2f), new Vector2(0.06f, 0.06f), V(0, 0.08f, 0.3f));
            hb.SetColor(Snow).Pyramid(V(-0.18f, 0.36f, 0), new Vector2(0.08f, 0.06f), V(-0.24f, 0.5f, 0));
            hb.SetColor(Snow).Pyramid(V(0.18f, 0.36f, 0), new Vector2(0.08f, 0.06f), V(0.24f, 0.5f, 0));
            hb.SetColor(Pal.Red).Cylinder(V(0, 0.0f, 0), 0.25f, 0.23f, 0.08f, 10); // scarf
        }, 1f, eb =>
        {
            eb.SetColor(Pal.WoodDark).Cylinder(V(0.36f, 0, 0.12f), 0.03f, 0.03f, 1.0f, 6);
            eb.SetColor(Ice).Sphere(V(0.36f, 1.03f, 0.12f), 0.08f, 6, 4);
        });

        SnowPine = Recolor(PineTree, new() { [new Color(86, 178, 110)] = Snow, [new Color(72, 160, 100)] = new Color(70, 140, 110), [new Color(60, 140, 90)] = new Color(56, 120, 96) });
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.14f, 0.1f, 0.5f, 6);
        b.SetColor(new Color(56, 120, 96)).Cylinder(V(0, 0.4f, 0), 0.72f, 0.0f, 0.9f, 8);
        b.SetColor(Snow).Cylinder(V(0, 0.75f, 0), 0.42f, 0.0f, 0.55f, 8);
        b.SetColor(new Color(66, 132, 104)).Cylinder(V(0, 0.95f, 0), 0.5f, 0.0f, 0.75f, 8);
        b.SetColor(Snow).Cylinder(V(0, 1.3f, 0), 0.3f, 0.0f, 0.5f, 8);
        SnowTree = b.Build();

        SnowBoulder = Recolor(Boulder, new() { [Pal.Moss] = Snow });
        IceArch = Recolor(Arch, new() { [Pal.Stone] = new Color(180, 215, 240), [Pal.StoneDark] = new Color(130, 175, 220), [Pal.Moss] = Snow, [Pal.Gold] = new Color(120, 230, 255) });
        IcePillar = Recolor(Pillar, new() { [Pal.Stone] = new Color(180, 215, 240), [Pal.StoneDark] = new Color(130, 175, 220) });

        b = new MeshBuilder();
        b.SetColor(Snow).Sphere(V(0, 0.32f, 0), 0.34f, 8, 5);
        b.SetColor(Snow).Sphere(V(0, 0.78f, 0), 0.24f, 8, 5);
        b.SetColor(Pal.Black).Box(V(-0.08f, 0.84f, 0.21f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(Pal.Black).Box(V(0.08f, 0.84f, 0.21f), V(0.05f, 0.05f, 0.03f));
        b.SetColor(new Color(250, 140, 40)).Pyramid(V(0, 0.77f, 0.22f), new Vector2(0.06f, 0.06f), V(0, 0.76f, 0.38f));
        b.SetColor(Pal.Red).Cylinder(V(0, 0.6f, 0), 0.22f, 0.2f, 0.07f, 8);
        b.SetColor(Pal.WoodDark).Box(V(0.36f, 0.5f, 0), V(0.3f, 0.04f, 0.04f));
        Snowman = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(200, 120, 80)).Pyramid(V(0, 0, 0), new Vector2(2.2f, 2.0f), V(0, 1.7f, 0));
        b.SetColor(new Color(70, 40, 40)).Box(V(0, 0.4f, 1.0f), V(0.6f, 0.8f, 0.04f));
        b.SetColor(Pal.WoodDark).Box(V(0, 1.75f, 0), V(0.06f, 0.3f, 0.06f));
        Tent = b.Build();

        // Shiverclaw
        var shell = new Color(150, 205, 245);
        var shellDark = new Color(100, 160, 220);
        b = new MeshBuilder();
        b.SetColor(shell).Sphere(V(0, 0.55f, 0), V(1.15f, 0.45f, 1.0f), 12, 6);
        b.SetColor(shellDark).Sphere(V(0, 0.3f, 0), V(1.1f, 0.25f, 0.95f), 12, 4);
        foreach (var (x, z, h) in new[] { (0f, 0f, 0.7f), (-0.45f, 0.2f, 0.5f), (0.45f, 0.2f, 0.5f), (-0.3f, -0.4f, 0.45f), (0.35f, -0.35f, 0.55f), (0f, 0.5f, 0.35f) })
        {
            b.SetColor(Ice).Cylinder(V(x, 0.85f, z), 0.13f, 0.0f, h, 5, true, x * 3);
        }
        // eyes on stalks
        foreach (var sx in new[] { -1f, 1f })
        {
            b.SetColor(shellDark).Cylinder(V(sx * 0.3f, 0.75f, 0.75f), 0.05f, 0.05f, 0.35f, 6);
            b.SetColor(Color.White).Sphere(V(sx * 0.3f, 1.12f, 0.75f), 0.11f, 8, 5);
            b.SetColor(Pal.Black).Sphere(V(sx * 0.3f, 1.12f, 0.85f), 0.05f, 6, 4);
        }
        b.SetColor(new Color(60, 70, 110)).Box(V(0, 0.42f, 0.98f), V(0.5f, 0.06f, 0.06f));
        CrabBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Gold);
        for (int i = 0; i < 8; i++)
        {
            float a = MathHelper.TwoPi * i / 8;
            b.Push(Rz(a) * T(MathF.Cos(a) * 0.17f, MathF.Sin(a) * 0.17f, 0));
            b.Box(V(0, 0, 0), V(0.06f, 0.14f, 0.06f));
            b.Pop();
        }
        b.SetColor(Pal.RockDark).Box(V(0, 0.2f, -0.04f), V(0.1f, 0.12f, 0.06f));
        CrabRing = b.Build();

        b = new MeshBuilder();
        b.SetColor(shellDark).Box(V(0.3f, 0, 0), V(0.6f, 0.1f, 0.1f));
        b.SetColor(shell).Box(V(0.62f, -0.18f, 0), V(0.08f, 0.4f, 0.08f));
        CrabLeg = b.Build();

        b = new MeshBuilder();
        // right claw: arm out to +X then pincer forward
        b.SetColor(shellDark).Box(V(0.15f, 0, 0.1f), V(0.35f, 0.18f, 0.2f));
        b.SetColor(shell).Sphere(V(0.35f, 0.05f, 0.45f), V(0.3f, 0.22f, 0.32f), 8, 5);
        b.SetColor(Ice).Pyramid(V(0.25f, 0.05f, 0.7f), new Vector2(0.12f, 0.14f), V(0.2f, 0.05f, 1.05f));
        b.SetColor(Ice).Pyramid(V(0.45f, 0.05f, 0.7f), new Vector2(0.12f, 0.14f), V(0.5f, 0.05f, 1.0f));
        CrabClaw = b.Build();

        b = new MeshBuilder();
        b.SetColor(shellDark).Sphere(V(0, 0.3f, 0), V(1.15f, 0.35f, 1.0f), 12, 5);
        b.SetColor(new Color(250, 230, 210)).Sphere(V(0, 0.55f, 0), V(0.9f, 0.18f, 0.8f), 10, 4);
        b.SetColor(new Color(240, 160, 160)).Box(V(0, 0.72f, 0), V(0.5f, 0.04f, 0.5f));
        CrabFlipped = b.Build();
    }

    /// <summary>
    /// A two-tile stretch of dungeon wall a bomb could break, front face towards +Z: two courses of blocks with mortar
    /// between, some shoved out, split or sunk, a jagged fissure through them and across the top, and rubble at the foot.
    /// </summary>
    private static Cracked CrackedMasonry(Color top, Color side, Color sideDark, Color mortar, Color fissure)
    {
        var b = new MeshBuilder();
        var c = new MeshBuilder();
        const float h = 1.25f, d = 0.92f, g = 0.025f;
        // the mortar core everything sits in
        b.SetColor(mortar).Box(V(0, (h - 0.02f) / 2, 0), V(1.98f, h - 0.02f, d - 0.06f));
        void Block(float x0, float x1, float y0, float y1, Color c, float out_ = 0, float tilt = 0)
        {
            var size = V(x1 - x0 - g * 2, y1 - y0 - g * 2, d);
            b.SetColor(c).Push(Rz(tilt) * T((x0 + x1) / 2, (y0 + y1) / 2, out_)).Box(V(0, 0, 0), size).Pop();
        }
        void Crack(float x0, float y0, float x1, float y1, float z, float w = 0.04f)
        {
            float len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            c.SetColor(fissure).Push(Rz(MathF.Atan2(y1 - y0, x1 - x0)) * T((x0 + x1) / 2, (y0 + y1) / 2, z)).Box(V(0, 0, 0), V(len + w, w, 0.03f)).Pop();
        }
        void TopCrack(float x0, float z0, float x1, float z1, float w = 0.045f)
        {
            float len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            c.SetColor(fissure).Push(Ry(-MathF.Atan2(z1 - z0, x1 - x0)) * T((x0 + x1) / 2, h + 0.005f, (z0 + z1) / 2)).Box(V(0, 0, 0), V(len + w, 0.012f, w)).Pop();
        }

        // lower course: a sound block, a block split in two with its right half sunk back, a block with its corner gone
        Block(-1.0f, -0.42f, 0, 0.6f, side);
        Block(-0.42f, -0.06f, 0, 0.6f, sideDark, 0.02f, 0.03f);
        Block(-0.06f, 0.32f, 0, 0.6f, side, -0.07f, -0.05f);
        Block(0.32f, 1.0f, 0, 0.38f, sideDark);
        Block(0.32f, 0.74f, 0.38f, 0.6f, sideDark);
        b.SetColor(fissure).Box(V(0.87f, 0.49f, 0.12f), V(0.22f, 0.18f, 0.7f)); // the dark hole where the corner fell out
        // upper course, staggered: the middle block shoved forward and twisted
        Block(-1.0f, -0.2f, 0.6f, h - 0.13f, sideDark);
        Block(-0.2f, 0.5f, 0.6f, h - 0.13f, side, 0.05f, 0.06f);
        Block(0.5f, 1.0f, 0.6f, h - 0.13f, side);
        // the capstones, cracked through
        b.SetColor(top).Box(V(-0.5f, h - 0.065f, 0), V(0.97f, 0.13f, d + 0.02f));
        b.SetColor(top).Push(Rz(-0.04f) * T(0.5f, h - 0.065f, 0.02f)).Box(V(0, 0, 0), V(0.95f, 0.13f, d)).Pop();
        TopCrack(-0.02f, 0.47f, -0.12f, 0.15f, 0.07f);
        TopCrack(-0.12f, 0.15f, 0.06f, -0.2f, 0.04f);
        TopCrack(-0.12f, 0.15f, -0.4f, 0.05f, 0.025f);
        // the fissure zig-zagging down the face
        float zf = d / 2 + 0.02f;
        Crack(-0.05f, h - 0.13f, -0.22f, 0.92f, zf + 0.04f, 0.07f);
        Crack(-0.22f, 0.92f, -0.08f, 0.66f, zf + 0.04f, 0.06f);
        Crack(-0.08f, 0.66f, -0.3f, 0.36f, zf, 0.05f);
        Crack(-0.3f, 0.36f, -0.14f, 0.0f, zf, 0.035f);
        Crack(-0.22f, 0.92f, -0.55f, 0.8f, zf, 0.025f);
        Crack(-0.3f, 0.36f, -0.7f, 0.22f, zf, 0.025f);
        Crack(0.62f, 0.38f, 0.5f, 0.12f, zf, 0.025f);
        // rubble that has dropped out at the foot
        b.SetColor(sideDark).Push(Ry(0.4f) * T(0.86f, 0.06f, d / 2 + 0.16f)).Sphere(V(0, 0, 0), V(0.11f, 0.08f, 0.09f), 5, 3).Pop();
        b.SetColor(side).Push(Ry(1.2f) * T(0.62f, 0.04f, d / 2 + 0.26f)).Sphere(V(0, 0, 0), V(0.07f, 0.05f, 0.06f), 5, 3).Pop();
        b.SetColor(side).Push(Ry(0.2f) * T(-0.24f, 0.04f, d / 2 + 0.14f)).Sphere(V(0, 0, 0), V(0.08f, 0.05f, 0.07f), 5, 3).Pop();
        b.SetColor(sideDark).Push(Ry(0.9f) * T(-0.5f, 0.03f, d / 2 + 0.24f)).Sphere(V(0, 0, 0), V(0.05f, 0.04f, 0.05f), 5, 3).Pop();
        return new Cracked(b.Build(), c.Build());
    }

    /// <summary>
    /// A boulder a bomb could break: two faceted halves leaning apart round a dark core, so the split shows as a real
    /// fissure, with a chunk broken off the front, rubble at its foot and a hairline crack across the left half.
    /// </summary>
    private static Cracked SplitBoulder(Color rock, Color dark, Color light, Color accent, bool crystal, Color fissure)
    {
        var b = new MeshBuilder();
        void Lump(Color c, Vector3 at, Vector3 radii, float yaw, float tilt, int slices = 6, int stacks = 4) =>
            b.SetColor(c).Push(Rz(tilt) * Ry(yaw) * Matrix.CreateTranslation(at)).Sphere(V(0, 0, 0), radii, slices, stacks).Pop();

        // the dark heart of the split, seen through the gap between the halves
        Lump(fissure, V(0.02f, 0.4f, 0.02f), V(0.3f, 0.36f, 0.34f), 0.3f, 0, 6, 4);
        // the two halves, leaning away from each other
        Lump(rock, V(-0.23f, 0.42f, -0.02f), V(0.33f, 0.43f, 0.44f), 0.5f, 0.14f);
        Lump(dark, V(0.26f, 0.37f, 0.03f), V(0.3f, 0.38f, 0.42f), -0.35f, -0.16f);
        // a lighter cap on the left half where the light catches, and a chunk split off the front right
        Lump(light, V(-0.27f, 0.7f, -0.06f), V(0.22f, 0.12f, 0.26f), 0.9f, 0.12f, 5, 3);
        Lump(rock, V(0.2f, 0.2f, 0.36f), V(0.17f, 0.15f, 0.13f), 1.1f, 0.2f, 5, 3);
        // rubble knocked loose at its foot
        Lump(dark, V(-0.42f, 0.06f, 0.4f), V(0.09f, 0.07f, 0.08f), 0.4f, 0, 5, 3);
        Lump(rock, V(0.48f, 0.05f, 0.3f), V(0.07f, 0.05f, 0.07f), 1.3f, 0, 5, 3);
        Lump(light, V(-0.05f, 0.04f, 0.5f), V(0.06f, 0.04f, 0.05f), 0.2f, 0, 5, 3);
        // a jagged hairline across the front of the left half
        var c = new MeshBuilder();
        c.SetColor(fissure);
        c.Push(Rz(0.9f) * Ry(-0.5f) * T(-0.36f, 0.55f, 0.33f)).Box(V(0, 0, 0), V(0.14f, 0.03f, 0.06f)).Pop();
        c.Push(Rz(-0.5f) * Ry(-0.3f) * T(-0.27f, 0.45f, 0.39f)).Box(V(0, 0, 0), V(0.12f, 0.03f, 0.06f)).Pop();
        c.Push(Rz(1.1f) * Ry(-0.15f) * T(-0.2f, 0.34f, 0.41f)).Box(V(0, 0, 0), V(0.1f, 0.03f, 0.06f)).Pop();
        if (crystal)
            b.SetColor(accent).Pyramid(V(0.03f, 0.55f, 0.05f), new Vector2(0.12f, 0.12f), V(0.06f, 0.92f, 0.08f));
        else
            Lump(accent, V(-0.2f, 0.82f, -0.12f), V(0.16f, 0.05f, 0.14f), 0.3f, 0.1f, 6, 3); // moss on the top
        return new Cracked(b.Build(), c.Build());
    }

    private static Matrix T(float x, float y, float z) => Matrix.CreateTranslation(x, y, z);
    private static Matrix S(float x, float y, float z) => Matrix.CreateScale(x, y, z);
    private static Matrix Rx(float a) => Matrix.CreateRotationX(a);
    private static Matrix Ry(float a) => Matrix.CreateRotationY(a);
    private static Matrix Rz(float a) => Matrix.CreateRotationZ(a);
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ---------------------------------------------------------------- hero
    private static void BuildPip()
    {
        var b = new MeshBuilder();
        // torso: tunic with belt and cream chest fur
        b.SetColor(Pal.Tunic).Cylinder(V(0, 0.28f, 0), 0.26f, 0.2f, 0.34f, 8);
        b.SetColor(Pal.TunicDark).Cylinder(V(0, 0.22f, 0), 0.29f, 0.27f, 0.1f, 8);
        b.SetColor(Pal.Leather).Cylinder(V(0, 0.36f, 0), 0.245f, 0.24f, 0.06f, 8);
        b.SetColor(Pal.Gold).Box(V(0, 0.39f, 0.24f), V(0.08f, 0.06f, 0.03f));
        b.SetColor(Pal.Cream).Sphere(V(0, 0.56f, 0.1f), V(0.13f, 0.1f, 0.1f), 6, 4);
        b.SetColor(Pal.TunicDark).Cylinder(V(0, 0.6f, 0), 0.17f, 0.12f, 0.06f, 8); // collar
        PipBody = b.Build();

        b = new MeshBuilder();
        // head pivot is at the neck; big cartoon head
        b.SetColor(Pal.FoxOrange).Sphere(V(0, 0.22f, 0), V(0.27f, 0.24f, 0.25f), 10, 6);
        b.SetColor(Pal.Cream).Sphere(V(0, 0.14f, 0.13f), V(0.2f, 0.12f, 0.15f), 8, 5); // cheeks
        b.SetColor(Pal.Cream).Pyramid(V(0, 0.12f, 0.2f), new Vector2(0.18f, 0.16f), V(0, 0.15f, 0.42f)); // snout
        b.SetColor(Pal.Black).Sphere(V(0, 0.16f, 0.42f), 0.045f, 6, 4); // nose
        b.SetColor(Pal.Black).Box(V(-0.1f, 0.26f, 0.22f), V(0.06f, 0.1f, 0.04f)); // eyes
        b.SetColor(Pal.Black).Box(V(0.1f, 0.26f, 0.22f), V(0.06f, 0.1f, 0.04f));
        b.SetColor(Color.White).Box(V(-0.09f, 0.29f, 0.245f), V(0.025f, 0.03f, 0.01f));
        b.SetColor(Color.White).Box(V(0.11f, 0.29f, 0.245f), V(0.025f, 0.03f, 0.01f));
        // ears
        foreach (var sx in new[] { -1f, 1f })
        {
            b.Push(T(sx * 0.15f, 0.36f, -0.02f) * Matrix.Identity);
            b.Push(Rz(-sx * 0.25f));
            b.SetColor(Pal.FoxOrange).Pyramid(V(0, 0, 0), new Vector2(0.16f, 0.1f), V(0, 0.28f, 0));
            b.SetColor(Pal.Black).Pyramid(V(0, 0.17f, 0), new Vector2(0.065f, 0.04f), V(0, 0.29f, 0));
            b.Pop().Pop();
        }
        // little green cap
        b.SetColor(Pal.Tunic).Push(T(0, 0.38f, -0.05f) * Matrix.Identity);
        b.Push(Rx(-0.5f));
        b.Cylinder(V(0, 0, 0), 0.13f, 0.0f, 0.36f, 6);
        b.Pop().Pop();
        PipHead = b.Build();

        b = new MeshBuilder();
        b.Push(Rx(-0.9f));
        b.SetColor(Pal.FoxOrange).Sphere(V(0, 0.22f, 0), V(0.12f, 0.24f, 0.12f), 8, 5);
        b.SetColor(Pal.Cream).Sphere(V(0, 0.44f, 0), V(0.085f, 0.1f, 0.085f), 6, 4);
        b.Pop();
        PipTail = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.FoxDark).Box(V(0, -0.1f, 0), V(0.1f, 0.18f, 0.1f));
        b.SetColor(Pal.Leather).Box(V(0, -0.22f, 0.03f), V(0.12f, 0.08f, 0.16f));
        PipLeg = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.FoxOrange).Cylinder(V(0, -0.2f, 0), 0.05f, 0.06f, 0.2f, 6);
        b.SetColor(Pal.Cream).Sphere(V(0, -0.22f, 0), 0.065f, 6, 4);
        PipArm = b.Build();

        b = new MeshBuilder();
        // sword points along +Y from the grip
        b.SetColor(Pal.Leather).Cylinder(V(0, -0.08f, 0), 0.03f, 0.03f, 0.16f, 6);
        b.SetColor(Pal.Gold).Box(V(0, 0.1f, 0), V(0.2f, 0.04f, 0.06f));
        b.SetColor(Pal.Gold).Sphere(V(0, -0.1f, 0), 0.04f, 6, 4);
        b.SetColor(Pal.Steel).Box(V(0, 0.38f, 0), V(0.08f, 0.52f, 0.025f));
        b.SetColor(Pal.Steel).Pyramid(V(0, 0.64f, 0), new Vector2(0.08f, 0.025f), V(0, 0.74f, 0));
        Sword = b.Build();

        b = new MeshBuilder();
        // the Ember Blade: Dagny's forging of Rowan's sword with ember ore, a little longer, with a glowing edge
        b.SetColor(new Color(60, 44, 50)).Cylinder(V(0, -0.08f, 0), 0.032f, 0.032f, 0.16f, 6);
        b.SetColor(Pal.Gold).Box(V(0, 0.1f, 0), V(0.24f, 0.05f, 0.07f));
        b.SetColor(new Color(232, 96, 60)).Sphere(V(0, 0.1f, 0.035f), 0.035f, 5, 3);
        b.SetColor(Pal.Gold).Sphere(V(0, -0.1f, 0), 0.045f, 6, 4);
        b.SetColor(new Color(214, 92, 58)).Box(V(0, 0.4f, 0), V(0.09f, 0.56f, 0.03f));
        b.SetColor(new Color(255, 204, 120)).Box(V(0, 0.4f, 0), V(0.035f, 0.5f, 0.034f));
        b.SetColor(new Color(214, 92, 58)).Pyramid(V(0, 0.68f, 0), new Vector2(0.09f, 0.03f), V(0, 0.8f, 0));
        EmberBlade = b.Build();

        b = new MeshBuilder();
        b.Push(Rx(MathHelper.PiOver2));
        b.SetColor(Pal.Wood).Cylinder(V(0, -0.03f, 0), 0.2f, 0.2f, 0.06f, 10);
        b.SetColor(Pal.Steel).Cylinder(V(0, -0.035f, 0), 0.21f, 0.21f, 0.03f, 10);
        b.SetColor(Pal.Gold).Cylinder(V(0, 0.03f, 0), 0.08f, 0.05f, 0.04f, 8);
        b.Pop();
        Shield = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Wood);
        for (int i = 0; i < 6; i++)
        {
            float a0 = -0.9f + 1.8f * i / 6, a1 = -0.9f + 1.8f * (i + 1) / 6;
            var p0 = V(0, MathF.Sin(a0) * 0.4f, MathF.Cos(a0) * 0.16f);
            var p1 = V(0, MathF.Sin(a1) * 0.4f, MathF.Cos(a1) * 0.16f);
            var mid = (p0 + p1) / 2;
            var len = (p1 - p0).Length();
            float ang = MathF.Atan2(p1.Z - p0.Z, p1.Y - p0.Y);
            b.Push(Rx(ang) * T(mid.X, mid.Y, mid.Z));
            b.Box(Vector3.Zero, V(0.05f, len + 0.02f, 0.05f));
            b.Pop();
        }
        b.SetColor(Color.White).Box(V(0, 0, 0.0f), V(0.01f, 0.72f, 0.01f));
        b.SetColor(Pal.Leather).Box(V(0, 0, 0.16f), V(0.07f, 0.12f, 0.07f));
        Bow = b.Build();
        BowPickup = Bow;

        b = new MeshBuilder();
        b.SetColor(Pal.Wood).Box(V(0, 0, 0), V(0.035f, 0.035f, 0.6f));
        b.SetColor(Pal.Steel).Pyramid(V(0, 0, 0.3f), new Vector2(0.08f, 0.08f), V(0, 0, 0.42f));
        b.SetColor(Color.White).Box(V(0, 0, -0.26f), V(0.12f, 0.02f, 0.1f));
        ArrowMesh = b.Build();
    }

    // ---------------------------------------------------------------- NPCs
    private static Mesh Critter(Color body, Color belly, Color clothes, Action<MeshBuilder> head, float height = 1f, Action<MeshBuilder> extra = null)
    {
        var b = new MeshBuilder();
        b.Push(S(height, height, height));
        b.SetColor(clothes).Cylinder(V(0, 0.05f, 0), 0.3f, 0.22f, 0.5f, 8);
        b.SetColor(belly).Sphere(V(0, 0.5f, 0.1f), V(0.14f, 0.1f, 0.1f), 6, 4);
        b.SetColor(body).Box(V(-0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.18f));
        b.SetColor(body).Box(V(0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.18f));
        b.SetColor(body).Sphere(V(-0.28f, 0.32f, 0.05f), V(0.07f, 0.13f, 0.07f), 6, 4);
        b.SetColor(body).Sphere(V(0.28f, 0.32f, 0.05f), V(0.07f, 0.13f, 0.07f), 6, 4);
        b.Push(T(0, 0.58f, 0));
        head(b);
        b.Pop();
        extra?.Invoke(b);
        b.Pop();
        return b.Build();
    }

    private static void Eyes(MeshBuilder b, float y, float z, float spread = 0.1f)
    {
        b.SetColor(Pal.Black).Box(V(-spread, y, z), V(0.055f, 0.09f, 0.04f));
        b.SetColor(Pal.Black).Box(V(spread, y, z), V(0.055f, 0.09f, 0.04f));
        b.SetColor(Color.White).Box(V(-spread + 0.01f, y + 0.025f, z + 0.022f), V(0.02f, 0.025f, 0.01f));
        b.SetColor(Color.White).Box(V(spread + 0.01f, y + 0.025f, z + 0.022f), V(0.02f, 0.025f, 0.01f));
    }

    private static void BuildNpcs()
    {
        // Elder Rowan: an old badger with a walking stick and a long white beard
        var badger = new Color(120, 120, 130);
        Elder = Critter(badger, Pal.Cream, new Color(120, 90, 160), b =>
        {
            b.SetColor(badger).Sphere(V(0, 0.2f, 0), V(0.26f, 0.22f, 0.24f), 10, 6);
            b.SetColor(Color.White).Box(V(0, 0.32f, 0.08f), V(0.1f, 0.1f, 0.32f));
            b.SetColor(Pal.Black).Box(V(-0.15f, 0.22f, 0.12f), V(0.08f, 0.1f, 0.2f));
            b.SetColor(Pal.Black).Box(V(0.15f, 0.22f, 0.12f), V(0.08f, 0.1f, 0.2f));
            b.SetColor(Color.White).Pyramid(V(0, 0.02f, 0.18f), new Vector2(0.24f, 0.08f), V(0, -0.3f, 0.24f));
            b.SetColor(Pal.Black).Sphere(V(0, 0.16f, 0.25f), 0.045f, 6, 4);
            b.SetColor(Pal.Steel).Box(V(-0.08f, 0.24f, 0.235f), V(0.07f, 0.05f, 0.02f));
            b.SetColor(Pal.Steel).Box(V(0.08f, 0.24f, 0.235f), V(0.07f, 0.05f, 0.02f));
            b.SetColor(badger).Sphere(V(-0.2f, 0.38f, -0.02f), 0.07f, 6, 4);
            b.SetColor(badger).Sphere(V(0.2f, 0.38f, -0.02f), 0.07f, 6, 4);
        }, 1f, b =>
        {
            b.SetColor(Pal.WoodDark).Cylinder(V(0.36f, 0, 0.12f), 0.03f, 0.03f, 0.95f, 6);
            b.SetColor(Pal.Leaf).Sphere(V(0.36f, 0.97f, 0.12f), 0.07f, 6, 4);
        });

        // Mira: a hedgehog shopkeeper with an apron
        var hedge = new Color(170, 120, 80);
        Shopkeeper = Critter(new Color(240, 200, 160), Pal.Cream, new Color(240, 140, 160), b =>
        {
            b.SetColor(new Color(240, 200, 160)).Sphere(V(0, 0.2f, 0.04f), V(0.24f, 0.22f, 0.22f), 10, 6);
            b.SetColor(new Color(240, 200, 160)).Pyramid(V(0, 0.15f, 0.18f), new Vector2(0.14f, 0.12f), V(0, 0.13f, 0.38f));
            b.SetColor(Pal.Black).Sphere(V(0, 0.14f, 0.38f), 0.04f, 6, 4);
            Eyes(b, 0.25f, 0.22f, 0.09f);
            b.SetColor(hedge);
            for (int i = 0; i < 9; i++)
            {
                float a = -1.2f + 2.4f * i / 8;
                b.Push(Rx(-0.4f - 0.3f * (i % 2)) * Ry(a) * T(0, 0.22f, -0.05f));
                b.Pyramid(V(0, 0, 0), new Vector2(0.14f, 0.14f), V(0, 0.08f, -0.34f));
                b.Pop();
            }
            b.SetColor(Pal.Pink).Sphere(V(0.12f, 0.42f, 0.04f), 0.06f, 6, 4);
        }, 0.9f, b =>
        {
            b.SetColor(Color.White).Box(V(0, 0.25f, 0.24f), V(0.32f, 0.36f, 0.04f));
        });

        // Tobbin: a frog in a fisher's hat
        var frog = new Color(110, 190, 100);
        Fisher = Critter(frog, new Color(230, 240, 170), new Color(80, 120, 190), b =>
        {
            b.SetColor(frog).Sphere(V(0, 0.15f, 0), V(0.3f, 0.18f, 0.26f), 10, 6);
            b.SetColor(frog).Sphere(V(-0.14f, 0.3f, 0.08f), 0.1f, 8, 5);
            b.SetColor(frog).Sphere(V(0.14f, 0.3f, 0.08f), 0.1f, 8, 5);
            b.SetColor(Pal.Black).Sphere(V(-0.14f, 0.32f, 0.16f), 0.045f, 6, 4);
            b.SetColor(Pal.Black).Sphere(V(0.14f, 0.32f, 0.16f), 0.045f, 6, 4);
            b.SetColor(new Color(220, 90, 90)).Box(V(0, 0.08f, 0.22f), V(0.24f, 0.03f, 0.06f));
            b.SetColor(new Color(220, 200, 120)).Cylinder(V(0, 0.36f, -0.06f), 0.34f, 0.3f, 0.04f, 10);
            b.SetColor(new Color(220, 200, 120)).Cylinder(V(0, 0.38f, -0.06f), 0.18f, 0.14f, 0.14f, 10);
        }, 0.95f, b =>
        {
            b.Push(Rx(0.5f) * T(0.34f, 0.25f, 0.1f));
            b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.02f, 0.015f, 1.2f, 5);
            b.Pop();
        });

        // Wren: a small grey mouse kid
        var mouse = new Color(190, 180, 190);
        Kid = Critter(mouse, Pal.Cream, new Color(250, 200, 70), b =>
        {
            b.SetColor(mouse).Sphere(V(0, 0.18f, 0), V(0.22f, 0.2f, 0.21f), 10, 6);
            b.SetColor(mouse).Pyramid(V(0, 0.13f, 0.14f), new Vector2(0.12f, 0.12f), V(0, 0.12f, 0.34f));
            b.SetColor(Pal.Pink).Sphere(V(0, 0.12f, 0.34f), 0.035f, 6, 4);
            Eyes(b, 0.22f, 0.19f, 0.08f);
            b.SetColor(mouse).Cylinder(V(-0.2f, 0.28f, 0), 0.13f, 0.13f, 0.03f, 10);
            b.SetColor(mouse).Cylinder(V(0.2f, 0.28f, 0), 0.13f, 0.13f, 0.03f, 10);
            b.Push(Rx(MathHelper.PiOver2) * T(-0.22f, 0.36f, 0.0f));
            b.SetColor(Pal.Pink).Cylinder(V(0, 0, 0), 0.1f, 0.1f, 0.02f, 10);
            b.Pop();
            b.Push(Rx(MathHelper.PiOver2) * T(0.22f, 0.36f, 0.0f));
            b.SetColor(Pal.Pink).Cylinder(V(0, 0, 0), 0.1f, 0.1f, 0.02f, 10);
            b.Pop();
        }, 0.75f);
    }

    // ---------------------------------------------------------------- enemies
    private static void BuildEnemies()
    {
        var b = new MeshBuilder();
        b.SetColor(Pal.Slime).Sphere(V(0, 0.28f, 0), V(0.38f, 0.3f, 0.38f), 10, 6);
        b.SetColor(new Color(170, 240, 150)).Sphere(V(-0.12f, 0.46f, 0.12f), V(0.08f, 0.05f, 0.08f), 6, 4);
        Eyes(b, 0.36f, 0.32f, 0.12f);
        b.SetColor(Pal.Black).Box(V(0, 0.22f, 0.36f), V(0.12f, 0.03f, 0.02f));
        Slime = b.Build();

        // Spear goblin: a squat red imp with a leaf helmet
        b = new MeshBuilder();
        b.SetColor(new Color(130, 90, 60)).Cylinder(V(0, 0.1f, 0), 0.26f, 0.2f, 0.36f, 8);
        b.SetColor(Pal.Goblin).Sphere(V(0, 0.68f, 0), V(0.26f, 0.24f, 0.24f), 10, 6);
        b.SetColor(Pal.Goblin).Pyramid(V(-0.24f, 0.7f, 0), new Vector2(0.1f, 0.1f), V(-0.46f, 0.8f, -0.02f));
        b.SetColor(Pal.Goblin).Pyramid(V(0.24f, 0.7f, 0), new Vector2(0.1f, 0.1f), V(0.46f, 0.8f, -0.02f));
        b.SetColor(Color.Yellow).Box(V(-0.09f, 0.72f, 0.21f), V(0.07f, 0.06f, 0.04f));
        b.SetColor(Color.Yellow).Box(V(0.09f, 0.72f, 0.21f), V(0.07f, 0.06f, 0.04f));
        b.SetColor(Pal.Black).Box(V(-0.09f, 0.72f, 0.235f), V(0.03f, 0.05f, 0.01f));
        b.SetColor(Pal.Black).Box(V(0.09f, 0.72f, 0.235f), V(0.03f, 0.05f, 0.01f));
        b.SetColor(Color.White).Pyramid(V(-0.07f, 0.58f, 0.2f), new Vector2(0.04f, 0.03f), V(-0.07f, 0.64f, 0.21f));
        b.SetColor(Color.White).Pyramid(V(0.07f, 0.58f, 0.2f), new Vector2(0.04f, 0.03f), V(0.07f, 0.64f, 0.21f));
        b.SetColor(Pal.Leaf).Sphere(V(0, 0.86f, -0.02f), V(0.27f, 0.1f, 0.27f), 8, 4);
        b.SetColor(Pal.Goblin).Box(V(-0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.16f));
        b.SetColor(Pal.Goblin).Box(V(0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.16f));
        Goblin = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0, 0.2f), V(0.04f, 0.04f, 1.1f));
        b.SetColor(Pal.Steel).Pyramid(V(0, 0, 0.75f), new Vector2(0.1f, 0.04f), V(0, 0, 0.95f));
        GoblinSpear = b.Build();

        b = new MeshBuilder();
        var archerSkin = new Color(150, 110, 200);
        b.SetColor(new Color(80, 110, 70)).Cylinder(V(0, 0.1f, 0), 0.24f, 0.2f, 0.36f, 8);
        b.SetColor(archerSkin).Sphere(V(0, 0.68f, 0), V(0.25f, 0.23f, 0.23f), 10, 6);
        b.SetColor(archerSkin).Pyramid(V(-0.22f, 0.7f, 0), new Vector2(0.1f, 0.1f), V(-0.44f, 0.84f, -0.02f));
        b.SetColor(archerSkin).Pyramid(V(0.22f, 0.7f, 0), new Vector2(0.1f, 0.1f), V(0.44f, 0.84f, -0.02f));
        b.SetColor(Color.Yellow).Box(V(-0.09f, 0.72f, 0.2f), V(0.07f, 0.06f, 0.04f));
        b.SetColor(Color.Yellow).Box(V(0.09f, 0.72f, 0.2f), V(0.07f, 0.06f, 0.04f));
        b.SetColor(Pal.Black).Box(V(-0.09f, 0.72f, 0.225f), V(0.03f, 0.05f, 0.01f));
        b.SetColor(Pal.Black).Box(V(0.09f, 0.72f, 0.225f), V(0.03f, 0.05f, 0.01f));
        b.SetColor(new Color(60, 90, 60)).Cylinder(V(0, 0.8f, -0.03f), 0.27f, 0.0f, 0.4f, 8); // hood
        b.SetColor(archerSkin).Box(V(-0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.16f));
        b.SetColor(archerSkin).Box(V(0.12f, 0.04f, 0.05f), V(0.12f, 0.08f, 0.16f));
        b.Push(T(0.3f, 0.4f, 0.12f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0, 0), V(0.04f, 0.6f, 0.04f));
        b.Pop();
        Archer = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Beetle).Sphere(V(0, 0.32f, -0.05f), V(0.42f, 0.28f, 0.5f), 10, 6);
        b.SetColor(new Color(110, 140, 220)).Box(V(0, 0.58f, -0.05f), V(0.04f, 0.04f, 0.8f));
        b.SetColor(new Color(40, 40, 60)).Sphere(V(0, 0.25f, 0.42f), V(0.22f, 0.16f, 0.16f), 8, 5);
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.32f, 0.52f), new Vector2(0.1f, 0.1f), V(0, 0.55f, 0.78f));
        b.SetColor(Color.Red).Box(V(-0.09f, 0.3f, 0.56f), V(0.06f, 0.05f, 0.03f));
        b.SetColor(Color.Red).Box(V(0.09f, 0.3f, 0.56f), V(0.06f, 0.05f, 0.03f));
        b.SetColor(new Color(40, 40, 60));
        foreach (var sx in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
                b.Box(V(sx * 0.42f, 0.08f, -0.25f + i * 0.25f), V(0.18f, 0.06f, 0.06f));
        BeetleBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(220, 200, 150)).Sphere(V(0, 0.22f, -0.05f), V(0.4f, 0.24f, 0.48f), 10, 6);
        b.SetColor(new Color(40, 40, 60));
        foreach (var sx in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
                b.Box(V(sx * 0.25f, 0.5f, -0.25f + i * 0.25f), V(0.06f, 0.18f, 0.06f));
        b.SetColor(Pal.Beetle).Sphere(V(0, 0.08f, -0.05f), V(0.42f, 0.12f, 0.5f), 10, 4);
        BeetleFlipped = b.Build();

        // Gravelmaw, the ruin guardian
        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(0, 1.2f, 0), V(1.9f, 1.4f, 1.3f));
        b.SetColor(Pal.Moss).Box(V(0, 1.95f, 0), V(1.95f, 0.15f, 1.35f));
        b.SetColor(Pal.StoneDark).Box(V(0, 0.45f, 0), V(1.4f, 0.4f, 1.0f));
        b.SetColor(Pal.StoneDark).Box(V(-0.5f, 0.2f, 0.1f), V(0.55f, 0.4f, 0.8f));
        b.SetColor(Pal.StoneDark).Box(V(0.5f, 0.2f, 0.1f), V(0.55f, 0.4f, 0.8f));
        b.SetColor(Pal.Gold).Box(V(0, 1.2f, 0.66f), V(0.7f, 0.7f, 0.04f));
        b.SetColor(Pal.StoneDark).Box(V(0, 1.2f, 0.66f), V(0.56f, 0.56f, 0.06f));
        GolemBody = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(0, 0.4f, 0), V(1.0f, 0.8f, 0.9f));
        b.SetColor(Pal.Moss).Box(V(0, 0.85f, 0), V(1.05f, 0.12f, 0.95f));
        b.SetColor(Pal.StoneDark).Box(V(0, 0.15f, 0.42f), V(0.7f, 0.12f, 0.1f));
        b.SetColor(new Color(255, 120, 60)).Box(V(-0.22f, 0.5f, 0.46f), V(0.18f, 0.12f, 0.04f));
        b.SetColor(new Color(255, 120, 60)).Box(V(0.22f, 0.5f, 0.46f), V(0.18f, 0.12f, 0.04f));
        b.SetColor(Pal.StoneDark).Pyramid(V(-0.45f, 0.8f, 0), new Vector2(0.2f, 0.2f), V(-0.7f, 1.2f, 0));
        b.SetColor(Pal.StoneDark).Pyramid(V(0.45f, 0.8f, 0), new Vector2(0.2f, 0.2f), V(0.7f, 1.2f, 0));
        GolemHead = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(0, -0.4f, 0), V(0.5f, 0.9f, 0.5f));
        b.SetColor(Pal.StoneDark).Box(V(0, -1.0f, 0.05f), V(0.7f, 0.5f, 0.7f));
        b.SetColor(Pal.Moss).Box(V(0, 0.02f, 0), V(0.55f, 0.1f, 0.55f));
        GolemArm = b.Build();

        b = new MeshBuilder();
        b.SetColor(Color.White).Sphere(V(0, 0, 0), V(0.26f, 0.26f, 0.12f), 10, 6);
        b.SetColor(new Color(240, 60, 90)).Sphere(V(0, 0, 0.1f), V(0.13f, 0.13f, 0.05f), 8, 5);
        b.SetColor(Pal.Black).Sphere(V(0, 0, 0.14f), V(0.06f, 0.06f, 0.03f), 6, 4);
        GolemEyeOpen = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.StoneDark).Sphere(V(0, 0, 0), V(0.27f, 0.27f, 0.1f), 10, 6);
        b.SetColor(Pal.Black).Box(V(0, 0, 0.1f), V(0.4f, 0.04f, 0.02f));
        GolemEyeClosed = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Rock).Sphere(V(0, 0, 0), V(0.3f, 0.26f, 0.28f), 6, 4);
        Rock = b.Build();
    }

    // ---------------------------------------------------------------- overworld props
    private static void BuildProps()
    {
        var b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.18f, 0.13f, 0.9f, 7);
        b.SetColor(Pal.Leaf).Sphere(V(0, 1.25f, 0), V(0.72f, 0.6f, 0.72f), 9, 6);
        b.SetColor(Pal.LeafLight).Sphere(V(-0.18f, 1.65f, 0.12f), V(0.45f, 0.4f, 0.45f), 8, 5);
        b.SetColor(Pal.Leaf).Sphere(V(0.32f, 1.05f, 0.2f), V(0.42f, 0.36f, 0.42f), 8, 5);
        b.SetColor(Pal.Red).Sphere(V(0.35f, 1.3f, 0.55f), 0.07f, 6, 4);
        b.SetColor(Pal.Red).Sphere(V(-0.45f, 1.15f, 0.4f), 0.07f, 6, 4);
        Tree = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.14f, 0.1f, 0.5f, 6);
        b.SetColor(new Color(60, 140, 90)).Cylinder(V(0, 0.4f, 0), 0.7f, 0.0f, 0.9f, 8);
        b.SetColor(new Color(72, 160, 100)).Cylinder(V(0, 0.85f, 0), 0.55f, 0.0f, 0.8f, 8);
        b.SetColor(new Color(86, 178, 110)).Cylinder(V(0, 1.3f, 0), 0.38f, 0.0f, 0.7f, 8);
        PineTree = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(70, 170, 80)).Sphere(V(0, 0.3f, 0), V(0.45f, 0.34f, 0.45f), 8, 5);
        b.SetColor(new Color(100, 196, 96)).Sphere(V(-0.1f, 0.48f, 0.08f), V(0.25f, 0.18f, 0.25f), 6, 4);
        BushMesh = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Rock).Sphere(V(0, 0.32f, 0), V(0.5f, 0.42f, 0.46f), 6, 4);
        b.SetColor(Pal.Moss).Sphere(V(0.05f, 0.62f, 0), V(0.3f, 0.1f, 0.26f), 6, 3);
        Boulder = b.Build();

        House = BuildHouse(Pal.Roof, Pal.Wall);
        HouseAlt = BuildHouse(new Color(80, 130, 210), new Color(240, 220, 190));

        b = new MeshBuilder();
        b.SetColor(Pal.Wood).Box(V(0, 0.32f, 0), V(1.0f, 0.08f, 0.06f));
        b.SetColor(Pal.Wood).Box(V(0, 0.55f, 0), V(1.0f, 0.08f, 0.06f));
        b.SetColor(Pal.WoodDark).Box(V(-0.45f, 0.35f, 0), V(0.12f, 0.7f, 0.12f));
        Fence = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.35f, 0), V(0.12f, 0.7f, 0.12f));
        FencePost = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.3f, 0), V(0.1f, 0.6f, 0.1f));
        b.SetColor(Pal.Wood).Box(V(0, 0.7f, 0.04f), V(0.7f, 0.42f, 0.08f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.76f, 0.09f), V(0.45f, 0.04f, 0.01f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.66f, 0.09f), V(0.45f, 0.04f, 0.01f));
        Sign = b.Build();

        // Old Pell's owl perch: a weathered post with a crossbar worn by talons
        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.55f, 0), V(0.12f, 1.1f, 0.12f));
        b.SetColor(Pal.Wood).Box(V(0, 1.1f, 0), V(0.62f, 0.07f, 0.1f));
        b.SetColor(Pal.WoodDark).Box(V(-0.24f, 1.02f, 0), V(0.05f, 0.14f, 0.05f));
        b.SetColor(Pal.WoodDark).Box(V(0.24f, 1.02f, 0), V(0.05f, 0.14f, 0.05f));
        b.SetColor(Pal.WoodDark).Box(V(0, 0.05f, 0), V(0.3f, 0.1f, 0.3f));
        OwlPerch = b.Build();

        // one of Pell's owls: a round little tawny owl with ear tufts
        var tawny = new Color(150, 108, 70);
        var buff = new Color(226, 196, 150);
        b = new MeshBuilder();
        b.SetColor(tawny).Sphere(V(0, 0.18f, 0), V(0.16f, 0.18f, 0.15f), 10, 6);
        b.SetColor(buff).Sphere(V(0, 0.15f, 0.07f), V(0.11f, 0.13f, 0.09f), 8, 5);
        b.SetColor(tawny).Sphere(V(0, 0.38f, 0.01f), V(0.15f, 0.13f, 0.14f), 10, 6);
        b.SetColor(buff).Sphere(V(-0.06f, 0.39f, 0.1f), V(0.06f, 0.06f, 0.04f), 6, 4);
        b.SetColor(buff).Sphere(V(0.06f, 0.39f, 0.1f), V(0.06f, 0.06f, 0.04f), 6, 4);
        b.SetColor(Pal.Gold).Sphere(V(-0.06f, 0.39f, 0.13f), V(0.035f, 0.035f, 0.02f), 6, 4);
        b.SetColor(Pal.Gold).Sphere(V(0.06f, 0.39f, 0.13f), V(0.035f, 0.035f, 0.02f), 6, 4);
        b.SetColor(Pal.Black).Sphere(V(-0.06f, 0.39f, 0.145f), V(0.018f, 0.018f, 0.01f), 5, 3);
        b.SetColor(Pal.Black).Sphere(V(0.06f, 0.39f, 0.145f), V(0.018f, 0.018f, 0.01f), 5, 3);
        b.SetColor(Pal.Gold).Pyramid(V(0, 0.34f, 0.12f), new Vector2(0.03f, 0.03f), V(0, 0.3f, 0.17f));
        b.SetColor(tawny).Pyramid(V(-0.09f, 0.47f, 0), new Vector2(0.05f, 0.04f), V(-0.12f, 0.57f, 0));
        b.SetColor(tawny).Pyramid(V(0.09f, 0.47f, 0), new Vector2(0.05f, 0.04f), V(0.12f, 0.57f, 0));
        b.SetColor(Color.Lerp(tawny, Pal.Black, 0.25f)).Sphere(V(-0.15f, 0.18f, -0.01f), V(0.04f, 0.13f, 0.1f), 6, 4);
        b.SetColor(Color.Lerp(tawny, Pal.Black, 0.25f)).Sphere(V(0.15f, 0.18f, -0.01f), V(0.04f, 0.13f, 0.1f), 6, 4);
        b.SetColor(Pal.Gold).Box(V(-0.05f, 0.0f, 0.04f), V(0.05f, 0.03f, 0.07f));
        b.SetColor(Pal.Gold).Box(V(0.05f, 0.0f, 0.04f), V(0.05f, 0.03f, 0.07f));
        PerchOwl = b.Build();

        ChestBase = BuildChestBase(1f, Pal.Wood);
        ChestLid = BuildChestLid(1f, Pal.Wood);
        BigChestBase = BuildChestBase(1.3f, new Color(120, 70, 150));
        BigChestLid = BuildChestLid(1.3f, new Color(120, 70, 150));

        b = new MeshBuilder();
        b.SetColor(new Color(200, 110, 70)).Sphere(V(0, 0.25f, 0), V(0.28f, 0.26f, 0.28f), 8, 5);
        b.SetColor(new Color(170, 90, 60)).Cylinder(V(0, 0.42f, 0), 0.15f, 0.18f, 0.12f, 8);
        b.SetColor(new Color(240, 220, 160)).Cylinder(V(0, 0.2f, 0), 0.285f, 0.285f, 0.06f, 8);
        Pot = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.08f, 0.06f, 0.8f, 6);
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0.75f, 0), 0.12f, 0.2f, 0.15f, 8);
        Torch = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Flame).Cylinder(V(0, 0, 0), 0.16f, 0.0f, 0.42f, 6);
        b.SetColor(new Color(255, 240, 160)).Cylinder(V(0, 0, 0), 0.09f, 0.0f, 0.26f, 6, true, 0.4f);
        Flame = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.4f, 0.45f, 0.35f, 8);
        b.SetColor(Pal.Flame).Cylinder(V(0, 0.35f, 0), 0.3f, 0.0f, 0.5f, 6);
        Brazier = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Leaf).Box(V(0, 0.1f, 0), V(0.03f, 0.2f, 0.03f));
        b.SetColor(Color.White).Sphere(V(0, 0.22f, 0), V(0.08f, 0.04f, 0.08f), 6, 3);
        b.SetColor(Pal.Gold).Sphere(V(0, 0.25f, 0), V(0.04f, 0.02f, 0.04f), 5, 3);
        Flower = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.GrassDark);
        b.Pyramid(V(-0.08f, 0, 0), new Vector2(0.06f, 0.06f), V(-0.12f, 0.22f, 0));
        b.Pyramid(V(0.0f, 0, 0.02f), new Vector2(0.06f, 0.06f), V(0, 0.3f, 0.02f));
        b.Pyramid(V(0.08f, 0, -0.02f), new Vector2(0.06f, 0.06f), V(0.13f, 0.2f, -0.02f));
        GrassTuft = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Rock).Cylinder(V(0, 0, 0), 0.6f, 0.6f, 0.5f, 10);
        b.SetColor(Pal.Water).Cylinder(V(0, 0.5f, 0), 0.45f, 0.45f, 0.01f, 10);
        b.SetColor(Pal.WoodDark).Box(V(-0.5f, 0.9f, 0), V(0.1f, 0.9f, 0.1f));
        b.SetColor(Pal.WoodDark).Box(V(0.5f, 0.9f, 0), V(0.1f, 0.9f, 0.1f));
        b.SetColor(Pal.Roof).Box(V(0, 1.4f, 0), V(1.4f, 0.12f, 0.9f));
        Well = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(-1.25f, 1.2f, 0), V(0.7f, 2.4f, 0.9f));
        b.SetColor(Pal.Stone).Box(V(1.25f, 1.2f, 0), V(0.7f, 2.4f, 0.9f));
        b.SetColor(Pal.StoneDark).Box(V(0, 2.6f, 0), V(3.4f, 0.6f, 1.0f));
        b.SetColor(Pal.Moss).Box(V(0, 2.95f, 0), V(3.5f, 0.12f, 1.05f));
        b.SetColor(Pal.Gold).Sphere(V(0, 2.6f, 0.52f), V(0.22f, 0.22f, 0.06f), 8, 5);
        b.SetColor(Pal.Black).Box(V(0, 1.1f, -0.1f), V(1.8f, 2.2f, 0.4f));
        Arch = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Cylinder(V(0, 0, 0), 0.3f, 0.26f, 1.6f, 8);
        b.SetColor(Pal.StoneDark).Box(V(0, 1.65f, 0), V(0.7f, 0.15f, 0.7f));
        b.SetColor(Pal.StoneDark).Box(V(0, 0.07f, 0), V(0.7f, 0.15f, 0.7f));
        Pillar = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.StoneDark).Box(V(0, 0.2f, 0), V(0.8f, 0.4f, 0.8f));
        b.SetColor(Pal.Stone).Sphere(V(0, 0.75f, 0), V(0.32f, 0.38f, 0.3f), 8, 5);
        b.SetColor(Pal.Stone).Sphere(V(0, 1.2f, 0.05f), 0.24f, 8, 5);
        b.SetColor(Pal.Stone).Pyramid(V(-0.12f, 1.35f, 0), new Vector2(0.1f, 0.08f), V(-0.16f, 1.6f, 0));
        b.SetColor(Pal.Stone).Pyramid(V(0.12f, 1.35f, 0), new Vector2(0.1f, 0.08f), V(0.16f, 1.6f, 0));
        Statue = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Cylinder(V(0, 0, 0), 0.32f, 0.28f, 0.3f, 8);
        b.SetColor(new Color(230, 200, 150)).Cylinder(V(0, 0.3f, 0), 0.28f, 0.28f, 0.01f, 8);
        Stump = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(90, 180, 90)).Cylinder(V(0, 0, 0), 0.3f, 0.3f, 0.03f, 8);
        b.SetColor(Pal.Pink).Sphere(V(0.08f, 0.06f, 0.05f), 0.06f, 5, 3);
        Lilypad = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Cream).Cylinder(V(0, 0, 0), 0.07f, 0.06f, 0.18f, 6);
        b.SetColor(Pal.Red).Sphere(V(0, 0.2f, 0), V(0.18f, 0.1f, 0.18f), 8, 4);
        b.SetColor(Color.White).Sphere(V(0.06f, 0.28f, 0.05f), 0.03f, 4, 3);
        Mushroom = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Wood).Cylinder(V(0, 0, 0), 0.3f, 0.3f, 0.7f, 10);
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0.12f, 0), 0.31f, 0.31f, 0.06f, 10);
        b.SetColor(Pal.RockDark).Cylinder(V(0, 0.52f, 0), 0.31f, 0.31f, 0.06f, 10);
        Barrel = b.Build();
    }

    private static Mesh BuildHouse(Color roof, Color wall)
    {
        var b = new MeshBuilder();
        // 3x3 footprint centred at origin, door faces +Z (south)
        b.SetColor(wall).Box(V(0, 0.8f, 0), V(2.6f, 1.6f, 2.4f));
        b.SetColor(Pal.WoodDark).Box(V(-1.3f, 0.8f, 1.2f), V(0.15f, 1.6f, 0.15f));
        b.SetColor(Pal.WoodDark).Box(V(1.3f, 0.8f, 1.2f), V(0.15f, 1.6f, 0.15f));
        b.SetColor(Pal.WoodDark).Box(V(-1.3f, 0.8f, -1.2f), V(0.15f, 1.6f, 0.15f));
        b.SetColor(Pal.WoodDark).Box(V(1.3f, 0.8f, -1.2f), V(0.15f, 1.6f, 0.15f));
        // roof: triangular prism along X
        b.SetColor(roof);
        var apexY = 2.7f;
        var l = -1.6f; var r = 1.6f; var f = 1.55f; var k = -1.55f; var y0 = 1.5f;
        b.Quad(V(l, y0, f), V(r, y0, f), V(r, apexY, 0), V(l, apexY, 0), V(0, 0.7f, 1));
        b.Quad(V(l, y0, k), V(r, y0, k), V(r, apexY, 0), V(l, apexY, 0), V(0, 0.7f, -1));
        b.Quad(V(l, y0, f), V(r, y0, f), V(r, y0, k), V(l, y0, k), Vector3.Down);
        b.SetColor(wall);
        b.TriDir(V(-1.3f, 1.6f, 1.2f), V(-1.3f, 1.6f, -1.2f), V(-1.3f, 2.55f, 0), Vector3.Left);
        b.TriDir(V(1.3f, 1.6f, 1.2f), V(1.3f, 1.6f, -1.2f), V(1.3f, 2.55f, 0), Vector3.Right);
        b.SetColor(Pal.WoodDark).Box(V(0, 0.55f, 1.22f), V(0.6f, 1.1f, 0.06f));
        b.SetColor(Pal.Gold).Sphere(V(0.18f, 0.55f, 1.26f), 0.04f, 5, 3);
        b.SetColor(new Color(130, 200, 240)).Box(V(-0.85f, 0.95f, 1.21f), V(0.45f, 0.45f, 0.05f));
        b.SetColor(new Color(130, 200, 240)).Box(V(0.85f, 0.95f, 1.21f), V(0.45f, 0.45f, 0.05f));
        b.SetColor(Pal.WoodDark).Box(V(-0.85f, 0.95f, 1.23f), V(0.05f, 0.45f, 0.03f));
        b.SetColor(Pal.WoodDark).Box(V(0.85f, 0.95f, 1.23f), V(0.05f, 0.45f, 0.03f));
        b.SetColor(Pal.RockDark).Box(V(0.8f, 2.5f, -0.5f), V(0.35f, 0.9f, 0.35f));
        return b.Build();
    }

    private static Mesh BuildChestBase(float s, Color c)
    {
        var b = new MeshBuilder();
        b.Push(S(s, s, s));
        b.SetColor(c).Box(V(0, 0.22f, 0), V(0.8f, 0.44f, 0.56f));
        b.SetColor(Pal.Gold).Box(V(-0.3f, 0.22f, 0), V(0.08f, 0.46f, 0.58f));
        b.SetColor(Pal.Gold).Box(V(0.3f, 0.22f, 0), V(0.08f, 0.46f, 0.58f));
        b.SetColor(Pal.Gold).Box(V(0, 0.36f, 0.29f), V(0.14f, 0.14f, 0.03f));
        b.Pop();
        return b.Build();
    }

    private static Mesh BuildChestLid(float s, Color c)
    {
        // pivot at the back hinge (z = -0.28)
        var b = new MeshBuilder();
        b.Push(S(s, s, s));
        b.SetColor(c).Box(V(0, 0.09f, 0.28f), V(0.82f, 0.18f, 0.58f));
        b.SetColor(Pal.Gold).Box(V(-0.3f, 0.1f, 0.28f), V(0.08f, 0.2f, 0.6f));
        b.SetColor(Pal.Gold).Box(V(0.3f, 0.1f, 0.28f), V(0.08f, 0.2f, 0.6f));
        b.Pop();
        return b.Build();
    }

    // ---------------------------------------------------------------- dungeon
    private static void BuildDungeon()
    {
        var b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(0, 0.6f, 0), V(1f, 1.2f, 1f), false);
        b.SetColor(Pal.StoneDark).Box(V(0, 1.22f, 0), V(1.0f, 0.04f, 1.0f), false);
        WallBlock = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.Stone).Box(V(0, 0.2f, 0), V(1f, 0.4f, 1f), false);
        WallBlockLow = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.65f, 0), V(2f, 1.3f, 0.3f));
        b.SetColor(Pal.Wood).Box(V(-0.5f, 0.6f, 0.0f), V(0.9f, 1.1f, 0.34f));
        b.SetColor(Pal.Wood).Box(V(0.5f, 0.6f, 0.0f), V(0.9f, 1.1f, 0.34f));
        b.SetColor(Pal.RockDark).Box(V(0, 0.9f, 0), V(1.9f, 0.08f, 0.38f));
        b.SetColor(Pal.RockDark).Box(V(0, 0.35f, 0), V(1.9f, 0.08f, 0.38f));
        ShutterDoor = b.Build();
        Door = ShutterDoor;

        b = new MeshBuilder();
        b.SetColor(Pal.WoodDark).Box(V(0, 0.65f, 0), V(2f, 1.3f, 0.3f));
        b.SetColor(Pal.Wood).Box(V(-0.5f, 0.6f, 0.0f), V(0.9f, 1.1f, 0.34f));
        b.SetColor(Pal.Wood).Box(V(0.5f, 0.6f, 0.0f), V(0.9f, 1.1f, 0.34f));
        b.SetColor(Pal.Gold).Box(V(0, 0.6f, 0), V(0.42f, 0.42f, 0.44f));
        b.SetColor(Pal.Black).Box(V(0, 0.6f, 0), V(0.08f, 0.2f, 0.46f));
        b.SetColor(Pal.RockDark).Box(V(0, 0.6f, 0), V(1.95f, 0.1f, 0.4f));
        LockedDoor = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(90, 60, 110)).Box(V(0, 0.75f, 0), V(2f, 1.5f, 0.34f));
        b.SetColor(Pal.Gold).Box(V(0, 0.75f, 0), V(0.6f, 0.6f, 0.4f));
        b.SetColor(new Color(240, 60, 90)).Sphere(V(0, 0.75f, 0.2f), V(0.18f, 0.18f, 0.08f), 8, 5);
        b.SetColor(Pal.Gold).Box(V(0, 1.35f, 0), V(2f, 0.1f, 0.4f));
        b.SetColor(Pal.Gold).Box(V(0, 0.15f, 0), V(2f, 0.1f, 0.4f));
        BossDoor = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(170, 150, 120)).Box(V(0, 0.45f, 0), V(0.92f, 0.9f, 0.92f));
        b.SetColor(new Color(130, 110, 90)).Box(V(0, 0.45f, 0), V(0.5f, 0.5f, 0.94f));
        b.SetColor(new Color(130, 110, 90)).Box(V(0, 0.45f, 0), V(0.94f, 0.5f, 0.5f));
        b.SetColor(Pal.Moss).Box(V(0, 0.91f, 0), V(0.94f, 0.06f, 0.94f));
        PushBlock = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.RockDark).Box(V(0, 0.03f, 0), V(0.9f, 0.06f, 0.9f));
        b.SetColor(new Color(230, 90, 80)).Box(V(0, 0.1f, 0), V(0.6f, 0.12f, 0.6f));
        SwitchUp = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.RockDark).Box(V(0, 0.03f, 0), V(0.9f, 0.06f, 0.9f));
        b.SetColor(new Color(100, 220, 120)).Box(V(0, 0.07f, 0), V(0.6f, 0.04f, 0.6f));
        SwitchDown = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.StoneDark).Box(V(0, 0.7f, 0), V(0.9f, 0.9f, 0.3f));
        b.SetColor(Color.White).Sphere(V(0, 0.7f, 0.15f), V(0.3f, 0.3f, 0.14f), 10, 6);
        b.SetColor(new Color(240, 160, 40)).Sphere(V(0, 0.7f, 0.27f), V(0.15f, 0.15f, 0.05f), 8, 5);
        b.SetColor(Pal.Black).Sphere(V(0, 0.7f, 0.31f), V(0.07f, 0.07f, 0.02f), 6, 4);
        EyeSwitchOpen = b.Build();

        b = new MeshBuilder();
        b.SetColor(Pal.StoneDark).Box(V(0, 0.7f, 0), V(0.9f, 0.9f, 0.3f));
        b.SetColor(new Color(100, 220, 120)).Sphere(V(0, 0.7f, 0.15f), V(0.3f, 0.3f, 0.12f), 10, 6);
        b.SetColor(Pal.Black).Box(V(0, 0.7f, 0.27f), V(0.45f, 0.05f, 0.03f));
        EyeSwitchClosed = b.Build();
    }

    /// <summary>An upright key: an open ring (the bow) on top, a shaft and two teeth, so it reads as a key from any side as it spins.</summary>
    private static Mesh BuildKey(Color bow, float s)
    {
        var b = new MeshBuilder();
        b.Push(T(0, 0.16f, 0) * Matrix.CreateScale(s)); // raised so the teeth clear Pip's head when he holds it up
        b.SetColor(bow);
        const int Segs = 10;
        for (int i = 0; i < Segs; i++)
        {
            float a = MathHelper.TwoPi * i / Segs;
            var c = V(MathF.Cos(a) * 0.11f, 0.2f + MathF.Sin(a) * 0.11f, 0);
            b.Push(Rz(a) * T(c.X, c.Y, 0));
            b.Box(V(0, 0, 0), V(0.05f, 0.078f, 0.06f));
            b.Pop();
        }
        b.SetColor(Pal.Gold);
        b.Box(V(0, 0.07f, 0), V(0.13f, 0.045f, 0.075f));     // collar
        b.Box(V(0, -0.1f, 0), V(0.06f, 0.3f, 0.06f));        // shaft
        b.Box(V(0.065f, -0.215f, 0), V(0.075f, 0.06f, 0.06f)); // teeth
        b.Box(V(0.055f, -0.115f, 0), V(0.055f, 0.05f, 0.06f));
        b.Pop();
        return b.Build();
    }

    // ---------------------------------------------------------------- pickups
    private static void BuildPickups()
    {
        Heart = BuildHeart(Pal.Red, 0.22f);
        HeartContainer = BuildHeart(new Color(255, 80, 110), 0.4f, true);

        GemGreen = BuildGem(new Color(90, 220, 110));
        GemBlue = BuildGem(new Color(80, 150, 250));
        GemRed = BuildGem(new Color(240, 70, 90));

        Key = BuildKey(Pal.Gold, 1f);
        BigKey = BuildKey(new Color(240, 90, 110), 1.5f);

        var b = new MeshBuilder();

        b = new MeshBuilder();
        for (int i = 0; i < 3; i++)
        {
            b.Push(Ry(0.15f * (i - 1)) * T(0.06f * (i - 1), 0, 0));
            b.SetColor(Pal.Wood).Box(V(0, 0, 0), V(0.035f, 0.035f, 0.5f));
            b.SetColor(Pal.Steel).Pyramid(V(0, 0, 0.25f), new Vector2(0.07f, 0.07f), V(0, 0, 0.35f));
            b.SetColor(Color.White).Box(V(0, 0, -0.22f), V(0.1f, 0.02f, 0.08f));
            b.Pop();
        }
        b.SetColor(Pal.Leather).Box(V(0, 0, 0), V(0.22f, 0.06f, 0.08f));
        ArrowBundle = b.Build();

        b = new MeshBuilder();
        b.SetColor(new Color(255, 220, 90));
        b.Pyramid(V(0, 0, 0), new Vector2(0.4f, 0.4f), V(0, 0.4f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.4f, 0.4f), V(0, -0.4f, 0));
        b.SetColor(new Color(255, 250, 200)).Sphere(V(0, 0, 0), 0.18f, 6, 4);
        Sunstone = b.Build();

        b = new MeshBuilder();
        b.SetColor(Color.White).Box(Vector3.Zero, Vector3.One);
        Cube = b.Build();
    }

    private static Mesh BuildHeart(Color c, float s, bool rim = false)
    {
        var b = new MeshBuilder();
        b.SetColor(c);
        b.Sphere(V(-s * 0.5f, s * 0.3f, 0), V(s * 0.55f, s * 0.55f, s * 0.4f), 8, 5);
        b.Sphere(V(s * 0.5f, s * 0.3f, 0), V(s * 0.55f, s * 0.55f, s * 0.4f), 8, 5);
        b.Pyramid(V(0, s * 0.2f, 0), new Vector2(s * 1.9f, s * 0.7f), V(0, -s * 1.05f, 0));
        if (rim)
        {
            b.SetColor(Color.White).Sphere(V(-s * 0.62f, s * 0.5f, s * 0.3f), V(s * 0.15f, s * 0.12f, s * 0.08f), 6, 3);
        }
        return b.Build();
    }

    private static Mesh BuildGem(Color c)
    {
        var b = new MeshBuilder();
        b.SetColor(c);
        b.Push(Ry(MathHelper.PiOver4));
        b.Pyramid(V(0, 0, 0), new Vector2(0.2f, 0.12f), V(0, 0.22f, 0));
        b.Pyramid(V(0, 0, 0), new Vector2(0.2f, 0.12f), V(0, -0.22f, 0));
        b.Pop();
        b.SetColor(Color.White).Box(V(0.03f, 0.08f, 0.05f), V(0.03f, 0.05f, 0.02f));
        return b.Build();
    }
}
