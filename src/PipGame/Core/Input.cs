using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace PipGame.Core;

public enum Btn
{
    Sword,
    Item,
    Roll,
    Shield,
    Interact,
    Confirm,
    Back,
    Pause,
    Inventory,
    Swap,
    Jump,
    Up,
    Down,
    Left,
    Right,
    Count
}

/// <summary>
/// Keyboard + gamepad input mapped to virtual buttons, through the player's bindings (see
/// <see cref="Bindings"/>). In test mode a script drives the virtual state instead of the real devices.
/// </summary>
public sealed class Input
{
    private readonly bool[] _now = new bool[(int)Btn.Count];
    private readonly bool[] _prev = new bool[(int)Btn.Count];
    public Vector2 Move; // x = east, y = south (screen down)
    public bool Scripted;
    public readonly bool[] ScriptButtons = new bool[(int)Btn.Count];
    public Vector2 ScriptMove;
    public bool UsingGamepad;
    /// <summary>The player's bindings; null means the defaults.</summary>
    public Settings Settings;

    /// <summary>A key newly pressed this frame (its <see cref="Keys"/> name), for the Controls screen.</summary>
    public string CapturedKey;
    /// <summary>A gamepad button newly pressed this frame (its binding name), for the Controls screen.</summary>
    public string CapturedPad;
    /// <summary>True while any key or gamepad button at all is held.</summary>
    public bool AnyHeld;
    private string _injectKey, _injectPad;
    /// <summary>Test hook: report this key or button as newly pressed on the next update.</summary>
    public void Inject(string key = null, string pad = null) { _injectKey = key; _injectPad = pad; }
    /// <summary>Test hook: read this keyboard state instead of the real keyboard (no gamepad), so a check can press real keys through the bindings.</summary>
    public KeyboardState? FakeKeys;

    private readonly HashSet<string> _padHeld = new(), _padPrev = new();
    private readonly HashSet<Keys> _keysPrev = new();
    private readonly Dictionary<string, Keys> _keyCache = new();
    private Vector2 _stick;
    private bool _dUp, _dDown, _dLeft, _dRight, _padConnected;

    public void Update(bool windowActive)
    {
        Array.Copy(_now, _prev, _now.Length);
        CapturedKey = CapturedPad = null;
        if (Scripted)
        {
            Array.Copy(ScriptButtons, _now, _now.Length);
            Move = ScriptMove;
            if (Move.LengthSquared() > 1) Move.Normalize();
            CapturedKey = _injectKey;
            CapturedPad = _injectPad;
            _injectKey = _injectPad = null;
            AnyHeld = false;
            return;
        }

        Array.Clear(_now);
        Move = Vector2.Zero;
        if (!windowActive) return;

        var k = FakeKeys ?? Keyboard.GetState();
        if (FakeKeys == null) ReadPad(); else { _padHeld.Clear(); _padConnected = false; }

        // newly pressed keys and buttons, for remapping
        var keysNow = k.GetPressedKeys();
        foreach (var key in keysNow)
            if (!_keysPrev.Contains(key)) { CapturedKey = key.ToString(); break; }
        _keysPrev.Clear();
        foreach (var key in keysNow) _keysPrev.Add(key);
        foreach (var b in _padHeld)
            if (!_padPrev.Contains(b)) { CapturedPad = b; break; }
        _padPrev.Clear();
        _padPrev.UnionWith(_padHeld);
        AnyHeld = keysNow.Length > 0 || _padHeld.Count > 0;

        Vector2 km = Vector2.Zero;
        if (k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left)) km.X -= 1;
        if (k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right)) km.X += 1;
        if (k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up)) km.Y -= 1;
        if (k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down)) km.Y += 1;

        Vector2 gm = Vector2.Zero;
        if (_padConnected)
        {
            gm = _stick;
            if (gm.Length() < 0.25f) gm = Vector2.Zero;
            if (_dLeft) gm.X = -1;
            if (_dRight) gm.X = 1;
            if (_dUp) gm.Y = -1;
            if (_dDown) gm.Y = 1;
            if (gm != Vector2.Zero || _padHeld.Count > 0)
                UsingGamepad = true;
        }
        if (keysNow.Length > 0) UsingGamepad = false;

        Move = km + gm;
        if (Move.LengthSquared() > 1) Move.Normalize();

        bool Bound(Btn b) => KeyBound(k, b) || PadBound(b);
        // every remappable action is read from its bindings (Jump was once left out of a list here, so O and RT did nothing);
        // Interact and Pause are set again below with their fixed inputs added
        foreach (var b in Bindings.Remappable) Set(b, Bound(b));
        // fixed inputs, so the menus always work whatever the bindings: Enter / A confirm and
        // talk, Esc / B back out, Esc / Start pause
        Set(Btn.Interact, Bound(Btn.Interact) || k.IsKeyDown(Keys.Enter));
        Set(Btn.Confirm, k.IsKeyDown(Keys.Enter) || KeyBound(k, Btn.Interact) || KeyBound(k, Btn.Sword) || _padHeld.Contains("A") || PadBound(Btn.Interact));
        Set(Btn.Back, k.IsKeyDown(Keys.Escape) || k.IsKeyDown(Keys.Back) || _padHeld.Contains("B"));
        Set(Btn.Pause, Bound(Btn.Pause) || k.IsKeyDown(Keys.Escape) || _padHeld.Contains("START"));
        Set(Btn.Up, k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up) || _dUp || _stick.Y < -0.5f);
        Set(Btn.Down, k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down) || _dDown || _stick.Y > 0.5f);
        Set(Btn.Left, k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left) || _dLeft || _stick.X < -0.5f);
        Set(Btn.Right, k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right) || _dRight || _stick.X > 0.5f);
    }

    // ------------------------------------------------------------ bindings
    public List<string> KeysFor(Btn b) => (Settings?.KeyBindings ?? DefaultKeys).TryGetValue(b.ToString(), out var l) ? l : new List<string>();
    public List<string> PadFor(Btn b) => (Settings?.PadBindings ?? DefaultPad).TryGetValue(b.ToString(), out var l) ? l : new List<string>();
    private static readonly Dictionary<string, List<string>> DefaultKeys = Bindings.DefaultKeys(), DefaultPad = Bindings.DefaultPad();

    private bool KeyBound(KeyboardState k, Btn b)
    {
        foreach (var name in KeysFor(b))
        {
            if (!_keyCache.TryGetValue(name, out var key))
                _keyCache[name] = key = Enum.TryParse<Keys>(name, out var parsed) ? parsed : Keys.None;
            if (key != Keys.None && k.IsKeyDown(key)) return true;
        }
        return false;
    }

    private bool PadBound(Btn b)
    {
        if (!_padConnected) return false;
        foreach (var name in PadFor(b))
            if (_padHeld.Contains(name)) return true;
        return false;
    }

    /// <summary>What to press for an action on the device in use: "J" on the keyboard, "X" on a gamepad.</summary>
    public string Label(Btn b) => UsingGamepad ? PadLabel(b) : KeyLabel(b);

    public string KeyLabel(Btn b)
    {
        var l = KeysFor(b);
        if (l.Count > 0) return Bindings.KeyLabel(l[0]);
        return b switch { Btn.Interact => "ENTER", Btn.Pause => "ESC", _ => "-" };
    }

    public string PadLabel(Btn b)
    {
        var l = PadFor(b);
        if (l.Count > 0) return Bindings.PadLabel(l[0]);
        return b switch { Btn.Interact => "A", Btn.Pause => "START", _ => "-" };
    }

    /// <summary>Every key bound to an action, for the controls list ("J, SPACE").</summary>
    public string AllKeyLabels(Btn b)
    {
        var l = KeysFor(b).Select(Bindings.KeyLabel).ToList();
        if (b == Btn.Interact && !KeysFor(b).Contains("Enter")) l.Add("ENTER");
        if (b == Btn.Pause && !KeysFor(b).Contains("Escape")) l.Add("ESC");
        return l.Count > 0 ? string.Join(", ", l) : "-";
    }

    public string AllPadLabels(Btn b)
    {
        var l = PadFor(b).Select(Bindings.PadLabel).ToList();
        if (b == Btn.Pause && !PadFor(b).Contains("START")) l.Add("START");
        return l.Count > 0 ? string.Join(", ", l) : "-";
    }

    /// <summary>Fills in action placeholders ({Sword}, {Item}, ...) with what to press on the device in use.</summary>
    public string Expand(string text)
    {
        if (text == null || !text.Contains('{')) return text;
        foreach (var b in Bindings.Remappable)
            text = text.Replace(Bindings.Token(b), Label(b));
        return text;
    }

    // ------------------------------------------------------------ devices
    /// <summary>Gamepad slot in use (for rumble), or -1 when none or only a raw joystick is connected.</summary>
    public int PadIndex = -1;
    /// <summary>The connected controller's name, for the title screen ("" when there is none).</summary>
    public string PadName = "";
    /// <summary>True when the controller is read as a raw joystick with a guessed button layout.</summary>
    public bool PadRaw;
    /// <summary>The raw joystick button held this frame, or -1 (shown on the title screen to help map buttons).</summary>
    public int RawButtonHeld = -1;

    private static readonly (Buttons button, string name)[] PadNames =
    {
        (Buttons.A, "A"), (Buttons.B, "B"), (Buttons.X, "X"), (Buttons.Y, "Y"),
        (Buttons.LeftShoulder, "LB"), (Buttons.RightShoulder, "RB"), (Buttons.LeftTrigger, "LT"), (Buttons.RightTrigger, "RT"),
        (Buttons.Back, "BACK"), (Buttons.Start, "START"), (Buttons.LeftStick, "LS"), (Buttons.RightStick, "RS"),
    };

    /// <summary>Reads the controller into named buttons (Xbox terms), stick and D-pad.</summary>
    private void ReadPad()
    {
        _padHeld.Clear();
        _stick = Vector2.Zero;
        _dUp = _dDown = _dLeft = _dRight = false;
        _padConnected = false;
        RawButtonHeld = -1;
        // a controller SDL recognises, in whichever slot it landed
        for (int i = 0; i < GamePad.MaximumGamePadCount; i++)
        {
            var g = GamePad.GetState(i);
            if (!g.IsConnected) continue;
            if (PadIndex != i) PadName = "";
            PadIndex = i;
            PadRaw = false;
            if (PadName.Length == 0) PadName = GamePad.GetCapabilities(i).DisplayName ?? "Gamepad";
            _padConnected = true;
            _stick = new Vector2(g.ThumbSticks.Left.X, -g.ThumbSticks.Left.Y);
            foreach (var (button, name) in PadNames)
                if (g.IsButtonDown(button)) _padHeld.Add(name);
            _dUp = g.DPad.Up == ButtonState.Pressed; _dDown = g.DPad.Down == ButtonState.Pressed;
            _dLeft = g.DPad.Left == ButtonState.Pressed; _dRight = g.DPad.Right == ButtonState.Pressed;
            return;
        }
        PadIndex = -1;

        // otherwise any plain joystick (e.g. one Windows lists only as "HID Game Controller")
        for (int i = 0; i <= Math.Max(Joystick.LastConnectedIndex, 0); i++)
        {
            JoystickState j;
            try { j = Joystick.GetState(i); } catch { continue; }
            if (!j.IsConnected) continue;
            if (!PadRaw) PadName = "";
            PadRaw = true;
            if (PadName.Length == 0) PadName = Joystick.GetCapabilities(i).DisplayName ?? "Joystick";
            _padConnected = true;
            if (j.Axes.Length >= 2) _stick = new Vector2(j.Axes[0] / 32768f, j.Axes[1] / 32768f);
            for (int b = 0; b < j.Buttons.Length; b++)
            {
                if (j.Buttons[b] != ButtonState.Pressed) continue;
                if (RawButtonHeld < 0) RawButtonHeld = b;
                _padHeld.Add(Bindings.RawName(b));
            }
            if (j.Hats.Length > 0)
            {
                var h = j.Hats[0];
                _dUp = h.Up == ButtonState.Pressed; _dDown = h.Down == ButtonState.Pressed;
                _dLeft = h.Left == ButtonState.Pressed; _dRight = h.Right == ButtonState.Pressed;
            }
            return;
        }
        PadName = "";
        PadRaw = false;
    }

    private void Set(Btn b, bool v) => _now[(int)b] = v;
    public bool Down(Btn b) => _now[(int)b];
    public bool Pressed(Btn b) => _now[(int)b] && !_prev[(int)b];
    public bool Released(Btn b) => !_now[(int)b] && _prev[(int)b];

    /// <summary>Clears edge state so a press that closed one menu doesn't also act in the next.</summary>
    public void Consume()
    {
        for (int i = 0; i < _now.Length; i++) _prev[i] = _now[i];
    }
}
