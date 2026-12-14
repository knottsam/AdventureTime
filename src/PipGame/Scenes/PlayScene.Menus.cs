using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>The play scene's overlays: pause menu, Controls screen, inventory and quest log, and game over.</summary>
public sealed partial class PlayScene
{
    private int _invPage;
    private int _charmSel; // the charm picked on the pack's charms page

    private static readonly string[] PauseItems = { "Resume", "Save game", "Music volume", "Sound volume", "Rumble", "Controls", "Return to entrance", "Quit to title" };

    // ------------------------------------------------------------ controls screen
    private int _ctrlSel;
    private bool _capturing, _captureArmed;
    private float _captureTime;
    private string _ctrlNote = "";
    private int CtrlRows => Bindings.Remappable.Length + 1; // the actions, then "Reset to defaults"

    private void OpenControls()
    {
        _overlay = Overlay.Controls;
        _ctrlSel = 0;
        _capturing = false;
        _ctrlNote = "";
        In.Consume();
    }

    private void UpdateControls()
    {
        if (_capturing)
        {
            _captureTime += 1 / 60f;
            // wait for every key to be let go first, so the press that started this isn't taken
            if (!_captureArmed) { _captureArmed = !In.AnyHeld; return; }
            var action = Bindings.Remappable[_ctrlSel];
            string key = In.CapturedKey, pad = In.CapturedPad;
            if (key == "Escape" || pad == "START" || _captureTime > 8)
            {
                _capturing = false;
                _ctrlNote = "Cancelled.";
                _app.Audio.Play("menu");
                In.Consume();
                return;
            }
            if (key != null)
            {
                if (!Enum.TryParse<Microsoft.Xna.Framework.Input.Keys>(key, out var k) || Bindings.Reserved(k))
                {
                    _ctrlNote = Bindings.KeyLabel(key) + " is kept for moving and menus. Try another.";
                    _app.Audio.Play("menu");
                    return;
                }
                Finish(Bindings.Assign(_app.Settings.KeyBindings, action, key, out bool sk), sk, Bindings.KeyLabel(key));
            }
            else if (pad != null)
                Finish(Bindings.Assign(_app.Settings.PadBindings, action, pad, out bool sp), sp, Bindings.PadLabel(pad));
            return;

            void Finish(string loser, bool swapped, string label)
            {
                _capturing = false;
                _ctrlNote = Bindings.ActionName(action) + ": " + label
                    + (loser != null ? (swapped ? "  (swapped with " : "  (taken from ") + Bindings.ActionName(Enum.Parse<Btn>(loser)) + ")" : "");
                _app.Settings.Write();
                _app.Audio.Play("select");
                In.Consume();
            }
        }

        if (In.Pressed(Btn.Up)) { _ctrlSel = (_ctrlSel + CtrlRows - 1) % CtrlRows; _app.Audio.Play("menu"); }
        if (In.Pressed(Btn.Down)) { _ctrlSel = (_ctrlSel + 1) % CtrlRows; _app.Audio.Play("menu"); }
        if (In.Pressed(Btn.Back) || In.Pressed(Btn.Pause))
        {
            _overlay = Overlay.Pause;
            _app.Audio.Play("menu");
            In.Consume();
            return;
        }
        if (!In.Pressed(Btn.Confirm)) return;
        if (_ctrlSel == Bindings.Remappable.Length)
        {
            _app.Settings.ResetBindings();
            _app.Settings.Write();
            _ctrlNote = "Back to the usual controls.";
            _app.Audio.Play("select");
            return;
        }
        _capturing = true;
        _captureArmed = false;
        _captureTime = 0;
        _ctrlNote = "";
        _app.Audio.Play("select");
    }

    private void DrawControls(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 440, size.Y / 2 - 320, 880, 640);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var hi = new Color(240, 128, 46);
        var soft = new Color(100, 68, 84);
        ui.Font.DrawCentered(sb, "CONTROLS", new Vector2(size.X / 2f, r.Y + 46), hi, 5);
        int c1 = r.X + 80, c2 = r.X + 380, c3 = r.X + 640;
        ui.Font.Draw(sb, "KEYBOARD", new Vector2(c2, r.Y + 90), soft, 2, false);
        ui.Font.Draw(sb, "GAMEPAD", new Vector2(c3, r.Y + 90), soft, 2, false);
        for (int i = 0; i < CtrlRows; i++)
        {
            bool sel = i == _ctrlSel;
            var c = sel ? hi : ink;
            var pos = new Vector2(c1, r.Y + 120 + i * 44 + (i == Bindings.Remappable.Length ? 12 : 0));
            if (sel) ui.Font.Draw(sb, ">", pos - new Vector2(30, 0), c, 3, false);
            if (i == Bindings.Remappable.Length)
            {
                ui.Font.Draw(sb, "Reset to defaults", pos, c, 3, false);
                continue;
            }
            var b = Bindings.Remappable[i];
            ui.Font.Draw(sb, Bindings.ActionName(b), pos, c, 3, false);
            if (sel && _capturing)
            {
                ui.Font.Draw(sb, "press a key or button...", new Vector2(c2, pos.Y + 4), hi, 2, false);
                continue;
            }
            ui.Font.Draw(sb, In.AllKeyLabels(b), new Vector2(c2, pos.Y + 4), c, 2, false);
            ui.Font.Draw(sb, In.AllPadLabels(b), new Vector2(c3, pos.Y + 4), c, 2, false);
        }
        string hint = _capturing
            ? "Press the new key or button for " + Bindings.ActionName(Bindings.Remappable[_ctrlSel]) + ".  ESC / START: cancel"
            : (In.UsingGamepad ? "A: change    B" : "ENTER: change    ESC") + ": back";
        if (_ctrlNote.Length > 0) ui.Font.DrawCentered(sb, _ctrlNote, new Vector2(size.X / 2f, r.Bottom - 96), hi, 2);
        ui.Font.DrawCentered(sb, hint, new Vector2(size.X / 2f, r.Bottom - 66), ink, 2);
        ui.Font.DrawCentered(sb, "Always: move WASD / arrows / stick, ENTER / A confirm, ESC / B back", new Vector2(size.X / 2f, r.Bottom - 36), soft, 2);
    }
    private bool _confirmReturn; // "Return to entrance" was pressed once: a second press goes

    private void UpdatePause()
    {
        int before = _menuSel;
        if (In.Pressed(Btn.Up)) { _menuSel = (_menuSel + PauseItems.Length - 1) % PauseItems.Length; _app.Audio.Play("menu"); }
        if (In.Pressed(Btn.Down)) { _menuSel = (_menuSel + 1) % PauseItems.Length; _app.Audio.Play("menu"); }
        if (_menuSel != before) _confirmReturn = false;
        if (In.Pressed(Btn.Back) || In.Pressed(Btn.Pause))
        {
            _overlay = Overlay.None;
            _app.Audio.Play("pause");
            In.Consume();
            return;
        }
        bool left = In.Pressed(Btn.Left), right = In.Pressed(Btn.Right);
        if (_menuSel is 2 or 3 && (left || right || In.Pressed(Btn.Confirm)))
        {
            float[] levels = { 0f, 0.25f, 0.55f, 0.8f, 1f };
            float cur = _menuSel == 2 ? _app.Audio.MusicVolume : _app.Audio.SfxVolume;
            int i = Array.FindIndex(levels, l => MathF.Abs(l - cur) < 0.01f);
            if (i < 0) i = 2;
            i = left ? Math.Max(0, i - 1) : (i + 1) % levels.Length;
            if (_menuSel == 2)
            {
                _app.Audio.SetMusicVolume(levels[i]);
                _app.Settings.MusicVolume = levels[i];
            }
            else
            {
                _app.Audio.SfxVolume = levels[i];
                _app.Settings.SfxVolume = levels[i];
            }
            _app.Settings.Write();
            _app.Audio.Play("menu");
            return;
        }
        if (_menuSel == 4 && (left || right || In.Pressed(Btn.Confirm)))
        {
            _app.Settings.Rumble = !_app.Settings.Rumble;
            _app.Settings.Write();
            _app.Audio.Play("menu");
            if (_app.Settings.Rumble) _app.Rumble(0.5f, 0.15f);
            return;
        }
        if (!In.Pressed(Btn.Confirm)) return;
        _app.Audio.Play("select");
        switch (_menuSel)
        {
            case 0:
                _overlay = Overlay.None;
                In.Consume();
                break;
            case 1:
                bool saved = SaveGame();
                _overlay = Overlay.None;
                In.Consume();
                Toast(saved ? "Game saved!" : "Couldn't save the game!");
                _app.Audio.Play(saved ? "save" : "error");
                break;
            case 5:
                OpenControls();
                break;
            case 6:
                if (!_confirmReturn) { _confirmReturn = true; break; }
                _confirmReturn = false;
                _overlay = Overlay.None;
                ReturnToEntrance();
                break;
            case 7:
                _overlay = Overlay.None;
                AutoSave();
                StartFade(() => _app.ShowTitle());
                break;
        }
    }

    private void UpdateGameOver()
    {
        if (In.Pressed(Btn.Up) || In.Pressed(Btn.Down)) { _menuSel = 1 - _menuSel; _app.Audio.Play("menu"); }
        if (!In.Pressed(Btn.Confirm)) return;
        _app.Audio.Play("select");
        if (_menuSel == 0)
        {
            _overlay = Overlay.None;
            StartFade(() =>
            {
                S.Hp = Math.Min(S.MaxHp, 6);
                var map = World.Map.Name;
                LoadMap(map, Maps.RespawnPos(map, S), Maps.DefaultFacing(map));
            });
        }
        else
        {
            _overlay = Overlay.None;
            S.Hp = Math.Min(S.MaxHp, 6);
            SaveGame();
            StartFade(() => _app.ShowTitle());
        }
    }

    private void DrawPause(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.55f);
        var r = new Rectangle(size.X / 2 - 250, size.Y / 2 - 300, 500, 600);
        ui.DrawPanel(sb, r);
        ui.Font.DrawCentered(sb, "PAUSED", new Vector2(size.X / 2f, r.Y + 50), new Color(240, 128, 46), 5);
        string Bars(float v) => v <= 0 ? "OFF" : new string('#', Math.Max(1, (int)MathF.Round(v / 0.2f)));
        for (int i = 0; i < PauseItems.Length; i++)
        {
            string label = PauseItems[i];
            if (i == 2) label += ": " + Bars(_app.Audio.MusicVolume);
            if (i == 3) label += ": " + Bars(_app.Audio.SfxVolume);
            if (i == 4) label += ": " + (_app.Settings.Rumble ? "ON" : "OFF");
            if (i == 6 && _confirmReturn) label = "Sure? Press again";
            var c = i == _menuSel ? new Color(240, 128, 46) : new Color(60, 40, 50);
            var pos = new Vector2(r.X + 80, r.Y + 110 + i * 56);
            if (i == _menuSel) ui.Font.Draw(sb, ">", pos - new Vector2(30, 0), c, 3, false);
            ui.Font.Draw(sb, label, pos, c, 3, false);
        }
        ui.Font.DrawCentered(sb, In.Label(Btn.Inventory) + ": items & controls", new Vector2(size.X / 2f, r.Bottom - 36), new Color(100, 68, 84), 2);
    }

    /// <summary>The pack's pages in the order Left and Right step through them (charms only once Pip has one).</summary>
    private string[] PackPageList => S.AnyCharm ? new[] { "items", "map", "quests", "charms", "controls" } : new[] { "items", "map", "quests", "controls" };

    private static string PackPageTitle(string page) => page switch
    {
        "items" => "ITEMS",
        "map" => "MAP",
        "quests" => "SIDE QUESTS",
        "charms" => "CHARMS",
        _ => "CONTROLS",
    };

    /// <summary>The footer naming the pages either side of this one.</summary>
    private string PackPageHint()
    {
        var pages = PackPageList;
        int n = pages.Length, i = _invPage % n;
        return $"< LEFT: {PackPageTitle(pages[(i + n - 1) % n])}    RIGHT: {PackPageTitle(pages[(i + 1) % n])} >";
    }

    private void DrawInventory(SpriteBatch sb, Point size)
    {
        switch (PackPageList[_invPage % PackPageList.Length])
        {
            case "map": DrawMapPage(sb, size); return;
            case "quests": DrawQuests(sb, size); return;
            case "charms": DrawCharms(sb, size); return;
            case "controls": DrawPackControls(sb, size); return;
        }
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var soft = new Color(100, 68, 84);
        var accent = new Color(240, 128, 46);
        ui.Font.DrawCentered(sb, "PIP'S PACK", new Vector2(r.X + 280, r.Y + 46), accent, 4);

        void Row(int x, ref int y, Texture2D icon, string name, string detail, bool have)
        {
            var c = have ? Color.White : Color.Black * 0.25f;
            // whole-pixel scaling keeps the pixel art crisp: the small icons about three times, the detailed item icons twice
            int k = Math.Max(1, (int)MathF.Round(40f / Math.Max(icon.Width, icon.Height)));
            int iw = icon.Width * k, ih = icon.Height * k;
            sb.Draw(icon, new Rectangle(x + 20 - iw / 2, y + 20 - ih / 2, iw, ih), c);
            ui.Font.Draw(sb, have ? name : "???", new Vector2(x + 56, y + 2), have ? ink : ink * 0.4f, 3, false);
            if (have && detail.Length > 0) ui.Font.Draw(sb, detail, new Vector2(x + 56, y + 28), soft, 2, false);
            y += 54;
        }

        // left column: Pip's gear
        int lx = r.X + 44, y = r.Y + 88;
        Row(lx, ref y, S.HasBlade ? ui.BladeIcon : ui.SwordIcon, S.HasBlade ? "Ember Blade" : "Rowan's Sword", (S.HasBlade ? "Hits harder. " : "") + "Slash with " + In.AllKeyLabels(Btn.Sword) + " (" + In.AllPadLabels(Btn.Sword) + ")", S.HasSword);
        Row(lx, ref y, ui.ShieldIcon, "Wooden Shield", "Hold " + In.AllKeyLabels(Btn.Shield) + " (" + In.AllPadLabels(Btn.Shield) + ")", S.HasShield);
        Row(lx, ref y, ui.BowIcon, "Bow", $"Arrows {S.Arrows}/{S.MaxArrows}" + (S.ActiveItem == "bow" ? "  (equipped)" : ""), S.HasBow);
        Row(lx, ref y, ui.HookIcon, "Hookshot", "Reel to posts, grab foes" + (S.ActiveItem == "hookshot" ? "  (equipped)" : ""), S.HasHookshot);
        Row(lx, ref y, ui.BombIcon, "Bombs", $"{S.Bombs}/{S.MaxBombs}. Blast cracked walls" + (S.ActiveItem == "bombs" ? "  (equipped)" : ""), S.HasBombs);
        Row(lx, ref y, ui.FanIcon, "Gale Fan", "Gust foes, pinwheels, leaves" + (S.ActiveItem == "fan" ? "  (equipped)" : ""), S.HasFan);
        Row(lx, ref y, ui.FeatherIcon, "Jump Feather", "Hop over a one-tile gap" + (S.ActiveItem == "feather" ? "  (equipped)" : ""), S.HasFeather);
        Row(lx, ref y, ui.FlippersIcon, "Flippers", "Swim in deep water", S.HasFlippers);

        // right column: the goal, keys, the stones and the counts
        int rx = r.X + 590;
        ui.Rect(sb, new Rectangle(rx - 30, r.Y + 30, 3, r.Height - 60), ink * 0.3f);
        ui.Font.Draw(sb, "GOAL", new Vector2(rx, r.Y + 34), accent, 3, false);
        ui.Font.Draw(sb, ui.Font.Wrap(QuestHint(), 2, 470), new Vector2(rx, r.Y + 70), ink, 2, false);
        string here = World.Map.IsDungeon ? World.Map.Name : null;
        int keys = here != null ? S.Keys(here) : S.KeyRing.Values.Sum();
        bool anyBig = here != null ? S.HasBigKey(here) : S.HasBigKey("dungeon") || S.HasBigKey("icetemple") || S.HasBigKey("emberkeep") || S.HasBigKey("windspire") || S.HasBigKey("sanctum") || S.HasBigKey("vault");
        int ry = r.Y + 196;
        Row(rx, ref ry, ui.KeyIcon, "Small Keys", here != null ? $"Holding {keys} for this place" : $"Holding {keys}", keys > 0 || S.Flags.Any(f => f.StartsWith("door:")));
        Row(rx, ref ry, ui.BigKeyIcon, "Big Key", "Opens a guardian's door", anyBig);
        // the five stones share a row: an icon for each, dim until it's safe
        var stones = new[] { (ui.SunIcon, "got:sunstone"), (ui.SnowIcon, "got:snowheart"), (ui.EmberIcon, "got:emberstone"), (ui.GaleIcon, "got:galestone"), (ui.TideIcon, "got:tidestone") };
        for (int i = 0; i < stones.Length; i++)
        {
            var (icon, flag) = stones[i];
            sb.Draw(icon, new Rectangle(rx + i * 36, ry + 4, 32, 32 * icon.Height / icon.Width), StoneSafe(i, flag) ? Color.White : Color.Black * 0.25f);
        }
        int safe = stones.Select((st, i) => StoneSafe(i, st.Item2)).Count(x => x);
        bool stolen = Vault.ColourGone(S);
        ui.Font.Draw(sb, safe > 0 || stolen ? "The Stones" : "???", new Vector2(rx + 192, ry + 2), safe > 0 || stolen ? ink : ink * 0.4f, 3, false);
        if (stolen) ui.Font.Draw(sb, $"{safe} of 5 taken back", new Vector2(rx + 192, ry + 28), soft, 2, false);
        else if (safe > 0) ui.Font.Draw(sb, $"{safe} of 5 safe", new Vector2(rx + 192, ry + 28), soft, 2, false);
        ui.Font.Draw(sb, $"Gems: {S.Gems}    Hearts: {S.MaxHp / 2}", new Vector2(rx, r.Bottom - (S.Shells > 0 ? 100 : 72)), ink, 3, false);
        if (S.Shells > 0) ui.Font.Draw(sb, $"Glimmer Shells: {S.Shells} of {PipGame.World.Shells.Total}", new Vector2(rx, r.Bottom - 72), ink, 3, false);
        ui.Font.DrawCentered(sb, PackPageHint(), new Vector2(r.Center.X, r.Bottom - 22), soft, 2);
    }

    /// <summary>The pack's controls page: every action with its keys and buttons, as bound now.</summary>
    private void DrawPackControls(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var soft = new Color(100, 68, 84);
        var accent = new Color(240, 128, 46);
        ui.Font.DrawCentered(sb, "CONTROLS", new Vector2(r.Center.X, r.Y + 46), accent, 4);

        int c1 = r.X + 120, c2 = r.X + 440, c3 = r.X + 780, y = r.Y + 96;
        ui.Font.Draw(sb, "ACTION", new Vector2(c1, y), accent, 2, false);
        ui.Font.Draw(sb, "KEYBOARD", new Vector2(c2, y), accent, 2, false);
        ui.Font.Draw(sb, "GAMEPAD", new Vector2(c3, y), accent, 2, false);
        y += 30;
        var rows = new List<(string action, string keys, string pad)> { ("Move", "WASD, Arrows", "Stick, D-pad") };
        foreach (var b in Bindings.Remappable)
            rows.Add((Bindings.ActionName(b), In.AllKeyLabels(b), In.AllPadLabels(b)));
        rows.Add(("Fullscreen", "F11", ""));
        foreach (var (action, keys, pad) in rows)
        {
            ui.Font.Draw(sb, action.ToUpperInvariant(), new Vector2(c1, y), ink, 3, false);
            ui.Font.Draw(sb, keys, new Vector2(c2, y), ink, 3, false);
            ui.Font.Draw(sb, pad, new Vector2(c3, y), ink, 3, false);
            y += 36;
        }
        ui.Font.DrawCentered(sb, "Change these from the pause menu: PAUSE > CONTROLS", new Vector2(r.Center.X, r.Bottom - 62), soft, 2);
        ui.Font.DrawCentered(sb, PackPageHint(), new Vector2(r.Center.X, r.Bottom - 22), soft, 2);
    }

    /// <summary>The charms page: Up/Down picks a charm, Confirm (or Talk, or the sword) wears it or takes it off. True if it used the press.</summary>
    private bool UpdateCharms()
    {
        int n = SaveData.Charms.Length;
        if (In.Pressed(Btn.Up)) { _charmSel = (_charmSel + n - 1) % n; _app.Audio.Play("menu"); return true; }
        if (In.Pressed(Btn.Down)) { _charmSel = (_charmSel + 1) % n; _app.Audio.Play("menu"); return true; }
        if (In.Pressed(Btn.Confirm) || In.Pressed(Btn.Interact) || In.Pressed(Btn.Sword))
        {
            string id = SaveData.Charms[_charmSel];
            if (!S.HasCharm(id)) { _app.Audio.Play("error"); return true; }
            S.Charm = S.Charm == id ? "" : id;
            _app.Audio.Play(S.Charm == id ? "itemget" : "menu");
            return true;
        }
        return false;
    }

    private void DrawCharms(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var soft = new Color(100, 68, 84);
        var accent = new Color(240, 128, 46);
        ui.Font.DrawCentered(sb, "CHARMS", new Vector2(r.X + 330, r.Y + 46), accent, 4);
        int y = r.Y + 88;
        for (int i = 0; i < SaveData.Charms.Length; i++)
        {
            string id = SaveData.Charms[i];
            bool have = S.HasCharm(id), worn = S.Wearing(id);
            if (i == _charmSel) ui.Rect(sb, new Rectangle(r.X + 30, y - 6, 680, 64), accent * 0.18f);
            var icon = ui.CharmIcons[i];
            sb.Draw(icon, new Rectangle(r.X + 50, y + 2, 44, 44), have ? Color.White : Color.Black * 0.25f);
            ui.Font.Draw(sb, have ? CharmName(i) : "???", new Vector2(r.X + 120, y + 2), have ? ink : ink * 0.4f, 3, false);
            if (worn) ui.Font.Draw(sb, "WORN", new Vector2(r.X + 630, y + 2), accent, 2, false);
            string hint = i switch { 5 => "Marlo in Reedholm might know.", 6 => "Someone will part with it, in a roundabout way.", _ => "Hidden in a cave somewhere." };
            ui.Font.Draw(sb, have ? CharmText(i) + "." : hint, new Vector2(r.X + 120, y + 30), have ? soft : soft * 0.6f, 2, false);
            y += 66;
        }

        int rx = r.X + 760;
        ui.Rect(sb, new Rectangle(rx - 30, r.Y + 30, 3, r.Height - 60), ink * 0.3f);
        ui.Font.Draw(sb, "WEARING", new Vector2(rx, r.Y + 34), accent, 3, false);
        int w = Array.IndexOf(SaveData.Charms, S.Charm);
        if (w >= 0)
        {
            sb.Draw(ui.CharmIcons[w], new Rectangle(rx, r.Y + 80, 72, 72), Color.White);
            ui.Font.Draw(sb, ui.Font.Wrap(CharmName(w), 3, 230), new Vector2(rx + 90, r.Y + 88), ink, 3, false);
        }
        else ui.Font.Draw(sb, "Nothing yet.", new Vector2(rx, r.Y + 80), soft, 2, false);
        string help = In.Expand("Pip can wear one charm at a time. Each small cave in the five lands keeps one; the rest are rewards.\n\nUp / Down: choose.\n{Interact}: wear it, or take it off.");
        ui.Font.Draw(sb, ui.Font.Wrap(help, 2, 320), new Vector2(rx, r.Y + 200), ink, 2, false);
        ui.Font.Draw(sb, $"Found {SaveData.Charms.Count(S.HasCharm)} of {SaveData.Charms.Length}", new Vector2(rx, r.Bottom - 72), ink, 3, false);
        ui.Font.DrawCentered(sb, PackPageHint(), new Vector2(r.Center.X, r.Bottom - 22), soft, 2);
    }

    // ------------------------------------------------------------ map page
    /// <summary>The land Pip last walked in: the map page shows it from a dungeon or cave beneath it, as it was left (flooded, bridged and so on).</summary>
    private Map _lastLand;
    private Map _builtLand; // a land built just for the page, when the game was loaded underground

    /// <summary>The land the map page shows: the one Pip is in, or the one above the dungeon or cave he's in.</summary>
    /// <summary>The pack page showing, or null with the pack shut (for the tests).</summary>
    internal string OpenPackPage => _overlay == Overlay.Inventory ? PackPageList[_invPage % PackPageList.Length] : null;

    internal Map MapPageLand()
    {
        if (!World.Map.IsDungeon) return World.Map;
        string land = Maps.LandOf(World.Map.Name);
        if (_lastLand?.Name == land) return _lastLand;
        if (_builtLand?.Name != land) _builtLand = Maps.Build(land).Map;
        return _builtLand;
    }

    /// <summary>Where Pip is on the map page's land: where he stands, or the door he went down through.</summary>
    internal Vector2? MapPagePip(Map land)
    {
        if (World.Map == land) return World.Player.Pos;
        string via = World.Map.Name == "vault" ? "dungeon" : World.Map.Name; // the vault is reached through the Sunken Ruin
        var door = land.Warps.FirstOrDefault(w => w.TargetMap == via);
        return door == null ? null : new Vector2(door.Area.Center.X, door.Area.Center.Y);
    }

    private static readonly Color PerchColour = new(110, 150, 220);

    private void DrawMapPage(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var soft = new Color(100, 68, 84);
        var accent = new Color(240, 128, 46);

        var m = MapPageLand();
        int b = SaveData.ExploreBlock, bw = (m.W + b - 1) / b;
        // the land scaled to fit, a whole number of pixels a tile so it stays crisp
        var area = new Rectangle(r.X + 40, r.Y + 40, 740, r.Height - 80);
        int px = Math.Max(2, Math.Min(area.Width / m.W, area.Height / m.H));
        var o = new Point(area.X + (area.Width - m.W * px) / 2, area.Y + (area.Height - m.H * px) / 2);
        ui.Rect(sb, new Rectangle(o.X - 4, o.Y - 4, m.W * px + 8, m.H * px + 8), ink * 0.5f);
        bool grey = Vault.ColourGone(S);
        var unseen = new Color(218, 200, 172);
        int seenBlocks = 0, blocks = 0;
        for (int by = 0; by * b < m.H; by++)
        for (int bx = 0; bx < bw; bx++)
        {
            blocks++;
            bool seen = S.IsExplored(m.Name, bx, by, bw);
            if (!seen)
            {
                ui.Rect(sb, new Rectangle(o.X + bx * b * px, o.Y + by * b * px, Math.Min(b, m.W - bx * b) * px, Math.Min(b, m.H - by * b) * px), unseen);
                continue;
            }
            seenBlocks++;
            for (int y = by * b; y < Math.Min(m.H, (by + 1) * b); y++)
            for (int x = bx * b; x < Math.Min(m.W, (bx + 1) * b); x++)
            {
                var c = Map.MapColour(m[x, y]);
                if (grey) c = Renderer3D.Desaturate(c, Map.FullGrey);
                ui.Rect(sb, new Rectangle(o.X + x * px, o.Y + y * px, px, px), c);
            }
        }

        // doors: into a dungeon or cave (red), or on to another land (white); only where Pip has looked
        foreach (var w in m.Warps)
        {
            var at = w.Area.Center;
            if (!S.IsExplored(m.Name, at.X / b, at.Y / b, bw)) continue;
            bool under = Maps.IsDungeonMap(w.TargetMap);
            var c = new Rectangle(o.X + w.Area.X * px + w.Area.Width * px / 2 - 6, o.Y + w.Area.Y * px + w.Area.Height * px / 2 - 6, 12, 12);
            ui.Rect(sb, new Rectangle(c.X - 2, c.Y - 2, c.Width + 4, c.Height + 4), ink);
            ui.Rect(sb, c, under ? new Color(200, 56, 64) : new Color(250, 246, 236));
        }

        // owl perches Pip has found
        foreach (var p in OwlPost.Perches)
            if (p.Land == m.Name && S.Has(OwlPost.FoundFlag(p.Land)))
            {
                var c = new Rectangle(o.X + p.Tile.X * px + px / 2 - 6, o.Y + p.Tile.Y * px + px / 2 - 6, 12, 12);
                ui.Rect(sb, new Rectangle(c.X - 2, c.Y - 2, c.Width + 4, c.Height + 4), ink);
                ui.Rect(sb, c, PerchColour);
            }

        var pip = MapPagePip(m);
        if (pip.HasValue)
        {
            var p = new Point(o.X + (int)(pip.Value.X * px), o.Y + (int)(pip.Value.Y * px));
            bool on = (int)(World.Time * 3) % 2 == 0;
            ui.Rect(sb, new Rectangle(p.X - 9, p.Y - 9, 18, 18), ink);
            ui.Rect(sb, new Rectangle(p.X - 7, p.Y - 7, 14, 14), on ? new Color(250, 150, 60) : new Color(255, 214, 140));
        }

        int rx = r.X + 810;
        ui.Font.Draw(sb, ui.Font.Wrap(m.DisplayName.ToUpperInvariant(), 3, 280), new Vector2(rx, r.Y + 40), accent, 3, false);
        int ly = r.Y + 140;
        void Key(Color c, string what)
        {
            ui.Rect(sb, new Rectangle(rx - 2, ly - 2, 20, 20), ink);
            ui.Rect(sb, new Rectangle(rx, ly, 16, 16), c);
            ui.Font.Draw(sb, what, new Vector2(rx + 30, ly), ink, 2, false);
            ly += 34;
        }
        Key(new Color(250, 150, 60), "Pip");
        Key(new Color(200, 56, 64), "Dungeon or cave");
        Key(new Color(250, 246, 236), "The road on");
        if (OwlPost.Known(S)) Key(PerchColour, "Owl perch");
        Key(unseen, "Not explored yet");
        int pct = blocks == 0 ? 0 : seenBlocks * 100 / blocks;
        ui.Font.Draw(sb, $"Explored {pct}%", new Vector2(rx, r.Bottom - 72), ink, 3, false);
        ui.Font.DrawCentered(sb, PackPageHint(), new Vector2(r.Center.X, r.Bottom - 22), soft, 2);
    }

    private void DrawQuests(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        var accent = new Color(240, 128, 46);
        ui.Font.DrawCentered(sb, "SIDE QUESTS", new Vector2(r.X + 330, r.Y + 46), accent, 4);
        var log = Quests.Log(S);
        int y = r.Y + 92;
        // when there's no room for every finished quest on a line of its own, they share one list at the end
        string doneList = null;
        {
            int need = log.Sum(q => q.Done ? 30 : 36 + ui.Font.Wrap(q.Status, 2, 600).Split('\n').Length * 20);
            if (need > r.Bottom - 50 - y)
            {
                doneList = "Also done: " + string.Join(", ", log.Where(q => q.Done).Select(q => q.Title)) + ".";
                log = log.Where(q => !q.Done).ToList();
            }
        }
        if (log.Count == 0)
            ui.Font.Draw(sb, ui.Font.Wrap("No requests yet. Villagers sometimes need a hand: talk to everyone you meet!", 2, 560), new Vector2(r.X + 50, y), ink, 2, false);
        // finished quests take one line; the gaps shrink so seven or more still fit above the footer
        var wrapped = log.Select(q => q.Done ? null : ui.Font.Wrap(q.Status, 2, 600)).ToList();
        var heights = wrapped.Select(w => w == null ? 26 : 32 + w.Split('\n').Length * 20).ToList();
        int doneH = doneList == null ? 0 : ui.Font.Wrap(doneList, 2, 620).Split('\n').Length * 20;
        int gap = log.Count == 0 ? 0 : Math.Clamp((r.Bottom - 50 - y - heights.Sum() - doneH) / log.Count, 4, 30);
        for (int i = 0; i < log.Count; i++)
        {
            var q = log[i];
            var title = (q.Done ? "* " : "- ") + q.Title;
            ui.Font.Draw(sb, title, new Vector2(r.X + 50, y), q.Done ? new Color(70, 150, 80) : ink, 3, false);
            if (q.Done) ui.Font.Draw(sb, "Done!", new Vector2(r.X + 50 + ui.Font.Measure(title, 3).X + 18, y + 6), new Color(100, 68, 84), 2, false);
            else ui.Font.Draw(sb, wrapped[i], new Vector2(r.X + 80, y + 30), new Color(100, 68, 84), 2, false);
            y += heights[i] + gap;
        }
        if (doneList != null) ui.Font.Draw(sb, ui.Font.Wrap(doneList, 2, 620), new Vector2(r.X + 50, y), new Color(70, 150, 80), 2, false);

        int rx = r.X + 720;
        ui.Rect(sb, new Rectangle(rx - 30, r.Y + 30, 3, r.Height - 60), ink * 0.3f);
        ui.Font.Draw(sb, "PIECES OF HEART", new Vector2(rx, r.Y + 40), accent, 3, false);
        int inCurrent = S.HeartPieces % 4;
        // a big heart split into quarters
        var hr = new Rectangle(rx + 70, r.Y + 90, 180, 160);
        for (int q = 0; q < 4; q++)
        {
            var src = new Rectangle(q % 2 == 0 ? 0 : ui.HeartFull.Width / 2, q < 2 ? 0 : ui.HeartFull.Height / 2, ui.HeartFull.Width / 2 + (q % 2), ui.HeartFull.Height / 2 + (q < 2 ? 0 : 1));
            var dst = new Rectangle(hr.X + (q % 2) * hr.Width / 2, hr.Y + (q / 2) * hr.Height / 2, hr.Width / 2, hr.Height / 2);
            sb.Draw(q < inCurrent ? ui.HeartFull : ui.HeartEmpty, dst, src, Color.White);
        }
        ui.Font.DrawCentered(sb, S.HeartPieces >= Quests.TotalHeartPieces ? "All pieces found!" : $"{inCurrent}/4 towards a new heart", new Vector2(rx + 160, r.Y + 280), ink, 2);
        ui.Font.DrawCentered(sb, $"Found {S.HeartPieces} of {Quests.TotalHeartPieces}", new Vector2(rx + 160, r.Y + 312), ink, 2);
        ui.Font.Draw(sb, ui.Font.Wrap("Pieces hide in hard-to-reach places in every land, and grateful villagers may share one too.", 2, 330), new Vector2(rx, r.Y + 360), new Color(100, 68, 84), 2, false);
        ui.Font.DrawCentered(sb, PackPageHint(), new Vector2(r.Center.X, r.Bottom - 28), new Color(100, 68, 84), 2);
    }

    /// <summary>Whether the pack shows a stone (by its place in the row: sun, snow, ember, gale, tide) as safe. While Corvin has them, only the ones taken back from the vault are.</summary>
    private bool StoneSafe(int i, string flag)
    {
        if (!Vault.ColourGone(S)) return S.Has(flag);
        var id = i switch { 0 => "v_sunstone", 1 => "v_snowheart", 2 => "v_emberstone", 3 => "v_galestone", _ => null };
        return id != null && S.Has("got:" + id);
    }

    /// <summary>Chapter six's goal: into the vault, then each stone in the order of the year, then Corvin.</summary>
    private string VaultHint()
    {
        if (!S.Has("visited_vault")) return "Corvin has stolen the five stones! Follow him down into the Sunken Ruin, north of the meadow.";
        if (!Vault.Recovered(S, Season.Spring)) return "Corvin has hidden the stones in the Vault of Seasons. The spring wing lies west of the Dial Hall.";
        if (!Vault.Recovered(S, Season.Summer)) return Vault.GateOpen(S, Season.Summer) ? "Cross the vines east of the Dial Hall to the summer wing." : "Strike a season crystal to bring spring to the vault. Something might grow across the Dial Hall's chasm.";
        if (!Vault.Recovered(S, Season.Autumn)) return Vault.GateOpen(S, Season.Autumn) ? "The ice in the Stair Hall has melted. The autumn wing lies east of it." : "Summer's heat could melt the ice in the Stair Hall. Strike a crystal to bring it.";
        if (!Vault.Recovered(S, Season.Winter)) return Vault.GateOpen(S, Season.Winter) ? "The great sails have turned. The winter wing lies west of the Stair Hall." : "Only an autumn wind could turn the great sails in the Stair Hall. Strike a crystal to bring it.";
        if (!S.HasBigKey("vault")) return "All four season stones are yours. The Turning Room, west of the Threshold, has opened.";
        return S.Has(Vault.RedeemedFlag) ? "The five stones are free, and Corvin is only a crow again." : !S.Has("door:v_boss") ? "Open the great door north of the Threshold and face Corvin." : "Face Corvin. Strike the crystal he isn't guarding to turn the year against him.";
    }

    private string QuestHint()
    {
        if (!S.HasSword) return "Visit Elder Rowan. His house is west of the village well.";
        if (!S.Has("brambles_cut")) return "Cut through the brambles at the north fence, then head north across the meadow.";
        if (Vault.ColourGone(S)) return VaultHint();
        if (S.Has(Vault.HomeFlag)) return "The five stones are home, and the seasons turn again. Thank you for playing!";
        if (S.Has("got:tidestone")) return "All five stones are safe, and the vale is dry again.";
        if (S.Has("got:galestone"))
        {
            if (!S.HasFlippers) return "The vale south of the village has flooded. Go and see Ottilie the ferry otter in Reedholm.";
            if (World.Map.Name != "sanctum" && !S.Has("visited_sanctum")) return "Swim across the flooded marsh in Mossbrook Vale to the Mirewood Sanctum.";
            if (!S.HasBigKey("sanctum")) return "Raise and lower the water with the tide crystals. Find the sanctum's Big Key.";
            if (!S.Has("dredgemaw_defeated")) return "Face Dredgemaw. Hit the tide crystals to drain its pool, then strike while it's stranded.";
            return "Take back the Tidestone!";
        }
        if (S.Has("chapter3_done"))
        {
            if (!S.Has("visited_isles")) return "A whirlwind has touched down by the village well. Step into it to ride up to the Gale Isles.";
            if (World.Map.Name != "windspire" && !S.HasFan) return "Cross the Gale Isles to the Windmill Spire in the far north.";
            if (!S.HasFan) return "Explore the Windmill Spire. A Gale Fan is hidden somewhere inside.";
            if (!S.HasBigKey("windspire")) return "Gust pinwheels and blow foes off the edges. Find the spire's Big Key.";
            if (!S.Has("stormwing_defeated")) return "Face Stormwing. Blow its cyclone away with the Gale Fan, then strike.";
            return "Take back the Galestone!";
        }
        if (S.Has("got:emberstone")) return "All three stones are safe. The seasons turn as they should.";
        if (S.Has("chapter2_done"))
        {
            if (!S.Has("visited_emberkeep") && World.Map.Name != "cinder") return "Take the west trail past the meadow's pond to Cinder Peak.";
            if (!S.Has("visited_emberkeep")) return "Climb Cinder Peak to Ember Keep at the summit.";
            if (!S.HasBombs) return "Explore Ember Keep. Dagny's bombs are hidden somewhere inside.";
            if (!S.HasBigKey("emberkeep")) return "Blast cracked walls with bombs. Find the keep's Big Key.";
            if (!S.Has("corvin_defeated")) return "Face Corvin Ashfeather. Bat his fireballs back with your sword. Break his fire shield with a bomb.";
            return "Take back the Emberstone!";
        }
        if (S.Has("got:snowheart")) return "Spring has returned to Frostpeak and Whisperwind Meadow alike.";
        if (S.Has("chapter1_done"))
        {
            if (!S.Has("ice_melted")) return "Take the Sunstone to the ice wall on the east trail, through the east woods of the meadow.";
            if (World.Map.Name != "icetemple" && !S.HasHookshot) return "Climb Frostpeak Pass to the Glacier Temple at its summit.";
            if (!S.HasHookshot) return "Explore the Glacier Temple. Slide blocks on the ice. A hookshot is hidden inside.";
            if (!S.HasBigKey("icetemple")) return "Use the hookshot to cross chasms. Find the temple's Big Key.";
            if (!S.Has("crab_defeated")) return "Face Shiverclaw. When it rears up, hookshot the ring under its shell.";
            return "Claim the Snowheart!";
        }
        if (S.Has("got:sunstone")) return "Peace has returned to Whisperwind Meadow.";
        if (!S.Has("visited_ruin") && World.Map.Name != "dungeon") return "Find the Sunken Ruin, north of the meadow.";
        if (!S.HasBow) return "Explore the ruin. Find keys to open locked doors. A bow is hidden somewhere inside.";
        if (!S.HasBigKey("dungeon")) return "Use the bow on the stone eyes. Find the Big Key.";
        if (!S.Has("boss_defeated")) return "Open the great door and defeat the guardian, Gravelmaw.";
        return "Claim the Sunstone!";
    }

    private void DrawGameOver(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(40, 0, 10) * 0.6f);
        ui.Font.DrawCentered(sb, "PIP FAINTED...", new Vector2(size.X / 2f, size.Y / 2f - 90), new Color(255, 200, 200), 6);
        string[] items = { "Try again", "Save & quit" };
        for (int i = 0; i < 2; i++)
        {
            var c = i == _menuSel ? new Color(255, 200, 120) : Color.White;
            ui.Font.DrawCentered(sb, (i == _menuSel ? "> " : "  ") + items[i], new Vector2(size.X / 2f, size.Y / 2f + 10 + i * 50), c, 3);
        }
    }
}
