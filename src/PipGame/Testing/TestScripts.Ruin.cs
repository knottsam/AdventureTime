using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The wing script: the Sunken Ruin's sunlit east wing (Phase 3). The wing opens off the great hall in chapter one
/// and its rooms are dark; the shades there can't be cut down in the dark. An arrow opens a shutter: the light pours
/// in, the shades melt and a walkway of sun-glass shows across the pit. Twin windows must be open together (the
/// dungeon map); in the mirror room two mirrors turned with the sword carry the light to the sun crystal, which opens
/// the lair; the stone hound turns every blow until it's lured through a pool of sunlight and sets solid (the compass).
/// The map shows every room on the little map, the compass every chest. All of it stays solved on a reload.
/// </summary>
public static partial class TestScripts
{
    private static float Dark(PipApp a, int cx, int cy) => W(a).RoomDark?.Invoke(new Point(cx, cy)) ?? 0;
    private static SunShutter Shutter(PipApp a, string id) => W(a).All<SunShutter>().First(s => s.Id == id);
    private static SunMirror Mirror(PipApp a, string id) => W(a).All<SunMirror>().First(s => s.Id == id);
    private static StoneHound Hound(PipApp a) => W(a).All<StoneHound>().FirstOrDefault(h => !h.Dead);
    private static int ShadesIn(PipApp a, int cx, int cy) => W(a).All<Shade>().Count(s => !s.Dead && W(a).Map.RoomOf(s.Pos) == new Point(cx, cy));
    private static Tile RT(PipApp a, int cx, int cy, int lx, int ly) => W(a).Map[cx * 16 + lx, cy * 12 + ly];

    /// <summary>Stands under a shutter and shoots until it's open (a shade can knock Pip about as he aims).</summary>
    private static Step ShootShutter(int cx, int cy, float lx, float ly = 7f) => new ShutterShot { At = G(cx, cy, lx, ly) };

    private sealed class ShutterShot : Step
    {
        public Vector2 At;
        private int _tries, _wait;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var p = P(a);
            if (f == 0) { _tries = 0; _wait = 0; }
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            var s = W(a).All<SunShutter>().Where(s => s.Pos.X == At.X).OrderBy(s => MathF.Abs(s.Pos.Y - At.Y)).First();
            if (s.Open) { t.Log("ok: shutter " + s.Id + " shot open"); return true; }
            if (_wait-- > 0) return false;
            if (p.State != Player.St.Normal) return false;
            if (_tries >= 8) { t.Fail("Never shot the shutter open at " + At); return true; }
            _tries++;
            p.Pos = At;
            p.StopMomentum();
            p.Facing = North;
            a.Input.ScriptButtons[(int)Btn.Item] = true;
            _wait = 40;
            return false;
        }
    }

    /// <summary>Swings the sword at a mirror from just south of it, the given number of times.</summary>
    private static Step TurnMirror(string id, int times)
    {
        var steps = new List<Step>
        {
            Do(a => { var m = Mirror(a, id); P(a).Pos = m.Pos + new Vector2(0, 1.05f); P(a).Facing = North; P(a).StopMomentum(); }),
            Wait(5),
        };
        for (int i = 0; i < times; i++) steps.AddRange(new[] { Press(Btn.Sword), Wait(30) });
        return new Lambda2(steps.ToArray());
    }

    /// <summary>One round of the hound fight: let the sun in by the middle window, lure it through the pool, strike while it's stone.</summary>
    private static Step HoundRound() => new Lambda2(new Step[]
    {
        Until(a => Hound(a) == null || Hound(a).State is StoneHound.S.Prowl or StoneHound.S.Skid, 400, "the hound back on its feet"),
        Do(a =>
        {
            var h = Hound(a);
            if (h == null) return;
            var s = Shutter(a, "d_sun30b");
            if (!s.Open) s.OpenUp();
            // Pip waits by the north wall, beyond the pool: the hound springs straight at him, through the light
            P(a).Pos = G(3, 0, 8, 1.4f);
            P(a).Facing = South;
            P(a).StopMomentum();
            h.Pos = G(3, 0, 8, 7.5f);
        }),
        Until(a => Hound(a) == null || Hound(a).IsStone, 420, "the hound set in stone by the sunlight"),
        Do(a =>
        {
            var h = Hound(a);
            if (h == null) return;
            P(a).Pos = h.Pos + new Vector2(0, -1.0f);
            P(a).Facing = South;
            P(a).StopMomentum();
        }),
        Press(Btn.Sword), Wait(24), Press(Btn.Sword), Wait(24), Press(Btn.Sword), Wait(24),
    });

    private static List<Step> SunWingTour()
    {
        int hp = 0;
        return new List<Step>
        {
            Wait(30),
            Do(a =>
            {
                a.Save = new SaveData { HasSword = true, HasShield = true, HasBow = true, Arrows = 30, MaxHp = 8, Hp = 8 };
                a.Save.Set("brambles_cut");
                a.Scene = a.Play;
                a.Play.Begin("dungeon", Maps.DefaultSpawn("dungeon"), North, false);
            }),
            Wait(40),
            Check(a => W(a).Map.W == 64 && W(a).Map.H == 48, "the Sunken Ruin has grown east to 64 wide"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "overworld" && w.Area == new Rectangle(23, 47, 2, 1)), "the way out is where it was"),
            Check(a => W(a).Map.MapChest && !a.Save.Has("map:dungeon"), "the ruin hides a map, not yet found"),
            Check(a => W(a).Map.BossCell == new Point(1, 0), "the guardian's lair is still (1,0) on the little map"),

            // ---------------- on foot: into the dim hall, no further
            Note("== the way in"),
            Check(a =>
            {
                var reach = WalkReach(W(a), Maps.DefaultSpawn("dungeon"));
                bool hall = reach.Contains(new Point(3 * 16 + 4, 3 * 12 + 7)), strip = reach.Contains(new Point(3 * 16 + 8, 3 * 12 + 1)), twin = reach.Contains(new Point(3 * 16 + 8, 2 * 12 + 8));
                Console.WriteLine($"[wing] on foot: the dim hall {hall}, past its pit {strip}, the twin windows {twin}");
                return hall && !strip && !twin;
            }, "the dim hall opens off the great hall; past its pit is out of reach until the light comes"),
            PathTo(G(2, 3, 13, 6), 900),
            PathTo(G(3, 3, 3, 6), 600),
            Wait(40),
            Check(a => W(a).CurrentRoom == new Point(3, 3) && Dark(a, 3, 3) > 0.95f && Dark(a, 2, 3) == 0, "the wing is dark, the hall as it was"),
            Check(a => W(a).LightOf(new Point(3, 3)).Z > W(a).LightOf(new Point(3, 3)).X, "a dark room is drawn dim and blue"),
            Check(a =>
            {
                var sh = W(a).All<Shade>().First(s => !s.Dead && W(a).Map.RoomOf(s.Pos) == new Point(3, 3));
                sh.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = sh.Pos + new Vector2(1, 0), Source = P(a) });
                return !sh.Dead && sh.Hp == 1 && sh.Scatters == 1;
            }, "in the dark the blade passes through a shade"),
            Drawn(4), Shot("wing-dark"),

            // ---------------- the dim hall's shutter
            Note("== the dim hall"),
            KeepHeroAlive(true),
            ShootShutter(3, 3, 11.5f),
            Until(a => Shutter(a, "d_sun33").Open, 60, "the arrow knocks the shutter open"),
            Until(a => Dark(a, 3, 3) < 0.1f, 120, "the sun pours in"),
            Check(a => a.Save.Has(RuinWing.SolvedFlag(new Point(3, 3))) && RT(a, 3, 3, 7, 3) == Tile.Sunway && RT(a, 3, 3, 8, 2) == Tile.Sunway, "the walkway of sun-glass shows across the pit"),
            Until(a => ShadesIn(a, 3, 3) == 0, 180, "the shades melt in the light"),
            Drawn(4), Shot("wing-lit"),
            PathTo(G(3, 3, 8, 1.5f), 600),
            PathTo(G(3, 2, 8, 9), 600),
            Wait(40),
            Check(a => W(a).CurrentRoom == new Point(3, 2) && P(a).State == Player.St.Normal, "Pip walks over the sun-glass and on north"),

            // ---------------- the twin windows: one alone isn't enough
            Note("== the twin windows"),
            Check(a => Dark(a, 3, 2) > 0.95f && ShadesIn(a, 3, 2) == 3, "the next room is dark again, its shades waiting"),
            ShootShutter(3, 2, 3.5f),
            Until(a => Shutter(a, "d_sun32a").Open, 60, "the west shutter opens"),
            Until(a => ShadesIn(a, 3, 2) == 0, 120, "the light melts the shades"),
            Until(a => !Shutter(a, "d_sun32a").Open, 400, "it swings shut again"),
            Check(a => !a.Save.Has(RuinWing.SolvedFlag(new Point(3, 2))) && RT(a, 3, 2, 7, 3) == Tile.Pit, "one window alone doesn't do it"),
            Until(a => Dark(a, 3, 2) > 0.8f, 120, "the room goes dark again"),
            ShootShutter(3, 2, 3.5f),
            ShootShutter(3, 2, 12.5f),
            Until(a => a.Save.Has(RuinWing.SolvedFlag(new Point(3, 2))), 60, "both windows open together"),
            Check(a => RT(a, 3, 2, 7, 3) == Tile.Sunway && !W(a).All<Chest>().First(c => c.Id == "d_map").Hidden, "the walkway shows and the map's chest appears"),
            Wait(400),
            Check(a => Shutter(a, "d_sun32a").Open && Shutter(a, "d_sun32b").Open && Dark(a, 3, 2) < 0.05f, "solved, the windows stay open"),
            OpenChest(G(3, 2, 11.5f, 10.4f), North),
            Check(a => a.Save.Has("map:dungeon"), "Pip has the DUNGEON MAP"),
            Drawn(4), Shot("wing-map"),

            // ---------------- the mirror room
            Note("== the mirror room"),
            PathTo(G(3, 2, 8, 1.5f), 600),
            PathTo(G(3, 1, 8, 9), 600),
            Wait(40),
            Check(a => W(a).CurrentRoom == new Point(3, 1) && W(a).All<Door>().First(d => d.Id == "d_sunDoor").Solid, "the lair's door is shut"),
            Check(a => W(a).All<Door>().First(d => d.Id == "d_wingW").Solid && !a.Save.Has(RuinWing.ShortcutFlag), "the west door into the big-key room is barred"),
            ShootShutter(3, 1, 2.5f),
            Until(a => Mirror(a, "d_mirrorA").Lit, 90, "the shutter's light falls on the first mirror"),
            Check(a => !Mirror(a, "d_mirrorB").Lit && !a.Save.Has("sun:" + RuinWing.CrystalId), "turned the wrong way, it lights nothing"),
            Until(a => !Shutter(a, "d_sun31").Open, 500, "the shutter shuts"),
            TurnMirror("d_mirrorA", 2),
            Check(a => Mirror(a, "d_mirrorA").Dir == 1 && Mirror(a, "d_mirrorA").Turns == 2, "two blows turn the first mirror east"),
            TurnMirror("d_mirrorB", 3),
            Check(a => Mirror(a, "d_mirrorB").Dir == 0, "three turn the second mirror south"),
            ShootShutter(3, 1, 2.5f),
            Until(a => a.Save.Has("sun:" + RuinWing.CrystalId), 120, "the beam runs mirror to mirror to the sun crystal"),
            Check(a => Mirror(a, "d_mirrorB").Lit && a.Save.Has(RuinWing.SolvedFlag(new Point(3, 1))), "the mirror room is solved"),
            Check(a => Vector2.Distance(Shutter(a, "d_sun31").PoolPos, Mirror(a, "d_mirrorA").Pos) < 0.2f, "the slanting sunlight lands right on the first mirror, not beside it"),
            Check(a => MathF.Abs(MathHelper.WrapAngle(Mirror(a, "d_mirrorA").DiscFacing - Entity.AngleOf(new Vector2(1, -1)))) < 0.05f && MathF.Abs(MathHelper.WrapAngle(Mirror(a, "d_mirrorB").DiscFacing - Entity.AngleOf(new Vector2(-1, 1)))) < 0.05f,
                "each mirror faces halfway between the light coming in and the beam going out (north-east, then south-west)"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "d_sunDoor").Solid, 120, "the lair's door opens"),
            Teleport(G(3, 1, 8, 5).X, G(3, 1, 8, 5).Y, North),
            Drawn(4), Shot("wing-mirrors"),

            // ---------------- the stone hound
            Note("== the stone hound"),
            PathTo(G(3, 1, 8, 1.2f), 600),
            PathTo(G(3, 0, 8, 9), 600),
            Until(a => Hound(a)?.Awake == true, 200, "the hound wakes as Pip comes in"),
            Until(a => W(a).All<Door>().First(d => d.Id == "d_houndS").Solid, 120, "the lair shuts behind him"),
            Do(a => hp = Hound(a).Hp),
            Until(a => Hound(a).State == StoneHound.S.Prowl, 200, "the hound on the prowl"),
            Check(a => { var h = Hound(a); h.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = h.Pos + new Vector2(0, 1), Source = P(a) }); return h.Hp == hp; }, "its stone hide turns the blade"),
            Drawn(4), Shot("wing-hound"),
            HoundRound(),
            Check(a => Hound(a) == null || Hound(a).Hp < hp, "set in stone, it can be struck"),
            Drawn(2), Shot("wing-stone"),
            HoundRound(), HoundRound(), HoundRound(), HoundRound(),
            Until(a => Hound(a) == null, 400, "the stone hound crumbles"),
            Check(a => a.Save.Has(RuinWing.HoundFlag) && a.Save.Has(RuinWing.SolvedFlag(new Point(3, 0))), "the lair is won and lit for good"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "d_houndS").Solid, 120, "the lair opens again"),
            OpenChest(G(3, 0, 8.5f, 8.4f), North),
            Check(a => a.Save.Has("compass:dungeon"), "Pip has the COMPASS"),
            Teleport(G(3, 0, 8, 6).X, G(3, 0, 8, 6).Y, North),
            Drawn(4), Shot("wing-compass"),

            // ---------------- the way back
            Note("== the shortcut"),
            PathTo(G(3, 0, 8, 10.6f), 600),
            PathTo(G(3, 1, 3, 6), 600),
            Until(a => a.Save.Has(RuinWing.ShortcutFlag), 60, "back in the mirror room, the bar on the west door lifts"),
            Until(a => !W(a).All<Door>().First(d => d.Id == "d_wingW").Solid, 60, "the west door opens"),
            Drawn(4), Shot("wing-shortcut"),
            PathTo(G(2, 1, 13, 6), 600),
            Wait(40),
            Check(a => W(a).CurrentRoom == new Point(2, 1) && P(a).State == Player.St.Normal, "Pip walks through into the big-key room"),
            KeepHeroAlive(false),

            // ---------------- it all keeps
            Note("== a reload"),
            Do(a => a.Play.WarpTo("dungeon", G(3, 3, 3, 6), North)),
            Wait(60),
            Check(a => Dark(a, 3, 3) < 0.01f && Dark(a, 3, 2) < 0.01f && Dark(a, 3, 1) < 0.01f && Dark(a, 3, 0) < 0.01f, "every room of the wing is lit"),
            Check(a => RT(a, 3, 3, 7, 3) == Tile.Sunway && RT(a, 3, 2, 8, 4) == Tile.Sunway, "the walkways are still there"),
            Check(a => W(a).All<Shade>().All(s => s.Dead) && Hound(a) == null, "no shade or hound comes back"),
            Check(a => Shutter(a, "d_sun33").Open && Shutter(a, "d_sun30b").Open && W(a).All<SunCrystal>().All(c => c.Lit), "the shutters stand open and the crystal shines"),
            Check(a => !W(a).All<Door>().First(d => d.Id == "d_wingW").Solid, "the way back stays open"),
        };
    }
}
