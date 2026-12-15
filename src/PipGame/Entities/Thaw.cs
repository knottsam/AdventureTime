using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A cold brazier in the Glacier Temple's Undercroft, rimed with frost. A burning arrow (flown through a torch first),
/// the Ember Blade or a bomb's blast lights it, and its room thaws: the ice floors melt to water and the ice blocks float
/// (see <see cref="Undercroft"/>). It burns until the room's frost crystal is struck.
/// </summary>
public sealed class ColdBrazier : Entity
{
    public readonly Point Room;
    private float _flare;

    public ColdBrazier(Vector2 pos, Point room)
    {
        Pos = pos;
        Room = room;
        Solid = true;
        Radius = 0.42f;
    }

    public bool Lit => W != null && Undercroft.Thawed(W.Save, Room);
    public override bool Hittable => !Lit;
    public override bool CanInteract => !Lit;
    public override string InteractLabel => "Look";
    public override void Interact() => W.App.Play.Say("", new[] { "A cold brazier, white with frost. The sticks in it would take a flame, if one could be got to them." });

    public override bool TakeHit(Hit hit)
    {
        if (Lit) return false;
        if (!(hit.Flame || hit.Blade && hit.Kind == HitKind.Sword || hit.Kind == HitKind.Explosion))
        {
            W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(236, 248, 255), 5, 1.5f, 0.06f);
            PlaySound("clink", 0.6f);
            return hit.Kind == HitKind.Arrow; // a cold arrow just stops in the frost
        }
        _flare = 1;
        PlaySound("flame");
        W.Burst(new Vector3(Pos.X, 0.7f, Pos.Y), Pal.Flame, 16, 3f, 0.1f, true);
        Undercroft.SetThawed(W, Room, true);
        return true;
    }

    public override void Update(float dt) => _flare = MathF.Max(0, _flare - dt);

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.Draw(Models.ColdBrazier, at);
        if (!Lit) { r.Draw(Models.FrostCap, at); return; }
        float f = 1 + MathF.Sin(W.Time * 17 + Pos.X * 3) * 0.12f + MathF.Sin(W.Time * 29 + Pos.Y) * 0.08f + _flare * 0.6f;
        r.Draw(Models.Flame, Matrix.CreateScale(1.6f, 1.6f * f, 1.6f) * Matrix.CreateRotationY(W.Time * 2) * Matrix.CreateTranslation(Pos.X, 0.42f, Pos.Y), flash: 0.35f, outline: false);
        if (W.Rng.NextDouble() < 0.06) W.Burst(new Vector3(Pos.X, 1.0f, Pos.Y), Pal.Flame, 1, 1.2f, 0.07f, true);
    }
}

/// <summary>A frost crystal: struck with the sword, it puts out its room's brazier and freezes the room again.</summary>
public sealed class FrostCrystal : Entity
{
    public readonly Point Room;
    public int Strikes;
    private float _ring;

    public FrostCrystal(Vector2 pos, Point room)
    {
        Pos = pos;
        Room = room;
        Solid = true;
        Radius = 0.36f;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword) return false; // only a blow sets it singing
        Strikes++;
        _ring = 1;
        PlaySound("shard");
        W.Burst(new Vector3(Pos.X, 0.9f, Pos.Y), new Color(210, 240, 255), 14, 3f, 0.08f, true);
        if (Undercroft.Thawed(W.Save, Room)) Undercroft.SetThawed(W, Room, false);
        return true;
    }

    public override void Update(float dt) => _ring = MathF.Max(0, _ring - dt * 1.5f);

    public override void Draw(Renderer3D r)
    {
        bool thawed = Undercroft.Thawed(W.Save, Room);
        float glow = 0.1f + _ring * 0.5f + (thawed ? 0.12f + MathF.Sin(W.Time * 3) * 0.08f : 0);
        r.Draw(Models.FrostCrystal, Matrix.CreateRotationY(Pos.X) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), flash: glow);
        if (thawed && W.Rng.NextDouble() < 0.05) W.Burst(new Vector3(Pos.X, 1.3f, Pos.Y), new Color(220, 244, 255), 1, 0.8f, 0.05f, true);
    }
}

/// <summary>
/// A block of ice afloat in a thawed room. From the bank, Pip climbs aboard and it drifts away from him, straight on, till
/// the water ends. Then he hops off onto the land ahead, or, with a wall ahead, waits aboard to push off another way.
/// Frozen again, it sets fast as a block in the ice where it is.
/// </summary>
public sealed class IceRaft : Entity
{
    public const float Speed = 3.6f;
    private Point _tile, _dir;
    private float _t, _bob;
    private bool _moving, _waiting;
    public int Rides;

    public IceRaft(Point tile)
    {
        _tile = tile;
        Pos = Centre(tile);
        Solid = true;
        Radius = 0.45f;
    }

    private static Vector2 Centre(Point p) => new(p.X + 0.5f, p.Y + 0.5f);
    public Point Tile => _tile;
    public bool Carrying => _moving || _waiting;

    public override bool CanInteract => !Carrying && W.Player.State == Player.St.Normal;
    public override string InteractLabel => "Board";

    public override void Interact()
    {
        var p = W.Player;
        var away = Pos - p.Pos;
        var dir = MathF.Abs(away.X) > MathF.Abs(away.Y) ? new Point(MathF.Sign(away.X), 0) : new Point(0, MathF.Sign(away.Y));
        Rides++;
        Solid = false;
        p.Board(Pos, Entity.AngleOf(new Vector2(dir.X, dir.Y)));
        p.Y = 0.05f;
        PlaySound("splash", 0.6f);
        Push(dir);
    }

    private bool Water(Point p) => W.Map[p.X, p.Y] == World.Tile.Water && !W.All<IceRaft>().Any(r => r != this && r.Tile == p) && !W.All<PushBlock>().Any(b => Undercroft.TileOf(b.Pos) == p);
    private bool Land(Point p)
    {
        var t = W.Map[p.X, p.Y];
        if (Map.IsSolid(t) || Map.IsHole(t)) return false;
        return !W.BoxBlocked(Centre(p), W.Player.Radius, W.Player);
    }

    /// <summary>Off it goes that way, if there's water; to the land there, if there's land.</summary>
    private void Push(Point dir)
    {
        var next = new Point(_tile.X + dir.X, _tile.Y + dir.Y);
        _dir = dir;
        if (Water(next)) { _moving = true; _waiting = false; _t = 0; return; }
        if (_waiting && Land(next)) { HopOff(next); return; }
        _moving = false;
        _waiting = true; // nowhere to go that way: Pip waits aboard
    }

    private void HopOff(Point to)
    {
        _waiting = false;
        _moving = false;
        Solid = true;
        var p = W.Player;
        if (p.State == Player.St.Ride) { p.LeaveCart(Centre(to)); p.Facing = Entity.AngleOf(new Vector2(_dir.X, _dir.Y)); }
        PlaySound("land");
    }

    public override void Update(float dt)
    {
        _bob += dt;
        var p = W.Player;
        if (_moving)
        {
            _t += Speed * dt;
            if (_t >= 1)
            {
                _t = 0;
                _tile = new Point(_tile.X + _dir.X, _tile.Y + _dir.Y);
                var next = new Point(_tile.X + _dir.X, _tile.Y + _dir.Y);
                if (!Water(next))
                {
                    _moving = false;
                    Pos = Centre(_tile);
                    W.Burst(new Vector3(Pos.X, 0, Pos.Y), new Color(210, 236, 255), 6, 1.6f, 0.07f);
                    PlaySound("bonk", 0.5f);
                    if (Land(next)) HopOff(next);
                    else _waiting = true;
                }
            }
            if (_moving) Pos = Vector2.Lerp(Centre(_tile), Centre(new Point(_tile.X + _dir.X, _tile.Y + _dir.Y)), _t);
            if (W.Rng.NextDouble() < 0.2) W.Burst(new Vector3(Pos.X - _dir.X * 0.5f, 0, Pos.Y - _dir.Y * 0.5f), new Color(210, 236, 255), 1, 1f, 0.05f);
        }
        else if (_waiting && p.State == Player.St.Ride)
        {
            var m = W.App.Input.Move;
            if (m.LengthSquared() > 0.25f)
            {
                var dir = MathF.Abs(m.X) > MathF.Abs(m.Y) ? new Point(MathF.Sign(m.X), 0) : new Point(0, MathF.Sign(m.Y));
                p.Facing = Entity.AngleOf(new Vector2(dir.X, dir.Y));
                if (dir != _dir || Water(new Point(_tile.X + dir.X, _tile.Y + dir.Y)) || Land(new Point(_tile.X + dir.X, _tile.Y + dir.Y))) Push(dir);
            }
        }
        if (_waiting && p.State != Player.St.Ride) { _waiting = false; Solid = true; }
        if (p.State == Player.St.Ride && Carrying) p.Pos = Pos;
    }

    public override void Draw(Renderer3D r)
    {
        float bob = MathF.Sin(_bob * 2.2f + Pos.X) * 0.02f;
        r.Draw(Models.IceRaft, Matrix.CreateTranslation(Pos.X, bob, Pos.Y));
    }
}

/// <summary>
/// Rimecoil, the ice serpent of the Undercroft and its mini-boss. It sleeps under the lair's frozen pool till a brazier
/// thaws it. Then it swims under the water (three spines cutting the surface), comes up out in the pool across from Pip,
/// rears and breathes frost: a shard or three at him, and the water between them freezes into a path. Then it rests its
/// great head on the end of the path, worn out, and that's when to walk out and strike it, twice before it tears free
/// and dives, and the path thaws behind it (whoever's still on it goes in).
/// </summary>
public sealed class IceSerpent : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Swim, Rise, Breathe, Rest, Dive, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>The lair's pool, in tiles: where it swims.</summary>
    public Rectangle Pool;
    /// <summary>Times it has breathed a path, and the tiles of the path out now (for the tests).</summary>
    public int Paths;
    public readonly List<Point> Path = new();

    public const float RestTime = 3.2f, HeadReach = 1.7f, Inland = 3.4f;
    public const int BlowsPerRest = 2;
    private Vector2 _base, _target, _dir = Vector2.UnitY;
    private float _depth = 1, _lockOn, _swim;
    private int _blows;
    private readonly Rig _rig = new(Models.SerpentRig);
    private static readonly int N0 = Models.SerpentRig["neck0"], N1 = Models.SerpentRig["neck1"], N2 = Models.SerpentRig["neck2"], Head = Models.SerpentRig["head"], Jaw = Models.SerpentRig["jaw"];

    public IceSerpent(Vector2 pos, Rectangle pool)
    {
        Pos = pos;
        _base = pos;
        Pool = pool;
        Hp = 6;
        Radius = 0.6f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "RIMECOIL";
    public Color BarColour => new(150, 210, 236);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Resting => State == S.Rest;
    public bool Submerged => State is S.Dormant or S.Swim;
    public Vector2 Base => _base;
    protected override float GustPush => 0;
    public override bool Hittable => State is S.Rise or S.Breathe or S.Rest or S.Dive;

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Swim;
        T = 1.4f;
        _lockOn = 0;
        PlaySound("roar");
        W.Shake(0.3f);
        OnAwake?.Invoke(W);
    }

    public override bool TakeHit(Hit hit)
    {
        if (Dead || !Hittable) return false;
        return base.TakeHit(hit);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Rest && _blows < BlowsPerRest && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        if (++_blows >= BlowsPerRest) T = MathF.Min(T, 0.5f);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 2f;
        Hp = 0;
        PlaySound("roar");
    }

    /// <summary>Where it comes up for Pip: in the pool across from him, far enough out that he must walk the path to reach it.</summary>
    private (Vector2 at, Vector2 dir) SurfaceFor(Vector2 p)
    {
        float l = Pool.Left, r = Pool.Right, t = Pool.Top, b = Pool.Bottom;
        // which side of the pool Pip is nearest
        float dl = MathF.Abs(p.X - l), dr = MathF.Abs(p.X - r), dt = MathF.Abs(p.Y - t), db = MathF.Abs(p.Y - b);
        float min = MathF.Min(MathF.Min(dl, dr), MathF.Min(dt, db));
        float cx = MathHelper.Clamp(MathF.Floor(p.X) + 0.5f, l + 0.5f, r - 0.5f), cy = MathHelper.Clamp(MathF.Floor(p.Y) + 0.5f, t + 0.5f, b - 0.5f);
        float inX = MathF.Min(Inland, Pool.Width - 1.5f), inY = MathF.Min(Inland, Pool.Height - 1.5f);
        if (min == dt) return (new Vector2(cx, t + inY), -Vector2.UnitY);
        if (min == db) return (new Vector2(cx, b - inY), Vector2.UnitY);
        if (min == dl) return (new Vector2(l + inX, cy), -Vector2.UnitX);
        return (new Vector2(r - inX, cy), Vector2.UnitX);
    }

    public override void Update(float dt)
    {
        _depth = MathHelper.Lerp(_depth, State is S.Dormant or S.Swim or S.Dive ? 1 : 0, MathF.Min(1, dt * (State == S.Dive ? 3 : 6)));
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (T < 1.4f) Undercroft.Melt(W, this);
            if (W.Rng.NextDouble() < 0.4) W.Burst(new Vector3(_base.X, 0.5f + (float)W.Rng.NextDouble() * 1.5f, _base.Y), new Color(220, 244, 255), 2, 2, 0.08f, true);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(_base.X, 0.4f, _base.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        if (State == S.Dormant) { Animate(dt); return; }
        if (HurtTime > 0) HurtTime -= dt;
        Knock = Vector2.Zero;
        T -= dt;
        switch (State)
        {
            case S.Swim:
            {
                _lockOn -= dt;
                if (_lockOn <= 0) { (_target, _dir) = SurfaceFor(P.Pos); _lockOn = Phase2 ? 0.4f : 0.6f; }
                var to = _target - _base;
                float d = to.Length();
                if (d > 0.05f)
                {
                    _base += to / d * MathF.Min(d, (Phase2 ? 5.5f : 4.2f) * dt);
                    Facing = AngleOf(to);
                }
                _swim += dt;
                Pos = _base;
                if (T <= 0 && d < 0.1f)
                {
                    State = S.Rise;
                    T = 0.6f;
                    Facing = AngleOf(_dir);
                    PlaySound("splash");
                    W.Burst(new Vector3(_base.X, 0.1f, _base.Y), new Color(210, 236, 255), 18, 3.5f, 0.1f);
                }
                break;
            }
            case S.Rise:
                TurnTowards(_dir, dt, 10);
                if (T <= 0) { State = S.Breathe; T = Phase2 ? 0.7f : 0.9f; PlaySound("charge"); }
                break;
            case S.Breathe:
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(_base.X + _dir.X * 0.9f, 2.1f, _base.Y + _dir.Y * 0.9f), new Color(220, 244, 255), 1, 0.8f, 0.06f, true);
                if (T <= 0) Breathe();
                break;
            case S.Rest:
                // worn out, its head down on the end of the ice
                if (W.Rng.NextDouble() < 0.05) W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(220, 244, 255), 1, 0.6f, 0.05f);
                if (T <= 0)
                {
                    State = S.Dive;
                    T = 0.7f;
                    Pos = _base;
                    PlaySound("splash");
                }
                break;
            case S.Dive:
                if (T <= 0.35f) Undercroft.Melt(W, this);
                if (T <= 0) { State = S.Swim; T = Phase2 ? 1.0f : 1.5f; _lockOn = 0; }
                break;
        }
        Animate(dt);
    }

    /// <summary>Frost: shards at Pip, and the water between them freezes into a path to its head.</summary>
    private void Breathe()
    {
        Paths++;
        PlaySound("gust");
        var toPip = P.Pos - (_base + _dir * 1.0f);
        var aim = toPip.LengthSquared() > 0.01f ? Vector2.Normalize(toPip) : -_dir;
        int n = Phase2 ? 3 : 1;
        for (int i = 0; i < n; i++)
        {
            var d = Vector2.Transform(aim, Matrix.CreateRotationZ((i - (n - 1) / 2f) * 0.32f));
            W.Add(new EnemyShot(this, d, 7.5f, EnemyShot.Kind.IceShard, 1) { Pos = _base + _dir * 1.0f });
        }
        // freeze the water from just past its neck to the shore
        Path.Clear();
        var at = _base + _dir * 0.9f;
        for (int k = 0; k < 12; k++, at += _dir)
        {
            var tile = Undercroft.TileOf(at);
            if (W.Map[tile.X, tile.Y] != Tile.Water) break;
            Path.Add(tile);
        }
        Undercroft.Freeze(W, Path);
        State = S.Rest;
        T = Phase2 ? RestTime * 0.8f : RestTime;
        _blows = 0;
        Pos = _base + _dir * HeadReach; // its head, where the blows land
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Swim, Rise, Breathe, Rest, Hurt, Dive, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Rest) return Look.Hurt;
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Swim => Look.Swim,
            S.Rise => Look.Rise,
            S.Breathe => Look.Breathe,
            S.Rest => Look.Rest,
            S.Dive => Look.Dive,
            _ => Look.Dying,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time + _base.X;
        var g = _rig.Target.Clear();
        float rate = 8;
        switch (Current())
        {
            case Look.Asleep:
            case Look.Swim:
                g.Set(N0, 0.9f).Set(N1, 0.6f).Set(N2, 0.4f);
                break;
            case Look.Rise:
                g.Set(N0, -0.35f, MathF.Sin(t * 3) * 0.1f).Set(N1, 0.45f).Set(N2, 0.5f).Set(Head, -0.1f);
                rate = 10;
                break;
            case Look.Breathe:
                // reared back, head high, jaw dropping open
                g.Set(N0, -0.5f).Set(N1, 0.3f).Set(N2, 0.6f).Set(Head, 0.05f + MathF.Sin(t * 20) * 0.03f).Set(Jaw, 0.8f);
                rate = 10;
                break;
            case Look.Rest:
            {
                // bowed right over, its head laid on the ice, panting
                float pant = MathF.Sin(t * 5);
                g.Set(N0, 0.7f).Set(N1, 0.7f).Set(N2, 0.62f).Set(Head, -1.85f + pant * 0.04f).Set(Jaw, 0.12f + pant * 0.08f);
                rate = 6;
                break;
            }
            case Look.Hurt:
                g.Set(N0, 0.6f).Set(N1, 0.6f).Set(N2, 0.5f).Set(Head, -1.4f, 0.3f).Set(Jaw, 0.6f);
                rate = 24;
                break;
            case Look.Dive:
                g.Set(N0, 0.95f).Set(N1, 0.6f).Set(N2, 0.3f).Set(Head, 0.3f);
                rate = 6;
                break;
            case Look.Dying:
                g.Set(N0, -0.35f, MathF.Sin(t * 2) * 0.2f).Set(N1, -0.15f).Set(N2, -0.3f).Set(Head, 0.7f).Set(Jaw, 0.8f);
                rate = 3;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        var look = Current();
        float depth = GalleryPose != null ? 0 : _depth;
        var at = new Vector3(_base.X, 0, _base.Y);
        var turn = Matrix.CreateRotationY(Facing);
        if (look == Look.Asleep)
        {
            // a dark coil seen through the ice
            r.Draw(Models.SerpentShade, turn * Matrix.CreateTranslation(at), outline: false, alpha: 0.45f);
            return;
        }
        if (look == Look.Swim || depth > 0.85f)
        {
            float bob = MathF.Sin(_swim * 6) * 0.04f;
            r.Draw(Models.SerpentFin, turn * Matrix.CreateTranslation(at + new Vector3(0, bob, 0)));
            if (W.Rng.NextDouble() < 0.15) W.Burst(at + new Vector3(0, 0, 0), new Color(210, 236, 255), 1, 0.8f, 0.06f);
            if (look == Look.Swim) return;
        }
        if (look == Look.Dying) depth = MathHelper.Clamp(1 - T / 2f, 0, 1) * 0.8f;
        _rig.Draw(r, Matrix.CreateTranslation(0, -0.28f - 2.6f * depth, 0) * turn * Matrix.CreateTranslation(at), Flash);
    }
}
