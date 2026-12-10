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
        PathTo(G(cx, cy, 8, 9.2f), 600, 0.15f),
        Check(a => !a.Save.Has("got:" + id), "the " + id + " waits on its dais"),
        Move(new Vector2(0, -1), 90),
        Until(a => a.Play.HasDialogue, 120, "the " + id + " item-get"),
        Wait(30),
        Shot("v_" + id),
        AdvanceUntil(a => !a.Play.HasDialogue && a.Save.Has("got:" + id), 600, "took back the " + id),
    });

    private static Step NoFoes() => Do(a => { foreach (var e in W(a).All<Enemy>()) e.Dead = true; });

    private static readonly Vector2 StairCrystal = G(2, 3, 11.5f, 4.7f), DialCrystal = G(2, 2, 6, 7.2f), ThresholdCrystal = G(2, 1, 4.5f, 9.7f);

    private static List<Step> Playthrough6()
    {
        int gems = 0;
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
            TakeStone(0, 2, "v_sunstone"),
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
            TakeStone(4, 2, "v_emberstone"),
            StrikeSeason(DialCrystal, Season.Summer),
            Check(a => VT(a, 2, 2, 3, 10) == Tile.Pit && VT(a, 2, 2, 12, 5) == Tile.Vines, "the trellis withers but the bridge stays"),
            Check(a => Vault.GateOpen(a.Save, Season.Autumn), "the autumn wing is open for good"),
            PathTo(G(2, 3, 12, 6), 1500, 0.2f),
            Until(a => !W(a).All<VaultIce>().Any(), 200, "the ice before the autumn wing melts"),

            // ---------------- autumn: the Galestone, then the great sails
            Note("== autumn"),
            TakeStone(4, 3, "v_galestone"),
            StrikeSeason(StairCrystal, Season.Autumn),
            Until(a => !W(a).All<Door>().First(d => d.Id == "v_wintergate").Solid, 60, "the great sails turn and the winter gate opens"),
            Wait(60), Drawn(2), Shot("v_autumn_sails"),

            // ---------------- winter: the Snowheart, then ice and crust
            Note("== winter"),
            TakeStone(0, 3, "v_snowheart"),
            Check(a => Vault.AllRecovered(a.Save), "all four season stones are back"),
            StrikeSeason(StairCrystal, Season.Winter),
            Check(a => VT(a, 2, 2, 2, 2) == Tile.Ice && VT(a, 2, 1, 12, 5) == Tile.Ash, "winter freezes the pool and crusts the lava"),
            Check(a => VT(a, 2, 2, 12, 5) == Tile.Vines && !W(a).All<Door>().First(d => d.Id == "v_wintergate").Solid, "the wings stay open in winter"),
            Do(a => gems = a.Save.Gems),
            OpenChest(G(2, 1, 14.5f, 6.6f), North),
            Check(a => a.Save.Gems > gems && a.Save.Has("chest:v_lava"), "the gem ledge over the crusted lava"),
            Drawn(2), Shot("v_winter_threshold"),

            // ---------------- the Turning Room, the Big Key and the great door
            Note("== the Big Key and the great door"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "v_turnseal").Solid, 60, "the Turning Room's seal opens"),
            OpenChest(G(1, 1, 8, 7.1f), North),
            Check(a => a.Save.HasBigKey("vault"), "the vault's Big Key"),
            PathTo(G(2, 1, 8, 1.8f), 900, 0.15f), Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:v_boss"), "the great door opens"),
            PathTo(G(2, 0, 8, 9), 600, 0.3f),
            Drawn(2), Shot("v_core"),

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

            // ---------------- and out again
            Note("== out again"),
            NoFoes(),
            PathTo(G(2, 4, 8, 10.6f), 1500, 0.2f),
            Move(new Vector2(0, 1), 40),
            Until(a => W(a).Map.Name == "dungeon", 200, "back up into the ruin"),
            Wait(40),
            Check(a => Vector2.Distance(P(a).Pos, Maps.RuinStairExit) < 1.5f && !Maps.RuinStair.Contains((int)P(a).Pos.X, (int)P(a).Pos.Y), "just below the stair"),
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
}
