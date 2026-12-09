using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Stormwing, the great storm owl of the Windmill Spire. It hovers inside a cyclone that turns aside
/// swords and arrows and throws volleys of feather darts. A gust from the Gale Fan blows the cyclone
/// apart and drops it to the floor, dazed: that's the moment to strike. At half health it calls hawks
/// and beats up gales that shove Pip towards the open sky (brace with the shield).
/// </summary>
public sealed class Stormwing : Enemy, IBoss
{
    public enum S { Dormant, Descend, Hover, Volley, Gale, Stunned, Recover, Dying }
    public S State = S.Dormant;
    private float _height = 7f;
    private Vector2 _target;
    private int _anchor;
    private bool _phase2;
    private bool _cyclone = true;
    private int _hitsThisStun;
    private float _swirl;
    private float _fresh;  // seconds a newly re-formed cyclone shrugs off gusts
    private float _thin;   // phase two: seconds left to land the second gust before the cyclone thickens again
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    private static readonly Vector2[] Anchors = { new(8, 3.6f), new(4.6f, 4f), new(11.4f, 4f), new(5f, 7f), new(11f, 7f) };

    public Stormwing(Vector2 pos)
    {
        Pos = pos;
        Hp = 10;
        Radius = 0.7f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "STORMWING";
    public Color BarColour => _phase2 ? new Color(255, 220, 90) : new Color(120, 170, 230);
    public bool Phase2 => _phase2;
    public bool Cycloned => _cyclone;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public override bool Hittable => State is not (S.Dormant or S.Descend or S.Dying);
    private Vector2 RoomOrigin => W.Map.RoomRect(W.Map.RoomOf(Home)).Location.ToVector2();

    protected override bool Vulnerable(Hit hit) => State == S.Stunned && hit.Kind is HitKind.Sword or HitKind.Explosion or HitKind.Arrow;

    protected override bool OnHooked(Hit hit)
    {
        W.App.Audio.Play("clink");
        return true;
    }

    protected override bool OnGust(Hit hit)
    {
        if (State is S.Dormant or S.Descend or S.Dying or S.Stunned or S.Recover) return false;
        if (State == S.Gale || _fresh > 0)
        {
            // its own gale (or a freshly spun-up cyclone) is stronger than the fan: the gust just blows back
            W.Burst(new Vector3(Pos.X, _height + 0.8f, Pos.Y), Color.White, 6, 2, 0.08f, true);
            W.App.Audio.Play("clink");
            return false;
        }
        if (_cyclone && _phase2 && _thin <= 0)
        {
            // the storm-hardened cyclone takes two quick gusts: this one only thins it
            _thin = 2.5f;
            W.App.Audio.Play("bonk");
            W.Burst(new Vector3(Pos.X, _height + 0.8f, Pos.Y), new Color(235, 245, 255), 10, 3, 0.1f, true);
            return true;
        }
        if (_cyclone)
        {
            _cyclone = false;
            _thin = 0;
            W.App.Audio.Play("bosshurt");
            W.Burst(new Vector3(Pos.X, _height + 0.8f, Pos.Y), new Color(235, 245, 255), 24, 5, 0.14f, true);
            KnockDown(_phase2 ? 2.8f : 3.2f);
            return true;
        }
        // caught without its cyclone: the gust still knocks it out of the air
        KnockDown(2.2f);
        return true;
    }

    private void KnockDown(float time)
    {
        State = S.Stunned;
        T = time;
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
            W.Add(new Bat(o + new Vector2(3.5f, 8)) { Sky = true, CountsForClear = false, DropChance = 0.8f });
            W.Add(new Bat(o + new Vector2(12.5f, 8)) { Sky = true, CountsForClear = false, DropChance = 0.8f });
            W.App.Play.Toast("Stormwing calls up a gale! Hold your shield to brace.");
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
        _cyclone = false;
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

    private void Volley()
    {
        int n = _phase2 ? 5 : 3;
        float spread = _phase2 ? 0.28f : 0.32f;
        float baseA = AngleOf(ToPlayer);
        for (int i = 0; i < n; i++)
        {
            float a = baseA + (i - (n - 1) / 2f) * spread;
            var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));
            var shot = new EnemyShot(this, dir, _phase2 ? 7.5f : 6.5f, EnemyShot.Kind.Feather, 1) { Pos = Pos + dir * 0.9f, Life = 3f };
            shot.Height = 0.7f;
            W.Add(shot);
        }
        W.App.Audio.Play("arrow");
    }

    public override void Update(float dt)
    {
        T -= dt;
        _swirl += dt * (State == S.Gale ? 14f : 8f);
        if (_thin > 0) _thin -= dt;
        if (_fresh > 0) _fresh -= dt;
        if (State == S.Dormant) return;
        if (State == S.Dying)
        {
            _height = MathHelper.Lerp(_height, 0, dt * 2);
            W.Shake(0.15f);
            if (W.Rng.NextDouble() < 0.35)
                W.Burst(new Vector3(Pos.X + (float)W.Rng.NextDouble() - 0.5f, 0.5f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() - 0.5f),
                    W.Rng.NextDouble() < 0.5 ? new Color(96, 108, 136) : new Color(255, 240, 120), 4, 2.5f, 0.12f, true);
            if (T <= 0)
            {
                Dead = true;
                Defeated = true;
                W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(214, 222, 236), 40, 4, 0.16f);
                W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
                W.App.Audio.Play("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }

        BaseUpdate(dt);
        Knock = Vector2.Zero;

        // the cyclone buffets anyone who comes close
        if (_cyclone && State is not S.Stunned)
        {
            var away = P.Pos - Pos;
            float d = away.Length();
            if (d < 2.2f && d > 0.01f) P.Drift += away / d * 3.5f;
            if (d < 1.1f) P.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
        }

        switch (State)
        {
            case S.Descend:
                _height = MathHelper.Lerp(_height, 1.6f, dt * 2);
                if (T <= 0)
                {
                    State = S.Hover;
                    T = 1.2f;
                    NextAnchor();
                    W.App.Audio.Play("roar");
                    W.App.Audio.PlayMusic("stormwing");
                }
                break;
            case S.Hover:
            {
                var d = _target - Pos;
                if (d.Length() > 0.1f) Pos += Vector2.Normalize(d) * MathF.Min(d.Length(), (_phase2 ? 4.2f : 3.2f) * dt);
                TurnTowards(ToPlayer, dt, 6);
                _height = MathHelper.Lerp(_height, 1.6f + MathF.Sin(W.Time * 3) * 0.2f, dt * 4);
                if (T <= 0 && d.Length() < 0.3f)
                {
                    if (_phase2 && W.Rng.NextDouble() < 0.4)
                    {
                        State = S.Gale;
                        T = 2.4f;
                        W.App.Audio.Play("gust");
                    }
                    else
                    {
                        State = S.Volley;
                        T = 0.8f;
                        W.App.Audio.Play("charge");
                    }
                }
                break;
            }
            case S.Volley:
                TurnTowards(ToPlayer, dt, 8);
                if (T <= 0)
                {
                    Volley();
                    State = S.Hover;
                    T = 1.4f + (float)W.Rng.NextDouble();
                    NextAnchor();
                }
                break;
            case S.Gale:
            {
                // great wingbeats: a steady wind pushing Pip away
                TurnTowards(ToPlayer, dt, 4);
                var away = P.Pos - Pos;
                if (away.LengthSquared() > 0.01f) P.Drift += Vector2.Normalize(away) * 3.8f;
                if (W.Rng.NextDouble() < 0.8)
                {
                    var dir = Vector2.Normalize(away + new Vector2(0.001f, 0));
                    var side = new Vector2(-dir.Y, dir.X) * ((float)W.Rng.NextDouble() - 0.5f) * 3f;
                    var at = Pos + dir * 1.2f + side;
                    W.Particles.Add(new Particle
                    {
                        Pos = new Vector3(at.X, 0.3f + (float)W.Rng.NextDouble(), at.Y),
                        Vel = new Vector3(dir.X, 0, dir.Y) * 10f,
                        Color = new Color(240, 248, 255),
                        Size = 0.08f,
                        Life = 0.6f,
                        MaxLife = 0.6f,
                    });
                }
                if (T <= 0)
                {
                    Volley();
                    State = S.Hover;
                    T = 1.2f;
                    NextAnchor();
                }
                break;
            }
            case S.Stunned:
                _height = MathHelper.Lerp(_height, 0, dt * 8);
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 1.6f, Pos.Y), new Color(255, 240, 120), 1, 1f, 0.06f, true);
                if (T <= 0)
                {
                    State = S.Recover;
                    T = 0.8f;
                }
                break;
            case S.Recover:
                _height = MathHelper.Lerp(_height, 1.6f, dt * 3);
                if (T <= 0)
                {
                    _cyclone = true;
                    _fresh = 2.0f;
                    W.App.Audio.Play("gust");
                    State = S.Hover;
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
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.8f, MathHelper.Clamp(1.2f - _height * 0.2f, 0.3f, 1f));
        float flash = Flash;
        if (State == S.Dying) flash = (int)(T * 10) % 2 == 0 ? 0.7f : 0;
        bool down = State == S.Stunned;
        var tilt = down ? Matrix.CreateRotationZ(0.5f) * Matrix.CreateTranslation(0, 0.1f, 0) : Matrix.CreateRotationX(State == S.Volley ? -0.2f : 0.05f);
        float bob = down ? 0 : MathF.Sin(W.Time * 3) * 0.06f;
        var root = tilt * Matrix.CreateTranslation(0, bob, 0) * Root(1.25f);
        r.Draw(Models.StormwingBody, root, flash: flash);
        float speed = State is S.Gale ? 16 : State is S.Volley ? 10 : down ? 2 : 6;
        float flap = MathF.Sin(W.Time * speed) * (down ? 0.15f : 0.5f);
        float spread = State is S.Gale or S.Volley ? -0.2f : down ? 0.9f : 0.1f;
        r.Draw(Models.StormwingWing, Matrix.CreateRotationZ(spread - flap) * Matrix.CreateTranslation(0.5f, 0.95f, -0.05f) * root, flash: flash);
        r.Draw(Models.StormwingWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(-spread + flap) * Matrix.CreateTranslation(-0.5f, 0.95f, -0.05f) * root, flash: flash);
        float dizzy = down ? MathF.Sin(W.Time * 6) * 0.25f : 0;
        r.Draw(Models.StormwingHead, Matrix.CreateRotationY(dizzy) * Matrix.CreateTranslation(0, 1.38f, 0.02f) * root, flash: flash);
        if (down)
            for (int i = 0; i < 3; i++)
            {
                float a = W.Time * 4 + i * MathHelper.TwoPi / 3;
                r.Draw(Models.Feather, Matrix.CreateScale(0.6f) * Matrix.CreateRotationY(a + MathHelper.PiOver2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.5f, _height + 2.5f, Pos.Y + MathF.Sin(a) * 0.5f), outline: false);
            }
        if (_cyclone)
            for (int i = 0; i < 4; i++)
            {
                float h = _height + 0.3f + i * 0.55f;
                float s = (2.0f + i * 0.35f + (State == S.Gale ? 0.5f : 0)) * (_thin > 0 ? 0.7f : 1f);
                r.Draw(Models.GustSwirl, Matrix.CreateScale(s) * Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateRotationY(_swirl * (1 + i * 0.2f)) * Matrix.CreateTranslation(Pos.X, h, Pos.Y), outline: false, alpha: _thin > 0 ? 0.25f : 0.45f);
            }
    }
}
