using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// Foxglove Cave grown to four rooms in a loop (part of the caves script): the goblins' hall opening south once
/// cleared, the rubble bombed for the small key, the locked door, Gravelback the great cave snail (a blade or a
/// blast while its head is out only shuts it in its shell; a bomb on the closed shell cracks it and leaves it
/// dazed for two blows), the charm, the shortcut back to the entrance, and all of it as it was after a reload.
/// </summary>
public static partial class TestScripts
{
    private static Gravelback Snail(PipApp a) => W(a).All<Gravelback>().FirstOrDefault(s => !s.Dead);
    private static Door DoorNamed(PipApp a, string id) => W(a).All<Door>().First(d => d.Id == id);

    /// <summary>Pip stands a blade's reach from the snail, on the side towards the middle of its hollow, facing it.</summary>
    private static Step BesideSnail(float reach = 1.3f) => Do(a =>
    {
        var s = Snail(a);
        var mid = G(0, 1, 8, 6);
        var dir = mid - s.Pos;
        dir = dir.LengthSquared() < 0.25f ? new Vector2(1, 0) : Vector2.Normalize(dir);
        var p = P(a);
        p.Pos = W(a).NearestClear(s.Pos + dir * reach, p.Radius, p) ?? s.Pos + dir * reach;
        p.Facing = Entity.AngleOf(s.Pos - p.Pos);
        p.StopMomentum();
    });

    /// <summary>Walks Pip away from the snail for a moment (clear of the bomb he has just dropped).</summary>
    private sealed class AwayFromSnail : Step
    {
        public int Frames = 40;
        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var s = Snail(a);
            if (f >= Frames || s == null) { a.Input.ScriptMove = Vector2.Zero; return true; }
            var d = P(a).Pos - s.Pos;
            a.Input.ScriptMove = d.LengthSquared() > 0.0001f ? Vector2.Normalize(d) : new Vector2(1, 0);
            return false;
        }
    }

    /// <summary>One round as a player would play it: a blade on its head to shut it, a bomb dropped beside the shell, two blows while it's dazed.</summary>
    private static Step[] SnailRound(int round) => new Step[]
    {
        Equip("bombs"),
        Until(a => Snail(a) == null || Snail(a).State == Gravelback.S.Creep, 600, $"round {round}: the snail comes out"),
        BesideSnail(), Press(Btn.Sword),
        Until(a => Snail(a).InShell, 60, $"round {round}: a blow shuts it in"),
        Until(a => P(a).State == Player.St.Normal, 60, "the swing ends"), BesideSnail(1.45f), Press(Btn.Item), Wait(4), new AwayFromSnail(),
        Until(a => Snail(a).Dazed, 200, $"round {round}: the bomb cracks the shell"),
        Equip("bow"), // so the item button is safe
        BesideSnail(), Press(Btn.Sword), Wait(26), BesideSnail(), Press(Btn.Sword),
        Until(a => Snail(a) == null || Snail(a).Dying || Snail(a).InShell, 200, $"round {round}: two blows and it's back in"),
    };

    private static List<Step> FoxgloveGrown()
    {
        int hp = 0;
        var s = new List<Step>
        {
            Note("== Foxglove Cave grown: four rooms in a loop"),
            Check(a => W(a).Map.W == 32 && W(a).Map.H == 24 && W(a).Map.BossCell == new Point(0, 1), "the cave is two rooms by two, the snail's hollow its guardian's room"),
            PathTo(G(1, 0, 2, 6), 600), Wait(40),
            Check(a => !W(a).All<Chest>().Any(c => W(a).Map.RoomOf(c.Pos) == new Point(1, 0)), "no chest in the goblins' hall any more"),
            Check(a => !DoorNamed(a, "fc_hallS").Open, "the hall's south shutter is down"),
            Fight(),
            Until(a => DoorNamed(a, "fc_hallS").Open, 120, "the hall cleared, its south shutter lifts"),
            PathTo(G(1, 1, 8, 3), 600),
            Check(a => W(a).CurrentRoom == new Point(1, 1), "down into the rubble hall"),
            Shot("c_foxglove_rubble"),
            Equip("bow"),
            Fight(),
            PathTo(G(1, 1, 8.5f, 6.6f), 600, 0.1f),
            BombAt(South, new Vector2(0, -1)),
            Check(a => a.Save.Has("crack:fc_rubble"), "the rubble blown away"),
            OpenChest(G(1, 1, 12.5f, 9.45f), South),
            Check(a => a.Save.Keys("foxglove") == 1, "the cave's own small key"),
            PathTo(G(1, 1, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:fc_lock") && a.Save.Keys("foxglove") == 0, "the key opens the west door"),

            KeepHeroAlive(true),
            PathTo(G(0, 1, 12.6f, 6f), 600, 0.2f),
            Until(a => Snail(a).Awake, 120, "Gravelback wakes"),
            Until(a => !DoorNamed(a, "fc_lairE").Open, 120, "the shutter behind Pip comes down"),
            Wait(40), Shot("c_foxglove_snail"),

            // the rules, one at a time
            Do(a => { var g = Snail(a); g.Pos = G(0, 1, 6, 6); hp = g.Hp; }),
            Until(a => Snail(a).State == Gravelback.S.Creep, 200, "the snail is out"),
            BesideSnail(), Press(Btn.Sword), Wait(8),
            Check(a => Snail(a).InShell && Snail(a).Hp == hp, "a blade on its head sends it into its shell, unhurt"),
            Wait(20), BesideSnail(), Press(Btn.Sword), Wait(20),
            Check(a => Snail(a).InShell && Snail(a).Hp == hp, "nothing touches the closed shell"),
            Until(a => Snail(a).State == Gravelback.S.Creep, 400, "it peeps out again"),
            Teleport(G(0, 1, 12, 9).X, G(0, 1, 12, 9).Y),
            Do(a => Bomb.Blast(W(a), Snail(a).Pos + new Vector2(0.8f, 0), null)), Wait(4),
            Check(a => Snail(a).InShell && Snail(a).Cracks == 0, "a blast while its head is out only makes it flinch inside"),
            Do(a => Bomb.Blast(W(a), Snail(a).Pos + new Vector2(0.8f, 0), null)), Wait(4),
            Check(a => Snail(a).Dazed && Snail(a).Cracks == 1 && Snail(a).Hp == hp, "a blast on the closed shell cracks it, and the snail lolls out dazed"),
            Wait(10), Shot("c_foxglove_dazed"),
            BesideSnail(), Press(Btn.Sword), Wait(26), BesideSnail(), Press(Btn.Sword), Wait(4),
            Check(a => Snail(a).Hp == hp - 2, "two blows while it's dazed"),
            Wait(20), BesideSnail(), Press(Btn.Sword), Wait(10),
            Check(a => Snail(a).Hp == hp - 2, "and only two a crack"),
            Until(a => Snail(a).InShell, 120, "it gathers itself back into its shell"),
        };
        // the rest of it as a player would: twice more round
        s.AddRange(SnailRound(1));
        s.Add(Check(a => Snail(a).Phase2, "half beaten, it's quicker and spits"));
        s.Add(Teleport(G(0, 1, 13, 9).X, G(0, 1, 13, 9).Y, West)); // it spits from a little way off
        s.Add(Until(a => W(a).All<EnemyShot>().Any(e => e.K == EnemyShot.Kind.Goo), 600, "a glob of slime spat at Pip"));
        s.Add(Shot("c_foxglove_spit"));
        s.AddRange(SnailRound(2));
        s.AddRange(new[]
        {
            Until(a => a.Save.Has(Caves.GravelbackFlag), 300, "Gravelback beaten"),
            KeepHeroAlive(false),
            Until(a => a.Save.Has("reveal:fc_charm"), 60, "the charm's chest appears"),
            Until(a => DoorNamed(a, "fc_short").Open && DoorNamed(a, "fc_lairE").Open, 120, "the shortcut north and the east shutter open"),
            Wait(40),
            OpenChest(G(0, 1, 4.5f, 6.6f), North),
            Check(a => a.Save.HasCharm("clover"), "found the clover charm"),
            PathTo(G(0, 0, 11.6f, 9.4f), 600, 0.2f),
            Check(a => W(a).CurrentRoom == new Point(0, 0), "back up the shortcut into the first room"),
            Shot("c_foxglove_shortcut"),
            // as it was after a reload
            Do(a => a.Play.WarpTo("overworld", Caves.Get("foxglove").ExitPos, South)), Wait(60),
            Do(a => a.Play.WarpTo("foxglove", Caves.InsidePos, MathHelper.Pi)), Wait(60),
            Check(a => Snail(a) == null && DoorNamed(a, "fc_short").Open && DoorNamed(a, "fc_hallS").Open, "after a reload: the snail gone, the shutters up"),
            Check(a => W(a).All<Door>().First(d => d.Id == "fc_lock").Open && !W(a).All<CrackedWall>().Any(), "and the lock and the rubble as Pip left them"),
        });
        return s;
    }
}
