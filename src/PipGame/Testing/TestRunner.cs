using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;

namespace PipGame.Testing;

/// <summary>
/// Drives the game from a script (fixed 60 fps steps, virtual input) and saves screenshots.
/// Run with: PipAndTheSunkenRuin --test NAME [--out DIR] [--mute]
/// </summary>
public sealed class TestRunner
{
    public static int ExitCode;
    private readonly PipApp _app;
    private readonly string _out;
    private readonly List<Step> _steps;
    private int _idx;
    private int _frames;
    private string _shot;
    private readonly List<string> _failures = new();
    private int _shotCount;

    public abstract class Step
    {
        public abstract bool Run(TestRunner t, int frame); // returns true when finished
    }

    public TestRunner(PipApp app, string name, string outDir)
    {
        _app = app;
        _out = outDir;
        Directory.CreateDirectory(_out);
        // Every run starts with no save. A save left by an earlier run into the same folder would put
        // Continue at the top of the title menu, and the script would carry on that game instead.
        var saveDir = Path.Combine(Path.GetFullPath(_out), "save");
        if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
        Environment.SetEnvironmentVariable("PIP_SAVE_DIR", saveDir);
        _steps = TestScripts.Get(name, this);
        Log($"Running test script '{name}' with {_steps.Count} steps");
    }

    public PipApp App => _app;
    /// <summary>Frames still to draw for a <see cref="Drawn"/> step (test mode otherwise draws only for screenshots).</summary>
    public int DrawFrames;
    public bool WantsFrame => _shot != null || DrawFrames > 0;

    public void Log(string s) => Console.WriteLine($"[test {_app.Frame,6}] {s}");

    public void Fail(string msg)
    {
        _failures.Add(msg);
        Log("FAIL: " + msg);
    }

    public bool KeepAlive;

    public void BeforeUpdate()
    {
        if (KeepAlive && _app.Scene == _app.Play && _app.Play.World != null && _app.Play.World.Player.State != Entities.Player.St.Dead)
            _app.Save.Hp = _app.Save.MaxHp;
        if (_idx >= _steps.Count)
        {
            Finish();
            return;
        }
        var s = _steps[_idx];
        if (s.Run(this, _frames++))
        {
            _idx++;
            _frames = 0;
        }
    }

    public void AfterUpdate() { }

    private bool _finished;

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        if (Core.Audio.UnknownRequests.Count > 0) Fail("music asked for that doesn't exist: " + string.Join(", ", Core.Audio.UnknownRequests));
        Log($"Finished: {_shotCount} screenshots, {_failures.Count} failures");
        foreach (var f in _failures) Log("  - " + f);
        ExitCode = _failures.Count > 0 ? 1 : 0;
        _app.Exit();
    }

    private int _warmup;

    /// <summary>A screenshot has been asked for and not yet saved.</summary>
    public bool ShotPending => _shot != null;

    public void RequestShot(string name)
    {
        _shot = name;
        _warmup = 6; // render a couple of frames first: software GL can hand back a stale read otherwise
    }

    public void Captured(RenderTarget2D rt)
    {
        if (_shot == null) return;
        if (_warmup-- > 0) return;
        var path = Path.Combine(_out, $"{++_shotCount:00}_{_shot}.png");
        using (var fs = File.Create(path)) rt.SaveAsPng(fs, rt.Width, rt.Height);
        var w = _app.Play.World;
        Log($"screenshot {path} (draw #{_app.DrawCount}) scene={_app.Scene.GetType().Name} busy={_app.Play.Busy} room={w?.CurrentRoom} trans={w?.RoomTransition:0.00} p={w?.Player.Pos} st={w?.Player.State} cam={w?.Camera.Target} t={w?.Time:0.00}");
        _shot = null;
    }

    // ------------------------------------------------------------ step helpers
    private sealed class Lambda : Step
    {
        public Func<TestRunner, int, bool> F;
        public override bool Run(TestRunner t, int frame) => F(t, frame);
    }

    public static Step Do(Action<PipApp> a) => new Lambda { F = (t, f) => { a(t._app); return true; } };

    public static Step Wait(int frames) => new Lambda { F = (t, f) => f >= frames };

    /// <summary>Waits, drawing every frame: for checks on what's drawn (HUD fades, banners), since test mode normally draws only for screenshots.</summary>
    public static Step Drawn(int frames) => new Lambda
    {
        F = (t, f) =>
        {
            t.DrawFrames = f < frames ? 2 : 0;
            return f >= frames;
        },
    };

    public static Step Shot(string name) => new Lambda
    {
        F = (t, f) =>
        {
            if (f == 0)
            {
                t.RequestShot(name);
                return false;
            }
            return t._shot == null;
        },
    };

    public static Step Move(Vector2 dir, int frames) => new Lambda
    {
        F = (t, f) =>
        {
            t._app.Input.ScriptMove = f < frames ? dir : Vector2.Zero;
            return f >= frames;
        },
    };

    /// <summary>Walks towards a world position until close (or timeout).</summary>
    public static Step WalkTo(Vector2 target, int timeout = 600, float tolerance = 0.25f)
    {
        string map = null;
        Vector2 last = Vector2.Zero;
        return new Lambda
        {
            F = (t, f) =>
            {
                if (f == 0) map = t._app.Play.World.Map.Name;
                if (t._app.Play.World.Map.Name != map)
                {
                    t._app.Input.ScriptMove = Vector2.Zero;
                    return true; // warped somewhere: stop walking
                }
                var p = t._app.Play.World.Player.Pos;
                if (f > 0 && Vector2.Distance(p, last) > 3f)
                {
                    t._app.Input.ScriptMove = Vector2.Zero;
                    return true; // moved within the map (stairs, a drop): stop walking
                }
                last = p;
            var d = target - p;
            if (d.Length() < tolerance || f >= timeout)
            {
                t._app.Input.ScriptMove = Vector2.Zero;
                if (f >= timeout) t.Fail($"WalkTo {target} timed out at {p}");
                return true;
            }
                t._app.Input.ScriptMove = d.Length() > 0.6f ? Vector2.Normalize(d) : d / 0.6f;
                return false;
            },
        };
    }

    /// <summary>Walks to a position along a breadth-first path over the tile grid.</summary>
    public static Step PathTo(Vector2 target, int timeout = 900, float tolerance = 0.15f)
    {
        string map = null;
        List<Vector2> path = null;
        int wp = 0, replan = 0;
        return new Lambda
        {
            F = (t, f) =>
            {
                var w = t._app.Play.World;
                if (f == 0) { map = w.Map.Name; path = null; }
                if (w.Map.Name != map) { t._app.Input.ScriptMove = Vector2.Zero; return true; }
                if (t._app.Play.HasDialogue) { t._app.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
                t._app.Input.ScriptButtons[(int)Btn.Confirm] = false;
                var p = w.Player.Pos;
                if (path == null || f - replan > 120)
                {
                    path = FindPath(w, p, target);
                    wp = 0;
                    replan = f;
                    if (path == null) { t.Fail($"No path from {p} to {target}"); t._app.Input.ScriptMove = Vector2.Zero; return true; }
                }
                while (wp < path.Count - 1 && Vector2.Distance(p, path[wp]) < 0.2f) wp++;
                var goal = path[wp];
                var d = goal - p;
                if (wp == path.Count - 1 && d.Length() < tolerance || f >= timeout)
                {
                    t._app.Input.ScriptMove = Vector2.Zero;
                    if (f >= timeout) t.Fail($"PathTo {target} timed out at {p} (state {w.Player.State}, wp {wp}/{path.Count}, goal {goal}, move {t._app.Input.ScriptMove})");
                    return true;
                }
                t._app.Input.ScriptMove = d.Length() > 0.5f ? Vector2.Normalize(d) : d / 0.5f;
                return false;
            },
        };
    }

    /// <summary>True if the hero can stand on this tile: not solid, not a hole, no solid prop on it (enemies don't count).</summary>
    internal static bool TileFree(World.GameWorld w, int x, int y)
    {
        var m = w.Map;
        var t = m[x, y];
        bool swim = t == World.Tile.Water && w.Player != null && w.Player.CanSwim;
        if (!swim && (World.Map.IsSolid(t) || World.Map.IsHole(t) || t == World.Tile.Void)) return false;
        var c = new Vector2(x + 0.5f, y + 0.5f);
        foreach (var e in w.Entities)
            if (e.Solid && !e.Dead && e != w.Player)
            {
                var h = e.CollHalf;
                if (MathF.Abs(e.Pos.X - c.X) < h.X + 0.3f && MathF.Abs(e.Pos.Y - c.Y) < h.Y + 0.3f && e is not Entities.Enemy) return false;
            }
        return true;
    }

    /// <summary>True if a straight walk from one point to another crosses only free tiles.</summary>
    internal static bool LineClear(World.GameWorld w, Vector2 from, Vector2 to)
    {
        float len = Vector2.Distance(from, to);
        int n = Math.Max(1, (int)(len / 0.25f));
        for (int i = 1; i <= n; i++)
        {
            var q = Vector2.Lerp(from, to, i / (float)n);
            if (!TileFree(w, (int)q.X, (int)q.Y)) return false;
        }
        return true;
    }

    internal static List<Vector2> FindPath(World.GameWorld w, Vector2 from, Vector2 to)
    {
        var m = w.Map;
        bool Free(int x, int y) => TileFree(w, x, y);
        var start = new Point((int)from.X, (int)from.Y);
        var goal = new Point((int)to.X, (int)to.Y);
        var prev = new Dictionary<Point, Point>();
        var q = new Queue<Point>();
        q.Enqueue(start);
        prev[start] = start;
        var dirs = new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (c == goal) break;
            foreach (var d in dirs)
            {
                var n = new Point(c.X + d.X, c.Y + d.Y);
                if (prev.ContainsKey(n) || !m.In(n.X, n.Y)) continue;
                if (n != goal && !Free(n.X, n.Y)) continue;
                prev[n] = c;
                q.Enqueue(n);
            }
        }
        if (!prev.ContainsKey(goal)) return null;
        var pts = new List<Vector2>();
        for (var c = goal; c != start; c = prev[c]) pts.Add(new Vector2(c.X + 0.5f, c.Y + 0.5f));
        pts.Reverse();
        if (pts.Count > 0) pts.RemoveAt(pts.Count - 1);
        pts.Add(to);
        return pts;
    }

    public static Step Press(Btn b, int hold = 2) => new Lambda
    {
        F = (t, f) =>
        {
            t._app.Input.ScriptButtons[(int)b] = f < hold;
            return f >= hold;
        },
    };

    /// <summary>
    /// Like <see cref="Until"/>, but the timeout is in real seconds rather than frames: for work done
    /// outside the game's frames (the music rendering in the background), since test mode runs frames
    /// as fast as it can and a busy machine slows that work but not the frames.
    /// </summary>
    public static Step UntilSeconds(Func<PipApp, bool> cond, double seconds, string what)
    {
        System.Diagnostics.Stopwatch clock = null;
        return new Lambda
        {
            F = (t, f) =>
            {
                if (f == 0) clock = System.Diagnostics.Stopwatch.StartNew();
                if (cond(t._app)) return true;
                if (clock.Elapsed.TotalSeconds >= seconds)
                {
                    t.Fail("Timed out waiting for: " + what);
                    return true;
                }
                return false;
            },
        };
    }

    public static Step Until(Func<PipApp, bool> cond, int timeout, string what) => new Lambda
    {
        F = (t, f) =>
        {
            if (cond(t._app)) return true;
            if (f >= timeout)
            {
                t.Fail("Timed out waiting for: " + what);
                return true;
            }
            return false;
        },
    };

    public static Step Check(Func<PipApp, bool> cond, string what) => new Lambda
    {
        F = (t, f) =>
        {
            if (!cond(t._app)) t.Fail("Check failed: " + what);
            else t.Log("ok: " + what);
            return true;
        },
    };

    public static Step KeepHeroAlive(bool on) => new Lambda { F = (t, f) => { t.KeepAlive = on; return true; } };

    public static Step Note(string s) => new Lambda { F = (t, f) => { t.Log(s); return true; } };
    public static Step Probe(Func<PipApp, string> s) => new Lambda { F = (t, f) => { t.Log(s(t._app)); return true; } };

    /// <summary>Presses Confirm until no dialogue is showing.</summary>
    public static Step SkipDialogue(int max = 40) => new Lambda
    {
        F = (t, f) =>
        {
            bool busy = t._app.Scene == t._app.Play && t._app.Play.HasDialogue;
            t._app.Input.ScriptButtons[(int)Btn.Confirm] = busy && f % 4 < 2;
            if (!busy && f > 2)
            {
                t._app.Input.ScriptButtons[(int)Btn.Confirm] = false;
                return true;
            }
            if (f > max * 4)
            {
                t.Fail("Dialogue never closed");
                return true;
            }
            return false;
        },
    };
}
