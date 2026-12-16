using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A wind vane in the Windmill Spire: a tall pole whose pennant streams the way its wind blows. A gust from the Gale Fan
/// blowing east or west across it swings that wind that way (see <see cref="SpireLoft"/>): the whole loft's, or for the
/// vanes in the first floor's windward gallery, the gallery's own.
/// </summary>
public sealed class WindVane : Entity
{
    public readonly string Id;
    /// <summary>The great vane on the landing, drawn bigger.</summary>
    public bool Great;
    /// <summary>Which wind it swings: the loft's, unless it stands in the windward gallery.</summary>
    public string Flag = SpireLoft.WestFlag;
    public int Turns;
    private float _yaw, _flutter;

    public WindVane(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Solid = true;
        Radius = 0.4f;
    }

    public override void Added() => _yaw = SpireLoft.West(W.Save, Flag) ? MathHelper.Pi : 0;

    /// <summary>A gust from the fan: east or west, the wind swings to blow that way.</summary>
    public void Blow(Vector2 dir)
    {
        _flutter = 1;
        if (MathF.Abs(dir.X) < 0.5f) return; // blown along its pole: it only shivers
        bool west = dir.X < 0;
        if (west == SpireLoft.West(W.Save, Flag)) return; // the wind already blows that way
        Turns++;
        PlaySound("switch");
        SpireLoft.SetWest(W, west, flag: Flag);
    }

    public override void Update(float dt)
    {
        float target = SpireLoft.West(W.Save, Flag) ? MathHelper.Pi : 0;
        _yaw += MathHelper.WrapAngle(target - _yaw) * MathF.Min(1, dt * 3);
        _flutter = MathF.Max(0, _flutter - dt);
    }

    public override void Draw(Renderer3D r)
    {
        float s = Great ? 1.35f : 1f;
        var at = Matrix.CreateScale(s) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.45f * s, 0.6f);
        r.Draw(Models.VaneMast, at);
        float wave = MathF.Sin(W.Time * 9 + Pos.X) * (0.06f + _flutter * 0.25f);
        r.Draw(Models.VanePennant, Matrix.CreateRotationY(_yaw + wave) * at);
    }
}

/// <summary>
/// Windhover, the great kestrel of the loft's eyrie and its mini-boss. It hangs in the air over the eyrie's open sky,
/// always facing into the wind and holding still on beating wings, then stoops on Pip and climbs back. Out of reach
/// while it flies. Swing the wind round with the eyrie's vane while it's aloft and the gust it was leaning on throws it
/// tumbling downwind into the wall, where it lies dazed on the floor: two blows, then it shakes itself and takes off.
/// </summary>
public sealed class GreatKestrel : Enemy, IBoss, IPosable
{
    public enum S { Perched, Hover, Dive, Climb, Tumble, Dazed, Dying }
    public S State = S.Perched;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>The eyrie's open sky, in tiles: where it hovers.</summary>
    public Rectangle Gap;
    /// <summary>Where it comes down when the wind throws it west or east: the middle of the floor by each wall.</summary>
    public float LandWest, LandEast;
    /// <summary>Times the wind has thrown it into a wall (for the tests).</summary>
    public int Falls;

    public const float Size = 1.5f, HoverHeight = 2.4f, DazeTime = 5f;
    public const int BlowsPerFall = 2;
    private float _height, _flap, _roll, _tumbleDir;
    private bool _westWind;
    private int _blows;
    private Vector2 _to;
    private readonly Rig _rig = new(Models.KestrelRig);
    private static readonly int Body = Models.KestrelRig["body"], Head = Models.KestrelRig["head"], WingL = Models.KestrelRig["wingL"], WingR = Models.KestrelRig["wingR"],
        Tail = Models.KestrelRig["tail"], Legs = Models.KestrelRig["legs"];

    public GreatKestrel(Vector2 pos, Rectangle gap, float landWest, float landEast)
    {
        Pos = pos;
        Gap = gap;
        LandWest = landWest;
        LandEast = landEast;
        Hp = 6;
        Radius = 0.6f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public override void Added()
    {
        base.Added();
        _westWind = SpireLoft.West(W.Save);
    }

    public override bool Flies => true;
    public bool Awake => State != S.Perched;
    public bool Dying => State == S.Dying;
    public string BossName => "WINDHOVER";
    public Color BarColour => new(206, 120, 70);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Dazed => State == S.Dazed;
    public bool Aloft => State is S.Hover or S.Dive or S.Climb;
    public float Height => _height;
    protected override float GustPush => 0;
    public override bool Hittable => State is S.Hover or S.Dive or S.Climb or S.Dazed;

    public void Wake()
    {
        if (State != S.Perched) return;
        State = S.Climb;
        PlaySound("roar", 0.5f);
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Dazed && _blows < BlowsPerFall && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        Feathers(6);
        if (++_blows >= BlowsPerFall && State == S.Dazed) T = MathF.Min(T, 0.5f);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 1.6f;
        Hp = 0;
        PlaySound("roar", 0.5f);
    }

    private void Feathers(int n) => W.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), Models.KestrelRust, n, 2.2f, 0.09f);

    /// <summary>Where it hangs: over the open sky, as near Pip as it can.</summary>
    private Vector2 HoverSpot() => new(MathHelper.Clamp(P.Pos.X, Gap.Left + 1f, Gap.Right - 1f), MathHelper.Clamp(P.Pos.Y, Gap.Top + 1f, Gap.Bottom - 1f));

    private Vector2 Upwind => new(_westWind ? 1 : -1, 0);

    public override void Update(float dt)
    {
        _flap += dt * State switch { S.Hover => 22f, S.Climb => 14f, S.Dazed => 3f, S.Perched => 1f, _ => 6f };
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            _height = MathHelper.Lerp(_height, 0, MathF.Min(1, dt * 3));
            if (W.Rng.NextDouble() < 0.3) Feathers(1);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.5f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        bool west = SpireLoft.West(W.Save);
        if (State == S.Perched) { _westWind = west; Animate(dt); return; } // asleep, it hasn't felt the wind change
        if (west != _westWind)
        {
            _westWind = west;
            // the wind it was leaning on swings round: thrown tumbling downwind into the wall
            if (Aloft)
            {
                State = S.Tumble;
                _tumbleDir = west ? -1 : 1;
                PlaySound("gust");
                Feathers(8);
            }
        }
        if (State == S.Dazed) { if (BaseUpdate(dt)) { Animate(dt); return; } }
        else { Knock = Vector2.Zero; if (HurtTime > 0) HurtTime -= dt; }
        T -= dt;
        switch (State)
        {
            case S.Hover:
            {
                _height = MathHelper.Lerp(_height, HoverHeight + MathF.Sin(_flap * 0.2f) * 0.08f, MathF.Min(1, dt * 3));
                var to = HoverSpot() - Pos;
                float d = to.Length();
                if (d > 0.05f) Pos += to / d * MathF.Min(d, 3f * dt);
                TurnTowards(Upwind, dt, 6);
                if (T <= 0)
                {
                    State = S.Dive;
                    _to = P.Pos;
                    PlaySound("swing");
                }
                break;
            }
            case S.Dive:
            {
                // a stoop: down at Pip where he stood, talons first
                var to = _to - Pos;
                float d = to.Length();
                float speed = Phase2 ? 10.5f : 8.5f;
                if (d > 0.01f)
                {
                    Pos += to / d * MathF.Min(d, speed * dt);
                    TurnTowards(to, dt, 12);
                }
                _height = MathHelper.Lerp(_height, 0.45f, MathF.Min(1, dt * 5));
                if (_height < 0.9f && P.State != Player.St.Dead && Vector2.Distance(P.Pos, Pos) < 0.95f)
                    P.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                if (d < 0.3f)
                {
                    State = S.Climb;
                    PlaySound("gust", 0.5f);
                }
                break;
            }
            case S.Climb:
            {
                _height = MathHelper.Lerp(_height, HoverHeight, MathF.Min(1, dt * 2.5f));
                var to = HoverSpot() - Pos;
                float d = to.Length();
                if (d > 0.05f) { Pos += to / d * MathF.Min(d, 5f * dt); TurnTowards(to, dt, 6); }
                if (_height > HoverHeight - 0.25f && d < 0.6f)
                {
                    State = S.Hover;
                    T = Phase2 ? 1.3f : 2.2f;
                }
                break;
            }
            case S.Tumble:
            {
                Pos.X += _tumbleDir * 9f * dt;
                Pos.Y = MathHelper.Clamp(Pos.Y, Gap.Top + 0.5f, Gap.Bottom - 0.5f);
                _roll += dt * 14 * _tumbleDir;
                _height = MathHelper.Lerp(_height, 0.4f, MathF.Min(1, dt * 3));
                float land = _tumbleDir < 0 ? LandWest : LandEast;
                if (_tumbleDir < 0 ? Pos.X <= land : Pos.X >= land)
                {
                    Pos.X = land;
                    State = S.Dazed;
                    T = Phase2 ? DazeTime * 0.8f : DazeTime;
                    _height = 0;
                    _roll = 0;
                    _blows = 0;
                    Falls++;
                    PlaySound("bonk");
                    W.Shake(0.25f);
                    Feathers(12);
                }
                break;
            }
            case S.Dazed:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 1.1f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0)
                {
                    State = S.Climb;
                    PlaySound("gust", 0.6f);
                }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Perched, Hover, Dive, Climb, Tumble, Dazed, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Dazed) return Look.Hurt;
        return State switch
        {
            S.Perched => Look.Perched,
            S.Hover => Look.Hover,
            S.Dive => Look.Dive,
            S.Climb => Look.Climb,
            S.Tumble => Look.Tumble,
            S.Dazed => Look.Dazed,
            _ => Look.Dying,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float f = still ? 0.6f : _flap;
        var g = _rig.Target.Clear();
        float rate = 14;
        switch (Current())
        {
            case Look.Perched:
                // wings folded along its back, head sunk into its shoulders
                g.Set(WingL, 0, -1.3f, -0.25f).Set(WingR, 0, 1.3f, 0.25f).Scale(WingL, 0.7f, 1, 1).Scale(WingR, 0.7f, 1, 1);
                g.Set(Body, -0.75f).Set(Head, 0.75f).Set(Tail, 0.35f).Set(Legs, 0.75f).Move(Body, 0, 0.1f, 0); // sitting up on its perch
                rate = 6;
                break;
            case Look.Hover:
            {
                // hanging on the wind: body tipped up, tail fanned, wings beating fast, head dead still
                float s = MathF.Sin(f);
                g.Set(Body, -0.55f).Set(Head, 0.5f).Set(Tail, 0.35f).Scale(Tail, 1.5f, 1, 1);
                g.Set(WingL, 0, 0, -0.15f - s * 0.6f).Set(WingR, 0, 0, 0.15f + s * 0.6f).Set(Legs, 0.5f);
                rate = 30;
                break;
            }
            case Look.Dive:
                // stooping: wings swept back, head down, talons reaching forward
                g.Set(Body, 0.45f).Set(Head, -0.2f).Set(Tail, -0.1f);
                g.Set(WingL, 0, -0.75f, 0.25f).Set(WingR, 0, 0.75f, -0.25f).Scale(WingL, 0.85f, 1, 1).Scale(WingR, 0.85f, 1, 1).Set(Legs, -0.9f);
                rate = 16;
                break;
            case Look.Climb:
            {
                float s = MathF.Sin(f);
                g.Set(Body, -0.25f).Set(Head, 0.2f).Set(Tail, 0.15f);
                g.Set(WingL, 0, 0, -0.1f - s * 0.85f).Set(WingR, 0, 0, 0.1f + s * 0.85f);
                rate = 24;
                break;
            }
            case Look.Tumble:
                // thrown head over tail: wings flung wide and askew
                g.Set(Body, 0.3f, 0, 0.4f).Set(Head, -0.4f, 0.5f).Set(Tail, 0.4f, 0.3f);
                g.Set(WingL, 0.4f, 0.3f, 0.8f).Set(WingR, -0.3f, -0.2f, -1.1f);
                rate = 18;
                break;
            case Look.Dazed:
            {
                // sprawled on the floor, wings spread flat, head lolling
                float s = MathF.Sin(f);
                g.Set(Body, 0.2f, 0, 0.15f).Set(Head, 0.5f, s * 0.4f, 0.3f).Set(Tail, -0.1f, 0.3f);
                g.Set(WingL, 0, -0.2f, 0.35f).Set(WingR, 0, 0.25f, -0.3f).Move(Body, 0, 0.12f, 0);
                rate = 10;
                break;
            }
            case Look.Hurt:
                g.Set(Body, -0.3f, 0, 0.2f).Set(Head, -0.5f).Set(Tail, 0.5f);
                g.Set(WingL, 0, 0, -0.9f).Set(WingR, 0, 0, 0.9f).Move(Body, 0, 0.18f, 0);
                rate = 28;
                break;
            case Look.Dying:
                g.Set(Body, 0.2f, 0, 1.3f).Set(Head, 0.6f).Set(Tail, 0.3f);
                g.Set(WingL, 0, 0, 0.6f).Set(WingR, 0, 0, -0.3f).Move(Body, 0, 0.1f, 0);
                rate = 4;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        var look = Current();
        float h = GalleryPose != null ? look switch { Look.Perched or Look.Dazed or Look.Hurt or Look.Dying => 0f, _ => 0.5f } : _height; // low enough for the gallery's close camera
        float lift = look is Look.Perched or Look.Dazed or Look.Hurt or Look.Dying ? 0.3f : 0.4f; // standing on its talons
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.8f, MathHelper.Clamp(0.7f - h * 0.15f, 0.25f, 0.7f));
        var root = Matrix.CreateRotationZ(_roll) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, h + lift * Size, Pos.Y);
        _rig.Draw(r, Matrix.CreateScale(Size) * root, Flash);
    }
}

/// <summary>
/// The spire's winds made visible: streaks racing along the gaps a wind holds up, wisps idling over those it doesn't,
/// and the odd streak across whatever windy room Pip is in (the loft's, or the windward gallery), all running the way
/// that room's wind blows.
/// </summary>
public sealed class LoftWinds : Entity
{
    public LoftWinds()
    {
        Persistent = true;
        Radius = 0.01f;
    }

    public override void Update(float dt)
    {
        var room = W.CurrentRoom;
        var flag = SpireLoft.FlagOf(room);
        if (flag == null || !SpireLoft.Held.TryGetValue(flag, out var gaps)) return;
        bool west = SpireLoft.West(W.Save, flag);
        var dir = new Vector3(west ? -1 : 1, 0, 0);
        var rng = W.Rng;
        void Streak(float x, float y, float h, float speed, float life, float size, Color c) => W.Particles.Add(new Particle
        {
            Pos = new Vector3(x, h, y),
            Vel = dir * speed,
            Color = c,
            Size = size,
            Life = life,
            MaxLife = life,
            Gravity = 0,
        });
        foreach (var (list, held) in new[] { (gaps.east, !west), (gaps.west, west) })
            foreach (var t in list)
            {
                if (t.X / Map.RoomW != room.X || t.Y / Map.RoomH != room.Y) continue;
                if (held && rng.NextDouble() < 0.12)
                    Streak(t.X + (float)rng.NextDouble(), t.Y + (float)rng.NextDouble(), 0.1f + (float)rng.NextDouble() * 0.5f, 8f, 0.3f, 0.07f, new Color(250, 252, 255));
                else if (!held && rng.NextDouble() < 0.02)
                    Streak(t.X + (float)rng.NextDouble(), t.Y + (float)rng.NextDouble(), -0.3f, 0.6f, 0.9f, 0.05f, new Color(214, 228, 244));
            }
        if (rng.NextDouble() < 0.25)
            Streak(room.X * Map.RoomW + 1 + (float)rng.NextDouble() * 14, room.Y * Map.RoomH + 1 + (float)rng.NextDouble() * 10, 1.2f + (float)rng.NextDouble(), 7f, 0.4f, 0.06f, new Color(240, 248, 255));
    }

    public override void Draw(Renderer3D r) { }
}
