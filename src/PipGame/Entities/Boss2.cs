using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Shiverclaw, the frost crab of the Glacier Temple. Its crystal shell shrugs off swords and arrows.
/// When it rears up, the iron ring under its shell is exposed: hookshot the ring to yank it onto
/// its back, then strike its soft belly. At half health it scuttles faster and shakes icicles loose.
/// </summary>
public sealed class Crab : Enemy, IBoss
{
    public enum S { Dormant, Emerge, Scuttle, Snap, Spray, Rear, Flipped, Recover, Dying }
    public S State = S.Dormant;
    private float _rise;
    private float _rear;     // 0..1 how far it's reared up
    private float _flip;     // 0..1 how far it's on its back
    private float _claw;     // claw open amount
    private float _walk;
    private bool _phase2;
    private int _hitsThisFlip;
    private int _cycle;
    private float _icicleTimer = 3f;
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public Crab(Vector2 pos)
    {
        Pos = pos;
        Hp = 8;
        Radius = 1.25f;
        ContactDamage = 2;
        DropChance = 0;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "SHIVERCLAW";
    public Color BarColour => _phase2 ? new Color(120, 200, 255) : new Color(80, 150, 240);
    public bool Phase2 => _phase2;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public override bool Hittable => State is not (S.Dormant or S.Emerge or S.Dying);

    protected override bool OnHooked(Hit hit)
    {
        var from = hit.From - Pos;
        if (State == S.Rear && from.LengthSquared() > 0.001f && Vector2.Dot(Vector2.Normalize(from), FacingDir) > 0.2f)
        {
            State = S.Flipped;
            T = _phase2 ? 3.2f : 3.8f;
            _hitsThisFlip = 0;
            ContactDamage = 0;
            PlaySound("bosshurt");
            W.Shake(0.45f);
            W.Burst(new Vector3(Pos.X, 1f, Pos.Y), new Color(200, 235, 255), 18, 4, 0.12f, true);
            // the yank drags it a little towards Pip
            Knock = Vector2.Normalize(from) * 4f;
            return true;
        }
        PlaySound("clink");
        W.Burst(new Vector3(Pos.X, 0.7f, Pos.Y), Color.White, 4, 2, 0.06f, true);
        return true;
    }

    protected override bool Vulnerable(Hit hit) => State == S.Flipped && hit.Kind == HitKind.Sword;

    protected override void OnDeflect(Hit hit)
    {
        if (hit.Source is Player p)
        {
            var away = p.Pos - Pos;
            if (away.LengthSquared() > 0.001f) W.Move(p, Vector2.Normalize(away) * 0.5f);
        }
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        HurtTime = 0.1f;
        _hitsThisFlip++;
        if (Hp <= MaxHp / 2 && !_phase2 && Hp > 0)
        {
            _phase2 = true;
            State = S.Recover;
            T = 1.0f;
            ContactDamage = 2;
            PlaySound("roar");
            W.Shake(0.6f);
        }
        else if (_hitsThisFlip >= 3 && Hp > 0)
        {
            State = S.Recover;
            T = 0.9f;
            ContactDamage = 2;
        }
    }

    protected override void Die()
    {
        State = S.Dying;
        T = 2.4f;
        Hp = 0;
        ContactDamage = 0;
        PlaySound("roar");
        W.App.Audio.StopMusic();
        foreach (var e in W.All<Enemy>())
            if (e != this && W.InCurrentRoom(e.Pos)) e.Dead = true;
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Emerge;
        T = 2.2f;
        PlaySound("rumble");
        OnAwake?.Invoke(W);
    }

    public override void Update(float dt)
    {
        T -= dt;
        if (State == S.Dormant) return;
        if (State == S.Dying)
        {
            W.Shake(0.2f);
            if (W.Rng.NextDouble() < 0.3)
            {
                var at = new Vector3(Pos.X + (float)W.Rng.NextDouble() * 2.4f - 1.2f, 0.4f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() * 2.4f - 1.2f);
                W.Burst(at, W.Rng.NextDouble() < 0.5 ? new Color(160, 220, 255) : Color.White, 6, 3, 0.14f, true);
                if (W.Rng.NextDouble() < 0.3) PlaySound("smash");
            }
            if (T <= 0)
            {
                Dead = true;
                Defeated = true;
                W.Poof(new Vector3(Pos.X, 0.8f, Pos.Y));
                W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), new Color(170, 225, 255), 30, 5, 0.22f, true);
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }

        BaseUpdate(dt);
        float spd = _phase2 ? 1.45f : 1f;
        _rear = MathHelper.Lerp(_rear, State == S.Rear ? 1 : 0, MathF.Min(1, dt * 7));
        _flip = MathHelper.Lerp(_flip, State == S.Flipped ? 1 : 0, MathF.Min(1, dt * 8));
        _claw = MathHelper.Lerp(_claw, State is S.Snap && T > 0.35f ? 1 : State == S.Spray ? 0.6f : 0, MathF.Min(1, dt * 12));

        if (_phase2 && State is not (S.Flipped or S.Emerge))
        {
            _icicleTimer -= dt;
            if (_icicleTimer <= 0)
            {
                _icicleTimer = 2.6f;
                for (int i = 0; i < 3; i++)
                {
                    var off = i == 0 ? Vector2.Zero : RandomDir() * (1.5f + (float)W.Rng.NextDouble() * 2);
                    var spot = P.Pos + off;
                    var room = W.Map.RoomRect(W.CurrentRoom);
                    spot.X = MathHelper.Clamp(spot.X, room.Left + 1.5f, room.Right - 1.5f);
                    spot.Y = MathHelper.Clamp(spot.Y, room.Top + 1.5f, room.Bottom - 1.5f);
                    W.Add(new Icicle(spot));
                }
            }
        }

        switch (State)
        {
            case S.Emerge:
                _rise = MathF.Min(1, _rise + dt / 2f);
                W.Shake(0.1f);
                if (T <= 0)
                {
                    _rise = 1;
                    State = S.Scuttle;
                    T = 2.2f;
                    PlaySound("roar");
                    W.App.Audio.PlayMusic("boss");
                }
                break;
            case S.Scuttle:
            {
                TurnTowards(ToPlayer, dt, 3f * spd);
                // sidestep to line up with Pip, crab-style
                var side = new Vector2(FacingDir.Y, -FacingDir.X);
                float lateral = Vector2.Dot(ToPlayer, side);
                var move = side * MathF.Sign(lateral) * MathF.Min(1, MathF.Abs(lateral)) * 2.6f * spd;
                if (DistToPlayer > 3.2f) move += FacingDir * 1.2f * spd;
                W.Move(this, move * dt);
                _walk += dt * 10 * spd;
                if ((int)(_walk / 2.5f) != (int)((_walk - dt * 10 * spd) / 2.5f)) PlaySound("tick", 0.6f);
                if (T <= 0 || DistToPlayer < 2.6f)
                {
                    _cycle++;
                    if (DistToPlayer < 2.8f) { State = S.Snap; T = 0.85f; PlaySound("growl"); }
                    else if (_cycle % 2 == 0) { State = S.Rear; T = _phase2 ? 1.4f : 2.0f; PlaySound("eyeopen"); }
                    else { State = S.Spray; T = 0.7f; }
                }
                break;
            }
            case S.Snap:
                TurnTowards(ToPlayer, dt, 2);
                if (T <= 0.35f && T + dt > 0.35f)
                {
                    PlaySound("slam");
                    W.Shake(0.25f);
                    var hit = Pos + FacingDir * 1.7f;
                    W.Burst(new Vector3(hit.X, 0.3f, hit.Y), Color.White, 10, 3, 0.1f);
                    if (Vector2.Distance(P.Pos, hit) < 1.5f)
                        P.TakeHit(new Hit { Damage = 2, Kind = HitKind.Contact, From = Pos, Source = this });
                }
                if (T <= 0) { State = S.Rear; T = _phase2 ? 1.2f : 1.6f; PlaySound("eyeopen"); }
                break;
            case S.Spray:
                TurnTowards(ToPlayer, dt, 4);
                if (T <= 0)
                {
                    int n = _phase2 ? 7 : 5;
                    float baseA = AngleOf(ToPlayer);
                    for (int i = 0; i < n; i++)
                    {
                        float a = baseA + (i - (n - 1) / 2f) * 0.28f;
                        var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));
                        W.Add(new EnemyShot(this, dir, 6.5f, EnemyShot.Kind.IceShard, 1) { Pos = Pos + dir * 1.3f });
                    }
                    PlaySound("shard");
                    State = S.Scuttle;
                    T = 1.6f;
                }
                break;
            case S.Rear:
                TurnTowards(ToPlayer, dt, 1.5f);
                if (T <= 0) { State = S.Scuttle; T = 2.0f + (float)W.Rng.NextDouble(); }
                break;
            case S.Flipped:
                if (T <= 0) { State = S.Recover; T = 0.8f; ContactDamage = 2; }
                break;
            case S.Recover:
                if (T <= 0) { State = S.Scuttle; T = 1.6f; }
                break;
        }
    }

    /// <summary>
    /// Where leg i (0 front to 2 back) on side sx (-1 left, 1 right) sits, relative to the body: walking,
    /// or kicking in the air when flipped. The leg mesh reaches out along +X, so the left legs are mirrored
    /// (as the left claw is); without that they pointed back into the shell and only one side showed.
    /// </summary>
    public Matrix LegMatrix(int i, float sx, bool flipped)
    {
        var mirror = Matrix.CreateScale(sx, 1, 1);
        if (flipped)
            return mirror * Matrix.CreateRotationZ(sx * (2.4f + MathF.Sin((W?.Time ?? 0) * 14 + i) * 0.3f)) * Matrix.CreateTranslation(sx * 0.7f, 0.55f, -0.4f + i * 0.4f);
        float legSwing = MathF.Sin(_walk) * 0.35f;
        float sw = (i % 2 == 0 ? legSwing : -legSwing) * sx;
        return mirror * Matrix.CreateRotationY(sw) * Matrix.CreateRotationZ(sx * 0.5f) * Matrix.CreateTranslation(sx * 0.95f, 0.35f, -0.5f + i * 0.4f);
    }

    public override void Draw(Renderer3D r)
    {
        if (State == S.Dormant) return;
        float sink = (1 - _rise) * -1.8f;
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 1.6f * _rise + 0.01f);
        float flash = Flash;
        if (State == S.Dying) flash = (int)(T * 12) % 2 == 0 ? 0.8f : 0;
        float glowRing = State == S.Rear ? 0.25f + MathF.Sin(W.Time * 14) * 0.2f : 0;

        if (_flip > 0.5f)
        {
            float wob = MathF.Sin(W.Time * 9) * 0.06f;
            var froot = Matrix.CreateRotationZ(wob) * Matrix.CreateTranslation(0, sink, 0) * Root(1.1f);
            r.Draw(Models.CrabFlipped, froot, flash: flash);
            for (int i = 0; i < 3; i++)
                foreach (var sx in new[] { -1f, 1f })
                    r.Draw(Models.CrabLeg, LegMatrix(i, sx, true) * froot, flash: flash);
            return;
        }

        var root = Matrix.CreateTranslation(0, 0, 0.9f) * Matrix.CreateRotationX(-_rear * 0.75f) * Matrix.CreateTranslation(0, sink + _rear * 0.2f, -0.9f) * Root(1.1f);
        r.Draw(Models.CrabBody, root, flash: flash);
        r.Draw(Models.CrabRing, Matrix.CreateTranslation(0, 0.28f, 1.02f) * root, flash: MathF.Max(flash, glowRing));
        for (int i = 0; i < 3; i++)
            foreach (var sx in new[] { -1f, 1f })
                r.Draw(Models.CrabLeg, LegMatrix(i, sx, false) * root, flash: flash);
        // claws
        foreach (var sx in new[] { -1f, 1f })
        {
            float open = _claw * 0.6f;
            var cm = Matrix.CreateRotationY(-sx * (0.3f + open)) * Matrix.CreateTranslation(sx * 0.95f, 0.5f, 0.95f) * root;
            r.Draw(Models.CrabClaw, sx < 0 ? Matrix.CreateScale(-1, 1, 1) * cm : cm, flash: flash);
        }
    }
}
