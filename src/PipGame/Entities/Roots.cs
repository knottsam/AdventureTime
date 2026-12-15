using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A burrowers' sluice in the Rootwood Burrow's lower floor: a water wheel by a spout from the wall. A blow of the sword
/// turns it, opening or shutting the spring that waters the whole floor's roots (see <see cref="BurrowDeep"/>).
/// </summary>
public sealed class SluiceWheel : Entity
{
    public readonly string Id;
    /// <summary>Times it has been turned (for the tests).</summary>
    public int Turns;
    private float _spin, _spinSpeed, _flow;

    public SluiceWheel(string id, Vector2 pos, float facing)
    {
        Id = id;
        Pos = pos;
        Facing = facing;
        Solid = true;
        Radius = 0.5f;
    }

    public override void Added() => _flow = BurrowDeep.Watered(W.Save) ? 1 : 0;

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword) return false;
        Turns++;
        _spinSpeed = 14;
        PlaySound("switch");
        BurrowDeep.SetWatered(W, !BurrowDeep.Watered(W.Save));
        return true;
    }

    public override void Update(float dt)
    {
        bool on = BurrowDeep.Watered(W.Save);
        _flow = MathHelper.Clamp(_flow + (on ? dt * 2 : -dt * 2), 0, 1);
        // the water keeps it turning gently; a blow spins it hard for a moment
        _spinSpeed = MathHelper.Lerp(_spinSpeed, on ? 2.2f : 0, MathF.Min(1, dt * 1.5f));
        _spin += _spinSpeed * dt;
        if (on && W.Rng.NextDouble() < 0.15)
        {
            var at = Pos + FacingDir * 0.1f;
            W.Burst(new Vector3(at.X, 0.35f, at.Y), new Color(170, 210, 240), 1, 1.2f, 0.06f);
        }
    }

    public override void Draw(Renderer3D r)
    {
        var at = Root();
        r.Draw(Models.SluiceFrame, at);
        r.Draw(Models.SluiceWheel, Matrix.CreateRotationX(_spin) * Matrix.CreateTranslation(0, 0.8f, -0.05f) * at);
        if (_flow > 0.05f) r.Draw(Models.WaterSpout, Matrix.CreateScale(1, _flow, 1) * at, null, 0.25f, false, 0.65f * _flow);
    }
}

/// <summary>A root heart: a great bulb of root the spring feeds. It glows and swells while the floor is watered, and dulls when dry.</summary>
public sealed class RootHeart : Entity
{
    private float _life;

    public RootHeart(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.45f;
        Facing = (pos.X * 1.7f + pos.Y) % MathHelper.TwoPi;
    }

    public override void Added() => _life = BurrowDeep.Watered(W.Save) ? 1 : 0;

    public override void Update(float dt) => _life = MathHelper.Clamp(_life + (BurrowDeep.Watered(W.Save) ? dt : -dt), 0, 1);

    public override void Draw(Renderer3D r)
    {
        float pulse = 1 + _life * MathF.Sin(W.Time * 2.4f + Pos.X) * 0.04f;
        r.Draw(Models.RootHeart, Matrix.CreateScale(pulse * (0.9f + _life * 0.15f)) * Root(), _life > 0.5f ? null : new Color(190, 176, 160), _life * 0.15f);
    }
}

/// <summary>
/// A snare of root in the great mole's lair: a ring of roots that grows up out of the floor while it's watered, and
/// withers when dry. The mole bursting up through a grown one is caught fast for a while.
/// </summary>
public sealed class RootSnare : Entity
{
    public const float Reach = 0.95f;
    private float _grow, _clutch;

    public RootSnare(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.01f;
    }

    public bool Grown => _grow > 0.7f;
    public bool Holds(Vector2 p) => Grown && Vector2.Distance(p, Pos) < Reach;

    public override void Added() => _grow = BurrowDeep.Watered(W.Save) ? 1 : 0;

    public override void Update(float dt)
    {
        _grow = MathHelper.Clamp(_grow + (BurrowDeep.Watered(W.Save) ? dt * 1.5f : -dt * 1.5f), 0, 1);
        // a mole caught in it: the roots close up round its body
        bool holding = W.All<GreatMole>().Any(m => m.IsSnagged && Vector2.Distance(m.Pos, Pos) < Reach);
        _clutch = MathHelper.Clamp(_clutch + (holding ? dt * 6 : -dt * 3), 0, 1);
    }

    public override void Draw(Renderer3D r)
    {
        // a withered snare is a few dry stubs; a grown one, a ring of arching roots
        float g = (0.25f + _grow * 0.75f) * (1 + _clutch * 2.2f), wide = 1.1f + _clutch * 1.5f;
        r.Draw(Models.RootSnare, Matrix.CreateScale(wide, g, wide) * Matrix.CreateRotationY(Pos.X) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), _grow > 0.5f ? null : new Color(170, 150, 130));
    }
}

/// <summary>
/// Grubbletooth, the burrow's great mole and the lower floor's mini-boss: a field mole grown huge and old. It tunnels
/// under the floor of its lair (a ridge of earth heaves along over it), stops under where Pip stood, the ground shakes,
/// and it bursts up there. Out in the open it swipes, flings a clod and dives again, and no blade can touch it in
/// the earth. But if it bursts up through a snare of grown root it's caught fast, open to the sword, till it tears free.
/// The snares only grow while the floor is watered. It shares the field mole's rig, drawn much bigger.
/// </summary>
public sealed class GreatMole : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Under, Tremble, Burst, Swipe, Dive, Snagged, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>Times a snare has caught it, and times it burst up anywhere (for the tests).</summary>
    public int Snags, Bursts;

    public const float Size = 2.2f, TrembleTime = 0.8f, SnagTime = 3.2f;
    public Vector2 Target { get; private set; }

    private float _depth = 1, _wobble, _lockOn;
    private readonly Rig _rig = new(Models.MoleRig);
    private static readonly int Body = Models.MoleRig["body"], Head = Models.MoleRig["head"], ClawL = Models.MoleRig["clawL"], ClawR = Models.MoleRig["clawR"], Clod = Models.MoleRig["clod"];

    public GreatMole(Vector2 pos)
    {
        Pos = pos;
        Target = pos;
        Hp = 6;
        Radius = 0.8f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "GRUBBLETOOTH";
    public Color BarColour => new(170, 130, 160);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Underground => State is S.Dormant or S.Under or S.Tremble || (State == S.Dive && _depth > 0.5f);
    public bool IsSnagged => State == S.Snagged;
    protected override float GustPush => 0;
    public override bool Hittable => State is not (S.Dormant or S.Dying);

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Under;
        T = 1.2f;
        Target = P.Pos;
        PlaySound("rumble");
        W.Shake(0.3f);
        OnAwake?.Invoke(W);
    }

    public override bool TakeHit(Hit hit)
    {
        if (Dead || !Hittable) return false;
        if (Underground) return false; // the blade just scuffs the earth over it
        return base.TakeHit(hit);
    }

    /// <summary>Caught fast, and not yet tearing itself loose.</summary>
    protected override bool Vulnerable(Hit hit) => State == S.Snagged && _blows < BlowsPerSnag;

    /// <summary>Blows taken in this snag: two, and it tears itself free.</summary>
    private int _blows;
    public const int BlowsPerSnag = 2;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero; // held fast by the roots
        if (++_blows >= BlowsPerSnag && State == S.Snagged) T = MathF.Min(T, 0.5f);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 1.6f;
        Hp = 0;
        ContactDamage = 0;
        PlaySound("roar");
    }

    private RootSnare SnareAt(Vector2 p) => W.All<RootSnare>().FirstOrDefault(s => s.Holds(p));

    /// <summary>Somewhere on the floor of its room, clear of the walls.</summary>
    private Vector2 InRoom(Vector2 p)
    {
        var r = W.Map.RoomOf(Home);
        float x0 = r.X * Map.RoomW + 1.8f, y0 = r.Y * Map.RoomH + 1.8f;
        return new Vector2(MathHelper.Clamp(p.X, x0, x0 + Map.RoomW - 3.6f), MathHelper.Clamp(p.Y, y0, y0 + Map.RoomH - 3.8f));
    }

    public override void Update(float dt)
    {
        _depth = MathHelper.Lerp(_depth, State is S.Dormant or S.Under or S.Tremble or S.Dive ? 1 : 0, MathF.Min(1, dt * (State == S.Burst ? 14 : 8)));
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Models.Soil, 2, 2, 0.12f);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        if (State == S.Dormant) { Animate(dt); return; }
        if (!Underground) { if (BaseUpdate(dt)) { Animate(dt); return; } }
        else { Knock = Vector2.Zero; Stun = 0; if (HurtTime > 0) HurtTime -= dt; }
        T -= dt;
        switch (State)
        {
            case S.Under:
            {
                // follow where Pip was, a beat behind, then stop under him
                ContactDamage = 0;
                _lockOn -= dt;
                if (_lockOn <= 0) { Target = InRoom(P.Pos); _lockOn = Phase2 ? 0.35f : 0.5f; }
                var to = Target - Pos;
                float d = to.Length();
                if (d > 0.05f)
                {
                    Pos += to / d * MathF.Min(d, (Phase2 ? 4.4f : 3.6f) * dt);
                    Facing = AngleOf(to);
                    _wobble += dt * 14;
                    if (W.Rng.NextDouble() < 0.25) W.Burst(new Vector3(Pos.X, 0.12f, Pos.Y), Models.Soil, 1, 1.4f, 0.08f);
                }
                if (T <= 0 && d < 0.3f)
                {
                    State = S.Tremble;
                    T = TrembleTime;
                    PlaySound("rumble", 0.6f);
                }
                break;
            }
            case S.Tremble:
                // the ground shakes where it'll come up: time to step away (or onto a snare's far side)
                if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X + ((float)W.Rng.NextDouble() - 0.5f) * 1.4f, 0.1f, Pos.Y + ((float)W.Rng.NextDouble() - 0.5f) * 1.4f), Models.Soil, 1, 2.4f, 0.09f);
                if (T <= 0) BurstUp();
                break;
            case S.Burst:
                if (T <= 0) { State = S.Swipe; T = Phase2 ? 0.7f : 0.9f; ContactDamage = 1; PlaySound("draw"); }
                break;
            case S.Swipe:
                TurnTowards(ToPlayer, dt, 6);
                if (T <= 0)
                {
                    // a great clod flung at Pip, then back down
                    var dir = ToPlayer.LengthSquared() > 0.01f ? Vector2.Normalize(ToPlayer) : FacingDir;
                    W.Add(new EnemyShot(this, dir, 7f, EnemyShot.Kind.Clod, 1) { Pos = Pos + dir * 1.0f });
                    PlaySound("throw");
                    State = S.Dive;
                    T = 0.45f;
                }
                break;
            case S.Dive:
                if (T <= 0) { State = S.Under; T = Phase2 ? 0.9f : 1.3f; ContactDamage = 0; _lockOn = 0; PlaySound("roll", 0.6f); }
                break;
            case S.Snagged:
                if (W.Rng.NextDouble() < 0.08) W.Burst(new Vector3(Pos.X, 1.6f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0)
                {
                    // it tears free, scattering root and soil, and goes straight back down
                    W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), Models.Soil, 14, 3f, 0.12f);
                    PlaySound("smash");
                    State = S.Dive;
                    T = 0.45f;
                }
                break;
        }
        Animate(dt);
    }

    private void BurstUp()
    {
        Bursts++;
        PlaySound("smash");
        W.Shake(0.35f);
        W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), Models.Soil, 22, 4.5f, 0.14f);
        Facing = AngleOf(ToPlayer);
        // anything right on top of it is thrown off
        var p = P;
        if (p.State != Player.St.Dead && p.Y < 0.35f && Vector2.Distance(p.Pos, Pos) < Radius + p.Radius)
            p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
        var snare = SnareAt(Pos);
        if (snare != null)
        {
            State = S.Snagged;
            _blows = 0;
            T = Phase2 ? SnagTime * 0.8f : SnagTime;
            Snags++;
            ContactDamage = 0;
            PlaySound("bonk");
            W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), new Color(150, 220, 120), 10, 2.5f, 0.08f, true);
            return;
        }
        State = S.Burst;
        T = 0.3f;
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Under, Tremble, Burst, Swipe, Dive, Snagged, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Snagged) return Look.Hurt;
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Under => Look.Under,
            S.Tremble => Look.Tremble,
            S.Burst => Look.Burst,
            S.Swipe => Look.Swipe,
            S.Dive => Look.Dive,
            S.Snagged => Look.Snagged,
            _ => Look.Dying,
        };
    }

    private float ShownDepth(Look look) => GalleryPose == null ? _depth : look switch { Look.Asleep or Look.Under or Look.Tremble => 1, Look.Dive => 0.5f, _ => 0 };

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time + Pos.X;
        var g = _rig.Target.Clear();
        float rate = 14;
        g.Scale(Clod, 0);
        switch (Current())
        {
            case Look.Asleep:
            case Look.Under:
            case Look.Tremble:
                g.Scale(Body, 0.6f);
                break;
            case Look.Burst:
                // bursting up: both great hands flung up through the earth
                g.Set(ClawL, -1.6f, 0, -0.5f).Set(ClawR, -1.6f, 0, 0.5f).Set(Head, -0.3f);
                g.Scale(Body, 0.9f, 1.15f, 0.9f);
                rate = 24;
                break;
            case Look.Swipe:
                // reared back, a clod in its right hand, the left swiping
                g.Set(Body, -0.2f).Set(Head, 0.1f + MathF.Sin(t * 8) * 0.05f);
                g.Set(ClawR, -2.4f, 0, 0.3f).Set(ClawL, -0.4f + MathF.Sin(t * 10) * 0.6f, 0, -0.3f);
                g.Scale(Clod, 1.4f);
                rate = 16;
                break;
            case Look.Dive:
                g.Set(ClawL, -2.0f, 0, -0.6f).Set(ClawR, -2.0f, 0, 0.6f).Set(Head, 0.5f);
                g.Scale(Body, 1.05f, 0.9f, 1.05f);
                rate = 20;
                break;
            case Look.Snagged:
            {
                // caught fast: hands pinned out to the sides, struggling, head thrashing
                float s = MathF.Sin(t * 11);
                g.Set(Body, 0.15f, 0, s * 0.08f).Set(Head, 0.2f + s * 0.1f, s * 0.4f);
                g.Set(ClawL, 0.3f + s * 0.2f, 0, -1.1f).Set(ClawR, 0.3f - s * 0.2f, 0, 1.1f);
                rate = 18;
                break;
            }
            case Look.Hurt:
                g.Set(Body, -0.3f).Set(Head, -0.4f).Set(ClawL, 0.2f, 0, -1.1f).Set(ClawR, 0.2f, 0, 1.1f);
                g.Scale(Body, 1.1f, 0.88f, 1.1f);
                rate = 30;
                break;
            case Look.Dying:
                g.Set(Body, 0.3f).Set(Head, 0.7f).Set(ClawL, 0.6f, 0, -0.7f).Set(ClawR, 0.6f, 0, 0.7f);
                g.Scale(Body, 1.1f, 0.85f, 1.1f);
                rate = 6;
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
        if (look is Look.Asleep or Look.Under or Look.Tremble)
        {
            // a great ridge of earth heaving along over it; trembling, it shakes in place
            float heave = look == Look.Tremble ? 1 + MathF.Sin(W.Time * 50) * 0.1f : 1 + MathF.Sin(_wobble) * 0.08f;
            float big = look == Look.Asleep ? 1.6f : 2.0f;
            r.Draw(Models.MoleMound, Matrix.CreateScale(big * heave, big / heave, big * heave) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(at));
            return;
        }
        r.Draw(Models.MoleHole, Matrix.CreateScale(2.2f, 1, 2.2f) * Matrix.CreateTranslation(at + new Vector3(0, 0.01f, 0)), outline: false);
        if (depth < 0.4f) Shadow(r, 0.9f);
        // old and grey about the muzzle: drawn a little paler than its smaller kin
        _rig.Draw(r, Matrix.CreateTranslation(0, -0.9f * depth, 0) * Root(Size), Flash, look == Look.Dying ? new Color(210, 200, 210) : new Color(236, 228, 236));
    }
}
