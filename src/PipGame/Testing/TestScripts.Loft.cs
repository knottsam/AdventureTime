using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The loft script: the Windmill Spire's top floor (Phase 3). The spire has grown east to 96 wide with a second floor;
/// a stair climbs from the mill floor's east end. A gust from the Gale Fan across a wind vane swings the whole loft's
/// wind east or west, and the gaps the wind runs along hold Pip up (east-wind gaps in an east wind, west-wind ones in a
/// west). The crosswind hall: east to the island, its vane swung west, west to the ledge and the map. The gantry's gap
/// in a west wind to the stair down, which unbars the stair up in the entrance hall. In the eyrie, Windhover the great
/// kestrel hangs out of reach on the wind and stoops on Pip; swinging the wind while it's aloft throws it into the wall,
/// dazed, for two blows. The compass; the wind as it was left after a reload, and no traps in either wind.
/// </summary>
public static partial class TestScripts
{
    private static GreatKestrel Kestrel(PipApp a) => W(a).All<GreatKestrel>().FirstOrDefault(k => !k.Dead);
    private static Tile WT(PipApp a, Point room, int lx, int ly) => W(a).Map[room.X * 16 + lx, room.Y * 12 + ly];

    /// <summary>A step chosen when it starts, from how things stand then.</summary>
    private sealed class LazyStep : Step
    {
        private readonly Func<PipApp, Step> _make;
        private Step _step;
        public LazyStep(Func<PipApp, Step> make) => _make = make;
        public override bool Run(TestRunner t, int frame)
        {
            if (frame == 0) _step = _make(t.App);
            return _step.Run(t, frame);
        }
    }

    /// <summary>Stands Pip beside a vane and gusts across it, to swing the wind west or east.</summary>
    private static Step GustVane(string id, bool west) => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 120, "Pip steady by the vane"),
        Do(a =>
        {
            var v = W(a).All<WindVane>().First(v => v.Id == id);
            P(a).Pos = v.Pos + new Vector2(west ? 1.1f : -1.1f, 0);
            P(a).Facing = Entity.AngleOf(new Vector2(west ? -1 : 1, 0));
            P(a).StopMomentum();
        }),
        Wait(4), Press(Btn.Item), Wait(40),
    });

    /// <summary>Once Pip has his feet, just south of the dazed kestrel and one blow at it.</summary>
    private static Step StrikeKestrel() => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 90, "Pip steady"),
        Do(a =>
        {
            var k = Kestrel(a);
            if (k == null || !k.Dazed) return;
            P(a).Pos = k.Pos + new Vector2(0, 1.3f);
            P(a).Facing = North;
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(26),
    });

    /// <summary>One round with Windhover: wait till it hangs on the wind, swing the wind on it, two blows while it's down.</summary>
    private static Step KestrelRound() => new Lambda2(new Step[]
    {
        Until(a => Kestrel(a) == null || Kestrel(a).State == GreatKestrel.S.Hover, 600, "the kestrel hanging on the wind"),
        new LazyStep(a => GustVane("w_vaneC", !SpireLoft.West(a.Save))),
        Until(a => Kestrel(a) == null || Kestrel(a).Dazed, 120, "thrown into the wall, dazed"),
        StrikeKestrel(), StrikeKestrel(),
        Do(a => { P(a).Pos = K(SpireLoft.Eyrie, 9.0f, 9.5f); P(a).StopMomentum(); }),
    });

    private static List<Step> LoftTour()
    {
        int kHp = 0, gems = 0;
        bool loftWest = false;
        var gal = SpireLoft.Gallery; // (in the first floor's top-left cell, so its tiles are numbered as the map's)
        bool GWest(PipApp a) => SpireLoft.West(a.Save, SpireLoft.GalleryFlag);
        var hall = SpireLoft.Hall;
        bool Reach(PipApp a, int x, int y) => TrapSearch.LastReach.Contains(new Point(x, y));
        return new List<Step>
        {
            Wait(30),
            Chapter4Start("windspire", G(2, 2, 12.5f, 3.5f), North, fan: true),
            Wait(40),
            Do(a => { a.Save.Set("switch:w_sw"); a.Play.WarpTo("windspire", G(2, 2, 12.5f, 3.5f), North); }),
            Wait(60),
            Check(a => W(a).Map.W == 96 && W(a).Map.H == 48, "the Windmill Spire has grown east to 96 wide"),
            Check(a => W(a).Map.BossCell == new Point(1, 0) && W(a).Map.FloorOf(new Point(1, 2)).Name == "1F" && W(a).Map.FloorOf(hall).Name == "2F", "two floors; Stormwing's loft is still the boss room"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:windspire"), "the spire hides a map, not yet found"),
            Check(a => W(a).All<Stairs>().Count(s => !s.Down && !s.Open) == 1, "the entrance hall's stair up is barred"),

            // ---------------- up the stair
            Note("== the landing"),
            PathTo(G(2, 2, 14.5f, 3.4f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == SpireLoft.Landing && !a.Play.Fading, 200, "up the stair into the loft"),
            Wait(20),
            Check(a => !SpireLoft.West(a.Save) && WT(a, hall, 10, 5) == Tile.Windway && WT(a, hall, 4, 8) == Tile.Sky, "an east wind: it holds up the gap that runs east, not the one that runs west"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Maps.DefaultSpawn("windspire"));
                return Reach(a, 71, 30) && Reach(a, 66, 21) && !Reach(a, 65, 30) && !Reach(a, 77, 44);
            }, "east: the island and the eyrie can be reached, the map's ledge and the gantry's stair can't"),
            Drawn(4), Shot("loft-east"),
            GustVane("w_vaneA", true),
            Check(a => SpireLoft.West(a.Save) && WT(a, hall, 10, 5) == Tile.Sky && WT(a, hall, 4, 8) == Tile.Windway, "a gust across the great vane swings the wind west: the other gap holds"),
            Check(a => W(a).All<WindVane>().First(v => v.Id == "w_vaneA").Turns == 1, "the vane turned once"),
            Check(a => W(a).All<WindVent>().Where(v => v.Veers).All(v => MathF.Abs(MathHelper.WrapAngle(v.Facing - v.BaseFacing - MathHelper.Pi)) < 0.01f), "every bellows in the loft swings round with it"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Maps.DefaultSpawn("windspire"));
                return !Reach(a, 71, 30) && !Reach(a, 66, 21);
            }, "west: the island is cut off from the landing"),
            GustVane("w_vaneA", true),
            Check(a => W(a).All<WindVane>().First(v => v.Id == "w_vaneA").Turns == 1 && SpireLoft.West(a.Save), "blown the way the wind already blows, nothing changes"),
            Wait(30),
            Drawn(4), Shot("loft-west"),
            GustVane("w_vaneA", false),
            Check(a => !SpireLoft.West(a.Save), "and back east"),

            // ---------------- the crosswind hall: east to the island, west to the map
            Note("== the crosswind hall"),
            PathTo(K(hall, 13.5f, 5.5f), 600),
            Do(a => { foreach (var b in W(a).All<Bat>()) if (W(a).Map.RoomOf(b.Pos) == hall) b.Dead = true; }), // (a bat knocking Pip off the island as its gap lets go is fair, but not for a test)
            PathTo(K(hall, 7.5f, 6.5f), 600),
            Check(a => W(a).Map.RoomOf(P(a).Pos) == hall && P(a).Pos.X < hall.X * 16 + 9, "over the east gap on the wind, to the island"),
            Drawn(4), Shot("loft-crossing"),
            GustVane("w_vaneB", true),
            Check(a => SpireLoft.West(a.Save) && WT(a, hall, 4, 8) == Tile.Windway, "the island's vane swings the wind west"),
            PathTo(K(hall, 1.5f, 6.5f), 600),
            OpenChest(K(hall, 1.5f, 5.4f), North),
            Check(a => a.Save.Has("map:windspire"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("loft-map"),
            PathTo(K(hall, 7.5f, 7.5f), 600),

            // ---------------- the gantry: west to the stair down into the entrance hall
            Note("== the gantry"),
            PathTo(K(SpireLoft.Gantry, 8, 3), 600),
            PathTo(K(SpireLoft.Gantry, 13.5f, 6.5f), 600),
            PathTo(K(SpireLoft.Gantry, 14.5f, 3.4f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == new Point(1, 3) && !a.Play.Fading, 200, "down the gantry's stair into the entrance hall"),
            Check(a => a.Save.Has(SpireLoft.StairFlag) && W(a).All<Stairs>().All(s => s.Open), "come down from above, the entrance hall's stair is unbarred"),
            PathTo(G(1, 3, 14.5f, 3.6f), 300),
            Move(new Vector2(0, -1), 30),
            Until(a => W(a).CurrentRoom == SpireLoft.Gantry && !a.Play.Fading, 200, "and back up"),
            PathTo(K(hall, 7.5f, 7.5f), 600),

            // ---------------- Windhover
            Note("== the great kestrel"),
            KeepHeroAlive(true),
            PathTo(K(SpireLoft.Eyrie, 7.5f, 9.0f), 600),
            Until(a => Kestrel(a)?.Awake == true, 120, "the kestrel wakes"),
            Until(a => W(a).All<Door>().First(d => d.Id == "w_eyrieS").Solid, 120, "the eyrie shuts"),
            Until(a => Kestrel(a).State == GreatKestrel.S.Hover, 300, "it hangs on the wind"),
            Do(a => kHp = Kestrel(a).Hp),
            Check(a => { var k = Kestrel(a); return !k.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = k.Pos + new Vector2(0, 1), Source = P(a) }) && k.Hp == kHp; }, "aloft, no blade reaches it"),
            Drawn(4), Shot("loft-hover"),
            Until(a => Kestrel(a).State == GreatKestrel.S.Dive, 300, "it stoops"),
            Drawn(6), Shot("loft-dive"),
            Until(a => Kestrel(a).State == GreatKestrel.S.Hover, 300, "and climbs back to hang on the wind"),
            Do(a => { P(a).Pos = K(SpireLoft.Eyrie, 9.0f, 9.5f); P(a).StopMomentum(); }),
            new LazyStep(a => GustVane("w_vaneC", !SpireLoft.West(a.Save))),
            Until(a => Kestrel(a).Dazed, 120, "the wind swung on it: thrown into the wall, dazed"),
            Check(a => { var k = Kestrel(a); float land = SpireLoft.West(a.Save) ? k.LandWest : k.LandEast; return MathF.Abs(k.Pos.X - land) < 0.01f && k.Falls == 1; }, "down by the downwind wall"),
            Drawn(4), Shot("loft-dazed"),
            StrikeKestrel(), StrikeKestrel(), StrikeKestrel(),
            Check(a => Kestrel(a).Hp == kHp - GreatKestrel.BlowsPerFall, "on the floor it can be struck: twice, then it shakes itself"),
            Do(a => { P(a).Pos = K(SpireLoft.Eyrie, 9.0f, 9.5f); P(a).StopMomentum(); }),
            Until(a => Kestrel(a).Aloft, 400, "it takes off again"),
            KestrelRound(), KestrelRound(),
            Until(a => Kestrel(a) == null, 400, "Windhover is beaten"),
            Check(a => a.Save.Has(SpireLoft.KestrelFlag), "the eyrie is won"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "w_eyrieS").Solid, 120, "the eyrie opens"),
            OpenChest(K(SpireLoft.Eyrie, 13.5f, 2.4f), North),
            Check(a => a.Save.Has("compass:windspire"), "Pip has the COMPASS"),
            KeepHeroAlive(false),

            // ---------------- the windward gallery, on the first floor, with a wind of its own
            Note("== the windward gallery"),
            Do(a => { loftWest = SpireLoft.West(a.Save); gems = a.Save.Gems; }),
            Do(a => a.Play.WarpTo("windspire", K(gal, 7.5f, 9.5f), North)), Wait(60), // down from the loft: warped, as a teleport across floors would slide
            Check(a => W(a).CurrentRoom == gal && W(a).Map.FloorOf(gal).Name == "1F" && W(a).Map[gal.X * 16 + 7, gal.Y * 12 + 11] == Tile.Floor, "north of the leaf store, through a door in its north wall"),
            Check(a => !GWest(a) && WT(a, gal, 10, 8) == Tile.Windway && WT(a, gal, 10, 1) == Tile.Sky && WT(a, gal, 5, 1) == Tile.Windway, "its wind blows east: the low gap east and the gap west hold, the high gap east doesn't"),
            Check(a =>
            {
                TrapSearch.Find(W(a), K(gal, 7.5f, 9.5f), jump: true);
                return Reach(a, 13, 7) && !Reach(a, 7, 2) && !Reach(a, 2, 2);
            }, "east, the door reaches the east ledge, not the north landing or the west ledge, even with the feather"),
            Do(a => { foreach (var b in W(a).All<Bat>()) if (W(a).Map.RoomOf(b.Pos) == gal) b.Dead = true; }),
            Drawn(4), Shot("gallery-east"),
            PathTo(K(gal, 13.5f, 7.5f), 600),
            GustVane("w_vaneG2", true),
            Check(a => GWest(a) && WT(a, gal, 10, 8) == Tile.Sky && WT(a, gal, 10, 1) == Tile.Windway && WT(a, gal, 5, 1) == Tile.Sky, "on the east ledge, its vane swings the gallery's wind west"),
            Check(a => SpireLoft.West(a.Save) == loftWest && WT(a, hall, 10, 5) == (loftWest ? Tile.Sky : Tile.Windway), "the loft's wind never stirs"),
            PathTo(K(gal, 7.5f, 2.5f), 600),
            Check(a => W(a).Map.RoomOf(P(a).Pos) == gal && P(a).Pos.Y < gal.Y * 12 + 5 && P(a).State == Player.St.Normal, "over the high gap to the north landing"),
            Drawn(4), Shot("gallery-landing"),
            GustVane("w_vaneG3", false),
            Check(a => !GWest(a) && WT(a, gal, 5, 1) == Tile.Windway && WT(a, gal, 10, 1) == Tile.Sky, "the landing's vane swings it east: the gap west holds, the way back lets go"),
            PathTo(K(gal, 2.5f, 2.6f), 600),
            OpenChest(K(gal, 2.5f, 2.4f), North),
            Check(a => a.Save.Has("chest:" + SpireLoft.GalleryChest) && a.Save.Gems > gems, "a gem hoard on the west ledge"),
            Drawn(4), Shot("gallery-hoard"),
            // and back: to the landing, a gust west over the chasm at the west ledge's vane, the high gap, swing it east, home
            PathTo(K(gal, 7.5f, 3.5f), 600),
            Until(a => P(a).State == Player.St.Normal, 120, "Pip steady on the landing"),
            Do(a => { P(a).Pos = K(gal, 7.4f, 4.5f); P(a).Facing = Entity.AngleOf(new Vector2(-1, 0)); P(a).StopMomentum(); }),
            Wait(4), Press(Btn.Item), Wait(40),
            Check(a => GWest(a) && W(a).All<WindVane>().First(v => v.Id == "w_vaneG4").Turns == 1, "a gust carries over the chasm and swings it west at the west ledge's vane"),
            PathTo(K(gal, 13.5f, 3.5f), 600),
            GustVane("w_vaneG2", false),
            Check(a => !GWest(a) && WT(a, gal, 10, 8) == Tile.Windway, "and east again on the east ledge"),
            PathTo(K(gal, 7.5f, 9.5f), 600),
            Check(a => P(a).Pos.Y > K(gal, 0, 9).Y && P(a).State == Player.St.Normal && SpireLoft.West(a.Save) == loftWest, "back by the door, and the loft's wind never stirred"),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => { SpireLoft.SetWest(W(a), true); SpireLoft.SetWest(W(a), true, flag: SpireLoft.GalleryFlag); }),
            Do(a => a.Play.WarpTo("windspire", Maps.DefaultSpawn("windspire"), North)),
            Wait(60),
            Check(a => WT(a, hall, 4, 8) == Tile.Windway && WT(a, hall, 10, 5) == Tile.Sky, "the wind is as it was left"),
            Check(a => GWest(a) && WT(a, gal, 10, 1) == Tile.Windway && WT(a, gal, 10, 8) == Tile.Sky && WT(a, gal, 5, 1) == Tile.Sky, "and so is the gallery's"),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), K(gal, 7.5f, 9.5f), jump: true); // from inside: the hub's gate isn't opened in this script
                foreach (var t in traps) Console.WriteLine($"[loft] gallery west: {t}");
                return traps.Count == 0 && !Reach(a, 13, 7) && !Reach(a, 7, 2);
            }, "the gallery in a west wind: the door's end alone, no traps, even with the feather"),
            Do(a => SpireLoft.SetWest(W(a), false, flag: SpireLoft.GalleryFlag)),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), K(gal, 7.5f, 9.5f), jump: true);
                foreach (var t in traps) Console.WriteLine($"[loft] gallery east: {t}");
                return traps.Count == 0;
            }, "the gallery in an east wind, no traps"),
            Check(a => Kestrel(a) == null && W(a).All<Stairs>().All(s => s.Open), "no kestrel comes back, and the stairs stay open"),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("windspire"));
                foreach (var t in traps) Console.WriteLine($"[loft] west: {t}");
                return traps.Count == 0;
            }, "west, no traps"),
            Do(a => SpireLoft.SetWest(W(a), false)),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("windspire"));
                foreach (var t in traps) Console.WriteLine($"[loft] east: {t}");
                return traps.Count == 0;
            }, "east, no traps"),
        };
    }
}
