using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Gravelmaw, the ruin guardian. It stomps after the hero and slams the ground. After each slam
/// the eye in its chest opens: an arrow to the eye topples it, and then its core can be struck
/// with the sword. At half health it gets faster, hurls rocks and calls in slimes.
/// </summary>
public sealed class Golem : Enemy, IBoss
{
    public enum S { Dormant, Rising, Walk, SlamWindup, Slam, EyeOpen, Throw, Stunned, Recover, Dying }
    public S State = S.Dormant;
    private float _walk;
    private float _arms;       // 0 = down, 1 = raised
    private float _slump;      // 0 = upright, 1 = toppled
    private float _rise = 0;   // 0 = buried, 1 = standing
    private int _hitsThisStun;
    private bool _phase2;
    private int _throws;
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public Golem(Vector2 pos)
    {
        Pos = pos;
        Hp = 8;
        Radius = 1.1f;
        ContactDamage = 2;
        CountsForClear = true;
        Facing = 0;
        DropChance = 0;
    }

    public bool Phase2 => _phase2;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "GRAVELMAW";
    public Color BarColour => _phase2 ? new Color(255, 120, 60) : new Color(240, 70, 90);

    protected override bool OnHooked(Hit hit)
    {
        W.App.Audio.Play("clink");
        return true;
    }

    protected override bool Vulnerable(Hit hit)
    {
        if (State == S.Stunned) return hit.Kind == HitKind.Sword || hit.Kind == HitKind.Arrow;
        if (State == S.EyeOpen && hit.Kind == HitKind.Arrow)
        {
            var from = hit.From - Pos;
            if (from.LengthSquared() > 0.001f && Vector2.Dot(Vector2.Normalize(from), FacingDir) > 0.1f)
            {
                Topple();
                return false; // the topple is the reward; no damage from the arrow itself
            }
        }
        return false;
    }

    protected override void OnDeflect(Hit hit)
    {
        if (hit.Source is Player p)
        {
            var away = p.Pos - Pos;
            if (away.LengthSquared() > 0.001f) W.Move(p, Vector2.Normalize(away) * 0.5f);
        }
    }

    private void Topple()
    {
        State = S.Stunned;
        T = _phase2 ? 3.2f : 3.8f;
        _hitsThisStun = 0;
        W.App.Audio.Play("bosshurt");
        W.Shake(0.4f);
        W.Burst(new Vector3(Pos.X, 1.2f, Pos.Y), new Color(240, 60, 90), 16, 4, 0.12f, true);
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        HurtTime = 0.1f;
        _hitsThisStun++;
        if (Hp <= MaxHp / 2 && !_phase2 && Hp > 0)
        {
            _phase2 = true;
            State = S.Recover;
            T = 1.2f;
            W.App.Audio.Play("roar");
            W.Shake(0.6f);
            // call for help
            var c = W.Map.RoomCentre(W.CurrentRoom);
            W.Add(new Slime(c + new Vector2(-4, 1)) { CountsForClear = false, DropChance = 0.9f });
            W.Add(new Slime(c + new Vector2(4, 1)) { CountsForClear = false, DropChance = 0.9f });
        }
        else if (_hitsThisStun >= 3 && Hp > 0)
        {
            State = S.Recover;
            T = 1.0f;
        }
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 2.4f;
        Hp = 0;
        ContactDamage = 0;
        W.App.Audio.Play("roar");
        W.App.Audio.StopMusic();
        // wipe out remaining minions
        foreach (var e in W.All<Enemy>())
            if (e != this && W.InCurrentRoom(e.Pos)) e.TakeHit(new Hit { Damage = 99, Kind = HitKind.Explosion, From = e.Pos });
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Rising;
        T = 2.2f;
        W.App.Audio.Play("rumble");
        OnAwake?.Invoke(W);
    }

    public override void Update(float dt)
    {
        T -= dt;
        if (State == S.Dormant) return;
        if (State == S.Dying)
        {
            _slump = MathF.Min(1, _slump + dt);
            W.Shake(0.2f);
            if (W.Rng.NextDouble() < 0.3)
            {
                var at = new Vector3(Pos.X + (float)W.Rng.NextDouble() * 2 - 1, 0.5f + (float)W.Rng.NextDouble() * 1.5f, Pos.Y + (float)W.Rng.NextDouble() * 2 - 1);
                W.Burst(at, W.Rng.NextDouble() < 0.5 ? Pal.Stone : Pal.Flame, 6, 3, 0.15f, true);
                if (W.Rng.NextDouble() < 0.3) W.App.Audio.Play("smash");
            }
            if (T <= 0)
            {
                Dead = true;
                Defeated = true;
                W.Poof(new Vector3(Pos.X, 1f, Pos.Y));
                W.Burst(new Vector3(Pos.X, 1f, Pos.Y), Pal.Stone, 30, 5, 0.25f);
                W.App.Audio.Play("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }

        bool reeling = BaseUpdate(dt);
        float speedMul = _phase2 ? 1.4f : 1f;

        // arms and posture ease towards the pose for the current state
        float armGoal = State is S.SlamWindup ? 1 : State is S.Throw ? 0.7f : 0;
        _arms = MathHelper.Lerp(_arms, armGoal, MathF.Min(1, dt * (State == S.Slam ? 25 : 6)));
        float slumpGoal = State == S.Stunned ? 1 : 0;
        _slump = MathHelper.Lerp(_slump, slumpGoal, MathF.Min(1, dt * 6));

        switch (State)
        {
            case S.Rising:
                _rise = MathF.Min(1, _rise + dt / 2f);
                W.Shake(0.1f);
                if (T <= 0)
                {
                    _rise = 1;
                    State = S.Walk;
                    T = 2.5f;
                    W.App.Audio.Play("roar");
                    W.App.Audio.PlayMusic("boss");
                }
                break;
            case S.Walk:
                TurnTowards(ToPlayer, dt, 2.5f * speedMul);
                if (DistToPlayer > 2.0f) W.Move(this, FacingDir * 1.7f * speedMul * dt);
                _walk += dt * 5 * speedMul;
                if ((int)(_walk / MathHelper.Pi) != (int)((_walk - dt * 5 * speedMul) / MathHelper.Pi))
                {
                    W.App.Audio.Play("stomp");
                    W.Shake(0.08f);
                }
                if (T <= 0 || DistToPlayer < 2.6f)
                {
                    if (_phase2 && _throws < 1 && DistToPlayer > 4)
                    {
                        State = S.Throw;
                        T = 0.8f;
                        _throws++;
                    }
                    else
                    {
                        State = S.SlamWindup;
                        T = _phase2 ? 0.55f : 0.75f;
                        _throws = 0;
                    }
                }
                break;
            case S.Throw:
                TurnTowards(ToPlayer, dt, 5);
                if (T <= 0)
                {
                    var baseDir = Vector2.Normalize(ToPlayer);
                    for (int i = -1; i <= 1; i++)
                    {
                        float a = AngleOf(baseDir) + i * 0.32f;
                        var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));
                        W.Add(new EnemyShot(this, dir, 6.5f, EnemyShot.Kind.Rock, 2) { Pos = Pos + dir * 1.2f });
                    }
                    W.App.Audio.Play("throw");
                    State = S.Walk;
                    T = 1.5f;
                }
                break;
            case S.SlamWindup:
                TurnTowards(ToPlayer, dt, 3);
                if (T <= 0)
                {
                    State = S.Slam;
                    T = 0.35f;
                    W.App.Audio.Play("slam");
                    W.Shake(0.5f);
                    var impact = Pos + FacingDir * 1.6f;
                    var ip = new Vector3(impact.X, 0.1f, impact.Y);
                    W.Burst(ip, new Color(200, 190, 170), 20, 5, 0.16f);
                    W.Burst(ip, Pal.Rock, 10, 4, 0.2f);
                    if (Vector2.Distance(P.Pos, impact) < 2.1f)
                        P.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = impact, Source = this });
                }
                break;
            case S.Slam:
                if (T <= 0)
                {
                    State = S.EyeOpen;
                    T = _phase2 ? 1.7f : 2.4f;
                    W.App.Audio.Play("eyeopen");
                }
                break;
            case S.EyeOpen:
                TurnTowards(ToPlayer, dt, 1.2f);
                if (T <= 0)
                {
                    State = S.Walk;
                    T = 2.0f + (float)W.Rng.NextDouble();
                }
                break;
            case S.Stunned:
                if (T <= 0)
                {
                    State = S.Recover;
                    T = 0.8f;
                }
                break;
            case S.Recover:
                if (T <= 0)
                {
                    State = S.Walk;
                    T = 1.5f;
                    W.App.Audio.Play("roar");
                }
                break;
        }
    }

    public override bool Hittable => State != S.Dormant && State != S.Rising && State != S.Dying;

    public override void Draw(Renderer3D r)
    {
        float sink = (1 - _rise) * -2.6f;
        if (State == S.Dormant) return;
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 1.4f * _rise + 0.01f);
        float bob = MathF.Abs(MathF.Sin(_walk)) * 0.08f;
        float sway = MathF.Sin(_walk) * 0.06f;
        float flash = Flash;
        if (State == S.Dying) flash = (int)(T * 12) % 2 == 0 ? 0.8f : 0;
        var root = Matrix.CreateRotationX(-_slump * 0.75f) * Matrix.CreateRotationZ(sway) * Matrix.CreateTranslation(0, bob + sink - _slump * 0.25f, 0) * Root(1.15f);
        r.Draw(Models.GolemBody, root, flash: flash);
        bool eyeOpen = State is S.EyeOpen or S.Stunned;
        var eyeM = Matrix.CreateTranslation(0, 1.2f, 0.7f) * root;
        r.Draw(eyeOpen ? Models.GolemEyeOpen : Models.GolemEyeClosed, eyeM, flash: State == S.EyeOpen ? 0.15f + MathF.Sin(W.Time * 12) * 0.15f : flash);
        r.Draw(Models.GolemHead, Matrix.CreateRotationX(-_slump * 0.5f) * Matrix.CreateTranslation(0, 1.95f, -0.05f) * root, flash: flash);
        float armRaise = _arms * 2.6f;
        float armSwingL = State == S.Walk ? MathF.Sin(_walk) * 0.4f : 0;
        r.Draw(Models.GolemArm, Matrix.CreateRotationX(-armRaise + armSwingL) * Matrix.CreateTranslation(-1.25f, 1.7f, 0) * root, flash: flash);
        r.Draw(Models.GolemArm, Matrix.CreateRotationX(-armRaise - armSwingL) * Matrix.CreateTranslation(1.25f, 1.7f, 0) * root, flash: flash);
    }
}
