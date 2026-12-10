using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

public static class TestScripts
{
    public static List<Step> Get(string name, TestRunner t) => name switch
    {
        "tour" => Tour(),
        "play" => Playthrough(),
        "menus" => Menus(),
        "action" => Action(),
        "tour2" => Tour2(),
        "play2" => Playthrough2(),
        "tour3" => Tour3(),
        "play3" => Playthrough3(),
        "quests" => SideQuests(),
        "checkpoint" => Checkpoint(),
        "dialogue" => Dialogue(),
        "gale" => GaleTour(),
        "play4" => Playthrough4(),
        "quests4" => Quests4(),
        "spawns" => Spawns(),
        "traps" => Traps(),
        "audio" => AudioCheck(),
        "saving" => Saving(),
        _ => Smoke(),
    };

    private static GameWorld W(PipApp a) => a.Play.World;
    private static Player P(PipApp a) => a.Play.World.Player;

    private static Step Teleport(float x, float z, float facing = MathHelper.Pi) => Do(a =>
    {
        P(a).Pos = new Vector2(x, z);
        P(a).Facing = facing;
        P(a).StopMomentum();
    });

    private static Step Room(int cx, int cy, float lx = 8, float ly = 9) => Teleport(cx * 16 + lx, cy * 12 + ly);

    private static List<Step> StartNewGame() => new()
    {
        Wait(45),
        Press(Btn.Confirm),
        Until(a => a.Scene == a.Play, 200, "game starts"),
        Wait(30),
        SkipDialogue(),
        Wait(10),
    };

    private static List<Step> Smoke()
    {
        var s = new List<Step> { Check(a => !SaveData.Exists(), "a test run starts with no save (even re-run into the same folder)"), Wait(30), Shot("title") };
        s.AddRange(StartNewGame());
        s.Add(Shot("village_start"));
        return s;
    }

    private static List<Step> Tour()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            // walk to the elder and get the sword
            PathTo(new Vector2(10.5f, 36.8f), 900, 0.15f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Shot("elder_talk"),
            // turn the elder's pages until he hands over the sword (SkipDialogue would skip the item text too)
            AdvanceUntil(a => P(a).State == Player.St.Hold, 900, "item get text"),
            Wait(20),
            Shot("sword_get"),
            SkipDialogue(),
            Check(a => a.Save.HasSword, "has sword"),
            // brambles
            WalkTo(new Vector2(20.5f, 35.5f)),
            WalkTo(new Vector2(23.0f, 31.0f)),
            WalkTo(new Vector2(23.0f, 30.6f)),
            Move(new Vector2(0, -1), 3),
            Press(Btn.Sword), Wait(6),
            Shot("sword_swing"),
            Wait(20),
            Teleport(24.0f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(22.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(25.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Wait(10),
            Check(a => a.Save.Has("brambles_cut"), "brambles cut"),
            Shot("brambles_cut"),
            WalkTo(new Vector2(23.9f, 26f)),
            Shot("meadow_south"),
            Teleport(24f, 18f),
            Wait(60),
            Shot("meadow_mid"),
            Teleport(36f, 19.5f),
            Wait(30),
            Shot("meadow_east"),
            Teleport(8.5f, 24.5f),
            Wait(30),
            Shot("pond"),
            Teleport(24.5f, 13.5f),
            Wait(40),
            Shot("ruin_approach"),
            Teleport(24.5f, 5.0f),
            Wait(40),
            Shot("ruin_arch"),
            WalkTo(new Vector2(24.5f, 2.5f), 120, 0.1f),
            Until(a => W(a).Map.IsDungeon, 120, "enter dungeon"),
            Wait(40),
            Shot("dungeon_entrance"),
            Room(2, 3), Wait(50), Shot("room_2_3_block"),
            Room(0, 3), Wait(50), Shot("room_0_3_locked"),
            Room(0, 2, 8, 7), Wait(90), Shot("room_0_2_bow"),
            Room(1, 2), Wait(50), Shot("room_1_2_bridge"),
            Room(2, 2), Wait(50), Shot("room_2_2_archers"),
            Room(1, 1), Wait(50), Shot("room_1_1_ante"),
            Room(0, 1), Wait(50), Shot("room_0_1_heart"),
            Room(2, 1), Wait(50), Shot("room_2_1_eyes"),
            Do(a => { a.Save.HasBow = true; a.Save.Arrows = 20; }),
            Room(1, 0, 8, 10), Wait(30), Shot("boss_room"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
            Wait(20),
            Shot("boss_awake"),
        });
        return s;
    }

    // ------------------------------------------------------------------ full playthrough
    private static Vector2 G(int cx, int cy, float lx, float ly) => new(cx * 16 + lx, cy * 12 + ly);

    private static Step Face(float angle) => Do(a => P(a).Facing = angle);
    private const float North = MathHelper.Pi, South = 0, East = MathHelper.PiOver2, West = -MathHelper.PiOver2;

    /// <summary>Presses Confirm every so often until a condition holds.</summary>
    private static Step AdvanceUntil(Func<PipApp, bool> cond, int timeout, string what) => new Lambda2(new Step[] { new AdvanceStep { Cond = cond, Timeout = timeout, What = what } });

    private sealed class AdvanceStep : Step
    {
        public Func<PipApp, bool> Cond;
        public int Timeout;
        public string What;
        public override bool Run(TestRunner t, int f)
        {
            if (Cond(t.App)) { t.App.Input.ScriptButtons[(int)Btn.Confirm] = false; return true; }
            if (f > Timeout) { t.Fail("Timed out: " + What); return true; }
            t.App.Input.ScriptButtons[(int)Btn.Confirm] = f % 20 < 2;
            return false;
        }
    }

    private static Step Heal() => Do(a => a.Save.Hp = a.Save.MaxHp);

    /// <summary>Fights every enemy in the current room with the sword (the hero is kept healthy).</summary>
    private static Step Fight(int timeout = 1800) => new FightStep { Timeout = timeout };

    private sealed class FightStep : Step
    {
        public int Timeout;
        private Vector2 _lastPos;
        private int _still, _routeFrames;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Save.Hp = a.Save.MaxHp;
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            var foes = w.All<Enemy>().Where(e => w.InCurrentRoom(e.Pos) && e is not Golem).ToList();
            if (foes.Count == 0)
            {
                a.Input.ScriptMove = Vector2.Zero;
                t.Log($"room {w.CurrentRoom} cleared in {f} frames");
                return true;
            }
            if (f >= Timeout)
            {
                t.Fail($"Could not clear room {w.CurrentRoom}: {string.Join(", ", foes.Select(e => $"{e.GetType().Name} at {e.Pos} hp {e.Hp} tile {w.TileAt(e.Pos)} blocked {w.BoxBlocked(e.Pos, e.Radius, e, ignoreEntities: true)}"))} left (pip {P(t.App).Pos}, hp {t.App.Save.Hp})"); t.RequestShot("fight_fail");
                foreach (var e in foes) e.Dead = true;
                a.Input.ScriptMove = Vector2.Zero;
                return true;
            }
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var target = foes.OrderBy(e => Vector2.Distance(e.Pos, p.Pos)).First();
            var to = target.Pos - p.Pos;
            float dist = to.Length();
            Vector2 goal = target.Pos - (dist > 0.01f ? to / dist : Vector2.UnitY) * 1.0f;
            bool inPosition = dist < 1.35f + target.Radius * 0.5f;
            if (target is Beetle bt && !bt.IsDizzy && a.Save.HasBow && a.Save.Arrows > 0 && dist > 1.6f && p.State == Player.St.Normal)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(to);
                a.Input.ScriptButtons[(int)Btn.Item] = f % 40 == 0;
                return false;
            }
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (target is Goblin gb && gb.Shielded)
            {
                if (a.Save.HasFan)
                {
                    if (dist < 5f && p.State == Player.St.Normal)
                    {
                        a.Save.Equipped = "fan";
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = f % 30 == 0;
                        return false;
                    }
                }
                else
                {
                    // flank the kite shield
                    goal = target.Pos - target.FacingDir * 1.1f;
                    inPosition = Vector2.Distance(p.Pos, goal) < 0.6f;
                    if (!inPosition && dist < 1.6f && f % 120 > 90) inPosition = true;
                }
            }
            if (target is Beetle bz && bz.IsDizzy) { }
            else if (target is Beetle)
            {
                // get behind the shell
                var behind = target.Pos - target.FacingDir * 1.1f;
                goal = behind;
                inPosition = Vector2.Distance(p.Pos, behind) < 0.6f;
                if (!inPosition && dist < 1.6f && f % 120 > 90) inPosition = true; // it may be dizzy: try anyway
            }
            if (inPosition)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(to);
                a.Input.ScriptButtons[(int)Btn.Sword] = f % 18 < 2;
            }
            else
            {
                var d = goal - p.Pos;
                // wiggle sideways now and then so we don't get stuck on corners
                if (f % 90 > 75) d = new Vector2(-d.Y, d.X);
                var mv = d.LengthSquared() > 0.0001f ? Vector2.Normalize(d) : Vector2.Zero;
                bool holeAhead = Map.IsHole(w.TileAt(p.Pos + mv * 0.7f)) || Map.IsHole(w.TileAt(p.Pos + mv * 0.4f));
                // stuck (a chasm or a push block between Pip and the foe)? walk a real path for a while
                if (Vector2.Distance(p.Pos, _lastPos) > 0.05f) { _lastPos = p.Pos; _still = 0; }
                else if (++_still > 30) { _routeFrames = 90; _still = 0; }
                if (holeAhead || _routeFrames > 0)
                {
                    if (_routeFrames > 0) _routeFrames--;
                    var path = TestRunner.FindPath(w, p.Pos, goal);
                    Vector2? next = null;
                    if (path != null)
                        foreach (var q in path)
                            if (Vector2.Distance(q, p.Pos) > 0.3f) { next = q; break; }
                    if (next.HasValue) mv = Vector2.Normalize(next.Value - p.Pos);
                    if (next.HasValue ? Map.IsHole(w.TileAt(p.Pos + mv * 0.4f)) : holeAhead) mv = Vector2.Zero;
                }
                a.Input.ScriptMove = mv;
                if (dist < 1.6f) { p.Facing = Entity.AngleOf(to); a.Input.ScriptButtons[(int)Btn.Sword] = f % 18 < 2; }
            }
            return false;
        }
    }

    /// <summary>Fights Gravelmaw properly: arrow to the open eye, then sword on the toppled core.</summary>
    private sealed class BossStep : Step
    {
        public int Timeout = 60 * 150;
        private int _shots;
        private bool _logged;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Save.Hp = Math.Max(a.Save.Hp, 4);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            var g = w.All<Golem>().FirstOrDefault();
            if (g == null || g.Defeated || g.State == Golem.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Gravelmaw defeated after {f} frames, {_shots} arrows fired");
                _logged = true;
                return g == null || g.Defeated;
            }
            if (f >= Timeout)
            {
                t.Fail($"Boss not defeated in time (hp {g.Hp}, state {g.State})");
                return true;
            }
            var to = g.Pos - p.Pos;
            float dist = to.Length();
            switch (g.State)
            {
                case Golem.S.EyeOpen:
                {
                    // step in front of the eye and shoot
                    var front = g.Pos + g.FacingDir * 4.5f;
                    if (Vector2.Distance(p.Pos, front) > 1.5f && dist < 3.5f)
                        a.Input.ScriptMove = Vector2.Normalize(p.Pos - g.Pos);
                    else a.Input.ScriptMove = Vector2.Zero;
                    if (p.State == Player.St.Normal && f % 12 == 0 && a.Save.Arrows > 0)
                    {
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _shots++;
                    }
                    break;
                }
                case Golem.S.Stunned:
                {
                    var spot = g.Pos + g.FacingDir * 1.9f;
                    if (Vector2.Distance(p.Pos, spot) > 0.5f) a.Input.ScriptMove = Vector2.Normalize(spot - p.Pos);
                    else
                    {
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2;
                    }
                    break;
                }
                default:
                {
                    // keep away from the slam: stay ~4.5 units in front of it
                    var desired = g.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.6f;
                    var room = w.Map.RoomRect(w.CurrentRoom);
                    desired.X = MathHelper.Clamp(desired.X, room.Left + 2.5f, room.Right - 2.5f);
                    desired.Y = MathHelper.Clamp(desired.Y, room.Top + 2.5f, room.Bottom - 2.5f);
                    var d = desired - p.Pos;
                    if (d.Length() > 0.4f) a.Input.ScriptMove = Vector2.Normalize(d);
                    else a.Input.ScriptMove = Vector2.Zero;
                    // pick up arrows if low
                    if (a.Save.Arrows < 3)
                    {
                        var pick = w.All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Arrows);
                        if (pick != null) a.Input.ScriptMove = Vector2.Normalize(pick.Pos - p.Pos + new Vector2(0.001f, 0));
                        else
                        {
                            var pot = w.All<Breakable>().FirstOrDefault();
                            if (pot != null)
                            {
                                var pd = pot.Pos - p.Pos;
                                if (pd.Length() < 1.2f) { p.Facing = Entity.AngleOf(pd); a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2; }
                                else a.Input.ScriptMove = Vector2.Normalize(pd);
                            }
                        }
                    }
                    break;
                }
            }
            return false;
        }
    }

    private static Step OpenChest(Vector2 standAt, float facing) => new Lambda2(new Step[]
    {
        PathTo(standAt, 600, 0.12f),
        Face(facing),
        Press(Btn.Interact),
        Wait(10),
        SkipDialogue(),
        Wait(5),
    });

    /// <summary>Runs a list of steps as one.</summary>
    private sealed class Lambda2 : Step
    {
        private readonly Step[] _steps;
        private int _i, _f;
        public Lambda2(Step[] steps) => _steps = steps;
        public override bool Run(TestRunner t, int frame)
        {
            if (frame == 0) { _i = 0; _f = 0; }
            if (_i >= _steps.Length) return true;
            if (_steps[_i].Run(t, _f++)) { _i++; _f = 0; }
            return _i >= _steps.Length;
        }
    }

    private static Step Push(Vector2 dir, int times) => new PushStep { Dir = dir, Times = times };
    private static Step PushTo(Vector2 dir, Vector2 blockTarget) => new PushStep { Dir = dir, Times = 99, Target = blockTarget };

    private sealed class PushStep : Step
    {
        public Vector2 Dir;
        public int Times;
        public Vector2? Target;
        private int _start;
        private PushBlock _b;

        public override bool Run(TestRunner t, int f)
        {
            var w = W(t.App);
            if (f == 0)
            {
                _b = w.All<PushBlock>().OrderBy(b => Vector2.Distance(b.Pos, P(t.App).Pos)).First();
                _start = _b.Pushes;
            }
            t.App.Input.ScriptMove = Dir;
            if (Target.HasValue && Vector2.Distance(_b.Pos, Target.Value) < 0.05f)
            {
                t.App.Input.ScriptMove = Vector2.Zero;
                return true;
            }
            if (_b.Pushes - _start >= Times && f > 30)
            {
                t.App.Input.ScriptMove = Vector2.Zero;
                return f > 60 + (_b.Pushes - _start) * 0; // let the last slide finish
            }
            if (f > 60 * 3 * Math.Min(Times, 8) + 120)
            {
                var pl = P(t.App);
                t.Fail($"Push block stuck after {_b.Pushes - _start}/{Times} pushes at {_b.Pos} (pip {pl.Pos} {pl.State} facing {pl.Facing:0.00} charge {pl.Charge:0.00} tile {W(t.App).TileAt(pl.Pos)})");
                t.RequestShot("push_fail");
                t.App.Input.ScriptMove = Vector2.Zero;
                return true;
            }
            return false;
        }
    }

    private static Step Shoot(float facing) => new Lambda2(new Step[] { Face(facing), Press(Btn.Item), Wait(40) });

    private static List<Step> Playthrough()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Note("== Village: get the sword"),
            Teleport(10.5f, 36.8f, North),
            Press(Btn.Interact),
            Wait(10),
            AdvanceUntil(a => a.Play.World.Player.State == Player.St.Hold, 900, "sword item text"),
            Wait(30),
            Shot("p_sword"),
            SkipDialogue(),
            Check(a => a.Save.HasSword && a.Save.HasShield, "sword and shield"),

            Note("== Cut the brambles"),
            Teleport(22.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(23.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(24.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(25.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Wait(5),
            Check(a => a.Save.Has("brambles_cut"), "brambles cleared"),

            Note("== Walk north through the meadow"),
            Heal(),
            WalkTo(new Vector2(23.9f, 20f), 900, 0.4f),
            Heal(),
            WalkTo(new Vector2(24.1f, 12.5f), 900, 0.4f),
            Heal(),
            WalkTo(new Vector2(24.5f, 5f), 900, 0.4f),
            Shot("p_ruin"),
            WalkTo(new Vector2(24.5f, 2.5f), 300, 0.1f),
            Until(a => W(a).Map.IsDungeon, 120, "entered the Sunken Ruin"),
            Wait(30),
            Shot("p_dungeon"),

            Note("== Entrance hall"),
            Fight(),
            Note("== East room: push block puzzle"),
            PathTo(G(1, 3, 13.5f, 6f), 600, 0.2f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.2f),
            Wait(10),
            Fight(),
            PathTo(G(2, 3, 3.5f, 5.5f), 600, 0.1f),
            PathTo(G(2, 3, 4.6f, 5.5f), 300, 0.08f),
            Push(new Vector2(1, 0), 6),
            Shot("p_push_east"),
            PathTo(G(2, 3, 10.5f, 6.5f), 400, 0.1f),
            PathTo(G(2, 3, 11.5f, 6.6f), 400, 0.08f),
            Push(new Vector2(0, -1), 3),
            Wait(30),
            Check(a => a.Save.Has("switch:d_swA"), "block on switch"),
            Shot("p_switch_pressed"),
            OpenChest(G(2, 3, 7.5f, 9.6f), North),
            Check(a => a.Save.Keys("dungeon") == 1, "got small key A"),

            Note("== West hall + locked door"),
            PathTo(G(2, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 3, 8f, 1.7f), 600, 0.1f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_lockA"), "locked door A opened"),
            Check(a => a.Save.Keys("dungeon") == 0, "key used"),

            Note("== Bow room"),
            PathTo(G(0, 3, 8f, 0.8f), 300, 0.2f),
            PathTo(G(0, 2, 8f, 9f), 300, 0.2f),
            Wait(30),
            Check(a => W(a).All<Door>().Any(d => d.Id == "d_bowS" && !d.Open), "shutters closed behind"),
            Shot("p_bow_room_shut"),
            Fight(),
            Wait(30),
            Check(a => a.Save.Has("reveal:d_bow"), "bow chest revealed"),
            OpenChest(G(0, 2, 8f, 6.6f), North),
            Check(a => a.Save.HasBow && a.Save.Arrows == 20, "got the bow"),

            Note("== Bridge room: shoot the eye"),
            PathTo(G(0, 2, 14f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 3f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 4.5f, 7.5f), 400, 0.1f),
            Shoot(North),
            Check(a => a.Save.Has("eye:d_eyeBridge"), "bridge eye shut"),
            Check(a => W(a).Map[16 + 7, 24 + 3] == Tile.Floor, "bridge raised"),
            Shot("p_bridge"),

            Note("== Archer gallery"),
            PathTo(G(1, 2, 13.5f, 6f), 600, 0.3f),
            PathTo(G(2, 2, 3f, 6f), 600, 0.3f),
            Fight(),
            Wait(20),
            OpenChest(G(2, 2, 7.5f, 9.6f), North),
            Check(a => a.Save.Keys("dungeon") == 1, "got small key B"),

            Note("== Cross the bridge to the antechamber"),
            PathTo(G(2, 2, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 6f), 600, 0.2f),
            PathTo(G(1, 2, 8f, 1.5f), 600, 0.2f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Note("== Locked door B -> twin eyes"),
            PathTo(G(1, 1, 14.3f, 6f), 600, 0.1f),
            Face(East),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 2f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3.5f, 6.5f), 600, 0.08f),
            Shoot(North),
            PathTo(G(2, 1, 12.5f, 6.5f), 600, 0.08f),
            Shoot(North),
            Wait(20),
            Check(a => a.Save.Has("reveal:d_bigkey"), "big key chest revealed"),
            Shot("p_twin_eyes"),
            OpenChest(G(2, 1, 8f, 7.7f), North),
            Check(a => a.Save.HasBigKey("dungeon"), "got the big key"),

            Note("== Heart room push puzzle"),
            PathTo(G(2, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 13f, 6f), 600, 0.3f),
            Fight(),
            // the fight can shove the block; a player would leave and re-enter to reset it
            Do(a => { foreach (var b in W(a).All<PushBlock>().Where(b => !b.Locked && W(a).Map.RoomOf(b.Pos) == new Point(0, 1))) b.Pos = G(0, 1, 7.5f, 6.5f); }),
            PathTo(G(0, 1, 9f, 5.5f), 600, 0.1f),
            PathTo(G(0, 1, 8.45f, 6.5f), 600, 0.08f),
            PushTo(new Vector2(-1, 0), G(0, 1, 3.5f, 6.5f)),
            PathTo(G(0, 1, 4.5f, 7.5f), 600, 0.1f),
            PathTo(G(0, 1, 3.5f, 7.45f), 600, 0.08f),
            Push(new Vector2(0, -1), 3),
            Wait(30),
            Check(a => a.Save.Has("switch:d_swB"), "heart room switch"),
            OpenChest(G(0, 1, 11.5f, 4.6f), North),
            Check(a => a.Save.MaxHp == 8, "heart container: 4 hearts"),

            Note("== Boss"),
            PathTo(G(0, 1, 14f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_boss"), "boss door opened"),
            Do(a => a.Save.Arrows = Math.Max(a.Save.Arrows, 12)),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 300, "boss wakes"),
            Shot("p_boss_start"),
            new BossStep(),
            Wait(30),
            Shot("p_boss_down"),
            Check(a => a.Save.Has("boss_defeated"), "boss defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(0, 1.2f); }),
            Wait(80),
            Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 10, 600, "boss heart container"),
            Check(a => a.Save.MaxHp == 10, "boss heart: 5 hearts"),
            Shot("p_after_heart"),
            Do(a => { var st = W(a).All<Pickup>().First(k => k.Kind == ItemKind.Sunstone); P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue, 60, "sunstone text"),
            Wait(30),
            Shot("p_sunstone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "ending"),
            Wait(60 * 16),
            Shot("p_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter two begins"),
            Wait(40),
            Shot("p_chapter2_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 2 && SaveData.Read()?.Has("chapter1_done") == true, "chapter two saved"),
        });
        return s;
    }

    private static List<Step> Menus()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Do(a => { a.Save.HasSword = a.Save.HasShield = a.Save.HasBow = true; a.Save.Arrows = 12; a.Save.Gems = 37; }),
            Press(Btn.Pause), Wait(10),
            Shot("m_pause"),
            Press(Btn.Down), Wait(4),
            Press(Btn.Confirm), Wait(20),
            Check(a => SaveData.Exists(), "save file written"),
            Shot("m_saved_toast"),
            Press(Btn.Inventory), Wait(10),
            Shot("m_inventory"),
            Press(Btn.Inventory), Wait(10),
            Check(a => !a.Play.HasOverlay, "inventory closed"),
            // Controls: rebind the sword to K (the item key moves to J), then a gamepad button
            Press(Btn.Pause), Wait(6),
            Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4),
            Press(Btn.Confirm), Wait(10),
            Shot("m_controls"),
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(key: "W")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "J", "a movement key is refused"),
            Do(a => a.Input.Inject(key: "K")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "K" && a.Settings.KeyBindings["Item"][0] == "J", "sword and item keys swapped"),
            Check(a => a.Input.Label(Btn.Sword) == "K" && a.Input.Expand("Press {Sword}.") == "Press K.", "prompts follow the new key"),
            Shot("m_controls_swapped"),
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(pad: "LB")), Wait(4),
            Check(a => a.Settings.PadBindings["Sword"][0] == "LB" && !a.Settings.PadBindings["Shield"].Contains("LB"), "sword on LB, taken from the shield"),
            Check(a => SaveData.Exists() && File.ReadAllText(Path.Combine(SaveData.SaveDir, "settings.json")).Contains("\"LB\""), "bindings saved"),
            Do(a => a.Input.UsingGamepad = true),
            Check(a => a.Input.Label(Btn.Sword) == "LB" && a.Input.Label(Btn.Item) == "Y", "gamepad prompts"),
            Wait(2),
            Shot("m_controls_pad"),
            // cancelling leaves the binding alone
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(key: "Escape")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "K", "cancel keeps the binding"),
            // reset to defaults is the row above Sword
            Press(Btn.Up), Wait(4), Press(Btn.Confirm), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "J" && a.Settings.PadBindings["Sword"][0] == "X", "reset to defaults"),
            Press(Btn.Back), Wait(6),
            Check(a => a.Play.HasOverlay, "back to the pause menu"),
            Press(Btn.Back), Wait(6),
            Check(a => !a.Play.HasOverlay, "pause closed"),
            Do(a => a.Input.UsingGamepad = false),
            // talk to the shopkeeper and buy arrows
            Teleport(37.5f, 36.9f, North),
            Press(Btn.Interact),
            AdvanceUntil(a => a.Play.HasDialogue, 60, "shop dialogue"),
            Wait(60),
            Shot("m_shop"),
            Press(Btn.Confirm), Wait(20),
            SkipDialogue(),
            Check(a => a.Save.Arrows == 22 && a.Save.Gems == 22, "bought 10 arrows for 15 gems"),
            // game over
            Do(a => a.Save.Hp = 1),
            Teleport(24f, 27.5f, North),
            Do(a => a.Play.World.Add(new Slime(new Vector2(24f, 26.6f)))),
            Until(a => a.Play.HasOverlay, 600, "game over screen"),
            Wait(20),
            Shot("m_gameover"),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && a.Play.World.Player.State == Player.St.Normal && a.Save.Hp == 6, 200, "respawned"),
            Wait(30),
            // return to entrance: one press only asks, the second goes
            Teleport(30.5f, 20.5f, North), Wait(20),
            Press(Btn.Pause), Wait(6),
            Press(Btn.Up), Wait(4), Press(Btn.Up), Wait(4),
            Press(Btn.Confirm), Wait(10),
            Shot("m_return_confirm"),
            Check(a => a.Play.HasOverlay && Vector2.Distance(P(a).Pos, new Vector2(30.5f, 20.5f)) < 0.5f, "one press only asks to confirm"),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && Vector2.Distance(P(a).Pos, Maps.DefaultSpawn("overworld")) < 1f, 200, "back at the entrance"),
            Wait(30),
            Check(a => a.Save.HasBow && a.Save.Hp == 6, "items and health kept"),
            Shot("m_returned"),
            // quit to title and continue: quitting saves, so nothing since the last save is lost
            Do(a => _gemsAtQuit = a.Save.Gems),
            Press(Btn.Pause), Wait(6),
            Press(Btn.Up), Wait(4),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 200, "title"),
            Wait(50),
            Shot("m_title_continue"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play, 200, "continued"),
            Wait(40),
            Check(a => a.Save.HasBow && a.Save.Gems == _gemsAtQuit, "loaded the game as it was on quitting"),
            Shot("m_continued"),
            // buy a Healing Tonic (second on the shelf: arrows, tonic, nothing)
            Do(a => a.Save.Gems = 50),
            Teleport(37.5f, 36.9f, North),
            Press(Btn.Interact),
            AdvanceUntil(a => a.Play.HasDialogue, 60, "shop dialogue"),
            Until(a => !a.Play.DialogueTyping, 300, "Mira's question typed out"),
            Press(Btn.Right), Wait(4),
            Shot("m_shop_tonic"),
            Press(Btn.Confirm), Wait(20),
            SkipDialogue(),
            Check(a => a.Save.HasTonic && a.Save.Gems == 50 - Npcs.TonicCost, "bought a Healing Tonic"),
            Shot("m_tonic_hud"),
            // a fatal blow drinks it instead of ending the game
            Do(a => a.Save.Hp = 1),
            Teleport(24f, 27.5f, North),
            Do(a => a.Play.World.Add(new Slime(new Vector2(24f, 26.6f)))),
            Until(a => !a.Save.HasTonic, 600, "tonic drunk"),
            Wait(10),
            Shot("m_tonic_drunk"),
            Check(a => P(a).State != Player.St.Dead && a.Save.Hp == a.Save.MaxHp, "the tonic saved Pip"),
        });
        return s;
    }

    /// <summary>Turning pages next to an NPC mustn't restart the conversation; Back on a question picks the last answer.</summary>
    private static List<Step> Dialogue()
    {
        int answer = -1;
        // a real key sets several virtual buttons at once: E is Interact + Confirm, Space is Sword + Confirm
        static Step[] Key(params Btn[] bs) => new[]
        {
            Do(a => { foreach (var b in bs) a.Input.ScriptButtons[(int)b] = true; }),
            Wait(2),
            Do(a => { foreach (var b in bs) a.Input.ScriptButtons[(int)b] = false; }),
        };
        var E = new[] { Btn.Interact, Btn.Confirm };
        var Space = new[] { Btn.Sword, Btn.Confirm };
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            // stand facing Mira, so a press that leaked through would talk to her instead
            Teleport(37.5f, 36.9f, North),
            Wait(10),
            Check(a => P(a).FindInteractable() != null, "facing the shopkeeper"),
            Do(a => { a.Play.Talking = P(a).FindInteractable(); a.Play.Say("Test", new[] { "Page one.", "Page two.", "Page three." }); a.Play.Talking = null; }),
            Wait(30),
            Shot("d_next_hint"),
        });
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(30),
            Check(a => a.Play.DialogueText == "Page two.", "E turns to page two"),
        });
        s.AddRange(Key(Space));
        s.AddRange(new[]
        {
            Wait(30),
            Check(a => a.Play.DialogueText == "Page three.", "Space turns to page three"),
            Shot("d_close_hint"),
        });
        s.AddRange(Key(E));
        s.Add(Check(a => !a.Play.HasDialogue, "E on the last page closes it"));
        s.Add(Wait(2));
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(4),
            Check(a => !a.Play.HasDialogue, "a mashed press straight after doesn't reopen it"),
            Wait(30),
        });
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(10),
            Check(a => a.Play.HasDialogue, "a deliberate press talks to her again"),
            SkipDialogue(),
            Do(a => a.Play.Ask("Test", "Yes or no?", new[] { "Yes", "No" }, i => answer = i)),
            Wait(40),
            Press(Btn.Back), Wait(4),
            Check(a => answer == 1, "Back picks the last answer"),
        });
        return s;
    }

    /// <summary>Game over in a dungeon: back at the entrance until the boss door is open, then just outside it.
    /// Also checks the frost and fire variants' tricks.</summary>
    private static List<Step> Checkpoint()
    {
        static Step[] DieAndContinue(string what) => new[]
        {
            Do(a => { a.Save.Hp = 1; P(a).Invuln = 0; }),
            Do(a => W(a).Add(new Slime(P(a).Pos + new Vector2(0, -0.4f)))),
            Until(a => a.Play.HasOverlay, 600, "game over screen (" + what + ")"),
            Wait(20),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && P(a).State == Player.St.Normal && a.Save.Hp == 6, 200, "respawned (" + what + ")"),
            Wait(10),
        };
        static Step Near(Vector2 target, string what) => Check(a => Vector2.Distance(P(a).Pos, target) < 0.6f, what);
        static Step SpotIsClear(string map) => Check(a =>
            W(a).Map.Name == map && !Map.IsSolid(W(a).TileAt(Maps.BossCheckpointPos)) && W(a).TileAt(Maps.BossCheckpointPos) is not (Tile.Pit or Tile.Lava)
            && !W(a).BoxBlocked(Maps.BossCheckpointPos, P(a).Radius, P(a)), "checkpoint spot is clear in " + map);
        static Step Warp(string map) => Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map)));

        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.Add(Do(a => { a.Save.HasSword = a.Save.HasShield = true; }));

        // the Sunken Ruin, boss door still sealed: back to the entrance
        s.Add(Warp("dungeon"));
        s.Add(Until(a => W(a).Map.Name == "dungeon" && P(a).State == Player.St.Normal, 200, "in the ruin"));
        s.Add(Wait(30));
        s.AddRange(DieAndContinue("door sealed"));
        s.Add(Near(Maps.DefaultSpawn("dungeon"), "respawned at the ruin entrance"));

        // boss door open: back just outside it, facing it
        s.Add(Do(a => a.Save.Set("door:" + Maps.BossDoorId("dungeon"))));
        s.AddRange(DieAndContinue("door open"));
        s.Add(Near(Maps.BossCheckpointPos, "respawned outside the boss door"));
        s.Add(SpotIsClear("dungeon"));
        s.Add(Wait(60));
        s.Add(Check(a => !W(a).All<Enemy>().Any(e => W(a).Map.RoomOf(e.Pos) == W(a).Map.RoomOf(Maps.BossCheckpointPos)), "the room before the boss stays cleared"));
        s.Add(Shot("c_checkpoint_ruin"));

        // saving in the dungeon now stores the checkpoint too
        s.Add(Do(a => a.Play.SaveGame()));
        s.Add(Check(a => Vector2.Distance(new Vector2(a.Save.X, a.Save.Z), Maps.BossCheckpointPos) < 0.01f, "save stores the checkpoint"));

        // the other two dungeons put Pip somewhere clear as well
        foreach (var map in new[] { "icetemple", "emberkeep" })
        {
            s.Add(Warp(map));
            s.Add(Until(a => W(a).Map.Name == map && P(a).State == Player.St.Normal, 200, "in " + map));
            s.Add(SpotIsClear(map));
        }

        // frost slimes chill on contact, fire slimes leave embers where they land
        s.Add(Warp("overworld"));
        s.Add(Until(a => W(a).Map.Name == "overworld" && P(a).State == Player.St.Normal, 200, "back outside"));
        s.Add(KeepHeroAlive(true));
        s.Add(Do(a => { P(a).Invuln = 0; W(a).Add(new Slime(P(a).Pos + new Vector2(0, -0.3f), frost: true)); }));
        s.Add(Until(a => P(a).Chill > 0, 300, "frost slime chills Pip"));
        s.Add(Check(a => W(a).All<Slime>().Any(sl => sl.Frost && sl.MaxHp == 3), "frost slimes have 3 HP"));
        s.Add(Do(a => { foreach (var sl in W(a).All<Slime>()) sl.Dead = true; }));
        s.Add(Do(a => W(a).Add(new Slime(P(a).Pos + new Vector2(2.5f, 0)) { Fire = true })));
        s.Add(Until(a => W(a).All<EmberPatch>().Any(), 300, "fire slime leaves embers"));
        s.Add(Shot("c_embers"));
        s.Add(KeepHeroAlive(false));
        return s;
    }

    private static List<Step> Action()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Do(a => { a.Save.HasSword = a.Save.HasShield = a.Save.HasBow = true; a.Save.Arrows = 20; a.Save.Set("brambles_cut"); }),
            Teleport(24f, 18f, North),
            Wait(30),
            new HoldStep(Btn.Shield, 20), Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = true), Wait(1), Shot("a_shield"), Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = false),
            Press(Btn.Roll), Wait(8), Shot("a_roll"), Wait(20),
            Face(East), Press(Btn.Item), Wait(10), Shot("a_bow"), Wait(14), Shot("a_arrow_flight"), Wait(30),
            new HoldStep(Btn.Sword, 70), Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = true), Wait(1), Shot("a_charged"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = false), Wait(8),
            Check(a => P(a).State == Player.St.Spin, "spin attack after charging"),
            Shot("a_spin"), Wait(30),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Wait(80),
            Move(new Vector2(0, -1), 120),
            Until(a => W(a).RoomTransition > 0, 200, "room transition"),
            Wait(12),
            Shot("a_transition"),
            Wait(60),
            // a pickup under the minimap fades it, like Pip or an enemy would
            Drawn(30),
            Check(a => a.Play.HudAlpha(3) > 0.9f, "the minimap shows when nothing is under it"),
            Do(a => { var r = W(a).CurrentRoom; W(a).Add(new Pickup(ItemKind.GemGreen, new Vector2(r.X * Map.RoomW + 14.5f, r.Y * Map.RoomH + 10.6f))); }),
            Drawn(40),
            Check(a => a.Play.HudAlpha(3) < 0.5f, "a gem under the minimap fades it"),
            Do(a => { foreach (var g in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.GemGreen)) g.Dead = true; }),
            Room(1, 0, 8, 10),
            Do(a => a.Save.Hp = 20),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
            Until(a => a.Play.BannerShowing, 60, "the boss's name banner shows"),
            Do(a => P(a).Pos = G(1, 0, 8, 8.6f)), // just inside the door, where Pip usually is when it wakes
            Drawn(30),
            Shot("a_boss_banner"),
            Check(a => a.Play.BannerArea is { } b && !b.Intersects(a.Play.PlayerOnScreen), "the boss banner doesn't cover Pip"),
            Check(a => !a.Play.BossNameShown, "the boss's name isn't shown twice while the banner is up"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.SlamWindup), 600, "boss winds up"),
            Wait(10), Shot("a_boss_windup"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.EyeOpen), 300, "eye opens"),
            Wait(5), Shot("a_boss_eye"),
            Do(a => { var g = W(a).All<Golem>().First(); P(a).Pos = g.Pos + g.FacingDir * 4f; P(a).Facing = Entity.AngleOf(-g.FacingDir); }),
            Press(Btn.Item),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Stunned), 120, "boss toppled"),
            Wait(30), Shot("a_boss_stunned"),
        });
        return s;
    }

    private sealed class HoldStep : Step
    {
        private readonly Btn _b;
        private readonly int _n;
        public HoldStep(Btn b, int n) { _b = b; _n = n; }
        public override bool Run(TestRunner t, int f)
        {
            t.App.Input.ScriptButtons[(int)_b] = f < _n;
            return f >= _n;
        }
    }

    // ------------------------------------------------------------------ chapter two
    private static Step Chapter2Start(string map, Vector2 pos, float facing) => Do(a =>
    {
        a.Save = new SaveData
        {
            HasSword = true, HasShield = true, HasBow = true, Arrows = 20, MaxHp = 10, Hp = 10, Gems = 40, Chapter = 2,
        };
        foreach (var f in new[] { "got:sunstone", "chapter1_done", "brambles_cut", "visited_ruin", "boss_defeated" }) a.Save.Set(f);
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    private static List<Step> Tour2()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter2Start("overworld", new Vector2(43.3f, 19.9f), East),
            Wait(40),
            Shot("t2_ice_barrier"),
            Teleport(9.9f, 36.8f, North), Press(Btn.Interact), Wait(40), Shot("t2_elder_chapter2"), SkipDialogue(),
            Do(a => a.Save.Set("ice_melted")),
            Do(a => a.Play.WarpTo("frostpeak", Frostpeak.EntryPos, East)), Wait(70), Shot("t2_frostpeak_entry"),
            Teleport(12f, 31.8f, North), Wait(40), Shot("t2_camp"),
            Teleport(24f, 27.8f, North), Wait(40), Shot("t2_lake"),
            Teleport(8.5f, 16.5f, North), Wait(40), Shot("t2_crevasse"),
            Teleport(22.5f, 5.5f, North), Wait(40), Shot("t2_summit"),
            Do(a => a.Play.WarpTo("icetemple", Frostpeak.TempleEntryPos, North)), Wait(90), Shot("t2_temple_entrance"),
            Room(0, 3), Wait(50), Shot("t2_room_0_3_slide"),
            Room(2, 3), Wait(50), Shot("t2_room_2_3_turrets"),
            Room(1, 2), Wait(50), Shot("t2_room_1_2_chasm"),
            Room(2, 2, 2, 6), Wait(50), Shot("t2_room_2_2_rink"),
            Room(1, 1), Wait(50), Shot("t2_room_1_1_ante"),
            Room(0, 1, 12, 6), Wait(50), Shot("t2_room_0_1_island"),
            Room(2, 1, 2, 6), Wait(50), Shot("t2_room_2_1_bigkey"),
            Room(1, 0, 8, 10), Wait(30), Shot("t2_boss_room"),
            Do(a => a.Save.Hp = 20),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Scuttle), 400, "crab wakes"),
            Wait(30), Shot("t2_crab_awake"),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Rear), 900, "crab rears"),
            Wait(20), Shot("t2_crab_rear"),
        };
        return s;
    }

    /// <summary>Fights Shiverclaw: hookshot the ring when it rears, then sword its belly.</summary>
    private sealed class CrabStep : Step
    {
        public int Timeout = 60 * 180;
        private int _hooks;
        private bool _logged;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var c = w.All<Crab>().FirstOrDefault();
            if (c == null || c.Defeated || c.State == Crab.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Shiverclaw defeated after {f} frames, {_hooks} hookshots");
                _logged = true;
                return c == null || c.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Shiverclaw not defeated in time (hp {c.Hp}, state {c.State})"); return true; }
            var to = c.Pos - p.Pos;
            float dist = to.Length();
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2f, room.Right - 2f), MathHelper.Clamp(v.Y, room.Top + 2f, room.Bottom - 2.2f));
            switch (c.State)
            {
                case Crab.S.Rear:
                {
                    var front = Clamp(c.Pos + c.FacingDir * 4.2f);
                    if (Vector2.Distance(p.Pos, front) > 1.2f && dist > 6.5f) a.Input.ScriptMove = Vector2.Normalize(front - p.Pos);
                    else a.Input.ScriptMove = Vector2.Zero;
                    if (p.State == Player.St.Normal && f % 10 == 0 && dist < 7.4f)
                    {
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _hooks++;
                    }
                    break;
                }
                case Crab.S.Flipped:
                {
                    var spot = c.Pos + Vector2.Normalize(p.Pos - c.Pos + new Vector2(0.001f, 0)) * 1.9f;
                    if (Vector2.Distance(p.Pos, spot) > 0.5f) a.Input.ScriptMove = Vector2.Normalize(spot - p.Pos);
                    else
                    {
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2;
                    }
                    break;
                }
                default:
                {
                    var desired = Clamp(c.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.5f);
                    var d = desired - p.Pos;
                    a.Input.ScriptMove = d.Length() > 0.4f ? Vector2.Normalize(d) : Vector2.Zero;
                    break;
                }
            }
            return false;
        }
    }

    /// <summary>Fires the hookshot until Pip ends up where expected (a bat can get in the way).</summary>
    private static Step HookTo(float facing, Func<PipApp, bool> arrived, string what) => new HookRetry { Facing = facing, Arrived = arrived, What = what };

    private sealed class HookRetry : Step
    {
        public float Facing;
        public Func<PipApp, bool> Arrived;
        public string What;
        private int _tries;
        private int _wait;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var p = P(a);
            if (f == 0) { _tries = 0; _wait = 0; }
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (p.State != Player.St.Normal || p.Hook != null) return false;
            if (Arrived(a)) { t.Log("ok: " + What); return true; }
            if (_wait-- > 0) return false;
            if (_tries >= 8) { t.Fail("Hookshot never got there: " + What); return true; }
            _tries++;
            p.Facing = Facing;
            a.Input.ScriptButtons[(int)Btn.Item] = true;
            _wait = 20;
            return false;
        }
    }

    private static Step Hook(float facing) => new Lambda2(new Step[] { Face(facing), Press(Btn.Item), Until(a => P(a).State == Player.St.Normal && P(a).Hook == null, 120, "hookshot finished"), Wait(5) });

    private static List<Step> Playthrough2()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter2Start("overworld", Maps.NewGameStart, North),
            KeepHeroAlive(true),
            Note("== Elder sends Pip east"),
            Teleport(10.5f, 36.8f, North), Press(Btn.Interact), Wait(10), SkipDialogue(),
            Note("== Melt the ice wall"),
            Teleport(43.6f, 19.9f, East),
            WalkTo(new Vector2(44.6f, 19.9f), 100, 0.1f),
            Press(Btn.Interact), Wait(10), SkipDialogue(),
            Until(a => a.Save.Has("ice_melted"), 400, "ice melted"),
            Shot("q_melted"),
            WalkTo(new Vector2(47.6f, 19.9f), 300, 0.2f),
            Until(a => W(a).Map.Name == "frostpeak", 120, "arrived at Frostpeak"),
            Wait(40),
            Shot("q_frostpeak"),
            Note("== Climb to the temple"),
            Heal(), PathTo(new Vector2(14.5f, 28.5f), 900, 0.4f),
            Heal(), PathTo(new Vector2(36.5f, 26.5f), 1400, 0.4f),
            Heal(), PathTo(new Vector2(36.5f, 11f), 1400, 0.4f),
            Heal(), PathTo(new Vector2(32.5f, 6.5f), 900, 0.4f),
            Heal(), PathTo(new Vector2(22.5f, 4f), 900, 0.3f),
            Shot("q_summit"),
            WalkTo(new Vector2(22.5f, 2.5f), 200, 0.1f),
            Until(a => W(a).Map.Name == "icetemple", 120, "entered the Glacier Temple"),
            Wait(40),
            Shot("q_temple"),

            Note("== Entrance"),
            Fight(),
            Note("== West: slide the block"),
            PathTo(G(1, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 3, 1.5f, 7.5f), 600, 0.15f),
            Teleport(G(0, 3, 2.55f, 7.5f).X, G(0, 3, 2.55f, 7.5f).Y, East),
            Push(new Vector2(1, 0), 1),
            Wait(40),
            Note("block slid east along the ice"),
            Teleport(G(0, 3, 11.5f, 8.6f).X, G(0, 3, 11.5f, 8.6f).Y, North),
            Push(new Vector2(0, -1), 1),
            Wait(40),
            Check(a => a.Save.Has("switch:i_swA"), "block slid onto the switch"),
            Shot("q_slide_done"),
            OpenChest(G(0, 3, 6.5f, 5.6f), North),
            Check(a => a.Save.Keys("icetemple") == 1, "small key A"),

            Note("== Chasm hall: locked door west"),
            PathTo(G(0, 3, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 1f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 8f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_lockA"), "locked door A opened"),
            Note("== Hookshot room"),
            PathTo(G(1, 2, 0.3f, 6f), 300, 0.3f),
            PathTo(G(0, 2, 12f, 6f), 300, 0.3f),
            Wait(20),
            Fight(),
            Wait(30),
            OpenChest(G(0, 2, 8f, 6.6f), North),
            Check(a => a.Save.HasHookshot && a.Save.ActiveItem == "hookshot", "got the hookshot"),
            Shot("q_hookshot"),

            Note("== Ice rink"),
            PathTo(G(0, 2, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 14.5f, 6f), 600, 0.3f),
            PathTo(G(2, 2, 2f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 2, 2f, 6f), 600, 0.3f),
            OpenChest(G(2, 2, 12.5f, 3.6f), North),
            Check(a => a.Save.Keys("icetemple") == 1, "small key B"),

            Note("== Hookshot across the chasm"),
            PathTo(G(2, 2, 1f, 6f), 900, 0.3f),
            PathTo(G(1, 2, 5.5f, 6.5f), 900, 0.1f),
            Hook(North),
            Check(a => P(a).Pos.Y < G(1, 2, 0, 3f).Y, "pulled across the chasm"),
            Shot("q_pulled"),
            PathTo(G(1, 2, 8f, 0.5f), 400, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 400, 0.3f),
            Fight(),

            Note("== Island heart container"),
            PathTo(G(1, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 11.5f, 5.5f), 600, 0.08f),
            Fight(), // the ice bats would otherwise catch the chain mid-flight
            PathTo(G(0, 1, 11.5f, 5.5f), 600, 0.08f),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Life >= 0)) pk.Dead = true; }), // a dropped gem in the way would be reeled in instead
            Hook(West),
            Check(a => P(a).Pos.X < G(0, 1, 6f, 0).X, "pulled onto the island"),
            Fight(),
            OpenChest(G(0, 1, 2.5f, 5.6f), North),
            Check(a => a.Save.MaxHp == 12, "heart container: 6 hearts"),
            PathTo(G(0, 1, 5.5f, 6.5f), 400, 0.08f),
            Hook(East),
            Check(a => P(a).Pos.X > G(0, 1, 10.5f, 0).X, "pulled back from the island"),

            Note("== Big key"),
            PathTo(G(0, 1, 14.5f, 6f), 400, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 400, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3f, 3.5f), 600, 0.2f),
            Teleport(G(2, 1, 3.55f, 3.5f).X, G(2, 1, 3.55f, 3.5f).Y, East),
            Push(new Vector2(1, 0), 1),
            Wait(40),
            Teleport(G(2, 1, 10.5f, 2.45f).X, G(2, 1, 10.5f, 2.45f).Y, South),
            Push(new Vector2(0, 1), 1),
            Wait(40),
            Check(a => a.Save.Has("switch:i_swB"), "big key switch"),
            OpenChest(G(2, 1, 5f, 8.6f), North),
            Check(a => a.Save.HasBigKey("icetemple"), "got the big key"),

            Note("== Shiverclaw"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Scuttle), 300, "crab wakes"),
            Shot("q_crab"),
            new CrabStep(),
            Wait(30),
            Shot("q_crab_down"),
            Check(a => a.Save.Has("crab_defeated"), "Shiverclaw defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(-1.2f, 0); }),
            Wait(90),
            Move(new Vector2(1, 0), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 14, 600, "crab heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Snowheart); if (st != null) P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "snowheart text"),
            Wait(30),
            Shot("q_snowheart"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter two ending"),
            Wait(60 * 16),
            Shot("q_chapter2_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter three begins"),
            Wait(40),
            Shot("q_chapter3_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 3 && SaveData.Read()?.Has("chapter2_done") == true, "chapter three saved"),
        };
        return s;
    }

    // ------------------------------------------------------------------ chapter three
    private static Step Chapter3Start(string map, Vector2 pos, float facing) => Do(a =>
    {
        a.Save = new SaveData
        {
            HasSword = true, HasShield = true, HasBow = true, HasHookshot = true, Arrows = 20, MaxHp = 14, Hp = 14, Gems = 60, Chapter = 3, Equipped = "hookshot",
        };
        foreach (var f in new[] { "got:sunstone", "chapter1_done", "brambles_cut", "visited_ruin", "boss_defeated", "got:snowheart", "chapter2_done", "ice_melted", "crab_defeated" }) a.Save.Set(f);
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    private static Step Equip(string item) => new Lambda2(new Step[] { new SwapStep { Item = item } });

    private sealed class SwapStep : Step
    {
        public string Item;
        public override bool Run(TestRunner t, int f)
        {
            t.App.Input.ScriptButtons[(int)Btn.Swap] = false;
            if (t.App.Save.ActiveItem == Item) return true;
            if (f > 60) { t.Fail("Could not equip " + Item); return true; }
            t.App.Input.ScriptButtons[(int)Btn.Swap] = f % 8 < 2;
            return false;
        }
    }

    /// <summary>Sets a bomb down facing the given way, then walks off to let it blow.</summary>
    private static Step BombAt(float facing, Vector2 retreat) => new Lambda2(new Step[]
    {
        Equip("bombs"), Face(facing), Press(Btn.Item), Wait(4), Move(retreat, 40), Wait(90),
    });

    private static Point? _treeTile;

    private static List<Step> Tour3()
    {
        _treeTile = null;
        return new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", new Vector2(6f, 25.9f), West),
            Wait(40), Shot("t3_west_trail"),
            Do(a => a.Play.WarpTo("cinder", Cinder.EntryPos, West)), Wait(80), Shot("t3_cinder_entry"),
            Teleport(36f, 29.5f, North), Wait(40), Shot("t3_camp"),
            Teleport(30.5f, 23f, North), Wait(40), Shot("t3_bridge"),
            Teleport(14f, 26.5f, West), Wait(40), Shot("t3_lava_island"),
            // hooking in from the north shore lands Pip in the island's top-left tile: it must not be a trap
            Teleport(9.5f, 22.4f, South), Wait(10),
            Hook(South),
            Check(a => P(a).Pos.Y > 24.9f && P(a).Pos.Y < 27f, "hooked onto the lava island"),
            PathTo(new Vector2(12.5f, 25.5f), 300, 0.1f),
            Hook(East),
            Check(a => P(a).Pos.X > 15.5f, "hooked back off the lava island"),
            // a goblin chasing Pip with a charred tree straight in its way must walk round it
            Do(a =>
            {
                var m = W(a).Map;
                bool Clear(int x, int y) => !m.SolidAt(x, y) && !Map.IsHole(m[x, y]);
                for (int y = 12; y < m.H - 4 && _treeTile == null; y++)
                for (int x = 3; x < m.W - 3 && _treeTile == null; x++)
                {
                    if (m[x, y] != Tile.Tree) continue;
                    bool ok = true;
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if ((dx != 0 || dy != 0) && !Clear(x + dx, y + dy)) ok = false;
                    if (ok) _treeTile = new Point(x, y);
                }
                var t = _treeTile.Value;
                foreach (var e in W(a).All<Enemy>()) e.Dead = true;
                P(a).Pos = new Vector2(t.X + 0.5f, t.Y - 1.6f);
                P(a).Facing = South;
                a.Save.Hp = a.Save.MaxHp;
                W(a).Add(new Goblin(new Vector2(t.X + 0.5f, t.Y + 1.5f)) { Fire = true, Facing = MathHelper.Pi });
            }),
            Until(a => W(a).All<Goblin>().Any(g => g.Pos.Y < _treeTile.Value.Y + 0.5f || Vector2.Distance(g.Pos, P(a).Pos) < 1.9f), 360, "goblin walked round the tree"),
            Shot("t3_goblin_round_tree"),
            // bomb pots before the Bomb Bag give ordinary drops, never bombs Pip can't use
            Do(a => { for (int i = 0; i < 30; i++) Pickup.DropRandom(W(a), P(a).Pos + new Vector2(0, 1.5f), ItemKind.Bombs, 1f); }),
            Check(a => !a.Save.HasBombs && !W(a).All<Pickup>().Any(k => k.Kind == ItemKind.Bombs), "no bomb drops before the Bomb Bag"),
            Teleport(21.5f, 5.5f, North), Wait(40), Shot("t3_keep_gate"),
            Do(a => a.Play.WarpTo("emberkeep", Cinder.KeepEntryPos, North)), Wait(90), Shot("t3_keep_entrance"),
            Room(0, 3, 13, 6), Wait(50), Shot("t3_room_0_3_firebars"),
            Room(2, 3, 2, 6), Wait(50), Shot("t3_room_2_3_gauntlet"),
            Room(1, 2), Wait(50), Shot("t3_room_1_2_hub"),
            Room(0, 2, 13.5f, 5.5f), Wait(50), Shot("t3_room_0_2_lava"),
            Room(1, 1), Wait(50), Shot("t3_room_1_1_ante"),
            Room(0, 1, 13, 7), Wait(50), Shot("t3_room_0_1_eye"),
            Room(2, 1, 2, 6), Wait(50), Shot("t3_room_2_1_bigkey"),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 10; }),
            Room(1, 0, 8, 10), Wait(30), Shot("t3_throne"),
            Until(a => a.Play.HasDialogue, 300, "corvin speaks"), Wait(60), Shot("t3_corvin_speech"), SkipDialogue(),
            Until(a => W(a).All<Corvin>().Any(g => g.State == Corvin.S.Cast), 600, "corvin casts"),
            Wait(30), Shot("t3_corvin_cast"),
        };
    }

    /// <summary>Fights Corvin: bat his fireballs back, bomb his shield, sword him while he's down.</summary>
    private sealed class CorvinStep : Step
    {
        public int Timeout = 60 * 240;
        private bool _logged;
        private int _reflects, _bombs;
        private int _retreat;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var c = w.All<Corvin>().FirstOrDefault();
            if (c == null || c.Defeated || c.State == Corvin.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Corvin defeated after {f} frames: {_reflects} swings at fireballs, {_bombs} bombs");
                _logged = true;
                return c == null || c.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Corvin not defeated in time (hp {c.Hp}, state {c.State}, shield {c.Shielded})"); return true; }
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Save.Equipped = "bombs";
            if (a.Save.Bombs < 2) a.Save.Bombs = 5; // the bomb spring would refill these; don't wait for it in the test
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2f, room.Right - 2f), MathHelper.Clamp(v.Y, room.Top + 2.2f, room.Bottom - 2.2f));
            var to = c.Pos - p.Pos;
            float dist = to.Length();

            // 1) a fireball coming our way: face it and swing
            var ball = w.All<EnemyShot>().Where(s => s.Reflectable && !s.Reflected && s.Owner == c).OrderBy(s => Vector2.Distance(s.Pos, p.Pos)).FirstOrDefault();
            if (ball != null && Vector2.Distance(ball.Pos, p.Pos) < 2.0f && p.State == Player.St.Normal)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(ball.Pos - p.Pos);
                a.Input.ScriptButtons[(int)Btn.Sword] = true;
                _reflects++;
                return false;
            }
            if (_retreat > 0)
            {
                _retreat--;
                var away = Clamp(p.Pos - Vector2.Normalize(to + new Vector2(0.001f, 0)) * 3f);
                a.Input.ScriptMove = Vector2.Normalize(away - p.Pos + new Vector2(0.001f, 0));
                return false;
            }
            switch (c.State)
            {
                case Corvin.S.Stunned:
                {
                    var spot = c.Pos + Vector2.Normalize(p.Pos - c.Pos + new Vector2(0.001f, 0)) * 1.1f;
                    if (Vector2.Distance(p.Pos, spot) > 0.4f) a.Input.ScriptMove = Vector2.Normalize(spot - p.Pos);
                    else { a.Input.ScriptMove = Vector2.Zero; p.Facing = Entity.AngleOf(to); a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2; }
                    break;
                }
                case Corvin.S.Chant when c.Shielded:
                {
                    // dash in under the shield orbs' gaps, drop a bomb, run
                    if (dist > 1.6f) a.Input.ScriptMove = Vector2.Normalize(to);
                    else if (p.State == Player.St.Normal && !w.All<Bomb>().Any())
                    {
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _bombs++;
                        _retreat = 50;
                    }
                    break;
                }
                default:
                {
                    var desired = Clamp(c.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.5f);
                    var d = desired - p.Pos;
                    a.Input.ScriptMove = d.Length() > 0.4f ? Vector2.Normalize(d) : Vector2.Zero;
                    break;
                }
            }
            return false;
        }
    }

    private static List<Step> Playthrough3()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", Maps.NewGameStart, North),
            KeepHeroAlive(true),
            Note("== Elder points west"),
            Teleport(10.5f, 36.8f, North), Press(Btn.Interact), Wait(10), SkipDialogue(),
            Note("== West trail to Cinder Peak"),
            Teleport(6f, 25.9f, West),
            Wait(10),
            Check(a => !W(a).All<CrackedWall>().Any(c => c.Pos.X < 5), "rockfall cleared by the quake"),
            WalkTo(new Vector2(0.3f, 25.9f), 300, 0.2f),
            Until(a => W(a).Map.Name == "cinder", 120, "arrived at Cinder Peak"),
            Wait(40),
            Shot("r_cinder"),
            Note("== Climb to Ember Keep"),
            PathTo(new Vector2(30.5f, 23f), 1400, 0.4f),
            PathTo(new Vector2(30.5f, 10.5f), 1400, 0.4f),
            PathTo(new Vector2(21.5f, 6f), 1400, 0.4f),
            PathTo(new Vector2(21.5f, 3.6f), 600, 0.2f),
            WalkTo(new Vector2(21.5f, 2.5f), 200, 0.1f),
            Until(a => W(a).Map.Name == "emberkeep", 120, "entered Ember Keep"),
            Wait(40),
            Shot("r_keep"),

            Note("== Entrance"),
            Fight(),
            Note("== Fire bars: small key A"),
            PathTo(G(1, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 6f), 600, 0.3f),
            Fight(),
            OpenChest(G(0, 3, 12.5f, 3.6f), North),
            Check(a => a.Save.Keys("emberkeep") == 1, "small key A"),
            Note("== Gauntlet: bombs"),
            PathTo(G(0, 3, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.3f),
            Wait(20),
            Fight(),
            Wait(30),
            OpenChest(G(2, 3, 8f, 6.6f), North),
            Check(a => a.Save.HasBombs && a.Save.Bombs == 10 && a.Save.ActiveItem == "bombs", "got the bombs"),
            Shot("r_bombs"),

            Note("== Hub: blast the cracked wall"),
            PathTo(G(2, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 3f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 8f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 8f, 2.0f), 600, 0.1f),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:e_crackN"), "cracked wall blown open"),
            Shot("r_blasted"),
            Note("== Locked door A -> lava lake"),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_lockA"), "locked door A opened"),
            PathTo(G(1, 2, 0.3f, 5.5f), 300, 0.3f),
            PathTo(G(0, 2, 13.5f, 5.5f), 300, 0.08f),
            // the scripted route can't dodge: a fire bat knocking Pip off a stepping stone mid-route
            // sends Pip back to the door, so the bats are cleared first (this room tests the hook route)
            Do(a => { foreach (var b in W(a).All<Bat>().Where(b => W(a).InCurrentRoom(b.Pos))) b.Dead = true; }),
            Equip("hookshot"),
            HookTo(West, a => P(a).Pos.X < G(0, 2, 9.5f, 0).X, "hooked onto the stepping stone"),
            PathTo(G(0, 2, 6.5f, 6.5f), 300, 0.08f),
            HookTo(West, a => P(a).Pos.X < G(0, 2, 3f, 0).X, "hooked onto the island"),
            OpenChest(G(0, 2, 1.5f, 4.6f), North),
            Check(a => a.Save.Keys("emberkeep") == 1, "small key B"),
            PathTo(G(0, 2, 2.5f, 5.5f), 300, 0.08f),
            HookTo(East, a => P(a).Pos.X > G(0, 2, 5.5f, 0).X, "hooked back to the stepping stone"),
            PathTo(G(0, 2, 8.5f, 7.5f), 300, 0.08f),
            HookTo(East, a => P(a).Pos.X > G(0, 2, 12.5f, 0).X, "back across the lava"),

            Note("== Antechamber"),
            PathTo(G(0, 2, 14.5f, 5.5f), 300, 0.3f),
            PathTo(G(1, 2, 8f, 1f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Note("== Blast the west wall -> eye switch"),
            PathTo(G(1, 1, 2.0f, 6f), 600, 0.1f),
            BombAt(West, new Vector2(1, 0)),
            Check(a => a.Save.Has("crack:e_crackW"), "west wall blown open"),
            PathTo(G(1, 1, 1f, 6f), 300, 0.3f),
            PathTo(G(0, 1, 13f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(0, 1, 11.5f, 6.5f), 300, 0.08f),
            Equip("bow"),
            Shoot(North),
            Check(a => a.Save.Has("eye:e_eye"), "eye shut: lava bridge"),
            OpenChest(G(0, 1, 3.5f, 2.6f), North),
            Check(a => a.Save.MaxHp == 16, "heart container: 8 hearts"),

            Note("== Locked door B -> big key"),
            PathTo(G(0, 1, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3.5f, 7.5f), 600, 0.1f),
            PathTo(G(2, 1, 3.55f, 7.5f), 200, 0.05f),
            Push(new Vector2(1, 0), 6),
            PathTo(G(2, 1, 10.5f, 8.5f), 600, 0.1f),
            PathTo(G(2, 1, 10.5f, 8.45f), 200, 0.05f),
            Push(new Vector2(0, -1), 4),
            Wait(30),
            Check(a => a.Save.Has("switch:e_sw"), "big key switch"),
            OpenChest(G(2, 1, 5f, 4.6f), North),
            Check(a => a.Save.HasBigKey("emberkeep"), "got the big key"),

            Note("== Corvin Ashfeather"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => a.Play.HasDialogue || W(a).All<Corvin>().Any(g => g.Awake), 200, "Corvin speaks"),
            SkipDialogue(),
            Until(a => W(a).All<Corvin>().Any(g => g.State == Corvin.S.Float), 300, "Corvin attacks"),
            KeepHeroAlive(false),
            Do(a => a.Save.Hp = a.Save.MaxHp),
            new CorvinStep(),
            KeepHeroAlive(true),
            Wait(30),
            Shot("r_corvin_down"),
            Check(a => a.Save.Has("corvin_defeated"), "Corvin defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(-1.2f, 0); }),
            Wait(90),
            Move(new Vector2(1, 0), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 18, 600, "Corvin's heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Emberstone); if (st != null) P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "emberstone text"),
            Wait(30),
            Shot("r_emberstone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter three ending"),
            Wait(60 * 16),
            Shot("r_chapter3_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter four begins"),
            Wait(40),
            Shot("r_chapter4_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 4 && SaveData.Read()?.Has("chapter3_done") == true, "chapter four saved"),
        };
        return s;
    }

    // ------------------------------------------------------------------ chapter four
    private static Step Chapter4Start(string map, Vector2 pos, float facing, bool fan = false) => Do(a =>
    {
        a.Save = new SaveData
        {
            HasSword = true, HasShield = true, HasBow = true, HasHookshot = true, HasBombs = true, Bombs = 10, Arrows = 20, MaxHp = 18, Hp = 18, Gems = 80, Chapter = 4,
            Equipped = "bombs", HasFan = fan,
        };
        foreach (var f in new[] { "got:sunstone", "chapter1_done", "brambles_cut", "visited_ruin", "boss_defeated", "got:snowheart", "chapter2_done", "ice_melted", "crab_defeated",
            "got:emberstone", "chapter3_done", "visited_emberkeep", "corvin_defeated" }) a.Save.Set(f);
        if (fan) a.Save.Equipped = "fan";
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    /// <summary>A row on the Landing Isle with at least four clear tiles running east to the sky; returns the first sky tile.</summary>
    private static Point EdgeEast(PipApp a)
    {
        var m = W(a).Map;
        for (int y = 33; y <= 39; y++)
        {
            int x = 26;
            while (x < m.W - 1 && m[x, y] != Tile.Sky) x++;
            bool clear = true;
            for (int k = 1; k <= 4; k++) clear &= m[x - k, y] is Tile.Grass or Tile.Path;
            if (clear) return new Point(x, y);
        }
        return new Point(31, 36);
    }

    private static Step Gust(float facing) => new Lambda2(new Step[] { Face(facing), Press(Btn.Item), Wait(30) });


    private static List<Step> GaleTour()
    {
        int hp = 0, gems = 0;
        return new List<Step>
        {
            Wait(45),
            // ride the updraught by the meadow pond up to the isles
            Chapter4Start("overworld", Maps.SkyRoadLanding, North),
            Wait(40), Shot("g_updraught"),
            Move(new Vector2(0, -1), 60),
            Until(a => W(a).Map.Name == "galeisles", 200, "reach the Gale Isles"),
            Wait(60), Shot("g_landing"),
            Check(a => a.Save.Has("visited_isles"), "isles visited"),
            Talk(new Vector2(20.5f, 36.6f), North), Wait(40), Shot("g_bryn"), SkipDialogue(),
            Teleport(24.5f, 23f, North), Wait(40), Shot("g_harvest"),
            Teleport(9f, 23f, West), Wait(40), Shot("g_west"),
            Teleport(40.5f, 23.5f, North), Wait(40), Shot("g_east"),
            Teleport(24.5f, 9.5f, North), Wait(40), Shot("g_spire"),

            // the Gale Fan
            Do(a => { a.Save.HasFan = true; a.Save.Equipped = "fan"; }),
            Teleport(24.5f, 34.5f, North), Wait(10),
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (Vector2.Distance(e.Pos, P(a).Pos) < 9) e.Dead = true; }),
            Do(a => W(a).Add(new Goblin(new Vector2(24.5f, 32.2f)) { Sky = true, Facing = 0 })),
            Wait(10),
            Check(a => W(a).All<Goblin>().Any(g => g.Shielded && Vector2.Distance(g.Pos, P(a).Pos) < 4), "sky goblin carries a kite shield"),
            Face(North), Press(Btn.Item), Wait(8), Shot("g_gust"), Wait(20),
            Check(a => W(a).All<Goblin>().Where(g => Vector2.Distance(g.Pos, P(a).Pos) < 8).All(g => !g.Shielded), "gust tears the shield away"),
            Do(a => { foreach (var g in W(a).All<Goblin>()) if (Vector2.Distance(g.Pos, P(a).Pos) < 8) g.Dead = true; }),

            // blow a slime off the edge of the Landing Isle
            Do(a =>
            {
                var e = EdgeEast(a);
                P(a).Pos = new Vector2(e.X - 3.2f, e.Y + 0.5f);
                P(a).Facing = East;
                W(a).Add(new Slime(new Vector2(e.X - 1.4f, e.Y + 0.5f)) { Sky = true });
            }),
            Wait(4),
            Gust(East),
            Until(a => !W(a).All<Slime>().Any(s => Vector2.Distance(s.Pos, P(a).Pos) < 5), 180, "slime blown off the edge"),
            Shot("g_slime_gone"),

            // and Pip can fall too
            Do(a => { hp = a.Save.Hp; var e = EdgeEast(a); P(a).Pos = new Vector2(e.X - 1.5f, e.Y + 0.5f); P(a).Facing = East; }),
            Move(new Vector2(1, 0), 60), Wait(90), Shot("g_fall"),
            Check(a => a.Save.Hp < hp && W(a).Map.Name == "galeisles" && W(a).Map[(int)P(a).Pos.X, (int)P(a).Pos.Y] != Tile.Sky, "falling off costs a heart and lands Pip back on the isle"),

            // the West Isle pinwheel lowers the islet bridge
            Teleport(7.5f, 26.5f, East), Wait(10), Heal(),
            Check(a => !a.Save.Has("pinwheel:gi_islet") && W(a).Map[7, 29] == Tile.Sky, "islet bridge starts raised"),
            Gust(East), Wait(30),
            Check(a => a.Save.Has("pinwheel:gi_islet") && W(a).Map[7, 29] == Tile.Bridge, "pinwheel lowers the islet bridge"),
            Shot("g_pinwheel_bridge"),
            Do(a => gems = a.Save.Gems),
            WalkTo(new Vector2(7.5f, 32.3f), 300, 0.2f),
            OpenChest(new Vector2(7.5f, 32.4f), South),
            SkipDialogue(),
            Check(a => a.Save.HeartPieces == 1, "islet treasure: a heart piece"),

            // a leaf pile hides a gem
            Do(a => { var m = W(a).Map; var pile = new Point(4, 23); foreach (var d in new[] { new Point(1, 0), new Point(0, 1), new Point(-1, 0), new Point(0, -1) }) if (m[pile.X + d.X, pile.Y + d.Y] is Tile.Grass or Tile.Path && m[pile.X + 2 * d.X, pile.Y + 2 * d.Y] is Tile.Grass or Tile.Path) { P(a).Pos = new Vector2(pile.X + 2 * d.X + 0.5f, pile.Y + 2 * d.Y + 0.5f); P(a).Facing = Entity.AngleOf(new Vector2(-d.X, -d.Y)); break; } }), Wait(5),
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (Vector2.Distance(e.Pos, P(a).Pos) < 8) e.Dead = true; }),
            Press(Btn.Item), Wait(40),
            Check(a => !W(a).All<LeafPile>().Any(l => Vector2.Distance(l.Pos, new Vector2(4.5f, 23.5f)) < 0.5f), "leaf pile blown away"),
            Check(a => W(a).All<Pickup>().Any(p => Vector2.Distance(p.Pos, new Vector2(4.5f, 23.5f)) < 2f), "leaves hid something"),
            Shot("g_leaves"),

            // ride back down
            Teleport(24.5f, 37.6f, South), Wait(5),
            Move(new Vector2(0, 1), 60),
            Until(a => W(a).Map.Name == "overworld", 200, "back down to the meadow"),
            Wait(40), Shot("g_back_down"),
        };
    }

    /// <summary>Fights Stormwing: gust its cyclone away from a safe distance, then sword it while it's grounded.</summary>
    private sealed class StormwingStep : Step
    {
        public int Timeout = 60 * 240;
        private bool _logged;
        private int _gusts, _swings;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var s = w.All<Stormwing>().FirstOrDefault();
            if (s == null || s.Defeated || s.State == Stormwing.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Stormwing defeated after {f} frames: {_gusts} gusts, {_swings} swings");
                _logged = true;
                return s == null || s.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Stormwing not defeated in time (hp {s.Hp}, state {s.State}, cyclone {s.Cycloned})"); return true; }
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Save.Equipped = "fan";
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2.8f, room.Right - 2.8f), MathHelper.Clamp(v.Y, room.Top + 2.2f, room.Bottom - 2.2f));
            var to = s.Pos - p.Pos;
            float dist = to.Length();
            var dir = dist > 0.01f ? to / dist : Vector2.UnitY;
            Vector2 goal;
            if (s.State == Stormwing.S.Stunned)
            {
                goal = s.Pos - dir * 1.3f;
                if (dist < 2.0f)
                {
                    a.Input.ScriptMove = Vector2.Zero;
                    p.Facing = Entity.AngleOf(to);
                    if (f % 14 < 2) { a.Input.ScriptButtons[(int)Btn.Sword] = true; if (f % 14 == 0) _swings++; }
                    return false;
                }
            }
            else if (!s.Awake || s.State == Stormwing.S.Descend) goal = new Vector2(room.Center.X, room.Top + 7.5f);
            else
            {
                goal = Clamp(s.Pos - dir * 4f);
                if (s.Cycloned && dist < 5.6f && dist > 2.4f && p.State == Player.St.Normal && !w.All<Gust>().Any() && f % 10 == 0)
                {
                    a.Input.ScriptMove = Vector2.Zero;
                    p.Facing = Entity.AngleOf(to);
                    a.Input.ScriptButtons[(int)Btn.Item] = true;
                    _gusts++;
                    return false;
                }
            }
            var d = goal - p.Pos;
            var mv = d.LengthSquared() > 0.04f ? Vector2.Normalize(d) : Vector2.Zero;
            if (Map.IsHole(w.TileAt(p.Pos + mv * 0.7f))) mv = Vector2.Zero;
            a.Input.ScriptMove = mv;
            return false;
        }
    }

    private static List<Step> Playthrough4()
    {
        int gems = 0, maxHp = 0;
        return new List<Step>
        {
            Wait(45),
            Chapter4Start("galeisles", Gale.SpireExitPos, North),
            KeepHeroAlive(true),
            Do(a => a.Save.Set("visited_isles")),
            Note("== Into the Windmill Spire"),
            WalkTo(new Vector2(24.5f, 5.3f), 300, 0.2f),
            Until(a => W(a).Map.Name == "windspire", 120, "entered the Windmill Spire"),
            Wait(40),
            Shot("s_entrance"),
            Fight(),

            Note("== Windy bridge: small key A"),
            PathTo(G(1, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 5.3f), 600, 0.2f),
            Wait(20), Shot("s_windy_bridge"),
            WalkTo(G(0, 3, 3.6f, 5.3f), 600, 0.25f),
            Check(a => W(a).CurrentRoom == new Point(0, 3), "crossed the windy bridge"),
            OpenChest(G(0, 3, 3.6f, 5.5f), West),
            Check(a => a.Save.Keys("windspire") == 1, "small key A"),
            WalkTo(G(0, 3, 13.5f, 5.3f), 600, 0.25f),

            Note("== The sky folk's hall: the Gale Fan"),
            PathTo(G(0, 3, 14.5f, 6f), 300, 0.3f),
            PathTo(G(1, 3, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.3f),
            Wait(20),
            Fight(3600),
            Wait(30),
            OpenChest(G(2, 3, 8f, 6.6f), North),
            Check(a => a.Save.HasFan && a.Save.ActiveItem == "fan", "got the Gale Fan"),
            Shot("s_fan"),

            Note("== Hub: gust the gate pinwheel"),
            PathTo(G(2, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 3f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 9.6f), 600, 0.15f),
            Fight(),
            PathTo(G(1, 2, 8f, 9.6f), 600, 0.1f),
            Equip("fan"),
            Gust(North), Wait(30),
            Check(a => a.Save.Has("pinwheel:w_hub"), "hub pinwheel spinning"),
            Shot("s_hub"),

            Note("== Locked door A -> the timed bridge"),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_lockA"), "locked door A opened"),
            PathTo(G(1, 2, 0.3f, 5.5f), 300, 0.3f),
            PathTo(G(0, 2, 13.5f, 5.2f), 300, 0.1f),
            Gust(North), Wait(10),
            Check(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Bridge, "pinwheel lowers the bridge"),
            Shot("s_timed_bridge"),
            WalkTo(G(0, 2, 2.5f, 5.5f), 400, 0.2f),
            OpenChest(G(0, 2, 1.5f, 4.6f), North),
            Check(a => a.Save.Keys("windspire") == 1, "small key B"),
            Until(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Sky, 600, "the bridge winds back up"),
            PathTo(G(0, 2, 2.5f, 7.0f), 300, 0.1f),
            Gust(South), Wait(10),
            Check(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Bridge, "west pinwheel lowers it again"),
            WalkTo(G(0, 2, 13.5f, 5.5f), 400, 0.2f),

            Note("== East room: blow the block across"),
            PathTo(G(0, 2, 14.5f, 5.5f), 300, 0.3f),
            PathTo(G(1, 2, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 2, 2.5f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 2, 4.4f, 5.5f), 600, 0.08f),
            Gust(East), Wait(40),
            Gust(East), Wait(40),
            Check(a => a.Save.Has("switch:w_sw"), "block blown onto the switch"),
            Shot("s_block_switch"),
            Do(a => gems = a.Save.Gems),
            PathTo(G(2, 2, 12.4f, 8.5f), 600, 0.12f),
            OpenChest(G(2, 2, 12.4f, 8.5f), East),
            Check(a => a.Save.Gems > gems, "gem hoard across the chasm"),

            Note("== Antechamber"),
            PathTo(G(2, 2, 1f, 6f), 900, 0.3f),
            PathTo(G(1, 2, 8f, 1f), 900, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Shot("s_antechamber"),

            Note("== Leaf store: heart container"),
            PathTo(G(1, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 13.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(0, 1, 11.5f, 6.6f), 600, 0.08f),
            Gust(South), Wait(10),
            WalkTo(G(0, 1, 11.5f, 8.5f), 200, 0.15f),
            Check(a => a.Save.Has("switch:w_leafsw"), "switch under the leaves"),
            Do(a => maxHp = a.Save.MaxHp),
            OpenChest(G(0, 1, 3.5f, 3.6f), North),
            Check(a => a.Save.MaxHp == maxHp + 2, "heart container"),

            Note("== Locked door B -> twin pinwheels"),
            PathTo(G(0, 1, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(2, 1, 7.5f, 2.5f), 600, 0.08f),
            Gust(West), Gust(East), Wait(20),
            Check(a => a.Save.Has("reveal:w_bigkey"), "both sails turning together"),
            OpenChest(G(2, 1, 8f, 9.6f), North),
            Check(a => a.Save.HasBigKey("windspire"), "got the big key"),

            Note("== Boss door"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.6f), 900, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Shot("s_loft"),
            Until(a => a.Play.HasDialogue || W(a).All<Stormwing>().Any(s => s.Awake), 300, "Stormwing speaks"), Wait(20), Shot("s_stormwing_speech"), SkipDialogue(),
            Until(a => W(a).All<Stormwing>().Any(s => s.State == Stormwing.S.Hover), 600, "Stormwing takes to the air"),
            Wait(60), Shot("s_stormwing"),
            Note("== Stormwing"),
            new StormwingStep(),
            Wait(20), Shot("s_stormwing_down"),
            Check(a => a.Save.Has("stormwing_defeated"), "Stormwing defeated"),
            Do(a => maxHp = a.Save.MaxHp),
            Until(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.HeartContainer), 120, "heart container appears"),
            PathTo(G(1, 0, 3.5f, 9.4f), 600, 0.2f),
            Move(new Vector2(0, -1), 20),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == maxHp + 2, 600, "Stormwing's heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Galestone); if (st != null) P(a).Pos = st.Pos + new Vector2(0, 1.4f); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "galestone text"),
            Wait(30),
            Shot("s_galestone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "final ending"),
            Wait(60 * 16),
            Shot("s_final_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 300, "back to title"),
            Check(a => SaveData.Read()?.Cleared == true && SaveData.Read()?.Has("got:galestone") == true, "game cleared"),
        };
    }

    /// <summary>Puts Pip two clear tiles from a target (a drift, a pinwheel...) and gusts it.</summary>
    private static Step GustAt(Vector2 target) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var m = W(a).Map;
            var t = new Point((int)MathF.Floor(target.X), (int)MathF.Floor(target.Y));
            bool Open(int x, int y) => !Map.IsSolid(m[x, y]) && !Map.IsHole(m[x, y]) && m[x, y] != Tile.Water;
            foreach (var d in new[] { new Point(0, 1), new Point(1, 0), new Point(-1, 0), new Point(0, -1) })
                if (Open(t.X + d.X, t.Y + d.Y) && Open(t.X + 2 * d.X, t.Y + 2 * d.Y))
                {
                    P(a).Pos = new Vector2(t.X + 2 * d.X + 0.5f, t.Y + 2 * d.Y + 0.5f);
                    P(a).Facing = Entity.AngleOf(new Vector2(-d.X, -d.Y));
                    P(a).StopMomentum();
                    break;
                }
            foreach (var e in W(a).All<Enemy>()) if (Vector2.Distance(e.Pos, P(a).Pos) < 8) e.Dead = true;
        }),
        Wait(10),
        Press(Btn.Item),
        Wait(40),
    });

    /// <summary>Walks onto a pickup and waits out its item-get text.</summary>
    private static Step Collect(ItemKind kind, Func<PipApp, bool> got, string what) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var p = W(a).All<Pickup>().Where(k => k.Kind == kind).OrderBy(k => Vector2.Distance(k.Pos, P(a).Pos)).FirstOrDefault();
            if (p != null) { P(a).Pos = p.Pos + new Vector2(0, 0.9f); P(a).Facing = North; }
        }),
        Move(new Vector2(0, -1), 20),
        AdvanceUntil(a => !a.Play.HasDialogue && got(a), 600, what),
    });

    /// <summary>True if a box of this half-size around a point overlaps a solid tile (tiles only: no entities, no room bounds).</summary>
    private static bool TileBlocked(GameWorld w, Vector2 c, float half)
    {
        for (int y = (int)MathF.Floor(c.Y - half); y <= (int)MathF.Floor(c.Y + half); y++)
        for (int x = (int)MathF.Floor(c.X - half); x <= (int)MathF.Floor(c.X + half); x++)
            if (w.Map.SolidAt(x, y)) return true;
        return false;
    }

    /// <summary>Every enemy in every map must start somewhere it can move: not inside a tree, rock, wall or hole.</summary>
    private static List<Step> Spawns()
    {
        var s = new List<Step> { Wait(30), Chapter3Start("overworld", Maps.NewGameStart, North), Wait(20) };
        foreach (var map in new[] { "overworld", "dungeon", "frostpeak", "icetemple", "cinder", "emberkeep", "galeisles", "windspire" })
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(70));
            s.Add(Check(a =>
            {
                var w = W(a);
                var bad = w.All<Enemy>().Where(e => !e.Dead && e is not Golem && e is not Crab && e is not Corvin && e is not Stormwing
                    && (TileBlocked(w, e.Pos, e.Radius) || e is not Bat && Map.IsHole(w.TileAt(e.Pos)))).ToList(); // bats fly over holes
                foreach (var e in bad) Console.WriteLine($"[spawns] {map}: {e.GetType().Name} at {e.Pos} on {w.TileAt(e.Pos)}");
                return bad.Count == 0;
            }, $"no enemy starts stuck in {map}"));
            if (!Maps.IsDungeonMap(map)) continue;
            // nothing solid may stand in an open doorway or on the tile just inside it, where
            // Pip arrives after a room transition
            s.Add(Check(a =>
            {
                var w = W(a);
                var tiles = new List<Point>();
                foreach (var (cx, cy) in RoomBuilder.StandardRooms)
                {
                    int ox = cx * Map.RoomW, oy = cy * Map.RoomH;
                    foreach (var (dx, dy, ix, iy) in new[] { (7, 0, 7, 1), (8, 0, 8, 1), (7, 11, 7, 10), (8, 11, 8, 10), (0, 5, 1, 5), (0, 6, 1, 6), (15, 5, 14, 5), (15, 6, 14, 6) })
                    {
                        if (w.Map.SolidAt(ox + dx, oy + dy)) continue; // no doorway on this side
                        tiles.Add(new Point(ox + dx, oy + dy));
                        tiles.Add(new Point(ox + ix, oy + iy));
                    }
                }
                bool ok = true;
                foreach (var e in w.Entities)
                {
                    if (!e.Solid || e.Dead || e is Enemy || e is Door || e is CrackedWall || e is Player) continue; // doors and cracked walls belong there
                    var h = e.CollHalf;
                    foreach (var t in tiles)
                        if (MathF.Abs(e.Pos.X - (t.X + 0.5f)) < h.X + 0.5f && MathF.Abs(e.Pos.Y - (t.Y + 0.5f)) < h.Y + 0.5f)
                        {
                            Console.WriteLine($"[spawns] {map}: {e.GetType().Name} at {e.Pos} blocks the doorway at {t}");
                            ok = false;
                            break;
                        }
                }
                return ok;
            }, $"no solid object blocks a doorway in {map}"));
        }
        // and if Pip ever does end up on top of something solid, Pip can walk off it
        Vector2 start = Vector2.Zero;
        s.AddRange(new[]
        {
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(70),
            Until(a => P(a).State == Player.St.Normal, 300, "Pip standing in the ruin"),
            Do(a =>
            {
                var w = W(a);
                foreach (var e in w.All<Enemy>()) e.Dead = true;
                bool Open(Vector2 q) => w.TileAt(q) is Tile.Floor or Tile.Carpet;
                // any solid thing in this room with open floor to its south
                var thing = w.Entities.FirstOrDefault(e => e.Solid && !e.Dead && e is not Door && e is not Enemy && e is not Player
                    && w.InCurrentRoom(e.Pos) && Open(e.Pos + new Vector2(0, 1)) && Open(e.Pos + new Vector2(0, 1.6f)));
                if (thing == null) return;
                P(a).Pos = thing.Pos + new Vector2(0.05f, 0.05f);
                start = P(a).Pos;
            }),
            Check(a => start != Vector2.Zero, "found something solid to stand Pip on"),
            Wait(5),
            Move(new Vector2(0, 1), 12),
            Check(a => Vector2.Distance(P(a).Pos, start) > 0.4f, "Pip walks off something solid it was stuck on"),
        });
        return s;
    }

    /// <summary>
    /// No map has a pocket Pip can get into but not out of (see <see cref="TrapSearch"/>), with
    /// every puzzle untouched and again with every puzzle solved (bridges raised, switches held).
    /// </summary>
    private static List<Step> Traps()
    {
        var solved = new[] { "eye:d_eyeBridge", "eye:e_eye", "leaves:fp_drift", "pinwheel:gi_islet", "pinwheel:w_hub", "reveal:d_bow", "reveal:e_bombs",
            "reveal:i_hookshot", "reveal:w_fan", "switch:d_swA", "switch:d_swB", "switch:e_sw", "switch:i_swA", "switch:i_swB", "switch:w_sw", "stormwing_defeated", "got:galestone" };
        var s = new List<Step> { Wait(30) };
        foreach (bool done in new[] { false, true })
        {
            s.Add(Chapter4Start("overworld", Maps.NewGameStart, North, fan: true));
            if (done) s.Add(Do(a => { foreach (var f in solved) a.Save.Set(f); }));
            s.Add(Wait(20));
            foreach (var map in new[] { "overworld", "dungeon", "frostpeak", "icetemple", "cinder", "emberkeep", "galeisles", "windspire" })
            {
                string label = $"{map}{(done ? " (puzzles solved)" : "")}";
                s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
                s.Add(Wait(70));
                s.Add(Check(a =>
                {
                    var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn(map));
                    Console.WriteLine($"[traps] {label}: {TrapSearch.LastStats}");
                    foreach (var t in traps) Console.WriteLine($"[traps] {label}: {t}");
                    return traps.Count == 0;
                }, $"no traps in {label}"));
            }
        }
        return s;
    }

    private static List<Step> Quests4()
    {
        int maxHp = 0;
        return new List<Step>
        {
            Wait(45),
            Chapter4Start("galeisles", new Vector2(20.5f, 36.6f), North, fan: true),
            Do(a => a.Save.HeartPieces = 8),
            Note("== Bryn's Runaway Kite"),
            Talk(new Vector2(20.5f, 36.6f), North),
            Wait(30), Shot("q4_bryn_asks"),
            SkipDialogue(),
            Check(a => a.Save.Has("q:kite:start"), "Bryn's quest started"),
            Do(a => a.Play.WarpTo("overworld", new Vector2(24.5f, 12.8f), North)), Wait(80),
            Check(a => W(a).All<LeafPile>().Count() >= 6, "leaf drifts across the meadow"),
            Teleport(26.5f, 8.5f, North), Wait(30), Shot("q4_hollow_drifts"),
            GustAt(Maps.KiteDrift),
            Check(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.Kite), "the Comet under the leaves"),
            Shot("q4_kite_found"),
            Collect(ItemKind.Kite, a => a.Save.Has("got:kite"), "picked up the Comet"),
            Do(a => a.Play.WarpTo("galeisles", new Vector2(20.5f, 36.6f), North)), Wait(80),
            Do(a => maxHp = a.Save.MaxHp),
            Talk(new Vector2(20.5f, 36.6f), North),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.Has("q:kite:done"), 900, "Bryn's reward"),
            Check(a => a.Save.HeartPieces == 9, "heart piece from Bryn"),

            Note("== The isles' treasure islets"),
            Do(a => a.Save.Set("pinwheel:gi_islet")),
            Do(a => a.Play.WarpTo("galeisles", new Vector2(7.5f, 30.5f), South)), Wait(60),
            OpenChest(new Vector2(7.5f, 32.4f), South),
            Check(a => a.Save.HeartPieces == 10, "heart piece on the pinwheel islet"),
            Teleport(42.5f, 11.5f, North), Wait(10),
            OpenChest(new Vector2(42.5f, 11.4f), North),
            Check(a => a.Save.HeartPieces == 11, "heart piece on the hook islet"),

            Note("== Pell's snowdrift"),
            Do(a => a.Play.WarpTo("frostpeak", new Vector2(11.5f, 29.5f), West)), Wait(80),
            Shot("q4_snowdrift"),
            Talk(new Vector2(12.9f, 32.0f), North), Wait(20), Shot("q4_pell"), SkipDialogue(),
            Do(a => maxHp = a.Save.MaxHp),
            GustAt(Frostpeak.SnowDriftPos),
            Check(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.HeartPiece), "a heart piece under the drift"),
            Collect(ItemKind.HeartPiece, a => a.Save.HeartPieces == 12, "picked up the drift's heart piece"),
            Check(a => a.Save.MaxHp == maxHp + 2, "twelve pieces: a new heart"),

            Note("== Autumn in the meadow"),
            Do(a => { a.Save.Set("got:galestone"); a.Save.Set("stormwing_defeated"); }),
            Do(a => a.Play.WarpTo("overworld", new Vector2(24f, 18f), North)), Wait(80),
            Check(a => W(a).Map.Autumnal && W(a).Map.Props.Any(p => p.Mesh == Models.AutumnTree), "autumn has reached the meadow"),
            Shot("q4_autumn_meadow"),
            Teleport(24f, 36f, North), Wait(30), Shot("q4_autumn_village"),
        };
    }

    // ------------------------------------------------------------------ side quests
    private static Step Talk(Vector2 standAt, float facing) => new Lambda2(new Step[] { Teleport(standAt.X, standAt.Y, facing), Wait(5), Press(Btn.Interact), Wait(10) });

    private static List<Step> SideQuests()
    {
        return new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", Maps.NewGameStart, North),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 20; a.Save.Set("visited_emberkeep"); a.Save.Set("corvin_defeated"); a.Save.Set("got:emberstone"); }),
            KeepHeroAlive(true),
            Do(a => a.Save.Set("heartbase")),
            Note("== Tobbin's lure"),
            Talk(new Vector2(29.7f, 39.5f), East), SkipDialogue(),
            Check(a => a.Save.Has("q:lure:start"), "lure quest started"),
            Teleport(30.5f, 10.6f, North), Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => a.Save.Has("got:lure") && !a.Play.HasDialogue, 300, "picked up the lure"),
            Talk(new Vector2(29.7f, 39.5f), East), AdvanceUntil(a => a.Save.Has("q:lure:done") && !a.Play.HasDialogue, 900, "lure returned"),
            Check(a => a.Save.HeartPieces == 1, "heart piece from Tobbin"),
            Note("== Wren's frost lily (start)"),
            Talk(new Vector2(21.5f, 32.7f), North), SkipDialogue(),
            Check(a => a.Save.Has("q:lily:start"), "lily quest started"),
            Note("== Pond island"),
            Teleport(8.5f, 22.6f, North), Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 20.5f, "hooked onto the pond island"),
            PathTo(new Vector2(9.5f, 17.6f), 200, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_pond") && !a.Play.HasDialogue, 400, "pond heart piece"),
            PathTo(new Vector2(8.5f, 19.5f), 200, 0.1f),
            HookTo(South, a => P(a).Pos.Y > 21.5f, "hooked back to shore"),
            Note("== East woods nook"),
            Teleport(42.5f, 18.4f, North), Wait(5),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:ow_nook"), "nook boulder blown up"),
            PathTo(new Vector2(44.5f, 13.9f), 400, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_nook") && !a.Play.HasDialogue, 400, "nook heart piece"),
            Shot("s_nook"),

            Note("== Frostpeak"),
            Do(a => a.Play.WarpTo("frostpeak", Frostpeak.EntryPos, East)), Wait(80),
            Teleport(36.5f, 30.5f, East),
            PathTo(new Vector2(40.5f, 35.9f), 1500, 0.2f), AdvanceUntil(a => a.Save.Has("got:lily") && !a.Play.HasDialogue, 400, "frost lily"),
            PathTo(new Vector2(31.5f, 20.6f), 1500, 0.3f), Move(new Vector2(0, -1), 20), AdvanceUntil(a => a.Save.Has("got:hp_lake") && !a.Play.HasDialogue, 600, "lake heart piece"),
            Check(a => a.Save.HeartPieces == 4 && a.Save.MaxHp == 16, "four pieces made a heart"),
            Teleport(8.5f, 15.5f, North), Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 12f, "hooked onto the ledge"),
            OpenChest(new Vector2(5.5f, 11.3f), North),
            Check(a => a.Save.Has("got:purse"), "found Pell's purse"),
            PathTo(new Vector2(4.5f, 10.6f), 200, 0.1f),
            HookTo(South, a => P(a).Pos.Y > 15f, "back from the ledge"),
            Talk(new Vector2(12.9f, 31.95f), North), AdvanceUntil(a => a.Save.Has("q:purse:done") && !a.Play.HasDialogue, 900, "purse returned"),
            Check(a => a.Save.HeartPieces == 5, "heart piece from Pell"),

            Note("== Cinder Peak"),
            Do(a => a.Play.WarpTo("cinder", Cinder.EntryPos, West)), Wait(80),
            Teleport(16.5f, 26.5f, West), Equip("hookshot"),
            HookTo(West, a => P(a).Pos.X < 12f, "hooked onto the lava island"),
            OpenChest(new Vector2(11.5f, 26.4f), North),
            Check(a => a.Save.Has("got:pickaxe"), "found Dagny's pickaxe"),
            PathTo(new Vector2(12.5f, 25.5f), 200, 0.1f),
            HookTo(East, a => P(a).Pos.X > 15f, "back from the lava island"),
            Talk(new Vector2(35.3f, 28.7f), East), AdvanceUntil(a => a.Save.Has("q:pick:done") && !a.Play.HasDialogue, 900, "pickaxe returned"),
            Check(a => a.Save.HeartPieces == 6, "heart piece from Dagny"),
            Teleport(9.5f, 7.5f, North),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => Vector2.Distance(e.Pos, P(a).Pos) < 14).ToList()) e.Dead = true; }), // the imps up here would get in the hookshot's way
            HookTo(North, a => P(a).Pos.Y < 6.5f, "hooked onto the summit lava island"),
            PathTo(new Vector2(10.5f, 4.9f), 200, 0.2f), AdvanceUntil(a => a.Save.Has("got:hp_lava") && !a.Play.HasDialogue, 400, "lava heart piece"),
            PathTo(new Vector2(10.5f, 5.5f), 200, 0.1f),
            HookTo(East, a => P(a).Pos.X > 15.5f, "back from the summit island"),
            Teleport(6.5f, 29.3f, South), Wait(5),
            BombAt(South, new Vector2(0, -1)),
            Check(a => a.Save.Has("crack:cp_cave"), "cave boulder blown up"),
            OpenChest(new Vector2(6.5f, 32.4f), South),
            Check(a => a.Save.Has("got:fireopal"), "found the fire opal"),

            Note("== Back to the village"),
            Do(a => a.Play.WarpTo("overworld", Maps.NewGameStart, North)), Wait(80),
            Talk(new Vector2(21.5f, 32.7f), North), AdvanceUntil(a => a.Save.Has("q:lily:done") && !a.Play.HasDialogue, 900, "lily given to Wren"),
            Talk(new Vector2(37.5f, 37.0f), North), AdvanceUntil(a => a.Save.Has("q:opal:done") && !a.Play.HasDialogue, 900, "opal given to Mira"),
            Check(a => a.Save.HeartPieces == 8 && a.Save.MaxHp == 18, "all eight pieces: two extra hearts"),
            Check(a => a.Save.MaxArrows == 50 && a.Save.MaxBombs == 30, "big quiver and bomb bag"),
            Press(Btn.Inventory), Wait(10), Press(Btn.Right), Wait(10),
            Shot("s_quest_log"),
            Press(Btn.Right), Wait(10),
            Shot("s_inventory"),
            Press(Btn.Inventory), Wait(10),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(90),
            Shot("s_minimap"),
        };
    }

    /// <summary>Every sound and track, built the way the game builds them, for the audio checks.</summary>
    private static List<(string name, bool music, float[] data)> _sounds;

    /// <summary>
    /// The audio check. Always runs with real playback at zero volume (even with --mute). First it
    /// builds every sound and track offline and checks the samples: every track exists, nothing is
    /// silent or broken, the music is level and doesn't clip, loops join without a click, and the
    /// stereo is balanced and not too wide. Then it checks live playback: the tracks load in the
    /// background, the title and each map play their music, battle themes cut in while the old
    /// track fades, and asking for a track that doesn't exist is caught.
    /// </summary>
    private static List<Step> AudioCheck()
    {
        static IEnumerable<string> Bad(Func<(string name, bool music, float[] data), string> problem) =>
            _sounds.Select(problem).Where(p => p != null);
        static Step Clean(string what, Func<(string name, bool music, float[] data), string> problem) => Check(a =>
        {
            var bad = Bad(problem).ToList();
            foreach (var b in bad) Console.WriteLine($"[audio] {b}");
            return bad.Count == 0;
        }, what);
        static double Rms(float[] d, int start, int stride)
        {
            double sum = 0;
            for (int i = start; i < d.Length; i += stride) sum += d[i] * d[i];
            return Math.Sqrt(sum / (d.Length / stride));
        }

        var s = new List<Step>
        {
            Do(a => _sounds = Audio.Analyse()),
            Check(a => Audio.Tracks.All(n => _sounds.Any(x => x.music && x.name == n)) && _sounds.Count(x => x.music) == Audio.Tracks.Length,
                "every track in Audio.Tracks is built, and no others"),
            Clean("no sound is empty, silent or broken", x =>
                x.data.Length == 0 ? $"{x.name} is empty"
                : x.data.Any(v => !float.IsFinite(v)) ? $"{x.name} has broken samples"
                : Rms(x.data, 0, 1) < 0.003 ? $"{x.name} is silent (rms {Rms(x.data, 0, 1):0.0000})"
                : null),
            Clean("the music is level and doesn't clip", x =>
            {
                if (!x.music) return null;
                double rms = Rms(x.data, 0, 1), peak = x.data.Max(v => Math.Abs(v));
                return rms is < 0.14 or > 0.2 || peak > 0.95 ? $"{x.name}: rms {rms:0.000}, peak {peak:0.000}" : null;
            }),
            Clean("looping tracks join without a click", x =>
            {
                if (!x.music || x.name == "fanfare") return null;
                var d = x.data;
                for (int ch = 0; ch < 2; ch++)
                {
                    // the jump from the last sample back to the first, against the biggest jump within the track
                    // (a click is a jump that stands out; a good join measures well under a tenth)
                    double seam = Math.Abs(d[ch] - d[d.Length - 2 + ch]), most = 0;
                    for (int i = ch + 2; i < d.Length; i += 2) most = Math.Max(most, Math.Abs(d[i] - d[i - 2]));
                    if (seam > most * 0.25) return $"{x.name}: the loop jumps {seam:0.000} (the biggest step inside is {most:0.000})";
                }
                return null;
            }),
            Clean("the music is in stereo, balanced and not too wide", x =>
            {
                if (!x.music) return null;
                double l = Rms(x.data, 0, 2), r = Rms(x.data, 1, 2), side = 0, mid = 0;
                for (int i = 0; i < x.data.Length; i += 2)
                {
                    side += Math.Pow((x.data[i] - x.data[i + 1]) / 2, 2);
                    mid += Math.Pow((x.data[i] + x.data[i + 1]) / 2, 2);
                }
                double width = Math.Sqrt(side / mid), balance = l / r;
                return width is < 0.08 or > 0.35 || balance is < 0.8 or > 1.25 ? $"{x.name}: width {width:0.000}, left/right {balance:0.00}" : null;
            }),
            Do(a => _sounds = null),

            // live playback
            Until(a => a.Audio.TracksLoaded == Audio.Tracks.Length, 200000, "every track renders and loads in the background"),
            Until(a => a.Audio.CurrentMusic == "title" && a.Audio.MusicPlaying, 60, "the title theme plays"),
        };
        s.AddRange(StartNewGame());
        s.Add(Wait(90));
        s.Add(Check(a => a.Audio.CurrentMusic == "overworld" && a.Audio.MusicPlaying && a.Audio.TracksFading == 0, "the meadow theme plays and the title has faded out"));
        s.Add(Chapter4Start("overworld", Maps.NewGameStart, North));
        foreach (var map in new[] { "dungeon", "frostpeak", "icetemple", "cinder", "emberkeep", "galeisles", "windspire", "overworld" })
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(60));
            s.Add(Check(a => a.Audio.CurrentMusic == W(a).Map.Music && a.Audio.MusicPlaying, $"{map} plays its own music"));
        }
        s.Add(Check(a =>
        {
            var cam = W(a).Camera;
            var c = new Vector2(cam.Target.X, cam.Target.Z);
            var h = cam.GroundHalfSize;
            var (vMid, pMid) = a.Audio.Placement("hit", c);
            var (vLeft, pLeft) = a.Audio.Placement("hit", c - new Vector2(h.X * 0.8f, 0));
            var (vRight, pRight) = a.Audio.Placement("hit", c + new Vector2(h.X * 0.8f, 0));
            var (vFar, pFar) = a.Audio.Placement("hit", c + new Vector2(h.X * 4, 0));
            var (vTune, pTune) = a.Audio.Placement("secret", c - new Vector2(h.X * 0.8f, 0));
            var (vPip, pPip) = a.Audio.Placement("hit", null);
            Console.WriteLine($"[audio] middle {vMid:0.00}/{pMid:0.00}, left {vLeft:0.00}/{pLeft:0.00}, right {vRight:0.00}/{pRight:0.00}, far {vFar:0.00}/{pFar:0.00}");
            return MathF.Abs(pMid) < 0.05f && vMid > 0.95f
                && pLeft < -0.4f && pRight > 0.4f && MathF.Abs(pLeft + pRight) < 0.05f && pFar <= 0.75f
                && vLeft < vMid && vFar < vLeft && vFar >= 0.35f
                && pTune == 0 && vTune == 1 && pPip == 0 && vPip == 1;
        }, "sounds pan by where they are on screen and fade off it; tunes and Pip's own stay in the middle"));
        s.AddRange(new[]
        {
            Do(a => a.Audio.PlayMusic("boss")),
            Check(a => a.Audio.MusicPlaying && a.Audio.TracksFading == 1, "a battle theme starts at once while the old track fades"),
            Wait(40),
            Check(a => a.Audio.CurrentMusic == "boss" && a.Audio.TracksFading == 0, "the old track has faded out"),
            Do(a => a.Audio.PlayMusic("fanfare")),
            Check(a => a.Audio.MusicPlaying, "the fanfare plays"),
            Do(a => a.Audio.StopMusic()),
            Wait(60),
            Check(a => a.Audio.CurrentMusic == null && !a.Audio.MusicPlaying && a.Audio.TracksFading == 0, "stopped music fades away"),
            Do(a => a.Audio.PlayMusic("no-such-track")),
            Check(a => Audio.UnknownRequests.Remove("no-such-track"), "asking for a track that doesn't exist is caught"),
        });
        return s;
    }

    private static int _gemsAtQuit;

    /// <summary>Pause > Quit to title: the pause menu's last item.</summary>
    private static List<Step> QuitToTitle()
    {
        var s = new List<Step> { Press(Btn.Pause), Wait(6) };
        for (int i = 0; i < 7; i++) { s.Add(Press(Btn.Down)); s.Add(Wait(4)); }
        s.Add(Press(Btn.Confirm));
        s.Add(Until(a => a.Scene != a.Play, 120, "back at the title"));
        s.Add(Wait(30));
        return s;
    }

    /// <summary>
    /// Saving: the game saves itself (starting out, changing area, entering a dungeon room, getting an
    /// item), quitting to the title or closing the window keeps progress, a damaged save falls back to
    /// the backup, and a save that fails says so.
    /// </summary>
    private static List<Step> Saving()
    {
        var s = new List<Step> { Wait(30) };
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Check(a => SaveData.Exists(), "starting a game saves it"),

            // a new area
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Until(a => !a.Play.Busy, 200, "in the Sunken Ruin"),
            Check(a => SaveData.Read()?.Map == "dungeon", "entering a new area saves"),

            // a new dungeon room: one room north of the entrance
            Do(a => P(a).Pos += new Vector2(0, -Map.RoomH)),
            Wait(60),
            Check(a =>
            {
                var r = W(a).CurrentRoom;
                return SaveData.Read()?.Has($"room:dungeon:{r.X},{r.Y}") == true;
            }, "entering a dungeon room saves"),

            // an item, once its message closes
            Do(a => a.Play.GiveItem(ItemKind.HeartPiece, true)),
            Wait(20),
            Check(a => SaveData.Read()?.HeartPieces == 0, "not saved while the item's message is up"),
            SkipDialogue(),
            Wait(10),
            Check(a => SaveData.Read()?.HeartPieces == 1, "getting an item saves once its message closes"),

            Do(a => a.Save.Set("test:before_quit")),
        });
        s.AddRange(QuitToTitle());
        s.AddRange(new[]
        {
            Check(a => SaveData.Read()?.Has("test:before_quit") == true, "quitting to the title keeps progress"),

            // closing the window (the same call the game makes on exit)
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && !a.Play.Busy, 200, "continued"),
            Do(a => a.Save.Set("test:before_close")),
            Do(a => a.SaveOnExit()),
            Check(a => SaveData.Read()?.Has("test:before_close") == true, "closing the window keeps progress"),

            // a damaged save: the one before it is the backup
            Do(a => File.WriteAllText(SaveData.SavePath, "{ \"Chapter\": 1, \"Gems\": ")),
            Check(a => SaveData.Read() is { } d && d.Has("test:before_quit") && !d.Has("test:before_close"), "a damaged save falls back to the backup"),
            Check(a => a.Play.SaveGame() && SaveData.Read()?.Has("test:before_close") == true, "saving again mends it"),

            // a save that can't be written says so
            Do(a => Directory.CreateDirectory(SaveData.SavePath + ".tmp")),
            Check(a => !a.Play.SaveGame(), "a save that can't be written reports it"),
            Do(a => { a.Save.Set("test:after_fail"); Directory.Delete(SaveData.SavePath + ".tmp"); }),
            Check(a => SaveData.Read()?.Has("test:before_close") == true && SaveData.Read()?.Has("test:after_fail") == false, "the last good save is untouched"),
        });
        return s;
    }
}
