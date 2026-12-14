using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A tide crystal in the Mirewood Sanctum. Strike it (sword, arrow, hookshot or bomb) and the water
/// all through the sanctum falls, or rises again. Blue while the water is high, amber while it's low.
/// </summary>
public sealed class TideCrystal : Entity
{
    private float _cool;
    /// <summary>While set, the crystal won't answer (Dredgemaw holds the water while it's stranded, and a crystal that has just drained his pool waits for the other).</summary>
    public Func<GameWorld, bool> Locked;
    /// <summary>Called when a strike drains the water; and how many times it has.</summary>
    public Action<GameWorld> OnDrain;
    public int Drains;

    public TideCrystal(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.36f;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind is not (HitKind.Sword or HitKind.Arrow or HitKind.Hook or HitKind.Explosion)) return false;
        if (_cool > 0) return true;
        _cool = 1.0f;
        if (Locked?.Invoke(W) == true)
        {
            PlaySound("clink");
            return true;
        }
        Flash = 1;
        bool drain = !Sanctum.TideLow(W);
        Sanctum.SetTide(W, drain);
        if (drain) { Drains++; OnDrain?.Invoke(W); }
        return true;
    }

    public override void Update(float dt)
    {
        if (_cool > 0) _cool -= dt;
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.4f);
        r.Draw(Models.TideBase, Root());
        bool low = Sanctum.TideLow(W);
        bool locked = Locked?.Invoke(W) == true;
        var col = locked ? new Color(120, 130, 140) : low ? new Color(250, 180, 70) : new Color(110, 210, 240);
        float glow = locked ? 0 : 0.25f + MathF.Sin(W.Time * 2.5f) * 0.1f + Flash * 0.5f;
        r.Draw(Models.TideGem, Matrix.CreateRotationY(W.Time * 0.8f) * Matrix.CreateTranslation(Pos.X, MathF.Sin(W.Time * 2f) * 0.04f, Pos.Y), col, glow);
    }
}

/// <summary>A mud crab: scuttles sideways at Pip and pinches. Swept away if the water rises over it.</summary>
public sealed class MudCrab : Enemy
{
    private float _walk;
    private float _side = 1;

    public MudCrab(Vector2 pos)
    {
        Pos = pos;
        Hp = 2;
        Radius = 0.38f;
        DropChance = 0.45f;
    }

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        T -= dt;
        if (T <= 0)
        {
            T = 1.1f + (float)W.Rng.NextDouble() * 0.8f;
            _side = -_side;
        }
        var to = ToPlayer;
        if (to.LengthSquared() < 0.01f) return;
        var dir = Vector2.Normalize(to);
        // a crab faces Pip but walks crabwise: mostly sideways, edging closer
        TurnTowards(dir, dt, 6);
        var crab = new Vector2(-dir.Y, dir.X) * _side * 0.8f + dir * 0.6f;
        if (DistToPlayer < 9 && P.State != Player.St.Dead)
        {
            SteerMove(crab, 1.7f, dt);
            _walk += dt * 18;
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.45f);
        float bob = MathF.Abs(MathF.Sin(_walk)) * 0.04f;
        r.Draw(Models.MudCrab, Matrix.CreateTranslation(0, bob, 0) * Root(), flash: Flash);
    }
}

/// <summary>
/// A pike: lurks in deep water with only its fin showing, then leaps at Pip when he swims (or stands)
/// close. It can only be struck while it's in the air, or stranded when the water drains away.
/// </summary>
public sealed class Pike : Enemy
{
    private enum S { Lurk, Leap, Stranded }
    private S _s = S.Lurk;
    private Vector2 _from, _to;
    private float _y;
    private Vector2 _wander;

    public Pike(Vector2 pos)
    {
        Pos = pos;
        Hp = 1;
        Radius = 0.3f;
        ContactDamage = 0;
        CountsForClear = false;
        DropChance = 0.35f;
    }

    protected override float GustPush => 0;
    public override bool Hittable => _s != S.Lurk;
    private bool Wet(Vector2 p) => W.TileAt(p) == Tile.Water;

    public override void Update(float dt)
    {
        if (BaseUpdate(dt)) return;
        T -= dt;
        switch (_s)
        {
            case S.Lurk:
                if (!Wet(Pos)) { Strand(); return; }
                if (T <= 0 || _wander == Vector2.Zero)
                {
                    _wander = RandomDir();
                    T = 1.5f;
                }
                var next = Pos + _wander * 1.6f * dt;
                if (Wet(next) && Wet(next + _wander * 0.4f) && W.InCurrentRoom(next)) Pos = next;
                else _wander = -_wander;
                Facing = AngleOf(_wander);
                if (DistToPlayer < 3.2f && DistToPlayer > 0.8f && T < 1.2f && P.State != Player.St.Dead && W.InCurrentRoom(Pos))
                {
                    _s = S.Leap;
                    _from = Pos;
                    _to = P.Pos;
                    T = 0.8f;
                    Facing = AngleOf(_to - _from);
                    PlaySound("splash");
                    W.Burst(new Vector3(Pos.X, -0.2f, Pos.Y), new Color(210, 235, 255), 8, 2.5f, 0.08f);
                }
                break;
            case S.Leap:
            {
                float t = 1 - T / 0.8f;
                Pos = Vector2.Lerp(_from, _to, MathHelper.Clamp(t, 0, 1));
                _y = MathF.Sin(MathHelper.Clamp(t, 0, 1) * MathHelper.Pi) * 1.1f;
                if (_y < 0.9f && Vector2.Distance(P.Pos, Pos) < 0.55f && P.Y < 0.35f)
                    P.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                if (T <= 0)
                {
                    _y = 0;
                    if (Wet(Pos))
                    {
                        _s = S.Lurk;
                        T = 2.5f;
                        PlaySound("splash");
                        W.Burst(new Vector3(Pos.X, -0.2f, Pos.Y), new Color(210, 235, 255), 6, 2f, 0.08f);
                    }
                    else Strand();
                }
                break;
            }
            case S.Stranded:
                // flapping on the floor: back into water if there's any within reach, else it gives up
                if (T <= 0)
                {
                    foreach (var d in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
                        if (Wet(Pos + d) && W.InCurrentRoom(Pos + d))
                        {
                            Pos += d;
                            _s = S.Lurk;
                            T = 2f;
                            PlaySound("splash");
                            return;
                        }
                    Dead = true;
                    W.Poof(new Vector3(Pos.X, 0.2f, Pos.Y));
                }
                break;
        }
    }

    private void Strand()
    {
        _s = S.Stranded;
        T = 4f;
        _y = 0;
    }

    public override void Draw(Renderer3D r)
    {
        switch (_s)
        {
            case S.Lurk:
                r.Draw(Models.PikeFin, Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, -0.3f, Pos.Y));
                break;
            case S.Leap:
                Shadow(r, 0.3f);
                float t = 1 - T / 0.8f;
                r.Draw(Models.Pike, Matrix.CreateRotationX(-0.9f + t * 1.8f) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, _y + 0.1f, Pos.Y), flash: Flash);
                break;
            default:
                Shadow(r, 0.35f);
                float flop = MathF.Sin(W.Time * 18) * 0.4f;
                r.Draw(Models.Pike, Matrix.CreateRotationZ(MathHelper.PiOver2 + flop * 0.3f) * Matrix.CreateRotationY(Facing + flop) * Matrix.CreateTranslation(Pos.X, 0.16f, Pos.Y), flash: Flash);
                break;
        }
    }
}

/// <summary>
/// Snapjaw, the Mirewood Sanctum's mini-boss: a huge snapping turtle. Its shell turns every blow. It
/// lines up with Pip and charges; if it slams into a wall it's knocked onto its back, kicking, and
/// open to the sword. A bomb blast flips it too. Three flips' worth of hits finish it.
/// </summary>
public sealed class Snapjaw : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Prowl, Aim, Charge, Flipped, Dying }
    public S State = S.Dormant;
    private Vector2 _dir;
    private float _walk;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public Snapjaw(Vector2 pos)
    {
        Pos = pos;
        Hp = 6;
        Radius = 0.85f;
        ContactDamage = 2;
        DropChance = 0;
        Facing = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "SNAPJAW";
    public Color BarColour => new(130, 170, 90);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool Flipped => State == S.Flipped;
    protected override float GustPush => 0;
    public override bool Hittable => State is not (S.Dormant or S.Dying);

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Prowl;
        T = 1f;
        PlaySound("growl");
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit)
    {
        if (State == S.Flipped) return hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;
        if (hit.Kind == HitKind.Explosion) { Flip(3.5f); return false; }
        return false;
    }

    protected override void OnHurt(Hit hit) => Knock = Vector2.Zero; // on its back it just spins on the spot

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    private void Flip(float time)
    {
        State = S.Flipped;
        T = time;
        PlaySound("bonk");
        W.Shake(0.3f);
        W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), Color.White, 10, 3, 0.1f, true);
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 1.4f;
        Hp = 0;
        PlaySound("roar");
    }

    private void Act(float dt)
    {
        if (State == S.Dying)
        {
            T -= dt;
            if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(200, 220, 160), 2, 2, 0.12f);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.5f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }
        if (State == S.Dormant) return;
        if (State != S.Flipped && BaseUpdate(dt)) return;
        if (State == S.Flipped && HurtTime > 0) HurtTime -= dt;
        T -= dt;
        var to = ToPlayer;
        switch (State)
        {
            case S.Prowl:
                TurnTowards(to, dt, 3);
                SteerMove(to, Phase2 ? 1.6f : 1.1f, dt);
                _walk += dt * 6;
                bool lined = MathF.Abs(to.X) < 0.8f || MathF.Abs(to.Y) < 0.8f;
                if (T <= 0 && (lined || T < -2.5f))
                {
                    State = S.Aim;
                    T = Phase2 ? 0.45f : 0.7f;
                    _dir = MathF.Abs(to.X) > MathF.Abs(to.Y) ? new Vector2(MathF.Sign(to.X), 0) : new Vector2(0, MathF.Sign(to.Y));
                    PlaySound("growl");
                }
                break;
            case S.Aim:
                TurnTowards(_dir, dt, 12);
                _walk += dt * 24;
                if (T <= 0)
                {
                    State = S.Charge;
                    Facing = AngleOf(_dir);
                    T = 3f;
                }
                break;
            case S.Charge:
                var (bx, by) = W.Move(this, _dir * (Phase2 ? 9.5f : 8f) * dt);
                _walk += dt * 20;
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(200, 200, 170), 1, 1.2f, 0.12f);
                if (bx || by)
                {
                    Flip(Phase2 ? 2.6f : 3.2f);
                    W.Shake(0.4f);
                }
                else if (T <= 0)
                {
                    State = S.Prowl;
                    T = 1f;
                }
                break;
            case S.Flipped:
                if (T <= 0)
                {
                    State = S.Prowl;
                    T = 1.2f;
                    PlaySound("growl");
                    W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), new Color(200, 200, 170), 8, 2.5f, 0.12f);
                }
                break;
        }
    }

    public override void Update(float dt)
    {
        Act(dt);
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Prowl, Aim, Charge, Flipped, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private readonly Rig _rig = new(Models.SnapjawRig);
    private static readonly int Shell = Models.SnapjawRig["shell"], Head = Models.SnapjawRig["head"], Jaw = Models.SnapjawRig["jaw"], Tail = Models.SnapjawRig["tail"],
        Fl = Models.SnapjawRig["fl"], Fr = Models.SnapjawRig["fr"], Hl = Models.SnapjawRig["hl"], Hr = Models.SnapjawRig["hr"];
    private Vector2 _lastPos;
    private float _stride;

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Aim => Look.Aim,
            S.Charge => Look.Charge,
            S.Flipped => HurtTime > 0 ? Look.Hurt : Look.Flipped,
            S.Dying => Look.Dying,
            _ => Look.Prowl,
        };
    }

    private void Animate(float dt)
    {
        float moved = Vector2.Distance(Pos, _lastPos);
        _lastPos = Pos;
        if (moved < 1f) _stride += moved * 5f;
        bool still = GalleryPose != null;
        float t = still ? 0.4f : W.Time;
        var look = Current();
        var g = _rig.Target.Clear();
        float rate = 10;
        // paddling: each leg swings fore and aft about its hip and lifts as it comes forward; diagonal pairs together
        void Paddle(float ph, float swing, float lift)
        {
            foreach (var (leg, side, off) in new[] { (Fl, -1f, 0f), (Hr, 1f, 0f), (Fr, 1f, MathF.PI), (Hl, -1f, MathF.PI) })
            {
                float a = ph + off;
                g.Set(leg, 0, -side * MathF.Sin(a) * swing, side * MathF.Max(0, -MathF.Cos(a)) * lift);
            }
        }
        switch (look)
        {
            case Look.Asleep:
                // pulled into its shell, sunk low in the mud
                g.Move(Shell, y: -0.12f + MathF.Sin(t * 1.2f) * 0.01f);
                g.Move(Head, z: -0.5f).Scale(Head, 0.85f);
                foreach (var leg in new[] { Fl, Fr, Hl, Hr }) g.Scale(leg, 0.6f);
                g.Scale(Tail, 0.5f);
                break;
            case Look.Prowl:
                Paddle(still ? 0.8f : _stride, 0.45f, 0.35f);
                g.Move(Shell, y: MathF.Abs(MathF.Sin(still ? 0.8f : _stride)) * 0.04f);
                g.Set(Shell, 0, 0, MathF.Sin(still ? 0.8f : _stride) * 0.04f);
                // the head sways, and the jaw snaps now and then
                g.Set(Head, 0, MathF.Sin(t * 1.3f) * 0.2f);
                float snap = MathF.Max(0, MathF.Sin(t * 2.6f) - 0.85f) / 0.15f;
                g.Set(Jaw, snap * 0.5f);
                g.Set(Tail, 0, MathF.Sin(t * 2) * 0.3f);
                break;
            case Look.Aim:
                // the wind-up: head drawn back into the shell, claws scrabbling at the floor, rocking forward
                Paddle(still ? 0.8f : _walk, 0.3f, 0.2f);
                g.Move(Head, z: -0.42f).Set(Head, -0.15f);
                g.Set(Jaw, 0.25f);
                g.Set(Shell, 0.08f).Move(Shell, y: -0.05f);
                g.Set(Tail, -0.2f);
                rate = 16;
                break;
            case Look.Charge:
                // running flat out, head thrust forward, beak wide
                Paddle(still ? 0.8f : _walk * 0.8f, 0.6f, 0.45f);
                g.Move(Head, z: 0.12f).Set(Head, -0.1f);
                g.Set(Jaw, 0.6f);
                g.Set(Shell, -0.06f).Move(Shell, y: 0.05f);
                g.Set(Tail, 0.1f);
                rate = 20;
                break;
            case Look.Flipped:
            case Look.Hurt:
            {
                // on its back, rocking, legs waving in the air and the head straining to turn it over
                g.Set(Shell, 0, 0, MathF.PI + MathF.Sin(t * 12) * 0.08f).Move(Shell, y: 0.08f);
                foreach (var (leg, k) in new[] { (Fl, 0f), (Fr, 1.6f), (Hl, 3.1f), (Hr, 4.7f) })
                    g.Set(leg, MathF.Sin(t * 14 + k) * 0.5f, MathF.Sin(t * 11 + k) * 0.4f);
                g.Set(Head, -0.35f + MathF.Sin(t * 7) * 0.2f, MathF.Sin(t * 5) * 0.4f);
                g.Set(Jaw, 0.3f + MathF.Sin(t * 9) * 0.25f);
                g.Set(Tail, MathF.Sin(t * 10) * 0.3f);
                if (look == Look.Hurt)
                {
                    // struck: legs pulled tight, head jerked back
                    foreach (var leg in new[] { Fl, Fr, Hl, Hr }) g.Set(leg).Scale(leg, 0.75f);
                    g.Set(Head, -0.7f).Set(Jaw, 0.7f);
                }
                rate = 18;
                break;
            }
            case Look.Dying:
                // on its back, going still, legs and head drooping out
                g.Set(Shell, 0, 0, MathF.PI).Move(Shell, y: 0.08f);
                foreach (var leg in new[] { Fl, Fr, Hl, Hr }) g.Set(leg, 0.2f);
                g.Set(Head, 0.4f).Set(Jaw, 0.4f);
                rate = 4;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 1.1f);
        var look = Current();
        _rig.Draw(r, Root(), look == Look.Aim ? MathF.Max(Flash, 0.35f) : Flash);
        if (look is Look.Flipped or Look.Hurt)
            for (int i = 0; i < 3; i++)
            {
                float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
                r.Draw(Models.Cube, Matrix.CreateScale(0.12f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.6f, 1.4f, Pos.Y + MathF.Sin(a) * 0.6f), Pal.Gold, 0.4f, false);
            }
    }
}

/// <summary>
/// Dredgemaw, the great eel of the Mirewood Sanctum. It swims round its deep pool where no blade can
/// reach, surfacing to spit mud and lunging at Pip when he comes near the edge. Strike a tide crystal
/// and the pool drains: Dredgemaw is left stranded on the floor, thrashing, and open to attack until
/// it calls the water back. At half health it swims faster and brings pike with the returning tide.
/// </summary>
public sealed class Dredgemaw : Enemy, IBoss
{
    public enum S { Dormant, Rise, Swim, Spit, Lunge, Stranded, Dying }
    public S State = S.Dormant;
    private readonly Vector2[] _trail = new Vector2[48];
    private float _angle;
    private Vector2 _centre;
    private Vector2 _radii;
    private float _y;
    private Vector2 _lungeFrom, _lungeTo;
    private int _shots, _volley;
    private bool _phase2;
    private int _hitsThisStrand;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public Dredgemaw(Vector2 pos, Vector2 radii)
    {
        Pos = pos;
        _centre = pos;
        _radii = radii;
        Hp = 8;
        Radius = 0.8f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "DREDGEMAW";
    public Color BarColour => _phase2 ? new Color(240, 150, 70) : new Color(90, 170, 120);
    public bool Phase2 => _phase2;
    public bool Stranded => State == S.Stranded;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    protected override float GustPush => 0;
    public override bool Hittable => State is S.Stranded or S.Spit or S.Lunge;

    public override void Added()
    {
        base.Added();
        for (int i = 0; i < _trail.Length; i++) _trail[i] = Pos;
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Rise;
        T = 1.4f;
        PlaySound("splash");
        W.Shake(0.4f);
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Stranded && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        _hitsThisStrand++;
        if (!_phase2 && Hp <= 4)
        {
            _phase2 = true;
            PlaySound("growl");
        }
        if (_hitsThisStrand >= 2 && Hp > 0) T = MathF.Min(T, 0.6f); // two hits and it heaves itself up and calls the water back
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 2f;
        Hp = 0;
        PlaySound("roar");
        W.Shake(0.6f);
    }

    /// <summary>The pool's been drained under it: stranded, thrashing, and open to attack.</summary>
    private void Strand()
    {
        State = S.Stranded;
        T = _phase2 ? 3.5f : 4.5f;
        _hitsThisStrand = 0;
        _y = 0;
        PlaySound("bonk");
        W.Shake(0.4f);
    }

    public override void Update(float dt)
    {
        if (State == S.Dying)
        {
            T -= dt;
            if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(190, 220, 170), 2, 2.5f, 0.12f);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }
        if (State == S.Dormant) return;
        if (HurtTime > 0) HurtTime -= dt;
        T -= dt;
        bool low = Sanctum.TideLow(W);
        if (low && State is S.Swim or S.Spit or S.Rise) { Strand(); return; }

        switch (State)
        {
            case S.Rise:
                _y = MathHelper.Lerp(-1.2f, 0, MathHelper.Clamp(1 - T / 1.4f, 0, 1));
                if (T <= 0) { State = S.Swim; T = 2.5f; }
                break;
            case S.Swim:
            {
                _y = -0.45f;
                _angle += dt * (_phase2 ? 1.25f : 0.85f);
                var target = _centre + new Vector2(MathF.Cos(_angle) * _radii.X, MathF.Sin(_angle) * _radii.Y);
                var step = target - Pos;
                if (step.LengthSquared() > 0.0001f) Facing = AngleOf(step);
                Pos = target;
                // lunge at Pip if he stands on the pool's edge close by
                if (DistToPlayer < 3.4f && !P.Swimming && P.State != Player.St.Dead && T < 1.5f)
                {
                    State = S.Lunge;
                    T = 0.9f;
                    _lungeFrom = Pos;
                    _lungeTo = Pos + Vector2.Normalize(ToPlayer + new Vector2(0.001f, 0)) * MathF.Min(3.0f, DistToPlayer);
                    PlaySound("growl");
                    break;
                }
                if (T <= 0)
                {
                    State = S.Spit;
                    T = 1.6f;
                    _shots = _volley = _phase2 ? 3 : 2;
                }
                break;
            }
            case S.Spit:
                _y = MathHelper.Lerp(_y, 0.3f, dt * 6);
                Facing = AngleOf(ToPlayer);
                if (_shots > 0 && T < 1.2f - (_volley - _shots) * 0.35f)
                {
                    _shots--;
                    var dir = Vector2.Normalize(ToPlayer + new Vector2(0.001f, 0));
                    W.Add(new EnemyShot(this, dir, _phase2 ? 7.5f : 6f, EnemyShot.Kind.Rock, 1) { Pos = Pos + dir * 1.0f });
                    PlaySound("throw");
                }
                if (T <= 0) { State = S.Swim; T = _phase2 ? 2.2f : 3.2f; }
                break;
            case S.Lunge:
            {
                float t = 1 - T / 0.9f;
                float reach = MathF.Sin(MathHelper.Clamp(t, 0, 1) * MathHelper.Pi);
                Pos = Vector2.Lerp(_lungeFrom, _lungeTo, reach);
                _y = reach * 0.5f - 0.2f;
                if (reach > 0.5f && Vector2.Distance(P.Pos, Pos + FacingDir * 0.6f) < 1.0f)
                    P.TakeHit(new Hit { Damage = 2, Kind = HitKind.Contact, From = Pos, Source = this });
                if (T <= 0) { Pos = _lungeFrom; State = S.Swim; T = 2f; }
                break;
            }
            case S.Stranded:
                _y = 0;
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), new Color(140, 120, 90), 1, 1.5f, 0.1f);
                // thrashing: touching it hurts
                if (Vector2.Distance(P.Pos, Pos) < Radius + P.Radius && HurtTime <= 0)
                    P.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                if (T <= 0)
                {
                    // it heaves and calls the water back
                    State = S.Rise;
                    T = 1.4f;
                    PlaySound("growl");
                    W.Shake(0.5f);
                    Sanctum.SetTide(W, false);
                    if (_phase2)
                        foreach (var off in new[] { new Vector2(-2.5f, 0), new Vector2(2.5f, 0) })
                            W.Add(new Pike(_centre + off));
                }
                break;
        }
        // the body follows the head
        for (int i = _trail.Length - 1; i > 0; i--) _trail[i] = _trail[i - 1];
        _trail[0] = Pos;
    }

    public override void Draw(Renderer3D r)
    {
        bool under = State is S.Swim or S.Rise && _y < -0.1f;
        float sink = State == S.Stranded || State == S.Dying ? 0 : _y;
        var flip = State == S.Stranded ? Matrix.CreateRotationZ(MathF.Sin(W.Time * 9) * 0.25f) : Matrix.Identity;
        // segments every few trail points, smallest at the tail
        for (int k = 5; k >= 1; k--)
        {
            var p = _trail[Math.Min(_trail.Length - 1, k * 7)];
            var q = _trail[Math.Min(_trail.Length - 1, k * 7 - 3)];
            float face = (q - p).LengthSquared() > 0.0001f ? AngleOf(q - p) : Facing;
            float s = 1f - k * 0.1f;
            var mesh = k == 5 ? Models.DredgeTail : Models.DredgeSegment;
            float y = State == S.Stranded ? 0 : MathF.Min(-0.2f, sink - 0.1f - MathF.Sin(W.Time * 3 + k) * 0.1f);
            r.Draw(mesh, Matrix.CreateScale(s) * flip * Matrix.CreateRotationY(face) * Matrix.CreateTranslation(p.X, y, p.Y), flash: Flash * 0.6f);
        }
        if (!under || _y > -0.6f)
            r.Draw(Models.DredgeHead, flip * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, sink, Pos.Y), flash: State == S.Lunge ? 0.3f : Flash);
        if (State == S.Stranded)
            for (int i = 0; i < 3; i++)
            {
                float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
                r.Draw(Models.Cube, Matrix.CreateScale(0.12f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.6f, 1.5f, Pos.Y + MathF.Sin(a) * 0.6f), Pal.Gold, 0.4f, false);
            }
    }
}
