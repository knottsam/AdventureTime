using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// The poses Rimefang and the snow wolves share: both are built by the same wolf rig (the same parts in
/// the same order), so the part numbers here fit either.
/// </summary>
public static class WolfPose
{
    public static readonly int Body = Models.RimefangRig["body"], Head = Models.RimefangRig["head"], Jaw = Models.RimefangRig["jaw"],
        EarL = Models.RimefangRig["earL"], EarR = Models.RimefangRig["earR"], Tail = Models.RimefangRig["tail"],
        FlUp = Models.RimefangRig["fl_up"], FlLo = Models.RimefangRig["fl_lo"], FrUp = Models.RimefangRig["fr_up"], FrLo = Models.RimefangRig["fr_lo"],
        HlUp = Models.RimefangRig["hl_up"], HlLo = Models.RimefangRig["hl_lo"], HrUp = Models.RimefangRig["hr_up"], HrLo = Models.RimefangRig["hr_lo"];

    /// <summary>The standing pose: the hind legs angled as a wolf's are.</summary>
    public static void Stand(Pose g) => g.Set(HlUp, -0.25f).Set(HrUp, -0.25f).Set(HlLo, 0.5f).Set(HrLo, 0.5f);

    /// <summary>A trot: the diagonal pairs swing together. <paramref name="ph"/> is the stride's phase.</summary>
    public static void Trot(Pose g, float ph, float t)
    {
        Stand(g);
        float a = MathF.Sin(ph), b = MathF.Sin(ph + MathF.PI);
        float la = MathF.Max(0, -MathF.Cos(ph)) * 0.9f, lb = MathF.Max(0, -MathF.Cos(ph + MathF.PI)) * 0.9f;
        g.Add(FlUp, a * 0.5f).Add(FlLo, la);
        g.Add(HrUp, a * 0.45f).Add(HrLo, la * 0.8f);
        g.Add(FrUp, b * 0.5f).Add(FrLo, lb);
        g.Add(HlUp, b * 0.45f).Add(HlLo, lb * 0.8f);
        g.Move(Body, y: MathF.Abs(MathF.Sin(ph)) * 0.05f - 0.02f);
        g.Set(Head, 0.12f + MathF.Sin(ph * 2) * 0.04f);
        g.Set(Tail, 0.05f, MathF.Sin(t * 3) * 0.3f);
        g.Set(EarL, 0.1f).Set(EarR, 0.1f);
    }

    /// <summary>The wind-up: low at the front, hind legs gathered, tail stiff, snarling, trembling.</summary>
    public static void Crouch(Pose g, float t)
    {
        float shiver = MathF.Sin(t * 45) * 0.025f;
        g.Move(Body, y: -0.2f).Set(Body, 0.14f, 0, shiver);
        g.Set(FlUp, -0.75f).Set(FrUp, -0.75f).Set(FlLo, 1.15f).Set(FrLo, 1.15f);
        g.Set(HlUp, -0.95f).Set(HrUp, -0.95f).Set(HlLo, 1.55f).Set(HrLo, 1.55f);
        g.Set(Head, -0.12f);
        g.Set(Jaw, 0.32f);
        g.Set(EarL, -0.7f).Set(EarR, -0.7f);
        g.Set(Tail, 0.75f, shiver * 4);
    }

    /// <summary>A flat-out spring: legs reaching (s = 1) and gathering (s = -1), jaws wide.</summary>
    public static void Lunge(Pose g, float s)
    {
        g.Set(Body, -0.1f);
        g.Set(FlUp, -0.35f - 0.75f * s).Set(FrUp, -0.25f - 0.75f * s).Set(FlLo, 0.4f - 0.4f * s).Set(FrLo, 0.45f - 0.4f * s);
        g.Set(HlUp, 0.15f + 0.85f * s).Set(HrUp, 0.25f + 0.85f * s).Set(HlLo, 0.4f + 0.2f * s).Set(HrLo, 0.4f + 0.2f * s);
        g.Move(Body, y: 0.08f * s);
        g.Set(Head, -0.05f);
        g.Set(Jaw, 0.6f);
        g.Set(EarL, -0.8f).Set(EarR, -0.8f);
        g.Set(Tail, 0.3f);
    }

    /// <summary>Braking on the snow: forelegs braced out in front, sitting back on its haunches.</summary>
    public static void Skid(Pose g)
    {
        g.Move(Body, y: -0.1f).Set(Body, -0.08f);
        g.Set(FlUp, -0.35f).Set(FrUp, -0.35f).Set(FlLo, 0.05f).Set(FrLo, 0.05f);
        g.Set(HlUp, -0.85f).Set(HrUp, -0.85f).Set(HlLo, 1.25f).Set(HrLo, 1.25f);
        g.Set(Head, -0.25f).Set(Jaw, 0.25f);
        g.Set(EarL, -0.5f).Set(EarR, -0.5f);
        g.Set(Tail, -0.15f);
    }

    /// <summary>Sprawled on its belly with its legs splayed, head swaying, ears drooping; or flinching from a blow.</summary>
    public static void Dazed(Pose g, float t, bool flinch)
    {
        float sway = MathF.Sin(t * 5.5f), bob = MathF.Sin(t * 3.7f);
        g.Move(Body, y: -0.58f).Set(Body, 0.05f, 0, 0.12f);
        g.Set(FlUp, -0.9f, z: -0.75f).Set(FrUp, -0.9f, z: 0.75f).Set(FlLo, 0.4f).Set(FrLo, 0.4f);
        g.Set(HlUp, 0.9f, z: -0.7f).Set(HrUp, 0.9f, z: 0.7f).Set(HlLo, 0.3f).Set(HrLo, 0.3f);
        g.Set(Head, 0.2f + bob * 0.08f, sway * 0.45f, sway * 0.2f);
        g.Set(Jaw, 0.3f);
        g.Set(EarL, -0.2f, z: 0.8f).Set(EarR, -0.2f, z: -0.8f);
        g.Set(Tail, -0.35f, sway * 0.2f);
        if (!flinch) return;
        // the head snaps up and back
        g.Set(Head, -0.45f, 0, 0).Set(Jaw, 0.55f);
        g.Set(EarL, -0.9f).Set(EarR, -0.9f);
    }
}

/// <summary>
/// A snow wolf of Frostpeak's eastern woods. Snow wolves hunt in pairs: once they've seen Pip they
/// circle him on opposite sides, and take turns: one darts in snarling (a feint) while the other,
/// crouched on the far side, springs. A blow on the one about to spring, or on it mid-lunge, breaks
/// their rhythm and both fall back; a lunge met by the shield leaves it sprawled and dazed. A wolf
/// whose partner falls hunts alone, lunging without a feint. They never stray far from their den.
/// </summary>
public sealed class SnowWolf : Enemy, IPosable
{
    public enum S { Roam, Circle, Feint, Crouch, Lunge, Skid, Dazed, Regroup }
    public S State = S.Roam;
    public SnowWolf Partner;
    /// <summary>This wolf springs in the next round (its partner feints).</summary>
    public bool Lead;
    /// <summary>The lunges the shield has turned aside, and the rounds hunted (for the tests).</summary>
    public int Blocks, Rounds;

    public const float Size = 0.62f;
    public const float OrbitRadius = 3.4f, SeeRange = 6.5f, Leash = 11f;
    public const float CrouchTime = 0.75f, FeintTime = 0.5f, LungeSpeed = 8.5f, LungeTime = 0.55f;

    private float _angle;          // where round Pip it wants to be
    private float _spin = 1;       // which way the pair goes round
    private Vector2 _dir, _wander, _lastPos;
    private float _stride, _walk;
    private readonly Rig _rig = new(Models.SnowWolfRig);

    public SnowWolf(Vector2 pos)
    {
        Pos = pos;
        Hp = 3;
        Radius = 0.42f;
        ContactDamage = 1;
        DropChance = 0.6f;
        _lastPos = pos;
    }

    /// <summary>Makes two wolves a hunting pair; the first springs first.</summary>
    public static (SnowWolf, SnowWolf) Pair(Vector2 a, Vector2 b)
    {
        var x = new SnowWolf(a) { Lead = true };
        var y = new SnowWolf(b);
        x.Partner = y;
        y.Partner = x;
        return (x, y);
    }

    public override void Added()
    {
        base.Added();
        _wander = Pos;
        T = 1 + (Pos.X * 0.31f + Pos.Y * 0.17f) % 1.5f;
    }

    private SnowWolf Mate => Partner != null && !Partner.Dead ? Partner : null;
    private bool Hunting => State is not (S.Roam or S.Dazed);
    private bool InReach(Vector2 p) => Vector2.Distance(p, Home) < Leash;

    /// <summary>Its partner has seen Pip: join the hunt from the other side.</summary>
    private void Alert(float angle)
    {
        if (State != S.Roam) return;
        State = S.Circle;
        _angle = angle;
        T = 1.6f;
        PlaySound("growl", 0.6f);
    }

    protected override void OnHurt(Hit hit)
    {
        // a blow on the one about to spring (or springing) throws the pair off their stride
        if (State is S.Crouch or S.Lunge || (Lead && State == S.Feint))
        {
            Regroup();
            Mate?.Regroup();
        }
        else if (State == S.Feint) { State = S.Circle; T = 1.2f; }
    }

    private void Regroup()
    {
        if (State is S.Roam or S.Dazed) return;
        State = S.Regroup;
        T = 1.4f;
        ContactDamage = 1;
    }

    public override void Update(float dt)
    {
        if (GalleryPose != null) { Animate(dt); return; } // held still for the gallery
        if (State != S.Lunge && BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        var away = dist > 0.01f ? -to / dist : Vector2.UnitY;
        var mate = Mate;
        bool pipHere = P.State != Player.St.Dead && InReach(P.Pos);

        // lost interest: Pip has left its patch, or fallen
        if (Hunting && !pipHere)
        {
            State = S.Roam;
            ContactDamage = 1;
            _wander = Home;
        }

        switch (State)
        {
            case S.Roam:
            {
                // pad about near the den, nose down
                if (Vector2.Distance(Pos, _wander) < 0.3f || T <= 0)
                {
                    _wander = Home + RandomDir() * 2.5f;
                    T = 2.5f + (float)W.Rng.NextDouble() * 2;
                }
                var start = Pos;
                SteerMove(_wander - Pos, Vector2.Distance(Pos, Home) > 4 ? 3f : 1.2f, dt);
                _walk = Vector2.Distance(start, Pos) > 0.001f ? 1 : 0;
                if (_walk > 0) TurnTowards(_wander - Pos, dt, 4);
                if (pipHere && dist < SeeRange)
                {
                    State = S.Circle;
                    _angle = AngleAround(-away);
                    T = 1.8f;
                    PlaySound("growl");
                    mate?.Alert(_angle + MathF.PI);
                }
                break;
            }
            case S.Circle:
            case S.Regroup:
            {
                // keep to its side of Pip: opposite its partner, going round together
                if (mate != null && mate.Hunting && !Lead) _angle = mate._angle + MathF.PI;
                else _angle += _spin * 0.7f * dt;
                float radius = State == S.Regroup ? OrbitRadius + 2.2f : OrbitRadius;
                var want = P.Pos + new Vector2(MathF.Cos(_angle), MathF.Sin(_angle)) * radius;
                var start = Pos;
                float d = Vector2.Distance(Pos, want);
                if (d > 0.2f) SteerMove(want - Pos, MathF.Min(5.5f, 2.2f + d * 1.2f), dt);
                // pressed against something: go round the other way
                if (d > 0.6f && Vector2.Distance(start, Pos) < 0.2f * dt && (Lead || mate == null)) _spin = -_spin;
                TurnTowards(to, dt, 7);
                if (State == S.Regroup)
                {
                    if (T <= 0) { State = S.Circle; T = 1.4f; }
                    break;
                }
                // the leader of the pair calls each round
                if ((Lead || mate == null) && T <= 0 && dist < OrbitRadius + 1.6f)
                {
                    if (mate != null && mate.State == S.Circle && Vector2.Distance(mate.Pos, P.Pos) < OrbitRadius + 1.8f)
                    {
                        Rounds++;
                        mate.StartFeint();
                        StartCrouch(CrouchTime);
                    }
                    else if (mate == null) StartCrouch(CrouchTime * 0.8f);
                    else T = 0.4f; // wait for the partner to come round
                }
                break;
            }
            case S.Feint:
            {
                // a snarling dart at Pip and straight back: look at me, not at the other one
                float half = FeintTime / 2;
                var dir = Vector2.Normalize(_dir);
                if (T > half) W.Move(this, dir * 4.5f * dt);
                else if (T > 0) W.Move(this, -dir * 4.5f * dt);
                else { State = S.Circle; T = 1.2f; }
                TurnTowards(to, dt, 10);
                break;
            }
            case S.Crouch:
                TurnTowards(to, dt, 10);
                if (T <= 0)
                {
                    _dir = dist > 0.01f ? to / dist : FacingDir;
                    Facing = AngleOf(_dir);
                    State = S.Lunge;
                    T = LungeTime;
                    ContactDamage = 0; // the lunge decides what happens when it reaches Pip
                    PlaySound("roar", 0.55f);
                }
                break;
            case S.Lunge:
            {
                if (Knock.LengthSquared() > 0.01f) { BaseUpdate(dt); break; } // struck mid-spring
                var (bx, by) = W.Move(this, _dir * LungeSpeed * dt);
                _walk += dt * 24;
                if (W.Rng.NextDouble() < 0.4) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(236, 244, 252), 1, 1.4f, 0.08f);
                var p = P;
                if (Vector2.Distance(p.Pos, Pos) < Radius + p.Radius + 0.1f && p.State != Player.St.Dead && p.Y < 0.35f)
                {
                    var toMe = Pos - p.Pos;
                    bool blocked = p.Blocking && toMe.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toMe), p.FacingDir) > (W.Save.Wearing("guard") ? -0.2f : 0.4f);
                    if (blocked)
                    {
                        // met by the shield: it bounces off and sprawls
                        Blocks++;
                        W.App.Audio.Play("block");
                        W.Burst(new Vector3(p.Pos.X, 0.5f, p.Pos.Y) + new Vector3(p.FacingDir.X, 0, p.FacingDir.Y) * 0.35f, Pal.Gold, 8, 3f, 0.07f, true);
                        Knock = -_dir * 7f;
                        State = S.Dazed;
                        T = 2.2f;
                        ContactDamage = 0;
                        PlaySound("bonk");
                        mate?.Regroup();
                    }
                    else
                    {
                        p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                        EndLunge();
                    }
                    break;
                }
                if (bx || by || T <= 0) EndLunge();
                break;
            }
            case S.Skid:
                if (W.Rng.NextDouble() < 0.5) Spray();
                if (T <= 0) { State = S.Circle; T = Mate == null ? 1.8f : 1.0f; } // a lone wolf waits a little longer
                break;
            case S.Dazed:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0)
                {
                    State = pipHere ? S.Regroup : S.Roam;
                    T = 1.0f;
                    ContactDamage = 1;
                    PlaySound("growl", 0.6f);
                }
                break;
        }
        Animate(dt);
    }

    /// <summary>The angle of a point round Pip, as the circling uses it.</summary>
    private static float AngleAround(Vector2 fromPip) => MathF.Atan2(fromPip.Y, fromPip.X);

    private void StartFeint()
    {
        State = S.Feint;
        T = FeintTime;
        _dir = ToPlayer.LengthSquared() > 0.01f ? Vector2.Normalize(ToPlayer) : FacingDir;
        PlaySound("growl");
    }

    private void StartCrouch(float time)
    {
        State = S.Crouch;
        T = time;
    }

    /// <summary>The spring is over: a skid, and the turn passes to its partner.</summary>
    private void EndLunge()
    {
        State = S.Skid;
        T = 0.45f;
        ContactDamage = 1;
        var mate = Mate;
        if (mate != null)
        {
            Lead = false;
            mate.Lead = true;
            mate.T = 2.0f + (float)W.Rng.NextDouble() * 0.8f;
            mate._angle = AngleAround(mate.Pos - P.Pos);
            mate._spin = _spin;
        }
    }

    /// <summary>Snow kicked up from under its forepaws.</summary>
    private void Spray()
    {
        var f = FacingDir;
        W.Burst(new Vector3(Pos.X + f.X * 0.5f, 0.08f, Pos.Y + f.Y * 0.5f), new Color(236, 244, 252), 1, 1.8f, 0.07f);
    }

    protected override void Die()
    {
        base.Die();
        // its partner fights on alone, and takes the lead
        var mate = Mate;
        if (mate != null) { mate.Lead = true; mate.Partner = null; if (mate.State is S.Circle or S.Regroup) mate.T = MathF.Max(mate.T, 1.2f); }
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Idle, Trot, Feint, Crouch, Lunge, Skid, Dazed, Hurt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0) return Look.Hurt;
        return State switch
        {
            S.Feint => Look.Feint,
            S.Crouch => Look.Crouch,
            S.Lunge => Look.Lunge,
            S.Skid => Look.Skid,
            S.Dazed => Look.Dazed,
            S.Roam => _walk > 0 ? Look.Trot : Look.Idle,
            _ => Look.Trot,
        };
    }

    private void Animate(float dt)
    {
        float moved = Vector2.Distance(Pos, _lastPos);
        _lastPos = Pos;
        if (moved < 1f) _stride += moved * 4.2f / Size;
        bool still = GalleryPose != null;
        float t = still ? 0.35f : W.Time + Pos.X;
        float ph = still ? 0.6f : _stride;
        var g = _rig.Target.Clear();
        float rate = 12;
        switch (Current())
        {
            case Look.Idle:
                // standing, nose down to the snow, sniffing
                WolfPose.Stand(g);
                g.Set(WolfPose.Head, 0.5f + MathF.Sin(t * 7) * 0.04f, MathF.Sin(t * 0.9f) * 0.3f);
                g.Set(WolfPose.Tail, -0.1f, MathF.Sin(t * 1.5f) * 0.2f);
                break;
            case Look.Trot:
                WolfPose.Trot(g, ph, t);
                break;
            case Look.Feint:
                // darting in with its forelegs braced, jaws snapping, hackles up
                WolfPose.Stand(g);
                g.Move(WolfPose.Body, y: -0.06f).Set(WolfPose.Body, 0.12f);
                g.Set(WolfPose.FlUp, -0.55f).Set(WolfPose.FrUp, -0.55f).Set(WolfPose.FlLo, 0.35f).Set(WolfPose.FrLo, 0.35f);
                g.Set(WolfPose.Head, 0.02f).Set(WolfPose.Jaw, 0.45f + MathF.Sin(t * 30) * 0.12f);
                g.Set(WolfPose.EarL, -0.6f).Set(WolfPose.EarR, -0.6f);
                g.Set(WolfPose.Tail, 0.6f);
                rate = 20;
                break;
            case Look.Crouch:
                WolfPose.Crouch(g, t);
                rate = 16;
                break;
            case Look.Lunge:
                WolfPose.Lunge(g, MathF.Sin(still ? MathF.PI / 2 : _walk * 0.55f));
                rate = 30;
                break;
            case Look.Skid:
                WolfPose.Skid(g);
                rate = 20;
                break;
            case Look.Dazed:
                WolfPose.Dazed(g, t, false);
                break;
            case Look.Hurt:
                WolfPose.Dazed(g, t, true);
                g.Move(WolfPose.Body, y: 0.4f); // a flinch on its feet, not a sprawl
                rate = 30;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.6f);
        var look = Current();
        float flash = look == Look.Crouch ? MathF.Max(Flash, 0.3f + MathF.Sin(W.Time * 30) * 0.1f) : Flash;
        _rig.Draw(r, Matrix.CreateScale(Size) * Root(), flash);
        if (look != Look.Dazed) return;
        for (int i = 0; i < 3; i++)
        {
            // stars round its head
            float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
            r.Draw(Models.Cube, Matrix.CreateScale(0.09f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.4f, 0.75f, Pos.Y + MathF.Sin(a) * 0.4f), Pal.Gold, 0.4f, false);
        }
    }
}

/// <summary>
/// Flurry, the snow hares' youngest, lost in the woods east of the lodge. Once Pip has found her she
/// hops along behind him, keeping to the way he went; when a wolf comes near she freezes and hides
/// in the snow until it's gone. Brought to the lodge door, she's home.
/// </summary>
public sealed class Leveret : Entity
{
    public enum S { Lost, Follow, Hide, Home }
    public S State;
    private readonly Queue<Vector2> _trail = new();
    private Vector2 _lastCrumb, _homeSpot;
    private float _hop, _shiver;

    public const float Speed = 5.4f, KeepBack = 1.3f, WolfNear = 5.5f, WolfGone = 7f;

    public Leveret(Vector2 pos, bool home, Vector2 homeSpot)
    {
        Pos = pos;
        Radius = 0.25f;
        State = home ? S.Home : S.Lost;
        Facing = home ? 0 : 2.4f;
        _homeSpot = homeSpot;
    }

    public override bool CanInteract => true;

    public override void Interact()
    {
        Facing = AngleOf(W.Player.Pos - Pos);
        PlaySound("talk");
        var play = W.App.Play;
        switch (State)
        {
            case S.Lost:
                W.Save.Set(Lodge.LeveretStart);
                play.Say("Flurry", new[]
                {
                    "*sniff* I followed a snowflake. A really big one. And then I didn't know where I was.",
                    "And there are WOLVES. I can hear them. Are you going to the lodge? Can I come with you? I'll be ever so quiet.",
                }, () => { State = S.Follow; _trail.Clear(); _lastCrumb = W.Player.Pos; });
                break;
            case S.Follow:
            case S.Hide:
                play.Say("Flurry", new[] { "Is it much further? My paws are cold. The lodge has a big red door and a chimney that smokes." });
                break;
            default:
                play.Say("Flurry", Lodge.FlurryHomeLines(W));
                break;
        }
    }

    public override void Update(float dt)
    {
        var p = W.Player;
        _shiver = MathF.Max(0, _shiver - dt);
        switch (State)
        {
            case S.Lost:
                _shiver = 1;
                if (Vector2.Distance(p.Pos, Pos) < 2.5f) Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(AngleOf(p.Pos - Pos) - Facing) * MathF.Min(1, dt * 5));
                break;
            case S.Follow:
                if (WolfWithin(WolfNear))
                {
                    State = S.Hide;
                    PlaySound("land", 0.4f);
                    W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), Color.White, 8, 1.6f, 0.08f);
                    break;
                }
                Follow(dt);
                if (Vector2.Distance(Pos, Lodge.LodgeDoor) < 4f)
                {
                    State = S.Home;
                    W.Save.Set(Lodge.LeveretHome);
                    W.App.Audio.Play("secret");
                    W.App.Play.Toast("Flurry is home safe! Tell Juniper.");
                }
                break;
            case S.Hide:
                _shiver = 1;
                Crumb(p.Pos);
                if (!WolfWithin(WolfGone)) State = S.Follow;
                break;
            case S.Home:
                if (Vector2.Distance(Pos, _homeSpot) > 0.1f) HopTo(_homeSpot, dt, 3.5f);
                else if (Vector2.Distance(p.Pos, Pos) < 2.5f) Facing = AngleOf(p.Pos - Pos);
                break;
        }
    }

    private bool WolfWithin(float d) => W.All<SnowWolf>().Any(w => !w.Dead && Vector2.Distance(w.Pos, Pos) < d);

    /// <summary>Drops a crumb on the trail each time Pip has gone a little further.</summary>
    private void Crumb(Vector2 at)
    {
        if (Vector2.Distance(at, _lastCrumb) < 0.4f) return;
        _trail.Enqueue(at);
        _lastCrumb = at;
        while (_trail.Count > 400) _trail.Dequeue();
    }

    private void Follow(float dt)
    {
        var p = W.Player;
        if (p.State != Player.St.Hook && p.State != Player.St.Pulled) Crumb(p.Pos);
        if (Vector2.Distance(p.Pos, Pos) < KeepBack) { _trail.Clear(); _lastCrumb = p.Pos; return; }
        // along the way Pip went, crumb by crumb
        while (_trail.Count > 0 && Vector2.Distance(_trail.Peek(), Pos) < 0.25f) _trail.Dequeue();
        var target = _trail.Count > 0 ? _trail.Peek() : p.Pos;
        float far = Vector2.Distance(p.Pos, Pos);
        HopTo(target, dt, far > 4 ? Speed * 1.25f : Speed);
        // left far behind (Pip hooked across something): she finds her own way to him
        if (far > 14)
        {
            Pos = p.Pos - p.FacingDir * 1.2f;
            if (W.BoxBlocked(Pos, Radius, this)) Pos = p.Pos;
            _trail.Clear();
            _lastCrumb = p.Pos;
        }
    }

    private void HopTo(Vector2 target, float dt, float speed)
    {
        var to = target - Pos;
        float d = to.Length();
        if (d < 0.01f) return;
        var step = to / d * MathF.Min(d, speed * dt);
        var from = Pos;
        Pos += step; // she slips between things a hare can; the trail keeps her on Pip's way
        Facing = AngleOf(step);
        _hop += Vector2.Distance(from, Pos) * 3.2f;
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.25f);
        bool hiding = State is S.Hide;
        float hop = State is S.Follow or S.Home ? MathF.Abs(MathF.Sin(_hop)) * 0.28f : 0;
        float shiver = _shiver > 0 ? MathF.Sin(W.Time * 40) * 0.03f : 0;
        var squash = hiding ? Matrix.CreateScale(1.15f, 0.55f, 1.15f) : Matrix.Identity;
        r.Draw(Models.Flurry, squash * Matrix.CreateRotationY(Facing + shiver) * Matrix.CreateTranslation(Pos.X + shiver, hop, Pos.Y));
        if (hiding) r.Draw(Models.SnowDrift, Matrix.CreateScale(0.55f) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y + 0.05f));
    }
}

/// <summary>
/// The cable car up to the Upper Slopes. Its wind wheel froze the winter Shiverclaw woke, and the car hangs
/// stuck up the line; a bar is across the platform. A gust on the wheel (the Gale Fan) sets it turning: the
/// car comes gliding down into the station and the bar lifts. The car on the slopes' end just waits.
/// </summary>
public sealed class CableCar : Entity
{
    /// <summary>The flag set once the wheel turns (the pinwheel's own).</summary>
    public const string Flag = "pinwheel:" + Lodge.CableWheelId;
    private readonly Vector3 _station, _stuck;
    private readonly float _facing;
    private float _t;      // 0 = stuck up the line, 1 = in the station
    private bool _running;
    private readonly bool _top;

    /// <param name="mouth">The platform tile's centre, where the bar stands.</param>
    /// <param name="station">Where the car hangs in the station.</param>
    /// <param name="top">The car at the top: always in its station, never barred.</param>
    public CableCar(Vector2 mouth, Vector3 station, Vector3 stuck, float facing, bool top)
    {
        Pos = mouth;
        _station = station;
        _stuck = stuck;
        _facing = facing;
        _top = top;
        Radius = 0.5f;
        Facing = facing;
    }

    public bool Arrived => _t >= 1;

    public override void Added()
    {
        _running = _top || W.Save.Has(Flag);
        _t = _running ? 1 : 0;
        Solid = !Arrived;
    }

    /// <summary>The wheel turns: down comes the car.</summary>
    public void Start()
    {
        if (_running) return;
        _running = true;
        PlaySound("roll");
    }

    public override void Update(float dt)
    {
        if (!_running || Arrived) return;
        _t = MathF.Min(1, _t + dt / 3.2f);
        if (Arrived)
        {
            Solid = false;
            PlaySound("door");
            W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), Color.White, 10, 2f, 0.08f);
        }
    }

    public override void Draw(Renderer3D r)
    {
        float e = _t * _t * (3 - 2 * _t);
        var at = Vector3.Lerp(_stuck, _station, e);
        float sway = Arrived ? 0 : MathF.Sin(W.Time * (_running ? 6 : 1.3f)) * (_running ? 0.06f : 0.03f);
        r.Draw(Models.Gondola, Matrix.CreateRotationZ(sway) * Matrix.CreateRotationY(_facing) * Matrix.CreateTranslation(at));
        if (!Arrived) r.Draw(Models.PlatformBar, Matrix.CreateRotationY(_facing) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
    }
}

/// <summary>Wisps of steam (off a hot spring) or smoke (out of a chimney), drifting up.</summary>
public sealed class Steam : Entity
{
    private readonly float _height, _spread, _rate;
    private readonly Color _colour;
    private readonly Random _fx;

    public Steam(Vector2 pos, float height, float spread, float rate, Color colour)
    {
        Pos = pos;
        _height = height;
        _spread = spread;
        _rate = rate;
        _colour = colour;
        Radius = 0.01f;
        _fx = new Random((int)(pos.X * 31 + pos.Y * 17)); // its own: it mustn't touch the map's random sequence
    }

    public override void Update(float dt)
    {
        if (_fx.NextDouble() > _rate * dt) return;
        float ox = ((float)_fx.NextDouble() - 0.5f) * _spread, oz = ((float)_fx.NextDouble() - 0.5f) * _spread;
        W.Particles.Add(new Particle
        {
            Pos = new Vector3(Pos.X + ox, _height, Pos.Y + oz),
            Vel = new Vector3(0.25f + ((float)_fx.NextDouble() - 0.5f) * 0.3f, 0.9f + (float)_fx.NextDouble() * 0.5f, ((float)_fx.NextDouble() - 0.5f) * 0.3f),
            Color = _colour,
            Size = 0.07f + (float)_fx.NextDouble() * 0.06f,
            Life = 1.6f,
            MaxLife = 1.6f,
            Gravity = -0.2f,
        });
    }

    public override void Draw(Renderer3D r) { }
}
