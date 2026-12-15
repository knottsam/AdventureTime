using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A floodgate wheel for the Mirewood Sanctum's sunken wing. A blow of the sword shuts the wing's floodgates, so it keeps
/// the water it has whatever the tide does, or opens them again, so it follows the tide (see <see cref="SunkenWing"/>).
/// </summary>
public sealed class Floodgate : Entity
{
    public readonly string Id;
    public int Turns;
    private float _spin, _spinSpeed;

    public Floodgate(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Solid = true;
        Radius = 0.4f;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword) return false;
        Turns++;
        _spinSpeed = 14;
        PlaySound("switch");
        SunkenWing.SetSealed(W, !SunkenWing.Sealed(W.Save));
        return true;
    }

    public override void Update(float dt)
    {
        _spinSpeed = MathHelper.Lerp(_spinSpeed, 0, MathF.Min(1, dt * 2.5f));
        _spin += _spinSpeed * dt;
    }

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.Draw(Models.SluiceFrame, at);
        r.Draw(Models.SluiceWheel, Matrix.CreateRotationX(_spin) * Matrix.CreateTranslation(0, 0.8f, -0.05f) * at);
        // a red band on the frame while the gates are shut
        if (SunkenWing.Sealed(W.Save)) r.Draw(Models.SealBand, at);
    }
}

/// <summary>
/// Siltclaw, the giant crayfish of the sunken wing and its mini-boss. While its pool is deep it darts through the water
/// too fast to catch. Drained, it plods across the silt with its great claws raised, which turn every blow, then draws
/// them back and lunges. Catch the lunge on the shield and it reels back with its soft tail open: two blows, then it
/// gathers itself. A lunge not caught nips Pip.
/// </summary>
public sealed class Crayfish : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Swim, Stalk, WindUp, Lunge, Reel, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>Its pool, in tiles: where it swims while the wing is high.</summary>
    public Rectangle Pool;
    /// <summary>Lunges caught on the shield (for the tests).</summary>
    public int Caught;

    public const float Size = 1.4f, ReelTime = 2.6f, LungeSpeed = 9f;
    public const int BlowsPerReel = 2;
    private Vector2 _dir, _target;
    private float _walk, _snap;
    private int _blows;
    private readonly Rig _rig = new(Models.CrayfishRig);
    private static readonly int Body = Models.CrayfishRig["body"], Head = Models.CrayfishRig["head"], ClawL = Models.CrayfishRig["clawL"], ClawR = Models.CrayfishRig["clawR"],
        PinL = Models.CrayfishRig["pinL"], PinR = Models.CrayfishRig["pinR"], Tail = Models.CrayfishRig["tail"], Legs = Models.CrayfishRig["legs"];

    public Crayfish(Vector2 pos, Rectangle pool)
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
    public string BossName => "SILTCLAW";
    public Color BarColour => new(206, 96, 66);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Reeling => State == S.Reel;
    public bool Swimming => State == S.Swim;
    protected override float GustPush => 0;

    private bool PoolDeep => W.Map.Name == "sanctum" ? SunkenWing.High(W.Save) : false;

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = PoolDeep ? S.Swim : S.Stalk;
        T = 1.0f;
        PlaySound("growl");
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Reel && _blows < BlowsPerReel && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        if (++_blows >= BlowsPerReel && State == S.Reel) T = MathF.Min(T, 0.4f);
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
        PlaySound("growl");
    }

    public override void Update(float dt)
    {
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.4f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        if (State == S.Dormant) { Animate(dt); return; }
        bool deep = PoolDeep && Pool.Contains((int)MathF.Floor(Pos.X), (int)MathF.Floor(Pos.Y));
        if (deep && State != S.Swim) { State = S.Swim; T = 0.8f; ContactDamage = 1; }
        else if (!deep && State == S.Swim)
        {
            // the water drains from under it: down on the silt
            State = S.Stalk;
            T = 1.2f;
            PlaySound("bonk");
            W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), new Color(150, 140, 110), 10, 2f, 0.1f);
        }
        if (State is S.Stalk or S.Reel or S.WindUp) { if (BaseUpdate(dt)) { Animate(dt); return; } }
        else { Knock = Vector2.Zero; if (HurtTime > 0) HurtTime -= dt; }
        T -= dt;
        switch (State)
        {
            case S.Swim:
            {
                // darting about the pool, snapping at anyone swimming in it
                ContactDamage = 1;
                if (T <= 0)
                {
                    var p = P.Pos;
                    _target = new Vector2(MathHelper.Clamp(p.X, Pool.Left + 1f, Pool.Right - 1f), MathHelper.Clamp(p.Y, Pool.Top + 1f, Pool.Bottom - 1f));
                    T = 1.4f;
                }
                var to = _target - Pos;
                float d = to.Length();
                if (d > 0.05f) { Pos += to / d * MathF.Min(d, 6f * dt); TurnTowards(-to, dt, 10); } // crayfish swim tail first
                _walk += dt * 14;
                BaseUpdate(dt);
                break;
            }
            case S.Stalk:
            {
                ContactDamage = 1;
                var to = ToPlayer;
                TurnTowards(to, dt, 5);
                if (to.Length() > 2.4f) { SteerMove(to, 1.6f, dt); _walk += dt * 9; }
                if (T <= 0 && to.Length() < 5.5f)
                {
                    State = S.WindUp;
                    T = Phase2 ? 0.45f : 0.65f;
                    PlaySound("growl", 0.5f);
                }
                break;
            }
            case S.WindUp:
                TurnTowards(ToPlayer, dt, 9);
                if (T <= 0)
                {
                    State = S.Lunge;
                    _dir = FacingDir;
                    T = 0.5f;
                    PlaySound("swing");
                }
                break;
            case S.Lunge:
            {
                var (bx, by) = W.Move(this, _dir * (Phase2 ? LungeSpeed * 1.15f : LungeSpeed) * dt);
                _snap += dt * 20;
                var p = P;
                if (Vector2.Distance(p.Pos, Pos + _dir * 0.5f) < Radius + p.Radius + 0.1f && p.State != Player.St.Dead && p.Y < 0.35f)
                {
                    var toMe = Pos - p.Pos;
                    bool blocked = p.Blocking && toMe.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toMe), p.FacingDir) > (W.Save.Wearing("guard") ? -0.2f : 0.4f);
                    if (blocked)
                    {
                        // the claws ring off the shield and it reels back, tail open
                        Caught++;
                        W.App.Audio.Play("block");
                        W.Burst(new Vector3(p.Pos.X, 0.5f, p.Pos.Y) + new Vector3(p.FacingDir.X, 0, p.FacingDir.Y) * 0.35f, Pal.Gold, 8, 3f, 0.07f, true);
                        Knock = -_dir * 6f;
                        State = S.Reel;
                        T = Phase2 ? ReelTime * 0.8f : ReelTime;
                        _blows = 0;
                        ContactDamage = 0;
                    }
                    else
                    {
                        p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                        State = S.Stalk;
                        T = 1.4f;
                    }
                    break;
                }
                if (bx || by || T <= 0)
                {
                    State = S.Stalk;
                    T = Phase2 ? 0.8f : 1.3f;
                    if (bx || by) PlaySound("clink");
                }
                break;
            }
            case S.Reel:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 1.0f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0)
                {
                    State = S.Stalk;
                    T = 1.0f;
                    ContactDamage = 1;
                }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Swim, Stalk, WindUp, Lunge, Reel, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Reel) return Look.Hurt;
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Swim => Look.Swim,
            S.Stalk => Look.Stalk,
            S.WindUp => Look.WindUp,
            S.Lunge => Look.Lunge,
            S.Reel => Look.Reel,
            _ => Look.Dying,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float w = still ? 0.8f : _walk, t = still ? 0.5f : W.Time + Pos.X;
        float s = MathF.Sin(w);
        var g = _rig.Target.Clear();
        float rate = 12;
        switch (Current())
        {
            case Look.Asleep:
                // settled into the mud, claws folded in, tail tucked under
                g.Set(ClawL, 0.2f, 0.5f).Set(ClawR, 0.2f, -0.5f).Set(Tail, 0.5f).Set(Body, 0.05f).Move(Body, 0, -0.08f, 0);
                rate = 5;
                break;
            case Look.Swim:
                // tail flicking under it to shoot backwards, claws held out together in front
                g.Set(Tail, 0.4f + s * 0.5f).Set(ClawL, 0, 0.25f).Set(ClawR, 0, -0.25f).Set(Legs, 0.3f);
                rate = 20;
                break;
            case Look.Stalk:
                // claws up and open, guarding the front; legs scuttling; feelers twitching
                g.Set(ClawL, -0.45f, -0.15f, -0.2f).Set(ClawR, -0.45f, 0.15f, 0.2f).Set(PinL, 0, -0.35f - MathF.Max(0, MathF.Sin(t * 3)) * 0.2f).Set(PinR, 0, 0.35f + MathF.Max(0, MathF.Sin(t * 3 + 1)) * 0.2f);
                g.Set(Body, s * 0.03f, 0, s * 0.05f).Set(Legs, 0, s * 0.15f).Set(Head, 0, MathF.Sin(t * 2) * 0.1f).Set(Tail, 0.15f);
                break;
            case Look.WindUp:
                // drawn back on its tail, claws cocked wide and open
                g.Set(Body, -0.18f).Set(ClawL, -0.3f, 0.7f, -0.3f).Set(ClawR, -0.3f, -0.7f, 0.3f).Set(PinL, 0, -0.6f).Set(PinR, 0, 0.6f).Set(Tail, 0.4f).Move(Body, 0, 0, -0.15f);
                rate = 16;
                break;
            case Look.Lunge:
            {
                // thrown forward, claws together and snapping
                float n = still ? 0.5f : MathF.Abs(MathF.Sin(_snap));
                g.Set(Body, 0.12f).Set(ClawL, 0.1f, 0.1f).Set(ClawR, 0.1f, -0.1f).Set(PinL, 0, -0.5f * n).Set(PinR, 0, 0.5f * n).Set(Tail, -0.15f).Move(Body, 0, 0, 0.2f);
                rate = 24;
                break;
            }
            case Look.Reel:
                // knocked back on its haunches, claws flung wide, its soft tail lifted
                g.Set(Body, -0.4f, 0, MathF.Sin(t * 8) * 0.08f).Set(ClawL, 0.3f, 0.9f, -0.5f).Set(ClawR, 0.3f, -0.9f, 0.5f).Set(PinL, 0, -0.6f).Set(PinR, 0, 0.6f);
                g.Set(Tail, -0.55f).Set(Head, 0.3f).Set(Legs, 0, 0, s * 0.2f).Move(Body, 0, 0.1f, 0);
                rate = 10;
                break;
            case Look.Hurt:
                g.Set(Body, -0.5f, 0, 0.15f).Set(ClawL, 0.5f, 1.0f, -0.7f).Set(ClawR, 0.5f, -1.0f, 0.7f).Set(Tail, -0.8f).Set(Head, 0.4f).Move(Body, 0, 0.16f, 0);
                rate = 28;
                break;
            case Look.Dying:
                // over on its back, legs in the air
                g.Set(Body, 0, 0, MathHelper.Pi).Move(Body, 0, 0.55f, 0).Set(ClawL, 0, 0.6f).Set(ClawR, 0, -0.6f).Set(Legs, 0, 0, s * 0.3f).Set(Tail, 0.3f);
                rate = 4;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        var look = Current();
        var root = Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, look == Look.Swim ? -0.25f : 0, Pos.Y);
        if (look != Look.Swim) Shadow(r, 0.9f);
        _rig.Draw(r, Matrix.CreateScale(Size) * root, Flash);
    }
}
