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
        ui.Dim(sb, size);
        var r = new Rectangle(size.X / 2 - 460, size.Y / 2 - 310, 920, 640);
        var page = ui.Frame(sb, r);
        ui.Ribbon(sb, "CONTROLS", new Point(r.Center.X, r.Y + 6));
        int c1 = page.X + 60, c2 = page.X + 400, c3 = page.X + 640, y = page.Y + 54;
        ui.Font.Draw(sb, "ACTION", new Vector2(c1, y), Ui.Accent, 2, false);
        ui.Font.Draw(sb, "KEYBOARD", new Vector2(c2, y), Ui.Accent, 2, false);
        ui.Font.Draw(sb, "GAMEPAD", new Vector2(c3, y), Ui.Accent, 2, false);
        ui.Rect(sb, new Rectangle(page.X + 30, y + 22, page.Width - 60, 2), Ui.Soft * 0.4f);
        y += 34;
        for (int i = 0; i < CtrlRows; i++)
        {
            bool sel = i == _ctrlSel, reset = i == Bindings.Remappable.Length;
            var row = new Rectangle(page.X + 30, y - 6 + (reset ? 8 : 0), page.Width - 60, 38);
            if (sel) ui.Highlight(sb, row);
            else if (i % 2 == 1 && !reset) ui.Round(sb, row, Ui.PaperShade * 0.6f, 6);
            if (sel) ui.Pointer(sb, new Point(row.X + 8, row.Center.Y), World.Time);
            var c = sel ? Ui.AccentDark : Ui.Ink;
            if (reset)
            {
                ui.Font.Draw(sb, "Reset to defaults", new Vector2(c1, row.Y + 10), c, 3, false);
                break;
            }
            var b = Bindings.Remappable[i];
            ui.Font.Draw(sb, Bindings.ActionName(b), new Vector2(c1, row.Y + 10), c, 3, false);
            if (sel && _capturing)
            {
                bool blink = (int)(World.Time * 3) % 2 == 0;
                ui.Font.Draw(sb, "Press a key or button" + (blink ? "..." : ""), new Vector2(c2, row.Y + 14), Ui.AccentDark, 2, false);
            }
            else
            {
                ui.KeyCaps(sb, In.AllKeyLabels(b), new Vector2(c2, row.Y + 6));
                ui.KeyCaps(sb, In.AllPadLabels(b), new Vector2(c3, row.Y + 6), true);
            }
            y += 40;
        }
        if (_ctrlNote.Length > 0) ui.Font.DrawCentered(sb, _ctrlNote, new Vector2(page.Center.X, page.Bottom - 106), Ui.AccentDark, 2);
        if (_capturing) Hints(sb, page, (In.UsingGamepad ? "START" : "ESC", "Cancel"));
        else Hints(sb, page, (In.UsingGamepad ? "A" : "ENTER", "Change"), (In.UsingGamepad ? "B" : "ESC", "Back"));
        ui.Font.DrawCentered(sb, "Always: move with WASD, the arrows or the stick", new Vector2(page.Center.X, page.Bottom - 70), Ui.Soft, 2);
    }

    /// <summary>A row of key hints along the foot of a page, centred, under a faint rule.</summary>
    private void Hints(SpriteBatch sb, Rectangle page, params (string keys, string what)[] hints)
    {
        var ui = _app.Ui;
        bool pad = In.UsingGamepad;
        const int gap = 34;
        int w = hints.Sum(h => ui.HintWidth(h.keys, h.what)) + gap * (hints.Length - 1);
        float x = page.Center.X - w / 2f, y = page.Bottom - 44;
        ui.Rect(sb, new Rectangle(page.X + 24, (int)y - 12, page.Width - 48, 2), Ui.Soft * 0.3f);
        foreach (var (keys, what) in hints) x += ui.Hint(sb, keys, what, new Vector2(x, y), pad) + gap;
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
        ui.Dim(sb, size);
        var r = new Rectangle(size.X / 2 - 270, size.Y / 2 - 300, 540, 620);
        var page = ui.Frame(sb, r);
        ui.Ribbon(sb, "PAUSED", new Point(r.Center.X, r.Y + 6));
        for (int i = 0; i < PauseItems.Length; i++)
        {
            bool sel = i == _menuSel;
            var row = new Rectangle(page.X + 24, page.Y + 46 + i * 56, page.Width - 48, 46);
            if (sel)
            {
                ui.Highlight(sb, row);
                ui.Pointer(sb, new Point(row.X + 10, row.Center.Y), World.Time);
            }
            string label = PauseItems[i];
            if (i == 6 && _confirmReturn) label = "Sure? Press again";
            var c = sel ? Ui.AccentDark : Ui.Ink;
            if (i is 2 or 3) label = i == 2 ? "Music" : "Sound";
            ui.Font.Draw(sb, label, new Vector2(row.X + 40, row.Y + 13), c, 3, false);
            var right = new Vector2(row.Right - 176, row.Y + 8);
            if (i == 2) ui.Meter(sb, right, _app.Audio.MusicVolume, sel);
            if (i == 3) ui.Meter(sb, right, _app.Audio.SfxVolume, sel);
            if (i == 4) ui.Switch(sb, right + new Vector2(24, 0), _app.Settings.Rumble);
        }
        Hints(sb, page, (In.Label(Btn.Inventory), "Items & controls"));
    }

    /// <summary>The pack's pages in the order Left and Right step through them (charms only once Pip has one).</summary>
    private string[] PackPageList
    {
        get
        {
            var pages = new List<string> { "items", "map", "quests" };
            if (S.AnyCharm) pages.Add("charms");
            if (Story.Found(S) > 0) pages.Add("song");
            pages.Add("progress");
            pages.Add("controls");
            return pages.ToArray();
        }
    }

    private static string PackPageTitle(string page) => page switch
    {
        "items" => "ITEMS",
        "map" => "MAP",
        "quests" => "SIDE QUESTS",
        "charms" => "CHARMS",
        "song" => "OLD SONG",
        "progress" => "PROGRESS",
        _ => "CONTROLS",
    };

    /// <summary>The pack's frame, with a tab for each page and the current one in front. Returns the page.</summary>
    private Rectangle PackFrame(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Dim(sb, size);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 276, 1120, 612);
        var page = ui.Frame(sb, r);
        var pages = PackPageList;
        ui.Tabs(sb, r, pages.Select(PackPageTitle).ToArray(), _invPage % pages.Length);
        return page;
    }

    private (string, string) PageHint => ("←, →", "Page");
    private (string, string) CloseHint => (In.Label(Btn.Inventory), "Close");

    private void DrawInventory(SpriteBatch sb, Point size)
    {
        switch (PackPageList[_invPage % PackPageList.Length])
        {
            case "map": DrawMapPage(sb, size); return;
            case "quests": DrawQuests(sb, size); return;
            case "charms": DrawCharms(sb, size); return;
            case "song": DrawSong(sb, size); return;
            case "progress": DrawProgress(sb, size); return;
            case "controls": DrawPackControls(sb, size); return;
        }
        var ui = _app.Ui;
        var page = PackFrame(sb, size);
        var ink = Ui.Ink;
        var soft = Ui.Soft;

        void Row(int x, ref int y, Texture2D icon, string name, string detail, bool have, bool equipped = false)
        {
            var slot = new Rectangle(x, y, 48, 48);
            ui.Slot(sb, slot, equipped);
            ui.IconIn(sb, icon, slot, have ? Color.White : Color.Black * 0.18f, 36);
            ui.Font.Draw(sb, have ? name : "???", new Vector2(x + 64, y + 4), have ? ink : ink * 0.35f, 3, false);
            if (have && equipped) ui.Tag(sb, "IN HAND", new Vector2(x + 64 + ui.Font.Measure(name, 3).X + 14, y + 2), Ui.Accent);
            if (have && detail.Length > 0) ui.Font.Draw(sb, detail, new Vector2(x + 64, y + 30), soft, 2, false);
            y += 56;
        }

        // left column: Pip's gear
        int lx = page.X + 28, y = page.Y + 22;
        Row(lx, ref y, S.HasBlade ? ui.BladeIcon : ui.SwordIcon, S.HasBlade ? "Ember Blade" : "Rowan's Sword", (S.HasBlade ? "Hits harder. " : "") + "Slash with " + In.AllKeyLabels(Btn.Sword) + " (" + In.AllPadLabels(Btn.Sword) + ")", S.HasSword);
        Row(lx, ref y, ui.ShieldIcon, "Wooden Shield", "Hold " + In.AllKeyLabels(Btn.Shield) + " (" + In.AllPadLabels(Btn.Shield) + ")", S.HasShield);
        Row(lx, ref y, ui.BowIcon, "Bow", $"Arrows {S.Arrows}/{S.MaxArrows}", S.HasBow, S.ActiveItem == "bow");
        Row(lx, ref y, ui.HookIcon, "Hookshot", "Reel to posts, grab foes", S.HasHookshot, S.ActiveItem == "hookshot");
        Row(lx, ref y, ui.BombIcon, "Bombs", $"{S.Bombs}/{S.MaxBombs}. Blast cracked walls", S.HasBombs, S.ActiveItem == "bombs");
        Row(lx, ref y, ui.FanIcon, "Gale Fan", "Gust foes, pinwheels, leaves", S.HasFan, S.ActiveItem == "fan");
        Row(lx, ref y, ui.FeatherIcon, "Jump Feather", "Jump with " + In.AllKeyLabels(Btn.Jump) + " (" + In.AllPadLabels(Btn.Jump) + ")", S.HasFeather);
        Row(lx, ref y, ui.FlippersIcon, "Flippers", "Swim in deep water", S.HasFlippers);

        // right column: the goal, keys, the stones and the counts
        int rx = page.X + 600, rw = page.Right - 28 - rx;
        ui.Divider(sb, page.X + 570, page.Y + 16, page.Bottom - 64);
        int ry = ui.Heading(sb, "GOAL", rx, page.Y + 22, rw);
        ui.Font.Draw(sb, ui.Font.Wrap(QuestHint(), 2, rw), new Vector2(rx, ry), ink, 2, false);
        string here = World.Map.IsDungeon ? World.Map.Name : null;
        int keys = here != null ? S.Keys(here) : S.KeyRing.Values.Sum();
        bool anyBig = here != null ? S.HasBigKey(here) : S.HasBigKey("dungeon") || S.HasBigKey("icetemple") || S.HasBigKey("emberkeep") || S.HasBigKey("windspire") || S.HasBigKey("sanctum") || S.HasBigKey("vault");
        ry = page.Y + 172;
        Row(rx, ref ry, ui.KeyIcon, "Small Keys", here != null ? $"Holding {keys} for this place" : $"Holding {keys}", keys > 0 || S.Flags.Any(f => f.StartsWith("door:")));
        Row(rx, ref ry, ui.BigKeyIcon, "Big Key", "Opens a guardian's door", anyBig);
        // the five stones: a slot each, dim until it's safe
        var stones = new[] { (ui.SunIcon, "got:sunstone"), (ui.SnowIcon, "got:snowheart"), (ui.EmberIcon, "got:emberstone"), (ui.GaleIcon, "got:galestone"), (ui.TideIcon, "got:tidestone") };
        int safe = stones.Select((st, i) => StoneSafe(i, st.Item2)).Count(x => x);
        bool stolen = Vault.ColourGone(S);
        ui.Font.Draw(sb, safe > 0 || stolen ? "The Stones" : "???", new Vector2(rx, ry + 4), safe > 0 || stolen ? ink : ink * 0.35f, 3, false);
        if (stolen) ui.Font.Draw(sb, $"{safe} of 5 taken back", new Vector2(rx + 200, ry + 8), soft, 2, false);
        else if (safe > 0) ui.Font.Draw(sb, $"{safe} of 5 safe", new Vector2(rx + 200, ry + 8), soft, 2, false);
        ry += 34;
        for (int i = 0; i < stones.Length; i++)
        {
            var (icon, flag) = stones[i];
            bool got = StoneSafe(i, flag);
            var slot = new Rectangle(rx + i * 54, ry, 46, 46);
            ui.Slot(sb, slot, got);
            ui.IconIn(sb, icon, slot, got ? Color.White : Color.Black * 0.18f, 28);
        }

        // the counts along the bottom: an icon and a number each
        int cx = rx, cy = page.Bottom - 112;
        void Count(Texture2D icon, string text)
        {
            ui.IconIn(sb, icon, new Rectangle(cx, cy, 34, 34), Color.White, 30);
            ui.Font.Draw(sb, text, new Vector2(cx + 42, cy + 6), ink, 3, false);
            cx += 42 + (int)ui.Font.Measure(text, 3).X + 34;
        }
        Count(ui.GemIcon, S.Gems.ToString());
        Count(ui.HeartFull, (S.MaxHp / 2).ToString());
        if (S.Shells > 0) Count(ui.ShellIcon, $"{S.Shells}/{PipGame.World.Shells.Total}");
        Hints(sb, page, PageHint, CloseHint);
    }

    /// <summary>The pack's controls page: every action with its keys and buttons, as bound now.</summary>
    private void DrawPackControls(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var page = PackFrame(sb, size);
        int c1 = page.X + 90, c2 = page.X + 420, c3 = page.X + 760, y = page.Y + 24;
        ui.Font.Draw(sb, "ACTION", new Vector2(c1, y), Ui.Accent, 2, false);
        ui.Font.Draw(sb, "KEYBOARD", new Vector2(c2, y), Ui.Accent, 2, false);
        ui.Font.Draw(sb, "GAMEPAD", new Vector2(c3, y), Ui.Accent, 2, false);
        ui.Rect(sb, new Rectangle(page.X + 60, y + 22, page.Width - 120, 2), Ui.Soft * 0.4f);
        y += 32;
        var rows = new List<(string action, string keys, string pad)> { ("Move", "W, A, S, D, ↑, ←, ↓, →", "Stick, D-pad") };
        foreach (var b in Bindings.Remappable)
            rows.Add((Bindings.ActionName(b), In.AllKeyLabels(b), In.AllPadLabels(b)));
        rows.Add(("Fullscreen", "F11", ""));
        for (int i = 0; i < rows.Count; i++)
        {
            var (action, keys, pad) = rows[i];
            if (i % 2 == 1) ui.Round(sb, new Rectangle(page.X + 60, y - 4, page.Width - 120, 40), Ui.PaperShade * 0.6f, 6);
            ui.Font.Draw(sb, action.ToUpperInvariant(), new Vector2(c1, y + 8), Ui.Ink, 3, false);
            ui.KeyCaps(sb, keys, new Vector2(c2, y + 1));
            if (i == 0) ui.Font.Draw(sb, "STICK, D-PAD", new Vector2(c3, y + 10), Ui.Ink, 2, false);
            else ui.KeyCaps(sb, pad, new Vector2(c3, y + 1), true);
            y += 40;
        }
        ui.Font.DrawCentered(sb, "Change these from the pause menu: Pause, then Controls", new Vector2(page.Center.X, page.Bottom - 72), Ui.Soft, 2);
        Hints(sb, page, PageHint, CloseHint);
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
        var page = PackFrame(sb, size);
        var ink = Ui.Ink;
        var soft = Ui.Soft;
        int y = page.Y + 16;
        for (int i = 0; i < SaveData.Charms.Length; i++)
        {
            string id = SaveData.Charms[i];
            bool have = S.HasCharm(id), worn = S.Wearing(id);
            var row = new Rectangle(page.X + 16, y, 690, 66);
            if (i == _charmSel)
            {
                ui.Highlight(sb, row);
                ui.Pointer(sb, new Point(row.X + 6, row.Center.Y), World.Time);
            }
            var slot = new Rectangle(row.X + 24, y + 9, 48, 48);
            ui.Slot(sb, slot, worn);
            ui.IconIn(sb, ui.CharmIcons[i], slot, have ? Color.White : Color.Black * 0.18f, 36);
            ui.Font.Draw(sb, have ? CharmName(i) : "???", new Vector2(row.X + 88, y + 10), have ? ink : ink * 0.35f, 3, false);
            if (worn) ui.Tag(sb, "WORN", new Vector2(row.Right - 74, y + 10), Ui.Accent);
            string hint = i switch { 5 => "Marlo in Reedholm might know.", 6 => "Someone will part with it, in a roundabout way.", _ => "Hidden in a cave somewhere." };
            ui.Font.Draw(sb, have ? CharmText(i) + "." : hint, new Vector2(row.X + 88, y + 38), have ? soft : soft * 0.6f, 2, false);
            y += 68;
        }

        int rx = page.X + 750, rw = page.Right - 24 - rx;
        ui.Divider(sb, page.X + 722, page.Y + 16, page.Bottom - 64);
        int ry = ui.Heading(sb, "WEARING", rx, page.Y + 22, rw);
        int w = Array.IndexOf(SaveData.Charms, S.Charm);
        var big = new Rectangle(rx, ry, 84, 84);
        ui.Slot(sb, big, w >= 0);
        if (w >= 0)
        {
            ui.IconIn(sb, ui.CharmIcons[w], big, Color.White, 72);
            ui.Font.Draw(sb, ui.Font.Wrap(CharmName(w), 3, rw - 100), new Vector2(rx + 100, ry + 16), ink, 3, false);
        }
        else ui.Font.Draw(sb, "Nothing yet.", new Vector2(rx + 100, ry + 32), soft, 2, false);
        ui.Font.Draw(sb, ui.Font.Wrap("Pip can wear one charm at a time. Each small cave in the five lands keeps one; the rest are rewards.", 2, rw), new Vector2(rx, ry + 108), ink, 2, false);
        int found = SaveData.Charms.Count(S.HasCharm);
        ui.Font.Draw(sb, $"Found {found} of {SaveData.Charms.Length}", new Vector2(rx, page.Bottom - 130), ink, 3, false);
        ui.Bar(sb, new Rectangle(rx, page.Bottom - 98, rw, 20), found / (float)SaveData.Charms.Length, Ui.Accent);
        Hints(sb, page, ("↑, ↓", "Choose"), (In.Label(Btn.Interact), "Wear"), PageHint, CloseHint);
    }

    /// <summary>The Old Song page: every verse in the song's order, two columns of six, the ones not yet read left blank.</summary>
    private void DrawSong(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var page = PackFrame(sb, size);
        int found = Story.Found(S);
        const int gutter = 24, rowH = 72;
        int colW = (page.Width - 40 - gutter) / 2;
        for (int i = 0; i < Story.VerseCount; i++)
        {
            int col = i / 6, row = i % 6;
            int x = page.X + 20 + col * (colW + gutter), y = page.Y + 18 + row * rowH;
            bool have = Story.HasVerse(S, i + 1);
            if (row % 2 == 0) ui.Round(sb, new Rectangle(x - 6, y - 6, colW + 12, rowH - 6), Ui.PaperShade * 0.6f, 6);
            ui.Font.Draw(sb, (i + 1).ToString(), new Vector2(x, y + 12), have ? Ui.Accent : Ui.Soft * 0.45f, 2, false);
            if (have) ui.Font.Draw(sb, Story.Verses[i], new Vector2(x + 34, y + 4), Ui.Ink, 2, false);
            else ui.Font.Draw(sb, "...", new Vector2(x + 34, y + 12), Ui.Soft * 0.45f, 2, false);
        }
        int by = page.Bottom - 104;
        ui.Font.Draw(sb, $"Found {found} of {Story.VerseCount}", new Vector2(page.X + 24, by), Ui.Ink, 3, false);
        ui.Bar(sb, new Rectangle(page.X + 300, by + 2, 230, 20), found / (float)Story.VerseCount, Ui.Accent);
        string note = found == Story.VerseCount ? (S.Has("visited_vault") ? "The whole song. A door in the Vault of Seasons stands open." : "The whole song, every verse.")
            : "Verses carved on old stones, in every dungeon and in quiet corners of the lands.";
        ui.Font.Draw(sb, ui.Font.Wrap(note, 2, page.Right - 24 - (page.X + 560)), new Vector2(page.X + 560, by - 4), Ui.Soft, 2, false);
        Hints(sb, page, PageHint, CloseHint);
    }

    /// <summary>The Progress page: what's been found in each land, and everything together as a percentage.</summary>
    private void DrawProgress(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var page = PackFrame(sb, size);
        var ink = Ui.Ink;
        var soft = Ui.Soft;
        var doneInk = new Color(60, 120, 70);

        // left: a row for each land, a column for each kind of find
        int lx = page.X + 28, y = page.Y + 24;
        int[] cols = { lx + 390, lx + 480, lx + 570, lx + 660 };
        void Centre(string text, float x, float ty, Color colour, int scale) =>
            ui.Font.Draw(sb, text, new Vector2(x - ui.Font.Measure(text, scale).X / 2f, ty), colour, scale, false);
        string[] heads = { "HEARTS", "SHELLS", "VERSES", "MAPS" };
        for (int i = 0; i < cols.Length; i++)
            Centre(heads[i], cols[i], y + 2, Ui.Accent, 2);
        ui.Rect(sb, new Rectangle(lx, y + 26, cols[^1] + 45 - lx, 2), soft * 0.4f);
        y += 40;
        for (int r = 0; r < Completion.Rows.Length; r++)
        {
            string row = Completion.Rows[r];
            bool known = Completion.Known(S, row);
            if (r % 2 == 1) ui.Round(sb, new Rectangle(lx - 8, y - 6, cols[^1] + 53 - lx, 52), Ui.PaperShade * 0.6f, 6);
            ui.Font.Draw(sb, known ? Completion.RowName(row) : "???", new Vector2(lx, y + 8), known ? ink : ink * 0.35f, 3, false);
            var counts = new[] { Completion.Hearts(S, row), Completion.ShellCount(S, row), Completion.Verses(S, row), Completion.MapsAndCompasses(S, row) };
            for (int i = 0; i < counts.Length; i++)
            {
                var c = counts[i];
                string text = c.Total == 0 ? "-" : $"{c.Found}/{c.Total}";
                var colour = c.Total == 0 ? soft * 0.4f : c.Complete ? doneInk : known ? ink : ink * 0.35f;
                Centre(text, cols[i], y + 8, colour, 3);
            }
            y += 58;
        }
        ui.Font.Draw(sb, ui.Font.Wrap("Maps counts each dungeon's map and compass. Side quests and charms aren't tied to one land, so they're counted on the right.", 2, cols[^1] + 45 - lx),
            new Vector2(lx, y + 14), soft, 2, false);

        // right: everything together
        int rx = page.X + 776, rw = page.Right - 28 - rx;
        ui.Divider(sb, page.X + 752, page.Y + 16, page.Bottom - 64);
        int ry = ui.Heading(sb, "ALL TOLD", rx, page.Y + 22, rw);
        int pct = Completion.Percent(S);
        Centre(pct + "%", rx + rw / 2f, ry + 6, pct == 100 ? doneInk : Ui.Accent, 6);
        ry += 72;
        void Total(string what, Completion.Count c, Color fill)
        {
            ui.Font.Draw(sb, what, new Vector2(rx, ry), c.Complete ? doneInk : ink, 2, false);
            string n = $"{c.Found}/{c.Total}";
            ui.Font.Draw(sb, n, new Vector2(rx + rw - ui.Font.Measure(n, 2).X, ry), c.Complete ? doneInk : ink, 2, false);
            ui.Bar(sb, new Rectangle(rx, ry + 20, rw, 12), c.Total == 0 ? 0 : c.Found / (float)c.Total, fill);
            ry += 48;
        }
        Total("Heart Pieces", Completion.Hearts(S), new Color(230, 80, 96));
        Total("Glimmer Shells", Completion.ShellCount(S), new Color(120, 170, 220));
        Total("Old Song", Completion.Verses(S), Ui.Accent);
        Total("Maps & compasses", Completion.MapsAndCompasses(S), Ui.Leaf);
        Total("Side quests", Completion.QuestCount(S), new Color(200, 150, 70));
        Total("Charms", Completion.Charms(S), new Color(170, 120, 200));
        Hints(sb, page, PageHint, CloseHint);
    }

    // ------------------------------------------------------------ map page
    /// <summary>The land Pip last walked in: the map page shows it from a dungeon or cave beneath it, as it was left (flooded, bridged and so on).</summary>
    private Map _lastLand;
    private Map _builtLand; // a land built just for the page, when the game was loaded underground

    /// <summary>The pack page showing, or null with the pack shut (for the tests).</summary>
    internal string OpenPackPage => _overlay == Overlay.Inventory ? PackPageList[_invPage % PackPageList.Length] : null;

    /// <summary>The land the map page shows: the one Pip is in, or the one above the dungeon or cave he's in.</summary>
    internal Map MapPageLand()
    {
        if (Maps.Lands.Contains(World.Map.Name)) return World.Map;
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
        var page = PackFrame(sb, size);
        var ink = Ui.Ink;

        var m = MapPageLand();
        int b = SaveData.ExploreBlock, bw = (m.W + b - 1) / b;
        // the land scaled to fit, a whole number of pixels a tile so it stays crisp, in a wooden frame
        var area = new Rectangle(page.X + 36, page.Y + 30, 720, page.Height - 104);
        int px = Math.Max(2, Math.Min(area.Width / m.W, area.Height / m.H));
        var o = new Point(area.X + (area.Width - m.W * px) / 2, area.Y + (area.Height - m.H * px) / 2);
        var mapRect = new Rectangle(o.X, o.Y, m.W * px, m.H * px);
        ui.Round(sb, new Rectangle(mapRect.X - 12 + 6, mapRect.Y - 12 + 8, mapRect.Width + 24, mapRect.Height + 24), Color.Black * 0.25f, 8);
        ui.Round(sb, new Rectangle(mapRect.X - 12, mapRect.Y - 12, mapRect.Width + 24, mapRect.Height + 24), Ui.Edge, 8);
        ui.Round(sb, new Rectangle(mapRect.X - 10, mapRect.Y - 10, mapRect.Width + 20, mapRect.Height + 20), Ui.Wood, 6);
        ui.Rect(sb, new Rectangle(mapRect.X - 6, mapRect.Y - 8, mapRect.Width + 12, 2), Ui.WoodLight);
        ui.Rect(sb, new Rectangle(mapRect.X - 2, mapRect.Y - 2, mapRect.Width + 4, mapRect.Height + 4), Ui.Edge);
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
                var cell = new Rectangle(o.X + bx * b * px, o.Y + by * b * px, Math.Min(b, m.W - bx * b) * px, Math.Min(b, m.H - by * b) * px);
                ui.PaperFill(sb, cell, unseen);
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

        void Marker(Point centre, Color c, int half = 6)
        {
            ui.Round(sb, new Rectangle(centre.X - half - 2, centre.Y - half - 2, half * 2 + 4, half * 2 + 4), ink, 4);
            ui.Round(sb, new Rectangle(centre.X - half, centre.Y - half, half * 2, half * 2), c, 2);
            ui.Rect(sb, new Rectangle(centre.X - half + 2, centre.Y - half + 2, half, 2), Color.White * 0.5f);
        }

        // doors: into a dungeon or cave (red), or on to another land (white); only where Pip has looked
        foreach (var w in m.Warps)
        {
            var at = w.Area.Center;
            if (!S.IsExplored(m.Name, at.X / b, at.Y / b, bw)) continue;
            bool under = Maps.IsDungeonMap(w.TargetMap);
            Marker(new Point(o.X + w.Area.X * px + w.Area.Width * px / 2, o.Y + w.Area.Y * px + w.Area.Height * px / 2), under ? new Color(200, 56, 64) : new Color(250, 246, 236));
        }

        // owl perches Pip has found
        foreach (var p in OwlPost.Perches)
            if (p.Land == m.Name && S.Has(OwlPost.FoundFlag(p.Land)))
                Marker(new Point(o.X + p.Tile.X * px + px / 2, o.Y + p.Tile.Y * px + px / 2), PerchColour);

        var pip = MapPagePip(m);
        if (pip.HasValue)
        {
            bool on = (int)(World.Time * 3) % 2 == 0;
            Marker(new Point(o.X + (int)(pip.Value.X * px), o.Y + (int)(pip.Value.Y * px)), on ? new Color(250, 150, 60) : new Color(255, 214, 140), 8);
        }

        int rx = page.X + 800, rw = page.Right - 28 - rx;
        int ly = ui.Heading(sb, ui.Font.Wrap(m.DisplayName.ToUpperInvariant(), 3, rw), rx, page.Y + 24, rw) + 8;
        void Key(Color c, string what)
        {
            Marker(new Point(rx + 10, ly + 8), c);
            ui.Font.Draw(sb, what, new Vector2(rx + 34, ly + 2), ink, 2, false);
            ly += 36;
        }
        Key(new Color(250, 150, 60), "Pip");
        Key(new Color(200, 56, 64), "Dungeon or cave");
        Key(new Color(250, 246, 236), "The road on");
        if (OwlPost.Known(S)) Key(PerchColour, "Owl perch");
        Key(unseen, "Not explored yet");
        int pct = blocks == 0 ? 0 : seenBlocks * 100 / blocks;
        ui.Font.Draw(sb, $"Explored {pct}%", new Vector2(rx, page.Bottom - 130), ink, 3, false);
        ui.Bar(sb, new Rectangle(rx, page.Bottom - 98, rw, 20), pct / 100f, Ui.Leaf);
        Hints(sb, page, PageHint, CloseHint);
    }

    private void DrawQuests(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var page = PackFrame(sb, size);
        var ink = Ui.Ink;
        var soft = Ui.Soft;
        var doneInk = new Color(60, 120, 70);
        var log = Quests.Log(S);
        int top = page.Y + 22, bottom = page.Bottom - 70, left = page.X + 30;
        int y = top;
        // when there's no room for every finished quest on a line of its own, they share one list at the end
        string doneList = null;
        {
            int need = log.Sum(q => q.Done ? 34 : 40 + ui.Font.Wrap(q.Status, 2, 560).Split('\n').Length * 20);
            if (need > bottom - y)
            {
                doneList = "Also done: " + string.Join(", ", log.Where(q => q.Done).Select(q => q.Title)) + ".";
                log = log.Where(q => !q.Done).ToList();
            }
        }
        if (log.Count == 0)
            ui.Font.Draw(sb, ui.Font.Wrap("No requests yet. Villagers sometimes need a hand: talk to everyone you meet!", 2, 560), new Vector2(left, y), ink, 2, false);
        // finished quests take one line; the gaps shrink so seven or more still fit above the footer
        var wrapped = log.Select(q => q.Done ? null : ui.Font.Wrap(q.Status, 2, 560)).ToList();
        var heights = wrapped.Select(w => w == null ? 28 : 36 + w.Split('\n').Length * 20).ToList();
        int doneH = doneList == null ? 0 : ui.Font.Wrap(doneList, 2, 600).Split('\n').Length * 20;
        int gap = log.Count == 0 ? 0 : Math.Clamp((bottom - y - heights.Sum() - doneH) / log.Count, 4, 24);
        for (int i = 0; i < log.Count; i++)
        {
            var q = log[i];
            ui.TickBox(sb, new Rectangle(left, y, 28, 28), q.Done);
            ui.Font.Draw(sb, q.Title, new Vector2(left + 44, y + 3), q.Done ? doneInk : ink, 3, false);
            if (!q.Done) ui.Font.Draw(sb, wrapped[i], new Vector2(left + 44, y + 34), soft, 2, false);
            y += heights[i] + gap;
        }
        if (doneList != null) ui.Font.Draw(sb, ui.Font.Wrap(doneList, 2, 600), new Vector2(left, y), doneInk, 2, false);

        int rx = page.X + 720, rw = page.Right - 28 - rx;
        ui.Divider(sb, page.X + 690, page.Y + 16, page.Bottom - 64);
        int ry = ui.Heading(sb, "PIECES OF HEART", rx, page.Y + 22, rw);
        int inCurrent = S.HeartPieces % 4;
        // a big heart split into quarters
        ui.HeartPieces(sb, new Point(rx + rw / 2, ry + 84), inCurrent);
        ui.Font.DrawCentered(sb, S.HeartPieces >= Quests.TotalHeartPieces ? "All pieces found!" : $"{inCurrent} of 4 towards a new heart", new Vector2(rx + rw / 2f, ry + 196), ink, 2);
        ui.Font.Draw(sb, ui.Font.Wrap("Pieces hide in hard-to-reach places in every land, and grateful villagers may share one too.", 2, rw), new Vector2(rx, ry + 228), soft, 2, false);
        ui.Font.Draw(sb, $"Found {S.HeartPieces} of {Quests.TotalHeartPieces}", new Vector2(rx, page.Bottom - 130), ink, 3, false);
        ui.Bar(sb, new Rectangle(rx, page.Bottom - 98, rw, 20), S.HeartPieces / (float)Quests.TotalHeartPieces, new Color(230, 80, 96));
        Hints(sb, page, PageHint, CloseHint);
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
