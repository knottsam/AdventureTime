using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A cooling valve in Ember Keep. A blow of the sword turns its wheel, draining its lava level or flooding it back (see
/// <see cref="LavaWorks"/>): the whole basement's, or the slag sluice's for the sluice's own valve. That one is stiff with
/// slag and turns to a sharp knock from afar too, an arrow.
/// </summary>
public sealed class LavaValve : Entity
{
    public readonly string Id;
    /// <summary>Which lava level it works.</summary>
    public string Flag = LavaWorks.LowFlag;
    /// <summary>Whether an arrow turns it as well as the sword.</summary>
    public bool ArrowTurns;
    public int Turns;
    private float _spin, _spinSpeed;

    public LavaValve(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Solid = true;
        Radius = 0.36f;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword && !(ArrowTurns && hit.Kind == HitKind.Arrow)) return false;
        Turns++;
        _spinSpeed = 16;
        PlaySound("switch");
        LavaWorks.SetLow(W, !LavaWorks.Low(W.Save, Flag), flag: Flag);
        return true;
    }

    public override void Update(float dt)
    {
        _spinSpeed = MathHelper.Lerp(_spinSpeed, 0, MathF.Min(1, dt * 2.5f));
        _spin += _spinSpeed * dt;
        if (!LavaWorks.Low(W.Save, Flag) && W.Rng.NextDouble() < 0.04)
            W.Burst(new Vector3(Pos.X + 0.75f, 0.35f, Pos.Y), new Color(200, 190, 180), 1, 0.8f, 0.08f); // steam from the pipe
    }

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.Draw(Models.ValvePipe, at);
        r.Draw(Models.ValveWheel, Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(Pos.X, 0.86f, Pos.Y));
    }
}

/// <summary>
/// Cinderjaw, the magma salamander of the lava works and its mini-boss. While the lava is high it swims in its lair's
/// basin out of reach (only its crusted back and ember eyes showing), comes up at the edge nearest Pip and spits fire.
/// Drain the lava with the valve and it's stranded on the cooling crust, its shell cracking, open to the sword: two
/// blows, then (or if left too long) it roars, glows white hot and bursts the cooling, and the lava floods back. Anyone
/// still on the crust then is in the lava.
/// </summary>
public sealed class MagmaSalamander : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Swim, Spit, Stranded, Roar, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>The lair's basin, in tiles: where it swims.</summary>
    public Rectangle Pool;
    /// <summary>Times it has been stranded and times it has flooded the works (for the tests).</summary>
    public int Strandings, Floods;

    public const float Size = 1.5f, StrandTime = 6f, RoarTime = 1.3f;
    public const int BlowsPerStranding = 2;
    private Vector2 _target;
    private float _depth = 1, _lockOn, _walk, _glow;
    private int _blows;
    private readonly Rig _rig = new(Models.SalamanderRig);
    private static readonly int Body = Models.SalamanderRig["body"], Head = Models.SalamanderRig["head"], Jaw = Models.SalamanderRig["jaw"], Tail = Models.SalamanderRig["tail"],
        FL = Models.SalamanderRig["legFL"], FR = Models.SalamanderRig["legFR"], BL = Models.SalamanderRig["legBL"], BR = Models.SalamanderRig["legBR"];

    public MagmaSalamander(Vector2 pos, Rectangle pool)
    {
        Pos = pos;
        _target = pos;
        Pool = pool;
        Hp = 6;
        Radius = 0.7f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "CINDERJAW";
    public Color BarColour => new(236, 120, 60);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Stranded => State == S.Stranded;
    public bool InLava => State is S.Dormant or S.Swim or S.Spit;
    protected override float GustPush => 0;
    public override bool Hittable => State is S.Spit or S.Stranded or S.Roar;

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Swim;
        T = 1.0f;
        PlaySound("roar");
        W.Shake(0.3f);
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Stranded && _blows < BlowsPerStranding && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        if (++_blows >= BlowsPerStranding && State == S.Stranded) T = MathF.Min(T, 0.35f);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 1.8f;
        Hp = 0;
        ContactDamage = 0;
        PlaySound("roar");
    }

    /// <summary>Where it comes up to spit: in the basin, a tile in from the edge nearest Pip.</summary>
    private Vector2 SurfaceFor(Vector2 p)
    {
        float x = MathHelper.Clamp(p.X, Pool.Left + 2f, Pool.Right - 2f), y = MathHelper.Clamp(p.Y, Pool.Top + 2f, Pool.Bottom - 2f);
        return new Vector2(x, y);
    }

    public override void Update(float dt)
    {
        _depth = MathHelper.Lerp(_depth, State switch { S.Dormant or S.Swim => 1f, S.Spit => 0.45f, _ => 0f }, MathF.Min(1, dt * 6));
        _glow = MathHelper.Lerp(_glow, State == S.Roar ? 1 : 0, MathF.Min(1, dt * 4));
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Models.MagmaGlow, 2, 2, 0.1f, true);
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
        if (State == S.Dormant) { Animate(dt); return; }
        bool low = LavaWorks.Low(W.Save);
        // the lava drained from under it: stranded on the crust
        if (low && InLava)
        {
            State = S.Stranded;
            T = Phase2 ? StrandTime * 0.8f : StrandTime;
            _blows = 0;
            Strandings++;
            ContactDamage = 1;
            PlaySound("bonk");
            W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), new Color(90, 70, 66), 14, 2.5f, 0.1f);
        }
        if (State is S.Stranded or S.Roar) { if (BaseUpdate(dt)) { Animate(dt); return; } }
        else { Knock = Vector2.Zero; if (HurtTime > 0) HurtTime -= dt; }
        T -= dt;
        switch (State)
        {
            case S.Swim:
            {
                ContactDamage = 0;
                _lockOn -= dt;
                if (_lockOn <= 0) { _target = SurfaceFor(P.Pos); _lockOn = 0.6f; }
                var to = _target - Pos;
                float d = to.Length();
                if (d > 0.05f)
                {
                    Pos += to / d * MathF.Min(d, (Phase2 ? 4.2f : 3.2f) * dt);
                    Facing = AngleOf(to);
                    _walk += dt * 6;
                }
                if (T <= 0 && d < 0.2f)
                {
                    State = S.Spit;
                    T = 0.8f;
                    PlaySound("burn", 0.6f);
                    W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), Models.MagmaGlow, 10, 2.5f, 0.1f, true);
                }
                break;
            }
            case S.Spit:
                TurnTowards(ToPlayer, dt, 8);
                if (T <= 0)
                {
                    var aim = ToPlayer.LengthSquared() > 0.01f ? Vector2.Normalize(ToPlayer) : FacingDir;
                    int n = Phase2 ? 3 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        var dir = Vector2.Transform(aim, Matrix.CreateRotationZ((i - (n - 1) / 2f) * 0.3f));
                        W.Add(new EnemyShot(this, dir, 6.5f, EnemyShot.Kind.Fireball, 1) { Pos = Pos + dir * 1.1f });
                    }
                    PlaySound("flame");
                    State = S.Swim;
                    T = Phase2 ? 1.2f : 1.8f;
                }
                break;
            case S.Stranded:
                // floundering on the crust: it turns and snaps at whoever comes close
                TurnTowards(ToPlayer, dt, 4);
                _walk += dt * 10;
                if (W.Rng.NextDouble() < 0.05) W.Burst(new Vector3(Pos.X, 0.7f, Pos.Y), new Color(120, 110, 104), 1, 1f, 0.1f);
                if (T <= 0)
                {
                    State = S.Roar;
                    T = RoarTime;
                    ContactDamage = 0;
                    PlaySound("roar");
                    W.Shake(0.3f);
                }
                break;
            case S.Roar:
                // white hot: the crust melts round it and the cooling bursts
                if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), Models.MagmaGlow, 2, 3f, 0.1f, true);
                if (T <= 0)
                {
                    Floods++;
                    LavaWorks.SetLow(W, false);
                    State = S.Swim;
                    T = 1.2f;
                    _lockOn = 0;
                }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Swim, Spit, Stranded, Hurt, Roar, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Stranded) return Look.Hurt;
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Swim => Look.Swim,
            S.Spit => Look.Spit,
            S.Stranded => Look.Stranded,
            S.Roar => Look.Roar,
            _ => Look.Dying,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time + Pos.X;
        float w = still ? 0.8f : _walk;
        var g = _rig.Target.Clear();
        float rate = 10;
        switch (Current())
        {
            case Look.Asleep:
            case Look.Swim:
                // paddling: legs out, tail sweeping
                g.Set(Tail, 0, MathF.Sin(w) * 0.5f).Set(FL, 0, MathF.Sin(w) * 0.6f, -0.6f).Set(FR, 0, -MathF.Sin(w) * 0.6f, 0.6f);
                g.Set(BL, 0, -MathF.Sin(w) * 0.6f, -0.6f).Set(BR, 0, MathF.Sin(w) * 0.6f, 0.6f);
                break;
            case Look.Spit:
                // reared up out of the lava, head back, jaw open
                g.Set(Body, -0.35f).Set(Head, -0.25f).Set(Jaw, 0.7f).Set(Tail, 0.3f);
                g.Set(FL, -0.6f, 0, -0.3f).Set(FR, -0.6f, 0, 0.3f);
                rate = 14;
                break;
            case Look.Stranded:
            {
                // floundering on the crust: legs scrabbling, head snapping side to side
                float s = MathF.Sin(w);
                g.Set(Body, 0.05f, s * 0.12f).Set(Head, 0.1f, s * 0.4f).Set(Jaw, 0.2f + MathF.Max(0, s) * 0.5f).Set(Tail, 0, -s * 0.7f);
                g.Set(FL, s * 0.7f, 0, -0.3f).Set(FR, -s * 0.7f, 0, 0.3f).Set(BL, -s * 0.7f, 0, -0.3f).Set(BR, s * 0.7f, 0, 0.3f);
                g.Scale(Body, 1.04f, 0.94f, 1.0f);
                rate = 16;
                break;
            }
            case Look.Hurt:
                g.Set(Body, -0.2f, 0, 0.2f).Set(Head, -0.5f).Set(Jaw, 0.8f).Set(Tail, 0.4f, 0.5f);
                g.Scale(Body, 1.1f, 0.88f, 1.0f);
                rate = 28;
                break;
            case Look.Roar:
                g.Set(Body, -0.45f).Set(Head, -0.55f + MathF.Sin(t * 30) * 0.05f).Set(Jaw, 1.0f).Set(Tail, 0.5f);
                g.Set(FL, -0.8f, 0, -0.4f).Set(FR, -0.8f, 0, 0.4f);
                rate = 12;
                break;
            case Look.Dying:
                g.Set(Body, 0.1f, 0, 1.2f).Set(Head, 0.4f).Set(Jaw, 0.6f).Set(Tail, 0, 0.6f);
                g.Set(FL, 0, 0, -1.2f).Set(FR, 0, 0, 1.2f);
                rate = 4;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        var look = Current();
        float depth = GalleryPose != null ? 0 : _depth;
        var root = Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        if (look is Look.Asleep or Look.Swim)
        {
            float bob = MathF.Sin(_walk * 0.8f) * 0.03f;
            r.Draw(Models.SalamanderBack, Matrix.CreateScale(Size) * root * Matrix.CreateTranslation(0, -0.12f + bob, 0), null, 0.15f);
            return;
        }
        if (depth < 0.3f) Shadow(r, 0.9f);
        var tint = _glow > 0.05f ? Color.Lerp(Color.White, new Color(255, 230, 200), _glow) : (Color?)null;
        _rig.Draw(r, Matrix.CreateScale(Size) * Matrix.CreateTranslation(0, -0.9f * depth, 0) * root, MathF.Max(Flash, _glow * 0.6f), tint);
    }
}
