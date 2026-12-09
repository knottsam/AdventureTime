using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Corvin Ashfeather, the crow sorcerer behind all of Pip's troubles. He floats out of reach and
/// hurls great fireballs: bat one back with the sword to knock him down, then strike. At half health
/// he wraps himself in orbiting flames that only a bomb blast can break, and calls fire bats.
/// The hookshot can also yank him down when he isn't shielded.
/// </summary>
public sealed class Corvin : Enemy, IBlastable, IBoss
{
    public enum S { Dormant, Descend, Float, Cast, Stunned, Recover, Chant, Dying }
    public S State = S.Dormant;
    private float _height = 6f;
    private Vector2 _target;
    private int _anchor;
    private bool _phase2;
    private bool _shield;
    private int _hitsThisStun;
    private bool _rallied;
    private float _orbit;
    private float _stunLen;
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    private static readonly Vector2[] Anchors = { new(8, 3.2f), new(3.5f, 3.5f), new(12.5f, 3.5f), new(4f, 7f), new(12f, 7f) };

    public Corvin(Vector2 pos)
    {
        Pos = pos;
        Hp = 9;
        Radius = 0.6f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "CORVIN ASHFEATHER";
    public Color BarColour => _phase2 ? new Color(255, 150, 60) : new Color(170, 80, 220);
    public bool Phase2 => _phase2;
    public bool Shielded => _shield;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public override bool Hittable => State is not (S.Dormant or S.Descend or S.Dying);
    private Vector2 RoomOrigin => W.Map.RoomRect(W.Map.RoomOf(Home)).Location.ToVector2();

    protected override bool Vulnerable(Hit hit) => State == S.Stunned && hit.Kind is HitKind.Sword or HitKind.Explosion;

    protected override bool OnHooked(Hit hit)
    {
        if (!_shield && State is S.Float or S.Cast)
        {
            KnockDown(2.2f);
            W.App.Audio.Play("latch");
            return true;
        }
        W.App.Audio.Play("clink");
        return true;
    }

    public override bool TakeHit(Hit hit)
    {
        // arrows interrupt a spell but do no harm
        if (hit.Kind == HitKind.Arrow && State == S.Cast)
        {
            State = S.Float;
            T = 1.0f;
            Flash = 0.6f;
            W.App.Audio.Play("bonk");
            return true;
        }
        return base.TakeHit(hit);
    }

    /// <summary>A bomb went off nearby.</summary>
    public void OnBlast(GameWorld w)
    {
        if (State is S.Dormant or S.Descend or S.Dying) return;
        if (_shield)
        {
            _shield = false;
            w.App.Audio.Play("bosshurt");
            w.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), Pal.Flame, 20, 4, 0.12f, true);
            KnockDown(3.2f);
        }
        else if (State == S.Stunned) TakeHit(new Hit { Damage = 1, Kind = HitKind.Explosion, From = Pos + Vector2.UnitY });
    }

    /// <summary>A reflected fireball reached Corvin. Returns true if it's used up.</summary>
    public bool FireballReturned(EnemyShot shot)
    {
        if (State is S.Stunned or S.Dying) return true;
        if (_shield)
        {
            W.App.Audio.Play("clink");
            W.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), Pal.Flame, 8, 3, 0.1f, true);
            return true;
        }
        if (_phase2 && !_rallied && W.Rng.NextDouble() < 0.6)
        {
            _rallied = true;
            shot.Rally();
            return false;
        }
        KnockDown(_phase2 ? 3.0f : 3.6f);
        W.App.Audio.Play("bosshurt");
        W.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), new Color(200, 230, 255), 16, 4, 0.12f, true);
        return true;
    }

    private void KnockDown(float time)
    {
        State = S.Stunned;
        T = time;
        _stunLen = time;
        _hitsThisStun = 0;
        W.Shake(0.3f);
        foreach (var s in W.All<EnemyShot>()) if (s.Owner == this) s.Dead = true;
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        HurtTime = 0.1f;
        _hitsThisStun++;
        if (Hp <= 5 && !_phase2 && Hp > 0)
        {
            _phase2 = true;
            State = S.Recover;
            T = 1.2f;
            W.App.Audio.Play("roar");
            W.Shake(0.5f);
            var o = RoomOrigin;
            W.Add(new Bat(o + new Vector2(3, 5)) { Fire = true, CountsForClear = false, DropChance = 0.8f });
            W.Add(new Bat(o + new Vector2(13, 5)) { Fire = true, CountsForClear = false, DropChance = 0.8f });
            W.App.Play.Toast("Corvin's flames swirl! A bomb could break them.");
        }
        else if (_hitsThisStun >= 3 && Hp > 0)
        {
            State = S.Recover;
            T = 0.8f;
        }
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 3f;
        Hp = 0;
        _shield = false;
        W.App.Audio.Play("roar");
        W.App.Audio.StopMusic();
        foreach (var e in W.All<Enemy>()) if (e != this && W.InCurrentRoom(e.Pos)) e.Dead = true;
        foreach (var s in W.All<EnemyShot>()) s.Dead = true;
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Descend;
        T = 2.4f;
        W.App.Audio.Play("rumble");
        OnAwake?.Invoke(W);
    }

    private void NextAnchor()
    {
        int n;
        do n = W.Rng.Next(Anchors.Length); while (n == _anchor);
        _anchor = n;
        _target = RoomOrigin + Anchors[n];
    }

    public override void Update(float dt)
    {
        T -= dt;
        _orbit += dt * 3.2f;
        if (State == S.Dormant) return;
        if (State == S.Dying)
        {
            _height = MathHelper.Lerp(_height, 0, dt * 2);
            W.Shake(0.15f);
            if (W.Rng.NextDouble() < 0.35)
                W.Burst(new Vector3(Pos.X + (float)W.Rng.NextDouble() - 0.5f, 0.5f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() - 0.5f), W.Rng.NextDouble() < 0.5 ? new Color(60, 40, 70) : Pal.Flame, 4, 2.5f, 0.12f, true);
            if (T <= 0)
            {
                Dead = true;
                Defeated = true;
                W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(40, 30, 50), 40, 4, 0.16f);
                W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
                W.App.Audio.Play("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }

        BaseUpdate(dt);
        Knock = Vector2.Zero;

        // shield orbs scorch Pip
        if (_shield)
            for (int i = 0; i < 4; i++)
            {
                float a = _orbit + i * MathHelper.PiOver2;
                var orb = Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.3f;
                if (Vector2.Distance(orb, P.Pos) < 0.45f && _height < 2f)
                    P.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = orb, Source = this });
            }

        float hoverY = State == S.Chant ? 0.4f : 1.5f;
        switch (State)
        {
            case S.Descend:
                _height = MathHelper.Lerp(_height, 1.5f, dt * 2);
                if (T <= 0)
                {
                    State = S.Float;
                    T = 1.2f;
                    NextAnchor();
                    W.App.Audio.Play("roar");
                    W.App.Audio.PlayMusic("finalboss");
                }
                break;
            case S.Float:
            {
                var d = _target - Pos;
                if (d.Length() > 0.1f) Pos += Vector2.Normalize(d) * MathF.Min(d.Length(), (_phase2 ? 4.5f : 3.4f) * dt);
                TurnTowards(ToPlayer, dt, 6);
                _height = MathHelper.Lerp(_height, hoverY + MathF.Sin(W.Time * 3) * 0.15f, dt * 4);
                if (T <= 0 && d.Length() < 0.3f)
                {
                    if (_phase2 && _shield && W.Rng.NextDouble() < 0.45)
                    {
                        State = S.Chant;
                        T = 3.2f;
                        W.App.Audio.Play("eyeopen");
                    }
                    else
                    {
                        State = S.Cast;
                        T = _phase2 ? 0.75f : 0.95f;
                        W.App.Audio.Play("charge");
                    }
                }
                break;
            }
            case S.Cast:
                TurnTowards(ToPlayer, dt, 8);
                _height = MathHelper.Lerp(_height, hoverY, dt * 4);
                if (T <= 0)
                {
                    var dir = Vector2.Normalize(ToPlayer + new Vector2(0.001f, 0));
                    var shot = new EnemyShot(this, dir, _phase2 ? 7f : 6f, EnemyShot.Kind.BigFireball, 2) { Pos = Pos + dir * 0.8f, Reflectable = true, Life = 4f };
                    shot.Radius = 0.35f;
                    shot.Height = 0.9f;
                    W.Add(shot);
                    W.App.Audio.Play("flame");
                    _rallied = false;
                    State = S.Float;
                    T = 1.6f + (float)W.Rng.NextDouble();
                    NextAnchor();
                }
                break;
            case S.Chant:
                // lands to channel: the moment to plant a bomb under him
                _height = MathHelper.Lerp(_height, hoverY, dt * 5);
                TurnTowards(ToPlayer, dt, 3);
                if (W.Rng.NextDouble() < 0.3) W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), Pal.Flame, 1, 1.5f, 0.07f, true);
                if (T <= 0)
                {
                    State = S.Cast;
                    T = 0.6f;
                    W.App.Audio.Play("charge");
                }
                break;
            case S.Stunned:
                _height = MathHelper.Lerp(_height, 0, dt * 8);
                if (T <= 0)
                {
                    State = S.Recover;
                    T = 0.8f;
                }
                break;
            case S.Recover:
                _height = MathHelper.Lerp(_height, 1.5f, dt * 3);
                if (T <= 0)
                {
                    if (_phase2) _shield = true;
                    State = S.Float;
                    T = 1.0f;
                    NextAnchor();
                }
                break;
        }
        Y = _height;
    }

    public override void Draw(Renderer3D r)
    {
        if (State == S.Dormant) return;
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.7f, MathHelper.Clamp(1.2f - _height * 0.2f, 0.3f, 1f));
        float flash = Flash;
        if (State == S.Dying) flash = (int)(T * 10) % 2 == 0 ? 0.7f : 0;
        bool down = State == S.Stunned;
        var tilt = down ? Matrix.CreateRotationX(-1.2f) * Matrix.CreateTranslation(0, 0.25f, 0) : Matrix.CreateRotationX(State == S.Cast ? -0.15f : 0.08f);
        float bob = down ? 0 : MathF.Sin(W.Time * 3) * 0.05f;
        var root = tilt * Matrix.CreateTranslation(0, bob, 0) * Root(1.15f);
        r.Draw(Models.CorvinBody, root, flash: flash);
        float flap = MathF.Sin(W.Time * (State == S.Cast ? 14 : 4)) * 0.3f;
        r.Draw(Models.CorvinWing, Matrix.CreateRotationZ(-0.4f - flap) * Matrix.CreateTranslation(0.32f, 0.85f, 0) * root, flash: flash);
        r.Draw(Models.CorvinWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(0.4f + flap) * Matrix.CreateTranslation(-0.32f, 0.85f, 0) * root, flash: flash);
        r.Draw(Models.CorvinHead, Matrix.CreateTranslation(0, 1.12f, 0.02f) * root, flash: flash);
        float raise = State == S.Cast ? -1.1f : State == S.Chant ? -0.6f : 0;
        r.Draw(Models.CorvinStaff, Matrix.CreateRotationX(raise) * Matrix.CreateTranslation(0.45f, 0.5f, 0.2f) * root, flash: flash);
        if (State == S.Cast)
        {
            var tip = Vector3.Transform(new Vector3(0, 1.1f, 0), Matrix.CreateRotationX(raise) * Matrix.CreateTranslation(0.45f, 0.5f, 0.2f) * root);
            float g = 1 - MathHelper.Clamp(T, 0, 1);
            r.Draw(Models.Fireball, Matrix.CreateScale(0.4f + g * 1.0f) * Matrix.CreateTranslation(tip), flash: 0.5f, outline: false);
        }
        if (_shield)
            for (int i = 0; i < 4; i++)
            {
                float a = _orbit + i * MathHelper.PiOver2;
                var orb = new Vector3(Pos.X + MathF.Cos(a) * 1.3f, _height + 0.7f, Pos.Y + MathF.Sin(a) * 1.3f);
                r.Draw(Models.Fireball, Matrix.CreateScale(1.1f) * Matrix.CreateRotationY(W.Time * 5 + i) * Matrix.CreateTranslation(orb), flash: 0.5f, outline: false);
            }
    }
}
