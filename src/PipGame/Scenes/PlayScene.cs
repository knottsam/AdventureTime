using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>
/// The in-game scene: the world plus HUD, dialogue, item-get, pause, inventory and game-over overlays.
/// This file has its life cycle, update, draw and saving; the rest is in PlayScene.Dialogue, .Hud,
/// .Items and .Menus.
/// </summary>
public sealed partial class PlayScene : IScene
{
    private readonly PipApp _app;
    public GameWorld World;

    // overlays
    private enum Overlay { None, Pause, Controls, Inventory, GameOver, OwlMap }
    private Overlay _overlay;
    private int _menuSel;
    private float _fade;          // 0 = clear, 1 = black
    private int _fadeDir;         // 1 fading out, -1 fading in
    private Action _onFadedOut;
    private Color _fadeColor = Color.Black;
    private float _lowHpTimer;

    public PlayScene(PipApp app)
    {
        _app = app;
    }

    private SaveData S => _app.Save;
    private Input In => _app.Input;
    public bool HasOverlay => _overlay != Overlay.None;
    public bool Busy => _dlg != null || _overlay != Overlay.None || _fade > 0.01f;

    // ------------------------------------------------------------ lifecycle
    public void Begin(string map, Vector2 pos, float facing, bool intro, bool chapter2Intro = false, bool chapter3Intro = false, bool chapter4Intro = false, bool chapter5Intro = false, bool chapter6Intro = false)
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
        if (chapter6Intro)
        {
            Say("", new[]
            {
                "The first Festival of Five Stones. Lanterns hang over Bramblewick's square, and the five stones glow side by side on their plinth.",
                "At midnight, a black shape drops out of the sky. A crow in a pointed hat snatches up the stones, all five, and is gone before anyone can shout.",
                "By morning the colour has drained from everything: the grass, the sky, the flowers. Wren saw which way he flew. North, towards the Sunken Ruin...",
            });
        }
        if (chapter5Intro)
        {
            Say("", new[]
            {
                "The autumn fair is barely over when the rain begins. It rains for nine days without stopping.",
                "Word comes up the south road: the brook has burst its banks, and Reedholm is up to its doorsteps in water.",
                "And out in the marsh, where no building ever stood, something old and green has risen from the flood...",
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
        if (Maps.Lands.Contains(World.Map.Name)) _lastLand = World.Map;
        if (World.Map.IsDungeon && Vector2.Distance(pos, Maps.BossCheckpoint(map)) < 0.01f)
        {
            // Pip fought through this room to reach the boss door: don't refill it on a respawn.
            var room = World.Map.RoomOf(pos);
            foreach (var e in World.All<Enemy>().ToList())
                if (World.Map.RoomOf(e.Pos) == room) e.Dead = true;
        }
        if (map == "dungeon") S.Set("visited_ruin");
        if (map == "emberkeep") S.Set("visited_emberkeep");
        if (map == "galeisles") S.Set("visited_isles");
        _app.Audio.PlayMusic(World.Map.MusicAt(World.Player.Pos));
        Banner(World.Map.DisplayName, map == "dungeon" ? "" : "");
        World.RoomEntered += _ => AutoSave();
        AutoSave();
    }

    public void WarpTo(string map, Vector2 pos, float facing)
    {
        if (_fadeDir == 1) return;
        StartFade(() => LoadMap(map, pos, facing));
    }

    /// <summary>Fades out, moves Pip within this map (stairs, a drop), and fades back in.</summary>
    public bool MoveWithin(Vector2 pos, float facing, Action then = null)
    {
        if (_fadeDir == 1) return false;
        StartFade(() => { World.Relocate(pos, facing); then?.Invoke(); });
        return true;
    }

    public bool Fading => _fadeDir != 0;

    private void StartFade(Action atBlack, Color? color = null)
    {
        _fadeColor = color ?? Color.Black;
        _fadeDir = 1;
        _onFadedOut = atBlack;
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
            case Overlay.OwlMap:
                UpdateOwlMap();
                return;
            case Overlay.Inventory:
                {
                    // pages: items, the map, side quests, charms once Pip has one, and controls
                    int pages = PackPageList.Length;
                    if (_invPage >= pages) _invPage = 0;
                    if (In.Pressed(Btn.Right) || In.Pressed(Btn.Swap)) { _invPage = (_invPage + 1) % pages; _app.Audio.Play("menu"); }
                    else if (In.Pressed(Btn.Left)) { _invPage = (_invPage + pages - 1) % pages; _app.Audio.Play("menu"); }
                    else if (PackPageList[_invPage] == "charms" && UpdateCharms()) return;
                }
                if (In.Pressed(Btn.Inventory) || In.Pressed(Btn.Back) || In.Pressed(Btn.Pause) || (In.Pressed(Btn.Confirm) && PackPageList[_invPage % PackPageList.Length] != "charms"))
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
        // walking into or out of a part of the land with its own track (a battle theme or anything else played over the land's music stays)
        var playing = _app.Audio.CurrentMusic;
        if (World.Map.MusicAreas.Count > 0 && playing != null && World.Map.OwnsMusic(playing))
        {
            var want = World.Map.MusicAt(p.Pos, playing);
            if (want != playing) _app.Audio.PlayMusic(want);
        }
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

    // ------------------------------------------------------------ draw
    public void Draw(SpriteBatch sb, Point size)
    {
        _app.GraphicsDevice.Clear(World.Map.ClearColor);
        World.Draw(_app.Renderer, size.X / (float)size.Y);

        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend, transformMatrix: _app.UiTransform);
        // the HUD, banners and toasts stay out from under the full-screen menus
        bool menu = _overlay is Overlay.Pause or Overlay.Controls or Overlay.Inventory or Overlay.OwlMap;
        if (!menu) DrawHud(sb, size);
        BannerArea = null;
        if (_bannerTime > 0 && !menu) DrawBanner(sb, size);
        if (_toastTime > 0 && !menu) DrawToast(sb, size);
        if (_dlg != null) DrawDialogue(sb, size);
        switch (_overlay)
        {
            case Overlay.Pause: DrawPause(sb, size); break;
            case Overlay.Controls: DrawControls(sb, size); break;
            case Overlay.Inventory: DrawInventory(sb, size); break;
            case Overlay.OwlMap: DrawOwlMap(sb, size); break;
            case Overlay.GameOver: DrawGameOver(sb, size); break;
        }
        if (_fade > 0) _app.Ui.Rect(sb, new Rectangle(0, 0, size.X, size.Y), _fadeColor * MathHelper.Clamp(_fade, 0, 1));
        sb.End();
    }
}
