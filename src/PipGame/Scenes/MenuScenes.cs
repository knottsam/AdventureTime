using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Scenes;

public interface IScene
{
    void Update(float dt);
    void Draw(SpriteBatch sb, Point size);
}

/// <summary>Title screen: the village drifts by behind the logo.</summary>
public sealed class TitleScene : IScene
{
    private readonly PipApp _app;
    private readonly GameWorld _world;
    private readonly List<string> _items = new();
    private int _sel;
    private float _t;
    private float _fade = 1;
    private int _fadeDir = -1;
    private Action _after;
    private bool _confirmNew;
    private string _summary;

    public TitleScene(PipApp app)
    {
        _app = app;
        _world = new GameWorld(app) { AllowGrey = false };
        _world.Load(Maps.Build("overworld"), new Vector2(24, 33), 0);
        _world.HidePlayer = true;
        if (SaveData.Exists())
        {
            _items.Add("Continue");
            var sv = SaveData.Read();
            if (sv != null)
            {
                var t = TimeSpan.FromSeconds(sv.PlayTime);
                string where = sv.Cleared ? "Cleared!" : $"Chapter {sv.Chapter}";
                _summary = $"{where}   Hearts {sv.MaxHp / 2}   Gems {sv.Gems}   Found {Completion.Percent(sv)}%   {(int)t.TotalHours}:{t.Minutes:00}";
            }
        }
        _items.Add("New game");
        _items.Add("Quit");
        _app.Audio.PlayMusic("title");
    }

    public void Update(float dt)
    {
        _t += dt;
        float x = 24 + MathF.Sin(_t * 0.07f) * 9;
        _world.CameraOverride = new Vector3(x, 0, 31 + MathF.Sin(_t * 0.05f) * 3);
        _world.Player.Pos = new Vector2(x, 33);
        _world.Update(dt);

        if (_fadeDir != 0)
        {
            _fade += _fadeDir * dt / 0.4f;
            if (_fadeDir == -1 && _fade <= 0) { _fade = 0; _fadeDir = 0; }
            // only a fade-OUT finishing means "go"; the first frame can report zero elapsed time
            if (_fadeDir == 1 && _fade >= 1)
            {
                _fade = 1;
                _fadeDir = 0;
                _after?.Invoke();
                _world.Dispose();
            }
            return;
        }

        var input = _app.Input;
        if (_confirmNew)
        {
            if (input.Pressed(Btn.Left) || input.Pressed(Btn.Right) || input.Pressed(Btn.Up) || input.Pressed(Btn.Down)) { _sel = 1 - _sel; _app.Audio.Play("menu"); }
            if (input.Pressed(Btn.Back)) { _confirmNew = false; _sel = _items.IndexOf("New game"); }
            if (input.Pressed(Btn.Confirm))
            {
                _confirmNew = false;
                if (_sel == 0) StartNew();
                else _sel = _items.IndexOf("New game");
            }
            return;
        }
        if (input.Pressed(Btn.Up)) { _sel = (_sel + _items.Count - 1) % _items.Count; _app.Audio.Play("menu"); }
        if (input.Pressed(Btn.Down)) { _sel = (_sel + 1) % _items.Count; _app.Audio.Play("menu"); }
        if (input.Pressed(Btn.Confirm))
        {
            _app.Audio.Play("select");
            switch (_items[_sel])
            {
                case "Continue":
                    var save = SaveData.Read();
                    if (save == null)
                    {
                        _app.Audio.Play("error");
                        return;
                    }
                    Go(() => _app.ContinueGame(save));
                    break;
                case "New game":
                    if (SaveData.Exists())
                    {
                        _confirmNew = true;
                        _sel = 1;
                    }
                    else StartNew();
                    break;
                case "Quit":
                    _app.Exit();
                    break;
            }
        }
    }

    private void StartNew() => Go(() => _app.NewGame());

    private void Go(Action a)
    {
        _after = a;
        _fadeDir = 1;
    }

    public void Draw(SpriteBatch sb, Point size)
    {
        _app.GraphicsDevice.Clear(_world.Map.ClearColor);
        _world.Draw(_app.Renderer, size.X / (float)size.Y);
        var ui = _app.Ui;
        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend, transformMatrix: _app.UiTransform);
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(30, 20, 50) * 0.25f);

        float bob = MathF.Sin(_t * 2) * 6;
        var c = new Vector2(size.X / 2f, 170 + bob);
        // drop shadow + logo
        ui.Font.DrawCentered(sb, "PIP", c + new Vector2(8, 8), new Color(60, 30, 40) * 0.6f, 18);
        ui.Font.DrawCentered(sb, "PIP", c, new Color(250, 140, 50), 18);
        ui.Font.DrawCentered(sb, "AND THE SUNKEN RUIN", new Vector2(size.X / 2f, 290 + bob * 0.5f), new Color(255, 244, 214), 5);

        var r = new Rectangle(size.X / 2 - 200, 380, 400, 60 + _items.Count * 54);
        ui.DrawPanel(sb, r);
        for (int i = 0; i < _items.Count; i++)
        {
            var col = i == _sel && !_confirmNew ? new Color(240, 128, 46) : new Color(60, 40, 50);
            var pos = new Vector2(size.X / 2f, r.Y + 50 + i * 54);
            ui.Font.DrawCentered(sb, (i == _sel && !_confirmNew ? "> " : "") + _items[i], pos, col, 4);
        }
        if (_summary != null && _items[_sel] == "Continue" && !_confirmNew)
            ui.Font.DrawCentered(sb, _summary, new Vector2(size.X / 2f, r.Bottom + 26), Color.White, 2);
        if (_confirmNew)
        {
            var cr = new Rectangle(size.X / 2 - 330, 300, 660, 190);
            ui.DrawPanel(sb, cr, new Color(255, 236, 214));
            ui.Font.DrawCentered(sb, "Start over? Your saved game\nwill be replaced when you next save.", new Vector2(size.X / 2f, cr.Y + 60), new Color(60, 40, 50), 3);
            string[] opts = { "Yes", "No" };
            for (int i = 0; i < 2; i++)
                ui.Font.DrawCentered(sb, (i == _sel ? "> " : "") + opts[i], new Vector2(size.X / 2f - 90 + i * 180, cr.Bottom - 46), i == _sel ? new Color(240, 128, 46) : new Color(60, 40, 50), 4);
        }
        string hint = _app.Input.UsingGamepad ? "A: select    D-pad: move" : "ENTER / SPACE: select    ARROWS: move";
        ui.Font.DrawCentered(sb, hint, new Vector2(size.X / 2f, size.Y - 40), Color.White * 0.85f, 2);
        var input = _app.Input;
        if (input.PadName.Length > 0)
        {
            string pad = "Controller: " + input.PadName + (input.PadRaw ? " (basic)" : "");
            if (input.PadRaw && input.RawButtonHeld >= 0) pad += $"   button {input.RawButtonHeld}";
            ui.Font.DrawCentered(sb, pad, new Vector2(size.X / 2f, size.Y - 16), Color.White * 0.7f, 2);
        }
        if (_fade > 0) ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), Color.Black * _fade);
        sb.End();
    }
}

/// <summary>The ending: the meadow restored, a few words of epilogue, and the credits.</summary>
public sealed class EndingScene : IScene
{
    private readonly PipApp _app;
    private readonly GameWorld _world;
    private float _t;
    private float _fade = 1;
    private bool _leaving;
    private readonly int _chapter;
    private readonly string[] Lines;

    private static readonly string[] Chapter1 =
    {
        "With the Sunstone returned, warm light spread across Whisperwind Meadow.",
        "The rumbling stopped. The wilted flowers lifted their heads.",
        "But far to the east, on the peaks of Frostpeak, something cold was stirring...",
    };

    private static readonly string[] Chapter2 =
    {
        "With the Snowheart claimed, the bitter frost melted from Frostpeak and the meadow alike.",
        "Old Pell swears the mountain sang the day spring came back.",
        "But from a dead tree on the slopes, a crow in a pointed hat watched Pip go... and smiled.",
    };

    private static readonly string[] Chapter3 =
    {
        "With Corvin Ashfeather's spell broken, Cinder Peak settled into a warm, sleepy glow.",
        "The Sunstone, the Snowheart and the Emberstone were set in Bramblewick's square, and everyone waited for the seasons to turn.",
        "But the old songs speak of four seasons... and high above the village, the wind had begun to howl.",
    };

    private static readonly string[] Chapter4 =
    {
        "With the Galestone set beside the other three, a warm wind swept down from the isles.",
        "The leaves of Whisperwind Meadow turned gold and red, the harvest came in, and Bramblewick held its first autumn fair in years.",
        "But the warm wind brought rain, and the rain did not stop. Far to the south, the brook began to rise...",
    };

    private static readonly string[] Chapter5 =
    {
        "With the Tidestone set beside the other four, the rain eased, and the marsh sank gently back between its banks.",
        "Reedholm dried its doorsteps, and Bramblewick hung lanterns in its square for the first Festival of Five Stones.",
        "But out in the dark beyond the lanterns, a crow in a pointed hat was watching the stones... and smiling.",
    };

    // the last ending: the stones home, the colour back, and the crow sorry
    private static readonly string[] Chapter6 =
    {
        "With the five stones home again, colour flooded back into every land, and the seasons began to turn as they always had.",
        "Bramblewick finished its Festival of Five Stones at last, and this time the crow came too.",
        "Corvin Ashfeather, a good deal smaller and a great deal sorrier, swept Bramblewick's square every morning for a year.",
        "And a small fox with a big sword was the talk of the whole land for years to come.",
    };

    public EndingScene(PipApp app, int chapter = 6)
    {
        _app = app;
        _chapter = chapter;
        Lines = chapter switch { 1 => Chapter1, 2 => Chapter2, 3 => Chapter3, 4 => Chapter4, 5 => Chapter5, _ => Chapter6 };
        _world = new GameWorld(app) { AllowGrey = false };
        _world.Load(Maps.Build("overworld"), Maps.NewGameStart, MathHelper.Pi);
        _world.Map.Sky = new Color(255, 214, 170);
        _world.FreezePlayer = true;
        if (chapter == 6)
        {
            // it begins grey, and the colour comes back while we watch
            _world.Map.Greyed = true;
            _world.Map.GreyAmount = Map.FullGrey;
            _world.RebuildStatic();
        }
        _app.Audio.PlayMusic(chapter == 6 ? "finale" : "title");
    }

    public void Update(float dt)
    {
        _t += dt;
        _world.CameraOverride = new Vector3(16.5f + MathF.Sin(_t * 0.2f) * 1.5f, 0, 38.6f);
        _world.Player.Pos = new Vector2(16.5f, 40.4f);
        _world.Update(dt);
        _world.Player.Facing = 0;
        if (_chapter == 6) BringColourBack();
        if (_fade > 0 && !_leaving) _fade = MathF.Max(0, _fade - dt / 1.2f);
        if (_leaving)
        {
            _fade += dt / 0.6f;
            if (_fade >= 1)
            {
                _world.Dispose();
                if (_chapter == 1) _app.BeginChapter2();
                else if (_chapter == 2) _app.BeginChapter3();
                else if (_chapter == 3) _app.BeginChapter4();
                else if (_chapter == 4) _app.BeginChapter5();
                else if (_chapter == 5) _app.BeginChapter6();
                else _app.ShowTitle();
            }
            return;
        }
        if (_t > PanelAt + 2.5f && _app.Input.Pressed(Btn.Confirm)) _leaving = true;
    }

    /// <summary>When the lines start, and when the panel comes up: later in the last ending, which first brings the colour back.</summary>
    private float LinesAt => _chapter == 6 ? ColourEnd + 1f : 1.5f;
    private float PanelAt => LinesAt + Lines.Length * 3.2f + 1.4f;
    private const float ColourStart = 1.6f, ColourEnd = 5.0f;
    /// <summary>Whether the colour has all come back (for the tests).</summary>
    public bool ColourBack => !_world.Map.Greyed;

    private void BringColourBack()
    {
        var m = _world.Map;
        if (!m.Greyed || _t < ColourStart) return;
        if (m.GreyAmount >= Map.FullGrey) _app.Audio.Play("secret");
        // in steps, since every step redraws the land
        float k = MathHelper.Clamp((_t - ColourStart) / (ColourEnd - ColourStart), 0, 1);
        float level = MathF.Ceiling((1 - k) * 10) / 10f * Map.FullGrey;
        if (level < m.GreyAmount - 0.001f)
        {
            m.GreyAmount = level;
            if (level <= 0) { m.Greyed = false; m.GreyAmount = Map.FullGrey; }
            _world.RebuildStatic();
        }
        // sparkles of every season drifting up over the village
        var cam = _world.CameraOverride ?? Vector3.Zero;
        for (int i = 0; i < 3; i++)
        {
            var c = Vault.Colour((Season)(_world.Rng.Next(4) + 1));
            var at = new Vector3(cam.X + ((float)_world.Rng.NextDouble() - 0.5f) * 18, 0.2f, cam.Z + ((float)_world.Rng.NextDouble() - 0.5f) * 10);
            _world.Burst(at, c, 1, 1.5f, 0.08f, true);
        }
    }

    public void Draw(SpriteBatch sb, Point size)
    {
        _app.GraphicsDevice.Clear(_world.Map.Sky);
        _world.Draw(_app.Renderer, size.X / (float)size.Y);
        var ui = _app.Ui;
        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend, transformMatrix: _app.UiTransform);
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(255, 230, 180) * 0.18f);
        for (int i = 0; i < Lines.Length; i++)
        {
            float a = MathHelper.Clamp((_t - LinesAt - i * 3.2f) / 1.2f, 0, 1) * MathHelper.Clamp((PanelAt - _t) / 1f, 0, 1);
            if (a <= 0) continue;
            var text = ui.Font.Wrap(Lines[i], 3, 1000);
            var pos = new Vector2(size.X / 2f, 90 + i * 90);
            ui.Font.DrawCentered(sb, text, pos, Color.White * a, 3);
        }
        float ca = MathHelper.Clamp((_t - PanelAt) / 1.5f, 0, 1);
        if (ca > 0)
        {
            var r = new Rectangle(size.X / 2 - 330, 40, 660, 240);
            ui.DrawPanel(sb, r, new Color(255, 246, 224, (int)(235 * ca)), new Color(60, 40, 50) * ca);
            ui.Font.DrawCentered(sb, _chapter == 1 ? "CHAPTER ONE COMPLETE" : _chapter == 2 ? "CHAPTER TWO COMPLETE" : _chapter == 3 ? "CHAPTER THREE COMPLETE" : _chapter == 4 ? "CHAPTER FOUR COMPLETE" : _chapter == 5 ? "CHAPTER FIVE COMPLETE" : "THE END", new Vector2(size.X / 2f, r.Y + 44), new Color(240, 128, 46) * ca, _chapter < 6 ? 4 : 5);
            var played = TimeSpan.FromSeconds(_app.Save.PlayTime);
            ui.Font.DrawCentered(sb, $"Gems {_app.Save.Gems}   Hearts {_app.Save.MaxHp / 2}   Time {(int)played.TotalHours}:{played.Minutes:00}:{played.Seconds:00}",
                new Vector2(size.X / 2f, r.Y + 100), new Color(60, 40, 50) * ca, 3);
            var credit = _chapter == 1 ? "Your journey continues in chapter two:\nFrostpeak and the Glacier Temple.\nThe south road to Mossbrook Vale is open too." : _chapter == 2 ? "Chapter three awaits:\nCinder Peak and Ember Keep." : _chapter == 3 ? "Chapter four awaits:\nthe Gale Isles and the Windmill Spire." : _chapter == 4 ? "Chapter five awaits:\nthe flooded vale and the Mirewood Sanctum." : _chapter == 5 ? "The final chapter awaits:\nthe Vault of Seasons." : "Pip and the Sunken Ruin. Made with MonoGame:\nevery model, sound and note built in code.";
            ui.Font.DrawCentered(sb, credit, new Vector2(size.X / 2f, r.Y + 160), new Color(100, 68, 84) * ca, 2);
            if (_t > PanelAt + 2.5f && (int)(_t * 2) % 2 == 0)
                ui.Font.DrawCentered(sb, (_app.Input.UsingGamepad ? "Press A" : "Press ENTER") + (_chapter < 6 ? " to continue" : ""), new Vector2(size.X / 2f, r.Bottom - 22), new Color(240, 128, 46) * ca, 2);
        }
        if (_fade > 0) ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), (_leaving ? Color.Black : Color.White) * _fade);
        sb.End();
    }
}
