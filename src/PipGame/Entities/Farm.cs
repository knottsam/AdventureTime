using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A field mole on Bramble Farm. It tunnels unseen under its field (only a ridge of earth moving
/// shows where), comes up a little way from Pip, winds up and throws a clod of dirt, then ducks back
/// down. The sword (or an arrow, or the hookshot) only reaches it while it's up. A bomb on its tunnel
/// blasts it out of the ground, dazed and open to a blow. It never leaves its field.
/// </summary>
public sealed class FieldMole : Enemy, IPosable
{
    public enum S { Under, Rise, Windup, Throw, Duck, Dazed }
    public S State = S.Under;

    /// <summary>The tiles of the field it tunnels in.</summary>
    public readonly Rectangle Field;
    private Vector2 _target;
    private float _depth = 1;      // 0 = standing up out of the hole, 1 = all the way down
    private float _wobble;
    private float _repick;

    public const float RiseTime = 0.35f, WindupTime = 0.6f, ThrowTime = 0.4f, DuckTime = 0.3f, DazedTime = 2.6f;

    public FieldMole(Vector2 pos, Rectangle field)
    {
        Pos = pos;
        Field = field;
        Hp = 2;
        Radius = 0.38f;
        ContactDamage = 0;
        DropChance = 0.5f;
    }

    public override void Added()
    {
        base.Added();
        _target = Pos;
        T = 0.8f + (Pos.X * 0.37f + Pos.Y * 0.61f) % 1.2f; // so a field of moles doesn't come up all at once
    }

    /// <summary>Down in its tunnel: nothing but a bomb can touch it.</summary>
    public bool Underground => State == S.Under || (State is S.Rise or S.Duck && _depth > 0.55f);

    /// <summary>Up and out of the ground: the sword can reach it.</summary>
    public bool Surfaced => !Underground;

    protected override float GustPush => 6f;

    public override bool TakeHit(Hit hit)
    {
        if (Dead) return false;
        if (Underground)
        {
            if (hit.Kind != HitKind.Explosion) return false; // the blade just scuffs the earth
            Flush();
            return true;
        }
        return base.TakeHit(hit);
    }

    /// <summary>A bomb on its tunnel: up it comes, dazed.</summary>
    private void Flush()
    {
        State = S.Dazed;
        T = DazedTime;
        _depth = 0;
        ContactDamage = 0;
        Flash = 0.6f;
        Y = 0;
        PlaySound("bonk");
        W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), Models.Soil, 14, 3.5f, 0.12f);
    }

    protected override void OnHurt(Hit hit)
    {
        // a blow sends it straight back down (unless it's dazed and can't)
        if (State != S.Dazed && Hp > 0) { State = S.Duck; T = DuckTime + 0.2f; }
    }

    private static bool Diggable(Tile t) => t is Tile.Grass or Tile.Flowers or Tile.Path;

    /// <summary>A point inside the field, a tile in from its edge.</summary>
    private Vector2 InField(Vector2 p) => new(MathHelper.Clamp(p.X, Field.Left + 0.6f, Field.Right - 0.6f), MathHelper.Clamp(p.Y, Field.Top + 0.6f, Field.Bottom - 0.6f));

    /// <summary>Pip is in the field (or at its gate). Moles leave passers-by on the track outside alone.</summary>
    private bool PlayerInField => P.State != Player.St.Dead && P.Pos.X > Field.Left - 0.6f && P.Pos.X < Field.Right + 0.6f && P.Pos.Y > Field.Top - 0.6f && P.Pos.Y < Field.Bottom + 0.6f;

    /// <summary>Where to come up next: a couple of tiles from Pip, on this side of him, inside the field.</summary>
    private Vector2 PickSpot()
    {
        var away = Pos - P.Pos;
        if (away.LengthSquared() < 0.01f) away = new Vector2(1, 0);
        away.Normalize();
        float swing = ((float)W.Rng.NextDouble() - 0.5f) * 1.6f;
        var dir = Vector2.Transform(away, Matrix.CreateRotationZ(swing));
        return InField(P.Pos + dir * (2.2f + (float)W.Rng.NextDouble() * 1.2f));
    }

    private void Tunnel(float dt)
    {
        var to = _target - Pos;
        float d = to.Length();
        if (d < 0.05f) return;
        var step = to / d * MathF.Min(d, 2.8f * dt);
        var from = Pos;
        foreach (var axis in new[] { new Vector2(step.X, 0), new Vector2(0, step.Y) })
        {
            var next = Pos + axis;
            if (Field.Contains((int)MathF.Floor(next.X), (int)MathF.Floor(next.Y)) && Diggable(W.TileAt(next))) Pos = next;
        }
        if (Pos == from) return;
        Facing = AngleOf(Pos - from);
        _wobble += dt * 14;
        if (W.Rng.NextDouble() < 0.12) W.Burst(new Vector3(Pos.X, 0.12f, Pos.Y), Models.Soil, 1, 1.2f, 0.07f);
    }

    public override void Update(float dt)
    {
        _depth = MathHelper.Lerp(_depth, State is S.Under or S.Duck ? 1 : 0, MathF.Min(1, dt * (State == S.Rise ? 9 : 12)));
        if (Surfaced) { if (BaseUpdate(dt)) { Animate(dt); return; } }
        else
        {
            Knock = Vector2.Zero;
            Stun = 0;
        }
        T -= dt;
        switch (State)
        {
            case S.Under:
                ContactDamage = 0;
                _repick -= dt;
                if (!PlayerInField)
                {
                    // wander about the field, waiting
                    if (_repick <= 0 || Vector2.Distance(Pos, _target) < 0.2f) { _target = InField(Pos + RandomDir() * 2.5f); _repick = 2.5f; }
                    Tunnel(dt * 0.5f);
                    T = MathF.Max(T, 0.6f);
                    break;
                }
                if (_repick <= 0 || Vector2.Distance(_target, P.Pos) < 1.4f) { _target = PickSpot(); _repick = 0.7f; }
                Tunnel(dt);
                if (T <= 0 && (Vector2.Distance(Pos, _target) < 0.3f || T < -1.5f) && Vector2.Distance(Pos, P.Pos) > 1.3f)
                {
                    State = S.Rise;
                    T = RiseTime;
                    Facing = AngleOf(ToPlayer);
                    PlaySound("land");
                    W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), Models.Soil, 10, 2.6f, 0.1f);
                }
                break;
            case S.Rise:
                TurnTowards(ToPlayer, dt, 10);
                if (T <= 0) { State = S.Windup; T = WindupTime; ContactDamage = 1; PlaySound("draw"); }
                break;
            case S.Windup:
                TurnTowards(ToPlayer, dt, 8);
                if (T <= 0)
                {
                    var dir = ToPlayer.LengthSquared() > 0.01f ? Vector2.Normalize(ToPlayer) : FacingDir;
                    W.Add(new EnemyShot(this, dir, 7f, EnemyShot.Kind.Clod, 1) { Pos = Pos + dir * 0.55f });
                    PlaySound("throw");
                    State = S.Throw;
                    T = ThrowTime;
                }
                break;
            case S.Throw:
                if (T <= 0) { State = S.Duck; T = DuckTime; }
                break;
            case S.Duck:
                if (T <= 0)
                {
                    State = S.Under;
                    ContactDamage = 0;
                    T = 1.3f + (float)W.Rng.NextDouble() * 0.8f;
                    _target = Pos;
                    PlaySound("roll", 0.6f);
                }
                break;
            case S.Dazed:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 0.9f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0) { State = S.Duck; T = DuckTime; }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Under, Rise, Idle, Windup, Throw, Duck, Dazed, Hurt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private readonly Rig _rig = new(Models.MoleRig);
    private static readonly int Body = Models.MoleRig["body"], Head = Models.MoleRig["head"], ClawL = Models.MoleRig["clawL"], ClawR = Models.MoleRig["clawR"], Clod = Models.MoleRig["clod"];

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0) return Look.Hurt;
        return State switch
        {
            S.Under => Look.Under,
            S.Rise => Look.Rise,
            S.Windup => Look.Windup,
            S.Throw => Look.Throw,
            S.Duck => Look.Duck,
            S.Dazed => Look.Dazed,
            _ => Look.Idle,
        };
    }

    private float ShownDepth(Look look) => GalleryPose == null ? _depth : look switch { Look.Under => 1, Look.Rise => 0.45f, Look.Duck => 0.6f, _ => 0 };

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time + Pos.X;
        var look = Current();
        var g = _rig.Target.Clear();
        float rate = 14;
        g.Scale(Clod, 0);
        switch (look)
        {
            case Look.Under:
                g.Scale(Body, 0.6f);
                break;
            case Look.Rise:
                // bursting up: both hands thrown up through the soil
                g.Set(ClawL, -1.5f, 0, -0.4f).Set(ClawR, -1.5f, 0, 0.4f).Set(Head, -0.2f);
                g.Scale(Body, 0.92f, 1.1f, 0.92f);
                rate = 22;
                break;
            case Look.Idle:
                g.Set(Head, MathF.Sin(t * 9) * 0.08f, MathF.Sin(t * 2.3f) * 0.25f);
                break;
            case Look.Windup:
                // the wind-up: leaning back, a clod held high over the shoulder in the right hand
                g.Set(Body, -0.22f).Set(Head, 0.1f);
                g.Set(ClawR, -2.5f, 0, 0.3f).Set(ClawL, 0.3f, 0, -0.2f);
                g.Scale(Clod, 1);
                rate = 18;
                break;
            case Look.Throw:
                g.Set(Body, 0.25f).Set(Head, -0.1f);
                g.Set(ClawR, 0.5f, -0.3f).Set(ClawL, -0.3f);
                rate = 28;
                break;
            case Look.Duck:
                // hands over its head, going back down
                g.Set(ClawL, -2.0f, 0, -0.6f).Set(ClawR, -2.0f, 0, 0.6f).Set(Head, 0.4f);
                g.Scale(Body, 1.05f, 0.9f, 1.05f);
                rate = 20;
                break;
            case Look.Dazed:
            {
                float sway = MathF.Sin(t * 3.2f);
                g.Set(Body, 0.1f, 0, sway * 0.18f).Set(Head, 0.3f, sway * 0.3f, -sway * 0.2f);
                g.Set(ClawL, 0.5f, 0, -0.5f).Set(ClawR, 0.5f, 0, 0.5f);
                break;
            }
            case Look.Hurt:
                g.Set(Body, -0.3f).Set(Head, -0.3f).Set(ClawL, -1.0f, 0, -0.5f).Set(ClawR, -1.0f, 0, 0.5f);
                g.Scale(Body, 1.1f, 0.88f, 1.1f);
                rate = 30;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        var look = Current();
        float depth = ShownDepth(look);
        var at = new Vector3(Pos.X, 0, Pos.Y);
        if (look == Look.Under)
        {
            // a ridge of earth heaving along over it
            float heave = 1 + MathF.Sin(_wobble) * 0.08f;
            r.Draw(Models.MoleMound, Matrix.CreateScale(heave, 1 / heave, heave) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(at));
            return;
        }
        r.Draw(Models.MoleHole, Matrix.CreateTranslation(at + new Vector3(0, 0.01f, 0)), outline: false);
        if (depth < 0.4f) Shadow(r, 0.42f);
        _rig.Draw(r, Matrix.CreateTranslation(0, -0.9f * depth, 0) * Root(), Flash);
    }
}
