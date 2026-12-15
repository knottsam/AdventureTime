using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

public enum ItemKind { Heart, GemGreen, GemBlue, GemRed, Arrows, Key, BigKey, Bow, HeartContainer, Sunstone, GemHoard, Hookshot, Snowheart, Bombs, BombBag, Emberstone, HeartPiece, Lure, FrostLily, Purse, Pickaxe, FireOpal, GaleFan, Galestone, Kite, EmberOre, JumpFeather, Moonpetal, CharmClover, CharmSwift, CharmWhirl, CharmCloud, CharmLodestone, CharmHearty, CharmGuard, Shell, GoldenShell, Flippers, Tidestone, LensPiece, DungeonMap, Compass }

// ---------------------------------------------------------------- NPCs & signs
public sealed class Npc : Entity
{
    public Mesh Mesh;
    public string Name;
    public Func<GameWorld, Npc, bool> OnTalk; // returns true if it handled the conversation itself
    public Func<GameWorld, string[]> Lines;
    private float _baseFacing;
    private float _talkTurn;

    public Npc(string name, Mesh mesh, Vector2 pos, float facing, Func<GameWorld, string[]> lines)
    {
        Name = name;
        Mesh = mesh;
        Pos = pos;
        Facing = facing;
        _baseFacing = facing;
        Lines = lines;
        Solid = true;
        Radius = 0.4f;
    }

    public override bool CanInteract => true;

    public override void Interact()
    {
        _talkTurn = 4f;
        Facing = AngleOf(W.Player.Pos - Pos);
        PlaySound("talk");
        if (World.Quests.Talk(W, this)) return;
        if (OnTalk != null && OnTalk(W, this)) return;
        W.App.Play.Say(Name, Lines(W));
    }

    public override void Update(float dt)
    {
        if (_talkTurn > 0)
        {
            _talkTurn -= dt;
            if (_talkTurn <= 0) Facing = _baseFacing;
        }
        else if (Vector2.Distance(W.Player.Pos, Pos) < 2.5f)
        {
            float target = AngleOf(W.Player.Pos - Pos);
            Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(target - Facing) * MathF.Min(1, dt * 6));
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.45f);
        float bob = MathF.Sin(W.Time * 2.2f + Pos.X) * 0.025f;
        float squash = 1 + MathF.Sin(W.Time * 2.2f + Pos.X) * 0.02f;
        r.Draw(Mesh, Matrix.CreateScale(1, squash, 1) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, bob * 0.2f, Pos.Y));
    }
}

public sealed class SignPost : Entity
{
    private readonly string _text;

    public SignPost(Vector2 pos, string text)
    {
        Pos = pos;
        _text = text;
        Solid = true;
        Radius = 0.3f;
    }

    public override bool CanInteract => true;
    public override string InteractLabel => "Read";

    public override void Interact()
    {
        PlaySound("talk");
        W.App.Play.Say("", new[] { _text });
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.3f);
        r.Draw(Models.Sign, Root());
    }
}

/// <summary>One of Old Pell's owl perches (see <see cref="OwlPost"/>): found, it flies Pip to any other perch found.</summary>
public sealed class OwlPerch : Entity
{
    public readonly string Land;
    private float _look;

    public OwlPerch(string land, Vector2 pos)
    {
        Land = land;
        Pos = pos;
        Solid = true;
        Radius = 0.3f;
    }

    public override bool CanInteract => true;
    public override string InteractLabel => "Perch";

    private bool OwlHome => W.Save.Has(OwlPost.FoundFlag(Land)) && OwlPost.Known(W.Save);

    public override void Interact()
    {
        var s = W.Save;
        var play = W.App.Play;
        bool first = !s.Has(OwlPost.FoundFlag(Land));
        s.Set(OwlPost.FoundFlag(Land));
        if (!OwlPost.Known(s))
        {
            PlaySound("talk");
            play.Say("", new[] { "An old wooden perch, its crossbar worn smooth by talons. Something roosts here, now and then." });
            return;
        }
        var others = OwlPost.Perches.Where(p => p.Land != Land && s.Has(OwlPost.FoundFlag(p.Land))).ToList();
        if (first)
        {
            PlaySound("secret");
            play.Say("", new[]
            {
                "A little brown owl drops onto the perch and blinks at Pip. Pell's owls will know this place now.",
                others.Count == 0 ? "There are perches in the other lands too. Find another, and the owls will fly Pip between them." : "",
            }.Where(l => l != "").ToArray(), () => { if (others.Count > 0) AskWhere(others); });
            return;
        }
        if (others.Count == 0)
        {
            PlaySound("talk");
            play.Say("Owl", new[] { "Hoo. No other perch yet. Find one in another land, and I'll take you there." });
            return;
        }
        AskWhere(others);
    }

    private void AskWhere(List<(string Land, Point Tile, string Name)> others)
    {
        PlaySound("talk");
        var choices = others.Select(p => p.Name).Append("Stay here").ToArray();
        W.App.Play.Ask("Owl", "Hoo? Where to?", choices, i =>
        {
            if (i >= others.Count) return;
            var to = others[i].Land;
            W.App.Audio.Play("gust");
            W.App.Play.WarpTo(to, OwlPost.Landing(to), MathHelper.Pi);
        });
    }

    public override void Update(float dt)
    {
        // the owl turns its head to keep an eye on Pip
        var d = W.Player.Pos - Pos;
        float want = d.LengthSquared() < 25 ? MathF.Atan2(d.X, d.Y) : 0;
        _look += MathHelper.WrapAngle(want - _look) * Math.Min(1, dt * 4);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.35f);
        r.Draw(Models.OwlPerch, Root());
        if (OwlHome)
        {
            float bob = MathF.Max(0, MathF.Sin(W.Time * 1.3f + Pos.X)) * 0.03f;
            r.Draw(Models.PerchOwl, Matrix.CreateRotationY(_look) * Matrix.CreateTranslation(Pos.X, 1.12f + bob, Pos.Y));
        }
    }
}

// ---------------------------------------------------------------- chests
public sealed class Chest : Entity
{
    public readonly string Id;
    public readonly ItemKind Item;
    public readonly bool Big;
    public bool Hidden;
    private bool _open;
    private float _lid;
    private float _appear = 1;

    public Chest(string id, Vector2 pos, ItemKind item, bool big = false, bool hidden = false)
    {
        Id = id;
        Pos = pos;
        Item = item;
        Big = big;
        Hidden = hidden;
        Solid = !hidden;
        Radius = big ? 0.5f : 0.4f;
    }

    public override void Added()
    {
        if (W.Save.Has("chest:" + Id))
        {
            _open = true;
            _lid = 1;
            Hidden = false;
            Solid = true;
        }
        else if (W.Save.Has("reveal:" + Id))
        {
            Hidden = false;
            Solid = true;
        }
    }

    public void Reveal()
    {
        if (!Hidden) return;
        Hidden = false;
        Solid = true;
        _appear = 0;
        W.Save.Set("reveal:" + Id);
        W.Poof(new Vector3(Pos.X, 0.4f, Pos.Y));
        PlaySound("secret");
        // move Pip off it if standing on it, to the nearest spot clear of it and of everything else (never into a wall)
        var p = W.Player;
        bool onIt = MathF.Abs(p.Pos.X - Pos.X) < CollHalf.X + p.Radius && MathF.Abs(p.Pos.Y - Pos.Y) < CollHalf.Y + p.Radius;
        if (onIt && W.NearestClear(p.Pos, p.Radius, p) is Vector2 clear) p.Pos = clear;
    }

    public override bool CanInteract => !Hidden && !_open;
    public override string InteractLabel => "Open";

    public override void Interact()
    {
        _open = true;
        W.Save.Set("chest:" + Id);
        PlaySound("chest");
        W.App.Play.GiveItem(Item, true);
    }

    public override void Update(float dt)
    {
        if (_open && _lid < 1) _lid = MathF.Min(1, _lid + dt * 4);
        if (_appear < 1) _appear = MathF.Min(1, _appear + dt * 3);
    }

    public override void Draw(Renderer3D r)
    {
        if (Hidden) return;
        float s = _appear < 1 ? 0.3f + _appear * 0.7f : 1f;
        var root = Root(s);
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), Big ? 0.7f : 0.55f);
        r.Draw(Big ? Models.BigChestBase : Models.ChestBase, root);
        float hingeZ = Big ? -0.364f : -0.28f;
        float hingeY = Big ? 0.572f : 0.44f;
        r.Draw(Big ? Models.BigChestLid : Models.ChestLid,
            Matrix.CreateRotationX(-_lid * 1.9f) * Matrix.CreateTranslation(0, hingeY, hingeZ) * root);
    }
}

// ---------------------------------------------------------------- dungeon doors
public enum DoorKind { Shutter, Locked, Boss }

public sealed class Door : Entity
{
    public readonly DoorKind Kind;
    public readonly string Id;
    public readonly bool Vertical; // true for doors in east/west walls
    public Func<GameWorld, bool> OpenCondition; // shutters: open when true
    public bool StartsOpen = true;               // shutters: open until the hero is inside the room
    public bool Open;
    public bool Low; // sits in a low south wall: drawn as a short gate so it doesn't hide the room
    private float _openAnim;
    private Point _room;
    private Vector2 _home;   // where it was placed: in the wall of the room it belongs to
    private Point _far;      // the room on the other side of the doorway
    private Vector2 _mirror; // where it's drawn (and stands) while Pip is in that far room: in the far room's own wall
    /// <summary>True while it stands in the far room's wall because Pip is on that side.</summary>
    public bool Mirrored => Pos != _home;

    public Door(DoorKind kind, string id, Vector2 pos, bool vertical)
    {
        Kind = kind;
        Id = id;
        Pos = pos;
        Vertical = vertical;
        Solid = true;
        Half = vertical ? new Vector2(0.5f, 1.0f) : new Vector2(1.0f, 0.5f);
        Radius = 0.5f;
        Persistent = true;
    }

    public override void Added()
    {
        _room = W.Map.RoomOf(Pos);
        // a door belongs to one room's wall, but each room has its own wall either side of the doorway:
        // seen from the far room it would sit a tile behind that room's wall, so it steps across
        _home = Pos;
        var cell = Map.CellOf(Pos); // the wall's side is found within its cell, which in a big room isn't the whole room
        float lx = Pos.X - cell.X * Map.RoomW, ly = Pos.Y - cell.Y * Map.RoomH;
        var step = Vertical ? new Vector2(lx < Map.RoomW / 2f ? -1 : 1, 0) : new Vector2(0, ly < Map.RoomH / 2f ? -1 : 1);
        _mirror = Pos + step;
        _far = W.Map.RoomOf(_mirror);
        if (Kind != DoorKind.Shutter && W.Save.Has("door:" + Id)) SetOpen(true, true);
        if (Kind == DoorKind.Shutter) SetOpen(StartsOpen || (OpenCondition?.Invoke(W) ?? true), true);
    }

    public void SetOpen(bool open, bool instant = false)
    {
        if (Open == open) return;
        Open = open;
        Solid = !open;
        if (instant) _openAnim = open ? 1 : 0;
        else PlaySound(open ? "door" : "shut");
    }

    public override bool CanInteract => !Open && Kind != DoorKind.Shutter;
    public override string InteractLabel => "Open";

    public override void Interact() => TryUnlock();

    private void TryUnlock()
    {
        if (Kind == DoorKind.Locked)
        {
            if (W.Save.Keys(W.Map.Name) > 0)
            {
                W.Save.AddKeys(W.Map.Name, -1);
                W.Save.Set("door:" + Id);
                SetOpen(true);
                PlaySound("unlock");
            }
            else W.App.Play.Say("", new[] { "It's locked tight. A small key would open it." });
        }
        else if (Kind == DoorKind.Boss)
        {
            if (W.Save.HasBigKey(W.Map.Name))
            {
                W.Save.Set("door:" + Id);
                SetOpen(true);
                PlaySound("unlock");
            }
            else W.App.Play.Say("", new[] { "A great door, sealed with an eye-shaped lock. You'll need the Big Key." });
        }
    }

    public override void Update(float dt)
    {
        Pos = W.Map.IsDungeon && W.CurrentRoom == _far ? _mirror : _home;
        _openAnim = MathHelper.Clamp(_openAnim + (Open ? dt : -dt) * 3.5f, 0, 1);
        if (Kind != DoorKind.Shutter) return;
        bool cond = OpenCondition?.Invoke(W) ?? true;
        if (cond)
        {
            if (!Open) PlaySound("clear"); // the room has been cleared
            SetOpen(true);
            return;
        }
        // close once the hero is properly inside the room this door belongs to
        var p = W.Player;
        if (Open && W.CurrentRoom == _room && W.RoomTransition <= 0 && W.Map.RoomOf(p.Pos) == _room && Vector2.Distance(p.Pos, Pos) > 1.8f)
            SetOpen(false);
    }

    public override void Draw(Renderer3D r)
    {
        if (_openAnim >= 1) return;
        var m = Kind switch
        {
            DoorKind.Locked => Models.LockedDoor,
            DoorKind.Boss => Models.BossDoor,
            _ => Models.ShutterDoor,
        };
        float sink = -_openAnim * 1.5f;
        // in a south wall it's drawn low, so it doesn't hide the room: its own low wall, or the far room's when seen from there
        bool low = Mirrored && !Vertical ? Pos.Y < _home.Y : Low;
        var world = Matrix.CreateScale(1, low ? 0.35f : 1f, 1) * Matrix.CreateRotationY(Vertical ? MathHelper.PiOver2 : 0) * Matrix.CreateTranslation(Pos.X, sink, Pos.Y);
        r.Draw(m, world);
    }
}

// ---------------------------------------------------------------- puzzles
public sealed class PushBlock : Entity
{
    private Vector2 _from, _to;
    private float _slide = 1;
    public bool Locked; // once on a switch, some puzzles lock the block in place
    /// <summary>What it's drawn as: a stone block, or (in the Undercroft) a block of ice.</summary>
    public Mesh Model = Models.PushBlock;
    public int Pushes;

    public PushBlock(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.5f;
    }

    public void TryPush(Vector2 dir)
    {
        if (_slide < 1 || Locked) return;
        var dest = Pos + dir;
        // destination tile must be open floor (not a pit/wall) and free of solid entities
        var t = W.TileAt(dest);
        if (Map.IsSolid(t) || Map.IsHole(t)) return;
        Solid = false;
        bool blocked = W.BoxBlocked(dest, 0.45f, this);
        Solid = true;
        if (blocked) return;
        _from = Pos;
        _to = dest;
        _slide = 0;
        _dir = dir;
        Pushes++;
        PlaySound("push");
    }

    private Vector2 _dir;

    /// <summary>On ice a pushed block keeps gliding until something stops it.</summary>
    private void ContinueSlide()
    {
        if (W.TileAt(Pos) != Tile.Ice || Locked) return;
        var dest = Pos + _dir;
        var t = W.TileAt(dest);
        if (Map.IsSolid(t) || Map.IsHole(t)) return;
        Solid = false;
        bool blocked = W.BoxBlocked(dest, 0.45f, this);
        Solid = true;
        if (blocked) return;
        _from = Pos;
        _to = dest;
        _slide = 0;
    }

    public override void Update(float dt)
    {
        if (_slide < 1)
        {
            bool gliding = W.TileAt(_from) == Tile.Ice;
            _slide = MathF.Min(1, _slide + dt * (gliding ? 7f : 2.5f));
            Pos = Vector2.Lerp(_from, _to, _slide);
            if (_slide >= 1)
            {
                Pos = _to;
                ContinueSlide();
            }
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.Draw(Model, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
    }
}

public sealed class FloorSwitch : Entity
{
    public readonly string Id;
    public bool Pressed;
    public bool Sticky = true;     // stays down once pressed
    public bool BlockOnly;
    public bool IceCovers;          // at the bottom of a pool that freezes: ice hides it as well as water
    public Action<GameWorld> OnPress;

    /// <summary>Under water (or ice, for a switch it covers) it can be seen but not stood on.</summary>
    private bool Covered => W.TileAt(Pos) == Tile.Water || IceCovers && W.TileAt(Pos) == Tile.Ice;

    public FloorSwitch(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Radius = 0.4f;
    }

    public override void Added()
    {
        if (Sticky && W.Save.Has("switch:" + Id)) Pressed = true;
    }

    public override void Update(float dt)
    {
        if (Pressed && Sticky) return;
        bool down = false;
        foreach (var b in W.All<PushBlock>())
            if (Vector2.Distance(b.Pos, Pos) < 0.3f)
            {
                down = true;
                if (Sticky) b.Locked = true;
            }
        // under water (a flooded basin in the Mirewood Sanctum) a switch can't be stood on
        if (!BlockOnly && Vector2.Distance(W.Player.Pos, Pos) < 0.45f && !Covered) down = true;
        if (down && !Pressed)
        {
            Pressed = true;
            PlaySound("switch");
            if (Sticky) W.Save.Set("switch:" + Id);
            OnPress?.Invoke(W);
        }
        else if (!down && !Sticky) Pressed = false;
    }

    public override void Draw(Renderer3D r)
    {
        if (Covered) { r.Draw(Pressed ? Models.SwitchDown : Models.SwitchUp, Matrix.CreateTranslation(Pos.X, -0.32f, Pos.Y), outline: false); return; } // glimpsed under the water
        r.Draw(Pressed ? Models.SwitchDown : Models.SwitchUp, Matrix.CreateTranslation(Pos.X, 0, Pos.Y), outline: false);
    }
}

/// <summary>A stone eye set into a wall. Shoot it with an arrow and it shuts.</summary>
public sealed class EyeSwitch : Entity
{
    public readonly string Id;
    public bool Shut;
    public float ReopenAfter; // 0 = stays shut; otherwise reopens after this many seconds unless the group is solved
    private float _timer;
    public Action<GameWorld> OnShut;
    public Func<GameWorld, bool> Solved;

    public EyeSwitch(string id, Vector2 pos, float facing)
    {
        Id = id;
        Pos = pos;
        Facing = facing;
        Solid = true;
        Radius = 0.45f;
    }

    public override void Added()
    {
        if (W.Save.Has("eye:" + Id)) Shut = true;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (Shut) return false;
        if (hit.Kind != HitKind.Arrow)
        {
            PlaySound("clink");
            return false;
        }
        Shut = true;
        _timer = ReopenAfter;
        PlaySound("eye");
        W.Burst(new Vector3(Pos.X, 0.7f, Pos.Y), new Color(120, 240, 140), 10, 2.5f, 0.1f, true);
        if (ReopenAfter <= 0) W.Save.Set("eye:" + Id);
        OnShut?.Invoke(W);
        return true;
    }

    public override void Update(float dt)
    {
        if (Shut && ReopenAfter > 0 && !(Solved?.Invoke(W) ?? false))
        {
            _timer -= dt;
            if (_timer <= 0)
            {
                Shut = false;
                PlaySound("tick");
            }
        }
    }

    public override void Draw(Renderer3D r)
    {
        bool blink = Shut && ReopenAfter > 0 && _timer < 1.2f && !(Solved?.Invoke(W) ?? false) && (int)(_timer * 8) % 2 == 0;
        r.Draw(Shut && !blink ? Models.EyeSwitchClosed : Models.EyeSwitchOpen, Root());
    }
}

/// <summary>Bushes and pots: cut or smash them with the sword for a chance at a drop.</summary>
public sealed class Breakable : Entity
{
    private readonly bool _pot;
    private readonly ItemKind? _forced;

    public Breakable(Vector2 pos, bool pot, ItemKind? drop = null)
    {
        Pos = pos;
        _pot = pot;
        _forced = drop;
        Solid = true;
        Radius = 0.42f;
        Facing = (pos.X * 7.3f + pos.Y * 3.1f) % MathHelper.TwoPi;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword && hit.Kind != HitKind.Arrow && hit.Kind != HitKind.Explosion && hit.Kind != HitKind.Hook) return false;
        Dead = true;
        var at = new Vector3(Pos.X, 0.35f, Pos.Y);
        if (_pot)
        {
            W.Burst(at, new Color(200, 110, 70), 12, 3f, 0.12f);
            PlaySound("smash");
        }
        else
        {
            W.Burst(at, new Color(90, 190, 90), 14, 3f, 0.1f);
            W.Burst(at, new Color(60, 150, 70), 6, 2f, 0.08f);
            PlaySound("cut");
        }
        Pickup.DropRandom(W, Pos, _forced, _pot ? 0.55f : 0.35f);
        return true;
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.45f, 0.7f);
        r.Draw(_pot ? Models.Pot : Models.BushMesh, Root(_pot ? 1f : 1.05f));
    }
}

/// <summary>Decorative fire (torches and braziers) that flickers.</summary>
public sealed class Fire : Entity
{
    private readonly bool _brazier;
    /// <summary>Always burning: an arrow flown through it catches fire.</summary>
    public bool Burning => true;

    public Fire(Vector2 pos, bool brazier)
    {
        Pos = pos;
        _brazier = brazier;
        Solid = true;
        Radius = brazier ? 0.42f : 0.2f;
    }

    public override void Draw(Renderer3D r)
    {
        float f = 1 + MathF.Sin(W.Time * 17 + Pos.X * 3) * 0.12f + MathF.Sin(W.Time * 29 + Pos.Y) * 0.08f;
        if (_brazier)
        {
            r.Draw(Models.Brazier, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
            r.Draw(Models.Flame, Matrix.CreateScale(1.6f, 1.6f * f, 1.6f) * Matrix.CreateRotationY(W.Time * 2) * Matrix.CreateTranslation(Pos.X, 0.35f, Pos.Y), flash: 0.35f, outline: false);
        }
        else
        {
            r.Draw(Models.Torch, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
            r.Draw(Models.Flame, Matrix.CreateScale(1, f, 1) * Matrix.CreateRotationY(W.Time * 2) * Matrix.CreateTranslation(Pos.X, 0.88f, Pos.Y), flash: 0.35f, outline: false);
        }
        if (W.Rng.NextDouble() < 0.05)
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(Pos.X, _brazier ? 0.9f : 1.2f, Pos.Y),
                Vel = new Vector3(0, 1.2f, 0),
                Color = Pal.Flame,
                Size = 0.07f,
                Life = 0.6f,
                MaxLife = 0.6f,
                Gravity = -0.5f,
                Glow = true,
            });
    }
}

/// <summary>Invisible logic: runs a check every frame and fires once.</summary>
public sealed class Trigger : Entity
{
    private readonly Func<GameWorld, bool> _cond;
    private readonly Action<GameWorld> _act;
    private readonly string _flag;

    public Trigger(Vector2 roomPos, string flag, Func<GameWorld, bool> cond, Action<GameWorld> act)
    {
        Pos = roomPos;
        _flag = flag;
        _cond = cond;
        _act = act;
        Radius = 0.01f;
    }

    public override void Added()
    {
        if (_flag != null && W.Save.Has(_flag)) Dead = true;
    }

    public override void Update(float dt)
    {
        if (W.RoomTransition > 0) return;
        if (_cond(W))
        {
            if (_flag != null) W.Save.Set(_flag);
            _act(W);
            Dead = true;
        }
    }

    public override void Draw(Renderer3D r) { }
}
