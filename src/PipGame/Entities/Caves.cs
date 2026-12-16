using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Gravelback, the great cave snail that guards Foxglove Cave's charm. It creeps after Pip with its soft head
/// out (a bump hurts). A blade, an arrow or the hookshot on it only makes it pull into its stony shell, which
/// nothing can harm, and a blast while it's out makes it flinch inside the same way. But a bomb that goes off
/// against the closed shell cracks it, and the jolt throws the snail half out, dazed, for two blows. Three
/// cracks and it's beaten. Once it's down to half, it stops now and then to spit globs of slime.
/// </summary>
public sealed class Gravelback : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Creep, Shut, Dazed, Spit, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>Times it has pulled into its shell, and the cracks in it so far (for the tests).</summary>
    public int Shuts, Cracks;

    public const float Size = 1.25f, ShutTime = 4.6f, DazedTime = 2.6f, CreepSpeed = 0.9f;
    public const int BlowsPerDaze = 2;
    private int _blows;
    private float _walk;

    public Gravelback(Vector2 pos)
    {
        Pos = pos;
        Hp = 6;
        Radius = 0.7f;
        ContactDamage = 0;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "GRAVELBACK";
    public Color BarColour => Phase2 ? new Color(196, 92, 168) : new Color(150, 170, 110);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool InShell => State == S.Shut;
    public bool Dazed => State == S.Dazed;
    protected override float GustPush => 0;

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Creep;
        T = 1.6f;
        PlaySound("growl", 0.6f);
        OnAwake?.Invoke(W);
    }

    /// <summary>Only while it's dazed, thrown half out of its cracked shell.</summary>
    protected override bool Vulnerable(Hit hit) => State == S.Dazed && _blows < BlowsPerDaze && hit.Kind is HitKind.Sword or HitKind.Arrow;

    public override bool TakeHit(Hit hit)
    {
        if (Dead || State is S.Dormant or S.Dying) return false;
        if (hit.Kind == HitKind.Explosion)
        {
            if (State == S.Shut) { Crack(); return true; }
            if (State is S.Creep or S.Spit) { Retract(); return true; } // it flinches inside at the flash
            return false;
        }
        return base.TakeHit(hit);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        if (State is S.Creep or S.Spit) Retract();
        return true;
    }

    /// <summary>A blow that glances off: if its head was out, in it goes.</summary>
    protected override void OnDeflect(Hit hit)
    {
        if (State is S.Creep or S.Spit) Retract();
    }

    private void Retract()
    {
        State = S.Shut;
        T = Phase2 ? ShutTime * 0.8f : ShutTime;
        ContactDamage = 0;
        Knock = Vector2.Zero;
        Shuts++;
        PlaySound("roll", 0.7f);
        W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), Models.SnailSkin, 5, 1.5f, 0.06f);
    }

    /// <summary>A bomb against the closed shell: it splits, and the jolt throws the snail half out, dazed.</summary>
    private void Crack()
    {
        Cracks++;
        State = S.Dazed;
        T = DazedTime;
        _blows = 0;
        ContactDamage = 0;
        Knock = Vector2.Zero;
        Flash = 0.6f;
        PlaySound("smash");
        W.Burst(new Vector3(Pos.X, 0.9f, Pos.Y), Models.SnailShell, 16, 3.5f, 0.12f);
        W.Burst(new Vector3(Pos.X, 1.4f, Pos.Y), Models.FoxgloveLight, 6, 2f, 0.06f);
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        if (++_blows >= BlowsPerDaze && State == S.Dazed) T = MathF.Min(T, 0.4f);
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 1.8f;
        Hp = 0;
        ContactDamage = 0;
        PlaySound("growl");
    }

    public override void Update(float dt)
    {
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.5f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        if (State == S.Dormant) { Animate(dt); return; }
        if (State == S.Shut) { Knock = Vector2.Zero; if (HurtTime > 0) HurtTime -= dt; }
        else if (BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        switch (State)
        {
            case S.Creep:
            {
                ContactDamage = 1;
                var to = ToPlayer;
                TurnTowards(to, dt, 2.5f);
                if (to.Length() > 1.2f) { SteerMove(to, Phase2 ? CreepSpeed * 1.35f : CreepSpeed, dt); _walk += dt * 5; }
                if (Phase2 && T <= 0 && to.Length() is > 2.2f and < 7f)
                {
                    State = S.Spit;
                    T = 0.7f;
                    PlaySound("draw", 0.6f);
                }
                break;
            }
            case S.Spit:
                TurnTowards(ToPlayer, dt, 6);
                if (T <= 0)
                {
                    var dir = ToPlayer.LengthSquared() > 0.01f ? Vector2.Normalize(ToPlayer) : FacingDir;
                    foreach (float a in new[] { -0.35f, 0f, 0.35f })
                    {
                        var d = Vector2.Transform(dir, Matrix.CreateRotationZ(a));
                        W.Add(new EnemyShot(this, d, 5.5f, EnemyShot.Kind.Goo, 1) { Pos = Pos + d * 0.9f });
                    }
                    PlaySound("throw");
                    State = S.Creep;
                    T = 2.8f;
                }
                break;
            case S.Shut:
                if (T <= 0)
                {
                    // out it peeps again
                    State = S.Creep;
                    T = Phase2 ? 1.2f : 2f;
                    PlaySound("land", 0.5f);
                }
                break;
            case S.Dazed:
                if (W.Rng.NextDouble() < 0.1) W.Burst(new Vector3(Pos.X, 1.6f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0)
                {
                    // it gathers itself back into what's left of its shell for a moment
                    State = S.Shut;
                    T = 1.2f;
                    PlaySound("roll", 0.6f);
                }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Creep, Shut, Dazed, Spit, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private readonly Rig _rig = new(Models.SnailRig);
    private static readonly int Foot = Models.SnailRig["foot"], Shell = Models.SnailRig["shell"], Head = Models.SnailRig["head"],
        StalkL = Models.SnailRig["stalkL"], StalkR = Models.SnailRig["stalkR"], Crack1 = Models.SnailRig["crack1"], Crack2 = Models.SnailRig["crack2"];

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0 && State == S.Dazed) return Look.Hurt;
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Creep => Look.Creep,
            S.Shut => Look.Shut,
            S.Dazed => Look.Dazed,
            S.Spit => Look.Spit,
            _ => Look.Dying,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float w = still ? 0.8f : _walk, t = still ? 0.5f : W.Time + Pos.X;
        var look = Current();
        var g = _rig.Target.Clear();
        float rate = 10;
        // the cracks it has so far (the gallery shows the first in the dazed poses)
        int cracks = still ? (look is Look.Dazed or Look.Hurt or Look.Dying ? 1 : 0) : Cracks;
        g.Scale(Crack1, cracks >= 1 ? 1 : 0).Scale(Crack2, cracks >= 2 ? 1 : 0);
        switch (look)
        {
            case Look.Asleep:
                // all tucked in, its head barely showing
                g.Scale(Head, 0.35f).Move(Head, 0, -0.05f, -0.45f).Scale(Foot, 1.0f, 0.8f, 0.8f);
                rate = 5;
                break;
            case Look.Creep:
            {
                // a ripple down the foot as it glides, the shell rocking, eye stalks swaying
                float ripple = MathF.Sin(w * 3);
                g.Scale(Foot, 1 - ripple * 0.03f, 1, 1 + ripple * 0.05f).Set(Shell, ripple * 0.03f, 0, MathF.Sin(w * 1.5f) * 0.04f);
                g.Set(Head, MathF.Sin(t * 1.7f) * 0.06f, MathF.Sin(t * 1.1f) * 0.12f);
                g.Set(StalkL, -0.15f + MathF.Sin(t * 2.3f) * 0.15f, 0, -0.15f).Set(StalkR, -0.15f + MathF.Sin(t * 2.0f + 1) * 0.15f, 0, 0.15f);
                break;
            }
            case Look.Shut:
                // head and foot drawn right in under the shell, which settles onto the floor
                g.Scale(Head, 0.05f).Move(Head, 0, -0.1f, -0.6f).Scale(Foot, 0.6f, 0.5f, 0.42f).Move(Shell, 0, -0.12f, 0);
                rate = 18;
                break;
            case Look.Dazed:
            {
                // thrown half out of its cracked shell, head lolling, eye stalks drooping and crossed
                float sway = MathF.Sin(t * 3.2f);
                g.Set(Head, 0.35f, sway * 0.3f, sway * 0.2f).Move(Head, 0, -0.05f, 0.1f).Set(Shell, -0.12f, 0, sway * 0.06f);
                g.Set(StalkL, 0.9f, 0, 0.5f).Set(StalkR, 0.9f, 0, -0.5f).Scale(Foot, 1.05f, 0.9f, 1.05f);
                rate = 12;
                break;
            }
            case Look.Spit:
                // reared back, head up, mouth to Pip
                g.Set(Head, -0.45f).Move(Head, 0, 0.12f, 0).Set(Shell, 0.12f).Set(StalkL, -0.4f, 0, -0.3f).Set(StalkR, -0.4f, 0, 0.3f).Scale(Foot, 1, 1.1f, 0.95f);
                rate = 14;
                break;
            case Look.Hurt:
                g.Set(Head, 0.5f, 0, 0.3f).Move(Head, 0, -0.08f, -0.1f).Set(Shell, -0.2f, 0, 0.1f).Set(StalkL, 1.2f, 0, 0.6f).Set(StalkR, 1.2f, 0, -0.6f);
                rate = 28;
                break;
            case Look.Dying:
                // the shell rolls over onto its side, the snail limp beside it
                g.Set(Shell, 0, 0, 1.2f).Move(Shell, 0.3f, -0.05f, 0).Set(Head, 0.6f).Move(Head, 0, -0.12f, 0).Set(StalkL, 1.4f).Set(StalkR, 1.4f).Scale(Foot, 1.1f, 0.6f, 1);
                rate = 4;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.95f);
        var root = Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        _rig.Draw(r, Matrix.CreateScale(Size) * root, Flash);
    }
}
