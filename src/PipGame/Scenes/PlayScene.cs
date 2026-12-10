using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>The in-game scene: the world plus HUD, dialogue, item-get, pause, inventory and game-over overlays.</summary>
public sealed class PlayScene : IScene
{
    private readonly PipApp _app;
    public GameWorld World;

    // dialogue
    private sealed class Dialogue
    {
        public string Speaker;
        public Queue<string> Pages;
        public string Current;
        public float Shown;
        public Action OnDone;
        public string[] Choices;
        public Action<int> OnChoice;
        public int Selected;
        public bool IsItem;
        public Entity Source; // the NPC, sign or chest Pip talked to, if any
    }
    private Dialogue _dlg;

    // overlays
    private enum Overlay { None, Pause, Controls, Inventory, GameOver }
    private Overlay _overlay;
    private int _menuSel;
    private int _invPage;
    private float _fade;          // 0 = clear, 1 = black
    private int _fadeDir;         // 1 fading out, -1 fading in
    private Action _onFadedOut;
    private Color _fadeColor = Color.Black;
    private string _bannerTitle, _bannerSub;
    private float _bannerTime;
    private float _lowHpTimer;
    private float _toastTime;
    private string _toast;
    private int _chapterEnd; // 1 or 2 once a chapter's treasure is claimed

    public PlayScene(PipApp app)
    {
        _app = app;
    }

    private SaveData S => _app.Save;
    private Input In => _app.Input;

    public bool HasDialogue => _dlg != null;
    public string DialogueText => _dlg?.Current;
    public bool DialogueTyping => _dlg != null && _dlg.Shown < _dlg.Current.Length;

    /// <summary>
    /// A moment after a conversation closes when talking to the same NPC again is ignored, so mashing
    /// past the last page doesn't restart it. Anyone else can be talked to straight away.
    /// </summary>
    public float TalkCooldown;
    private Entity _lastTalkedTo;
    public bool TalkBlocked(Entity target) => TalkCooldown > 0 && target == _lastTalkedTo;

    /// <summary>Set while Pip is talking to something, so the dialogue it opens knows who it belongs to.</summary>
    public Entity Talking;
    public bool HasOverlay => _overlay != Overlay.None;
    public bool Busy => _dlg != null || _overlay != Overlay.None || _fade > 0.01f;

    // ------------------------------------------------------------ lifecycle
    public void Begin(string map, Vector2 pos, float facing, bool intro, bool chapter2Intro = false, bool chapter3Intro = false, bool chapter4Intro = false)
    {
        World?.Dispose();
        World = new GameWorld(_app);
        LoadMap(map, pos, facing);
        _fade = 1;
        _fadeDir = -1;
        _overlay = Overlay.None;
        _dlg = null;
        if (intro)
        {
            Say("", new[]
            {
                "Bramblewick Village, at the edge of Whisperwind Meadow.",
                "For three nights the ground has rumbled, and the flowers have begun to wilt...",
                "Pip the fox wakes to find the village in a worried hush.\n\nMaybe Elder Rowan knows what's going on? His house is just to the west.",
            });
        }
        if (chapter4Intro)
        {
            Say("", new[]
            {
                "Weeks go by. Summer should be fading, but the leaves won't turn and the harvest won't ripen.",
                "Above Bramblewick, a ring of storm clouds hangs in the sky and never moves.",
                "And one morning, the old well in the village square begins to whistle...",
            });
        }
        if (chapter3Intro)
        {
            Say("", new[]
            {
                "A week later, the ground lurches. Plates rattle off every shelf in Bramblewick.",
                "Far to the west, smoke boils from Cinder Peak, and the old rockfall on the west trail has been shaken loose.",
                "Wren swears she saw a huge crow in a pointed hat flying towards the volcano...",
            });
        }
        if (chapter2Intro)
        {
            Say("", new[]
            {
                "A few days later...",
                "The meadow is green again, but each morning there's frost on the flowers, and a bitter wind blows from the east.",
                "Elder Rowan has asked to see Pip.",
            });
        }
    }

    private void LoadMap(string map, Vector2 pos, float facing)
    {
        var def = Maps.Build(map);
        World.Load(def, pos, facing);
        S.Map = map;
        if (World.Map.IsDungeon && Vector2.Distance(pos, Maps.BossCheckpointPos) < 0.01f)
        {
            // Pip fought through this room to reach the boss door: don't refill it on a respawn.
            var room = World.Map.RoomOf(pos);
            foreach (var e in World.All<Enemy>().ToList())
                if (World.Map.RoomOf(e.Pos) == room) e.Dead = true;
        }
        if (map == "dungeon") S.Set("visited_ruin");
        if (map == "emberkeep") S.Set("visited_emberkeep");
        if (map == "galeisles") S.Set("visited_isles");
        _app.Audio.PlayMusic(World.Map.Music);
        Banner(World.Map.DisplayName, map == "dungeon" ? "" : "");
        World.RoomEntered += _ => AutoSave();
        AutoSave();
    }

    public void WarpTo(string map, Vector2 pos, float facing)
    {
        if (_fadeDir == 1) return;
        StartFade(() => LoadMap(map, pos, facing));
    }

    private void StartFade(Action atBlack, Color? color = null)
    {
        _fadeColor = color ?? Color.Black;
        _fadeDir = 1;
        _onFadedOut = atBlack;
    }

    // ------------------------------------------------------------ API used by entities
    public void Say(string speaker, string[] pages, Action onDone = null)
    {
        if (pages == null || pages.Length == 0)
        {
            onDone?.Invoke();
            return;
        }
        _dlg = new Dialogue { Speaker = speaker, Pages = new Queue<string>(pages), OnDone = onDone, Source = Talking };
        NextPage();
    }

    public void Ask(string speaker, string question, string[] choices, Action<int> onChoice)
    {
        _dlg = new Dialogue { Speaker = speaker, Pages = new Queue<string>(new[] { question }), Choices = choices, OnChoice = onChoice, Source = Talking };
        NextPage();
    }

    private void NextPage()
    {
        _dlg.Current = In.Expand(_dlg.Pages.Dequeue()); // {Sword} and friends become the key or button to press
        _dlg.Shown = 0;
    }

    private int _bannerY = -1; // chosen when the banner is first drawn
    private bool _bannerLow;

    public void Banner(string title, string sub, bool low = false)
    {
        if (string.IsNullOrEmpty(title)) return;
        _bannerY = -1;
        _bannerLow = low;
        _bannerTitle = title;
        _bannerSub = sub;
        _bannerTime = 3.2f;
    }

    public void Toast(string text)
    {
        _toast = In.Expand(text);
        _toastTime = 2f;
    }

    public void GiveSword()
    {
        S.HasSword = true;
        S.HasShield = true;
        ItemSequence(Models.Sword, new[]
        {
            "You got Grandpa Rowan's SWORD and SHIELD!",
            "SWORD: {Sword}.\nSHIELD: hold {Shield}.\nROLL: {Roll}.",
        });
    }

    public void GiveItem(ItemKind kind, bool hold)
    {
        string[] text;
        switch (kind)
        {
            case ItemKind.Bow:
                S.HasBow = true;
                S.Arrows = Math.Max(S.Arrows, 20);
                text = new[] { "You got the BOW and 20 arrows!", "Press {Item} to fire.\nArrows shut stone eyes, flip beetles over, and reach things your sword can't." };
                break;
            case ItemKind.Key:
                S.AddKeys(World.Map.Name, 1);
                text = new[] { "You found a SMALL KEY!\nIt opens one locked door in this ruin." };
                break;
            case ItemKind.BigKey:
                S.Set("bigkey:" + World.Map.Name);
                text = new[] { "You found the BIG KEY!\nIt opens the great door to the guardian's lair." };
                break;
            case ItemKind.HeartContainer:
                S.MaxHp = Math.Min(SaveData.HpCap, S.MaxHp + 2);
                S.Hp = S.MaxHp;
                text = new[] { "HEART CONTAINER!\nYour life grew by one heart, and you're fully healed." };
                break;
            case ItemKind.GemHoard:
                S.Gems = Math.Min(999, S.Gems + 50);
                text = new[] { "A hidden stash! You found 50 gems." };
                break;
            case ItemKind.GemRed:
                S.Gems = Math.Min(999, S.Gems + 20);
                text = new[] { "A red gem! It's worth 20." };
                break;
            case ItemKind.Arrows:
                S.Arrows = Math.Min(S.MaxArrows, S.Arrows + 10);
                text = new[] { "You found 10 arrows." };
                break;
            case ItemKind.Sunstone:
                S.Set("got:sunstone");
                text = new[] { "You recovered the SUNSTONE!", "Warm golden light spills from your paws. Whisperwind Meadow will bloom again." };
                if (!S.Has("chapter1_done")) _chapterEnd = 1;
                break;
            case ItemKind.Hookshot:
                S.HasHookshot = true;
                S.Equipped = "hookshot";
                text = new[] { "You got the HOOKSHOT!", "Press {Item} to fire its chain. It pulls you to wooden posts, drags in small foes and grabs far-off items.\nPress {Swap} to switch between the bow and the hookshot." };
                break;
            case ItemKind.Snowheart:
                S.Set("got:snowheart");
                text = new[] { "You claimed the SNOWHEART!", "The bitter cold drains out of the air. Frostpeak's winter will finally loosen its grip." };
                if (!S.Has("chapter2_done")) _chapterEnd = 2;
                break;
            case ItemKind.BombBag:
                S.HasBombs = true;
                S.Bombs = Math.Max(S.Bombs, 10);
                S.Equipped = "bombs";
                text = new[] { "You found Dagny's BOMBS!", "Press {Item} to set one down, then stand back! Blasts break cracked walls and boulders and hurt almost anything, Pip included.\nPress {Swap} to switch items." };
                break;
            case ItemKind.HeartPiece:
            {
                S.HeartPieces++;
                int n = S.HeartPieces % 4;
                if (n == 0)
                {
                    S.MaxHp = Math.Min(SaveData.HpCap, S.MaxHp + 2);
                    S.Hp = S.MaxHp;
                    text = new[] { "You found a PIECE OF HEART!", "That makes four pieces: they join into a whole new HEART CONTAINER!" };
                }
                else text = new[] { $"You found a PIECE OF HEART! ({n}/4)", "Collect four to grow a new heart." };
                break;
            }
            case ItemKind.Kite:
                S.Set("got:kite");
                text = new[] { "You found the COMET!", "A blue kite with a gold spar and a ribbon tail, hardly torn at all. Bryn will be over the moon." };
                break;
            case ItemKind.Lure:
                S.Set("got:lure");
                text = new[] { "You found a LUCKY LURE!", "Red and white, with a little painted eye. This must be Tobbin's!" };
                break;
            case ItemKind.FrostLily:
                S.Set("got:lily");
                text = new[] { "You picked a FROST LILY!", "Its petals sparkle like frost and it never wilts. Wren will love it." };
                break;
            case ItemKind.Purse:
                S.Set("got:purse");
                text = new[] { "You found an old PURSE!", "It's stitched with a little owl. Maybe Old Pell would like it back." };
                break;
            case ItemKind.Pickaxe:
                S.Set("got:pickaxe");
                text = new[] { "You found a PICKAXE!", "Scratched into the handle: 'DAGNY'. She'll want this." };
                break;
            case ItemKind.FireOpal:
                S.Set("got:fireopal");
                text = new[] { "You found a FIRE OPAL!", "It glows with a warm, swirling light. Mira at the village shop would adore this." };
                break;
            case ItemKind.Emberstone:
                S.Set("got:emberstone");
                text = new[] { "You took back the EMBERSTONE!", "The volcano's fury cools to a gentle glow. With the Sunstone, the Snowheart and the Emberstone safe, surely the seasons will turn as they should..." };
                if (!S.Has("chapter3_done")) _chapterEnd = 3;
                break;
            case ItemKind.GaleFan:
                S.HasFan = true;
                S.Equipped = "fan";
                text = new[] { "You got the GALE FAN!", "Press {Item} to send a gust of wind. It shoves foes (right off a ledge, if you're lucky), spins pinwheels, scatters leaves and pushes blocks from afar.\nPress {Swap} to switch items." };
                break;
            case ItemKind.Galestone:
                S.Set("got:galestone");
                text = new[] { "You claimed the GALESTONE!", "A warm, rustling wind pours out across the isles. Far below, the leaves of Whisperwind Meadow begin to turn gold." };
                _chapterEnd = 4;
                break;
            default:
                text = new[] { "You got something!" };
                break;
        }
        if (hold) ItemSequence(Pickup.MeshFor(kind), text);
        else Say("", text, AutoSave);
    }

    private void ItemSequence(Mesh mesh, string[] text)
    {
        World.Player.BeginHold(mesh);
        _app.Audio.Play("itemget");
        Say("", text, () =>
        {
            World.Player.EndHold();
            AutoSave();
            if (_chapterEnd != 0)
            {
                int chapter = _chapterEnd;
                _chapterEnd = 0;
                if (chapter == 1)
                {
                    S.Set("chapter1_done");
                    S.Chapter = 2;
                }
                else if (chapter == 2)
                {
                    S.Set("chapter2_done");
                    S.Chapter = 3;
                }
                else if (chapter == 3)
                {
                    S.Set("chapter3_done");
                    S.Chapter = 4;
                }
                else S.Cleared = true;
                S.Map = "overworld";
                S.X = Maps.NewGameStart.X;
                S.Z = Maps.NewGameStart.Y;
                S.Hp = S.MaxHp;
                S.Write();
                _app.Audio.PlayMusic("fanfare");
                StartFade(() => _app.ShowEnding(chapter), Color.White);
            }
        });
        if (_dlg != null) _dlg.IsItem = true;
    }

    // ------------------------------------------------------------ update
    public void Update(float dt)
    {
        _app.Audio.Tick(dt);
        if (_bannerTime > 0) _bannerTime -= dt;
        if (_toastTime > 0) _toastTime -= dt;

        // fades
        if (_fadeDir != 0)
        {
            _fade += _fadeDir * dt / 0.35f;
            if (_fadeDir == 1 && _fade >= 1)
            {
                _fade = 1;
                _fadeDir = -1;
                var a = _onFadedOut;
                _onFadedOut = null;
                a?.Invoke();
                if (_app.Scene != this) return;
            }
            else if (_fadeDir == -1 && _fade <= 0)
            {
                _fade = 0;
                _fadeDir = 0;
            }
            if (_fadeDir == 1) return; // world frozen while fading out
        }

        if (TalkCooldown > 0) TalkCooldown -= dt;
        if (_dlg != null)
        {
            UpdateDialogue(dt);
            // The dialogue has used this frame's presses: don't let Pip see them too, or the press
            // that turns a page also talks to the NPC again and restarts the conversation.
            In.Consume();
            World.Player.Update(0); // keep the hold pose
            return;
        }

        switch (_overlay)
        {
            case Overlay.Pause:
                UpdatePause();
                return;
            case Overlay.Controls:
                UpdateControls();
                return;
            case Overlay.Inventory:
                if (In.Pressed(Btn.Left) || In.Pressed(Btn.Right) || In.Pressed(Btn.Swap))
                {
                    _invPage = 1 - _invPage;
                    _app.Audio.Play("menu");
                }
                if (In.Pressed(Btn.Inventory) || In.Pressed(Btn.Back) || In.Pressed(Btn.Pause) || In.Pressed(Btn.Confirm))
                {
                    _overlay = Overlay.None;
                    _app.Audio.Play("pause");
                    In.Consume();
                }
                return;
            case Overlay.GameOver:
                UpdateGameOver();
                return;
        }

        World.Update(dt);
        S.PlayTime += dt;

        var p = World.Player;
        if (p.State == Player.St.Dead && p.DeadTime > 1.6f)
        {
            _overlay = Overlay.GameOver;
            _menuSel = 0;
            _app.Audio.StopMusic();
            return;
        }

        if (S.Hp <= 2 && S.Hp > 0)
        {
            _lowHpTimer -= dt;
            if (_lowHpTimer <= 0)
            {
                _app.Audio.Play("lowhp", 0.6f);
                _lowHpTimer = 1.2f;
            }
        }

        if (In.Pressed(Btn.Pause) && p.State != Player.St.Hold)
        {
            _overlay = Overlay.Pause;
            _menuSel = 0;
            _confirmReturn = false;
            _app.Audio.Play("pause");
        }
        else if (In.Pressed(Btn.Inventory))
        {
            _overlay = Overlay.Inventory;
            _app.Audio.Play("pause");
        }
    }

    private void UpdateDialogue(float dt)
    {
        var d = _dlg;
        int before = (int)d.Shown;
        d.Shown += dt * 55;
        if ((int)d.Shown != before && (int)d.Shown < d.Current.Length && (int)d.Shown % 3 == 0 && !d.IsItem) _app.Audio.Play("text", 0.5f);
        bool done = d.Shown >= d.Current.Length;

        if (done && d.Choices != null && d.Pages.Count == 0)
        {
            if (In.Pressed(Btn.Up) || In.Pressed(Btn.Left)) { d.Selected = (d.Selected + d.Choices.Length - 1) % d.Choices.Length; _app.Audio.Play("menu"); }
            if (In.Pressed(Btn.Down) || In.Pressed(Btn.Right)) { d.Selected = (d.Selected + 1) % d.Choices.Length; _app.Audio.Play("menu"); }
        }

        if (In.Pressed(Btn.Confirm) || In.Pressed(Btn.Sword) || In.Pressed(Btn.Back))
        {
            if (!done)
            {
                d.Shown = d.Current.Length;
                return;
            }
            if (d.Pages.Count > 0)
            {
                NextPage();
                _app.Audio.Play("menu");
                return;
            }
            bool back = In.Pressed(Btn.Back);
            _dlg = null;
            In.Consume();
            TalkCooldown = 0.3f;
            _lastTalkedTo = d.Source;
            Talking = d.Source; // a follow-on dialogue belongs to the same NPC
            if (d.Choices != null)
            {
                _app.Audio.Play("select");
                d.OnChoice?.Invoke(back ? d.Choices.Length - 1 : d.Selected);
            }
            else d.OnDone?.Invoke();
            Talking = null;
        }
    }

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

    /// <summary>
    /// The way out of any spot Pip can't leave: reloads the current area at its entrance (the
    /// dungeon's front door, or where Pip arrives outdoors). Progress, items and health are kept;
    /// the area's enemies come back, as they do whenever Pip re-enters.
    /// </summary>
    public void ReturnToEntrance()
    {
        var map = World.Map.Name;
        StartFade(() => LoadMap(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))); // the area banner says where Pip is
    }

    /// <summary>Saves where Pip is (in a dungeon, its entrance or the boss door). Returns false if it couldn't be written.</summary>
    public bool SaveGame()
    {
        S.Map = World.Map.Name;
        var pos = World.Map.IsDungeon ? Maps.RespawnPos(World.Map.Name, S) : World.Player.Pos;
        if (!World.Map.IsDungeon && (World.Player.State != Player.St.Normal || Map.IsSolid(World.TileAt(pos)) || Map.IsHole(World.TileAt(pos)))) pos = Maps.DefaultSpawn(World.Map.Name);
        S.X = pos.X;
        S.Z = pos.Y;
        return S.Write();
    }

    /// <summary>
    /// Saves quietly at natural points: a new area, a new dungeon room, an item once its message
    /// closes, and on leaving the game. Not while Pip is down.
    /// </summary>
    public void AutoSave()
    {
        if (World == null || S.Hp <= 0 || World.Player.State == Player.St.Dead) return;
        SaveGame();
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

    // ------------------------------------------------------------ draw
    public void Draw(SpriteBatch sb, Point size)
    {
        _app.GraphicsDevice.Clear(World.Map.Sky);
        World.Draw(_app.Renderer, size.X / (float)size.Y);

        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend, transformMatrix: _app.UiTransform);
        DrawHud(sb, size);
        BannerArea = null;
        if (_bannerTime > 0) DrawBanner(sb, size);
        if (_toastTime > 0) DrawToast(sb, size);
        if (_dlg != null) DrawDialogue(sb, size);
        switch (_overlay)
        {
            case Overlay.Pause: DrawPause(sb, size); break;
            case Overlay.Controls: DrawControls(sb, size); break;
            case Overlay.Inventory: DrawInventory(sb, size); break;
            case Overlay.GameOver: DrawGameOver(sb, size); break;
        }
        if (_fade > 0) _app.Ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), _fadeColor * MathHelper.Clamp(_fade, 0, 1));
        sb.End();
    }

    // HUD blocks fade out while Pip, an enemy or a pickup is underneath, so they never hide the action
    private readonly float[] _hudAlpha = { 1, 1, 1, 1 }; // hearts, counters, item slots, minimap
    private readonly List<Rectangle> _hudCovers = new();

    // for the tests: what was last drawn where
    public float HudAlpha(int block) => _hudAlpha[block];
    public Rectangle PlayerOnScreen => _hudCovers.Count > 0 ? _hudCovers[0] : Rectangle.Empty;
    public Rectangle? BannerArea { get; private set; }
    public bool BannerShowing => _bannerTime > 0;
    public bool BossNameShown { get; private set; }

    /// <summary>Screen boxes around Pip, the enemies and the pickups in view (Pip first), for fading the HUD and placing banners.</summary>
    private void FindHudCovers(Point size)
    {
        _hudCovers.Clear();
        var vp = World.Camera.View * World.Camera.Projection(size.X / (float)size.Y);
        Vector2? Screen(Vector3 p)
        {
            var v = Vector4.Transform(new Vector4(p, 1), vp);
            if (v.W <= 0.01f) return null;
            return new Vector2((v.X / v.W + 1) / 2 * size.X, (1 - v.Y / v.W) / 2 * size.Y);
        }
        void Add(Entity e, float height)
        {
            var feet = Screen(e.Pos3);
            var head = Screen(e.Pos3 + new Vector3(0, height, 0));
            if (feet == null || head == null) return;
            int w = (int)MathF.Max(40, (feet.Value.Y - head.Value.Y) * 0.9f);
            var r = new Rectangle((int)feet.Value.X - w / 2, (int)head.Value.Y - 8, w, (int)(feet.Value.Y - head.Value.Y) + 20);
            r.Inflate(10, 10);
            _hudCovers.Add(r);
        }
        Add(World.Player, 1.5f);
        foreach (var e in World.All<Enemy>())
            if (!World.Map.IsDungeon || World.InCurrentRoom(e.Pos)) Add(e, 1.5f);
        foreach (var p in World.All<Pickup>())
            if (!World.Map.IsDungeon || World.InCurrentRoom(p.Pos)) Add(p, 0.8f);
    }

    /// <summary>Eases a HUD block's alpha towards faint when something is under <paramref name="r"/>.</summary>
    private float HudFade(int block, Rectangle r)
    {
        bool covered = false;
        foreach (var c in _hudCovers)
            if (c.Intersects(r)) { covered = true; break; }
        float target = covered ? 0.25f : 1f;
        _hudAlpha[block] += (target - _hudAlpha[block]) * 0.15f;
        return _hudAlpha[block];
    }

    private void DrawHud(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        FindHudCovers(size);

        // hearts: one slim row along the top left
        int hearts = S.MaxHp / 2;
        const int hs = 30, step = 33, perRow = 16;
        int heartRows = (hearts - 1) / perRow + 1;
        var heartsBox = new Rectangle(18, 14, Math.Min(hearts, perRow) * step + 6, heartRows * 30 + 6);
        float ha = HudFade(0, heartsBox);
        for (int i = 0; i < hearts; i++)
        {
            int hp = S.Hp - i * 2;
            var tex = hp >= 2 ? ui.HeartFull : hp == 1 ? ui.HeartHalf : ui.HeartEmpty;
            float pulse = S.Hp <= 2 && i == 0 ? 1 + MathF.Abs(MathF.Sin(World.Time * 6)) * 0.15f : 1;
            int sz = (int)(hs * pulse);
            int x = 22 + (i % perRow) * step - (sz - hs) / 2, y = 18 + (i / perRow) * 30 - (sz - hs) / 2;
            sb.Draw(tex, new Rectangle(x, y, sz, sz * 8 / 9), Color.White * ha);
        }

        // counters: gems, ammo, tonic and keys along the bottom left
        var counters = new List<(Texture2D icon, string text)> { (ui.GemIcon, S.Gems.ToString("000")) };
        if (S.HasBow) counters.Add((ui.ArrowIcon, S.Arrows.ToString("00")));
        if (S.HasBombs) counters.Add((ui.BombIcon, S.Bombs.ToString("00")));
        if (S.HasTonic) counters.Add((ui.TonicIcon, ""));
        if (World.Map.IsDungeon)
        {
            counters.Add((ui.KeyIcon, "x" + S.Keys(World.Map.Name)));
            if (S.HasBigKey(World.Map.Name)) counters.Add((ui.BigKeyIcon, ""));
        }
        int cw = 0;
        foreach (var (icon, text) in counters) cw += CounterWidth(icon, text);
        cw -= counters[^1].text.Length > 0 ? 22 : 12; // no gap after the last one
        int cy = size.Y - 22 - 30;
        var countersBox = new Rectangle(14, cy - 10, cw + 20, 50);
        float ca = HudFade(1, countersBox);
        ui.DrawPanel(sb, countersBox, new Color(30, 22, 40) * (0.55f * ca), new Color(255, 236, 200) * (0.6f * ca));
        int cx = 24;
        foreach (var (icon, text) in counters) DrawCounter(sb, icon, text, ref cx, cy, ca);

        // item slots (top right)
        int slot = 72;
        var active = S.ActiveItem;
        var owned = S.OwnedItems;
        int slots = (active != null ? 1 : 0) + (S.HasSword ? 1 : 0);
        int left = size.X - 24 - slots * slot - Math.Max(0, slots - 1) * 12;
        var slotsBox = new Rectangle(left - 16, 12, size.X - left + 4, slot + (active != null && owned.Count > 1 ? 56 : 14));
        float sa = slots > 0 ? HudFade(2, slotsBox) : 1;
        int sx = size.X - 24 - slot;
        if (active != null)
        {
            Texture2D IconOf(string it) => it == "bow" ? ui.BowIcon : it == "hookshot" ? ui.HookIcon : it == "fan" ? ui.FanIcon : ui.BombIcon;
            var icon = IconOf(active);
            bool usable = active switch { "bow" => S.Arrows > 0, "bombs" => S.Bombs > 0, _ => true };
            DrawSlot(sb, new Rectangle(sx, 18, slot, slot), icon, In.Label(Btn.Item), usable, sa);
            if (owned.Count > 1)
            {
                // the next item in the swap order sits under the slot, with the swap key beside it
                var other = IconOf(owned[(owned.IndexOf(active) + 1) % owned.Count]);
                var or = new Rectangle(sx + slot - 40, 18 + slot + 8, 40, 40);
                ui.DrawPanel(sb, or, new Color(255, 246, 224, 170) * sa, new Color(60, 40, 50) * sa);
                sb.Draw(other, new Rectangle(or.X + 8, or.Y + 6, 24, 24 * other.Height / other.Width), Color.White * (0.8f * sa));
                string swap = In.Label(Btn.Swap);
                ui.Font.Draw(sb, swap, new Vector2(or.X - 12 - ui.Font.Measure(swap, 2).X, or.Y + 13), Color.White * sa, 2);
            }
            sx -= slot + 12;
        }
        if (S.HasSword) DrawSlot(sb, new Rectangle(sx, 18, slot, slot), ui.SwordIcon, In.Label(Btn.Sword), true, sa);

        if (World.Map.IsDungeon) DrawMinimap(sb, size);

        // interaction prompt
        var target = World.Player.State == Player.St.Normal ? World.Player.FindInteractable() : null;
        if (target != null && _dlg == null && _overlay == Overlay.None && !TalkBlocked(target))
        {
            string label = In.Label(Btn.Interact) + ": " + target.InteractLabel;
            var m = ui.Font.Measure(label, 3);
            var r = new Rectangle((int)(size.X / 2 - m.X / 2 - 18), size.Y - 92, (int)m.X + 36, 46);
            ui.DrawPanel(sb, r, new Color(40, 30, 50, 220), new Color(255, 240, 200));
            ui.Text(sb, label, new Vector2(r.X + 18, r.Y + 13), Color.White);
        }

        // boss health
        var boss = World.All<Enemy>().FirstOrDefault(e => e is IBoss b && b.Awake && !b.Dying && World.InCurrentRoom(e.Pos)) as IBoss;
        BossNameShown = false;
        if (boss != null)
        {
            float frac = boss.HpFraction;
            int w = 520, h = 22;
            var r = new Rectangle(size.X / 2 - w / 2, size.Y - 54, w, h);
            if (_bannerTime <= 0) // the banner already names it
            {
                ui.TextCentered(sb, boss.BossName, new Vector2(size.X / 2f, r.Y - 20), new Color(255, 220, 200), 3);
                BossNameShown = true;
            }
            ui.Rect(sb, new Rectangle(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8), new Color(30, 20, 30));
            ui.Rect(sb, r, new Color(80, 40, 50));
            ui.Rect(sb, new Rectangle(r.X, r.Y, (int)(r.Width * frac), r.Height), boss.BarColour);
            ui.Rect(sb, new Rectangle(r.X, r.Y, (int)(r.Width * frac), 5), Color.White * 0.35f);
        }
    }

    /// <summary>A small map of the dungeon's rooms: visited rooms fill in as Pip explores.</summary>
    private void DrawMinimap(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var m = World.Map;
        int cols = m.W / Map.RoomW, rows = m.H / Map.RoomH;
        const int cw = 26, ch = 19, gap = 3;
        int w = cols * (cw + gap) + 14, h = rows * (ch + gap) + 14;
        var r = new Rectangle(size.X - w - 20, size.Y - h - 20, w, h);
        float a = HudFade(3, r);
        ui.DrawPanel(sb, r, new Color(30, 22, 40, 190) * a, new Color(255, 236, 200, 200) * a);
        bool bigKey = S.HasBigKey(m.Name);
        for (int ry = 0; ry < rows; ry++)
        for (int rx = 0; rx < cols; rx++)
        {
            // only cells that are real rooms (their centre tile is floor-ish)
            var c = m.RoomCentre(new Point(rx, ry));
            if (m[(int)c.X, (int)c.Y] == Tile.Void) continue;
            var cell = new Rectangle(r.X + 7 + rx * (cw + gap), r.Y + 7 + ry * (ch + gap), cw, ch);
            bool seen = S.Has($"room:{m.Name}:{rx},{ry}");
            bool here = World.CurrentRoom == new Point(rx, ry);
            bool boss = ry == 0 && rx == cols / 2;
            var col = here ? ((int)(World.Time * 3) % 2 == 0 ? new Color(250, 150, 60) : new Color(255, 200, 120))
                : seen ? new Color(200, 180, 160) : new Color(80, 70, 90);
            if (!seen && !here && !(boss && bigKey)) col *= 0.6f;
            ui.Rect(sb, cell, col * a);
            if (boss && (seen || bigKey)) ui.Rect(sb, new Rectangle(cell.Center.X - 4, cell.Center.Y - 4, 8, 8), new Color(220, 50, 70) * a);
        }
    }

    private int CounterWidth(Texture2D icon, string text)
    {
        int iw = icon.Width * 30 / icon.Height + 6;
        return iw + (text.Length > 0 ? (int)_app.Ui.Font.Measure(text, 3).X + 22 : 12);
    }

    private void DrawCounter(SpriteBatch sb, Texture2D icon, string text, ref int x, int y, float a)
    {
        int ih = 30, iw = icon.Width * ih / icon.Height;
        sb.Draw(icon, new Rectangle(x, y, iw, ih), Color.White * a);
        x += iw + 6;
        if (text.Length > 0)
        {
            _app.Ui.Text(sb, text, new Vector2(x, y + 5), Color.White * a, 3);
            x += (int)_app.Ui.Font.Measure(text, 3).X + 22;
        }
        else x += 12;
    }

    private void DrawSlot(SpriteBatch sb, Rectangle r, Texture2D icon, string key, bool enabled, float a)
    {
        var ui = _app.Ui;
        ui.DrawPanel(sb, r, new Color(255, 246, 224, 220) * a, new Color(60, 40, 50) * a);
        int s = r.Width - 24;
        sb.Draw(icon, new Rectangle(r.X + 12, r.Y + 10, s, s), Color.White * ((enabled ? 1 : 0.35f) * a));
        // the key badge grows to fit longer names (SPACE, START), hanging off the slot's corner
        int tw = (int)ui.Font.Measure(key, 2).X;
        int bw = Math.Max(34, tw + 22);
        var kr = new Rectangle(r.Right + 6 - bw, r.Bottom - 26, bw, 32);
        ui.DrawPanel(sb, kr, new Color(60, 40, 70) * a, new Color(255, 240, 200) * a);
        ui.Text(sb, key, new Vector2(kr.X + (bw - tw) / 2, kr.Y + 9), Color.White * a, 2);
    }

    /// <summary>
    /// Where a banner goes: the first of a few heights (a boss's name prefers low, an area's high) that
    /// covers nothing in view; failing that, the first that at least leaves Pip clear. It stays there.
    /// </summary>
    private int BannerHeight(Point size, int w, int h)
    {
        var heights = _bannerLow ? new[] { 440, 300, 120 } : new[] { 120, 440, 300 };
        Rectangle At(int y) => new(size.X / 2 - w / 2, y, w, h);
        foreach (var y in heights)
            if (!_hudCovers.Any(c => c.Intersects(At(y)))) return y;
        foreach (var y in heights)
            if (_hudCovers.Count == 0 || !_hudCovers[0].Intersects(At(y))) return y;
        return heights[0];
    }

    private void DrawBanner(SpriteBatch sb, Point size)
    {
        float a = MathHelper.Clamp(MathF.Min(_bannerTime, 3.2f - _bannerTime) * 2.5f, 0, 1);
        var ui = _app.Ui;
        var m = ui.Font.Measure(_bannerTitle, 5);
        int w = (int)m.X + 80;
        int h = string.IsNullOrEmpty(_bannerSub) ? 70 : 104;
        if (_bannerY < 0) _bannerY = BannerHeight(size, w, h);
        var r = new Rectangle(size.X / 2 - w / 2, _bannerY, w, h);
        BannerArea = r;
        ui.DrawPanel(sb, r, new Color(40, 30, 50) * (0.85f * a), new Color(255, 230, 170) * a);
        ui.Font.DrawCentered(sb, _bannerTitle, new Vector2(size.X / 2f, r.Y + 38), new Color(255, 236, 190) * a, 5);
        if (!string.IsNullOrEmpty(_bannerSub))
            ui.Font.DrawCentered(sb, _bannerSub, new Vector2(size.X / 2f, r.Y + 78), Color.White * a, 2);
    }

    private void DrawToast(SpriteBatch sb, Point size)
    {
        float a = MathHelper.Clamp(_toastTime * 3, 0, 1);
        var ui = _app.Ui;
        var m = ui.Font.Measure(_toast, 3);
        var r = new Rectangle((int)(size.X / 2 - m.X / 2 - 20), 130, (int)m.X + 40, 48);
        ui.DrawPanel(sb, r, new Color(40, 30, 50) * (0.85f * a), new Color(140, 230, 150) * a);
        ui.Text(sb, _toast, new Vector2(r.X + 20, r.Y + 14), Color.White * a);
    }

    private void DrawDialogue(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var d = _dlg;
        int w = Math.Min(1000, size.X - 80), h = 200;
        var r = new Rectangle(size.X / 2 - w / 2, size.Y - h - 30, w, h);
        ui.DrawPanel(sb, r);
        if (!string.IsNullOrEmpty(d.Speaker))
        {
            var nm = ui.Font.Measure(d.Speaker, 3);
            var nr = new Rectangle(r.X + 24, r.Y - 26, (int)nm.X + 36, 46);
            ui.DrawPanel(sb, nr, new Color(240, 128, 46), new Color(60, 40, 50));
            ui.Text(sb, d.Speaker, new Vector2(nr.X + 18, nr.Y + 13), Color.White);
        }
        var text = ui.Font.Wrap(d.Current, 3, w - 70);
        // wrapping only swaps spaces for line breaks, so the typed count maps straight across
        ui.Font.Draw(sb, text, new Vector2(r.X + 34, r.Y + 34), new Color(60, 40, 50), 3, false, maxChars: (int)d.Shown);

        bool done = d.Shown >= d.Current.Length;
        if (done && d.Choices != null && d.Pages.Count == 0)
        {
            for (int i = 0; i < d.Choices.Length; i++)
            {
                int step = Math.Min(320, (w - 100) / d.Choices.Length); // up to four answers fit on one line
                var pos = new Vector2(r.X + 70 + i * step, r.Bottom - 56);
                if (i == d.Selected) ui.Text(sb, ">", pos - new Vector2(28, 0), new Color(240, 128, 46));
                ui.Font.Draw(sb, d.Choices[i], pos, i == d.Selected ? new Color(240, 128, 46) : new Color(60, 40, 50), 3, false);
            }
        }
        else if (done)
        {
            // say which button moves things on, and whether there's more to come
            string hint = In.Label(Btn.Interact) + ": " + (d.Pages.Count > 0 ? "Next" : "Close");
            float bob = MathF.Sin(World.Time * 5) * 2;
            var m = ui.Font.Measure(hint, 2);
            ui.Font.Draw(sb, hint, new Vector2(r.Right - 34 - m.X, r.Bottom - 34 + bob), new Color(240, 128, 46), 2, false);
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

    private void DrawInventory(SpriteBatch sb, Point size)
    {
        if (_invPage == 1)
        {
            DrawQuests(sb, size);
            return;
        }
        var ui = _app.Ui;
        ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(20, 10, 30) * 0.6f);
        var r = new Rectangle(size.X / 2 - 560, size.Y / 2 - 300, 1120, 600);
        ui.DrawPanel(sb, r);
        var ink = new Color(60, 40, 50);
        ui.Font.DrawCentered(sb, "PIP'S PACK", new Vector2(r.X + 280, r.Y + 46), new Color(240, 128, 46), 4);

        int y = r.Y + 80;
        void Row(Texture2D icon, string name, string detail, bool have)
        {
            var c = have ? Color.White : Color.Black * 0.25f;
            sb.Draw(icon, new Rectangle(r.X + 44, y + 2, 38, 38 * icon.Height / icon.Width), c);
            ui.Font.Draw(sb, have ? name : "???", new Vector2(r.X + 100, y + 2), have ? ink : ink * 0.4f, 3, false);
            if (have && detail.Length > 0) ui.Font.Draw(sb, detail, new Vector2(r.X + 100, y + 27), new Color(100, 68, 84), 2, false);
            y += 42;
        }
        string here = World.Map.IsDungeon ? World.Map.Name : null;
        int keys = here != null ? S.Keys(here) : S.KeyRing.Values.Sum();
        bool anyBig = here != null ? S.HasBigKey(here) : S.HasBigKey("dungeon") || S.HasBigKey("icetemple") || S.HasBigKey("emberkeep") || S.HasBigKey("windspire");
        Row(ui.SwordIcon, "Rowan's Sword", "Slash with " + In.AllKeyLabels(Btn.Sword) + " (" + In.AllPadLabels(Btn.Sword) + ")", S.HasSword);
        Row(ui.ShieldIcon, "Wooden Shield", "Hold " + In.AllKeyLabels(Btn.Shield) + " (" + In.AllPadLabels(Btn.Shield) + ")", S.HasShield);
        Row(ui.BowIcon, "Bow", $"Arrows {S.Arrows}/{S.MaxArrows}" + (S.ActiveItem == "bow" ? "  (equipped)" : ""), S.HasBow);
        Row(ui.HookIcon, "Hookshot", "Reel to posts, grab foes" + (S.ActiveItem == "hookshot" ? "  (equipped)" : ""), S.HasHookshot);
        Row(ui.BombIcon, "Bombs", $"{S.Bombs}/{S.MaxBombs}. Blast cracked walls" + (S.ActiveItem == "bombs" ? "  (equipped)" : ""), S.HasBombs);
        Row(ui.FanIcon, "Gale Fan", "Gust foes, pinwheels, leaves" + (S.ActiveItem == "fan" ? "  (equipped)" : ""), S.HasFan);
        Row(ui.KeyIcon, "Small Keys", here != null ? $"Holding {keys} for this place" : $"Holding {keys}", keys > 0 || S.Flags.Any(f => f.StartsWith("door:")));
        Row(ui.BigKeyIcon, "Big Key", "Opens a guardian's door", anyBig);
        Row(ui.SunIcon, "Sunstone", "The meadow's light", S.Has("got:sunstone"));
        Row(ui.SnowIcon, "Snowheart", "The mountain's frozen heart", S.Has("got:snowheart"));
        Row(ui.EmberIcon, "Emberstone", "The volcano's fire", S.Has("got:emberstone"));
        Row(ui.GaleIcon, "Galestone", "The isles' living wind", S.Has("got:galestone"));
        ui.Font.Draw(sb, $"Gems: {S.Gems}    Hearts: {S.MaxHp / 2}", new Vector2(r.X + 590, r.Bottom - 72), ink, 3, false);

        // right column: quest + controls
        int rx = r.X + 590;
        ui.Rect(sb, new Rectangle(rx - 30, r.Y + 30, 3, r.Height - 60), ink * 0.3f);
        ui.Font.Draw(sb, "GOAL", new Vector2(rx, r.Y + 34), new Color(240, 128, 46), 3, false);
        ui.Font.Draw(sb, ui.Font.Wrap(QuestHint(), 2, 470), new Vector2(rx, r.Y + 70), ink, 2, false);
        ui.Font.Draw(sb, "CONTROLS   KEYBOARD / GAMEPAD", new Vector2(rx, r.Y + 196), new Color(240, 128, 46), 2, false);
        var lines = new List<string> { "MOVE".PadRight(12) + "WASD, ARROWS".PadRight(14) + "/ STICK, D-PAD" };
        foreach (var b in Bindings.Remappable)
            lines.Add(Bindings.ActionName(b).ToUpperInvariant().PadRight(12) + In.AllKeyLabels(b).PadRight(14) + "/ " + In.AllPadLabels(b));
        lines.Add("FULLSCREEN".PadRight(12) + "F11");
        lines.Add("");
        lines.Add("CHANGE THESE: PAUSE > CONTROLS");
        string controls = string.Join("\n", lines);
        ui.Font.Draw(sb, controls, new Vector2(rx, r.Y + 228), ink, 2, false);
        ui.Font.DrawCentered(sb, "< LEFT / RIGHT: SIDE QUESTS >", new Vector2(r.Center.X, r.Bottom - 22), new Color(100, 68, 84), 2);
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
        if (log.Count == 0)
            ui.Font.Draw(sb, ui.Font.Wrap("No requests yet. Villagers sometimes need a hand: talk to everyone you meet!", 2, 560), new Vector2(r.X + 50, y), ink, 2, false);
        foreach (var q in log)
        {
            ui.Font.Draw(sb, (q.Done ? "* " : "- ") + q.Title, new Vector2(r.X + 50, y), q.Done ? new Color(70, 150, 80) : ink, 3, false);
            ui.Font.Draw(sb, ui.Font.Wrap(q.Status, 2, 600), new Vector2(r.X + 80, y + 30), new Color(100, 68, 84), 2, false);
            y += 84;
        }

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
        ui.Font.DrawCentered(sb, "< LEFT / RIGHT: ITEMS >", new Vector2(r.Center.X, r.Bottom - 28), new Color(100, 68, 84), 2);
    }

    private string QuestHint()
    {
        if (!S.HasSword) return "Visit Elder Rowan. His house is west of the village well.";
        if (!S.Has("brambles_cut")) return "Cut through the brambles at the north fence, then head north across the meadow.";
        if (S.Has("got:galestone")) return "All four stones are safe. The winds blow kindly again.";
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
