using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A gust from the Gale Fan. It rushes forward a few tiles: light foes are shoved and dazed (and
/// can be blown off a ledge), push blocks slide, pinwheels spin, leaf piles scatter, bombs roll
/// and enemy shots are blown apart. Walls and other solid things stop it.
/// </summary>
public sealed class Gust : Entity
{
    public const float Range = 6.5f;
    public const float Speed = 15f;
    private readonly Entity _owner;
    private readonly Vector2 _dir;
    private float _dist;
    private readonly HashSet<Entity> _touched = new();

    public Gust(Entity owner, Vector2 pos, Vector2 dir)
    {
        _owner = owner;
        Pos = pos;
        _dir = dir;
        Facing = AngleOf(dir);
        Radius = 0.45f;
        Persistent = true;
    }

    public Vector2 Dir => _dir;

    private static Vector2 Cardinal(Vector2 d) =>
        MathF.Abs(d.X) > MathF.Abs(d.Y) ? new Vector2(MathF.Sign(d.X), 0) : new Vector2(0, MathF.Sign(d.Y));

    private void End(bool puff)
    {
        Dead = true;
        if (puff) W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), new Color(235, 245, 255), 8, 2f, 0.1f);
    }

    public override void Update(float dt)
    {
        const int steps = 3;
        for (int i = 0; i < steps && !Dead; i++)
        {
            float s = Speed * dt / steps;
            var next = Pos + _dir * s;
            foreach (var e in W.Entities.ToArray())
            {
                if (e == _owner || e == this || e.Dead || e is Pickup || e is Gust || !W.IsActive(e) || _touched.Contains(e)) continue;
                bool touching = e.Half != Vector2.Zero
                    ? MathF.Abs(e.Pos.X - next.X) < e.Half.X + 0.35f && MathF.Abs(e.Pos.Y - next.Y) < e.Half.Y + 0.35f
                    : Vector2.Distance(e.Pos, next) < e.Radius + Radius;
                if (!touching) continue;
                _touched.Add(e);
                switch (e)
                {
                    case EnemyShot shot:
                        shot.Dead = true;
                        W.Burst(new Vector3(shot.Pos.X, shot.Height, shot.Pos.Y), Color.White, 6, 2.5f, 0.08f, true);
                        continue;
                    case PushBlock pb:
                        pb.TryPush(Cardinal(_dir));
                        End(true);
                        return;
                    case Pinwheel pw:
                        pw.Spin();
                        continue;
                    case WindVane vane:
                        vane.Blow(_dir);
                        End(true);
                        return;
                    case LeafPile lp:
                        lp.Blow(_dir);
                        continue;
                    case Bomb b:
                        b.Blow(_dir);
                        continue;
                }
                if (e.Hittable)
                {
                    e.TakeHit(new Hit { Damage = 0, Kind = HitKind.Gust, From = e.Pos - _dir, Source = _owner });
                    if (e is not Enemy && e.Solid) { End(true); return; }
                    continue;
                }
                if (e.Solid)
                {
                    End(true);
                    return;
                }
            }
            if (W.BoxBlocked(next, 0.12f, this, ignoreEntities: true, forFlying: true) || (W.Map.IsDungeon && !W.InCurrentRoom(next)))
            {
                End(true);
                return;
            }
            Pos = next;
            _dist += s;
            if (_dist >= Range) { End(false); return; }
        }
        // streaks of wind
        for (int k = 0; k < 2; k++)
        {
            var side = new Vector2(-_dir.Y, _dir.X) * ((float)W.Rng.NextDouble() - 0.5f) * 0.9f;
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(Pos.X + side.X, 0.3f + (float)W.Rng.NextDouble() * 0.6f, Pos.Y + side.Y),
                Vel = new Vector3(_dir.X, 0, _dir.Y) * 7f,
                Color = new Color(240, 248, 255),
                Size = 0.07f,
                Life = 0.25f,
                MaxLife = 0.25f,
            });
        }
    }

    public override void Draw(Renderer3D r)
    {
        float fade = MathHelper.Clamp((Range - _dist) / 1.5f, 0.2f, 1f);
        r.Draw(Models.GustSwirl, Matrix.CreateRotationZ(W.Time * 18) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, 0.55f, Pos.Y), outline: false, alpha: 0.55f * fade);
    }
}

/// <summary>A pinwheel on a post. A gust sets it spinning, which works a mechanism (a bridge, a gate...).</summary>
public sealed class Pinwheel : Entity
{
    public readonly string Id;
    public bool Sticky = true;   // stays spinning once started
    public float RunFor = 6f;    // when not sticky: seconds it keeps going
    public Action<GameWorld> OnSpin;
    public Action<GameWorld> OnStop;
    public bool Spinning;
    /// <summary>Drawn as a farm windmill: a stone tower with great sails, standing on solid tiles a tile and a half out from its middle.</summary>
    public bool Mill;
    /// <summary>Frozen or jammed: it doesn't stir at all until a gust frees it (a windmill always is).</summary>
    public bool Stuck;
    private float _angle, _speed = 0.6f, _timer;

    public Pinwheel(string id, Vector2 pos, float facing = 0)
    {
        Id = id;
        Pos = pos;
        Facing = facing;
        Solid = true;
        Radius = 0.3f;
    }

    public override void Added()
    {
        if (Mill) Radius = 1.55f;
        if (Sticky && W.Save.Has("pinwheel:" + Id))
        {
            Spinning = true;
            _speed = 10f;
        }
    }

    public void Spin()
    {
        _speed = 16f;
        _timer = RunFor;
        if (Spinning) return;
        Spinning = true;
        PlaySound("switch");
        W.Burst(new Vector3(Pos.X, 1.1f, Pos.Y), new Color(255, 240, 160), 8, 2f, 0.08f, true);
        if (Sticky) W.Save.Set("pinwheel:" + Id);
        OnSpin?.Invoke(W);
    }

    public override void Update(float dt)
    {
        if (Spinning && !Sticky)
        {
            _timer -= dt;
            if (_timer <= 0)
            {
                Spinning = false;
                PlaySound("tick");
                OnStop?.Invoke(W);
            }
        }
        float target = Spinning ? 10f : Mill || Stuck ? 0f : 0.6f; // a stuck windmill (or frozen wheel) doesn't stir
        _speed += (target - _speed) * MathF.Min(1, dt * 1.5f);
        _angle += _speed * dt;
    }

    public override void Draw(Renderer3D r)
    {
        if (Mill)
        {
            r.Draw(Models.WindmillTower, Matrix.CreateScale(0.58f) * Root());
            r.Draw(Models.MillSails, Matrix.CreateRotationZ(_angle * 0.4f) * Matrix.CreateTranslation(0, 2.45f, 1.3f) * Root());
            return;
        }
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.3f, 0.7f);
        r.Draw(Models.PinwheelPost, Root());
        bool blink = Spinning && !Sticky && _timer < 1.5f && (int)(_timer * 8) % 2 == 0;
        r.Draw(Models.PinwheelSails, Matrix.CreateRotationZ(_angle) * Matrix.CreateTranslation(0, 1.05f, 0.14f) * Root(), flash: blink ? 0.5f : 0);
    }
}

/// <summary>A drift of fallen leaves. A gust (or a blast) scatters it, showing whatever was underneath.</summary>
public sealed class LeafPile : Entity
{
    public readonly string Id;          // optional: stays cleared once blown away
    private readonly ItemKind? _drop;
    public Action<GameWorld> OnBlown;
    public bool Snow;                   // a snowdrift instead of leaves
    public float Size = 1;              // drawn bigger (a cornice of snow choking a gully)
    public bool Ash;                    // a cloud of settled ash instead (Cinder Peak)
    public bool Cloud;                 // a bank of cloud instead (the cloud-whale)

    public LeafPile(Vector2 pos, ItemKind? drop = null, string id = null)
    {
        Pos = pos;
        _drop = drop;
        Id = id;
        Solid = true;
        Radius = 0.45f;
        Facing = (pos.X * 5.1f + pos.Y * 2.3f) % MathHelper.TwoPi;
    }

    public override void Added()
    {
        if (Id != null && W.Save.Has("leaves:" + Id)) Dead = true;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind == HitKind.Explosion)
        {
            Blow(Vector2.Normalize(Pos - hit.From + new Vector2(0.001f, 0)));
            return true;
        }
        if (hit.Kind == HitKind.Sword)
        {
            // the blade just stirs them about
            W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), Ash ? new Color(140, 130, 130) : Snow || Cloud ? Color.White : new Color(220, 130, 50), 4, 1.5f, 0.08f);
            PlaySound("cut");
        }
        return false;
    }

    public void Blow(Vector2 dir)
    {
        if (Dead) return;
        Dead = true;
        PlaySound(Snow || Ash || Cloud ? "roll" : "cut");
        var colours = Cloud ? new[] { Color.White, new Color(236, 242, 252), new Color(214, 224, 240), Color.White } : Ash ? new[] { new Color(140, 130, 130), new Color(110, 100, 104), new Color(170, 160, 160), new Color(90, 84, 88) } : Snow ? new[] { Color.White, new Color(230, 240, 252), new Color(210, 226, 246), Color.White } : new[] { new Color(230, 120, 40), new Color(210, 70, 40), new Color(240, 190, 70), new Color(170, 110, 50) };
        foreach (var c in colours)
            for (int i = 0; i < 5; i++)
                W.Particles.Add(new Particle
                {
                    Pos = new Vector3(Pos.X + ((float)W.Rng.NextDouble() - 0.5f) * 0.6f, 0.2f + (float)W.Rng.NextDouble() * 0.3f, Pos.Y + ((float)W.Rng.NextDouble() - 0.5f) * 0.6f),
                    Vel = new Vector3(dir.X * 4 + ((float)W.Rng.NextDouble() - 0.5f) * 2, 2f + (float)W.Rng.NextDouble() * 2, dir.Y * 4 + ((float)W.Rng.NextDouble() - 0.5f) * 2),
                    Color = c,
                    Size = 0.09f,
                    Life = 0.8f,
                    MaxLife = 0.8f,
                    Gravity = 4f,
                });
        if (Id != null) W.Save.Set("leaves:" + Id);
        if (_drop.HasValue) Pickup.DropRandom(W, Pos, _drop, 1f);
        OnBlown?.Invoke(W);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.5f * Size, 0.5f);
        r.Draw(Cloud ? Models.CloudBank : Ash ? Models.AshCloud : Snow ? Models.SnowDrift : Models.LeafPile, Root(Size));
    }
}

/// <summary>A spiralling column of wind that carries Pip up to the isles (or back down). Pure decoration: a map warp does the carrying.</summary>
public sealed class Updraught : Entity
{
    public Updraught(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.5f;
        Persistent = true;
    }

    public override void Update(float dt)
    {
        if (W.Rng.NextDouble() < 0.6)
        {
            float a = (float)W.Rng.NextDouble() * MathHelper.TwoPi;
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(Pos.X + MathF.Cos(a) * 0.5f, 0.05f, Pos.Y + MathF.Sin(a) * 0.5f),
                Vel = new Vector3(-MathF.Sin(a) * 1.5f, 3.5f, MathF.Cos(a) * 1.5f),
                Color = W.Rng.NextDouble() < 0.3 ? new Color(240, 170, 70) : new Color(245, 250, 255),
                Size = 0.07f,
                Life = 0.8f,
                MaxLife = 0.8f,
                Gravity = -1f,
            });
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.6f, 0.5f);
        for (int i = 0; i < 3; i++)
        {
            float h = 0.3f + i * 0.7f;
            r.Draw(Models.GustSwirl, Matrix.CreateScale(1.3f - i * 0.15f) * Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateRotationY(W.Time * (5 + i)) * Matrix.CreateTranslation(Pos.X, h, Pos.Y), outline: false, alpha: 0.4f);
        }
    }
}

/// <summary>A sky goblin's kite shield, tumbling away on the wind.</summary>
public sealed class LostShield : Entity
{
    private readonly Vector2 _dir;
    private float _t, _vy = 4f;

    public LostShield(Vector2 pos, Vector2 dir)
    {
        Pos = pos;
        _dir = dir;
        Y = 0.45f;
        Radius = 0.1f;
    }

    public override void Update(float dt)
    {
        _t += dt;
        Pos += _dir * 6f * dt;
        _vy -= 9f * dt;
        Y += _vy * dt;
        if (_t > 1.4f) Dead = true;
    }

    public override void Draw(Renderer3D r) =>
        r.Draw(Models.KiteShield, Matrix.CreateRotationX(_t * 9) * Matrix.CreateRotationY(Facing + _t * 4) * Matrix.CreateTranslation(Pos.X, Y, Pos.Y));
}

/// <summary>The sails of a windmill, turning slowly (faster when the wind is up).</summary>
public sealed class WindmillSails : Entity
{
    public float Height = 4.2f;
    public float Scale = 1.6f;
    public Func<GameWorld, bool> Fast;

    public WindmillSails(Vector2 pos, float facing = 0)
    {
        Pos = pos;
        Facing = facing;
        Radius = 0.01f;
        Persistent = true;
    }

    private float _angle;

    public override void Update(float dt) => _angle += dt * ((Fast?.Invoke(W) ?? false) ? 3.5f : 0.7f);

    public override void Draw(Renderer3D r) =>
        r.Draw(Models.PinwheelSails, Matrix.CreateScale(Scale) * Matrix.CreateRotationZ(_angle) * Matrix.CreateTranslation(0, Height, 0.9f) * Root());
}

/// <summary>
/// A stone bellows set in the floor or wall. On a cycle it blows hard down a lane in front of it,
/// pushing Pip (and light foes) along. Its sails spin up just before each blast. Holding up the
/// shield braces Pip against the wind.
/// </summary>
public sealed class WindVent : Entity
{
    public float Length = 6f;
    public float Strength = 4.2f;
    public float OnTime = 2.2f, OffTime = 1.6f;
    public bool Always;
    /// <summary>Swung round by the Windmill Spire's wind vanes: it faces <see cref="BaseFacing"/> while the loft's wind blows east, and the other way while it blows west.</summary>
    public bool Veers;
    public readonly float BaseFacing;
    private float _t, _angle, _spin;
    private const float Warn = 0.6f;

    public WindVent(Vector2 pos, float facing, float phase = 0)
    {
        Pos = pos;
        Facing = facing;
        Solid = true;
        Radius = 0.45f;
        Half = new Vector2(0.5f, 0.5f);
        BaseFacing = facing;
        _t = phase;
    }

    public bool Blowing => Always || _t % (OnTime + OffTime) < OnTime;
    private bool Warning => !Always && _t % (OnTime + OffTime) > OnTime + OffTime - Warn;

    private bool InLane(Vector2 p)
    {
        var d = FacingDir;
        var rel = p - Pos;
        float along = Vector2.Dot(rel, d);
        float side = MathF.Abs(rel.X * d.Y - rel.Y * d.X);
        return along > 0.3f && along < Length + 0.5f && side < 0.75f;
    }

    public override void Update(float dt)
    {
        _t += dt;
        float target = Blowing ? 22f : Warning ? 9f : 1.2f;
        _spin += (target - _spin) * MathF.Min(1, dt * 5);
        _angle += _spin * dt;
        if (!Blowing || !W.IsActive(this)) return;
        var dir = FacingDir;
        if (InLane(W.Player.Pos)) W.Player.Drift += dir * Strength;
        foreach (var e in W.All<Enemy>())
            if (InLane(e.Pos) && e.GustPushable) W.Move(e, dir * Strength * 0.8f * dt);
        if (W.Rng.NextDouble() < 0.7)
        {
            var side = new Vector2(-dir.Y, dir.X) * ((float)W.Rng.NextDouble() - 0.5f) * 1.2f;
            var start = Pos + dir * (0.6f + (float)W.Rng.NextDouble() * 1.5f) + side;
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(start.X, 0.2f + (float)W.Rng.NextDouble() * 0.8f, start.Y),
                Vel = new Vector3(dir.X, 0, dir.Y) * 9f,
                Color = new Color(240, 248, 255),
                Size = 0.07f,
                Life = Length / 9f,
                MaxLife = Length / 9f,
            });
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.Draw(Models.WindVent, Root());
        r.Draw(Models.PinwheelSails, Matrix.CreateScale(0.8f) * Matrix.CreateRotationZ(_angle) * Matrix.CreateTranslation(0, 0.55f, 0.54f) * Root(),
            flash: Warning ? 0.4f : 0);
    }
}
