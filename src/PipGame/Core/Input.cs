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
        var g = GamePad.GetState(PlayerIndex.One);

        Vector2 km = Vector2.Zero;
        if (k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left)) km.X -= 1;
        if (k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right)) km.X += 1;
        if (k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up)) km.Y -= 1;
        if (k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down)) km.Y += 1;

        Vector2 gm = Vector2.Zero;
        if (g.IsConnected)
        {
            gm = new Vector2(g.ThumbSticks.Left.X, -g.ThumbSticks.Left.Y);
            if (gm.Length() < 0.25f) gm = Vector2.Zero;
            if (g.DPad.Left == ButtonState.Pressed) gm.X = -1;
            if (g.DPad.Right == ButtonState.Pressed) gm.X = 1;
            if (g.DPad.Up == ButtonState.Pressed) gm.Y = -1;
            if (g.DPad.Down == ButtonState.Pressed) gm.Y = 1;
            if (gm != Vector2.Zero || g.Buttons.A == ButtonState.Pressed || g.Buttons.X == ButtonState.Pressed || g.Buttons.Start == ButtonState.Pressed)
                UsingGamepad = true;
        }
        if (k.GetPressedKeyCount() > 0) UsingGamepad = false;

        Move = km + gm;
        if (Move.LengthSquared() > 1) Move.Normalize();

        bool G(Buttons b) => g.IsConnected && g.IsButtonDown(b);
        Set(Btn.Sword, k.IsKeyDown(Keys.J) || k.IsKeyDown(Keys.Space) || G(Buttons.X));
        Set(Btn.Item, k.IsKeyDown(Keys.K) || G(Buttons.Y));
        Set(Btn.Roll, k.IsKeyDown(Keys.L) || k.IsKeyDown(Keys.LeftShift) || G(Buttons.B));
        Set(Btn.Shield, k.IsKeyDown(Keys.I) || k.IsKeyDown(Keys.LeftControl) || G(Buttons.LeftTrigger) || G(Buttons.RightTrigger) || G(Buttons.LeftShoulder));
        Set(Btn.Interact, k.IsKeyDown(Keys.E) || k.IsKeyDown(Keys.Enter) || G(Buttons.A));
        Set(Btn.Confirm, k.IsKeyDown(Keys.Enter) || k.IsKeyDown(Keys.E) || k.IsKeyDown(Keys.Space) || k.IsKeyDown(Keys.J) || G(Buttons.A));
        Set(Btn.Back, k.IsKeyDown(Keys.Escape) || k.IsKeyDown(Keys.Back) || G(Buttons.B));
        Set(Btn.Pause, k.IsKeyDown(Keys.Escape) || k.IsKeyDown(Keys.P) || G(Buttons.Start));
        Set(Btn.Inventory, k.IsKeyDown(Keys.Tab) || G(Buttons.Back));
        Set(Btn.Swap, k.IsKeyDown(Keys.Q) || G(Buttons.RightShoulder));
        Set(Btn.Up, k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up) || G(Buttons.DPadUp) || (g.IsConnected && g.ThumbSticks.Left.Y > 0.5f));
        Set(Btn.Down, k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down) || G(Buttons.DPadDown) || (g.IsConnected && g.ThumbSticks.Left.Y < -0.5f));
        Set(Btn.Left, k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left) || G(Buttons.DPadLeft) || (g.IsConnected && g.ThumbSticks.Left.X < -0.5f));
        Set(Btn.Right, k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right) || G(Buttons.DPadRight) || (g.IsConnected && g.ThumbSticks.Left.X > 0.5f));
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
