using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A storm sprite of the Gale Isles: a cross little puff of storm cloud riding a whirl of wind. The whirl turns
/// the sword, arrows and the hookshot; a gust of the Gale Fan blows it away and leaves the sprite dizzy and open
/// for a few seconds, after which it whips up a new one. It swoops at Pip, and when Pip is near the edge of an
/// island it puffs out its cheeks and blows him towards the drop. It flies, so it never falls.
/// </summary>
public sealed class StormSprite : Enemy, IPosable
{
    public enum S { Drift, Swoop, Recover, Puff, Blow, Dizzy }
    public S State = S.Drift;
    public bool Shielded = true;
    /// <summary>Times its whirl was blown away, and times it blew Pip about (for the tests).</summary>
    public int Stripped, Blows;

    public const float SeeRange = 6.5f, DizzyTime = 3.2f, SwoopSpeed = 6.2f, BlowStrength = 3.6f;

    private Vector2 _wander, _dir;
    private float _bob, _spin;
    private readonly Rig _rig = new(Models.SpriteRig);
    private static readonly int Body = Models.SpriteRig["body"], ArmL = Models.SpriteRig["armL"], ArmR = Models.SpriteRig["armR"],
        Tail = Models.SpriteRig["tail"], Whirl = Models.SpriteRig["whirl"];

    public StormSprite(Vector2 pos)
    {
        Pos = pos;
        Hp = 2;
        Radius = 0.34f;
        ContactDamage = 1;
        DropChance = 0.5f;
    }

    public override bool Flies => true;
    protected override float GustPush => 4f;

    public override void Added()
    {
        base.Added();
        _wander = Pos;
        _bob = (Pos.X * 0.7f + Pos.Y * 0.3f) % 6;
        T = 1.0f + (Pos.X * 0.37f + Pos.Y * 0.23f) % 1.2f;
    }

    protected override bool Vulnerable(Hit hit) => !Shielded || hit.Kind == HitKind.Explosion;

    protected override bool OnHooked(Hit hit) => Shielded ? false : base.OnHooked(hit);

    protected override void OnDeflect(Hit hit) => W.Burst(new Vector3(Pos.X, Y, Pos.Y), new Color(210, 232, 252), 6, 2.4f, 0.06f, true);

    protected override bool OnGust(Hit hit)
    {
        if (!Shielded) return base.OnGust(hit);
        // the whirl is torn away: dizzy, open to the blade
        Shielded = false;
        Stripped++;
        State = S.Dizzy;
        T = DizzyTime;
        ContactDamage = 0;
        var away = Pos - hit.From;
        if (away.LengthSquared() > 0.0001f) Knock = Vector2.Normalize(away) * 3f;
        Flash = 0.5f;
        PlaySound("gust");
        W.Burst(new Vector3(Pos.X, Y, Pos.Y), Color.White, 12, 3f, 0.08f, true);
        return true;
    }

    /// <summary>Whether Pip stands within a couple of tiles of open sky.</summary>
    private bool PipNearEdge()
    {
        var p = P.Pos;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (W.Map[(int)MathF.Floor(p.X) + dx, (int)MathF.Floor(p.Y) + dy] == Tile.Sky) return true;
        return false;
    }

    public override void Update(float dt)
    {
        _bob += dt;
        _spin += dt * (Shielded ? 9 : 0);
        Y = 0.85f + MathF.Sin(_bob * 2.6f) * 0.1f;
        if (GalleryPose != null) { Animate(dt); return; }
        if (BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        bool sees = dist < SeeRange && P.State != Player.St.Dead && W.InCurrentRoom(Pos);
        switch (State)
        {
            case S.Drift:
                if (Vector2.Distance(Pos, _wander) < 0.3f || T < -3) _wander = Home + RandomDir() * 2.2f;
                W.Move(this, Vector2.Normalize(_wander - Pos + new Vector2(0.001f, 0)) * 1.4f * dt);
                TurnTowards(sees ? to : _wander - Pos, dt, 4);
                if (T <= 0 && sees)
                {
                    if (dist < 4.5f && PipNearEdge()) { State = S.Puff; T = 0.7f; PlaySound("charge"); }
                    else { State = S.Swoop; T = 0.7f; _dir = dist > 0.01f ? to / dist : FacingDir; Facing = AngleOf(_dir); PlaySound("gust"); }
                }
                break;
            case S.Swoop:
                W.Move(this, _dir * SwoopSpeed * dt);
                if (T <= 0) { State = S.Recover; T = 1.0f; }
                break;
            case S.Recover:
                W.Move(this, Vector2.Normalize(Home - Pos + new Vector2(0.001f, 0)) * 1.8f * dt);
                if (T <= 0) { State = S.Drift; T = 1.4f + (float)W.Rng.NextDouble(); }
                break;
            case S.Puff:
                TurnTowards(to, dt, 10);
                if (T <= 0) { State = S.Blow; T = 0.8f; Blows++; PlaySound("gust"); }
                break;
            case S.Blow:
            {
                // a stream of wind straight at Pip: it pushes him away (the shield holds him steadier)
                TurnTowards(to, dt, 4);
                var dir = FacingDir;
                if (dist < 6 && Vector2.Dot(to, dir) > 0) P.Drift += dir * BlowStrength;
                if (W.Rng.NextDouble() < 0.6)
                    W.Burst(new Vector3(Pos.X + dir.X * 0.4f, Y, Pos.Y + dir.Y * 0.4f), Color.White, 1, 3f, 0.06f, true);
                if (T <= 0) { State = S.Recover; T = 1.2f; }
                break;
            }
            case S.Dizzy:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, Y + 0.35f, Pos.Y), Pal.Gold, 1, 1, 0.05f, true);
                if (T <= 0)
                {
                    Shielded = true;
                    ContactDamage = 1;
                    State = S.Drift;
                    T = 1.2f;
                    W.Burst(new Vector3(Pos.X, Y, Pos.Y), new Color(210, 232, 252), 8, 2f, 0.06f, true);
                }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Drift, Swoop, Puff, Blow, Dizzy, Hurt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0) return Look.Hurt;
        return State switch
        {
            S.Swoop => Look.Swoop,
            S.Puff => Look.Puff,
            S.Blow => Look.Blow,
            S.Dizzy => Look.Dizzy,
            _ => Look.Drift,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.4f : _bob;
        var g = _rig.Target.Clear();
        float rate = 12;
        var look = Current();
        bool shield = still ? look is not (Look.Dizzy or Look.Hurt) : Shielded;
        if (shield) g.Set(Whirl, 0, still ? 0.5f : _spin);
        else g.Scale(Whirl, 0);
        switch (look)
        {
            case Look.Drift:
                g.Set(ArmL, 0, 0, 0.3f + MathF.Sin(t * 4) * 0.25f).Set(ArmR, 0, 0, -0.3f - MathF.Sin(t * 4) * 0.25f);
                g.Set(Tail, MathF.Sin(t * 3) * 0.2f, MathF.Sin(t * 2) * 0.4f);
                g.Scale(Body, 1 + MathF.Sin(t * 5) * 0.04f, 1 - MathF.Sin(t * 5) * 0.04f, 1);
                break;
            case Look.Swoop:
                // stretched long and leaning into the dive, arms swept back
                g.Set(Body, 0.5f).Scale(Body, 0.85f, 0.85f, 1.3f);
                g.Set(ArmL, 0, 0.9f, 0.2f).Set(ArmR, 0, -0.9f, -0.2f);
                g.Set(Tail, -0.4f);
                rate = 18;
                break;
            case Look.Puff:
                // cheeks puffed, swelling up, arms out
                g.Scale(Body, 1.25f, 1.2f, 1.15f);
                g.Set(ArmL, 0, 0, 1.1f).Set(ArmR, 0, 0, -1.1f);
                rate = 10;
                break;
            case Look.Blow:
                // squeezing the wind out: squashed back, arms forward
                g.Scale(Body, 0.9f, 0.88f, 1.15f);
                g.Set(ArmL, 0, -0.8f, 0.3f).Set(ArmR, 0, 0.8f, -0.3f);
                g.Set(Tail, 0, MathF.Sin(t * 20) * 0.5f);
                rate = 20;
                break;
            case Look.Dizzy:
                // spinning slowly, drooping, arms limp
                g.Set(Body, 0.25f, still ? 0.8f : _bob * 4, 0.3f);
                g.Set(ArmL, 0, 0, -0.5f).Set(ArmR, 0, 0, 0.5f);
                g.Scale(Body, 0.92f, 0.85f, 0.92f);
                rate = 30;
                break;
            case Look.Hurt:
                g.Scale(Body, 1.2f, 0.7f, 1.2f);
                g.Set(ArmL, 0, 0, 1.4f).Set(ArmR, 0, 0, -1.4f);
                rate = 30;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.32f, 0.5f);
        float flash = State == S.Puff ? MathF.Max(Flash, 0.1f + MathF.Sin(W.Time * 30) * 0.06f) : Flash;
        _rig.Draw(r, Root(), flash);
    }
}

/// <summary>
/// The lamp at the top of the lighthouse: dark, then a dim glow once two pieces of its lens are back (enough for
/// the cloud-whale to find Aerie in the haze), then lit, its beam sweeping round over the isles.
/// </summary>
public sealed class LighthouseLamp : Entity
{
    private readonly Vector3 _at;
    private float _turn;

    public LighthouseLamp(Vector2 pos, float height)
    {
        Pos = pos;
        _at = new Vector3(pos.X, height, pos.Y);
        Radius = 0.01f;
    }

    public override void Update(float dt) => _turn += dt * 0.9f;

    public override void Draw(Renderer3D r)
    {
        int n = Aerie.Fitted(W.Save);
        if (n == 0) return;
        bool lit = n >= 3;
        float pulse = lit ? 0.75f : 0.25f + MathF.Sin(W.Time * 2.2f) * 0.12f;
        var at = Matrix.CreateTranslation(_at);
        r.Draw(Models.LampGlass, at, flash: pulse, outline: false);
        if (!lit) return;
        foreach (float a in new[] { 0f, MathF.PI })
            r.Draw(Models.LampBeam, Matrix.CreateRotationY(_turn + a) * at, flash: 0.6f, outline: false, alpha: 0.35f);
    }
}

/// <summary>A little grey cloud that hangs over the lighthouse isle's lake and rains into it.</summary>
public sealed class RainCloud : Entity
{
    private readonly float _spread;
    private readonly Random _fx;

    public RainCloud(Vector2 pos, float spread)
    {
        Pos = pos;
        _spread = spread;
        Radius = 0.01f;
        _fx = new Random((int)(pos.X * 13 + pos.Y * 29)); // its own: it mustn't touch the map's random sequence
    }

    public override void Update(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            if (_fx.NextDouble() > 14 * dt) continue;
            W.Particles.Add(new Particle
            {
                Pos = new Vector3(Pos.X + ((float)_fx.NextDouble() - 0.5f) * _spread, 3.0f, Pos.Y + ((float)_fx.NextDouble() - 0.5f) * _spread * 0.7f),
                Vel = new Vector3(0, -5f, 0),
                Color = new Color(190, 210, 240),
                Size = 0.04f,
                Life = 0.55f,
                MaxLife = 0.55f,
                Gravity = 0,
            });
        }
    }

    public override void Draw(Renderer3D r)
    {
        float bob = MathF.Sin(W.Time * 0.8f + Pos.X) * 0.08f;
        r.Draw(Models.RainCloud, Matrix.CreateScale(1.3f) * Matrix.CreateTranslation(Pos.X, 3.4f + bob, Pos.Y));
    }
}

/// <summary>The cloud-whale, moored off Aerie's dock: it rises and falls slowly on the air, and its blowhole spouts now and then.</summary>
public sealed class DockedWhale : Entity
{
    private readonly Random _fx;

    public DockedWhale(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.01f;
        _fx = new Random(7);
    }

    private float Bob => MathF.Sin(W.Time * 0.6f) * 0.25f;

    public override void Update(float dt)
    {
        if ((W.Time % 7f) > 1.2f || _fx.NextDouble() > 30 * dt) return;
        W.Particles.Add(new Particle
        {
            Pos = new Vector3(Pos.X + 2.6f, 0.4f + Bob, Pos.Y),
            Vel = new Vector3(((float)_fx.NextDouble() - 0.5f) * 0.8f, 4f + (float)_fx.NextDouble() * 1.5f, ((float)_fx.NextDouble() - 0.5f) * 0.8f),
            Color = Color.White,
            Size = 0.1f,
            Life = 0.9f,
            MaxLife = 0.9f,
            Gravity = 5f,
        });
    }

    public override void Draw(Renderer3D r) =>
        r.Draw(Models.CloudWhale, Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(Pos.X, -1.2f + Bob, Pos.Y));
}
