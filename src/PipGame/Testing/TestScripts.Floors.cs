using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The floors script: the Glacier Temple's two floors. The chasm hall's chasm drops Pip unhurt into
/// the Undercroft below; stairs go up and down with no reload, so what Pip did on one floor stays
/// done; the hook gallery's key; the stair into the hookshot room, sealed until climbed from below;
/// an ordinary pit down there still hurts; and the dungeon map shows one floor at a time.
/// </summary>
public static partial class TestScripts
{
    private static List<Step> Floors()
    {
        const int B = Frostpeak.Below;
        GameWorld world = null;
        int hp = 0;
        Stairs Lid(PipApp a) => W(a).All<Stairs>().First(s => Map.CellOf(s.Pos) == new Point(0, 2));
        Step KillHere() => Do(a => { foreach (var e in W(a).All<Enemy>()) if (W(a).InCurrentRoom(e.Pos)) e.Dead = true; });
        Step Settled(Point room, string what) => Until(a => W(a).CurrentRoom == room && !a.Play.Fading && P(a).State == Player.St.Normal, 240, what);

        return new List<Step>
        {
            Wait(45),
            Chapter2Start("icetemple", Frostpeak.TempleEntryPos, North),
            Do(a => { a.Save.HasHookshot = true; a.Save.Equipped = "hookshot"; }),
            Wait(60),
            Do(a => world = W(a)),

            Note("== Two floors"),
            Check(a => W(a).Map.FloorOf(new Point(1, 2)).Name == "1F" && W(a).Map.FloorOf(new Point(B + 1, 2)).Name == "B1", "the temple is 1F, the Undercroft B1"),
            Check(a => W(a).Map.BossCell == new Point(1, 0), "the boss room is still the top of 1F"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Frostpeak.TempleEntryPos);
                return new[] { G(B + 2, 2, 8, 6), G(B + 1, 2, 8, 6), G(B, 2, 2, 6) }.All(p => TrapSearch.LastReach.Contains(new Point((int)p.X, (int)p.Y)));
            }, "the trap search reaches all three caverns below"),
            Check(a => !Lid(a).Open, "the stair down in the hookshot room is sealed"),

            Note("== The chasm drops Pip to the floor below"),
            Teleport(G(1, 2, 8, 6.5f).X, G(1, 2, 8, 6.5f).Y, North), Wait(30),
            KillHere(),
            Do(a => hp = a.Save.Hp),
            Move(new Vector2(0, -1), 60),
            Settled(new Point(B + 1, 2), "landed in the drop cavern"),
            Check(a => a.Save.Hp == hp, "the fall didn't hurt"),
            Check(a => Vector2.Distance(P(a).Pos, G(B + 1, 2, 8, 4.5f)) < 1.5f && W(a).TileAt(P(a).Pos) == Tile.Snow, "Pip landed in the snowdrift under the chasm"),
            Check(a => ReferenceEquals(W(a), world), "the same map, not reloaded"),
            Wait(20), Drawn(10), Shot("b1_landed"),
            KillHere(),

            Note("== Up the stair and back"),
            PathTo(G(B + 1, 2, 14.5f, 6), 600, 0.3f),
            PathTo(G(B + 2, 2, 3, 6), 600, 0.3f),
            KillHere(),
            PathTo(G(B + 2, 2, 12.5f, 2.6f), 600, 0.15f),
            WalkTo(G(B + 2, 2, 12.5f, 1.5f), 120, 0.3f),
            Settled(new Point(2, 2), "up into the rink"),
            Check(a => Vector2.Distance(P(a).Pos, G(2, 2, 12.5f, 2.6f)) < 0.3f, "by the stair on the rink's landing"),
            Check(a => !W(a).All<Enemy>().Any(e => W(a).Map.RoomOf(e.Pos) == new Point(1, 2)), "the chasm hall's foes are still gone"),
            Check(a => ReferenceEquals(W(a), world), "still not reloaded"),
            Drawn(10), Shot("rink_stair"),
            WalkTo(G(2, 2, 12.5f, 1.5f), 120, 0.3f),
            Settled(new Point(B + 2, 2), "back down the stair"),

            Note("== The hook gallery's key"),
            PathTo(G(B + 2, 2, 1, 6), 600, 0.3f),
            PathTo(G(B + 1, 2, 8, 6), 600, 0.3f),
            PathTo(G(B + 1, 2, 1, 6), 600, 0.3f),
            PathTo(G(B, 2, 10.5f, 6.5f), 600, 0.1f),
            KillHere(),
            Do(a => { foreach (var p in W(a).All<Pickup>()) p.Dead = true; }),
            Hook(West),
            Check(a => P(a).Pos.X < G(B, 2, 6, 0).X, "hooked across the gallery's chasm"),
            OpenChest(G(B, 2, 2.5f, 9.6f), North),
            Check(a => a.Save.Keys("icetemple") == 1, "small key B"),

            Note("== The lid lifts from below"),
            PathTo(G(B, 2, 3.5f, 2.6f), 600, 0.15f),
            WalkTo(G(B, 2, 3.5f, 1.5f), 120, 0.3f),
            Settled(new Point(0, 2), "up into the hookshot room"),
            Check(a => a.Save.Has(Frostpeak.UndercroftOpenFlag) && Lid(a).Open, "the stair in the hookshot room is open now"),
            KillHere(),
            Drawn(10), Shot("lid_open"),
            WalkTo(G(0, 2, 3.5f, 1.5f), 120, 0.3f),
            Settled(new Point(B, 2), "and down it again"),

            Note("== A pit with nothing under it still hurts"),
            Do(a => hp = a.Save.Hp),
            PathTo(G(B, 2, 5.5f, 4.5f), 600, 0.1f),
            Move(new Vector2(1, 0), 40),
            Until(a => P(a).State == Player.St.Normal && a.Save.Hp < hp, 200, "fell into the gallery's chasm"),
            Check(a => a.Save.Hp == hp - 1 && W(a).CurrentRoom == new Point(B, 2), "lost a heart and stayed in the gallery"),
        };
    }
}
