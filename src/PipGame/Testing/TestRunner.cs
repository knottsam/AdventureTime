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
        Environment.SetEnvironmentVariable("PIP_SAVE_DIR", Path.Combine(Path.GetFullPath(_out), "save"));
        _steps = TestScripts.Get(name, this);
        Log($"Running test script '{name}' with {_steps.Count} steps");
    }

    public PipApp App => _app;
    public bool WantsFrame => _shot != null;

    public void Log(string s) => Console.WriteLine($"[test {_app.Frame,6}] {s}");

    public void Fail(string msg)
    {
        _failures.Add(msg);
        Log("FAIL: " + msg);
    }

    public void BeforeUpdate()
    {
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
        Log($"Finished: {_shotCount} screenshots, {_failures.Count} failures");
        foreach (var f in _failures) Log("  - " + f);
        ExitCode = _failures.Count > 0 ? 1 : 0;
        _app.Exit();
    }

    public void RequestShot(string name) => _shot = name;

    public void Captured(RenderTarget2D rt)
    {
        if (_shot == null) return;
        var path = Path.Combine(_out, $"{++_shotCount:00}_{_shot}.png");
        using (var fs = File.Create(path)) rt.SaveAsPng(fs, rt.Width, rt.Height);
        Log("screenshot " + path);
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
    public static Step WalkTo(Vector2 target, int timeout = 600, float tolerance = 0.25f) => new Lambda
    {
        F = (t, f) =>
        {
            var p = t._app.Play.World.Player.Pos;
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

    public static Step Press(Btn b, int hold = 2) => new Lambda
    {
        F = (t, f) =>
        {
            t._app.Input.ScriptButtons[(int)b] = f < hold;
            return f >= hold;
        },
    };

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

    public static Step Note(string s) => new Lambda { F = (t, f) => { t.Log(s); return true; } };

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
