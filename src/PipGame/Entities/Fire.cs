using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>A lit bomb. After its fuse burns down it blasts everything nearby, Pip included.</summary>
public sealed class Bomb : Entity
{
    private float _fuse = 1.8f;
    public const float BlastRadius = 1.8f;

    public Bomb(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.25f;
    }

    private Vector2 _roll;

    /// <summary>A gust sends the bomb rolling. Off a ledge, it's gone with a distant pop.</summary>
    public void Blow(Vector2 dir) => _roll = dir * 7f;

    public override void Update(float dt)
    {
        if (_roll.LengthSquared() > 0.04f)
        {
            var (bx, by) = W.Move(this, _roll * dt);
            if (bx) _roll.X = 0;
            if (by) _roll.Y = 0;
            _roll *= MathF.Pow(0.05f, dt);
            if (Map.IsDrop(W.TileAt(Pos)))
            {
                Dead = true;
                W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(240, 246, 255), 8, 2f, 0.12f);
                PlaySound("fall");
                return;
            }
        }
        _fuse -= dt;
        if (W.Rng.NextDouble() < 0.5)
            W.Particles.Add(new Particle { Pos = new Vector3(Pos.X + 0.08f, 0.62f, Pos.Y - 0.05f), Vel = new Vector3(0, 1.2f, 0), Color = Pal.Flame, Size = 0.06f, Life = 0.3f, MaxLife = 0.3f, Gravity = -1, Glow = true });
        if (_fuse <= 0) Explode();
    }

    private void Explode()
    {
        Dead = true;
        Blast(W, Pos, this);
    }

    /// <summary>An explosion: hurts and breaks everything within reach.</summary>
    public static void Blast(GameWorld w, Vector2 at, Entity source)
    {
        w.App.Audio.Play("boom", at: at);
        w.Shake(0.45f);
        w.App.Rumble(0.5f, 0.25f);
        var p3 = new Vector3(at.X, 0.4f, at.Y);
        w.Burst(p3, Pal.Flame, 22, 5f, 0.18f, true);
        w.Burst(p3, new Color(255, 240, 180), 10, 3.5f, 0.14f, true);
        w.Burst(p3, new Color(80, 70, 70), 14, 3f, 0.2f);
        foreach (var e in w.Entities.ToArray())
        {
            if (e.Dead || e == source || e is Projectile) continue;
            float reach = BlastRadius + e.Radius * 0.5f;
            if (e.Half != Vector2.Zero)
            {
                float dx = MathF.Max(0, MathF.Abs(e.Pos.X - at.X) - e.Half.X), dy = MathF.Max(0, MathF.Abs(e.Pos.Y - at.Y) - e.Half.Y);
                if (MathF.Sqrt(dx * dx + dy * dy) > BlastRadius * 0.7f) continue;
            }
            else if (Vector2.Distance(e.Pos, at) > reach) continue;
            if (e is Player pl)
            {
                if (Vector2.Distance(pl.Pos, at) < BlastRadius * 0.85f)
                    pl.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = at, Source = source });
                continue;
            }
            if (e is Bomb b && !b.Dead)
            {
                b._fuse = MathF.Min(b._fuse, 0.15f); // chain reaction
                continue;
            }
            if (e is IBlastable bl)
            {
                bl.OnBlast(w);
                continue;
            }
            if (e.Hittable) e.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = at, Source = source });
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.3f, 0.7f);
        float pulse = _fuse < 0.6f ? ((int)(_fuse * 20) % 2 == 0 ? 0.7f : 0) : ((int)(_fuse * 6) % 2 == 0 ? 0.25f : 0);
        float squash = 1 + MathF.Sin(W.Time * 18) * 0.04f;
        r.Draw(Models.Bomb, Matrix.CreateScale(1 / squash, squash, 1 / squash) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), flash: pulse);
    }
}

/// <summary>Things that react to a bomb blast rather than taking damage.</summary>
public interface IBlastable
{
    void OnBlast(GameWorld w);
}

/// <summary>A cracked stone wall across a doorway (or a cracked boulder outdoors). Bombs break it.</summary>
public sealed class CrackedWall : Entity, IBlastable
{
    private readonly string _id;
    private readonly bool _vertical;
    private readonly bool _boulder;

    public CrackedWall(string id, Vector2 pos, bool vertical, bool boulder = false)
    {
        _id = id;
        Pos = pos;
        _vertical = vertical;
        _boulder = boulder;
        Solid = true;
        Radius = 0.5f;
        Half = boulder ? new Vector2(0.5f, 0.5f) : vertical ? new Vector2(0.5f, 1f) : new Vector2(1f, 0.5f);
        Persistent = true;
    }

    public override void Added()
    {
        if (W.Save.Has("crack:" + _id)) Dead = true;
    }

    public override bool CanInteract => true;
    public override string InteractLabel => "Look";

    public override void Interact()
    {
        W.App.Play.Say("", new[] { _boulder ? "A big boulder, split with cracks. Something explosive might break it." : "The wall here is cracked and crumbling. A bomb could blow it open." });
    }

    public void OnBlast(GameWorld w)
    {
        Dead = true;
        w.Save.Set("crack:" + _id);
        w.App.Audio.Play("secret");
        var p3 = new Vector3(Pos.X, 0.6f, Pos.Y);
        w.Burst(p3, _boulder ? new Color(70, 60, 70) : new Color(110, 70, 70), 26, 4.5f, 0.2f);
    }

    public override void Draw(Renderer3D r)
    {
        if (_boulder)
        {
            DrawCracked(r, W.Map.Volcanic ? Models.CrackedBoulderObsidian : Models.CrackedBoulder, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
            return;
        }
        var wall = W.Map.FireTheme ? Models.CrackedWallFire : W.Map.IceTheme ? Models.CrackedWallIce : W.Map.WindTheme ? Models.CrackedWallWind : Models.CrackedWall;
        DrawCracked(r, wall, Matrix.CreateRotationY(_vertical ? MathHelper.PiOver2 : 0) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
    }

    private static void DrawCracked(Renderer3D r, Models.Cracked m, Matrix world)
    {
        r.Draw(m.Body, world);
        r.Draw(m.Cracks, world, outline: false);
    }
}

/// <summary>A stone hub with a chain of fireballs sweeping around it.</summary>
public sealed class FireBar : Entity
{
    private readonly int _length;
    private readonly float _speed;
    private float _angle;

    public FireBar(Vector2 pos, int length, float speed, float startAngle = 0)
    {
        Pos = pos;
        _length = length;
        _speed = speed;
        _angle = startAngle;
        Solid = true;
        Radius = 0.4f;
    }

    private Vector2 Ball(int i) => Pos + new Vector2(MathF.Cos(_angle), MathF.Sin(_angle)) * (0.55f + i * 0.5f);

    public override void Update(float dt)
    {
        _angle += _speed * dt;
        var p = W.Player;
        for (int i = 0; i < _length; i++)
            if (Vector2.Distance(Ball(i), p.Pos) < 0.42f)
            {
                p.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = Ball(i), Source = this });
                break;
            }
    }

    public override void Draw(Renderer3D r)
    {
        r.Draw(Models.FireBarHub, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
        for (int i = 0; i < _length; i++)
        {
            var b = Ball(i);
            float s = 0.9f + MathF.Sin(W.Time * 20 + i) * 0.12f;
            r.Draw(Models.Fireball, Matrix.CreateScale(s) * Matrix.CreateRotationY(W.Time * 6 + i) * Matrix.CreateTranslation(b.X, 0.55f, b.Y), flash: 0.15f, outline: true);
        }
    }
}

/// <summary>A vent in the floor that puffs smoke, then roars with flame.</summary>
public sealed class FireVent : Entity
{
    private float _t;
    private readonly float _offset;

    public FireVent(Vector2 pos, float offset = 0)
    {
        Pos = pos;
        _offset = offset;
        Radius = 0.45f;
    }

    private float Phase => (_t + _offset) % 4.0f;
    private bool Erupting => Phase > 3.0f;
    private bool Warning => Phase > 2.2f && Phase <= 3.0f;

    public override void Update(float dt)
    {
        bool was = Erupting;
        _t += dt;
        if (Erupting && !was) PlaySound("flame", 0.6f);
        if (Warning && W.Rng.NextDouble() < 0.4)
            W.Particles.Add(new Particle { Pos = new Vector3(Pos.X, 0.1f, Pos.Y), Vel = new Vector3(0, 1.5f, 0), Color = new Color(90, 80, 80), Size = 0.14f, Life = 0.6f, MaxLife = 0.6f, Gravity = -0.5f });
        if (Erupting)
        {
            if (W.Rng.NextDouble() < 0.6)
                W.Particles.Add(new Particle { Pos = new Vector3(Pos.X, 0.2f, Pos.Y), Vel = new Vector3((float)W.Rng.NextDouble() - 0.5f, 4f, (float)W.Rng.NextDouble() - 0.5f), Color = Pal.Flame, Size = 0.12f, Life = 0.4f, MaxLife = 0.4f, Gravity = -1, Glow = true });
            if (Vector2.Distance(W.Player.Pos, Pos) < 0.7f)
                W.Player.TakeHit(new Hit { Damage = 2, Kind = HitKind.Explosion, From = Pos, Source = this });
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.Draw(Models.Vent, Matrix.CreateTranslation(Pos.X, 0, Pos.Y), outline: false);
        if (Erupting)
        {
            float f = 1 + MathF.Sin(W.Time * 30) * 0.1f;
            r.Draw(Models.Flame, Matrix.CreateScale(2.2f, 4.5f * f, 2.2f) * Matrix.CreateRotationY(W.Time * 4) * Matrix.CreateTranslation(Pos.X, 0.05f, Pos.Y), flash: 0.4f, outline: false);
        }
    }
}

/// <summary>A small patch of embers a fire slime leaves where it lands. It burns briefly, then dies out.</summary>
public sealed class EmberPatch : Entity
{
    private const float Life = 2.4f;
    private const float Kindle = 0.25f; // harmless for a moment so a slime landing on Pip doesn't hit twice
    private float _t;

    public EmberPatch(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.4f;
    }

    private float Strength => _t < Kindle ? _t / Kindle : MathHelper.Clamp((Life - _t) / 0.6f, 0, 1);

    public override void Update(float dt)
    {
        _t += dt;
        if (_t >= Life) { Dead = true; return; }
        if (W.Rng.NextDouble() < 0.3 * Strength)
            W.Particles.Add(new Particle { Pos = new Vector3(Pos.X + ((float)W.Rng.NextDouble() - 0.5f) * 0.6f, 0.05f, Pos.Y + ((float)W.Rng.NextDouble() - 0.5f) * 0.6f), Vel = new Vector3(0, 1.6f, 0), Color = Pal.Flame, Size = 0.08f, Life = 0.4f, MaxLife = 0.4f, Gravity = -0.5f, Glow = true });
        if (_t >= Kindle && Strength > 0.3f && W.Player.Y < 0.2f && Vector2.Distance(W.Player.Pos, Pos) < Radius + W.Player.Radius - 0.1f)
            W.Player.TakeHit(new Hit { Damage = 1, Kind = HitKind.Explosion, From = Pos, Source = this });
    }

    public override void Draw(Renderer3D r)
    {
        float s = Strength;
        if (s <= 0.02f) return;
        float f = 1 + MathF.Sin(W.Time * 25 + Pos.X * 5) * 0.15f;
        r.Draw(Models.Flame, Matrix.CreateScale(1.4f * s, 0.7f * s * f, 1.4f * s) * Matrix.CreateRotationY(W.Time * 3 + Pos.Y) * Matrix.CreateTranslation(Pos.X, 0.02f, Pos.Y), flash: 0.4f, outline: false);
    }
}

/// <summary>Bubbles and sparks rising from lava near the camera.</summary>
public sealed class LavaGlow : Entity
{
    public LavaGlow()
    {
        Persistent = true;
        Radius = 0.01f;
    }

    public override void Update(float dt)
    {
        var c = W.Camera.Target;
        Pos = new Vector2(c.X, c.Z);
        for (int i = 0; i < 3; i++)
        {
            int x = (int)(c.X + W.Rng.Next(-11, 12)), y = (int)(c.Z + W.Rng.Next(-8, 9));
            if (W.Map[x, y] != Tile.Lava || W.Rng.NextDouble() > 0.35) continue;
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(x + (float)W.Rng.NextDouble(), 0.05f, y + (float)W.Rng.NextDouble()),
                Vel = new Vector3(0, 1.4f + (float)W.Rng.NextDouble(), 0),
                Color = W.Rng.NextDouble() < 0.5 ? Pal.Flame : new Color(255, 120, 40),
                Size = 0.08f,
                Life = 0.7f,
                MaxLife = 0.7f,
                Gravity = 1.5f,
                Glow = true,
            });
        }
    }

    public override void Draw(Renderer3D r) { }
}
