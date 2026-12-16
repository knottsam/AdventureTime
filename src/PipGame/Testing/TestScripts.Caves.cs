using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The caves script: every small cave, gone into the way a player would (bombs, hookshot, Jump
/// Feather, Gale Fan) and cleared for its charm; then the charms page of the pack and what each
/// charm does.
/// </summary>
public static partial class TestScripts
{
    /// <summary>Walks into a cave mouth and waits to arrive inside.</summary>
    private static Step[] EnterCave(string cave) => new[]
    {
        WalkTo(Caves.Get(cave).ExitPos - new Vector2(0, 2.4f), 300),
        Until(a => W(a).Map.Name == cave, 120, "into " + Caves.Get(cave).Title),
        Wait(60),
    };

    /// <summary>Clears the back room and opens the charm chest that appears.</summary>
    private static Step[] BackRoomCharm(string chestId, Vector2 chest, string charm) => new[]
    {
        PathTo(G(1, 0, 2, 6), 600), Wait(40),
        Fight(),
        Until(a => a.Save.Has("reveal:" + chestId), 200, "the charm's chest appears"),
        Wait(40),
        OpenChest(chest + new Vector2(0, 1.1f), North),
        Check(a => a.Save.HasCharm(charm), "found the " + charm + " charm"),
    };

    private static List<Step> CavesTour()
    {
        int gems = 0, hp = 0, dropsWith = 0, dropsWithout = 0;
        float rollPlain = 0, rollSwift = 0;
        Vector2 from = Vector2.Zero;

        Step RollFrom(Action<float> keep) => new Lambda2(new Step[]
        {
            Teleport(18.5f, 9.5f, East), Wait(20),
            Do(a => from = P(a).Pos),
            Press(Btn.Roll),
            Until(a => P(a).State == Player.St.Normal, 60, "the roll ends"),
            Wait(10),
            Do(a => keep(P(a).Pos.X - from.X)),
        });
        // new pickups join the world on the next frame, so they're counted a few frames later
        Step Drops(Action<int> keep) => new Lambda2(new Step[]
        {
            Do(a => { foreach (var p in W(a).All<Pickup>()) p.Dead = true; }), Wait(2),
            Do(a => { for (int i = 0; i < 300; i++) Pickup.DropRandom(W(a), new Vector2(28.5f, 9.5f), null, 0.4f); }), Wait(2),
            Do(a => { var dropped = W(a).All<Pickup>().ToList(); keep(dropped.Count); foreach (var p in dropped) p.Dead = true; }),
        });

        var s = new List<Step>
        {
            Wait(45),
            Chapter4Start("overworld", new Vector2(5.5f, 13.4f), North, fan: true),
            Do(a => { a.Save.HasFeather = true; a.Save.Bombs = 30; a.Save.MaxBombs = 30; a.Save.Arrows = 30; }),
            Wait(60),

            Note("== Foxglove Cave (meadow): bombs"),
            ClearFoes(8),
            Shot("c_foxglove_outside"),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:ow_foxglove"), "the boulder over Foxglove Cave is blown away"),
        };
        s.AddRange(EnterCave("foxglove"));
        s.AddRange(new[]
        {
            Check(a => a.Audio.CurrentMusic == "burrow" || W(a).Map.Music == "burrow", "the cave has music"),
            Shot("c_foxglove_inside"),
            Fight(),
            PathTo(G(0, 0, 13.6f, 6f), 600),
            BombAt(East, new Vector2(-1, 0)),
            Check(a => a.Save.Has("crack:fc_wall"), "bombed through to the back room"),
        });
        s.AddRange(FoxgloveGrown());
        s.AddRange(new[]
        {
            Check(a => a.Save.Charm == "clover", "the first charm is worn at once"),
            Shot("c_clover"),

            Note("== Icicle Grotto (Frostpeak): hookshot"),
            Do(a => a.Play.WarpTo("frostpeak", Caves.Get("icicle").ExitPos, North)), Wait(80),
            Shot("c_icicle_outside"),
        });
        s.AddRange(EnterCave("icicle"));
        s.AddRange(new[]
        {
            Shot("c_icicle_inside"),
            Fight(),
            Equip("hookshot"),
            PathTo(G(0, 0, 9.5f, 7.5f), 600, 0.1f),
            HookTo(East, a => P(a).Pos.X > 12.5f, "hooked over the chasm"),
            Shot("c_icicle_across"),
            PathTo(G(0, 0, 13.5f, 4.5f), 300, 0.1f),
            HookTo(West, a => P(a).Pos.X < 10f, "hooked back again"),
            PathTo(G(0, 0, 9.5f, 7.5f), 300, 0.1f),
            HookTo(East, a => P(a).Pos.X > 12.5f, "and over once more"),
        });
        s.AddRange(BackRoomCharm("ig_charm", G(1, 0, 8.5f, 8.5f), "swift"));
        s.AddRange(new[]
        {
            Note("== The Smoke Hole (Cinder Peak): Jump Feather"),
            Do(a => a.Play.WarpTo("cinder", new Vector2(38.5f, 11.4f), North)), Wait(80),
            ClearFoes(10),
            Shot("c_smoke_outside"),
            Hop(new Vector2(0, -1)),
            Check(a => P(a).Pos.Y < 10f && W(a).TileAt(P(a).Pos) == Tile.Ash, "jumped the lava moat"),
        });
        s.AddRange(EnterCave("smoke"));
        s.AddRange(new[]
        {
            Shot("c_smoke_inside"),
            ClearFoes(30),
            Heal(),
            PathTo(G(1, 0, 2, 5.5f), 600), Wait(40),
            Shot("c_smoke_lava"),
            PathTo(G(1, 0, 3.65f, 5.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(G(1, 0, 5.65f, 5.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(G(1, 0, 7.65f, 5.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(G(1, 0, 9.65f, 5.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            Check(a => P(a).Pos.X > 16 + 11, "pillar to pillar over the lava"),
            OpenChest(G(1, 0, 13.5f, 6.6f), North),
            Check(a => a.Save.HasCharm("whirl"), "found the whirl charm"),

            Note("== Gust Hollow (Gale Isles): Gale Fan"),
            Do(a => a.Play.WarpTo("galeisles", new Vector2(40.5f, 26.6f), North)), Wait(80),
            ClearFoes(20), Heal(), Wait(40), // a hawk dives in from well off screen
            Shot("c_gust_outside"),
            Equip("fan"),
            Gust(North),
            Wait(30),
            Check(a => a.Save.Has("leaves:gi_gustdrift"), "the leaf drift is blown off the cave mouth"),
        });
        s.AddRange(EnterCave("gust"));
        s.AddRange(new[]
        {
            Shot("c_gust_inside"),
            Fight(),
            Check(a => W(a).All<Door>().Any(d => d.Id == "gh_gateE" && !d.Open), "the gate is shut"),
            PathTo(G(0, 0, 8.5f, 6.5f), 600, 0.1f),
            Gust(North),
            Wait(30),
            Check(a => a.Save.Has("pinwheel:gh_gate"), "the pinwheel spins"),
            Until(a => W(a).All<Door>().Any(d => d.Id == "gh_gateE" && d.Open), 60, "the gate opens"),
        });
        s.AddRange(BackRoomCharm("gh_charm", G(1, 0, 8.5f, 6.5f), "cloud"));
        s.AddRange(new[]
        {
            Note("== Glowworm Grotto (Mossbrook Vale): hookshot, and the bow"),
            Do(a => a.Play.WarpTo("mossbrook", new Vector2(42.5f, 9.4f), North)), Wait(80),
            ClearFoes(10),
            Shot("c_glowworm_outside"),
            Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 5f, "hooked over to the island"),
        });
        s.AddRange(EnterCave("glowworm"));
        s.AddRange(new[]
        {
            Shot("c_glowworm_inside"),
            Fight(),
            Check(a => W(a).All<Door>().Any(d => d.Id == "gg_gateE" && !d.Open), "the gate is shut"),
            PathTo(G(0, 0, 8f, 7.5f), 600, 0.1f),
            Equip("bow"),
            Shoot(North),
            Check(a => a.Save.Has("eye:gg_eye"), "an arrow shuts the stone eye"),
            Until(a => W(a).All<Door>().Any(d => d.Id == "gg_gateE" && d.Open), 60, "the gate opens"),
        });
        s.AddRange(BackRoomCharm("gg_charm", G(1, 0, 8.5f, 5.5f), "lodestone"));
        s.AddRange(new[]
        {
            Check(a => a.Save.Charm == "clover", "a new charm doesn't replace the one worn"),

            Note("== The charms page"),
            Press(Btn.Inventory), Wait(10),
            new PageStep { Page = "charms" }, Wait(10),
            Check(a => a.Play.OpenPackPage == "charms", "the pack turns to the charms page"),
            Shot("c_charms_page"),
            Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4),
            Press(Btn.Confirm), Wait(10),
            Check(a => a.Save.Charm == "lodestone" && a.Play.HasOverlay, "Down four times and Confirm wears the Lodestone Charm (and the pack stays open)"),
            Press(Btn.Confirm), Wait(10),
            Check(a => a.Save.Charm == "", "Confirm again takes it off"),
            Press(Btn.Confirm), Wait(10),
            Shot("c_charms_lodestone"),
            Press(Btn.Inventory), Wait(10),
            Check(a => !a.Play.HasOverlay, "the pack closes"),

            Note("== What the charms do"),
            // Lodestone: a gem three tiles off comes to Pip; without it, it stays put
            Teleport(20.5f, 9.5f, East), Wait(10),
            Do(a => { gems = a.Save.Gems; W(a).Add(new Pickup(ItemKind.GemGreen, P(a).Pos + new Vector2(3, 0))); }),
            Wait(90),
            Check(a => a.Save.Gems == gems + 1, "the Lodestone Charm draws a gem in"),
            Do(a => { a.Save.Charm = ""; gems = a.Save.Gems; W(a).Add(new Pickup(ItemKind.GemGreen, P(a).Pos + new Vector2(3, 0))); }),
            Wait(90),
            Check(a => a.Save.Gems == gems, "without it the gem stays where it fell"),
            Do(a => { foreach (var p in W(a).All<Pickup>()) p.Dead = true; }),

            // Cloud: falling into a pit doesn't hurt
            Do(a => { a.Save.Charm = "cloud"; a.Save.Hp = a.Save.MaxHp; hp = a.Save.Hp; }),
            Teleport(19.5f, 5.4f, North), Wait(5),
            Move(new Vector2(0, -1), 30),
            Until(a => P(a).State == Player.St.Normal, 200, "back up after the fall"),
            Check(a => a.Save.Hp == hp, "with the Cloud Charm a fall doesn't hurt"),
            Do(a => { a.Save.Charm = ""; P(a).Invuln = 0; }), Wait(80),
            Teleport(19.5f, 5.4f, North), Wait(5),
            Move(new Vector2(0, -1), 30),
            Until(a => P(a).State == Player.St.Normal, 200, "back up after the fall"),
            Check(a => a.Save.Hp == hp - 1, "without it a fall costs half a heart"),

            // Swift: a longer roll
            Do(a => a.Save.Charm = ""),
            RollFrom(d => rollPlain = d),
            Do(a => a.Save.Charm = "swift"),
            RollFrom(d => rollSwift = d),
            Check(a => { Console.WriteLine($"[caves] roll {rollPlain:0.00} tiles, with the Swift Charm {rollSwift:0.00}"); return rollSwift > rollPlain + 0.6f; }, "the Swift Charm rolls further"),

            // Whirl: the spin attack is ready sooner
            Do(a => a.Save.Charm = "whirl"),
            Teleport(20.5f, 9.5f, East), Wait(10),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = true), Wait(45),
            Check(a => P(a).Charge >= P(a).ChargeNeeded, "with the Whirl Charm a spin is ready after 0.75 seconds' hold"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = false), Wait(40),
            Do(a => a.Save.Charm = ""), Wait(10),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = true), Wait(45),
            Check(a => P(a).Charge < P(a).ChargeNeeded, "without it, not yet"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = false), Wait(40),

            // Clover: more drops
            Do(a => a.Save.Charm = ""),
            Drops(n => dropsWithout = n),
            Do(a => a.Save.Charm = "clover"),
            Drops(n => dropsWith = n),
            Check(a => { Console.WriteLine($"[caves] 300 drops: {dropsWithout} plain, {dropsWith} with the Clover Charm"); return dropsWith > dropsWithout + 50; }, "the Clover Charm brings more drops"),
        });
        return s;
    }
}
