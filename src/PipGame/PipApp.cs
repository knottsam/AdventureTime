using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PipGame.Core;
using PipGame.Scenes;
using PipGame.Testing;
using PipGame.World;

namespace PipGame;

public sealed class AppOptions
{
    public string TestScript;
    public string OutDir = "screenshots";
    public bool Mute;
    /// <summary>Audio on but at zero volume (overrides Mute): tests exercise real playback without noise.</summary>
    public bool Silent;
    public bool Windowed = true;
}

public sealed class PipApp : Game
{
    public const int ViewW = 1280, ViewH = 720;

    private readonly GraphicsDeviceManager _gdm;
    private readonly AppOptions _opt;
    public Renderer3D Renderer;
    public Ui Ui;
    public Audio Audio;
    public readonly Input Input = new();
    public SaveData Save = new();
    public PlayScene Play;
    public IScene Scene;
    private SpriteBatch _sb;
    private RenderTarget2D _rt;
    private TestRunner _test;
    private KeyboardState _prevKeys;
    public bool TestMode => _test != null;
    private float _rumble;
    private int _rumbleSlot;

    /// <summary>Shakes the gamepad briefly (if one is connected and the player hasn't turned it off).</summary>
    public void Rumble(float strength, float seconds)
    {
        if (TestMode || !Settings.Rumble) return;
        try
        {
            if (Input.PadIndex >= 0)
            {
                _rumbleSlot = Input.PadIndex;
                GamePad.SetVibration(_rumbleSlot, strength, strength);
                _rumble = seconds;
            }
        }
        catch
        {
            // no vibration support
        }
    }

    public Settings Settings;
    public int Frame;
    public int RenderScale = 1;
    public Matrix UiTransform = Matrix.Identity;

    public PipApp(AppOptions opt)
    {
        _opt = opt;
        // tests run with default settings and never read the player's own (remapped controls, volumes)
        Settings = opt.TestScript != null ? new Settings() : Settings.Load();
        Input.Settings = Settings;
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = ViewW,
            PreferredBackBufferHeight = ViewH,
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferMultiSampling = false,
            SynchronizeWithVerticalRetrace = opt.TestScript == null,
        };
        Window.AllowUserResizing = true;
        Window.Title = "Pip and the Sunken Ruin";
        IsMouseVisible = true;
        if (opt.TestScript != null)
        {
            IsFixedTimeStep = false;
        }
        else
        {
            IsFixedTimeStep = true;
            TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
        }
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    protected override void LoadContent()
    {
        Models.Build();
        Renderer = new Renderer3D(GraphicsDevice);
        Ui = new Ui(GraphicsDevice);
        // the audio test always runs with real playback, silently
        bool silent = _opt.Silent || _opt.TestScript == "audio";
        Audio = new Audio(!_opt.Mute || silent) { Silent = silent };
        Audio.MusicVolume = Settings.MusicVolume;
        Audio.SfxVolume = Settings.SfxVolume;
        _sb = new SpriteBatch(GraphicsDevice);
        // Render at 2x and scale down: smooth, driver-independent anti-aliasing (MSAA render targets
        // are unreliable on some OpenGL drivers). Set PIP_SCALE=1 for weak GPUs.
        RenderScale = _opt.TestScript != null ? 1 : 2;
        if (int.TryParse(Environment.GetEnvironmentVariable("PIP_SCALE"), out var sc) && sc >= 1 && sc <= 3) RenderScale = sc;
        UiTransform = Matrix.CreateScale(RenderScale);
        _rt = new RenderTarget2D(GraphicsDevice, ViewW * RenderScale, ViewH * RenderScale, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        Play = new PlayScene(this);

        if (_opt.TestScript != null)
        {
            Input.Scripted = true;
            _test = new TestRunner(this, _opt.TestScript, _opt.OutDir);
        }
        ShowTitle();
    }

    public void ShowTitle() => Scene = new TitleScene(this);

    public void ShowEnding(int chapter = 6) => Scene = new EndingScene(this, chapter);

    /// <summary>After chapter five's ending, Corvin takes the five stones and the colour drains out of the lands.</summary>
    public void BeginChapter6()
    {
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, false, chapter6Intro: true);
    }

    /// <summary>After chapter four's ending, the rain sets in and the vale floods.</summary>
    public void BeginChapter5()
    {
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, false, chapter5Intro: true);
    }

    /// <summary>After chapter three's ending, the sky road opens above the village.</summary>
    public void BeginChapter4()
    {
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, false, false, false, true);
    }

    public void BeginChapter3()
    {
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, false, false, true);
    }

    /// <summary>After chapter one's ending, play carries on in the village.</summary>
    public void BeginChapter2()
    {
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, false, true);
    }

    /// <summary>Saves the game if one is being played: closing the window shouldn't lose progress.</summary>
    public void SaveOnExit()
    {
        if (Scene == Play) Play.AutoSave();
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        // a test's own ending shouldn't change its save; the saving script calls SaveOnExit itself
        if (_test == null) SaveOnExit();
        base.OnExiting(sender, args);
    }

    public void NewGame()
    {
        Save = new SaveData();
        Scene = Play;
        Play.Begin("overworld", Maps.NewGameStart, Maps.NewGameFacing, true);
    }

    public void ContinueGame(SaveData save)
    {
        Save = save;
        if (Save.Hp <= 0) Save.Hp = Math.Min(Save.MaxHp, 6);
        var map = Array.IndexOf(Maps.All, Save.Map) >= 0 ? Save.Map : "overworld";
        var pos = Save.X >= 0 ? new Vector2(Save.X, Save.Z) : Maps.DefaultSpawn(map);
        Scene = Play;
        Play.Begin(map, pos, Maps.DefaultFacing(map), false);
    }

    protected override void Update(GameTime gameTime)
    {
        Frame++;
        float dt = _test != null ? 1 / 60f : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 0f, 1 / 20f);
        Audio.Update(dt);

        var k = Keyboard.GetState();
        bool alt = k.IsKeyDown(Keys.LeftAlt) || k.IsKeyDown(Keys.RightAlt);
        if ((k.IsKeyDown(Keys.F11) && !_prevKeys.IsKeyDown(Keys.F11)) || (alt && k.IsKeyDown(Keys.Enter) && !_prevKeys.IsKeyDown(Keys.Enter)))
        {
            _gdm.HardwareModeSwitch = false;
            _gdm.ToggleFullScreen();
        }
        _prevKeys = k;

        if (_rumble > 0)
        {
            _rumble -= dt;
            if (_rumble <= 0) try { GamePad.SetVibration(_rumbleSlot, 0, 0); } catch { }
        }

        _test?.BeforeUpdate();
        Input.Update(IsActive || _test != null);
        Scene.Update(dt);
        _test?.AfterUpdate();
        if (_test != null && !_test.WantsFrame) SuppressDraw();
        base.Update(gameTime);
    }

    public int DrawCount;

    protected override void Draw(GameTime gameTime)
    {
        DrawCount++;
        GraphicsDevice.SetRenderTarget(_rt);
        GraphicsDevice.Clear(Color.Black);
        Scene.Draw(_sb, new Point(ViewW, ViewH));
        GraphicsDevice.SetRenderTarget(null);

        _test?.Captured(_rt);

        // letterbox the fixed-size view into the window
        var pp = GraphicsDevice.PresentationParameters;
        float scale = MathF.Min(pp.BackBufferWidth / (float)ViewW, pp.BackBufferHeight / (float)ViewH);
        int w = (int)(ViewW * scale), h = (int)(ViewH * scale);
        GraphicsDevice.Clear(Color.Black);
        _sb.Begin(samplerState: SamplerState.LinearClamp);
        _sb.Draw(_rt, new Rectangle((pp.BackBufferWidth - w) / 2, (pp.BackBufferHeight - h) / 2, w, h), Color.White);
        _sb.End();
        base.Draw(gameTime);
    }
}
