using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Side-quest scripts: quests and quests4 (every side quest and Heart Piece, and the meadow's autumn after the final chapter).</summary>
public static partial class TestScripts
{
    /// <summary>Walks onto a pickup and waits out its item-get text.</summary>
    private static Step Collect(ItemKind kind, Func<PipApp, bool> got, string what) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var p = W(a).All<Pickup>().Where(k => k.Kind == kind).OrderBy(k => Vector2.Distance(k.Pos, P(a).Pos)).FirstOrDefault();
            if (p != null) { P(a).Pos = p.Pos + new Vector2(0, 0.9f); P(a).Facing = North; }
        }),
        Move(new Vector2(0, -1), 20),
        AdvanceUntil(a => !a.Play.HasDialogue && got(a), 600, what),
    });

    private static int _bossHpAfterBlade;
    private static HashSet<string> _flagsBefore;

    /// <summary>Talks to Dagny with the ember ore and waits for her forging offer to finish typing.</summary>
    private static Step DagnyOffer(string what) => new Lambda2(new Step[]
    {
        Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => Vector2.Distance(e.Pos, new Vector2(36.5f, 28.7f)) < 12).ToList()) e.Dead = true; }), // a fire bat would interrupt
        Teleport(35.3f, 28.7f, East), Wait(30),
        Press(Btn.Interact),
        Until(a => a.Play.HasDialogue, 60, what + " opened"),
        Until(a => !a.Play.DialogueTyping, 300, what + " typed out"),
    });

    /// <summary>Swings once at a held-still fire slime in Dagny's mine shaft and checks how much the sword took off.</summary>
    private static Step SwordHit(int damage, string what)
    {
        Slime target = null;
        int before = 0;
        return new Lambda2(new Step[]
        {
            Teleport(37.5f, 35.4f, North),
            Do(a => { target = new Slime(new Vector2(37.5f, 34.5f)) { Fire = true }; W(a).Add(target); }),
            Wait(2),
            Do(a => { target.Stun = 10; before = target.Hp; }),
            Press(Btn.Sword), Wait(8),
            Check(a => before - target.Hp == damage, what),
            Wait(20),
            Do(a => target.Dead = true),
        });
    }

    private static List<Step> Quests4()
    {
        int maxHp = 0;
        return new List<Step>
        {
            Wait(45),
            Chapter4Start("galeisles", new Vector2(20.5f, 36.6f), North, fan: true),
            Do(a => a.Save.HeartPieces = 8),
            Note("== Bryn's Runaway Kite"),
            Talk(new Vector2(20.5f, 36.6f), North),
            Wait(30), Shot("q4_bryn_asks"),
            SkipDialogue(),
            Check(a => a.Save.Has("q:kite:start"), "Bryn's quest started"),
            Do(a => a.Play.WarpTo("overworld", new Vector2(24.5f, 12.8f), North)), Wait(80),
            Check(a => W(a).All<LeafPile>().Count() >= 6, "leaf drifts across the meadow"),
            Teleport(26.5f, 8.5f, North), Wait(30), Shot("q4_hollow_drifts"),
            GustAt(Maps.KiteDrift),
            Check(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.Kite), "the Comet under the leaves"),
            Shot("q4_kite_found"),
            Collect(ItemKind.Kite, a => a.Save.Has("got:kite"), "picked up the Comet"),
            // a full quest log: every quest started, most unfinished, must still fit the page
            Do(a => { _flagsBefore = a.Save.Flags.ToHashSet(); foreach (var f in new[] { "q:lure:start", "q:lily:start", "q:lily:done", "q:purse:start", "q:pick:start", "got:pickaxe", "q:opal:start", "q:blade:start" }) a.Save.Set(f); }),
            Check(a => Quests.Log(a.Save).Count == 7, "seven quests in the log"),
            Press(Btn.Inventory), Wait(10), Press(Btn.Right), Wait(10), Press(Btn.Right), Wait(10), // items, map, quests
            Shot("q4_full_quest_log"),
            Press(Btn.Inventory), Wait(10),
            Do(a => a.Save.Flags = _flagsBefore),
            Do(a => a.Play.WarpTo("galeisles", new Vector2(20.5f, 36.6f), North)), Wait(80),
            Do(a => maxHp = a.Save.MaxHp),
            Talk(new Vector2(20.5f, 36.6f), North),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.Has("q:kite:done"), 900, "Bryn's reward"),
            Check(a => a.Save.HeartPieces == 9, "heart piece from Bryn"),

            Note("== The isles' treasure islets"),
            Do(a => a.Save.Set("pinwheel:gi_islet")),
            Do(a => a.Play.WarpTo("galeisles", new Vector2(7.5f, 30.5f), South)), Wait(60),
            OpenChest(new Vector2(7.5f, 32.4f), South),
            Check(a => a.Save.HeartPieces == 10, "heart piece on the pinwheel islet"),
            Teleport(42.5f, 11.5f, North), Wait(10),
            OpenChest(new Vector2(42.5f, 11.4f), North),
            Check(a => a.Save.HeartPieces == 11, "heart piece on the hook islet"),

            Note("== Pell's snowdrift"),
            Do(a => a.Play.WarpTo("frostpeak", new Vector2(11.5f, 29.5f), West)), Wait(80),
            Shot("q4_snowdrift"),
            Talk(new Vector2(12.9f, 32.0f), North), Wait(20), Shot("q4_pell"), SkipDialogue(),
            Do(a => maxHp = a.Save.MaxHp),
            GustAt(Frostpeak.SnowDriftPos),
            Check(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.HeartPiece), "a heart piece under the drift"),
            Collect(ItemKind.HeartPiece, a => a.Save.HeartPieces == 12, "picked up the drift's heart piece"),
            Check(a => a.Save.MaxHp == maxHp + 2, "twelve pieces: a new heart"),

            Note("== Autumn in the meadow"),
            Do(a => { a.Save.Set("got:galestone"); a.Save.Set("stormwing_defeated"); }),
            Do(a => a.Play.WarpTo("overworld", new Vector2(24f, 18f), North)), Wait(80),
            Check(a => W(a).Map.Autumnal && W(a).Map.Props.Any(p => p.Mesh == Models.AutumnTree), "autumn has reached the meadow"),
            Shot("q4_autumn_meadow"),
            Teleport(24f, 36f, North), Wait(30), Shot("q4_autumn_village"),
        };
    }

    // ------------------------------------------------------------------ side quests
    private static Step Talk(Vector2 standAt, float facing) => new Lambda2(new Step[] { Teleport(standAt.X, standAt.Y, facing), Wait(5), Press(Btn.Interact), Wait(10) });

    private static List<Step> SideQuests()
    {
        return new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", Maps.NewGameStart, North),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 20; a.Save.Set("visited_emberkeep"); a.Save.Set("corvin_defeated"); a.Save.Set("got:emberstone"); }),
            KeepHeroAlive(true),
            Do(a => a.Save.Set("heartbase")),
            Note("== Tobbin's lure"),
            Talk(new Vector2(29.7f, 39.5f), East), SkipDialogue(),
            Check(a => a.Save.Has("q:lure:start"), "lure quest started"),
            Teleport(30.5f, 10.6f, North), Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => a.Save.Has("got:lure") && !a.Play.HasDialogue, 300, "picked up the lure"),
            Talk(new Vector2(29.7f, 39.5f), East), AdvanceUntil(a => a.Save.Has("q:lure:done") && !a.Play.HasDialogue, 900, "lure returned"),
            Check(a => a.Save.HeartPieces == 1, "heart piece from Tobbin"),
            Note("== Wren's frost lily (start)"),
            Talk(new Vector2(21.5f, 32.7f), North), SkipDialogue(),
            Check(a => a.Save.Has("q:lily:start"), "lily quest started"),
            Note("== The Old Orchard's brook"),
            Do(a => a.Play.WarpTo("orchard", Farm.OrchardEntryPos, West)), Wait(70),
            Teleport(19.5f, 8.6f, North), Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 4.6f, "hooked across the brook"),
            PathTo(new Vector2(21.5f, 3.5f), 200, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_pond") && !a.Play.HasDialogue, 400, "orchard heart piece"),
            PathTo(new Vector2(22.5f, 3.4f), 200, 0.1f),
            HookTo(South, a => P(a).Pos.Y > 7.5f, "hooked back over the brook"),
            Do(a => a.Play.WarpTo("overworld", Maps.NewGameStart, North)), Wait(70),
            Note("== East woods nook"),
            Teleport(40.5f, 18.4f, North), Wait(90), Shot("s_nook_boulder"),
            Teleport(42.5f, 18.4f, North), Wait(5),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:ow_nook"), "nook boulder blown up"),
            PathTo(new Vector2(44.5f, 13.9f), 400, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_nook") && !a.Play.HasDialogue, 400, "nook heart piece"),
            Shot("s_nook"),

            Note("== Frostpeak"),
            Do(a => a.Play.WarpTo("frostpeak", Frostpeak.EntryPos, East)), Wait(80),
            Teleport(36.5f, 30.5f, East),
            PathTo(new Vector2(40.5f, 35.9f), 1500, 0.2f), AdvanceUntil(a => a.Save.Has("got:lily") && !a.Play.HasDialogue, 400, "frost lily"),
            PathTo(new Vector2(31.5f, 20.6f), 1500, 0.3f), Move(new Vector2(0, -1), 20), AdvanceUntil(a => a.Save.Has("got:hp_lake") && !a.Play.HasDialogue, 600, "lake heart piece"),
            Check(a => a.Save.HeartPieces == 4 && a.Save.MaxHp == 16, "four pieces made a heart"),
            Teleport(8.5f, 15.5f, North), Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 12f, "hooked onto the ledge"),
            OpenChest(new Vector2(5.5f, 11.3f), North),
            Check(a => a.Save.Has("got:purse"), "found Pell's purse"),
            PathTo(new Vector2(4.5f, 10.6f), 200, 0.1f),
            HookTo(South, a => P(a).Pos.Y > 15f, "back from the ledge"),
            Talk(new Vector2(12.9f, 31.95f), North), AdvanceUntil(a => a.Save.Has("q:purse:done") && !a.Play.HasDialogue, 900, "purse returned"),
            Check(a => a.Save.HeartPieces == 5, "heart piece from Pell"),

            Note("== Cinder Peak"),
            Do(a => a.Play.WarpTo("cinder", Cinder.EntryPos, West)), Wait(80),
            Teleport(16.5f, 26.5f, West), Equip("hookshot"),
            HookTo(West, a => P(a).Pos.X < 12f, "hooked onto the lava island"),
            OpenChest(new Vector2(11.5f, 26.4f), North),
            Check(a => a.Save.Has("got:pickaxe"), "found Dagny's pickaxe"),
            PathTo(new Vector2(12.5f, 25.5f), 200, 0.1f),
            HookTo(East, a => P(a).Pos.X > 15f, "back from the lava island"),
            Talk(new Vector2(35.3f, 28.7f), East), AdvanceUntil(a => a.Save.Has("q:pick:done") && !a.Play.HasDialogue, 900, "pickaxe returned"),
            Check(a => a.Save.HeartPieces == 6, "heart piece from Dagny"),
            Teleport(9.5f, 7.5f, North),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => Vector2.Distance(e.Pos, P(a).Pos) < 14).ToList()) e.Dead = true; }), // the imps up here would get in the hookshot's way
            HookTo(North, a => P(a).Pos.Y < 6.5f, "hooked onto the summit lava island"),
            PathTo(new Vector2(10.5f, 4.9f), 200, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_lava") && !a.Play.HasDialogue, 400, "lava heart piece"),
            PathTo(new Vector2(10.5f, 5.5f), 200, 0.1f),
            HookTo(East, a => P(a).Pos.X > 15.5f, "back from the summit island"),
            Teleport(6.5f, 29.3f, South), Wait(5),
            BombAt(South, new Vector2(0, -1)),
            Check(a => a.Save.Has("crack:cp_cave"), "cave boulder blown up"),
            OpenChest(new Vector2(6.5f, 32.4f), South),
            Check(a => a.Save.Has("got:fireopal"), "found the fire opal"),

            Note("== Dagny's Ember Blade"),
            Talk(new Vector2(35.3f, 28.7f), East), AdvanceUntil(a => a.Save.Has("q:blade:start") && !a.Play.HasDialogue, 900, "Dagny asked for ember ore"),
            Teleport(35.5f, 30.4f, South), Wait(90), Shot("s_shaft_boulder"),
            Teleport(37.5f, 31.2f, South), Wait(5),
            BombAt(South, new Vector2(0, -1)),
            Check(a => a.Save.Has("crack:cp_shaft"), "mine shaft blown open"),
            Collect(ItemKind.EmberOre, a => a.Save.Has("got:emberore"), "ember ore"),
            SwordHit(1, "the old sword takes one off a fire slime"),
            // too few gems: she keeps the ore and Pip keeps the old sword
            Do(a => a.Save.Gems = 40),
            DagnyOffer("Dagny's offer"),
            Press(Btn.Confirm), Wait(20), SkipDialogue(),
            Check(a => !a.Save.HasBlade && a.Save.Gems == 40, "no blade without the gems"),
            Do(a => a.Save.Gems = 130),
            DagnyOffer("Dagny's offer again"),
            Shot("s_blade_offer"),
            Press(Btn.Confirm), Wait(20),
            AdvanceUntil(a => a.Save.HasBlade && a.Play.HasDialogue && !a.Play.DialogueTyping, 900, "the blade forged"),
            Shot("s_ember_blade"),
            AdvanceUntil(a => !a.Play.HasDialogue, 300, "blade text closed"),
            Check(a => a.Save.Gems == 130 - SaveData.BladeCost, "the forging cost its gems"),
            SwordHit(2, "the Ember Blade takes two off a fire slime"),
            Do(a =>
            {
                // a guardian, stunned and open to the sword, loses only one from a blade hit
                var g = new Golem(new Vector2(20.5f, 36.5f));
                W(a).Add(g);
                g.State = Golem.S.Stunned;
                g.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, Blade = true, From = g.Pos + Vector2.UnitY, Source = P(a) });
                _bossHpAfterBlade = g.Hp;
                g.Dead = true;
            }),
            Check(a => _bossHpAfterBlade == 7, "bosses take no extra damage from the blade"),
            Shot("s_blade_swing"),

            Note("== Back to the village"),
            Do(a => a.Play.WarpTo("overworld", Maps.NewGameStart, North)), Wait(80),
            Talk(new Vector2(21.5f, 32.7f), North), AdvanceUntil(a => a.Save.Has("q:lily:done") && !a.Play.HasDialogue, 900, "lily given to Wren"),
            Talk(new Vector2(37.5f, 37.0f), North), AdvanceUntil(a => a.Save.Has("q:opal:done") && !a.Play.HasDialogue, 900, "opal given to Mira"),
            Check(a => a.Save.HeartPieces == 8 && a.Save.MaxHp == 18, "all eight pieces: two extra hearts"),
            Check(a => a.Save.MaxArrows == 50 && a.Save.MaxBombs == 30, "big quiver and bomb bag"),
            Press(Btn.Inventory), Wait(10), Press(Btn.Right), Wait(10), Press(Btn.Right), Wait(10), // items, map, quests
            Shot("s_quest_log"),
            // the big heart with one, two and three quarters filled (only drawn: the count goes back after)
            Do(a => a.Save.HeartPieces = 9), Shot("s_heart_1"),
            Do(a => a.Save.HeartPieces = 10), Shot("s_heart_2"),
            Do(a => a.Save.HeartPieces = 11), Shot("s_heart_3"),
            Do(a => a.Save.HeartPieces = 8),
            Press(Btn.Right), Wait(10),
            Shot("s_inventory"),
            Press(Btn.Inventory), Wait(10),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(90),
            Shot("s_minimap"),
        };
    }
}
