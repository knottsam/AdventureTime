using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The mirewood script: Mossbrook's row of Phase 2. Reedholm's ferry stop (the jetty, Ottilie's punt, Fen's hut) and
/// the marsh's reeds giving a gem now; Fen's errand; the ferry down the brook to the Mirewood, a map of its own; what
/// can be walked to there in chapter two; the marsh lights (bright, the sword passes through; they beckon over deep water
/// and tug Pip in; the shield braces against it; an arrow or a gust snuffs them, and then the sword finds them); the three
/// ferry lanterns (the hook isle, with a chest; the hollow behind a cracked boulder; the islet out in the deep, by
/// swimming), a light keeping away from a lit lantern, the moved shell a hop off the boardwalk, the ferry home, Fen's
/// Heart Piece, and gems instead for a save that took the marsh's Heart Piece before it moved.
/// </summary>
public static partial class TestScripts
{
    private static MarshLight LightNear(PipApp a, Vector2 at) => W(a).All<MarshLight>().Where(l => !l.Dead).OrderBy(l => Vector2.Distance(l.Pos, at)).FirstOrDefault();

    /// <summary>Stands Pip by the ferry, asks for it and says yes: off to the other end.</summary>
    private static Step TakeFerry(Vector2 standAt, float facing, string toMap, string what) => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal && !a.Play.HasDialogue, 200, "Pip ready by the ferry"),
        Teleport(standAt.X, standAt.Y, facing), Wait(5),
        Press(Btn.Interact), Wait(10),
        Check(a => a.Play.HasDialogue, "the ferry asks where to"),
        Until(a => !a.Play.DialogueTyping, 200, "the question typed out"),
        Press(Btn.Confirm),
        Until(a => W(a).Map.Name == toMap && !a.Play.Fading, 240, what),
        Wait(30),
    });

    private static Step LightLantern(Vector2 standAt, float facing, int count) => new Lambda2(new Step[]
    {
        PathTo(standAt, 600, 0.15f),
        Face(facing), Wait(4),
        Press(Btn.Interact), Wait(10),
        Check(a => Mirewood.Lit(a.Save) == count, $"lantern {count} of 3 lit"),
    });

    private static List<Step> MirewoodTour()
    {
        MarshLight ml = null;
        int gems = 0, pieces = 0, hp = 0;
        Vector2 lit = Vector2.Zero;
        return new List<Step>
        {
            Wait(30),
            Chapter2Start("mossbrook", Mirewood.JettyPos, North),
            Wait(40),

            // ---------------- Reedholm's ferry stop
            Note("== the ferry stop"),
            Check(a => W(a).Map.W == 48 && W(a).Map.H == 40, "Mossbrook keeps its size: the Mirewood is a map of its own"),
            Check(a => W(a).Map[18, 16] == Tile.Boardwalk && W(a).Map[15, 17] == Tile.Solid && W(a).All<Ferry>().Count() == 1 && W(a).All<Npc>().Any(n => n.Name == "Fen"),
                "a jetty into the brook with the ferry at its end, and Fen by her hut"),
            Check(a => !W(a).All<Pickup>().Any(p => p.Id == "hp_marsh") && W(a).All<Pickup>().Any(p => p.Id == "mv_reedgem" && p.Kind == ItemKind.GemRed),
                "the reeds out in the marsh hold a red gem now; their Heart Piece is Fen's"),
            Check(a => Maps.LandOf("mirewood") == "mossbrook" && Maps.All.Contains("mirewood"), "the Mirewood belongs to Mossbrook Vale"),
            TalkTo("Fen", a => a.Save.Has(Mirewood.LanternStart) && !a.Play.HasDialogue, "Fen asks Pip to relight the ferry lanterns"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Ferry Lanterns" && !q.Done && q.Status.Contains("0 lit")), "the errand is in the quest log"),
            Teleport(19.0f, 18.2f, North), Wait(10), Drawn(2), Shot("m_ferry_stop"),

            // ---------------- down the brook
            TakeFerry(Mirewood.JettyPos, North, "mirewood", "the ferry carries Pip down the brook to the Mirewood"),
            Check(a => W(a).Map.DisplayName == "The Mirewood" && Vector2.Distance(P(a).Pos, Mirewood.ArrivalPos) < 1, "at the Mirewood's landing"),
            Check(a =>
            {
                var reach = WalkReach(W(a), Mirewood.ArrivalPos);
                bool middle = reach.Contains(new Point(18, 22)), north = reach.Contains(new Point(20, 11)), roots = reach.Contains(new Point(31, 12));
                bool hook = reach.Contains(new Point(7, 7)), hollow = reach.Contains(new Point(35, 6)), islet = reach.Contains(new Point(34, 21)), shell = reach.Contains(Mirewood.ShellIslet);
                Console.WriteLine($"[mirewood] on foot: {reach.Count} tiles; middle {middle}, north {north}, root isle {roots}; hook isle {hook}, hollow {hollow}, lantern islet {islet}, shell islet {shell}");
                return middle && north && roots && !hook && !hollow && !islet && !shell;
            }, "on foot: the boardwalks and the three big islands; not the hook isle, the hollow, the lantern islet or the shell's islet"),
            Drawn(2), Shot("m_landing"),

            // ---------------- marsh lights
            Note("== marsh lights"),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => e is not MarshLight).ToList()) e.Dead = true; }),
            Do(a => ml = LightNear(a, new Vector2(14.5f, 21.5f))),
            Check(a => { int h = ml.Hp; ml.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = ml.Pos + new Vector2(0, 1), Source = P(a) }); return ml.Hp == h && ml.Bright; }, "bright, the sword passes through it"),
            // stood on the boardwalk by deep water, it beckons and tugs him in
            Teleport(13.5f, 23.3f, South), Do(a => { hp = a.Save.Hp; P(a).Invuln = 0; }),
            Until(a => ml.State == MarshLight.S.Lure && ml.Tugging, 400, "the light floats out over the deep and beckons"),
            Drawn(2), Shot("m_lure"),
            Until(a => ml.Plunges == 1, 300, "its tug draws Pip off the boardwalk into the water"),
            Until(a => P(a).State == Player.St.Normal, 200, "back on the boardwalk"),
            Check(a => W(a).TileAt(P(a).Pos) != Tile.Water && a.Save.Hp < hp && ml.State == MarshLight.S.Flee, "set back on the planks a little hurt, while the light flits off"),
            KeepHeroAlive(true),
            // braced on the shield, he holds firm
            Teleport(13.5f, 23.3f, North),
            Do(a => { a.Input.ScriptButtons[(int)Btn.Shield] = true; P(a).Invuln = 0; }),
            Until(a => ml.State == MarshLight.S.Lure && ml.Tugging, 600, "it beckons again"),
            Wait(150),
            Check(a => ml.Plunges == 1 && P(a).State == Player.St.Normal && W(a).TileAt(P(a).Pos) == Tile.Boardwalk, "braced behind the shield, Pip holds firm"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = false),
            // an arrow snuffs it; then the sword finds it
            Do(a => ml.TakeHit(new Hit { Damage = 1, Kind = HitKind.Arrow, From = P(a).Pos, Source = P(a) })),
            Check(a => ml.State == MarshLight.S.Snuffed && ml.Hp == 2 && ml.Snuffs == 1, "an arrow snuffs its glow"),
            Drawn(2), Shot("m_snuffed"),
            Do(a => { ml.Pos = P(a).Pos + new Vector2(0, -1.0f); P(a).Facing = North; }),
            Press(Btn.Sword), Wait(26),
            Do(a => { if (!ml.Dead) { ml.Pos = P(a).Pos + new Vector2(0, -1.0f); P(a).Facing = North; } }),
            Press(Btn.Sword), Wait(26),
            Check(a => ml.Dead, "snuffed and low, two blows put it out"),
            // a gust snuffs one too, and it lights up again before long
            Do(a => { a.Save.HasFan = true; ml = LightNear(a, new Vector2(21.5f, 16.5f)); ml.TakeHit(new Hit { Damage = 0, Kind = HitKind.Gust, From = ml.Pos + new Vector2(0, 2), Source = P(a) }); }),
            Check(a => ml.State == MarshLight.S.Snuffed, "a gust from the Gale Fan snuffs another"),
            Until(a => ml.Bright, 60 * 5, "it glows again before long"),
            KeepHeroAlive(false),

            // ---------------- the hook isle (the hookshot)
            Note("== the hook isle"),
            Do(a => { a.Save.HasHookshot = true; a.Save.HasBombs = true; a.Save.Bombs = 10; gems = a.Save.Gems; }),
            Do(a => { foreach (var l in W(a).All<MarshLight>()) l.Dead = true; }), // (a tug mid-hook is fair, but not for a test)
            Teleport(15.5f, 11.5f, West), Wait(5),
            Equip("hookshot"),
            HookTo(West, a => P(a).Pos.X < 11, "hooked over the water to the west isle"),
            LightLantern(new Vector2(7.5f, 7.6f), North, 1),
            Drawn(4), Shot("m_lantern_hook"),
            OpenChest(new Vector2(5.5f, 11.4f), North),
            Check(a => a.Save.Gems > gems, "a gem hoard on the hook isle"),
            PathTo(new Vector2(10.5f, 11.5f), 600, 0.15f),
            HookTo(East, a => P(a).Pos.X > 14, "and hooked back"),

            // ---------------- the hollow (bombs)
            Note("== the hollow"),
            PathTo(new Vector2(35.5f, 9.6f), 900, 0.15f),
            Drawn(2), Shot("m_hollow_shut"),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:" + Mirewood.RootsId), "a bomb breaks the boulder in the hollow's mouth"),
            LightLantern(new Vector2(35.5f, 6.6f), North, 2),
            Drawn(4), Shot("m_lantern_hollow"),

            // ---------------- the islet out in the deep (the Flippers)
            Note("== the lantern islet"),
            Do(a => a.Save.HasFlippers = true),
            Teleport(33.5f, 21.5f, East), Wait(5),
            Check(a => P(a).Swimming, "swimming out in the deep"),
            WalkInto(new Vector2(1, 0), a => W(a).TileAt(P(a).Pos) == Tile.Grass, 300, "ashore on the lantern islet"),
            Do(a => { P(a).Pos = new Vector2(34.5f, 21.5f); P(a).StopMomentum(); }),
            Face(North), Wait(4), Press(Btn.Interact), Wait(10),
            Check(a => Mirewood.Lit(a.Save) == 3 && a.Play.CurrentToast == "The last ferry lantern is lit! Tell Fen.", "the third lantern lit, and that's all of them"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Ferry Lanterns" && q.Status.Contains("Tell Fen")), "the log says to tell Fen"),
            Drawn(4), Shot("m_lantern_islet"),
            // a marsh light by a lit lantern keeps away from it, and from Pip beside it
            Do(a => { foreach (var o in W(a).All<MarshLight>().Where(o => Vector2.Distance(o.Pos, new Vector2(31.5f, 19.5f)) < 3).ToList()) o.Dead = true; var l = new MarshLight(new Vector2(31.5f, 19.5f)); W(a).Add(l); ml = l; lit = new Vector2(35.5f, 20.5f); }),
            Wait(240),
            Check(a => { Console.WriteLine($"[mirewood] the light by the lantern: {ml.State}, lures {ml.Lures}, {Vector2.Distance(ml.Pos, lit):0.0} tiles from it (started 4.1), dead {ml.Dead}"); return ml.Lures == 0 && Vector2.Distance(ml.Pos, lit) > Vector2.Distance(new Vector2(31.5f, 19.5f), lit); }, "a marsh light near a lit lantern keeps its distance and never beckons"),

            // ---------------- the shell a hop off the boardwalk (the Jump Feather)
            Note("== the shell's islet"),
            Do(a => { a.Save.HasFeather = true; foreach (var l in W(a).All<MarshLight>()) l.Dead = true; }),
            Teleport(24.5f, 22.5f, East), Wait(5),
            Hop(new Vector2(1, 0), "m_hop"),
            Until(a => a.Save.Has("got:shell_mv_islet"), 120, "the glimmer shell on the islet, moved here under its old id"),
            Until(a => P(a).State == Player.St.Normal && !a.Play.HasDialogue, 200, "Pip ready"),
            Teleport(26.5f, 22.5f, West), Wait(5),
            Hop(new Vector2(-1, 0)),
            Check(a => P(a).Pos.X < 25 && W(a).TileAt(P(a).Pos) == Tile.Boardwalk, "and back"),

            // ---------------- home, and Fen's reward
            Note("== home"),
            TakeFerry(new Vector2(5.5f, 25.5f), West, "mossbrook", "the ferry takes Pip back up the brook"),
            Check(a => Vector2.Distance(P(a).Pos, Mirewood.JettyPos) < 1, "on Reedholm's jetty"),
            Do(a => { pieces = a.Save.HeartPieces; gems = a.Save.Gems; }),
            TalkTo("Fen", a => a.Save.Has(Mirewood.LanternDone) && !a.Play.HasDialogue, "Fen thanks Pip"),
            Check(a => a.Save.HeartPieces == pieces + 1 && a.Save.Has("got:hp_marsh"), "a Heart Piece: the one from the marsh's reeds"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Ferry Lanterns" && q.Done), "the errand is done"),
            Until(a => P(a).State == Player.St.Normal && !a.Play.HasDialogue, 200, "done holding it up"),
            // a save that took the marsh's Heart Piece before it moved gets gems instead, so the count stays at 21
            Do(a => { a.Save.Flags.Remove(Mirewood.LanternDone); pieces = a.Save.HeartPieces; gems = a.Save.Gems; }),
            Wait(40), // (past the moment a mashed press after a talk is ignored)
            TalkTo("Fen", a => a.Save.Has(Mirewood.LanternDone) && !a.Play.HasDialogue, "Fen thanks Pip (an older save)"),
            Check(a => a.Save.HeartPieces == pieces && a.Save.Gems > gems, "with the marsh's piece already taken, gems instead"),
            Drawn(2), Shot("m_home"),
        };
    }
}
