using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// Chapter six so far: the grey lands and what the villagers say, the stair down from the Sunken Ruin,
/// and the Vault of Seasons: the cold crystals, the four season stones taken back in the order of the
/// year, each season opening the next wing for good, the season tiles at every season, the Turning
/// Room's seal, the Big Key and the great door, the season kept through a save, and no traps at any season.
/// </summary>
public static partial class TestScripts
{
    private static Step Chapter6Start(string map, Vector2 pos, float facing) => Do(a =>
    {
        a.Save = new SaveData
        {
            HasSword = true, HasShield = true, HasBow = true, HasHookshot = true, HasBombs = true, Bombs = 10, Arrows = 20, MaxHp = 22, Hp = 22, Gems = 80, Chapter = 6,
            Equipped = "bow", HasFan = true, HasFeather = true, HasFlippers = true,
        };
        foreach (var f in new[] { "got:sunstone", "chapter1_done", "brambles_cut", "visited_ruin", "boss_defeated", "got:snowheart", "chapter2_done", "ice_melted", "crab_defeated",
            "got:emberstone", "chapter3_done", "visited_emberkeep", "corvin_defeated", "visited_windspire", "stormwing_defeated", "got:galestone", "chapter4_done",
            "visited_sanctum", "dredgemaw_defeated", "got:tidestone", "chapter5_done", Vault.StolenFlag }) a.Save.Set(f);
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    /// <summary>The tile at a point in a vault room.</summary>
    private static Tile VT(PipApp a, int cx, int cy, int lx, int ly) => W(a).Map[cx * 16 + lx, cy * 12 + ly];

    /// <summary>Walks to a spot below a season crystal, strikes it, and waits for the vault to turn.</summary>
    private static Step StrikeSeason(Vector2 standAt, Season expect) => new Lambda2(new Step[]
    {
        PathTo(standAt, 1500, 0.12f),
        Face(North),
        Press(Btn.Sword),
        Until(a => Vault.Current(a.Save) == expect, 60, "the vault turns to " + expect),
        Wait(70),
    });

    /// <summary>Walks onto a wing's season stone and takes it back.</summary>
    private static Step TakeStone(int cx, int cy, string id) => new Lambda2(new Step[]
    {
        PathTo(G(cx, cy, cx == 0 ? 13 : 3, 9.2f), 2400, 0.2f), // round by the south side, not over the stone
        Check(a => W(a).All<Guardian>().Any(g => W(a).Map.RoomOf(g.Pos) == new Point(cx, cy) && !g.Awake) && !W(a).All<Pickup>().Any(p => p.Id == id), "the guardian sleeps, and the stone is nowhere to be seen"),
        PathTo(G(cx, cy, cx == 0 ? 11 : 5, 9.2f), 600, 0.2f),
        Until(a => W(a).All<Guardian>().Any(g => g.Awake), 120, "the guardian wakes"),
        Check(a => W(a).All<Door>().Any(d => d.Id == "v_lair" + cx + cy && d.Solid), "the way back shuts"),
        Wait(50), Drawn(2), Shot("v_guard" + cx + cy),
        new GuardianFight(),
        Until(a => W(a).All<Pickup>().Any(p => p.Id == id), 200, "the stone appears on the dais"), Wait(80),
        Until(a => !W(a).All<Door>().Any(d => d.Id == "v_lair" + cx + cy && d.Solid), 60, "the way back opens"),
        PathTo(G(cx, cy, 8, 9.2f), 600, 0.15f),
        Check(a => !a.Save.Has("got:" + id), "the " + id + " waits on its dais"),
        Move(new Vector2(0, -1), 90),
        Until(a => a.Play.HasDialogue, 120, "the " + id + " item-get"),
        Wait(30),
        Shot("v_" + id),
        AdvanceUntil(a => !a.Play.HasDialogue && a.Save.Has("got:" + id), 600, "took back the " + id),
    });

    private static Step NoFoes() => Do(a => { foreach (var e in W(a).All<Enemy>()) if (e is not IBoss) e.Dead = true; });

    private static bool GateShut(PipApp a, string id) => W(a).All<Door>().First(d => d.Id == id).Solid;

    private static OrchardTree Tree(PipApp a) => W(a).All<OrchardTree>().First(t => t.Great);

    /// <summary>The Turning Room: over the vines in spring, then the year turned from across the pit with arrows: summer dries the pool for the cage's switch, winter crusts the lava round the cage.</summary>
    private static Step TurningRoom() => new Lambda2(new Step[]
    {
        Note("== the Turning Room"),
        Check(a => W(a).All<Door>().First(d => d.Id == "v_cage").Solid, "the Big Key's cage is shut"),
        StrikeSeason(TurnCrystal, Season.Spring),
        PathTo(G(1, 1, 8.5f, 8.5f), 900, 0.12f),
        Check(a => VT(a, 1, 1, 8, 2) == Tile.Water, "the pool hides its switch"),
        Equip("bow"), Shoot(East),
        Until(a => Vault.Current(a.Save) == Season.Summer, 60, "an arrow across the pit turns the year to summer"), Wait(40),
        Check(a => VT(a, 1, 1, 8, 2) == Tile.Silt && VT(a, 1, 1, 10, 5) == Tile.Pit, "the pool dries, and the vines wither behind Pip"),
        PathTo(G(1, 1, 8.5f, 2.5f), 300, 0.12f),
        Until(a => a.Save.Has("switch:" + Vault.TurnSwitch), 30, "the switch at the bottom of the pool"),
        Until(a => !W(a).All<Door>().First(d => d.Id == "v_cage").Solid, 60, "the cage opens"),
        PathTo(G(1, 1, 8.5f, 8.5f), 300, 0.12f),
        Shoot(East), Until(a => Vault.Current(a.Save) == Season.Autumn, 60, "autumn"), Wait(40),
        Shoot(East), Until(a => Vault.Current(a.Save) == Season.Winter, 60, "winter"), Wait(40),
        Check(a => VT(a, 1, 1, 5, 6) == Tile.Ash, "the lava round the cage crusts over"),
        Drawn(2), Shot("v_turning_room"),
        OpenChest(G(1, 1, 2.5f, 7.1f), North),
        Check(a => a.Save.HasBigKey("vault"), "the vault's Big Key"),
        PathTo(G(1, 1, 8.5f, 8.5f), 600, 0.12f),
        Shoot(East), Until(a => Vault.Current(a.Save) == Season.Spring, 60, "spring again, for the way back"), Wait(40),
        PathTo(G(1, 1, 13.5f, 6), 600, 0.15f),
        StrikeSeason(TurnCrystal, Season.Summer), StrikeSeason(TurnCrystal, Season.Autumn), StrikeSeason(TurnCrystal, Season.Winter), // back to winter for what follows
    });

    /// <summary>The Bloom Gallery: shut the east eye, jump both pits, shut the west eye before the first wakes.</summary>
    private static Step BloomGallery() => new Lambda2(new Step[]
    {
        Note("== the Bloom Gallery"),
        PathTo(G(1, 2, 12.5f, 4), 1500, 0.12f),
        NoFoes(),
        Check(a => GateShut(a, "v_bloomgate"), "the gate to the Sunstone is shut"),
        Equip("bow"), Shoot(North),
        Check(a => W(a).All<EyeSwitch>().First(e => e.Id == "v_bloomE").Shut, "the east eye shuts"),
        Until(a => !W(a).All<EyeSwitch>().First(e => e.Id == "v_bloomE").Shut, (int)(Vault.EyeTime * 60) + 30, "left alone, the eye wakes again"),
        Check(a => !a.Save.Has(Vault.BloomFlag) && GateShut(a, "v_bloomgate"), "one eye isn't enough"),
        Shoot(North),
        Check(a => W(a).All<EyeSwitch>().First(e => e.Id == "v_bloomE").Shut, "the east eye shuts again"),
        PathTo(G(1, 2, 11.35f, 5.5f), 300, 0.1f), Hop(new Vector2(-1, 0)),
        Check(a => P(a).Pos.X > 16 + 6 && P(a).Pos.X < 16 + 10, "over the first pit"),
        PathTo(G(1, 2, 6.35f, 5.5f), 300, 0.1f), Hop(new Vector2(-1, 0)),
        Check(a => P(a).Pos.X > 16 + 1 && P(a).Pos.X < 16 + 5, "over the second pit"),
        PathTo(G(1, 2, 2.5f, 4), 300, 0.12f),
        Equip("bow"), Shoot(North),
        Check(a => a.Save.Has(Vault.BloomFlag), "both eyes shut together"),
        Until(a => !GateShut(a, "v_bloomgate"), 60, "the gate to the Sunstone opens"),
        Wait(30), Drawn(2), Shot("v_bloom"),
    });

    /// <summary>Back east across the Bloom Gallery's two pits.</summary>
    private static Step BloomBack() => new Lambda2(new Step[]
    {
        PathTo(G(1, 2, 4.65f, 5.5f), 1500, 0.1f), Hop(new Vector2(1, 0)),
        PathTo(G(1, 2, 9.65f, 5.5f), 300, 0.1f), Hop(new Vector2(1, 0)),
        Check(a => P(a).Pos.X > 16 + 11, "back across the Bloom Gallery"),
    });

    /// <summary>The Forge Gallery: bomb open both alcoves and press their switches.</summary>
    private static Step ForgeGallery() => new Lambda2(new Step[]
    {
        Note("== the Forge Gallery"),
        PathTo(G(3, 2, 4, 4.7f), 1500, 0.12f),
        NoFoes(),
        Check(a => GateShut(a, "v_forgegate"), "the gate to the Emberstone is shut"),
        BombAt(North, new Vector2(0, 1)),
        Check(a => a.Save.Has("crack:v_forgeW"), "the west alcove is blown open"),
        PathTo(G(3, 2, 2.5f, 1.5f), 600, 0.15f),
        Until(a => a.Save.Has("switch:v_forgeW"), 30, "the west switch"),
        Check(a => GateShut(a, "v_forgegate"), "one switch isn't enough"),
        PathTo(G(3, 2, 12, 4.7f), 900, 0.12f),
        BombAt(North, new Vector2(0, 1)),
        Check(a => a.Save.Has("crack:v_forgeE"), "the east alcove is blown open"),
        PathTo(G(3, 2, 13.5f, 1.5f), 600, 0.15f),
        Until(a => !GateShut(a, "v_forgegate"), 60, "the gate to the Emberstone opens"),
        Drawn(2), Shot("v_forge"),
    });

    /// <summary>The Windloft: blow the west pinwheel, hook across, blow the east one while the first still turns.</summary>
    private static Step Windloft() => new Lambda2(new Step[]
    {
        Note("== the Windloft"),
        PathTo(G(3, 3, 4.5f, 2.5f), 1500, 0.12f),
        NoFoes(),
        Check(a => GateShut(a, "v_loftgate"), "the gate to the Galestone is shut"),
        Equip("fan"), Gust(East),
        Check(a => W(a).All<Pinwheel>().First(p => p.Id == "v_loftW").Spinning, "the west pinwheel turns"),
        PathTo(G(3, 3, 4.6f, 6.5f), 300, 0.1f),
        Equip("hookshot"), HookTo(East, a => P(a).Pos.X > 3 * 16 + 10, "hooked across the Windloft"),
        PathTo(G(3, 3, 10.5f, 9.5f), 300, 0.12f),
        Equip("fan"), Gust(West),
        Check(a => a.Save.Has(Vault.LoftFlag), "both pinwheels turn together"),
        Until(a => !GateShut(a, "v_loftgate"), 60, "the gate to the Galestone opens"),
        Drawn(2), Shot("v_loft"),
    });

    /// <summary>The Frozen Cistern: the block north against one pillar, then west against the other onto the switch.</summary>
    private static Step FrozenCistern() => new Lambda2(new Step[]
    {
        Note("== the Frozen Cistern"),
        PathTo(G(1, 3, 10.5f, 9.6f), 1500, 0.12f),
        NoFoes(),
        Check(a => GateShut(a, "v_cisterngate"), "the gate to the Snowheart is shut"),
        Push(new Vector2(0, -1), 1),
        Until(a => Vector2.Distance(W(a).All<PushBlock>().First().Pos, G(1, 3, 10.5f, 5.5f)) < 0.05f, 120, "the block glides north to the pillar"),
        PathTo(G(1, 3, 11.6f, 5.5f), 600, 0.1f),
        Push(new Vector2(-1, 0), 1),
        Until(a => a.Save.Has("switch:v_cistern"), 120, "the block glides west onto the switch"),
        Until(a => !GateShut(a, "v_cisterngate"), 60, "the gate to the Snowheart opens"),
        Drawn(2), Shot("v_cistern"),
    });

    private static readonly Vector2 StairCrystal = G(2, 3, 11.5f, 4.7f), DialCrystal = G(2, 2, 6, 7.2f), ThresholdCrystal = G(2, 1, 4.5f, 9.7f), OrchardCrystal = G(3, 1, 8.5f, 10.6f), TurnCrystal = G(1, 1, 13.5f, 9.7f);

    private static List<Step> Playthrough6()
    {
        int gems = 0;
        int pieces = 0;
        var s = new List<Step>
        {
            Wait(30),
            Chapter6Start("overworld", Maps.NewGameStart, North),
            Wait(40),

            // ---------------- the grey lands
            Note("== the grey lands"),
            Check(a => W(a).Map.Greyed && W(a).Map.ClearColor != W(a).Map.Sky, "the meadow has lost its colour"),
            Check(a => W(a).All<Npc>().First(n => n.Name == "Elder Rowan").Lines(W(a)).Any(l => l.Contains("Corvin")), "Rowan knows who took the stones"),
            Check(a => W(a).All<Npc>().First(n => n.Name == "Wren").Lines(W(a)).Any(l => l.Contains("Sunken Ruin")), "Wren saw where he went"),
            Drawn(2), Shot("v_grey_village"),
            Press(Btn.Inventory), Wait(10), Drawn(2), Shot("v_pack"), Press(Btn.Inventory), Wait(10),
            Do(a => a.Play.WarpTo("mossbrook", Mossbrook.EntryPos, South)), Wait(70),
            Check(a => W(a).Map.Greyed, "Mossbrook Vale is grey too"),
            Drawn(2), Shot("v_grey_vale"),

            // ---------------- down through the Sunken Ruin
            Note("== the stair down"),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(70),
            Check(a => !W(a).Map.Greyed, "the ruin keeps its colour"),
            Check(a => W(a).All<Stairway>().Any(), "a stair has opened in the ruin's entrance hall"),
            NoFoes(),
            PathTo(Maps.RuinStairExit, 900, 0.15f),
            Drawn(2), Shot("v_ruin_stair"),
            Move(new Vector2(0, -1), 60),
            Until(a => W(a).Map.Name == "vault" && P(a).State == Player.St.Normal, 200, "down into the vault"),
            Wait(40),
            Check(a => a.Save.Has("visited_vault") && !W(a).Map.Greyed, "in the Vault of Seasons, in colour"),
            Drawn(2), Shot("v_entrance"),
            NoFoes(),

            // ---------------- the vault before any stone: grey, the crystals cold, the gates shut
            Note("== a grey vault"),
            Check(a => Vault.Current(a.Save) == Season.Grey, "the vault starts grey"),
            Check(a => VT(a, 2, 2, 12, 5) == Tile.Pit && VT(a, 2, 2, 3, 10) == Tile.Pit && VT(a, 2, 2, 2, 2) == Tile.Water && VT(a, 2, 1, 12, 5) == Tile.Lava, "no vines, the pool is water, the lava flows"),
            PathTo(StairCrystal, 900, 0.12f), Face(North), Press(Btn.Sword), Wait(20),
            Check(a => Vault.Current(a.Save) == Season.Grey && a.Play.CurrentToast?.Contains("cold") == true, "a crystal is cold with no stone"),
            Check(a => W(a).All<Door>().First(d => d.Id == "v_wintergate").Solid && W(a).All<VaultIce>().Any(), "the winter gate is shut and the autumn wing iced over"),
            Drawn(2), Shot("v_stair_hall"),

            // ---------------- spring: the Sunstone, then the vines
            Note("== spring"),
            BloomGallery(),
            TakeStone(0, 2, "v_sunstone"),
            BloomBack(),
            Check(a => W(a).All<SeasonSockets>().Any(), "the dial's sockets are there"),
            StrikeSeason(DialCrystal, Season.Spring),
            Check(a => VT(a, 2, 2, 12, 5) == Tile.Vines && VT(a, 2, 2, 12, 6) == Tile.Vines && VT(a, 2, 2, 3, 10) == Tile.Vines, "spring grows the vine bridge and the trellis"),
            Check(a => Vault.GateOpen(a.Save, Season.Summer), "the summer wing is open for good"),
            Drawn(2), Shot("v_spring"),
            Do(a => gems = a.Save.Gems),
            OpenChest(G(2, 2, 1.5f, 10.4f), North),
            Check(a => a.Save.Gems > gems && a.Save.Has("chest:v_ledge"), "the gem ledge over the trellis"),

            // ---------------- summer: the Emberstone, then the ice melts
            Note("== summer"),
            ForgeGallery(),
            TakeStone(4, 2, "v_emberstone"),
            StrikeSeason(DialCrystal, Season.Summer),
            Check(a => VT(a, 2, 2, 2, 2) == Tile.Silt, "summer dries the pool"),
            Check(a => VT(a, 2, 2, 3, 10) == Tile.Pit && VT(a, 2, 2, 12, 5) == Tile.Vines, "the trellis withers but the bridge stays"),
            Check(a => Vault.GateOpen(a.Save, Season.Autumn), "the autumn wing is open for good"),
            PathTo(G(2, 3, 12, 6), 1500, 0.2f),
            Until(a => !W(a).All<VaultIce>().Any(), 200, "the ice before the autumn wing melts"),

            // ---------------- autumn: the Galestone, then the great sails
            Note("== autumn"),
            Windloft(),
            TakeStone(4, 3, "v_galestone"),
            PathTo(G(3, 3, 10.4f, 5.5f), 1500, 0.12f),
            Equip("hookshot"), HookTo(West, a => P(a).Pos.X < 3 * 16 + 5, "hooked back across the Windloft"),
            StrikeSeason(StairCrystal, Season.Autumn),
            Until(a => !W(a).All<Door>().First(d => d.Id == "v_wintergate").Solid, 60, "the great sails turn and the winter gate opens"),
            Wait(60), Drawn(2), Shot("v_autumn_sails"),

            // ---------------- winter: the Snowheart, then ice and crust
            Note("== winter"),
            FrozenCistern(),
            TakeStone(0, 3, "v_snowheart"),
            Check(a => Vault.AllRecovered(a.Save), "all four season stones are back"),
            StrikeSeason(StairCrystal, Season.Winter),
            Check(a => VT(a, 2, 2, 2, 2) == Tile.Ice && VT(a, 2, 1, 12, 5) == Tile.Ash, "winter freezes the pool and crusts the lava"),
            Check(a => VT(a, 2, 2, 12, 5) == Tile.Vines && !W(a).All<Door>().First(d => d.Id == "v_wintergate").Solid, "the wings stay open in winter"),
            Do(a => gems = a.Save.Gems),
            OpenChest(G(2, 1, 14.5f, 10.6f), North),
            Check(a => a.Save.Gems > gems && a.Save.Has("chest:v_lava"), "the gem ledge over the crusted lava"),
            Drawn(2), Shot("v_winter_threshold"),

            // ---------------- the Sleeping Orchard, over the crusted lava
            Note("== the Sleeping Orchard"),
            PathTo(G(3, 1, 4, 5.5f), 900, 0.2f),
            Check(a => Tree(a).Stage == 0 && !W(a).All<Pickup>().Any(p => p.Id == "hp_orchard"), "the great tree sleeps"),
            StrikeSeason(OrchardCrystal, Season.Spring),
            Check(a => Tree(a).Stage == 1, "it blossoms in spring"),
            StrikeSeason(OrchardCrystal, Season.Summer),
            Check(a => Tree(a).Stage == 2, "it fruits in summer"),
            Drawn(2), Shot("v_orchard_summer"),
            StrikeSeason(OrchardCrystal, Season.Autumn),
            Check(a => a.Save.Has(Vault.OrchardFlag) && W(a).All<Pickup>().Any(p => p.Id == "hp_orchard"), "in autumn its fruit falls: a Heart Piece"),
            Do(a => pieces = a.Save.HeartPieces),
            PathTo(Vault.OrchardFruitPos + new Vector2(0, 1.2f), 300, 0.15f),
            Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => a.Save.Has("got:hp_orchard") && !a.Play.HasDialogue, 600, "the orchard's Heart Piece"),
            Check(a => a.Save.HeartPieces == pieces + 1, "one more Heart Piece"),
            StrikeSeason(OrchardCrystal, Season.Winter),
            PathTo(G(2, 1, 8, 6), 900, 0.2f),

            // ---------------- the Turning Room, the Big Key and the great door
            Note("== the Big Key and the great door"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "v_turnseal").Solid, 60, "the Turning Room's seal opens"),
            TurningRoom(),
            Check(a => a.Save.HasBigKey("vault"), "the vault's Big Key"),
            PathTo(G(2, 1, 8, 1.8f), 900, 0.15f), Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:v_boss"), "the great door opens"),

            // ---------------- the crystals go round the year
            Note("== round the year"),
            StrikeSeason(ThresholdCrystal, Season.Spring),
            StrikeSeason(ThresholdCrystal, Season.Summer),
            StrikeSeason(ThresholdCrystal, Season.Autumn),
            StrikeSeason(ThresholdCrystal, Season.Winter),

            // ---------------- the season is kept through a save
            Note("== saving"),
            Check(a => a.Play.SaveGame(), "saved in the vault"),
            Do(a => a.ContinueGame(SaveData.Read())), Wait(70),
            Check(a => W(a).Map.Name == "vault" && Vault.Current(a.Save) == Season.Winter && VT(a, 2, 2, 2, 2) == Tile.Ice && VT(a, 2, 2, 12, 5) == Tile.Vines, "the vault comes back in winter, bridge and all"),
            Check(a => Vector2.Distance(P(a).Pos, Vault.BossCheckpointPos) < 0.6f, "back outside the great door once it's open"),
            Check(a => W(a).All<CorvinSeasonbound>().Any(c => !c.Awake), "Corvin still waits in the Turning Core"),

            // ---------------- and out again
            Note("== out again"),
            NoFoes(),
            PathTo(G(2, 4, 8, 10.6f), 1500, 0.2f),
            Move(new Vector2(0, 1), 40),
            Until(a => W(a).Map.Name == "dungeon", 200, "back up into the ruin"),
            Wait(40),
            Check(a => Vector2.Distance(P(a).Pos, Maps.RuinStairExit) < 1.5f && !Maps.RuinStair.Contains((int)P(a).Pos.X, (int)P(a).Pos.Y), "just below the stair"),

            // ---------------- back down to face Corvin
            Note("== back to the great door"),
            Do(a => a.Play.WarpTo("vault", Vault.BossCheckpointPos, North)), Wait(70),
            Check(a => W(a).All<SeasonCrystal>().Where(c => W(a).Map.RoomOf(c.Pos) == new Point(2, 0)).All(c => !c.IsLocked), "the core's crystals are free before he wakes"),
            PathTo(G(2, 0, 8, 8.6f), 900, 0.3f),
            Drawn(2), Shot("v_core"),

            // ---------------- Corvin, Seasonbound
            Note("== Corvin, Seasonbound"),
            Until(a => a.Play.HasDialogue || W(a).All<CorvinSeasonbound>().Any(c => c.Awake), 120, "Corvin speaks"),
            AdvanceUntil(a => !a.Play.HasDialogue, 600, "Corvin's speech"),
            Until(a => W(a).All<CorvinSeasonbound>().Any(c => c.State == CorvinSeasonbound.S.Float), 300, "Corvin comes down"),
            Check(a => W(a).All<Door>().Any(d => d.Id == "v_coreS" && d.Solid), "the way back shuts"),
            Check(a => W(a).All<SeasonCrystal>().Count(c => W(a).Map.RoomOf(c.Pos) == new Point(2, 0) && c.IsLocked) == 1, "he holds one crystal of the two"),
            Wait(30), Drawn(2), Shot("v_seasonbound"),
            new SeasonboundFight(),
            Check(a => W(a).All<CorvinSeasonbound>().First() is var c && c.Turns >= 3 && c.Returns >= 3, "the year turned on him, then his own water"),
            Until(a => W(a).All<CorvinSeasonbound>().First().StonesHome, 400, "the stones break free and fly to their sockets"),
            Check(a => VT(a, 2, 0, 2, 5) == Tile.Floor && VT(a, 2, 0, 8, 10) == Tile.Floor, "the water drains"),
            Drawn(2), Shot("v_stones_free"),
            Until(a => a.Play.HasDialogue, 300, "Corvin, a crow again, speaks"),
            Wait(30), Drawn(2), Shot("v_sorry"),
            Check(a => a.Save.Has(Vault.RedeemedFlag) && W(a).All<SorryCrow>().Any() && W(a).All<SeasonCrystal>().All(c => !c.IsLocked), "Corvin a crow, the crystals free"),

            // ---------------- the last ending
            Note("== the last ending"),
            AdvanceUntil(a => a.Scene is Scenes.EndingScene, 1500, "the stones carried home, and the last ending"),
            Check(a => a.Save.Cleared && a.Save.Has("chapter6_done") && a.Save.Has(Vault.HomeFlag) && !Vault.ColourGone(a.Save), "the game is won, the stones home"),
            Check(a => SaveData.Read() is { Cleared: true } s && s.Has(Vault.HomeFlag) && s.Map == "overworld", "and saved, back home"),
            Check(a => !((Scenes.EndingScene)a.Scene).ColourBack, "the ending begins grey"),
            Wait(200), Drawn(2), Shot("v_colour_returning"),
            Until(a => ((Scenes.EndingScene)a.Scene).ColourBack, 400, "the colour comes back"),
            Wait(60 * 18), Drawn(2), Shot("v_the_end"),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 200, "back to the title"),
            Do(a => a.ContinueGame(SaveData.Read())), Wait(70),
            Check(a => W(a).Map.Name == "overworld" && !W(a).Map.Greyed, "the meadow in colour again"),
            Check(a => W(a).All<Npc>().Any(n => n.Name == "Corvin") && W(a).All<CoreSockets>().Any(), "Corvin sweeping the square, the stones by the well"),
            Check(a => !W(a).BoxBlocked(new Vector2(Maps.SkyRoadTile.X + 0.5f, Maps.SkyRoadTile.Y + 0.5f), 0.4f, P(a)), "nothing in the way of the sky road"),
            Do(a => P(a).Pos = new Vector2(21.5f, 40.2f)), Wait(30), Drawn(2), Shot("v_sweeper"),
        };

        // no traps at any season, walking, jumping or swimming, with the wings shut and open
        s.Add(Note("== traps"));
        foreach (bool open in new[] { false, true })
        foreach (Season season in Enum.GetValues<Season>())
        {
            if (!open && season != Season.Grey) continue;
            string label = $"the vault in {season}{(open ? ", wings open" : "")}";
            s.Add(Do(a =>
            {
                foreach (var f in a.Save.Flags.Where(f => f.StartsWith("vgate:") || f.StartsWith("vseason:")).ToList()) a.Save.Flags.Remove(f);
                if (open) foreach (var w in new[] { "summer", "autumn", "winter" }) a.Save.Set("vgate:" + w);
                if (open) foreach (var st in Vault.Stones) a.Save.Set("got:" + st.id); // the Turning Room's seal open too
                a.Play.WarpTo("vault", Vault.EntryPos, North);
            }));
            s.Add(Wait(70));
            s.Add(Do(a => Vault.SetSeason(W(a), season, true)));
            s.Add(Check(a =>
            {
                int n = 0;
                foreach (var (jump, swim) in new[] { (false, false), (true, false), (true, true) })
                {
                    var traps = TrapSearch.Find(W(a), Vault.EntryPos, jump, swim);
                    foreach (var t in traps) Console.WriteLine($"[traps] {label}{(jump ? ", jumping" : "")}{(swim ? ", swimming" : "")}: {t}");
                    n += traps.Count;
                }
                return n == 0;
            }, "no traps in " + label));
        }
        return s;
    }

    /// <summary>
    /// Fights whichever wing guardian is awake, the way it's meant to be beaten: jumps Thornroot's
    /// rings and shoots its open heart; leaves a bomb in front of Slagwyrm and strikes it while it's
    /// dazed; blows Old Hollowhat's hat off, hooks it and strikes it; meets Rimefang's lunge with the
    /// shield and strikes it while it's dazed. Keeps Pip's hearts topped up and counts the hits taken.
    /// </summary>
    private sealed class GuardianFight : Step
    {
        private int _lastHp, _hits, _cool;
        private bool _shot;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            var b = a.Input.ScriptButtons;
            b[(int)Btn.Sword] = b[(int)Btn.Item] = b[(int)Btn.Shield] = false;
            a.Input.ScriptMove = Vector2.Zero;
            if (f == 0) { _lastHp = a.Save.Hp; _hits = 0; _shot = false; }
            if (a.Save.Hp < _lastHp) _hits++;
            a.Save.Hp = a.Save.MaxHp;
            _lastHp = a.Save.Hp;
            if (_cool > 0) _cool--;
            var g = w.All<Guardian>().FirstOrDefault(e => e.Awake);
            if (g == null || g.Dead) { t.Log($"guardian beaten in {f} frames, {_hits} hits taken"); return true; }
            if (f > 60 * 150) { t.Fail($"{g.BossName} still at {g.Hp} hp"); t.RequestShot("guardian_fail"); return true; }
            if (a.Play.HasDialogue) { b[(int)Btn.Confirm] = f % 20 < 2; return false; }
            if (p.State != Player.St.Normal) return false;
            var room = w.Map.RoomOf(g.Pos);
            Vector2 R(float lx, float ly) => new(room.X * 16 + lx, room.Y * 12 + ly);
            void Go(Vector2 spot) { if (Vector2.Distance(p.Pos, spot) > 0.3f) a.Input.ScriptMove = Toward(w, p.Pos, spot); }
            if (g.Dying) { Go(R(8, 9.4f)); return false; } // stand clear of the dais, where the stone will appear
            var to = g.Pos - p.Pos;
            float dist = to.Length();
            void Use(string item)
            {
                a.Save.Equipped = item;
                if (_cool > 0) return;
                b[(int)Btn.Item] = true;
                _cool = 20;
            }
            void Strike()
            {
                if (dist > 1.5f) a.Input.ScriptMove = Toward(w, p.Pos, g.Pos);
                else { p.Facing = Entity.AngleOf(to); b[(int)Btn.Sword] = f % 14 < 2; }
            }
            if (!_shot && g.Phase2) { _shot = true; t.RequestShot("v_" + g.GetType().Name.ToLowerInvariant() + "_fight"); }

            switch (g)
            {
                case Thornroot th:
                {
                    // a ring rolling towards Pip: be in the air as it passes
                    var ring = w.All<Shockwave>().Where(s => !s.Dead).Select(s => Vector2.Distance(p.Pos, s.Pos) - s.Ring).Where(gap => gap > 0).DefaultIfEmpty(99).Min();
                    if (ring < 1.0f) { if (ring > 0.45f) { a.Save.Equipped = "feather"; b[(int)Btn.Item] = true; } return false; }
                    var spot = R(8, 9.6f);
                    if (Vector2.Distance(p.Pos, spot) > 0.3f) { Go(spot); return false; }
                    p.Facing = Entity.AngleOf(to);
                    if (th.IsOpen) Use("bow");
                    return false;
                }
                case Slagwyrm sw:
                    if (sw.IsDazed) { Strike(); return false; }
                    if (sw.IsReared && !w.All<Bomb>().Any())
                    {
                        if (dist > 1.9f) { a.Input.ScriptMove = Toward(w, p.Pos, g.Pos); return false; }
                        p.Facing = Entity.AngleOf(to);
                        Use("bombs");
                        return false;
                    }
                    // otherwise keep clear of it: back off when it's close
                    if (dist < 2.6f && sw.State != Slagwyrm.S.Burrow) a.Input.ScriptMove = Toward(w, p.Pos, p.Pos - Vector2.Normalize(to + new Vector2(0.001f, 0)) * 2 + (R(8, 6) - p.Pos) * 0.3f);
                    return false;
                case Hollowhat hh:
                    if (hh.Dazed) { Strike(); return false; }
                    if (!hh.Hatted)
                    {
                        if (hh.HatFlying || p.Hook != null) return false;
                        if (dist > 6.5f) { a.Input.ScriptMove = Toward(w, p.Pos, g.Pos); return false; }
                        p.Facing = Entity.AngleOf(to);
                        Use("hookshot");
                        return false;
                    }
                    if (dist > 5f) { a.Input.ScriptMove = Toward(w, p.Pos, g.Pos); return false; }
                    if (dist < 2.2f) { a.Input.ScriptMove = Toward(w, p.Pos, p.Pos - Vector2.Normalize(to) * 2 + (R(8, 6) - p.Pos) * 0.4f); return false; }
                    p.Facing = Entity.AngleOf(to);
                    Use("fan");
                    return false;
                case Rimefang rf:
                    if (rf.IsDazed) { Strike(); return false; }
                    // stand off the ice and meet it with the shield
                    var home = R(13.4f, 9.4f);
                    if (rf.State == Rimefang.S.Prowl && Vector2.Distance(p.Pos, home) > 0.5f) { Go(home); return false; }
                    p.Facing = Entity.AngleOf(to);
                    b[(int)Btn.Shield] = true;
                    return false;
            }
            return false;
        }
    }

    /// <summary>
    /// Fights Corvin, Seasonbound, the way he's meant to be beaten. In the seasons part: strike the
    /// crystal he isn't guarding while his ward is up, jump spring's rings, step out from under
    /// winter's icicles, and sword him while he's down. In the tide: stay on the island, bat his water
    /// orbs back, and sword him once he's knocked onto it. Keeps Pip's hearts topped up and counts the hits taken.
    /// </summary>
    private sealed class SeasonboundFight : Step
    {
        private int _lastHp, _hits, _cool;
        private bool _shot;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            var b = a.Input.ScriptButtons;
            b[(int)Btn.Sword] = b[(int)Btn.Item] = b[(int)Btn.Shield] = false;
            a.Input.ScriptMove = Vector2.Zero;
            if (f == 0) { _lastHp = a.Save.Hp; _hits = 0; _shot = false; }
            if (a.Save.Hp < _lastHp) _hits++;
            a.Save.Hp = a.Save.MaxHp;
            _lastHp = a.Save.Hp;
            if (_cool > 0) _cool--;
            var c = w.All<CorvinSeasonbound>().FirstOrDefault();
            if (c == null) { t.Fail("no Corvin"); return true; }
            if (c.Dying) { t.Log($"Corvin beaten in {f} frames: the year turned on him {c.Turns} times, {c.Returns} orbs batted home, {_hits} hits taken"); return true; }
            if (f > 60 * 240) { t.Fail($"Corvin still at {c.Hp} hp ({c.State}, tide {c.Tide})"); t.RequestShot("seasonbound_fail"); return true; }
            if (a.Play.HasDialogue) { b[(int)Btn.Confirm] = f % 20 < 2; return false; }
            if (p.State != Player.St.Normal) return false;
            var room = w.Map.RoomOf(c.Pos);
            Vector2 R(float lx, float ly) => new(room.X * 16 + lx, room.Y * 12 + ly);
            void Go(Vector2 spot) { if (Vector2.Distance(p.Pos, spot) > 0.3f) a.Input.ScriptMove = Toward(w, p.Pos, spot); }
            var to = c.Pos - p.Pos;
            float dist = to.Length();
            void Strike()
            {
                if (dist > 1.4f) a.Input.ScriptMove = Toward(w, p.Pos, c.Pos);
                else { p.Facing = Entity.AngleOf(to); b[(int)Btn.Sword] = f % 14 < 2; }
            }
            if (!_shot && c.Tide && c.State == CorvinSeasonbound.S.Float) { _shot = true; t.RequestShot("v_seasonbound_tide"); }

            // a ring rolling towards Pip: be in the air as it passes
            var ring = w.All<Shockwave>().Where(s => !s.Dead).Select(s => Vector2.Distance(p.Pos, s.Pos) - s.Ring).Where(gap => gap > 0).DefaultIfEmpty(99).Min();
            if (ring < 1.0f) { if (ring > 0.45f) { a.Save.Equipped = "feather"; b[(int)Btn.Item] = true; } return false; }
            // an icicle about to drop on Pip: step out from under it
            var ice = w.All<Icicle>().Where(i => !i.Dead && Vector2.Distance(i.Pos, p.Pos) < 1.1f).Select(i => i.Pos).ToList();
            if (ice.Count > 0)
            {
                var away = p.Pos - ice.Aggregate(Vector2.Zero, (s, v) => s + v) / ice.Count + new Vector2(0.001f, 0.001f);
                Go(p.Pos + Vector2.Normalize(away) * 1.6f);
                return false;
            }
            if (c.IsDown) { Strike(); return false; }
            if (c.State is CorvinSeasonbound.S.Rise or CorvinSeasonbound.S.Descend) { Go(R(8, 7.5f)); return false; }

            if (!c.Tide)
            {
                // the open crystal: stand below it and strike it while his ward is up
                int side = 1 - c.Guards;
                var spot = R(side == 0 ? 2.5f : 13.5f, 7.6f);
                if (Vector2.Distance(p.Pos, spot) > 0.3f) { Go(spot); return false; }
                p.Facing = Entity.AngleOf(new Vector2(0, -1));
                if (c.Warded && _cool == 0) { b[(int)Btn.Sword] = true; _cool = 30; }
                return false;
            }

            // the tide: an orb coming our way, face it and swing
            var orb = w.All<EnemyShot>().Where(s => s.Reflectable && !s.Reflected && s.Owner == c).OrderBy(s => Vector2.Distance(s.Pos, p.Pos)).FirstOrDefault();
            if (orb != null && Vector2.Distance(orb.Pos, p.Pos) < 2.0f)
            {
                p.Facing = Entity.AngleOf(orb.Pos - p.Pos);
                b[(int)Btn.Sword] = true;
                return false;
            }
            // otherwise keep to the island, across it from him
            var isl = CorvinSeasonbound.Island;
            var want = c.Pos - (dist > 0.01f ? to / dist : Vector2.UnitY) * 4.5f;
            want = new Vector2(MathHelper.Clamp(want.X, R(isl.x0 + 1, 0).X, R(isl.x1, 0).X), MathHelper.Clamp(want.Y, R(0, isl.y0 + 1).Y, R(0, isl.y1).Y));
            Go(want);
            return false;
        }
    }
}
