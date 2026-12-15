using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The lava script: Ember Keep's lava works (Phase 3). The keep has grown east to 96 wide with a basement; a stair goes
/// down from the hub. A cooling valve struck with the sword drains the whole floor (the basins cool to crust that can be
/// walked, the shafts empty) or floods it back (the lava returns, pumice floats up in the shafts). The gallery's island
/// valve lets Pip cross the basin low and the shaft high, to the dungeon map; the slag store's ledge needs it low; the
/// cooling works' stair climbs into the entrance hall and unseals the stair down there. In the lair, Cinderjaw the magma
/// salamander swims out of reach while the lava is high, is stranded on the crust when it's drained, takes two blows and
/// then floods it all back. The compass; on the first floor, the slag sluice with a level of its own: drained with the sword, crossed on
/// the crust, flooded by an arrow at its stiff valve from the far side, and on over the pumice to a gem hoard, the basement
/// never stirring; the lava as it was left after a reload, and no traps high or low.
/// </summary>
public static partial class TestScripts
{
    private static MagmaSalamander Salamander(PipApp a) => W(a).All<MagmaSalamander>().FirstOrDefault(s => !s.Dead);
    private static Vector2 K(Point room, float lx, float ly) => G(room.X, room.Y, lx, ly);
    private static Tile KT(PipApp a, Point room, int lx, int ly) => W(a).Map[room.X * 16 + lx, room.Y * 12 + ly];

    /// <summary>Strikes a valve from the south.</summary>
    private static Step StrikeValve(string id) => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 120, "Pip steady by the valve"),
        Do(a =>
        {
            var v = W(a).All<LavaValve>().First(v => v.Id == id);
            P(a).Pos = v.Pos + new Vector2(0, 1.0f);
            P(a).Facing = North;
            P(a).StopMomentum();
        }),
        Wait(4), Press(Btn.Sword), Wait(30),
    });

    /// <summary>Once Pip has his feet, beside the stranded salamander and one blow at it.</summary>
    private static Step StrikeSalamander() => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 90, "Pip steady"),
        Do(a =>
        {
            var s = Salamander(a);
            if (s == null || !s.Stranded) return;
            var from = Vector2.Normalize(P(a).Pos - s.Pos + new Vector2(0.001f, 0));
            P(a).Pos = s.Pos + from * 1.35f;
            P(a).Facing = Entity.AngleOf(-from);
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(26),
    });

    /// <summary>One round with Cinderjaw: drain the lava with the lair's valve, strike it twice on the crust, back to the rim before it floods.</summary>
    private static Step SalamanderRound() => new Lambda2(new Step[]
    {
        Until(a => Salamander(a) == null || Salamander(a).State == MagmaSalamander.S.Swim && !LavaWorks.Low(a.Save), 500, "the salamander swimming in high lava"),
        StrikeValve("e_valveC"),
        Until(a => Salamander(a) == null || Salamander(a).Stranded, 60, "drained, it's stranded on the crust"),
        StrikeSalamander(), StrikeSalamander(),
        Do(a => { P(a).Pos = K(LavaWorks.Lair, 1.5f, 6.5f); P(a).StopMomentum(); }),
    });

    private static List<Step> LavaTour()
    {
        int salHp = 0, gems = 0;
        bool basementLow = false;
        var hall = LavaWorks.Hall;
        var sluice = LavaWorks.Sluice;
        return new List<Step>
        {
            Wait(30),
            Chapter3Start("emberkeep", G(1, 2, 3.5f, 4), North),
            Wait(40),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 10; }),
            Check(a => W(a).Map.W == 96 && W(a).Map.H == 48, "Ember Keep has grown east to 96 wide"),
            Check(a => W(a).Map.BossCell == new Point(1, 0) && W(a).Map.FloorOf(new Point(1, 2)).Name == "1F" && W(a).Map.FloorOf(hall).Name == "B1", "two floors; Corvin's throne room is still the boss room"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:emberkeep"), "the keep hides a map, not yet found"),
            Check(a => W(a).All<Stairs>().Count(s => s.Down && !s.Open) == 1, "the entrance hall's stair down is sealed"),

            // ---------------- down the stair
            Note("== the valve hall"),
            PathTo(G(1, 2, 3.5f, 2.4f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == hall && !a.Play.Fading, 200, "down the stair into the lava works"),
            Wait(20),
            Check(a => !LavaWorks.Low(a.Save) && KT(a, hall, 12, 5) == Tile.Pumice && KT(a, hall, 5, 9) == Tile.Lava, "the lava is high: pumice floats in the shaft, the basin is lava"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Maps.DefaultSpawn("emberkeep"));
                var r = TrapSearch.LastReach;
                return r.Contains(new Point(LavaWorks.Lair.X * 16 + 1, 24 + 6)) && !r.Contains(new Point(LavaWorks.Works.X * 16 + 8, 36 + 5)) && !r.Contains(new Point(LavaWorks.Store.X * 16 + 7, 12 + 1));
            }, "high: the lair can be reached, the works and the store's ledge can't"),
            Drawn(4), Shot("lava-high"),
            StrikeValve("e_valveA"),
            Check(a => LavaWorks.Low(a.Save) && KT(a, hall, 12, 5) == Tile.Pit && KT(a, hall, 5, 9) == Tile.Crust, "the valve drains it: the basin cools to crust, the shaft empties"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Maps.DefaultSpawn("emberkeep"));
                var r = TrapSearch.LastReach;
                return !r.Contains(new Point(LavaWorks.Lair.X * 16 + 1, 24 + 6)) && r.Contains(new Point(LavaWorks.Works.X * 16 + 8, 36 + 5)) && r.Contains(new Point(LavaWorks.Store.X * 16 + 7, 12 + 1));
            }, "low: the works and the ledge open, the lair closes"),
            Wait(30),
            Drawn(4), Shot("lava-low"),

            // ---------------- the gallery: low to the island, high to the map
            Note("== the crust gallery"),
            PathTo(K(LavaWorks.Gallery, 13.5f, 5.5f), 600),
            PathTo(K(LavaWorks.Gallery, 5.5f, 6.5f), 600),
            Check(a => KT(a, LavaWorks.Gallery, 3, 5) == Tile.Pit, "over the crust to the island; the shaft beyond is empty"),
            StrikeValve("e_valveB"),
            Check(a => !LavaWorks.Low(a.Save) && KT(a, LavaWorks.Gallery, 3, 5) == Tile.Pumice, "the island's valve floods it: pumice bridges the shaft"),
            OpenChest(K(LavaWorks.Gallery, 1.5f, 3.4f), North),
            Check(a => a.Save.Has("map:emberkeep"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("lava-map"),
            PathTo(K(LavaWorks.Gallery, 5.5f, 6.5f), 600),
            StrikeValve("e_valveB"),
            PathTo(K(hall, 8, 4), 600),

            // ---------------- the store and the works, low
            Note("== the store and the works"),
            OpenChest(K(LavaWorks.Store, 8.5f, 2.4f), North),
            Check(a => a.Save.Has("chest:e_store"), "the store's ledge, over the crust"),
            PathTo(K(hall, 8, 4), 600),
            PathTo(K(LavaWorks.Works, 8, 2), 600),
            PathTo(K(LavaWorks.Works, 8, 4.5f), 300),  // (a row clear of the stair, which takes anyone who brushes it)
            PathTo(K(LavaWorks.Works, 14.5f, 3.4f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == new Point(1, 3) && !a.Play.Fading, 200, "up the works' stair into the entrance hall"),
            Check(a => a.Save.Has(LavaWorks.StairFlag) && W(a).All<Stairs>().All(s => s.Open), "climbed from below, the entrance hall's stair is open"),
            PathTo(G(1, 3, 14.5f, 3.6f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == LavaWorks.Works && !a.Play.Fading, 200, "and back down"),
            PathTo(K(hall, 8, 4), 600),

            // ---------------- Cinderjaw
            Note("== the magma salamander"),
            KeepHeroAlive(true),
            StrikeValve("e_valveA"),
            Check(a => !LavaWorks.Low(a.Save), "flooded again for the shaft"),
            PathTo(K(hall, 14.5f, 5.5f), 600),
            PathTo(K(LavaWorks.Lair, 2.5f, 6.5f), 600),
            Until(a => Salamander(a)?.Awake == true, 120, "the salamander wakes"),
            Until(a => W(a).All<Door>().First(d => d.Id == "e_lairW").Solid, 120, "the lair shuts"),
            Do(a => salHp = Salamander(a).Hp),
            Check(a => { var s = Salamander(a); return !s.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = s.Pos + new Vector2(0, 1), Source = P(a) }) && s.Hp == salHp; }, "in the lava no blade reaches it"),
            Drawn(4), Shot("lava-swim"),
            Until(a => Salamander(a).State == MagmaSalamander.S.Spit, 400, "it comes up to spit"),
            Drawn(10), Shot("lava-spit"),
            StrikeValve("e_valveC"),
            Until(a => Salamander(a).Stranded, 60, "drained, it's stranded on the crust"),
            Drawn(4), Shot("lava-stranded"),
            StrikeSalamander(), StrikeSalamander(), StrikeSalamander(),
            Check(a => Salamander(a).Hp == salHp - MagmaSalamander.BlowsPerStranding, "on the crust it can be struck: twice, then it rouses"),
            Do(a => { P(a).Pos = K(LavaWorks.Lair, 1.5f, 6.5f); P(a).StopMomentum(); }),
            Until(a => Salamander(a).State == MagmaSalamander.S.Swim, 300, "it roars and bursts the cooling"),
            Check(a => !LavaWorks.Low(a.Save) && Salamander(a).Floods == 1 && KT(a, LavaWorks.Lair, 5, 5) == Tile.Lava, "the lava floods back"),
            SalamanderRound(), SalamanderRound(),
            Until(a => Salamander(a) == null, 400, "Cinderjaw is beaten"),
            Check(a => a.Save.Has(LavaWorks.SalamanderFlag), "the lair is won"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "e_lairW").Solid, 120, "the lair opens"),
            Do(a => { if (LavaWorks.Low(a.Save)) LavaWorks.SetLow(W(a), false); }),
            OpenChest(K(LavaWorks.Lair, 14.5f, 7.4f), North),
            Check(a => a.Save.Has("compass:emberkeep"), "Pip has the COMPASS"),
            KeepHeroAlive(false),

            // ---------------- the slag sluice, on the first floor, with a lava level of its own
            Note("== the slag sluice"),
            Do(a => { basementLow = LavaWorks.Low(a.Save); a.Save.Arrows = 30; gems = a.Save.Gems; }),
            Do(a => a.Play.WarpTo("emberkeep", K(sluice, 8.5f, 9.5f), North)), Wait(60), // up from the basement: warped, as a teleport across floors would slide
            Check(a => W(a).CurrentRoom == sluice && W(a).Map.FloorOf(sluice).Name == "1F" && W(a).Map[sluice.X * 16 + 7, sluice.Y * 12 + 11] == Tile.Floor, "north of the heart room, through a door above its lava bridge"),
            Check(a => !LavaWorks.Low(a.Save, LavaWorks.SluiceFlag) && KT(a, sluice, 8, 7) == Tile.Lava && KT(a, sluice, 8, 3) == Tile.Pumice && KT(a, sluice, 8, 5) == Tile.Floor, "high: a basin of lava, then pumice afloat in the shaft"),
            Check(a =>
            {
                TrapSearch.Find(W(a), K(sluice, 8.5f, 9.5f), jump: true); // from inside: the heart room's bridge isn't raised in this script
                return TrapSearch.LastReach.Contains(new Point(8, 9)) && !TrapSearch.LastReach.Contains(new Point(8, 5)) && !TrapSearch.LastReach.Contains(new Point(8, 2));
            }, "high, only the strip by the door can be reached"),
            Drawn(4), Shot("lava-sluice-high"),
            StrikeValve("e_valveS"),
            Check(a => LavaWorks.Low(a.Save, LavaWorks.SluiceFlag) && KT(a, sluice, 8, 7) == Tile.Crust && KT(a, sluice, 8, 3) == Tile.Pit, "the sword drains it: crust, and an empty shaft"),
            Check(a => LavaWorks.Low(a.Save) == basementLow, "the basement's lava is left as it was"),
            Check(a =>
            {
                TrapSearch.Find(W(a), K(sluice, 8.5f, 9.5f), jump: true);
                return TrapSearch.LastReach.Contains(new Point(8, 5)) && !TrapSearch.LastReach.Contains(new Point(8, 2));
            }, "low, the middle strip can be reached, the ledge can't, even with the feather"),
            // over the crust, then flood it from the middle strip with an arrow at the valve
            PathTo(K(sluice, 3.5f, 5.5f), 600),
            Equip("bow"),
            ShootUntil(K(sluice, 3.5f, 5.5f), South, a => !LavaWorks.Low(a.Save, LavaWorks.SluiceFlag), "an arrow from the far side turns the stiff valve and floods it"),
            Check(a => KT(a, sluice, 8, 3) == Tile.Pumice && KT(a, sluice, 8, 7) == Tile.Lava && P(a).State == Player.St.Normal, "pumice floats up in the shaft, and Pip is safe on the middle strip"),
            Drawn(4), Shot("lava-sluice-middle"),
            PathTo(K(sluice, 8.5f, 2.45f), 600),
            OpenChest(K(sluice, 8.5f, 2.45f), North),
            Check(a => a.Save.Has("chest:" + LavaWorks.SluiceChest) && a.Save.Gems > gems, "a gem hoard on the ledge"),
            Drawn(4), Shot("lava-sluice-ledge"),
            // and back: over the pumice, drain it from the middle strip, over the crust
            PathTo(K(sluice, 3.5f, 5.5f), 600),
            ShootUntil(K(sluice, 3.5f, 5.5f), South, a => LavaWorks.Low(a.Save, LavaWorks.SluiceFlag), "drained again from the middle strip"),
            PathTo(K(sluice, 8.5f, 9.5f), 600),
            Check(a => P(a).Pos.Y > K(sluice, 0, 9).Y && P(a).State == Player.St.Normal && LavaWorks.Low(a.Save) == basementLow, "back by the door, and the basement never stirred"),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => LavaWorks.SetLow(W(a), true)),
            Do(a => a.Play.WarpTo("emberkeep", G(1, 2, 3.5f, 4), North)),
            Wait(60),
            Check(a => KT(a, hall, 5, 9) == Tile.Crust && KT(a, hall, 12, 5) == Tile.Pit, "the lava is as it was left"),
            Check(a => LavaWorks.Low(a.Save, LavaWorks.SluiceFlag) && KT(a, sluice, 8, 7) == Tile.Crust, "and so is the sluice's"),
            Check(a => Salamander(a) == null && W(a).All<Stairs>().All(s => s.Open), "no salamander comes back, and the stairs stay open"),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("emberkeep"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[lava] low: {t}");
                return traps.Count == 0;
            }, "low, no traps"),
            Do(a => { LavaWorks.SetLow(W(a), false); LavaWorks.SetLow(W(a), false, flag: LavaWorks.SluiceFlag); }),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("emberkeep"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[lava] high: {t}");
                return traps.Count == 0;
            }, "high, no traps"),
        };
    }
}
