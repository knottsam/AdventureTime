using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The roots script: the Rootwood Burrow's lower floor (Phase 3). The burrow has grown east to 96 wide and has two
/// floors; a new hole in the root gallery drops Pip unhurt to the landing. A sluice wheel struck with the sword waters
/// the floor: root bridges grow over the holes and roots choke two doorways; struck again, they wither. Over a root
/// bridge to the island and the dungeon map; Grubbletooth the great mole tunnels after Pip, can't be touched in the
/// earth, and is only caught (and open to the sword) when it bursts up through a grown snare of root. The compass;
/// the floor dried and the way out by the cistern and the stair (on the way, the Jump Feather over the dried gap to the cistern
/// ledge, whose root bridge grows only while both ways in are choked), which unseals the stair down in the entrance hall.
/// All of it keeps on a reload.
/// </summary>
public static partial class TestScripts
{
    private static GreatMole Mole(PipApp a) => W(a).All<GreatMole>().FirstOrDefault(m => !m.Dead);
    private static Tile BT(PipApp a, int cx, int cy, int lx, int ly) => W(a).Map[cx * 16 + lx, cy * 12 + ly];
    private static SluiceWheel Sluice(PipApp a, string id) => W(a).All<SluiceWheel>().First(s => s.Id == id);
    private const int Deep = BurrowDeep.Below;

    /// <summary>Strikes a sluice wheel from the side it faces.</summary>
    private static Step StrikeSluice(string id) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var s = Sluice(a, id);
            P(a).Pos = s.Pos + s.FacingDir * 1.0f;
            P(a).Facing = Entity.AngleOf(-s.FacingDir);
            P(a).StopMomentum();
        }),
        Wait(5), Press(Btn.Sword), Wait(40),
    });

    /// <summary>
    /// One round of the mole fight: Pip stands on a grown snare until the ground shakes under him, steps off, the mole
    /// bursts up into the roots and is caught, and Pip strikes it.
    /// </summary>
    private static Step MoleRound(int round, string shot = null) => new Lambda2(new Step[]
    {
        Until(a => Mole(a) == null || Mole(a).State == GreatMole.S.Under, 500, "the mole back under the earth"),
        Do(a =>
        {
            var snare = W(a).All<RootSnare>().OrderBy(s => s.Pos.X).ThenBy(s => s.Pos.Y).ElementAt(round % 4);
            P(a).Pos = snare.Pos;
            P(a).StopMomentum();
        }),
        Until(a => Mole(a) == null || Mole(a).State == GreatMole.S.Tremble, 500, "the ground shakes under Pip"),
        Do(a =>
        {
            var m = Mole(a);
            if (m == null) return;
            // off the snare to the side, out of reach of the burst
            P(a).Pos = m.Pos + new Vector2(m.Pos.X < W(a).Map.RoomOf(m.Pos).X * 16 + 8 ? 2.2f : -2.2f, 0);
            P(a).StopMomentum();
        }),
        Until(a => Mole(a) == null || Mole(a).IsSnagged, 120, "it bursts up into the snare and is caught"),
        shot == null ? Wait(0) : new Lambda2(new Step[] { Drawn(14), Shot(shot) }),
        Do(a =>
        {
            var m = Mole(a);
            if (m == null) return;
            P(a).Pos = m.Pos + new Vector2(0, 1.25f);
            P(a).Facing = North;
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(26), Press(Btn.Sword), Wait(26), Press(Btn.Sword), Wait(26),
    });

    private static List<Step> RootsTour()
    {
        int hp = 0, moleHp = 0, gems = 0;
        return new List<Step>
        {
            Wait(30),
            Do(a =>
            {
                a.Save = new SaveData { HasSword = true, HasShield = true, HasBow = true, HasFeather = true, Arrows = 30, MaxHp = 10, Hp = 10 };
                a.Save.Set("visited_burrow");
                a.Scene = a.Play;
                a.Play.Begin("burrow", G(2, 0, 8, 9.5f), North, false);
            }),
            Wait(40),
            Check(a => W(a).Map.W == 96 && W(a).Map.H == 24, "the Rootwood Burrow has grown east to 96 wide"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "mossbrook" && w.Area == new Rectangle(23, 23, 2, 1)), "the way out is where it was"),
            Check(a => W(a).Map.BossCell == new Point(1, 0) && W(a).Map.FloorOf(new Point(2, 0)).Name == "1F" && W(a).Map.FloorOf(new Point(Deep + 2, 0)).Name == "B1", "two floors; Gulper's hollow is still the boss room"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:burrow"), "the burrow hides a map, not yet found"),
            Check(a => W(a).All<Stairs>().Any(s => s.Down && !s.Open), "the entrance hall's stair down is sealed"),

            // ---------------- down the hole
            Note("== the drop"),
            Do(a => hp = a.Save.Hp),
            Teleport(G(2, 0, 13.7f, 10).X, G(2, 0, 13.7f, 10).Y, West),
            Move(new Vector2(-1, 0), 40),
            Until(a => W(a).Map.FloorOf(Map.CellOf(P(a).Pos)).Name == "B1" && P(a).State == Player.St.Normal, 240, "through the hole and down to the lower floor"),
            Check(a => a.Save.Hp == hp && W(a).CurrentRoom == new Point(Deep + 2, 0), "landed unhurt on the landing"),
            Check(a => !BurrowDeep.Watered(a.Save) && BT(a, Deep + 2, 0, 2, 5) == Tile.Pit && BT(a, Deep + 2, 0, 7, 11) == Tile.Floor, "dry: no bridge west, the south doorway open"),
            Wait(30),
            Drawn(4), Shot("roots-landing"),

            // ---------------- the sluice
            Note("== the sluice"),
            StrikeSluice("b_sluiceA"),
            Check(a => Sluice(a, "b_sluiceA").Turns == 1 && BurrowDeep.Watered(a.Save), "the sword turns the wheel and the spring runs"),
            Check(a => BT(a, Deep + 2, 0, 2, 5) == Tile.Roots && BT(a, Deep + 1, 0, 5, 3) == Tile.Roots, "root bridges grow over the holes"),
            Check(a => BT(a, Deep + 2, 0, 7, 11) == Tile.RootWall && BT(a, Deep + 1, 1, 15, 5) == Tile.RootWall, "roots choke the south doorway and the lair's east door"),
            Wait(60),
            Drawn(4), Shot("roots-watered"),
            StrikeSluice("b_sluiceA"),
            Check(a => !BurrowDeep.Watered(a.Save) && BT(a, Deep + 2, 0, 2, 5) == Tile.Pit && BT(a, Deep + 2, 0, 7, 11) == Tile.Floor, "struck again, the roots wither"),
            StrikeSluice("b_sluiceA"),
            Check(a => BurrowDeep.Watered(a.Save), "and back on"),

            // ---------------- the map
            Note("== the taproot hall"),
            PathTo(G(Deep + 2, 0, 1.5f, 5.5f), 600),
            PathTo(G(Deep + 1, 0, 10, 4), 600),
            OpenChest(G(Deep + 1, 0, 2.5f, 3.5f), North),
            Check(a => a.Save.Has("map:burrow"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("roots-map"),

            // ---------------- Grubbletooth
            Note("== the great mole"),
            KeepHeroAlive(true),
            PathTo(G(Deep + 1, 0, 8, 10), 600),
            PathTo(G(Deep + 1, 1, 8, 2.5f), 600),
            Until(a => a.Play.HasDialogue || Mole(a)?.Awake == true, 200, "the mole speaks up as Pip comes in"),
            SkipDialogue(),
            Until(a => Mole(a)?.Awake == true, 120, "Grubbletooth wakes"),
            Until(a => W(a).All<Door>().First(d => d.Id == "b_lairN").Solid, 120, "the lair shuts behind him"),
            Do(a => moleHp = Mole(a).Hp),
            Check(a => { var m = Mole(a); return m.Underground && !m.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = m.Pos + new Vector2(0, 1), Source = P(a) }) && m.Hp == moleHp; }, "in the earth the blade can't touch it"),
            Drawn(4), Shot("roots-mole"),
            // first, the open floor: it bursts up and isn't caught
            Do(a => { P(a).Pos = G(Deep + 1, 1, 8, 6); P(a).StopMomentum(); }),
            Until(a => Mole(a).State == GreatMole.S.Tremble, 500, "the ground shakes under Pip on the open floor"),
            Do(a => { P(a).Pos += new Vector2(0, 2.5f); P(a).StopMomentum(); }),
            Until(a => Mole(a).State == GreatMole.S.Burst || Mole(a).State == GreatMole.S.Swipe, 120, "it bursts up out in the open"),
            Check(a => { var m = Mole(a); return !m.IsSnagged && !m.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = m.Pos + new Vector2(0, 1), Source = P(a) }) && m.Hp == moleHp; }, "out in the open it shrugs off the blade"),
            Drawn(4), Shot("roots-burst"),
            MoleRound(0),
            Check(a => Mole(a) == null || Mole(a).Hp < moleHp, "caught in the roots, it can be struck"),
            Check(a => Mole(a) == null || Mole(a).Hp >= moleHp - GreatMole.BlowsPerSnag, "two blows at most, and it tears free"),
            MoleRound(1, "roots-snagged"),
            MoleRound(2), MoleRound(3), MoleRound(4), MoleRound(5),
            Until(a => Mole(a) == null, 400, "Grubbletooth is beaten"),
            Check(a => a.Save.Has(BurrowDeep.MoleFlag), "the lair is won"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "b_lairN").Solid, 120, "the lair opens again"),
            OpenChest(G(Deep + 1, 1, 8.5f, 7.5f), North),
            Check(a => a.Save.Has("compass:burrow"), "Pip has the COMPASS"),
            KeepHeroAlive(false),

            // ---------------- dry it, and out by the cistern and the stair
            Note("== the way out"),
            StrikeSluice("b_sluiceB"),
            Check(a => !BurrowDeep.Watered(a.Save) && BT(a, Deep + 1, 1, 15, 5) == Tile.Floor, "the lair's wheel dries the floor; its east door clears"),
            Until(a => W(a).All<RootSnare>().All(s => !s.Grown), 120, "the snares wither"),
            PathTo(G(Deep + 2, 1, 3, 6), 600),

            // ---------------- the cistern ledge: its root bridge grows only while both ways in are choked
            Note("== the cistern ledge"),
            Check(a => BT(a, Deep + 2, 1, 4, 9) == Tile.Pit && !a.Save.Has("chest:b_ledge"), "dry, the ledge's bridge has withered to a gap"),
            Do(a => BurrowDeep.SetWatered(W(a), true, instant: true)),
            Check(a => BT(a, Deep + 2, 1, 4, 9) == Tile.Roots && BT(a, Deep + 2, 0, 7, 11) == Tile.RootWall && BT(a, Deep + 1, 1, 15, 5) == Tile.RootWall, "watered, it grows, but only while both doorways in are choked"),
            Do(a => BurrowDeep.SetWatered(W(a), false, instant: true)),
            Do(a => gems = a.Save.Gems),
            PathTo(G(Deep + 2, 1, 5.4f, 9.5f), 600, 0.12f),
            Face(West),
            Hop(new Vector2(-1, 0), "roots-ledge-jump"),
            Check(a => P(a).Pos.X < (Deep + 2) * 16 + 4 && P(a).State == Player.St.Normal, "the Jump Feather clears the gap onto the ledge"),
            OpenChest(G(Deep + 2, 1, 2.5f, 9.6f), North),
            Check(a => a.Save.Has("chest:b_ledge") && a.Save.Gems > gems, "a gem hoard on the ledge"),
            Drawn(4), Shot("roots-ledge"),
            Do(a => { P(a).Pos = G(Deep + 2, 1, 3.3f, 9.5f); P(a).StopMomentum(); }),
            Face(East),
            Hop(new Vector2(1, 0)),
            Check(a => P(a).Pos.X > (Deep + 2) * 16 + 5 && P(a).State == Player.St.Normal, "and back over"),
            PathTo(G(Deep + 2, 1, 7.5f, 1.5f), 600),
            PathTo(G(Deep + 2, 0, 12.5f, 3), 600),
            Move(new Vector2(0, -1), 40),
            Until(a => W(a).CurrentRoom == new Point(1, 1) && !a.Play.Fading, 240, "up the stair to the entrance hall"),
            Check(a => a.Save.Has(BurrowDeep.StairFlag) && W(a).All<Stairs>().First(s => s.Down).Open, "climbed from below, the hall's stair is open"),
            Drawn(4), Shot("roots-hall"),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => BurrowDeep.SetWatered(W(a), true)),
            Do(a => a.Play.WarpTo("burrow", G(1, 1, 8, 9), North)),
            Wait(60),
            Check(a => BT(a, Deep + 2, 0, 2, 5) == Tile.Roots && BT(a, Deep + 2, 0, 7, 11) == Tile.RootWall, "the water is as it was left"),
            Check(a => Mole(a) == null && W(a).All<Stairs>().First(s => s.Down).Open, "no mole comes back, and the stair stays open"),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("burrow"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[roots] watered: {t}");
                bool reach = TrapSearch.LastReach.Contains(new Point((Deep + 1) * 16 + 3, 3)) && TrapSearch.LastReach.Contains(new Point((Deep + 1) * 16 + 8, 12 + 4));
                return traps.Count == 0 && reach;
            }, "watered, the lower floor has no traps and the island and lair can be reached"),
            Do(a => BurrowDeep.SetWatered(W(a), false)),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("burrow"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[roots] dry: {t}");
                return traps.Count == 0 && TrapSearch.LastReach.Contains(new Point((Deep + 2) * 16 + 8, 12 + 3));
            }, "dry, no traps either, and the cistern can be reached"),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("burrow"), jump: false);
                return traps.Count == 0 && TrapSearch.LastReach.Contains(new Point((Deep + 2) * 16 + 8, 12 + 3)) && !TrapSearch.LastReach.Contains(new Point((Deep + 2) * 16 + 2, 12 + 9));
            }, "without the feather, the ledge can't be reached"),
        };
    }
}
