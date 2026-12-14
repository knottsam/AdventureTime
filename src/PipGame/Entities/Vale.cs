using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Gulper, the old toad at the bottom of the Rootwood Burrow. It leaps at Pip, and each landing
/// sends a ring of earth rolling out across the floor that Pip has to jump. After landing it's
/// winded, tongue out, and only then can it be hurt. At half health it leaps twice in a row and
/// croaks up a pair of slimes.
/// </summary>
public sealed class Toad : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Wait, Crouch, Leap, Winded, Dying }
    public S State = S.Dormant;
    private Vector2 _from, _to;
    private float _leapTime;
    private float _tongue;          // 0 = in, 1 = all the way out
    private float _squash;          // crouching before a leap
    private int _leapsLeft;
    private int _hitsThisWind;
    private bool _phase2;
    private float _dying;
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public Toad(Vector2 pos)
    {
        Pos = pos;
        Hp = 8;
        Radius = 1.0f;
        ContactDamage = 2;
        DropChance = 0;
        Facing = 0;
    }

    public string BossName => "GULPER";
    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public bool Phase2 => _phase2;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public Color BarColour => _phase2 ? new Color(200, 140, 60) : new Color(120, 170, 70);

    protected override bool Vulnerable(Hit hit) => State == S.Winded && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        HurtTime = 0.1f;
        _hitsThisWind++;
        if (Hp <= MaxHp / 2 && !_phase2 && Hp > 0)
        {
            _phase2 = true;
            PlaySound("croak");
            W.Shake(0.4f);
            var c = W.Map.RoomCentre(W.CurrentRoom);
            W.Add(new Slime(c + new Vector2(-4.5f, 2)) { CountsForClear = false, DropChance = 0.9f });
            W.Add(new Slime(c + new Vector2(4.5f, 2)) { CountsForClear = false, DropChance = 0.9f });
            Recover(1.0f);
        }
        else if (_hitsThisWind >= 3 && Hp > 0) Recover(0.8f);
    }

    /// <summary>Pulls its tongue in and gets ready to leap again.</summary>
    private void Recover(float wait)
    {
        State = S.Wait;
        T = wait;
        _leapsLeft = _phase2 ? 1 : 0;
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 2.2f;
        Hp = 0;
        ContactDamage = 0;
        Y = 0;
        PlaySound("croak");
        W.App.Audio.StopMusic();
        foreach (var e in W.All<Enemy>())
            if (e != this && W.InCurrentRoom(e.Pos)) e.TakeHit(new Hit { Damage = 99, Kind = HitKind.Explosion, From = e.Pos });
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Wait;
        T = 1.2f;
        PlaySound("croak");
        W.App.Audio.PlayMusic("boss");
        OnAwake?.Invoke(W);
    }

    /// <summary>Where a leap aims: at Pip, but never so near a wall that the toad would land in it.</summary>
    private Vector2 LeapTarget()
    {
        var o = W.Map.RoomCentre(W.CurrentRoom) - new Vector2(Map.RoomW / 2f, Map.RoomH / 2f);
        return new Vector2(MathHelper.Clamp(P.Pos.X, o.X + 2.4f, o.X + Map.RoomW - 2.4f), MathHelper.Clamp(P.Pos.Y, o.Y + 2.4f, o.Y + Map.RoomH - 2.6f));
    }

    private void Act(float dt)
    {
        T -= dt;
        if (State == S.Dormant) return;
        if (State == S.Dying)
        {
            _dying = MathF.Min(1, _dying + dt * 0.6f);
            _tongue = 1;
            if (W.Rng.NextDouble() < 0.25)
                W.Burst(new Vector3(Pos.X + (float)W.Rng.NextDouble() * 2 - 1, 0.6f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() * 2 - 1), Models.ToadGreen, 5, 2.5f, 0.12f);
            if (T <= 0)
            {
                Dead = true;
                Defeated = true;
                W.Poof(new Vector3(Pos.X, 0.8f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }

        if (State != S.Leap) BaseUpdate(dt);
        _tongue = MathHelper.Lerp(_tongue, State == S.Winded ? 1 : 0, MathF.Min(1, dt * 8));
        _squash = MathHelper.Lerp(_squash, State == S.Crouch ? 1 : 0, MathF.Min(1, dt * 10));

        switch (State)
        {
            case S.Wait:
                TurnTowards(ToPlayer, dt, 4f);
                if (T <= 0)
                {
                    State = S.Crouch;
                    T = _phase2 ? 0.32f : 0.5f;
                    PlaySound("croak");
                }
                break;
            case S.Crouch:
                TurnTowards(ToPlayer, dt, 6f);
                if (T <= 0)
                {
                    State = S.Leap;
                    _from = Pos;
                    _to = LeapTarget();
                    _leapTime = T = _phase2 ? 0.7f : 0.85f;
                    ContactDamage = 0;
                    PlaySound("throw");
                }
                break;
            case S.Leap:
            {
                float t = MathHelper.Clamp(1 - T / _leapTime, 0, 1);
                Pos = Vector2.Lerp(_from, _to, t);
                Y = 4 * 2.4f * t * (1 - t);
                if (T <= 0) Land();
                break;
            }
            case S.Winded:
                if (W.Rng.NextDouble() < 0.06) W.Burst(new Vector3(Pos.X, 1.7f, Pos.Y), Pal.Gold, 1, 1, 0.07f, true);
                if (T <= 0) Recover(_phase2 ? 0.6f : 1.0f);
                break;
        }
    }

    private void Land()
    {
        Pos = _to;
        Y = 0;
        ContactDamage = 2;
        PlaySound("ripple");
        W.Shake(0.35f);
        W.App.Rumble(0.4f, 0.15f);
        W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(190, 160, 120), 18, 4f, 0.14f);
        W.Add(new Shockwave(Pos, _phase2 ? 6.4f : 5.4f));
        if (_leapsLeft > 0)
        {
            _leapsLeft--;
            State = S.Wait;
            T = 0.45f;
            return;
        }
        State = S.Winded;
        T = _phase2 ? 1.9f : 2.4f;
        _hitsThisWind = 0;
    }

    public override void Update(float dt)
    {
        Act(dt);
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Idle, Blink, Crouch, Leap, Land, Winded, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private readonly Rig _rig = new(Models.GulperRig);
    private static readonly int Body = Models.GulperRig["body"], LidL = Models.GulperRig["lidL"], LidR = Models.GulperRig["lidR"], Throat = Models.GulperRig["throat"],
        Tongue = Models.GulperRig["tongue"], ArmL = Models.GulperRig["armL"], ArmR = Models.GulperRig["armR"],
        ThighL = Models.GulperRig["thighL"], ThighR = Models.GulperRig["thighR"], ShinL = Models.GulperRig["shinL"], ShinR = Models.GulperRig["shinR"];

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        switch (State)
        {
            case S.Dormant: return Look.Asleep;
            case S.Crouch: return Look.Crouch;
            case S.Leap: return 1 - T / _leapTime < 0.6f ? Look.Leap : Look.Land;
            case S.Winded: return HurtTime > 0 ? Look.Hurt : Look.Winded;
            case S.Dying: return Look.Dying;
        }
        return W.Time % 3.3f < 0.14f ? Look.Blink : Look.Idle;
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time;
        var look = Current();
        var g = _rig.Target.Clear();
        float rate = 12;
        float tongue = still ? (look is Look.Winded or Look.Hurt or Look.Dying ? 1 : 0) : _tongue;
        g.Set(Tongue, 0.25f + (1 - tongue) * 0.3f).Scale(Tongue, 1, 1, tongue);
        // the lids slide forward over the eyes: all the way to shut them, or set higher to half close them
        void Lids(float shut) => g.Shift[LidL] = g.Shift[LidR] = new Vector3(0, shut < 1 ? 0.13f : 0, 0.08f);
        void Breathe(float speed, float depth) => g.Scale(Throat, 1 + MathF.Sin(t * speed) * depth);
        switch (look)
        {
            case Look.Asleep:
                g.Scale(Body, 1.04f, 0.9f, 1.04f);
                Lids(1);
                Breathe(1.4f, 0.12f);
                g.Set(ArmL, 0.4f).Set(ArmR, 0.4f);
                break;
            case Look.Idle:
            case Look.Blink:
                Breathe(2.4f, 0.12f);
                if (look == Look.Blink) Lids(1);
                break;
            case Look.Crouch:
                // the wind-up: squashed low, haunches bunched, front feet braced
                g.Scale(Body, 1.1f, 0.8f, 1.1f).Set(Body, 0.08f);
                g.Set(ThighL, 0.2f, 0, -0.15f).Set(ThighR, 0.2f, 0, 0.15f);
                g.Set(ArmL, -0.35f, 0, 0.2f).Set(ArmR, -0.35f, 0, -0.2f);
                g.Scale(Throat, 0.85f);
                rate = 20;
                break;
            case Look.Leap:
                // up and away: stretched tall, nose up, back legs kicked straight out behind, front feet tucked
                g.Scale(Body, 0.94f, 1.12f, 0.94f).Set(Body, -0.35f).Move(Body, y: 0.6f); // springs up off its haunches
                g.Set(ThighL, -0.15f, 0.3f).Set(ThighR, -0.15f, -0.3f).Set(ShinL, 2.95f).Set(ShinR, 2.95f);
                g.Set(ArmL, 0.9f).Set(ArmR, 0.9f);
                g.Scale(Throat, 0.85f);
                rate = 22;
                break;
            case Look.Land:
                // coming down: front feet reaching for the floor, back legs folding in again
                g.Scale(Body, 0.97f, 1.06f, 0.97f).Set(Body, 0.15f);
                g.Set(ThighL, -0.2f).Set(ThighR, -0.2f).Set(ShinL, 0.8f).Set(ShinR, 0.8f);
                g.Set(ArmL, -0.8f, 0, 0.25f).Set(ArmR, -0.8f, 0, -0.25f);
                rate = 16;
                break;
            case Look.Winded:
            case Look.Hurt:
            {
                // puffing hard, tongue lolling, eyes drooping, swaying
                float sway = MathF.Sin(t * 2.5f);
                g.Scale(Body, 1.03f, 0.93f, 1.03f).Set(Body, 0.06f, 0, sway * 0.04f);
                g.Scale(Throat, 1.15f + MathF.Abs(MathF.Sin(t * 4)) * 0.3f);
                Lids(0.5f);
                g.Set(ArmL, 0, 0, -0.25f).Set(ArmR, 0, 0, 0.25f);
                g.Set(Tongue, 0.45f + sway * 0.08f, sway * 0.15f);
                if (look == Look.Hurt)
                {
                    // struck: eyes screwed shut, flinching back
                    Lids(1);
                    g.Scale(Body, 1.08f, 0.86f, 1.08f).Set(Body, -0.12f);
                    rate = 30;
                }
                break;
            }
            case Look.Dying:
            {
                float d = still ? 0.6f : _dying;
                g.Scale(Body, 1 + d * 0.25f, 1 - d * 0.55f, 1 + d * 0.25f);
                Lids(1);
                g.Set(ThighL, 0, 0.4f, -0.5f).Set(ThighR, 0, -0.4f, 0.5f).Set(ShinL, 0.6f).Set(ShinR, 0.6f);
                g.Set(ArmL, 0, 0, -0.7f).Set(ArmR, 0, 0, 0.7f);
                g.Set(Tongue, 0.6f);
                rate = 6;
                break;
            }
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        float shadow = 1.2f * (1 - MathF.Min(0.5f, Y * 0.15f));
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), shadow);
        _rig.Draw(r, Root(), Flash);
    }
}

/// <summary>A ring of earth rolling out from where Gulper lands. Pip has to be in the air as it passes.</summary>
public sealed class Shockwave : Entity
{
    private float _r = 0.9f;
    private readonly float _speed;
    private const float MaxR = 11f;
    private bool _hit;

    /// <summary>How far the ring has rolled out, and how fast it rolls (for the tests).</summary>
    public float Ring => _r;
    public float Speed => _speed;

    public Shockwave(Vector2 pos, float speed)
    {
        Pos = pos;
        _speed = speed;
    }

    public override void Update(float dt)
    {
        _r += _speed * dt;
        if (_r > MaxR) { Dead = true; return; }
        var p = W.Player;
        float d = Vector2.Distance(p.Pos, Pos);
        if (!_hit && MathF.Abs(d - _r) < 0.4f && p.Y < 0.15f && W.InCurrentRoom(p.Pos))
        {
            // a ripple through the ground: the shield is no help, only a jump
            if (p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Explosion, From = Pos, Source = this })) _hit = true;
        }
    }

    public override void Draw(Renderer3D r)
    {
        float fade = 1 - _r / MaxR;
        int n = Math.Max(14, (int)(_r * 9));
        for (int i = 0; i < n; i++)
        {
            float a = i * MathHelper.TwoPi / n;
            var at = Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * _r;
            var t = W.TileAt(at);
            if (Map.IsSolid(t) || Map.IsHole(t)) continue; // the ring breaks against walls and over holes
            r.Draw(Models.Ripple, Matrix.CreateScale(1, 0.6f + fade * 0.6f, 1) * Matrix.CreateRotationY(-a + MathHelper.PiOver2) * Matrix.CreateTranslation(at.X, 0, at.Y), outline: fade > 0.35f);
        }
    }
}
