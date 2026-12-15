using Microsoft.Xna.Framework.Input;

namespace PipGame.Core;

/// <summary>
/// Which keys and gamepad buttons do what. Nine actions can be remapped from the Controls
/// screen; a few inputs stay fixed so the menus can always be worked: moving (WASD, arrows,
/// D-pad, stick), confirming (Enter, A), backing out (Esc, B) and pausing (Esc, Start).
/// Gamepad buttons are named Xbox-style (A, B, X, Y, LB, RB, LT, RT, BACK, START, LS, RS).
/// A controller Windows only knows as a plain joystick reports numbered buttons: the first
/// eight are taken in the usual Xbox order, and any further ones are named RAW8, RAW9 and so on.
/// </summary>
public static class Bindings
{
    public static readonly Btn[] Remappable = { Btn.Sword, Btn.Item, Btn.Swap, Btn.Roll, Btn.Jump, Btn.Shield, Btn.Interact, Btn.Inventory, Btn.Pause };

    /// <summary>The placeholder used in game text for an action, e.g. "Press {Sword} to swing."</summary>
    public static string Token(Btn b) => "{" + b + "}";

    public static string ActionName(Btn b) => b switch
    {
        Btn.Sword => "Sword",
        Btn.Item => "Use item",
        Btn.Swap => "Swap item",
        Btn.Roll => "Roll",
        Btn.Jump => "Jump",
        Btn.Shield => "Shield",
        Btn.Interact => "Talk / open",
        Btn.Inventory => "Items",
        Btn.Pause => "Pause",
        _ => b.ToString(),
    };

    public static Dictionary<string, List<string>> DefaultKeys() => new()
    {
        ["Sword"] = new() { "J", "Space" },
        ["Item"] = new() { "K" },
        ["Swap"] = new() { "Q" },
        ["Roll"] = new() { "L", "LeftShift" },
        ["Jump"] = new() { "O" },
        ["Shield"] = new() { "I", "LeftControl" },
        ["Interact"] = new() { "E" },
        ["Inventory"] = new() { "Tab" },
        ["Pause"] = new() { "P" },
    };

    public static Dictionary<string, List<string>> DefaultPad() => new()
    {
        ["Sword"] = new() { "X" },
        ["Item"] = new() { "Y" },
        ["Swap"] = new() { "RB" },
        ["Roll"] = new() { "B" },
        ["Jump"] = new() { "RT" },
        ["Shield"] = new() { "LT", "LB" },
        ["Interact"] = new() { "A" },
        ["Inventory"] = new() { "BACK" },
        ["Pause"] = new() { "START" },
    };

    /// <summary>Keys that can't be bound: they move Pip, confirm or back out of menus, or toggle fullscreen.</summary>
    public static bool Reserved(Keys k) => k is Keys.W or Keys.A or Keys.S or Keys.D or Keys.Up or Keys.Down or Keys.Left or Keys.Right
        or Keys.Escape or Keys.F11 or Keys.Back or Keys.Enter;

    /// <summary>Raw joystick button numbers, in the usual Xbox order.</summary>
    private static readonly string[] RawOrder = { "A", "B", "X", "Y", "LB", "RB", "BACK", "START" };

    public static string RawName(int index) => index < RawOrder.Length ? RawOrder[index] : "RAW" + index;

    public static string KeyLabel(string key) => key switch
    {
        "Space" => "SPACE",
        "LeftShift" or "RightShift" => "SHIFT",
        "LeftControl" or "RightControl" => "CTRL",
        "LeftAlt" or "RightAlt" => "ALT",
        "Enter" => "ENTER",
        "Tab" => "TAB",
        "Escape" => "ESC",
        "OemComma" => ",",
        "OemPeriod" => ".",
        "OemQuestion" => "/",
        "OemSemicolon" => ";",
        "OemQuotes" => "'",
        "OemOpenBrackets" => "[",
        "OemCloseBrackets" => "]",
        "OemMinus" => "-",
        "OemPlus" => "=",
        _ when key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]) => key[1..],
        _ when key.StartsWith("NumPad") => "NUM" + key[6..],
        _ => key.ToUpperInvariant(),
    };

    public static string PadLabel(string pad) => pad.StartsWith("RAW") ? "#" + pad[3..] : pad;

    /// <summary>
    /// Makes <paramref name="input"/> the main key (or button) for an action. Any other action that
    /// used it gives it up; one left with nothing takes the action's old main input instead, so
    /// the two swap. Returns the action that lost it, or null; <paramref name="swapped"/> says whether it took the old input.
    /// </summary>
    public static string Assign(Dictionary<string, List<string>> map, Btn action, string input, out bool swapped)
    {
        swapped = false;
        var mine = map[action.ToString()];
        string old = mine.Count > 0 ? mine[0] : null;
        if (old == input) return null;
        string loser = null;
        foreach (var (name, list) in map)
        {
            if (name == action.ToString() || !list.Remove(input)) continue;
            loser = name;
            if (list.Count == 0 && old != null) { list.Add(old); swapped = true; }
        }
        mine.Remove(input);
        if (mine.Count > 0) mine[0] = input; else mine.Add(input);
        return loser;
    }

    /// <summary>
    /// Fills in any action missing from saved bindings (an older settings file, say). A new action takes its default
    /// inputs from any other action that has one to spare (Jump takes RT from an older file's Shield, which keeps LT
    /// and LB), but never leaves another action with nothing.
    /// </summary>
    public static void Complete(Dictionary<string, List<string>> map, Dictionary<string, List<string>> defaults)
    {
        foreach (var (action, list) in defaults)
        {
            if (map.TryGetValue(action, out var have) && have != null) continue;
            var mine = new List<string>();
            foreach (var input in list)
            {
                var owner = map.FirstOrDefault(kv => kv.Key != action && kv.Value != null && kv.Value.Contains(input));
                if (owner.Key == null) mine.Add(input);
                else if (owner.Value.Count > 1) { owner.Value.Remove(input); mine.Add(input); }
            }
            map[action] = mine;
        }
    }
}
