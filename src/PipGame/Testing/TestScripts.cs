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
        _ => Smoke(),
    };

    private static GameWorld W(PipApp a) => a.Play.World;
    private static Player P(PipApp a) => a.Play.World.Player;

    private static Step Teleport(float x, float z, float facing = MathHelper.Pi) => Do(a =>
    {
        P(a).Pos = new Vector2(x, z);
        P(a).Facing = facing;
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
        var s = new List<Step> { Wait(30), Shot("title") };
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
            WalkTo(new Vector2(16.5f, 36.2f)),
            WalkTo(new Vector2(11.5f, 36.2f)),
            WalkTo(new Vector2(10.6f, 36.6f)),
            Move(new Vector2(0, -1), 6),
            Press(Btn.Interact),
            Wait(30),
            Shot("elder_talk"),
            SkipDialogue(),
            Until(a => a.Play.HasDialogue, 60, "item get text"),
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
                t.Fail($"Could not clear room {w.CurrentRoom}: {string.Join(", ", foes.Select(e => e.GetType().Name))} left");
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
                a.Input.ScriptMove = d.LengthSquared() > 0.0001f ? Vector2.Normalize(d) : Vector2.Zero;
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

    private sealed class PushStep : Step
    {
        public Vector2 Dir;
        public int Times;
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
            if (_b.Pushes - _start >= Times && f > 30)
            {
                t.App.Input.ScriptMove = Vector2.Zero;
                return f > 60 + (_b.Pushes - _start) * 0; // let the last slide finish
            }
            if (f > 60 * 3 * Times + 120)
            {
                t.Fail($"Push block stuck after {_b.Pushes - _start}/{Times} pushes at {_b.Pos}");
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
            Check(a => a.Save.SmallKeys == 1, "got small key A"),

            Note("== West hall + locked door"),
            PathTo(G(2, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 3, 8f, 2.2f), 600, 0.1f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_lockA"), "locked door A opened"),
            Check(a => a.Save.SmallKeys == 0, "key used"),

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
            Check(a => a.Save.SmallKeys == 1, "got small key B"),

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
            Check(a => a.Save.BigKey, "got the big key"),

            Note("== Heart room push puzzle"),
            PathTo(G(2, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 13f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 1, 9f, 5.5f), 600, 0.1f),
            PathTo(G(0, 1, 8.45f, 6.5f), 600, 0.08f),
            Push(new Vector2(-1, 0), 4),
            PathTo(G(0, 1, 4.5f, 7.5f), 600, 0.1f),
            PathTo(G(0, 1, 3.5f, 7.45f), 600, 0.08f),
            Push(new Vector2(0, -1), 3),
            Wait(30),
            Check(a => a.Save.Has("switch:d_swB"), "heart room switch"),
            OpenChest(G(0, 1, 11.5f, 4.6f), North),
            Check(a => a.Save.MaxHp == 8, "heart container: 4 hearts"),

            Note("== Boss"),
            PathTo(G(0, 1, 14f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 2f), 600, 0.1f),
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
            Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 10, 600, "boss heart container"),
            Check(a => a.Save.MaxHp == 10, "boss heart: 5 hearts"),
            Shot("p_after_heart"),
            Do(a => { var st = W(a).All<Pickup>().First(k => k.Kind == ItemKind.Sunstone); P(a).Pos = st.Pos + new Vector2(0, 2f); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue, 60, "sunstone text"),
            Wait(30),
            Shot("p_sunstone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "ending"),
            Wait(60 * 16),
            Shot("p_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 200, "back to title"),
            Wait(60),
            Shot("p_title_continue"),
            Check(a => SaveData.Read()?.Cleared == true, "save marked as cleared"),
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
            // quit to title and continue
            Press(Btn.Pause), Wait(6),
            Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 200, "title"),
            Wait(50),
            Shot("m_title_continue"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play, 200, "continued"),
            Wait(40),
            Check(a => a.Save.HasBow && a.Save.Gems == 37, "loaded the saved game"),
            Shot("m_continued"),
        });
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
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Wait(80),
            Move(new Vector2(0, -1), 120),
            Until(a => W(a).RoomTransition > 0, 200, "room transition"),
            Wait(12),
            Shot("a_transition"),
            Wait(60),
            Room(1, 0, 8, 10),
            Do(a => a.Save.Hp = 20),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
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
}
