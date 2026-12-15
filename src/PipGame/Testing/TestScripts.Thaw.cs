using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The thaw script: the Glacier Temple's grown Undercroft (Phase 3). Two caverns south of the drop cavern. A cold arrow
/// only stops in a cold brazier's frost; one flown through a torch first burns, and lights it: the room thaws, the ice
/// melts to water, the frozen fall opens, and the block of ice (slid to the pier while it was frozen) floats as a raft.
/// Ridden from the pier, round the basin and through the fall, it reaches the ledge and the dungeon map; the frost crystal
/// freezes the room again. In the lair, thawing the pool wakes Rimecoil the ice serpent, who can only be struck when it
/// rests its head on the path of ice its breath froze; the path thaws as it dives, and anyone left on it goes in. The
/// compass; on the first floor, the frozen moat: the block slid down its channel, the room thawed, the raft ridden to the
/// island and its gem hoard, the island's crystal setting the raft fast in the ring and the block pushed out to walk back;
/// the rooms as they were left after a reload, and no traps thawed or frozen.
/// </summary>
public static partial class TestScripts
{
    private static IceSerpent Serpent(PipApp a) => W(a).All<IceSerpent>().FirstOrDefault(s => !s.Dead);
    private static IceRaft Raft(PipApp a) => W(a).All<IceRaft>().FirstOrDefault(r => !r.Dead && W(a).Map.RoomOf(r.Pos) == W(a).CurrentRoom); // the one in this room: the hall and the moat each have one
    private static PushBlock Floe(PipApp a) => W(a).All<PushBlock>().FirstOrDefault(b => !b.Dead && b.Model == Models.IceFloe && W(a).Map.RoomOf(b.Pos) == W(a).CurrentRoom);
    private static Vector2 H(float lx, float ly) => G(Undercroft.Hall.X, Undercroft.Hall.Y, lx, ly);
    private static Vector2 Lr(float lx, float ly) => G(Undercroft.Lair.X, Undercroft.Lair.Y, lx, ly);
    private static Tile HT(PipApp a, int lx, int ly) => W(a).Map[Undercroft.Hall.X * 16 + lx, Undercroft.Hall.Y * 12 + ly];
    private static Tile LT(PipApp a, int lx, int ly) => W(a).Map[Undercroft.Lair.X * 16 + lx, Undercroft.Lair.Y * 12 + ly];
    private static Vector2 M(float lx, float ly) => G(Undercroft.Moat.X, Undercroft.Moat.Y, lx, ly);
    private static Point MP(int lx, int ly) => new(Undercroft.Moat.X * 16 + lx, Undercroft.Moat.Y * 12 + ly);
    private static Tile MT(PipApp a, int lx, int ly) => W(a).Map[Undercroft.Moat.X * 16 + lx, Undercroft.Moat.Y * 12 + ly];

    /// <summary>Stands at a spot and shoots that way until something is true (an enemy can knock Pip about as he aims).</summary>
    private static Step ShootUntil(Vector2 at, float facing, Func<PipApp, bool> done, string what) => new ShootRetry { At = at, Facing = facing, Done = done, What = what };

    private sealed class ShootRetry : Step
    {
        public Vector2 At;
        public float Facing;
        public Func<PipApp, bool> Done;
        public string What;
        private int _tries, _wait;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var p = P(a);
            if (f == 0) { _tries = 0; _wait = 0; }
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (Done(a)) { t.Log("ok: " + What); return true; }
            if (_wait-- > 0) return false;
            if (p.State != Player.St.Normal) return false;
            if (_tries >= 6) { t.Fail("Never managed: " + What); return true; }
            _tries++;
            p.Pos = At;
            p.StopMomentum();
            p.Facing = Facing;
            a.Input.ScriptButtons[(int)Btn.Item] = true;
            _wait = 50;
            return false;
        }
    }

    /// <summary>Once Pip has his feet (a shard may have caught him), out by the resting head and one blow at it.</summary>
    private static Step StrikeHead() => new Lambda2(new Step[]
    {
        Until(a => P(a).State == Player.St.Normal, 60, "Pip steady"),
        Do(a =>
        {
            var s = Serpent(a);
            if (s == null || !s.Resting) return;
            var dir = Vector2.Normalize(s.Pos - s.Base);
            P(a).Pos = s.Pos + dir * 1.05f;
            P(a).Facing = Entity.AngleOf(-dir);
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(26),
    });

    /// <summary>One round of the serpent fight: wait by the pool's north edge, then walk out on its path and strike its head.</summary>
    private static Step SerpentRound(bool stayOnPath = false) => new Lambda2(new Step[]
    {
        Until(a => Serpent(a) == null || Serpent(a).State == IceSerpent.S.Swim, 500, "the serpent under the water"),
        Do(a => { P(a).Pos = Lr(8.5f, 1.8f); P(a).Facing = South; P(a).StopMomentum(); }),
        Until(a => Serpent(a) == null || Serpent(a).Resting, 600, "it surfaces, breathes and rests its head on the ice"),
        StrikeHead(), StrikeHead(),
        stayOnPath ? Wait(0) : Do(a => { P(a).Pos = Lr(8.5f, 1.6f); P(a).StopMomentum(); }),
    });

    private static List<Step> ThawTour()
    {
        int hp = 0, serpentHp = 0, gems = 0;
        return new List<Step>
        {
            Wait(30),
            Chapter2Start("icetemple", G(Frostpeak.Below + 1, 2, 8, 9), South),
            Wait(40),
            Do(a => { a.Save.HasHookshot = true; a.Save.Arrows = 30; }),
            Check(a => W(a).Map.W == 96 && W(a).Map.H == 48 && W(a).Map.BossCell == new Point(1, 0), "the temple keeps its size and its boss room"),
            Check(a => W(a).Map.FloorOf(Undercroft.Hall).Name == "B1" && W(a).Map.FloorOf(Undercroft.Lair).Name == "B1", "the two new caverns are in the Undercroft"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:icetemple"), "the temple hides a map, not yet found"),

            // ---------------- the meltwater hall, frozen
            Note("== the meltwater hall"),
            PathTo(H(8, 1.6f), 600),
            Wait(30),
            Check(a => W(a).CurrentRoom == Undercroft.Hall && HT(a, 8, 5) == Tile.Ice && HT(a, 6, 10) == Tile.Icefall, "frozen: an ice basin, and a frozen fall walls in the ledge"),
            Check(a =>
            {
                var reach = TrapSearch.Find(W(a), Maps.DefaultSpawn("icetemple"));
                return TrapSearch.LastReach.Contains(new Point(Undercroft.Hall.X * 16 + 8, 36 + 5)) && !TrapSearch.LastReach.Contains(new Point(Undercroft.Hall.X * 16 + 2, 36 + 9));
            }, "the basin can be walked, the map's ledge can't be reached"),
            Drawn(4), Shot("thaw-frozen"),
            // a cold arrow just sticks in the frost
            ShootUntil(H(2.5f, 3.5f), North, a => P(a).State == Player.St.Normal && !W(a).All<Arrow>().Any() && a.Save.Arrows < 30, "a plain arrow at the cold brazier"),
            Check(a => !Undercroft.Thawed(a.Save, Undercroft.Hall), "a cold arrow lights nothing"),
            // slide the block of ice to the pier
            Teleport(H(3.4f, 5.5f).X, H(3.4f, 5.5f).Y, East),
            Move(new Vector2(1, 0), 50),
            Until(a => Undercroft.TileOf(Floe(a).Pos) == new Point(Undercroft.Hall.X * 16 + 12, 36 + 5), 120, "the block slides along to the pillar, beside the pier"),

            // ---------------- thaw it
            Note("== the thaw"),
            ShootUntil(H(10.5f, 1.5f), West, a => Undercroft.Thawed(a.Save, Undercroft.Hall), "an arrow flown through the torch burns, and lights the brazier"),
            Check(a => HT(a, 8, 5) == Tile.Water && HT(a, 6, 10) == Tile.Water && HT(a, 2, 4) == Tile.Floor, "the basin melts to water and the fall opens; the walk stays"),
            Check(a => Floe(a) == null && Raft(a)?.Tile == new Point(Undercroft.Hall.X * 16 + 12, 36 + 5), "the block floats up as a raft where it was"),
            Check(a => W(a).All<Slime>().All(s => s.Dead || W(a).Map.RoomOf(s.Pos) != Undercroft.Hall), "the slime on the ice goes under"),
            Wait(30),
            Drawn(4), Shot("thaw-thawed"),

            // ---------------- the raft: to the ledge and the map
            Note("== the raft"),
            Do(a => hp = a.Save.Hp),
            Teleport(H(12.5f, 4.35f).X, H(12.5f, 4.35f).Y, South),
            Wait(5),
            Press(Btn.Interact),
            Until(a => P(a).State == Player.St.Ride, 30, "Pip climbs aboard from the pier"),
            Until(a => Raft(a).Tile == new Point(Undercroft.Hall.X * 16 + 12, 36 + 10) && !W(a).All<IceRaft>().Any(r => r.Carrying && P(a).State != Player.St.Ride), 200, "it drifts south to the wall"),
            Wait(20),
            Check(a => P(a).State == Player.St.Ride, "with a wall ahead he waits aboard"),
            Drawn(4), Shot("thaw-raft"),
            Move(new Vector2(-1, 0), 12),
            Until(a => P(a).State == Player.St.Normal, 300, "pushed off west, through the fall, he hops off at the ledge"),
            Check(a => W(a).Map.RoomOf(P(a).Pos) == Undercroft.Hall && P(a).Pos.X < Undercroft.Hall.X * 16 + 6 && P(a).Pos.Y > 36 + 8, "Pip is on the map's ledge"),
            OpenChest(H(2.5f, 9.45f), North),
            Check(a => a.Save.Has("map:icetemple"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("thaw-map"),
            // and back
            PathTo(H(5.5f, 10.5f), 300),
            Do(a => P(a).Facing = East),
            Press(Btn.Interact),
            Until(a => P(a).State == Player.St.Ride, 30, "aboard again"),
            Until(a => Raft(a).Tile == new Point(Undercroft.Hall.X * 16 + 14, 36 + 10), 300, "east to the far wall"),
            Wait(10),
            Move(new Vector2(0, -1), 12),
            Until(a => P(a).State == Player.St.Normal, 300, "north up the east side, and off onto the bank"),
            Check(a => P(a).Pos.Y < 36 + 3 && a.Save.Hp == hp, "back on the bank, dry"),

            // ---------------- the frost crystal
            Note("== the frost crystal"),
            Teleport(H(13.5f, 2.5f).X, H(13.5f, 2.5f).Y, North),
            Wait(5), Press(Btn.Sword), Wait(30),
            Check(a => !Undercroft.Thawed(a.Save, Undercroft.Hall) && HT(a, 8, 5) == Tile.Ice && HT(a, 6, 10) == Tile.Icefall, "the crystal freezes the room again"),
            Check(a => Raft(a) == null && Floe(a) != null, "the raft sets fast as a block in the ice"),

            // ---------------- Rimecoil
            Note("== the ice serpent"),
            KeepHeroAlive(true),
            PathTo(H(1.5f, 5.5f), 600),
            PathTo(Lr(13.5f, 5.5f), 600),
            Wait(30),
            Check(a => Serpent(a)?.State == IceSerpent.S.Dormant && LT(a, 8, 5) == Tile.Ice, "something sleeps under the frozen pool"),
            Drawn(4), Shot("thaw-lair"),
            ShootUntil(Lr(11.5f, 1.5f), West, a => Undercroft.Thawed(a.Save, Undercroft.Lair), "the lair's brazier lit with a burning arrow"),
            Until(a => Serpent(a)?.Awake == true, 60, "the thaw wakes the serpent"),
            Until(a => W(a).All<Door>().First(d => d.Id == "i_lairE").Solid, 120, "the lair shuts"),
            Do(a => serpentHp = Serpent(a).Hp),
            Until(a => Serpent(a).State == IceSerpent.S.Swim, 200, "it swims"),
            Check(a => { var s = Serpent(a); return !s.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = s.Pos + new Vector2(0, 1), Source = P(a) }) && s.Hp == serpentHp; }, "under the water no blade reaches it"),
            Drawn(4), Shot("thaw-swim"),
            Do(a => { P(a).Pos = Lr(8.5f, 1.8f); P(a).StopMomentum(); }),
            Until(a => Serpent(a).State == IceSerpent.S.Breathe, 400, "it rears up to breathe"),
            Check(a => { var s = Serpent(a); return !s.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = s.Pos + new Vector2(0, 1), Source = P(a) }) && s.Hp == serpentHp; }, "reared up, it shrugs off the blade"),
            Drawn(4), Shot("thaw-rear"),
            Until(a => Serpent(a).Resting, 120, "it breathes and rests"),
            Check(a => Serpent(a).Path.Count >= 2 && Serpent(a).Path.All(t => W(a).Map[t.X, t.Y] == Tile.Ice), "its breath froze a path across the water"),
            Wait(10),
            Drawn(4), Shot("thaw-rest"),
            StrikeHead(), StrikeHead(), StrikeHead(),
            Check(a => Serpent(a).Hp == serpentHp - IceSerpent.BlowsPerRest, "its head on the ice, it can be struck: twice, then it tears free"),
            Until(a => P(a).State == Player.St.Falling || Serpent(a).State == IceSerpent.S.Swim, 200, "it dives and the path thaws"),
            Check(a => Serpent(a).Path.Count == 0, "no ice left of the path"),
            Until(a => P(a).State == Player.St.Normal, 200, "left on the path, Pip went in and climbs out at the door"),
            SerpentRound(), SerpentRound(), SerpentRound(),
            Until(a => Serpent(a) == null, 400, "Rimecoil is beaten"),
            Check(a => a.Save.Has(Undercroft.SerpentFlag), "the lair is won"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "i_lairE").Solid, 120, "the lair opens"),
            OpenChest(Lr(1.5f, 7.4f), North),
            Check(a => a.Save.Has("compass:icetemple"), "Pip has the COMPASS"),
            KeepHeroAlive(false),

            // ---------------- the frozen moat, on the first floor
            Note("== the frozen moat"),
            Teleport(M(8, 3).X, M(8, 3).Y, South), Wait(60),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => W(a).Map.RoomOf(e.Pos) == Undercroft.Moat)) e.Dead = true; foreach (var pk in W(a).All<Pickup>().Where(k => k.Life >= 0)) pk.Dead = true; }),
            Check(a => W(a).CurrentRoom == Undercroft.Moat && MT(a, 9, 6) == Tile.Ice && MT(a, 10, 9) == Tile.Icefall && MT(a, 12, 8) == Tile.Floor, "frozen: the channel is ice and a frozen fall rings the island"),
            Check(a =>
            {
                TrapSearch.Find(W(a), Maps.DefaultSpawn("icetemple"), jump: true);
                var island = new Point(Undercroft.Moat.X * 16 + 12, Undercroft.Moat.Y * 12 + 8);
                return TrapSearch.LastReach.Contains(new Point(Undercroft.Moat.X * 16 + 9, Undercroft.Moat.Y * 12 + 7)) && !TrapSearch.LastReach.Contains(island);
            }, "the channel can be walked, the island can't be reached, even with the feather"),
            Drawn(4), Shot("thaw-moat-frozen"),
            // slide the block down the channel
            Teleport(M(9.5f, 4.4f).X, M(9.5f, 4.4f).Y, South),
            Move(new Vector2(0, 1), 50),
            Until(a => Undercroft.TileOf(Floe(a).Pos) == MP(9, 9), 120, "the block slides down the channel to its foot"),
            // thaw it: an arrow down through the torch to the brazier by the door
            ShootUntil(M(1.5f, 1.6f), South, a => Undercroft.Thawed(a.Save, Undercroft.Moat), "an arrow flown down through the torch lights the moat's brazier"),
            Check(a => MT(a, 9, 6) == Tile.Water && MT(a, 10, 9) == Tile.Water && MT(a, 12, 8) == Tile.Floor, "the channel and the ring melt; the island stays"),
            Check(a => Floe(a) == null && Raft(a)?.Tile == MP(9, 9), "the block floats up as a raft at the channel's foot"),
            Wait(30),
            Drawn(4), Shot("thaw-moat-thawed"),
            // the raft to the island
            Do(a => hp = a.Save.Hp),
            Teleport(M(8.4f, 9.5f).X, M(8.4f, 9.5f).Y, East),
            Wait(5),
            Press(Btn.Interact),
            Until(a => P(a).State == Player.St.Ride, 30, "Pip climbs aboard from the bank"),
            Until(a => P(a).State == Player.St.Normal, 200, "it drifts east through the ring and he hops off"),
            Check(a => P(a).Pos.X > M(11, 0).X && P(a).Pos.X < M(14, 0).X && P(a).Pos.Y > M(0, 7).Y && a.Save.Hp == hp, "Pip is on the island, dry"),
            Do(a => gems = a.Save.Gems),
            OpenChest(M(12.5f, 8.45f), North),
            Check(a => a.Save.Has("chest:" + Undercroft.MoatChest) && a.Save.Gems > gems, "a gem hoard on the island"),
            Drawn(4), Shot("thaw-moat-island"),
            // freeze it from the island: the raft sets fast in the ring, and pushed out it leaves the way open
            Teleport(M(13.5f, 8.45f).X, M(13.5f, 8.45f).Y, North),
            Wait(5), Press(Btn.Sword), Wait(30),
            Check(a => !Undercroft.Thawed(a.Save, Undercroft.Moat) && MT(a, 9, 6) == Tile.Ice && MT(a, 10, 8) == Tile.Icefall, "the island's crystal freezes the moat again"),
            Check(a => Raft(a) == null && Floe(a) != null && Undercroft.TileOf(Floe(a).Pos) == MP(10, 9) && MT(a, 10, 9) == Tile.Ice, "the raft sets fast as a block in the ring, frozen into ice where the fall was"),
            Teleport(M(11.45f, 9.5f).X, M(11.45f, 9.5f).Y, West),
            Move(new Vector2(-1, 0), 50),
            Until(a => Undercroft.TileOf(Floe(a).Pos).X <= MP(8, 9).X, 120, "pushed, it slides out along the ice"),
            PathTo(M(8.5f, 7.5f), 600),
            Check(a => P(a).Pos.X < M(9, 0).X && P(a).State == Player.St.Normal, "and Pip walks back off the island"),
            Drawn(4), Shot("thaw-moat-back"),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => Undercroft.SetThawed(W(a), Undercroft.Hall, true)),
            Do(a => a.Play.WarpTo("icetemple", G(Frostpeak.Below + 1, 2, 8, 9), South)),
            Wait(60),
            Check(a => Serpent(a) == null && LT(a, 8, 5) == Tile.Water, "no serpent comes back, and its pool stays thawed"),
            Check(a => HT(a, 8, 5) == Tile.Water && W(a).All<IceRaft>().Any(r => !r.Dead && W(a).Map.RoomOf(r.Pos) == Undercroft.Hall), "the hall stays thawed with its raft, now the map is found"),
            PathTo(H(8, 1.6f), 600),
            Wait(30),
            Check(a => Undercroft.Thawed(a.Save, Undercroft.Hall), "coming back into the hall doesn't reset it any more"),
            Do(a => Undercroft.SetThawed(W(a), Undercroft.Moat, true)),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("icetemple"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[thaw] thawed: {t}");
                return traps.Count == 0 && !TrapSearch.LastReach.Contains(MP(12, 8));
            }, "thawed, no traps, and the moat's island out of reach"),
            Do(a => { Undercroft.SetThawed(W(a), Undercroft.Hall, false); Undercroft.SetThawed(W(a), Undercroft.Lair, false); Undercroft.SetThawed(W(a), Undercroft.Moat, false); }),
            Check(a =>
            {
                var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn("icetemple"), jump: true);
                foreach (var t in traps) Console.WriteLine($"[thaw] frozen: {t}");
                return traps.Count == 0;
            }, "frozen, no traps"),
        };
    }
}
