using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The drowned script: the Mirewood Sanctum's sunken wing (Phase 3), four rooms in its empty north-east cells. The
/// archway north of the eel pool is flooded to its roof at high tide and clear at low. With the wing's floodgates open
/// its water follows the tide, so at low tide the gallery's shaft is a drop; shut them while the tide is in, then let it
/// out, and the wing stays deep with the archway clear: in, and a swim to the map. Siltclaw the giant crayfish darts
/// untouchable through its deep pool; drained, it plods on the silt, and a lunge caught on the shield leaves it reeling
/// for two blows. The compass behind it; the gates and water as they were left after a reload; no traps in any mix of
/// tide and gates.
/// </summary>
public static partial class TestScripts
{
    private static Crayfish Cray(PipApp a) => W(a).All<Crayfish>().FirstOrDefault(c => !c.Dead);
    private static Tile ST(PipApp a, Point room, int lx, int ly) => W(a).Map[room.X * 16 + lx, room.Y * 12 + ly];
    private static bool PathExists(PipApp a, Vector2 to) => FindPath(W(a), P(a).Pos, to) != null;

    /// <summary>Strikes a floodgate wheel from the west.</summary>
    private static Step StrikeGate(string id) => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 120, "Pip steady by the wheel"),
        Do(a =>
        {
            var g = W(a).All<Floodgate>().First(g => g.Id == id);
            P(a).Pos = g.Pos + new Vector2(-1.0f, 0);
            P(a).Facing = Entity.AngleOf(new Vector2(1, 0));
            P(a).StopMomentum();
        }),
        Wait(4), Press(Btn.Sword), Wait(30),
    });

    /// <summary>Faces the crayfish with the shield up until a lunge rings off it.</summary>
    private sealed class CatchLunge : Step
    {
        private int _caught;
        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var c = Cray(a);
            var b = a.Input.ScriptButtons;
            if (f == 0) _caught = c?.Caught ?? 0;
            if (c == null || c.Caught > _caught || f > 600)
            {
                b[(int)Btn.Shield] = false;
                if (c != null && c.Caught == _caught) t.Fail("no lunge was caught on the shield");
                return true;
            }
            P(a).Facing = Entity.AngleOf(c.Pos - P(a).Pos);
            b[(int)Btn.Shield] = true;
            return false;
        }
    }

    /// <summary>Once Pip has his feet, in front of the reeling crayfish and one blow at it.</summary>
    private static Step StrikeCray() => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 90, "Pip steady"),
        Do(a =>
        {
            var c = Cray(a);
            if (c == null || !c.Reeling) return;
            var from = Vector2.Normalize(P(a).Pos - c.Pos + new Vector2(0.001f, 0));
            P(a).Pos = c.Pos + from * 1.4f;
            P(a).Facing = Entity.AngleOf(-from);
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(26),
    });

    private static Step CrayRound() => new Lambda2(new Step[] { new CatchLunge(), StrikeCray(), StrikeCray() });

    private static List<Step> DrownedTour()
    {
        int cHp = 0;
        var hall = SunkenWing.Hall;
        var gallery = SunkenWing.Gallery;
        var den = SunkenWing.Den;
        var crystalSpot = G(3, 3, 13.5f, 8.4f);
        return new List<Step>
        {
            Wait(30),
            Chapter5Start("sanctum", G(3, 2, 9.5f, 1.5f), East),
            Do(a => { a.Save.HasFlippers = true; a.Save.Set("visited_sanctum"); }),
            Wait(40),
            Check(a => W(a).Map.W == 64 && W(a).Map.H == 48 && W(a).Map.BossCell == new Point(1, 0), "the sanctum is still 64 by 48, Dredgemaw's pool still the boss room"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:sanctum"), "the sanctum hides a map, not yet found"),

            // ---------------- the drowned archway
            Note("== the archway"),
            Check(a => !Sanctum.TideLow(W(a)) && ST(a, hall, 7, 11) == Tile.Drowned && !PathExists(a, K(hall, 7.5f, 6.5f)), "at high tide the archway is flooded to its roof"),
            Drawn(4), Shot("drowned-arch"),
            Strike(crystalSpot, South, true),
            Check(a => ST(a, hall, 7, 11) == Tile.Silt && ST(a, hall, 6, 5) == Tile.Silt && ST(a, gallery, 6, 5) == Tile.Pit, "at low tide it clears; the gates open, the wing has drained with the tide"),
            PathTo(K(hall, 7.5f, 9.5f), 900),
            Check(a => W(a).CurrentRoom == hall && !PathExists(a, K(gallery, 1.5f, 5.5f)), "into the wing; the map's ledge is over a drop"),
            Drawn(4), Shot("drowned-low"),

            // ---------------- hold the wing deep while the tide goes out
            Note("== the floodgates"),
            PathTo(G(3, 2, 9.5f, 1.5f), 900),
            Strike(crystalSpot, South, false),
            Check(a => SunkenWing.High(a.Save) && ST(a, hall, 7, 11) == Tile.Drowned, "the tide comes in, and the open wing fills with it"),
            PathTo(G(3, 2, 9.5f, 1.5f), 900),
            StrikeGate("s_gateA"),
            Check(a => SunkenWing.Sealed(a.Save) && SunkenWing.High(a.Save) && W(a).All<Floodgate>().First(g => g.Id == "s_gateA").Turns == 1, "the wheel by the archway shuts the gates on a deep wing"),
            Strike(crystalSpot, South, true),
            Check(a => ST(a, hall, 7, 11) == Tile.Silt && ST(a, hall, 6, 5) == Tile.Water && ST(a, gallery, 6, 5) == Tile.Water, "the tide goes out, but the shut wing stays deep, and the archway is clear"),
            Check(a => ST(a, new Point(3, 3), 6, 5) == Tile.Silt, "(the rest of the sanctum is low)"),
            NoPike(),
            PathTo(K(gallery, 1.5f, 5.5f), 1500),
            Check(a => a.Save.Has("map:sanctum") || W(a).Map.RoomOf(P(a).Pos) == gallery, "a swim through the deep wing to the ledge"),
            OpenChest(K(gallery, 1.5f, 4.4f), North),
            Check(a => a.Save.Has("map:sanctum"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("drowned-map"),

            // ---------------- Siltclaw
            Note("== the giant crayfish"),
            KeepHeroAlive(true),
            PathTo(K(den, 7.5f, 9.4f), 1500),
            Until(a => Cray(a)?.Awake == true, 120, "the crayfish wakes"),
            Until(a => W(a).All<Door>().First(d => d.Id == "s_denS").Solid, 120, "its pool shuts"),
            Do(a => cHp = Cray(a).Hp),
            Check(a => { var c = Cray(a); return c.Swimming && !c.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = c.Pos + new Vector2(0, 1), Source = P(a) }) && c.Hp == cHp; }, "in deep water it darts out of reach of the blade"),
            Drawn(6), Shot("drowned-swim"),
            StrikeGate("s_gateC"),
            Check(a => !SunkenWing.Sealed(a.Save) && !SunkenWing.High(a.Save) && ST(a, den, 6, 5) == Tile.Silt, "the pool's wheel opens the gates: the wing drains to the low tide"),
            Until(a => Cray(a).State is Crayfish.S.Stalk or Crayfish.S.WindUp, 60, "on the silt it plods"),
            Do(a => { P(a).Pos = K(den, 8f, 9.2f); P(a).StopMomentum(); }),
            Drawn(4), Shot("drowned-silt"),
            Check(a => { var c = Cray(a); return !c.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = c.Pos + c.FacingDir, Source = P(a) }) && c.Hp == cHp; }, "its raised claws turn the blade"),
            new CatchLunge(),
            Check(a => Cray(a).Caught == 1, "a lunge rings off the shield, and it reels"),
            Drawn(4), Shot("drowned-reel"),
            StrikeCray(), StrikeCray(), StrikeCray(),
            Check(a => Cray(a).Hp == cHp - Crayfish.BlowsPerReel, "reeling, its tail is open: two blows, then it gathers itself"),
            CrayRound(), CrayRound(),
            Until(a => Cray(a) == null, 400, "Siltclaw is beaten"),
            Check(a => a.Save.Has(SunkenWing.CrayfishFlag), "the pool is won"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "s_denW").Solid, 120, "the way to the larder opens"),
            OpenChest(K(SunkenWing.Larder, 12.5f, 3.4f), North),
            Check(a => a.Save.Has("compass:sanctum"), "Pip has the COMPASS"),
            KeepHeroAlive(false),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => SunkenWing.SetSealed(W(a), true)),
            Do(a => Sanctum.SetTide(W(a), false)),
            Do(a => a.Play.WarpTo("sanctum", Sanctum.EntryPos, North)),
            Wait(60),
            Check(a => SunkenWing.Sealed(a.Save) && !SunkenWing.High(a.Save) && ST(a, hall, 6, 5) == Tile.Silt && ST(a, hall, 7, 11) == Tile.Drowned, "the shut wing stays dry under a high tide, as it was left"),
            Check(a => Cray(a) == null, "no crayfish comes back"),
            new LazyStep(a =>
            {
                var s = new List<Step>();
                foreach (var (low, shut, held) in new[] { (true, false, false), (false, false, false), (true, true, true), (false, true, false) })
                {
                    s.Add(Do(b =>
                    {
                        if (low) b.Save.Set(Sanctum.LowFlag); else b.Save.Flags.Remove(Sanctum.LowFlag);
                        if (shut) b.Save.Set(SunkenWing.SealFlag); else b.Save.Flags.Remove(SunkenWing.SealFlag);
                        if (held) b.Save.Set(SunkenWing.HeldFlag); else b.Save.Flags.Remove(SunkenWing.HeldFlag);
                        Sanctum.SetTide(W(b), low, true);
                    }));
                    s.Add(Check(b =>
                    {
                        var traps = TrapSearch.Find(W(b), Maps.DefaultSpawn("sanctum"), swim: true);
                        foreach (var tr in traps) Console.WriteLine($"[drowned] {(low ? "low" : "high")} tide, gates {(shut ? held ? "shut deep" : "shut dry" : "open")}: {tr}");
                        return traps.Count == 0;
                    }, $"{(low ? "low" : "high")} tide, gates {(shut ? held ? "shut on a deep wing" : "shut on a dry wing" : "open")}: no traps"));
                }
                return new Lambda2(s.ToArray());
            }),
        };
    }
}
