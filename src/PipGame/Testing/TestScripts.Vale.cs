using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The vale script: Mossbrook Vale and the Rootwood Burrow from a chapter-two start. The south road,
/// Reedholm, the burrow (den, Jump Feather, root gallery, sunken gallery, Gulper), the marsh and
/// Hazel's moonpetal, and the jump secrets on the older maps.
/// </summary>
public static partial class TestScripts
{
    /// <summary>A hop with the Jump Feather, on its own button: a running jump that way, or a standing one with no direction.</summary>
    private static Step Hop(Vector2 dir, string shot = null)
    {
        var steps = new List<Step>
        {
            Until(a => P(a).State == Player.St.Normal, 120, "standing ready to jump"), // say, a swing still finishing
            Do(a => a.Input.ScriptMove = dir),
            Press(Btn.Jump),
        };
        if (shot != null) steps.Add(Lambda2Of(Wait(6), Shot(shot)));
        steps.Add(Until(a => P(a).State != Player.St.Jump, 60, "landed"));
        steps.Add(Do(a => a.Input.ScriptMove = Vector2.Zero));
        steps.Add(Until(a => P(a).State == Player.St.Normal || a.Play.HasDialogue, 240, "standing again"));
        steps.Add(Wait(6));
        return new Lambda2(steps.ToArray());
    }

    private static Step Lambda2Of(params Step[] steps) => new Lambda2(steps);

    /// <summary>Walks one way until a condition holds, standing still and reading on through any text.</summary>
    private static Step WalkInto(Vector2 dir, Func<PipApp, bool> cond, int timeout, string what) => new WalkIntoStep { Dir = dir, Cond = cond, Timeout = timeout, What = what };

    private sealed class WalkIntoStep : Step
    {
        public Vector2 Dir;
        public Func<PipApp, bool> Cond;
        public int Timeout;
        public string What;
        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            a.Input.ScriptButtons[(int)Btn.Confirm] = false;
            if (Cond(a) && !a.Play.HasDialogue) { a.Input.ScriptMove = Vector2.Zero; t.Log("ok: " + What); return true; }
            if (f > Timeout) { a.Input.ScriptMove = Vector2.Zero; t.Fail("Timed out: " + What); return true; }
            if (a.Play.HasDialogue) { a.Input.ScriptMove = Vector2.Zero; a.Input.ScriptButtons[(int)Btn.Confirm] = f % 20 < 2; return false; }
            a.Input.ScriptMove = Dir;
            return false;
        }
    }

    /// <summary>Knocks out every foe within a distance of Pip, so a run of jumps isn't interrupted.</summary>
    private static Step ClearFoes(float within) => Do(a =>
    {
        foreach (var e in W(a).All<Enemy>().ToList())
            if (e is not IBoss && Vector2.Distance(e.Pos, P(a).Pos) < within)
                e.TakeHit(new Hit { Damage = 99, Kind = HitKind.Explosion, From = e.Pos });
    });

    /// <summary>
    /// Fights Gulper: sidesteps each leap, jumps every ripple as it reaches Pip, and hits the toad
    /// with the sword while it's winded. Keeps Pip healthy but counts every hit taken.
    /// </summary>
    private sealed class GulperFight : Step
    {
        public int Timeout = 60 * 120;
        public static int Jumps, Hits, RippleHits, RipplesPassed;
        private int _lastHp, _side = 1;
        private bool _shotWinded, _shotRipple;
        private readonly HashSet<Shockwave> _seen = new();

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            if (f == 0) { Jumps = Hits = RippleHits = RipplesPassed = 0; _lastHp = a.Save.MaxHp; _seen.Clear(); }
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Jump] = false;
            if (a.Save.Hp < _lastHp)
            {
                Hits++;
                var tw = w.All<Toad>().FirstOrDefault();
                var ring = w.All<Shockwave>().Select(s => Vector2.Distance(s.Pos, p.Pos) - s.Ring).DefaultIfEmpty(99).Min();
                if (MathF.Abs(ring) < 0.6f) RippleHits++;
                t.Log($"hit: toad {tw?.State} at {tw?.Pos} (dist {(tw == null ? 0 : Vector2.Distance(tw.Pos, p.Pos)):0.00}), nearest ripple gap {ring:0.00}, pip {p.Pos} {p.State} y {p.Y:0.00}, foes {w.All<Enemy>().Count(e => e is not Toad)}");
            }
            a.Save.Hp = a.Save.MaxHp;
            _lastHp = a.Save.MaxHp;

            var toad = w.All<Toad>().FirstOrDefault();
            if (toad == null || toad.Dying || toad.Dead)
            {
                a.Input.ScriptMove = Vector2.Zero;
                t.Log($"Gulper beaten in {f} frames: {Jumps} jumps, {RipplesPassed} ripples rolled past, {Hits} hits taken");
                return true;
            }
            if (f >= Timeout)
            {
                a.Input.ScriptMove = Vector2.Zero;
                t.Fail($"Gulper not beaten: hp {toad.Hp}, state {toad.State}, pip {p.Pos}");
                t.RequestShot("gulper_fail");
                return true;
            }

            // ripples that have rolled past Pip, for the log
            foreach (var sw in w.All<Shockwave>())
                if (sw.Ring > Vector2.Distance(sw.Pos, p.Pos) + 0.5f && _seen.Add(sw)) RipplesPassed++;

            if (p.State == Player.St.Jump)
            {
                if (!_shotRipple && Jumps > 0 && p.Y > 0.5f) { _shotRipple = true; t.RequestShot("v_gulper_ripple_jump"); }
                return false;
            }
            if (p.State != Player.St.Normal) { a.Input.ScriptMove = Vector2.Zero; return false; }

            // a ripple about to reach Pip: jump straight up
            foreach (var sw in w.All<Shockwave>())
            {
                float gap = Vector2.Distance(sw.Pos, p.Pos) - sw.Ring;
                if (gap > 0 && gap < sw.Speed * 0.2f + 0.1f)
                {
                    a.Input.ScriptMove = Vector2.Zero;
                    a.Input.ScriptButtons[(int)Btn.Jump] = true;
                    Jumps++;
                    return false;
                }
            }

            var room = w.Map.RoomCentre(w.CurrentRoom);
            var to = toad.Pos - p.Pos;
            float dist = to.Length();
            Vector2 mv = Vector2.Zero;
            switch (toad.State)
            {
                case Toad.S.Crouch:
                case Toad.S.Leap:
                {
                    // sidestep the landing, turning back before the walls
                    var dir = dist > 0.01f ? to / dist : Vector2.UnitX;
                    var perp = new Vector2(-dir.Y, dir.X) * _side;
                    var ahead = p.Pos + perp * 2.2f - room;
                    if (MathF.Abs(ahead.X) > Map.RoomW / 2f - 2f || MathF.Abs(ahead.Y) > Map.RoomH / 2f - 2.2f) { _side = -_side; perp = -perp; }
                    mv = Vector2.Normalize(perp - dir * 0.25f);
                    break;
                }
                case Toad.S.Winded:
                    if (!_shotWinded) { _shotWinded = true; t.RequestShot("v_gulper_winded"); }
                    if (dist > 1.75f) mv = to / dist;
                    else
                    {
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Sword] = f % 18 < 2;
                    }
                    break;
                default:
                {
                    // waiting: deal with any slime that comes close, else keep a little room
                    var slime = w.All<Enemy>().Where(e => e is not Toad && w.InCurrentRoom(e.Pos)).OrderBy(e => Vector2.Distance(e.Pos, p.Pos)).FirstOrDefault();
                    if (slime != null && Vector2.Distance(slime.Pos, p.Pos) < 1.4f)
                    {
                        p.Facing = Entity.AngleOf(slime.Pos - p.Pos);
                        a.Input.ScriptButtons[(int)Btn.Sword] = f % 18 < 2;
                    }
                    else if (dist < 2.6f && dist > 0.01f) mv = -to / dist;
                    break;
                }
            }
            a.Input.ScriptMove = mv;
            return false;
        }
    }

    private static List<Step> Vale()
    {
        int hp = 0, maxHp = 0;
        return new List<Step>
        {
            Wait(45),
            Note("== The south road"),
            Chapter2Start("overworld", new Vector2(26.9f, 37.5f), South),
            Wait(60),
            Do(a => { a.Save.Flags.Remove("chapter1_done"); a.Play.WarpTo("overworld", new Vector2(26.9f, 42.5f), South); }), Wait(60),
            Check(a => W(a).Map[Maps.SouthFord.X, Maps.SouthFord.Y] == Tile.Water && W(a).Map[Maps.SouthFord.Right - 1, Maps.SouthFord.Bottom - 1] == Tile.Water, "the ford is flooded before chapter one is over"),
            Shot("v_ford_flooded"),
            Do(a => { a.Save.Set("chapter1_done"); a.Play.WarpTo("overworld", new Vector2(26.9f, 42.5f), South); }), Wait(60),
            Check(a => W(a).Map[Maps.SouthFord.X, Maps.SouthFord.Y] == Tile.Path && W(a).Map[Maps.SouthFord.Right - 1, Maps.SouthFord.Bottom - 1] == Tile.Path, "the ford is dry after chapter one"),
            Shot("v_south_road"),
            WalkTo(new Vector2(26.9f, Maps.MeadowH), 900),
            Until(a => W(a).Map.Name == "mossbrook", 120, "walked south into Mossbrook Vale"),
            Wait(60),
            Check(a => W(a).Map.Music == "mossbrook", "the vale has its own music"),
            Shot("v_mossbrook_entry"),
            Teleport(27f, 13f, South), Wait(30), Shot("v_brook_boardwalk"),

            Note("== Reedholm"),
            Teleport(14f, 21f, South), Wait(30), Shot("v_reedholm"),
            Talk(new Vector2(21.5f, 19.4f), North), Wait(20), Shot("v_ottilie"), SkipDialogue(),
            Talk(new Vector2(6.5f, 27.4f), North), Wait(20), Shot("v_hazel_asks"), SkipDialogue(),
            Check(a => a.Save.Has("q:petal:start"), "Hazel's quest started"),
            Check(a => Quests.Log(a.Save).Any(e => e.Title == "Hazel's Moonpetal" && !e.Done), "the moonpetal is in the quest log"),
            Teleport(29.6f, 24.5f, East), Wait(30), Shot("v_marsh"),

            Note("== The Rootwood Burrow"),
            Teleport(36.5f, 33.2f, North), Wait(30), Shot("v_cave_mouth"),
            WalkTo(new Vector2(36.5f, 30.5f), 200),
            Until(a => W(a).Map.Name == "burrow", 120, "into the burrow"),
            Wait(60),
            Check(a => a.Save.Has("visited_burrow") && W(a).Map.Music == "burrow", "in the burrow, with its music"),
            Shot("v_burrow_entrance"),
            Fight(),

            Note("== The goblins' den"),
            PathTo(G(2, 1, 3, 6)), Wait(30),
            Check(a => W(a).All<Door>().Any(d => d.Id == "b_denW" && !d.Open), "the den shuts behind Pip"),
            Shot("v_den"),
            Fight(),
            Until(a => a.Save.Has("reveal:b_feather"), 200, "the feather's chest appears"),
            Wait(40),
            OpenChest(new Vector2(39.0f, 18.7f), North),
            Check(a => a.Save.HasFeather && !a.Save.OwnedItems.Contains("feather") && a.Save.ActiveItem != "feather", "got the Jump Feather, worn on its own button, not in the item cycle"),
            Shot("v_feather_got"),
            Hop(Vector2.Zero, "v_standing_jump"),
            Check(a => P(a).State == Player.St.Normal && P(a).Y == 0, "a standing jump lands where it started"),
            PathTo(new Vector2(43.55f, 14.5f), 600, 0.05f),
            Hop(new Vector2(1, 0), "v_jump_ditch"),
            Check(a => P(a).Pos.X > 45f && W(a).TileAt(P(a).Pos) == Tile.Floor, "jumped the den's ditch"),
            OpenChest(new Vector2(46.5f, 15.5f), North),
            Check(a => a.Save.Has("chest:b_denGems"), "the gems past the ditch"),
            PathTo(new Vector2(45.45f, 15.5f), 300, 0.05f),
            Hop(new Vector2(-1, 0)),
            Check(a => P(a).Pos.X < 44f, "jumped back"),

            Note("== The root gallery"),
            Room(2, 0, 7.5f, 11.5f), Wait(60),
            ClearFoes(30),
            Wait(30),
            PathTo(new Vector2(39.5f, 8.35f), 600, 0.05f),
            Hop(new Vector2(0, -1)),
            PathTo(new Vector2(39.5f, 5.35f), 600, 0.05f),
            Hop(new Vector2(0, -1)),
            OpenChest(new Vector2(40.5f, 3.5f), North),
            Check(a => a.Save.Has("chest:b_hoard"), "the gem hoard over two ditches"),
            PathTo(new Vector2(39.5f, 3.65f), 300, 0.05f),
            Hop(new Vector2(0, 1)),
            PathTo(new Vector2(39.5f, 6.65f), 300, 0.05f),
            Hop(new Vector2(0, 1)),
            Check(a => P(a).Pos.Y > 8f, "back over both ditches"),

            Note("== The sunken gallery"),
            Room(1, 1, 8, 6), Wait(60),
            Room(0, 1, 15.4f, 5.5f), Wait(60),
            ClearFoes(30),
            Shot("v_gallery"),
            PathTo(new Vector2(13.35f, 17.5f), 300, 0.05f), Hop(new Vector2(-1, 0)),
            PathTo(new Vector2(11.35f, 17.5f), 300, 0.05f), Hop(new Vector2(-1, 0)),
            PathTo(new Vector2(9.35f, 17.5f), 300, 0.05f), Hop(new Vector2(-1, 0), "v_gallery_jump"),
            PathTo(new Vector2(7.35f, 14.5f), 300, 0.05f), Hop(new Vector2(-1, 0)),
            Check(a => P(a).Pos.X < 6f && P(a).State == Player.St.Normal, "root to root to the far ledge"),
            OpenChest(new Vector2(2.5f, 15.5f), North),
            Check(a => a.Save.Keys("burrow") == 1, "the burrow's small key"),
            PathTo(new Vector2(5.65f, 14.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(new Vector2(7.65f, 17.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(new Vector2(9.65f, 17.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(new Vector2(11.65f, 17.5f), 300, 0.05f), Hop(new Vector2(1, 0)),
            Check(a => P(a).Pos.X > 13f, "back on the ledge by the door"),

            Note("== Gulper"),
            Room(1, 1, 8, 2.2f), Wait(60),
            Move(new Vector2(0, -1), 40), Face(North), Press(Btn.Interact),
            Until(a => a.Save.Has("door:b_lock"), 120, "the locked door opens"),
            Wait(30),
            Check(a => a.Save.Keys("burrow") == 0, "the key is used up"),
            WalkTo(new Vector2(24f, 10.4f), 300),
            Wait(60),
            Shot("v_gulper_hollow"),
            Move(new Vector2(0, -1), 30),
            Until(a => a.Play.HasDialogue, 60, "Gulper speaks"),
            Wait(20), Shot("v_gulper_speaks"),
            AdvanceUntil(a => !a.Play.HasDialogue && W(a).All<Toad>().Any(t => t.Awake), 600, "Gulper wakes"),
            Wait(30), Shot("v_gulper_banner"),
                        Check(a => W(a).All<Door>().Any(d => d.Id == "b_bossS" && !d.Open), "the hollow shuts"),
            new GulperFight(),
            Check(a => GulperFight.Jumps >= 4, "jumped Gulper's ripples"),
            Check(a => GulperFight.RippleHits == 0, "every ripple jumped: none hit Pip"),
            Until(a => a.Save.Has("gulper_defeated"), 400, "Gulper beaten"),
            Wait(30), Shot("v_gulper_beaten"),
            Do(a => maxHp = a.Save.MaxHp),
            Collect(ItemKind.HeartContainer, a => a.Save.Has("got:b_heart"), "the heart container"),
            Check(a => a.Save.MaxHp == maxHp + 2, "a new heart"),

            Note("== Ripples: on the ground they hurt, in the air they don't"),
            Teleport(24f, 7f, North), Wait(120),
            Do(a => { a.Save.Hp = a.Save.MaxHp; hp = a.Save.Hp; W(a).Add(new Shockwave(P(a).Pos + new Vector2(2.5f, 0), 5.4f)); }),
            Wait(50),
            Check(a => a.Save.Hp == hp - 1, "a ripple hurts Pip standing on the ground"),
            Wait(120),
            Do(a => { a.Save.Hp = a.Save.MaxHp; hp = a.Save.Hp; W(a).Add(new Shockwave(P(a).Pos + new Vector2(2.5f, 0), 5.4f)); }),
            Until(a => W(a).All<Shockwave>().Any(s => Vector2.Distance(s.Pos, P(a).Pos) - s.Ring < 1.1f), 60, "the ripple comes"),
            Hop(Vector2.Zero),
            Wait(30),
            Check(a => a.Save.Hp == hp, "jumping the ripple does no harm"),

            Note("== The marsh and Hazel's moonpetal"),
            Do(a => a.Play.WarpTo("mossbrook", new Vector2(30.65f, 21.5f), East)), Wait(80),
            ClearFoes(14),
            Do(a => { a.Save.Hp = a.Save.MaxHp; hp = a.Save.Hp; }),
            Hop(new Vector2(1, 0), "v_splash_jump"),
            Until(a => P(a).State == Player.St.Normal, 240, "back on the bank"),
            Check(a => a.Save.Hp == hp - 1 && !Map.IsWet(W(a).TileAt(P(a).Pos)), "a jump into the water: a splash, a little hurt and back on the bank"),
            Teleport(30.65f, 24.5f, East), Wait(20),
            Hop(new Vector2(1, 0)),
            Check(a => W(a).TileAt(P(a).Pos) == Tile.Stone, "onto the first stepping stone"),
            PathTo(new Vector2(32.65f, 24.5f), 200, 0.05f), Hop(new Vector2(1, 0), "v_stones_jump"),
            PathTo(new Vector2(34.65f, 24.5f), 200, 0.05f), Hop(new Vector2(1, 0)),
            PathTo(new Vector2(36.5f, 24.35f), 200, 0.05f), Hop(new Vector2(0, -1)),
            PathTo(new Vector2(36.65f, 22.5f), 200, 0.05f), Hop(new Vector2(1, 0)),
            Check(a => W(a).TileAt(P(a).Pos) == Tile.Grass && P(a).Pos.X > 38f, "out on the islet"),
            Shot("v_islet"),
            Collect(ItemKind.Moonpetal, a => a.Save.Has("got:moonpetal"), "the moonpetal"),
            Do(a => hp = a.Save.HeartPieces),
            Talk(new Vector2(6.5f, 27.4f), North),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.Has("q:petal:done"), 900, "Hazel's reward"),
            Check(a => a.Save.HeartPieces == hp + 1, "a heart piece from Hazel"),
            Talk(new Vector2(13.9f, 26.4f), North), Wait(20), Shot("v_pim_tips"), SkipDialogue(),
            Press(Btn.Inventory), Wait(10), Shot("v_pack_feather"),
            Press(Btn.Right), Wait(10), Press(Btn.Right), Wait(10), Shot("v_quest_log"),
            Press(Btn.Right), Wait(10), Shot("v_pack_controls"),
            Press(Btn.Inventory), Wait(10),

            Note("== Jump secrets on the older maps"),
            Do(a => a.Play.WarpTo("overworld", new Vector2(35.35f, 39.5f), West)), Wait(80),
            ClearFoes(10),
            Hop(new Vector2(-1, 0), "v_pond_jump"),
            WalkInto(new Vector2(-1, 0), a => a.Save.Has("got:hp_vpond"), 200, "the village-pond heart piece"),
            Hop(new Vector2(1, 0)),
            Check(a => P(a).Pos.X > 35f, "back off the pond's rock"),

            Do(a => a.Play.WarpTo("frostpeak", new Vector2(29.5f, 36.35f), North)), Wait(80),
            ClearFoes(10),
            Shot("v_crevasse"),
            Hop(new Vector2(0, -1)),
            WalkInto(new Vector2(0, -1), a => a.Save.Has("got:hp_crevasse"), 200, "the heart piece inside the crack"),

            Do(a => a.Play.WarpTo("cinder", new Vector2(24.5f, 36.35f), North)), Wait(80),
            ClearFoes(10),
            Shot("v_lavaring"),
            Hop(new Vector2(0, -1)),
            WalkInto(new Vector2(0, -1), a => a.Save.Has("got:hp_lavaring"), 200, "the heart piece in the lava ring"),

            Do(a => a.Play.WarpTo("galeisles", new Vector2(30.65f, 35.5f), East)), Wait(80),
            ClearFoes(10),
            Shot("v_gale_rock"),
            Hop(new Vector2(1, 0)),
            OpenChest(new Vector2(33.5f, 36.5f), North),
            Check(a => a.Save.Has("chest:gi_jump"), "the gem hoard on the little rock"),
            Check(a => a.Save.HeartPieces == 4, "four heart pieces in the vale and the jump secrets"),
        };
    }
}
