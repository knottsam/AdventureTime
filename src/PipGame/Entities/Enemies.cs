using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

public abstract class Enemy : Entity
{
    public int Hp, MaxHp;
    public int ContactDamage = 1;
    public float ContactChill;    // frost foes: seconds of slow walking a touch inflicts
    public bool CountsForClear = true;
    protected Vector2 Knock;
    protected float HurtTime;
    protected float T; // general state timer
    protected Vector2 Home;
    public float DropChance = 0.45f;

    /// <summary>Flies over holes, water and the open sky (bats, hawks, storm sprites): never falls.</summary>
    public virtual bool Flies => false;
    /// <summary>Glides over deep water (the marsh lights), which stops every other foe, fliers too.</summary>
    public virtual bool SkimsWater => false;

    public override bool Hittable => true;
    public override bool BlocksArrows => false;

    public override void Added()
    {
        Home = Pos;
        MaxHp = Hp;
    }

    protected Player P => W.Player;
    protected Vector2 ToPlayer => P.Pos - Pos;
    protected float DistToPlayer => ToPlayer.Length();

    /// <summary>Return false to make the hit bounce off (armour, closed eyes, etc.).</summary>
    protected virtual bool Vulnerable(Hit hit) => true;

    public float Stun;
    public Color Tint = Color.White;

    /// <summary>Hookshot: light foes are dazed and dragged in; override for special reactions.</summary>
    protected virtual bool OnHooked(Hit hit)
    {
        if (MaxHp <= 1) return false; // fall through to normal damage
        Stun = 1.8f;
        Flash = 0.6f;
        var toward = hit.From - Pos;
        if (toward.LengthSquared() > 0.001f) Knock = Vector2.Normalize(toward) * 7f;
        PlaySound("bonk");
        return true;
    }

    /// <summary>While above zero, a gust is carrying this foe: it can be blown over a ledge.</summary>
    public float Blown;

    /// <summary>How hard a gust from the Gale Fan shoves this foe (0 = not at all).</summary>
    protected virtual float GustPush => MaxHp >= 8 ? 0f : 12f; // guardians are too big to budge
    public bool GustPushable => GustPush > 0;

    /// <summary>The Gale Fan's gust: shoves and dazes light foes. Override for special reactions.</summary>
    protected virtual bool OnGust(Hit hit)
    {
        float push = GustPush;
        if (push <= 0)
        {
            W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), Color.White, 4, 2, 0.06f, true);
            return false;
        }
        var away = Pos - hit.From;
        if (away.LengthSquared() < 0.0001f) away = Vector2.UnitY;
        Knock = Vector2.Normalize(away) * push;
        Blown = 0.7f;
        Stun = MathF.Max(Stun, 1.0f);
        Flash = 0.4f;
        return true;
    }

    /// <summary>Blown off a ledge (or into lava): gone, with no drop.</summary>
    protected virtual void FallOff()
    {
        Dead = true;
        var at = new Vector3(Pos.X, 0.2f, Pos.Y);
        if (W.TileAt(Pos) == Tile.Lava)
        {
            W.Burst(at, Pal.Flame, 14, 3f, 0.12f, true);
            PlaySound("burn");
        }
        else
        {
            W.Burst(at, new Color(240, 246, 255), 12, 2.5f, 0.16f);
            PlaySound("fall");
        }
    }

    public override bool TakeHit(Hit hit)
    {
        if (Dead) return false;
        if (hit.Kind == HitKind.Gust) return OnGust(hit);
        if (Invuln > 0) return false;
        if (hit.Kind == HitKind.Hook && OnHooked(hit)) return true;
        if (!Vulnerable(hit))
        {
            PlaySound("clink");
            W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Color.White, 4, 2, 0.06f, true);
            OnDeflect(hit);
            return false;
        }
        // the Ember Blade bites harder, but the guardians keep their tuned number of hits
        Hp -= hit.Damage + (hit.Blade && this is not IBoss ? 1 : 0);
        Flash = 1;
        Invuln = 0.3f;
        HurtTime = 0.22f;
        var away = Pos - hit.From;
        if (away.LengthSquared() > 0.0001f) Knock = Vector2.Normalize(away) * 8f;
        PlaySound("hit");
        OnHurt(hit);
        if (Hp <= 0) Die();
        return true;
    }

    protected virtual void OnDeflect(Hit hit) { }
    protected virtual void OnHurt(Hit hit) { }

    protected virtual void Die()
    {
        Dead = true;
        W.Poof(new Vector3(Pos.X, 0.4f, Pos.Y));
        PlaySound("enemydie");
        Pickup.DropRandom(W, Pos, null, DropChance);
    }

    /// <summary>Applies knockback and contact damage. Returns true while the enemy is reeling.</summary>
    protected bool BaseUpdate(float dt)
    {
        if (Knock.LengthSquared() > 0.01f)
        {
            W.Move(this, Knock * dt);
            Knock *= MathF.Pow(0.004f, dt);
        }
        if (Blown > 0)
        {
            Blown -= dt;
            if (!Flies && Map.IsHole(W.TileAt(Pos)))
            {
                FallOff();
                return true;
            }
            // left teetering half over the edge when the gust dies down: over it goes
            if (Blown <= 0 && !Flies && W.BoxBlocked(Pos, Radius, this, ignoreEntities: true))
            {
                FallOff();
                return true;
            }
        }
        if (ContactDamage > 0 && P.State != Player.St.Dead && P.Y < 0.35f && Vector2.Distance(P.Pos, Pos) < Radius + P.Radius - 0.05f && HurtTime <= 0)
            P.TakeHit(new Hit { Damage = ContactDamage, Kind = HitKind.Contact, From = Pos, Source = this, Chill = ContactChill });
        if (HurtTime > 0)
        {
            HurtTime -= dt;
            return true;
        }
        if (Stun > 0)
        {
            Stun -= dt;
            if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 1f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
            return true;
        }
        return false;
    }

    protected void TurnTowards(Vector2 dir, float dt, float rate = 8f)
    {
        if (dir.LengthSquared() < 0.0001f) return;
        float target = AngleOf(dir);
        Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(target - Facing) * MathF.Min(1, dt * rate));
    }

    private Vector2 _detour;
    private float _detourTime;
    private bool _detourLeft;

    /// <summary>
    /// Moves towards a direction, but walks around whatever blocks the way: when the straight
    /// line makes almost no progress (a tree, a rock, a wall corner) the enemy sidesteps
    /// for a moment instead of pushing into the obstacle for ever.
    /// </summary>
    protected void SteerMove(Vector2 dir, float speed, float dt)
    {
        if (dir.LengthSquared() < 0.0001f || speed <= 0) return;
        dir.Normalize();
        float want = speed * dt;
        if (_detourTime > 0)
        {
            _detourTime -= dt;
            var from = Pos;
            W.Move(this, _detour * want, true);
            if (Vector2.Distance(from, Pos) < want * 0.3f) _detourTime = 0; // the detour is blocked too
            return;
        }
        var start = Pos;
        W.Move(this, dir * want, true);
        if (Vector2.Distance(start, Pos) >= want * 0.3f) return;
        // blocked: step sideways, alternating which side is tried first (no shared random rolls,
        // so a detour never shifts the rest of the game's random sequence)
        var side = new Vector2(-dir.Y, dir.X);
        _detourLeft = !_detourLeft;
        if (_detourLeft) side = -side;
        foreach (var s in new[] { side, -side })
        {
            if (W.BoxBlocked(Pos + s * 0.3f, Radius, this)) continue;
            _detour = s;
            _detourTime = 0.6f;
            return;
        }
    }

    protected Vector2 RandomDir() => Vector2.Normalize(new Vector2((float)W.Rng.NextDouble() * 2 - 1, (float)W.Rng.NextDouble() * 2 - 1) + new Vector2(0.001f, 0));

    protected void Shadow(Renderer3D r, float size) => r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), size);
}

// ---------------------------------------------------------------- slime
public sealed class Slime : Enemy
{
    private bool _hopping;
    private Vector2 _hopDir;
    private float _vy;

    public bool Frost;
    public bool Fire;
    public bool Sky;   // cloud puffs on the Gale Isles: light, bouncy, easily blown away
    protected override float GustPush => Sky ? 18f : 12f;
    protected override bool OnHooked(Hit hit) => false;

    public Slime(Vector2 pos, bool frost = false)
    {
        Pos = pos;
        Frost = frost;
        Hp = 2;
        Radius = 0.36f;
        ContactDamage = 1;
        DropChance = 0.4f;
    }

    public override void Added()
    {
        // Frostpeak and Cinder Peak slimes are tougher, and each kind has its own trick:
        // frost slimes chill Pip on contact, fire slimes leave embers where they land.
        if (Frost || Fire || Sky) Hp = 3;
        if (Frost) ContactChill = 2.5f;
        base.Added();
        T = (float)W.Rng.NextDouble();
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        T -= dt;
        if (_hopping)
        {
            _vy -= 22 * dt;
            Y = MathF.Max(0, Y + _vy * dt);
            W.Move(this, _hopDir * (Sky ? 4.4f : 3.4f) * dt);
            if (Y <= 0 && _vy < 0)
            {
                _hopping = false;
                Y = 0;
                T = 0.5f + (float)W.Rng.NextDouble() * 0.6f;
                if (Fire && DistToPlayer < 9) W.Add(new EmberPatch(Pos));
            }
        }
        else if (T <= 0)
        {
            _hopping = true;
            _vy = 5.5f;
            _hopDir = DistToPlayer < 7 ? Vector2.Normalize(ToPlayer + RandomDir() * 0.4f) : RandomDir();
            Facing = AngleOf(_hopDir);
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.4f * (1 - Y * 0.3f));
        float squash = _hopping ? 1 + MathF.Min(0.25f, MathF.Abs(_vy) * 0.04f) : 1 - MathF.Max(0, 0.15f - T * 0.3f) + MathF.Sin(W.Time * 6 + Home.X) * 0.04f;
        var m = Matrix.CreateScale(1 / MathF.Sqrt(squash), squash, 1 / MathF.Sqrt(squash)) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Y, Pos.Y);
        r.Draw(Sky ? Models.SkySlime : Fire ? Models.FireSlime : Frost ? Models.FrostSlime : Models.Slime, m, flash: Flash);
        if (Fire && W.Rng.NextDouble() < 0.08) W.Burst(new Vector3(Pos.X, 0.6f + Y, Pos.Y), Pal.Flame, 1, 0.6f, 0.06f, true);
    }
}

// ---------------------------------------------------------------- spear goblin
public sealed class Goblin : Enemy
{
    private enum S { Wander, Chase, Windup, Lunge, Recover }
    private S _s = S.Wander;
    private Vector2 _wander;
    private float _walk;
    private bool _jabbed;

    public bool Frost;
    public bool Fire;
    public bool Sky;        // Gale Isles goblins carry a kite shield
    public bool Shielded;   // the kite shield turns blows from the front until a gust tears it away

    public Goblin(Vector2 pos, bool frost = false)
    {
        Pos = pos;
        Frost = frost;
        Hp = 3;
        Radius = 0.34f;
        ContactDamage = 1;
    }

    // Frost goblins take more hits and their spear chills; imps are quick, with a short tell and a harder jab.
    private float ChaseSpeed => Fire ? 3.3f : 2.4f;
    private float WindupTime => Fire ? 0.3f : 0.45f;
    private int JabDamage => Fire ? 3 : 2;
    private float JabChill => Frost ? 2.5f : 0f;

    public override void Added()
    {
        if (Frost || Fire || Sky) Hp = 4;
        if (Sky) Shielded = true;
        base.Added();
    }

    protected override bool Vulnerable(Hit hit)
    {
        if (!Shielded || hit.Kind is not (HitKind.Sword or HitKind.Arrow)) return true;
        var toSrc = hit.From - Pos;
        if (toSrc.LengthSquared() < 0.0001f) return true;
        return Vector2.Dot(Vector2.Normalize(toSrc), FacingDir) < 0.3f; // only blows from behind or the side get through
    }

    protected override bool OnGust(Hit hit)
    {
        if (Shielded)
        {
            // the kite catches the wind and is torn away over the edge of the world
            Shielded = false;
            var away = Pos - hit.From;
            if (away.LengthSquared() < 0.0001f) away = Vector2.UnitY;
            W.Add(new LostShield(Pos, Vector2.Normalize(away)));
            PlaySound("clink");
        }
        return base.OnGust(hit);
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt))
        {
            _s = S.Recover;
            T = 0.3f;
            return;
        }
        T -= dt;
        float d = DistToPlayer;
        switch (_s)
        {
            case S.Wander:
                if (T <= 0)
                {
                    _wander = W.Rng.NextDouble() < 0.3 ? Vector2.Zero : RandomDir();
                    T = 1 + (float)W.Rng.NextDouble();
                }
                if (_wander != Vector2.Zero)
                {
                    W.Move(this, _wander * 1.4f * dt);
                    TurnTowards(_wander, dt);
                    _walk += dt * 9;
                }
                if (d < 6f && P.State != Player.St.Dead) _s = S.Chase;
                break;
            case S.Chase:
                TurnTowards(ToPlayer, dt);
                SteerMove(ToPlayer, ChaseSpeed, dt);
                _walk += dt * 12;
                if (d < 1.9f)
                {
                    _s = S.Windup;
                    T = WindupTime;
                    PlaySound("growl");
                }
                if (d > 9f) _s = S.Wander;
                break;
            case S.Windup:
                TurnTowards(ToPlayer, dt, 4);
                if (T <= 0)
                {
                    _s = S.Lunge;
                    T = 0.25f;
                    _jabbed = false;
                }
                break;
            case S.Lunge:
                W.Move(this, FacingDir * 7f * dt);
                var tip = Pos + FacingDir * 1.05f;
                if (!_jabbed && (Vector2.Distance(tip, P.Pos) < 0.55f || Vector2.Distance(Pos + FacingDir * 0.6f, P.Pos) < 0.5f))
                {
                    _jabbed = true;
                    if (P.TakeHit(new Hit { Damage = JabDamage, Kind = HitKind.Contact, From = Pos, Source = this, Chill = JabChill }) && P.Blocking)
                    {
                        Knock = -FacingDir * 6;
                        _s = S.Recover;
                        T = 0.8f;
                    }
                }
                if (T <= 0)
                {
                    _s = S.Recover;
                    T = 0.6f;
                }
                break;
            case S.Recover:
                if (T <= 0) _s = S.Chase;
                break;
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.38f);
        float bob = MathF.Abs(MathF.Sin(_walk)) * 0.06f;
        float lean = _s == S.Windup ? -0.25f : _s == S.Lunge ? 0.3f : 0;
        var root = Matrix.CreateRotationX(lean) * Matrix.CreateTranslation(0, bob, 0) * Root();
        r.Draw(Sky ? Models.SkyGoblin : Fire ? Models.Imp : Frost ? Models.FrostGoblin : Models.Goblin, root, flash: Flash);
        if (Shielded) r.Draw(Models.KiteShield, Matrix.CreateTranslation(0.26f, 0.42f, 0.34f) * root, flash: Flash);
        float spearZ = _s == S.Windup ? -0.3f : _s == S.Lunge ? 0.35f : 0;
        float spearY = _s == S.Wander ? 0.55f : 0.42f;
        var spear = (_s == S.Wander ? Matrix.CreateRotationX(-1.1f) : Matrix.Identity) * Matrix.CreateTranslation(-0.28f, spearY, spearZ) * root;
        r.Draw(Models.GoblinSpear, spear, flash: Flash);
    }
}

// ---------------------------------------------------------------- archer
public sealed class Archer : Enemy
{
    private float _shootTimer = 1.5f;
    private float _windup;
    private float _walk;

    public bool Frost;
    public bool Sky;
    public bool Fire;

    public Archer(Vector2 pos, bool frost = false)
    {
        Pos = pos;
        Frost = frost;
        Hp = 2;
        Radius = 0.34f;
        ContactDamage = 1;
    }

    public override void Added()
    {
        if (Sky) Hp = 3;
        base.Added();
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        float d = DistToPlayer;
        bool aware = d < 9f && P.State != Player.St.Dead;
        if (!aware)
        {
            _windup = 0;
            return;
        }
        TurnTowards(ToPlayer, dt, 6);
        if (_windup > 0)
        {
            _windup -= dt;
            if (_windup <= 0)
            {
                var dir = Vector2.Normalize(ToPlayer);
                var shot = new EnemyShot(this, dir, 8f, Fire ? EnemyShot.Kind.Fireball : Frost ? EnemyShot.Kind.IceShard : EnemyShot.Kind.Arrow, 1) { Pos = Pos + dir * 0.5f };
                W.Add(shot);
                PlaySound("arrow");
                _shootTimer = 2.0f + (float)W.Rng.NextDouble() * 0.8f;
            }
            return;
        }
        // keep a comfortable distance
        Vector2 move = Vector2.Zero;
        if (d < 3.5f) move = -Vector2.Normalize(ToPlayer);
        else if (d > 6.5f) move = Vector2.Normalize(ToPlayer);
        else move = new Vector2(-ToPlayer.Y, ToPlayer.X) / d * MathF.Sin(W.Time * 0.7f + Home.X) * 0.6f;
        if (move != Vector2.Zero)
        {
            SteerMove(move, move.Length() * 1.8f, dt);
            _walk += dt * 10;
        }
        _shootTimer -= dt;
        if (_shootTimer <= 0)
        {
            _windup = 0.55f;
            PlaySound("draw");
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.38f);
        float bob = MathF.Abs(MathF.Sin(_walk)) * 0.05f;
        var root = Matrix.CreateTranslation(0, bob, 0) * Root();
        float shake = _windup > 0 ? MathF.Sin(W.Time * 60) * 0.02f : 0;
        r.Draw(Sky ? Models.SkyArcher : Fire ? Models.ImpArcher : Frost ? Models.FrostArcher : Models.Archer, Matrix.CreateTranslation(shake, 0, 0) * root, flash: _windup > 0 && _windup < 0.25f ? 0.5f : Flash);
        r.Draw(Models.Bow, Matrix.CreateScale(0.8f) * Matrix.CreateTranslation(0.05f, 0.5f, 0.32f) * root, flash: Flash);
    }
}

// ---------------------------------------------------------------- armoured beetle
public sealed class Beetle : Enemy
{
    private enum S { Idle, Aim, Charge, Dizzy }
    private S _s = S.Idle;
    private Vector2 _chargeDir;
    private Vector2 _wander;
    private float _walk;

    public bool IsDizzy => _s == S.Dizzy;
    protected override float GustPush => 6f; // heavy shell: slides, but only a little
    public bool Magma;

    public Beetle(Vector2 pos)
    {
        Pos = pos;
        Hp = 3;
        Radius = 0.42f;
        ContactDamage = 2;
        DropChance = 0.6f;
    }

    protected override bool OnHooked(Hit hit)
    {
        if (_s != S.Dizzy) Dizzy(2.6f);
        return true;
    }

    protected override bool Vulnerable(Hit hit)
    {
        if (_s == S.Dizzy || hit.Kind == HitKind.Explosion) return true;
        if (hit.Kind == HitKind.Arrow)
        {
            // an arrow flips it onto its back
            Dizzy(2.6f);
            return false;
        }
        // the shell protects its front and top; strike from behind or the side
        var from = hit.From - Pos;
        if (from.LengthSquared() < 0.0001f) return false;
        return Vector2.Dot(Vector2.Normalize(from), FacingDir) < -0.1f;
    }

    protected override void OnDeflect(Hit hit)
    {
        if (hit.Source is Player p && hit.Kind == HitKind.Sword)
        {
            var away = p.Pos - Pos;
            if (away.LengthSquared() > 0.001f) W.Move(p, Vector2.Normalize(away) * 0.4f);
        }
    }

    private void Dizzy(float time)
    {
        _s = S.Dizzy;
        T = time;
        PlaySound("bonk");
        W.Shake(0.15f);
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        T -= dt;
        var to = ToPlayer;
        switch (_s)
        {
            case S.Idle:
                if (T <= 0)
                {
                    _wander = W.Rng.NextDouble() < 0.4 ? Vector2.Zero : RandomDir();
                    T = 1.2f;
                }
                if (_wander != Vector2.Zero)
                {
                    W.Move(this, _wander * 1.1f * dt);
                    TurnTowards(_wander, dt, 4);
                    _walk += dt * 10;
                }
                // line up with the hero, then charge
                if (DistToPlayer < 8 && (MathF.Abs(to.X) < 0.7f || MathF.Abs(to.Y) < 0.7f) && P.State != Player.St.Dead)
                {
                    _s = S.Aim;
                    T = 0.5f;
                    _chargeDir = MathF.Abs(to.X) < 0.7f ? new Vector2(0, MathF.Sign(to.Y)) : new Vector2(MathF.Sign(to.X), 0);
                    PlaySound("growl");
                }
                break;
            case S.Aim:
                TurnTowards(_chargeDir, dt, 14);
                _walk += dt * 30;
                if (T <= 0)
                {
                    _s = S.Charge;
                    Facing = AngleOf(_chargeDir);
                    T = 2.5f;
                }
                break;
            case S.Charge:
                var (bx, by) = W.Move(this, _chargeDir * 8.5f * dt);
                _walk += dt * 24;
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(220, 210, 180), 1, 1, 0.1f);
                if (bx || by)
                {
                    Dizzy(2.2f);
                    W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y) + new Vector3(_chargeDir.X, 0, _chargeDir.Y) * 0.5f, Color.White, 8, 3, 0.1f, true);
                }
                else if (T <= 0) _s = S.Idle;
                break;
            case S.Dizzy:
                if (T <= 0)
                {
                    _s = S.Idle;
                    T = 0.8f;
                }
                break;
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.5f);
        if (_s == S.Dizzy)
        {
            float wob = MathF.Sin(W.Time * 14) * 0.1f;
            r.Draw(Magma ? Models.MagmaBeetleFlipped : Models.BeetleFlipped, Matrix.CreateRotationZ(wob) * Root(), flash: Flash);
            // dizzy stars
            for (int i = 0; i < 3; i++)
            {
                float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
                r.Draw(Models.Cube, Matrix.CreateScale(0.1f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.35f, 0.8f, Pos.Y + MathF.Sin(a) * 0.35f), Pal.Gold, 0.4f, false);
            }
            return;
        }
        float bob = MathF.Abs(MathF.Sin(_walk)) * 0.04f;
        r.Draw(Magma ? Models.MagmaBeetle : Models.BeetleBody, Matrix.CreateTranslation(0, bob, 0) * Root(), flash: _s == S.Aim ? 0.35f : Flash);
    }
}
