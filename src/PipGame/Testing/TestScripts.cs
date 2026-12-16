using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The test scripts. This file has the list of scripts and the helpers they share; the scripts themselves
/// are in TestScripts.Chapter1 to .Chapter6, .Quests, .Systems, .Vale, .Caves, .Collect, .Farm, .Lodge, .Mine, .Aerie and others.
/// </summary>
public static partial class TestScripts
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
        "play5" => Playthrough5(),
        "play6" => Playthrough6(),
        "quests4" => Quests4(),
        "spawns" => Spawns(),
        "traps" => Traps(),
        "audio" => AudioCheck(),
        "saving" => Saving(),
        "vale" => Vale(),
        "caves" => CavesTour(),
        "collect" => CollectTour(),
        "bigrooms" => BigRooms(),
        "floors" => Floors(),
        "world" => WorldScript(),
        "gallery" => Gallery(),
        "farm" => FarmTour(),
        "lodge" => LodgeTour(),
        "mine" => MineTour(),
        "aerie" => AerieTour(),
        "wing" => SunWingTour(),
        "roots" => RootsTour(),
        "thaw" => ThawTour(),
        "lava" => LavaTour(),
        "loft" => LoftTour(),
        "drowned" => DrownedTour(),
        "mirewood" => MirewoodTour(),
        "story" => StoryTour(),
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

    // ------------------------------------------------------------------ helpers: positions, facing, fights, chests and pushing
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
            if (target is Beetle bt && !bt.IsDizzy && a.Save.HasBow && a.Save.Arrows > 0 && dist > 1.6f && dist < 8f && p.State == Player.St.Normal)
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

    // ------------------------------------------------------------------ helpers for chapter two: starting it, the hookshot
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

    private static Step Hook(float facing) => new Lambda2(new Step[] { Until(a => P(a).State == Player.St.Normal, 120, "ready to fire the hookshot"), Face(facing), Press(Btn.Item), Until(a => P(a).State == Player.St.Normal && P(a).Hook == null, 120, "hookshot finished"), Wait(5) });

    // ------------------------------------------------------------------ helpers for chapter three: starting it, swapping items, bombs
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

    // ------------------------------------------------------------------ helpers for chapter four: starting it, the Gale Fan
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

    private static Step Gust(float facing) => new Lambda2(new Step[] { Face(facing), Press(Btn.Item), Wait(30) });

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
}
