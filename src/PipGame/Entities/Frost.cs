using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// The hookshot head. It flies out in a straight line; a post reels Pip across, an enemy is
/// dazed and dragged in, a pickup is carried back, and anything else makes it spring back.
/// </summary>
public sealed class Hookshot : Entity
{
    private enum S { Out, Back, Latched }
    private S _s = S.Out;
    private readonly Player _owner;
    private readonly Vector2 _dir;
    private float _dist;
    private Pickup _carry;
    public const float MaxLength = 7.5f;

    public Hookshot(Player owner, Vector2 dir)
    {
        _owner = owner;
        _dir = dir;
        Facing = AngleOf(dir);
        Radius = 0.2f;
        Persistent = true;
    }

    private Vector2 Hand => _owner.Pos + _dir * 0.45f;

    public void Finish()
    {
        Dead = true;
        if (_carry != null) _carry.Pos = _owner.Pos;
    }

    private void Retract(bool clink)
    {
        if (_s != S.Out) return;
        _s = S.Back;
        if (clink)
        {
            W.App.Audio.Play("clink");
            W.Burst(new Vector3(Pos.X, 0.55f, Pos.Y), Color.White, 4, 2, 0.06f, true);
        }
    }

    public override void Update(float dt)
    {
        if (_owner.Dead || _owner.State is not (Player.St.Hook or Player.St.Pulled))
        {
            Finish();
            return;
        }
        switch (_s)
        {
            case S.Out:
            {
                const float speed = 22f;
                int steps = 3;
                for (int i = 0; i < steps && _s == S.Out; i++)
                {
                    var next = Pos + _dir * speed * dt / steps;
                    _dist += speed * dt / steps;
                    // entities first, so a post set against a wall still catches
                    foreach (var e in W.Entities)
                    {
                        if (e == _owner || e == this || e.Dead || e is Projectile || !W.IsActive(e)) continue;
                        bool touching;
                        if (e.Half != Vector2.Zero)
                            touching = MathF.Abs(e.Pos.X - next.X) < e.Half.X + 0.15f && MathF.Abs(e.Pos.Y - next.Y) < e.Half.Y + 0.15f;
                        else touching = Vector2.Distance(e.Pos, next) < e.Radius + 0.2f;
                        if (!touching) continue;
                        if (e.HookAnchor)
                        {
                            _s = S.Latched;
                            Pos = e.Pos - _dir * (e.Radius * 0.6f);
                            W.App.Audio.Play("latch");
                            W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), Pal.Gold, 6, 2, 0.07f, true);
                            _owner.BeginPull(e.Pos);
                            break;
                        }
                        if (e is Pickup p && p.Kind is ItemKind.Heart or ItemKind.GemGreen or ItemKind.GemBlue or ItemKind.GemRed or ItemKind.Arrows or ItemKind.Bombs)
                        {
                            _carry = p;
                            Retract(false);
                            break;
                        }
                        if (e.Hittable)
                        {
                            e.TakeHit(new Hit { Damage = 1, Kind = HitKind.Hook, From = _owner.Pos, Source = _owner });
                            Retract(false);
                            break;
                        }
                        if (e.Solid)
                        {
                            Retract(true);
                            break;
                        }
                    }
                    if (_s != S.Out) break;
                    if (W.BoxBlocked(next, 0.08f, this, ignoreEntities: true, forFlying: true) || (W.Map.IsDungeon && !W.InCurrentRoom(next)))
                    {
                        Retract(true);
                        break;
                    }
                    Pos = next;
                    if (_dist >= MaxLength) Retract(false);
                }
                break;
            }
            case S.Back:
            {
                var d = Hand - Pos;
                float step = 26f * dt;
                if (d.Length() <= step)
                {
                    Finish();
                    _owner.HookFinished();
                    return;
                }
                Pos += Vector2.Normalize(d) * step;
                if (_carry != null && !_carry.Dead) _carry.Pos = Pos;
                break;
            }
            case S.Latched:
                break; // the player is being pulled; Player calls Finish()
        }
    }

    public override void Draw(Renderer3D r)
    {
        var start = new Vector3(Hand.X, 0.55f, Hand.Y);
        var end = new Vector3(Pos.X, 0.55f, Pos.Y);
        float len = Vector3.Distance(start, end);
        int links = Math.Max(1, (int)(len / 0.22f));
        for (int i = 1; i < links; i++)
        {
            var p = Vector3.Lerp(start, end, i / (float)links);
            r.Draw(Models.Cube, Matrix.CreateScale(0.07f, 0.07f, 0.12f) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(p), new Color(170, 180, 200), 0, false);
        }
        r.Draw(Models.HookHead, Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(end));
    }
}

/// <summary>A wooden post with an iron ring: hookshot it to be pulled across gaps.</summary>
public sealed class HookPost : Entity
{
    public HookPost(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.35f;
    }

    public override bool HookAnchor => true;
    public override bool BlocksArrows => true;

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.38f, 0.8f);
        r.Draw(Models.HookPost, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
    }
}

/// <summary>An ice bat: flutters in loops and swoops at the hero. It flies over chasms.</summary>
public sealed class Bat : Enemy
{
    public bool Fire;
    public bool Sky;   // a hawk: tougher and quicker on the wing
    private float _phase;
    private Vector2 _drift;

    public Bat(Vector2 pos)
    {
        Pos = pos;
        Hp = 1;
        Radius = 0.3f;
        ContactDamage = 1;
        DropChance = 0.3f;
    }

    public override void Added()
    {
        if (Sky) Hp = 2;
        base.Added();
        _phase = (float)W.Rng.NextDouble() * 6;
    }

    public override void Update(float dt)
    {
        _phase += dt;
        Y = 0.7f + MathF.Sin(_phase * 5) * 0.12f;
        if (BaseUpdate(dt)) return;
        T -= dt;
        if (T <= 0)
        {
            T = 0.6f + (float)W.Rng.NextDouble() * 0.6f;
            var toP = DistToPlayer < 7 && P.State != Player.St.Dead ? Vector2.Normalize(ToPlayer) : Vector2.Zero;
            _drift = Vector2.Normalize(toP * 1.4f + RandomDir() * 0.8f + new Vector2(0.001f, 0));
        }
        var swirl = new Vector2(MathF.Cos(_phase * 3), MathF.Sin(_phase * 3)) * 0.8f;
        W.Move(this, (_drift * (Sky ? 4.2f : 3.0f) + swirl) * dt);
        Facing = AngleOf(_drift);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.25f, 0.6f);
        float flap = MathF.Sin(_phase * 22) * 0.7f;
        var root = Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Y, Pos.Y);
        var body = Sky ? Models.HawkBody : Fire ? Models.FireBatBody : Models.BatBody;
        var wing = Sky ? Models.HawkWing : Fire ? Models.FireBatWing : Models.BatWing;
        r.Draw(body, root, flash: Flash);
        r.Draw(wing, Matrix.CreateRotationZ(flap) * Matrix.CreateTranslation(0.12f, 0.05f, 0) * root, flash: Flash);
        r.Draw(wing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(-flap) * Matrix.CreateTranslation(-0.12f, 0.05f, 0) * root, flash: Flash);
        if (Fire && W.Rng.NextDouble() < 0.15) W.Burst(new Vector3(Pos.X, Y, Pos.Y), Pal.Flame, 1, 0.5f, 0.05f, true);
    }
}

/// <summary>A crystal growth that spits ice shards along rows and columns.</summary>
public sealed class Turret : Enemy
{
    public bool Fire;
    private float _cool = 1.5f;
    private float _windup;
    private Vector2 _aim;
    protected override float GustPush => 0f; // rooted in the floor

    public Turret(Vector2 pos)
    {
        Pos = pos;
        Hp = 2;
        Radius = 0.42f;
        Solid = true;
        ContactDamage = 0;
        DropChance = 0.5f;
    }

    protected override bool OnHooked(Hit hit)
    {
        W.App.Audio.Play("clink");
        return true;
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        Knock = Vector2.Zero;
        var to = ToPlayer;
        if (_windup > 0)
        {
            _windup -= dt;
            if (_windup <= 0)
            {
                W.Add(new EnemyShot(this, _aim, 7.5f, Fire ? EnemyShot.Kind.Fireball : EnemyShot.Kind.IceShard, Fire ? 2 : 1) { Pos = Pos + _aim * 0.55f });
                W.App.Audio.Play(Fire ? "flame" : "shard");
                _cool = 1.8f;
            }
            return;
        }
        _cool -= dt;
        if (_cool > 0 || P.State == Player.St.Dead || to.Length() > 9) return;
        if (MathF.Abs(to.X) < 0.6f) _aim = new Vector2(0, MathF.Sign(to.Y));
        else if (MathF.Abs(to.Y) < 0.6f) _aim = new Vector2(MathF.Sign(to.X), 0);
        else return;
        _windup = 0.45f;
        Facing = AngleOf(_aim);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.45f, 0.7f);
        float glow = _windup > 0 ? 0.5f - _windup : Flash;
        float spin = W.Time * 0.6f + Home.X;
        r.Draw(Fire ? Models.FireTurret : Models.Turret, Matrix.CreateRotationY(spin) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), flash: MathF.Max(0, glow));
    }
}

/// <summary>An icicle that drops from the ceiling after its shadow warns where.</summary>
public sealed class Icicle : Entity
{
    private float _t = 1.1f;
    private float _y = 6f;

    public Icicle(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.5f;
    }

    public override void Update(float dt)
    {
        _t -= dt;
        if (_t > 0) return;
        _y -= dt * 22;
        if (_y <= 0)
        {
            Dead = true;
            W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), new Color(200, 235, 255), 12, 3.5f, 0.12f);
            W.App.Audio.Play("smash");
            if (Vector2.Distance(W.Player.Pos, Pos) < 0.85f)
                W.Player.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = Pos, Source = this });
        }
    }

    public override void Draw(Renderer3D r)
    {
        float s = MathHelper.Clamp(1.4f - _t, 0.2f, 1f);
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.55f * s, s);
        if (_t <= 0.25f) r.Draw(Models.Icicle, Matrix.CreateTranslation(Pos.X, MathF.Max(0, _y), Pos.Y), flash: 0.15f);
    }
}

/// <summary>A wall of ice across the east trail. The Sunstone's warmth melts it.</summary>
public sealed class IceBarrier : Entity
{
    private float _melt = -1;

    public IceBarrier(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Half = new Vector2(0.5f, 1.5f);
        Radius = 0.5f;
    }

    public override void Added()
    {
        if (W.Save.Has("ice_melted")) Dead = true;
    }

    public override bool CanInteract => _melt < 0;
    public override string InteractLabel => "Look";

    public override void Interact()
    {
        if (!W.Save.Has("got:sunstone"))
        {
            W.App.Play.Say("", new[] { "A wall of thick blue ice blocks the trail east. It's freezing to the touch.", "Where is all this ice coming from...?" });
            return;
        }
        W.App.Play.Say("", new[] { "The Sunstone in Pip's pack begins to glow...", "Warm light pours over the ice. It's melting!" }, () =>
        {
            _melt = 0;
            W.App.Audio.Play("secret");
        });
    }

    public override void Update(float dt)
    {
        if (_melt < 0) return;
        _melt += dt * 0.7f;
        if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X + (float)W.Rng.NextDouble() - 0.5f, 0.6f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() * 3 - 1.5f), new Color(200, 235, 255), 2, 1.5f, 0.08f);
        if (_melt >= 1)
        {
            Dead = true;
            W.Save.Set("ice_melted");
            W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
        }
    }

    public override void Draw(Renderer3D r)
    {
        float s = _melt < 0 ? 1 : 1 - _melt;
        for (int i = -1; i <= 1; i++)
            r.Draw(Models.IceBlock, Matrix.CreateScale(1, s, 1) * Matrix.CreateRotationY(i * 0.4f + Pos.X) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y + i), flash: _melt > 0 ? _melt * 0.5f : 0);
    }
}

/// <summary>Falling snow around the camera.</summary>
public sealed class Snowfall : Entity
{
    private readonly Vector3[] _flakes = new Vector3[140];
    private bool _init;

    public Snowfall()
    {
        Persistent = true;
        Radius = 0.01f;
    }

    public override void Update(float dt)
    {
        var c = W.Camera.Target;
        Pos = new Vector2(c.X, c.Z);
        if (!_init)
        {
            for (int i = 0; i < _flakes.Length; i++) _flakes[i] = Spawn(c, true);
            _init = true;
        }
        for (int i = 0; i < _flakes.Length; i++)
        {
            var f = _flakes[i];
            f.Y -= dt * 1.4f;
            f.X += MathF.Sin(W.Time * 1.3f + i) * dt * 0.5f + dt * 0.4f;
            if (f.Y < 0 || MathF.Abs(f.X - c.X) > 13 || MathF.Abs(f.Z - c.Z) > 11) f = Spawn(c, false);
            _flakes[i] = f;
        }
    }

    private Vector3 Spawn(Vector3 c, bool anyHeight) =>
        new(c.X + (float)W.Rng.NextDouble() * 26 - 13, anyHeight ? (float)W.Rng.NextDouble() * 6 : 6, c.Z + (float)W.Rng.NextDouble() * 20 - 9);

    public override void Draw(Renderer3D r)
    {
        foreach (var f in _flakes)
            r.Draw(Models.Cube, Matrix.CreateScale(0.06f) * Matrix.CreateTranslation(f), Color.White, 0.6f, false);
    }
}
