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
    Up,
    Down,
    Left,
    Right,
    Count
}

/// <summary>
/// Keyboard + gamepad input mapped to virtual buttons. In test mode a script drives the
/// virtual state instead of the real devices.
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

    public void Update(bool windowActive)
    {
        Array.Copy(_now, _prev, _now.Length);
        if (Scripted)
        {
            Array.Copy(ScriptButtons, _now, _now.Length);
            Move = ScriptMove;
            if (Move.LengthSquared() > 1) Move.Normalize();
            return;
        }

        Array.Clear(_now);
        Move = Vector2.Zero;
        if (!windowActive) return;

        var k = Keyboard.GetState();
        var p = ReadPad();

        Vector2 km = Vector2.Zero;
        if (k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left)) km.X -= 1;
        if (k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right)) km.X += 1;
        if (k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up)) km.Y -= 1;
        if (k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down)) km.Y += 1;

        Vector2 gm = Vector2.Zero;
        if (p.Connected)
        {
            gm = p.Stick;
            if (gm.Length() < 0.25f) gm = Vector2.Zero;
            if (p.Left) gm.X = -1;
            if (p.Right) gm.X = 1;
            if (p.Up) gm.Y = -1;
            if (p.Down) gm.Y = 1;
            if (gm != Vector2.Zero || p.A || p.X || p.Start)
                UsingGamepad = true;
        }
        if (k.GetPressedKeyCount() > 0) UsingGamepad = false;

        Move = km + gm;
        if (Move.LengthSquared() > 1) Move.Normalize();

        Set(Btn.Sword, k.IsKeyDown(Keys.J) || k.IsKeyDown(Keys.Space) || p.X);
        Set(Btn.Item, k.IsKeyDown(Keys.K) || p.Y);
        Set(Btn.Roll, k.IsKeyDown(Keys.L) || k.IsKeyDown(Keys.LeftShift) || p.B);
        Set(Btn.Shield, k.IsKeyDown(Keys.I) || k.IsKeyDown(Keys.LeftControl) || p.LT || p.RT || p.LB);
        Set(Btn.Interact, k.IsKeyDown(Keys.E) || k.IsKeyDown(Keys.Enter) || p.A);
        Set(Btn.Confirm, k.IsKeyDown(Keys.Enter) || k.IsKeyDown(Keys.E) || k.IsKeyDown(Keys.Space) || k.IsKeyDown(Keys.J) || p.A);
        Set(Btn.Back, k.IsKeyDown(Keys.Escape) || k.IsKeyDown(Keys.Back) || p.B);
        Set(Btn.Pause, k.IsKeyDown(Keys.Escape) || k.IsKeyDown(Keys.P) || p.Start);
        Set(Btn.Inventory, k.IsKeyDown(Keys.Tab) || p.Back);
        Set(Btn.Swap, k.IsKeyDown(Keys.Q) || p.RB);
        Set(Btn.Up, k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up) || p.Up || p.Stick.Y < -0.5f);
        Set(Btn.Down, k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down) || p.Down || p.Stick.Y > 0.5f);
        Set(Btn.Left, k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left) || p.Left || p.Stick.X < -0.5f);
        Set(Btn.Right, k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right) || p.Right || p.Stick.X > 0.5f);
    }

    /// <summary>One controller's state in Xbox terms, whichever way it was read.</summary>
    private struct Pad
    {
        public bool Connected;
        public Vector2 Stick; // x = east, y = south
        public bool A, B, X, Y, LB, RB, LT, RT, Back, Start, Up, Down, Left, Right;
    }

    /// <summary>Gamepad slot in use (for rumble), or -1 when none or only a raw joystick is connected.</summary>
    public int PadIndex = -1;
    /// <summary>The connected controller's name, for the title screen ("" when there is none).</summary>
    public string PadName = "";
    /// <summary>True when the controller is read as a raw joystick with a guessed button layout.</summary>
    public bool PadRaw;
    /// <summary>The raw joystick button held this frame, or -1 (shown on the title screen to help map buttons).</summary>
    public int RawButtonHeld = -1;

    // Raw joysticks have no standard layout. These indices follow the common Xbox-style order;
    // the title screen shows the number of a held button so the guess can be checked.
    private const int RawA = 0, RawB = 1, RawX = 2, RawY = 3, RawLB = 4, RawRB = 5, RawBack = 6, RawStart = 7;

    private Pad ReadPad()
    {
        var p = new Pad();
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
            p.Connected = true;
            p.Stick = new Vector2(g.ThumbSticks.Left.X, -g.ThumbSticks.Left.Y);
            p.A = g.IsButtonDown(Buttons.A); p.B = g.IsButtonDown(Buttons.B);
            p.X = g.IsButtonDown(Buttons.X); p.Y = g.IsButtonDown(Buttons.Y);
            p.LB = g.IsButtonDown(Buttons.LeftShoulder); p.RB = g.IsButtonDown(Buttons.RightShoulder);
            p.LT = g.IsButtonDown(Buttons.LeftTrigger); p.RT = g.IsButtonDown(Buttons.RightTrigger);
            p.Back = g.IsButtonDown(Buttons.Back); p.Start = g.IsButtonDown(Buttons.Start);
            p.Up = g.DPad.Up == ButtonState.Pressed; p.Down = g.DPad.Down == ButtonState.Pressed;
            p.Left = g.DPad.Left == ButtonState.Pressed; p.Right = g.DPad.Right == ButtonState.Pressed;
            return p;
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
            p.Connected = true;
            if (j.Axes.Length >= 2) p.Stick = new Vector2(j.Axes[0] / 32768f, j.Axes[1] / 32768f);
            bool RawDown(int b) => b < j.Buttons.Length && j.Buttons[b] == ButtonState.Pressed;
            for (int b = 0; b < j.Buttons.Length; b++)
                if (j.Buttons[b] == ButtonState.Pressed) { RawButtonHeld = b; break; }
            p.A = RawDown(RawA); p.B = RawDown(RawB); p.X = RawDown(RawX); p.Y = RawDown(RawY);
            p.LB = RawDown(RawLB); p.RB = RawDown(RawRB); p.Back = RawDown(RawBack); p.Start = RawDown(RawStart);
            if (j.Hats.Length > 0)
            {
                var h = j.Hats[0];
                p.Up = h.Up == ButtonState.Pressed; p.Down = h.Down == ButtonState.Pressed;
                p.Left = h.Left == ButtonState.Pressed; p.Right = h.Right == ButtonState.Pressed;
            }
            return p;
        }
        PadName = "";
        PadRaw = false;
        return p;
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
