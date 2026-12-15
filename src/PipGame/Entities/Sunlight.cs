using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A sun shutter high in a north wall of the Sunken Ruin's east wing: an arrow knocks its latch and the leaves
/// swing open, letting a slanting shaft of sunlight into the dark room, which falls in a pool on the floor.
/// Most swing shut again after a while; once their room is solved they stay open for good.
/// </summary>
public sealed class SunShutter : Entity
{
    public readonly string Id;
    /// <summary>Seconds it stays open; 0 = open for good once shot.</summary>
    public float CloseAfter;
    /// <summary>True once its room is solved: it opens (or stays open) for good.</summary>
    public Func<GameWorld, bool> HeldOpen;
    public bool Open;
    /// <summary>How many times an arrow has opened it (for the tests).</summary>
    public int Opened;
    private float _timer, _swing;
    private readonly float _wallZ;

    /// <summary>How far east (or west, if negative) the sun slants: where its pool lands, sideways of the window.</summary>
    public float Lean;
    public const float PoolRadius = 1.15f, PoolOut = 1.6f;
    /// <summary>The tint that keeps see-through sunlight golden rather than washed out.</summary>
    public static readonly Color Warm = new(255, 206, 120);

    /// <param name="wallFace">the middle of the window on the wall's south face (x, and the face's y)</param>
    public SunShutter(string id, Vector2 wallFace, float closeAfter)
    {
        Id = id;
        _wallZ = wallFace.Y;
        Pos = wallFace + new Vector2(0, 0.2f);
        CloseAfter = closeAfter;
        Radius = 0.5f;
        Solid = false;
    }

    /// <summary>The middle of the pool of light on the floor.</summary>
    public Vector2 PoolPos => new(Pos.X + Lean, _wallZ + PoolOut);
    /// <summary>How open it is, 0 to 1: how much light comes in.</summary>
    public float Shine => _swing;
    public bool InPool(Vector2 p, float extra = 0) => Open && _swing > 0.6f && Vector2.Distance(p, PoolPos) < PoolRadius + extra;
    public float TimeLeft => _timer;

    public override void Added()
    {
        if (HeldOpen?.Invoke(W) ?? false) { Open = true; _swing = 1; }
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (Open) return false;
        if (hit.Kind != HitKind.Arrow)
        {
            if (hit.Kind == HitKind.Sword) PlaySound("clink");
            return false;
        }
        OpenUp();
        return true;
    }

    public void OpenUp()
    {
        Open = true;
        Opened++;
        _timer = CloseAfter;
        PlaySound("door");
        W.Burst(new Vector3(Pos.X, 0.9f, _wallZ + 0.2f), Models.Sunlight, 10, 2f, 0.08f, true);
    }

    public override void Update(float dt)
    {
        // its room won (the hound beaten, say): every shutter there swings open for good
        if (!Open && (HeldOpen?.Invoke(W) ?? false)) { Open = true; PlaySound("door"); }
        _swing = MathHelper.Clamp(_swing + (Open ? dt * 3f : -dt * 4f), 0, 1);
        if (!Open || CloseAfter <= 0 || (HeldOpen?.Invoke(W) ?? false)) return;
        _timer -= dt;
        if (_timer <= 0)
        {
            Open = false;
            PlaySound("shut");
        }
    }

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, _wallZ);
        const float wide = 1.3f; // drawn a little wider than built, so it shows from the camera
        r.Draw(Models.ShutterFrame, Matrix.CreateScale(wide, 1, 1) * at);
        // the leaves swing out into the room; a creak of warning (a shiver) before they close
        bool held = HeldOpen?.Invoke(W) ?? false;
        float shiver = Open && !held && CloseAfter > 0 && _timer < 1.2f ? MathF.Sin(W.Time * 40) * 0.12f : 0;
        float a = _swing * 1.9f + shiver;
        r.Draw(Models.ShutterLeaf, Matrix.CreateScale(wide, 1, 1) * Matrix.CreateRotationY(-a) * Matrix.CreateTranslation(Pos.X - 0.31f * wide, 0, _wallZ));
        r.Draw(Models.ShutterLeaf, Matrix.CreateScale(-wide, 1, 1) * Matrix.CreateRotationY(a) * Matrix.CreateTranslation(Pos.X + 0.31f * wide, 0, _wallZ));
        if (_swing < 0.3f)
        {
            // shut, the sun shows round the leaves: a bright crack down the middle and along the sill
            var light0 = r.Light;
            r.Light = Vector3.One;
            float pulse = 0.55f + MathF.Sin(W.Time * 2.5f + Pos.X) * 0.15f;
            r.Draw(Models.Cube, Matrix.CreateScale(0.05f, 0.5f, 0.02f) * Matrix.CreateTranslation(Pos.X, 0.78f, _wallZ + 0.13f), Models.Sunlight, pulse, false);
            r.Draw(Models.Cube, Matrix.CreateScale(0.72f, 0.04f, 0.02f) * Matrix.CreateTranslation(Pos.X, 0.53f, _wallZ + 0.13f), Models.Sunlight, pulse, false);
            r.Light = light0;
        }
        if (_swing < 0.05f) return;
        // the shaft and its pool are sunlight: drawn at full strength whatever the room's light
        var light = r.Light;
        r.Light = Vector3.One;
        float glow = _swing * (0.85f + MathF.Sin(W.Time * 2.2f + Pos.X) * 0.15f);
        var slant = Matrix.Identity;
        slant.M31 = Lean / PoolOut; // sheared sideways as it comes down, so it meets its pool
        r.Draw(Models.LightShaft, slant * at, Warm, 0.1f, false, 0.26f * glow);
        var pool = PoolPos;
        r.Draw(Models.LightPool, Matrix.CreateScale(PoolRadius, 1, PoolRadius) * Matrix.CreateTranslation(pool.X, 0.015f, pool.Y), Warm, 0.12f, false, 0.38f * glow);
        r.Light = light;
    }
}

/// <summary>
/// A bronze mirror on a stone stand. Struck with the sword it turns a quarter round. When sunlight reaches it,
/// from a shutter's pool or another mirror's beam, it throws a beam straight out the way it faces.
/// </summary>
public sealed class SunMirror : Entity
{
    public readonly string Id;
    /// <summary>Which way it faces: 0 south, 1 east, 2 north, 3 west.</summary>
    public int Dir;
    /// <summary>Which way the light reaching it travels; the disc faces halfway between where it comes from and where it goes.</summary>
    public Vector2 In;
    /// <summary>Set each frame by the wing: sunlight reaches it, and how far its beam runs.</summary>
    public bool Lit;
    public float BeamLength;
    public int Turns;
    private float _shown;

    public SunMirror(string id, Vector2 pos, int dir, Vector2 lightIn)
    {
        Id = id;
        Pos = pos;
        Dir = dir;
        In = lightIn;
        _shown = DiscFacing;
        Solid = true;
        Radius = 0.42f;
    }

    public static Vector2 DirVec(int d) => d switch { 0 => Vector2.UnitY, 1 => Vector2.UnitX, 2 => -Vector2.UnitY, _ => -Vector2.UnitX };
    public static float FacingOf(int d) => AngleOf(DirVec(d));
    public Vector2 Out => DirVec(Dir);

    /// <summary>The disc's facing: between back towards the light and out along the beam (straight out if the light comes from behind).</summary>
    public float DiscFacing
    {
        get
        {
            var n = Out - In;
            return n.LengthSquared() < 0.01f ? AngleOf(Out) : AngleOf(n);
        }
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind != HitKind.Sword) return false;
        Dir = (Dir + 1) % 4;
        Turns++;
        PlaySound("switch");
        return true;
    }

    public override void Update(float dt)
    {
        // turn smoothly to the new heading
        _shown += MathHelper.WrapAngle(DiscFacing - _shown) * MathF.Min(1, dt * 12);
    }

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.Draw(Models.MirrorStand, Matrix.CreateRotationY(_shown) * at);
        r.Draw(Models.MirrorDisc, Matrix.CreateRotationY(_shown) * at, null, Lit ? 0.35f : 0);
        if (!Lit || BeamLength <= 0.1f) return;
        var light = r.Light;
        r.Light = Vector3.One;
        r.Draw(Models.SunBeam, Matrix.CreateScale(1, 1, BeamLength) * Matrix.CreateRotationY(FacingOf(Dir)) * Matrix.CreateTranslation(Pos.X, 0.86f, Pos.Y), SunShutter.Warm, 0.15f, false, 0.7f);
        r.Light = light;
    }
}

/// <summary>A sun crystal on its plinth: dull until a mirror's beam strikes it, then it blazes and opens the way.</summary>
public sealed class SunCrystal : Entity
{
    public readonly string Id;
    public bool Lit;
    public Action<GameWorld> OnLit;
    private float _glow;

    public SunCrystal(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Solid = true;
        Radius = 0.42f;
    }

    public override void Added()
    {
        if (W.Save.Has("sun:" + Id)) { Lit = true; _glow = 1; }
    }

    /// <summary>A beam has reached it.</summary>
    public void Strike()
    {
        if (Lit) return;
        Lit = true;
        W.Save.Set("sun:" + Id);
        PlaySound("secret");
        W.Burst(new Vector3(Pos.X, 1f, Pos.Y), Models.Sunlight, 16, 3f, 0.1f, true);
        OnLit?.Invoke(W);
    }

    public override void Update(float dt) => _glow = MathHelper.Clamp(_glow + (Lit ? dt * 2 : -dt), 0, 1);

    public override void Draw(Renderer3D r)
    {
        var light = r.Light;
        if (_glow > 0) r.Light = Vector3.Lerp(light, Vector3.One, _glow);
        r.Draw(Models.SunCrystal, Matrix.CreateRotationY(W.Time * 0.6f * _glow) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), Lit ? Color.White : new Color(170, 160, 150), _glow * (0.35f + MathF.Sin(W.Time * 3) * 0.1f));
        r.Light = light;
    }
}

/// <summary>
/// A shade: a hunched wisp of shadow that haunts the dark rooms of the ruin's east wing. In the dark a blade
/// passes through it and it only scatters for a moment; let the sun into its room and it shrieks and melts away.
/// It drifts over pits, as shadows do.
/// </summary>
public sealed class Shade : Enemy, IPosable
{
    public enum S { Drift, Lunge, Scatter, Melt }
    public S State = S.Drift;
    /// <summary>Times a blade passed through it in the dark (for the tests).</summary>
    public int Scatters;

    public const float LitEnough = 0.45f;

    private Vector2 _dir;
    private float _bob, _melt;
    private readonly Rig _rig = new(Models.ShadeRig);
    private static readonly int Body = Models.ShadeRig["body"], ArmL = Models.ShadeRig["armL"], ArmR = Models.ShadeRig["armR"], Tail = Models.ShadeRig["tail"];

    public Shade(Vector2 pos)
    {
        Pos = pos;
        Hp = 1;
        Radius = 0.36f;
        ContactDamage = 1;
        DropChance = 0.5f;
    }

    public override bool Flies => true;
    protected override float GustPush => 8f;

    public override void Added()
    {
        base.Added();
        _bob = (Pos.X * 0.9f + Pos.Y * 0.4f) % 5;
        T = 0.8f + (Pos.X * 0.3f + Pos.Y * 0.2f) % 1f;
    }

    /// <summary>The sun is in its room.</summary>
    private bool InLight() => W.RoomDark != null && W.RoomDark(W.Map.RoomOf(Pos)) < 1 - LitEnough;

    protected override bool Vulnerable(Hit hit) => InLight();

    protected override void OnDeflect(Hit hit)
    {
        // the blade passes through: it scatters into wisps and gathers again
        Scatters++;
        State = S.Scatter;
        T = 0.7f;
        ContactDamage = 0;
        var away = Pos - hit.From;
        if (away.LengthSquared() > 0.0001f) Knock = Vector2.Normalize(away) * 5f;
        W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Models.ShadeInk, 10, 2.5f, 0.1f);
    }

    protected override void Die()
    {
        if (State == S.Melt) { base.Die(); return; }
        State = S.Melt;
        T = 0.5f;
        ContactDamage = 0;
        Hp = 0;
    }

    public override void Update(float dt)
    {
        _bob += dt;
        Y = 0.12f + MathF.Sin(_bob * 2.4f) * 0.06f;
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Melt)
        {
            _melt += dt * 2;
            if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), Models.ShadeInk, 1, 1.4f, 0.1f);
            T -= dt;
            if (T <= 0) Die();
            Animate(dt);
            return;
        }
        // caught in the light: it melts away
        if (InLight())
        {
            State = S.Melt;
            T = 0.8f;
            ContactDamage = 0;
            PlaySound("burn", 0.6f);
            Animate(dt);
            return;
        }
        if (BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        bool sees = P.State != Player.St.Dead && W.InCurrentRoom(Pos);
        switch (State)
        {
            case S.Drift:
                if (sees && dist > 0.01f)
                {
                    // creep towards Pip, weaving a little
                    var side = new Vector2(-to.Y, to.X) / dist * MathF.Sin(_bob * 1.7f) * 0.5f;
                    W.Move(this, (to / dist + side) * 1.5f * dt);
                    TurnTowards(to, dt, 5);
                    if (T <= 0 && dist < 2.8f)
                    {
                        State = S.Lunge;
                        _dir = to / dist;
                        T = 0.45f;
                        PlaySound("growl", 0.5f);
                    }
                }
                break;
            case S.Lunge:
                W.Move(this, _dir * 6f * dt);
                if (T <= 0) { State = S.Drift; T = 1.4f + (float)W.Rng.NextDouble(); }
                break;
            case S.Scatter:
                if (T <= 0) { State = S.Drift; T = 1.0f; ContactDamage = 1; }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Idle, Creep, Lunge, Scatter, Melt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        return State switch
        {
            S.Lunge => Look.Lunge,
            S.Scatter => Look.Scatter,
            S.Melt => Look.Melt,
            _ => W.InCurrentRoom(Pos) ? Look.Creep : Look.Idle,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.5f : W.Time + Pos.X;
        var g = _rig.Target.Clear();
        float rate = 10;
        switch (Current())
        {
            case Look.Idle:
                g.Set(ArmL, 0.2f, 0, -0.3f).Set(ArmR, 0.2f, 0, 0.3f);
                g.Set(Tail, 0, MathF.Sin(t * 1.5f) * 0.4f);
                break;
            case Look.Creep:
                // hunched forward, claws reaching and curling in turn, the tail flicking
                g.Set(Body, 0.2f);
                g.Set(ArmL, -0.5f + MathF.Sin(t * 4) * 0.3f, 0.2f).Set(ArmR, -0.5f - MathF.Sin(t * 4) * 0.3f, -0.2f);
                g.Set(Tail, -0.2f, MathF.Sin(t * 3) * 0.6f);
                break;
            case Look.Lunge:
                g.Set(Body, 0.45f).Scale(Body, 0.9f, 0.9f, 1.25f);
                g.Set(ArmL, -1.3f, 0.3f).Set(ArmR, -1.3f, -0.3f);
                g.Set(Tail, -0.5f);
                rate = 20;
                break;
            case Look.Scatter:
                // blown apart into wisps for a moment
                g.Scale(Body, 1.35f, 0.6f, 1.35f).Set(Body, -0.2f);
                g.Move(ArmL, x: -0.25f).Move(ArmR, x: 0.25f).Set(ArmL, 0, 0, -1.2f).Set(ArmR, 0, 0, 1.2f);
                g.Move(Tail, z: -0.25f);
                rate = 24;
                break;
            case Look.Melt:
            {
                // shrinking into a puddle of shadow, arms flung up against the light
                float m = still ? 0.5f : MathHelper.Clamp(_melt, 0, 1);
                g.Scale(Body, 1 + m * 0.5f, 1 - m * 0.8f, 1 + m * 0.5f);
                g.Set(ArmL, -0.2f, 0, -1.5f).Set(ArmR, -0.2f, 0, 1.5f);
                g.Scale(ArmL, 1 - m * 0.7f).Scale(ArmR, 1 - m * 0.7f);
                rate = 16;
                break;
            }
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.45f);
        _rig.Draw(r, Matrix.CreateScale(1.1f) * Root(), State == S.Melt ? 0.5f : Flash);
        if (Current() == Look.Melt) return;
        // its eyes glow in the dark, so it can be seen coming
        var light = r.Light;
        r.Light = Vector3.One;
        foreach (float x in new[] { -0.08f, 0.08f })
            r.Draw(Models.Cube, Matrix.CreateScale(0.08f, 0.09f, 0.04f) * Matrix.CreateTranslation(x, 0.52f, 0.34f) * Root(), new Color(255, 230, 140), 0.7f, false);
        r.Light = light;
    }
}

/// <summary>
/// The stone hound, the ruin's east wing's mini-boss: living sandstone with a mossy ruff, asleep as a statue until
/// Pip comes in. Its hide turns every blow while it prowls, and it keeps out of the light. Lure it through a pool of
/// sunlight (it springs straight, and won't turn aside mid-leap) and it sets solid as a statue, open to the blade;
/// then it shakes itself free and charges at once. Built on the wolf rig, smaller, so it shares the wolves' poses.
/// </summary>
public sealed class StoneHound : Enemy, IBoss, IPosable
{
    public enum S { Dormant, Prowl, Crouch, Lunge, Skid, Stone, Shake, Dying }
    public S State = S.Dormant;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>Times the light has set it in stone (for the tests).</summary>
    public int Stoned;

    public const float Size = 0.72f, LungeSpeed = 9f, LungeTime = 0.6f;
    public float StoneTime => Phase2 ? 2.1f : 2.7f;

    private Vector2 _dir, _lastPos;
    private float _stride, _proof, _walk;
    private readonly Rig _rig = new(Models.HoundRig);

    public StoneHound(Vector2 pos)
    {
        Pos = pos;
        Hp = 6;
        Radius = 0.5f;
        ContactDamage = 1;
        DropChance = 0;
        Facing = 0;
        _lastPos = pos;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State == S.Dying;
    public string BossName => "STONE HOUND";
    public Color BarColour => new(214, 180, 110);
    public bool Phase2 => Hp <= 3;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public bool IsStone => State == S.Stone;
    protected override float GustPush => 0;
    public override bool Hittable => State is not (S.Dormant or S.Dying);

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Shake;
        T = 0.9f;
        PlaySound("growl");
        W.Shake(0.3f);
        OnAwake?.Invoke(W);
    }

    protected override bool Vulnerable(Hit hit) => State == S.Stone && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override void OnHurt(Hit hit) => Knock = Vector2.Zero; // a statue doesn't budge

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

    private bool InAnyPool(Vector2 p, float extra = 0) => W.All<SunShutter>().Any(s => s.InPool(p, extra));

    private void Freeze()
    {
        State = S.Stone;
        T = StoneTime;
        Stoned++;
        ContactDamage = 0;
        Knock = Vector2.Zero;
        PlaySound("slam");
        W.Shake(0.2f);
        W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), Models.Sunlight, 12, 2.5f, 0.1f, true);
    }

    public override void Update(float dt)
    {
        if (GalleryPose != null) { Animate(dt); return; }
        if (State == S.Dying)
        {
            T -= dt;
            if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), new Color(196, 178, 146), 2, 2, 0.12f);
            if (T <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.5f, Pos.Y));
                PlaySound("smash");
                OnDefeated?.Invoke(W);
            }
            Animate(dt);
            return;
        }
        if (State == S.Dormant) { Animate(dt); return; }
        if (State == S.Stone && HurtTime > 0) HurtTime -= dt;
        if (State is not (S.Stone or S.Lunge) && BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        _proof -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        // sunlight sets it solid: a pool of it under its paws, while the shutter's open
        if (State is (S.Prowl or S.Crouch or S.Lunge or S.Skid) && _proof <= 0 && InAnyPool(Pos, -0.2f))
        {
            Freeze();
            Animate(dt);
            return;
        }
        switch (State)
        {
            case S.Prowl:
            {
                // pad round towards Pip, keeping out of the light
                TurnTowards(to, dt, 6);
                var step = dist > 0.01f ? to / dist : Vector2.Zero;
                if (InAnyPool(Pos + step * 0.9f, 0.4f)) step = new Vector2(-step.Y, step.X) * (((int)(W.Time * 0.5f) & 1) == 0 ? 1 : -1);
                var start = Pos;
                if (dist > 2.2f) SteerMove(step, Phase2 ? 3.6f : 3f, dt);
                _walk = Vector2.Distance(start, Pos) > 0.001f ? 1 : 0;
                if (T <= 0 && dist < 6.5f)
                {
                    State = S.Crouch;
                    T = Phase2 ? 0.55f : 0.75f;
                    PlaySound("growl");
                }
                break;
            }
            case S.Crouch:
                TurnTowards(to, dt, 10);
                if (T <= 0) StartLunge();
                break;
            case S.Lunge:
            {
                if (BaseUpdate(dt)) break;
                var (bx, by) = W.Move(this, _dir * LungeSpeed * dt);
                _walk += dt * 24;
                if (W.Rng.NextDouble() < 0.4) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(196, 178, 146), 1, 1.4f, 0.08f);
                var p = P;
                if (Vector2.Distance(p.Pos, Pos) < Radius + p.Radius + 0.1f && p.State != Player.St.Dead && p.Y < 0.35f)
                {
                    var toMe = Pos - p.Pos;
                    bool blocked = p.Blocking && toMe.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toMe), p.FacingDir) > (W.Save.Wearing("guard") ? -0.2f : 0.4f);
                    if (blocked)
                    {
                        W.App.Audio.Play("block");
                        W.Burst(new Vector3(p.Pos.X, 0.5f, p.Pos.Y), Pal.Gold, 8, 3f, 0.07f, true);
                        Knock = -_dir * 6f;
                    }
                    else p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                    EndLunge();
                    break;
                }
                if (bx || by || T <= 0) EndLunge();
                break;
            }
            case S.Skid:
                if (T <= 0) { State = S.Prowl; T = 1.2f + (float)W.Rng.NextDouble() * 0.8f; }
                break;
            case S.Stone:
                if (W.Rng.NextDouble() < 0.05) W.Burst(new Vector3(Pos.X, 0.9f, Pos.Y), new Color(196, 178, 146), 1, 0.8f, 0.06f);
                if (T <= 0)
                {
                    // it cracks free, shakes off the dust, and charges
                    State = S.Shake;
                    T = 0.5f;
                    PlaySound("growl");
                    W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), new Color(196, 178, 146), 12, 3f, 0.1f);
                }
                break;
            case S.Shake:
                TurnTowards(to, dt, 10);
                if (T <= 0)
                {
                    _proof = 1.2f;
                    ContactDamage = 1;
                    if (dist < 7f) StartLunge();
                    else { State = S.Prowl; T = 0.8f; }
                }
                break;
        }
        Animate(dt);
    }

    private void StartLunge()
    {
        var to = ToPlayer;
        _dir = to.LengthSquared() > 0.01f ? Vector2.Normalize(to) : FacingDir;
        Facing = AngleOf(_dir);
        State = S.Lunge;
        T = LungeTime;
        ContactDamage = 0;
        PlaySound("roar", 0.5f);
    }

    private void EndLunge()
    {
        State = S.Skid;
        T = 0.5f;
        ContactDamage = 1;
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Prowl, Crouch, Lunge, Skid, Stone, Shake, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        return State switch
        {
            S.Dormant => Look.Asleep,
            S.Crouch => Look.Crouch,
            S.Lunge => Look.Lunge,
            S.Skid => Look.Skid,
            S.Stone => HurtTime > 0 ? Look.Hurt : Look.Stone,
            S.Shake => Look.Shake,
            S.Dying => Look.Dying,
            _ => Look.Prowl,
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
        var look = Current();
        switch (look)
        {
            case Look.Asleep:
                // a statue lying on its plinth, head on its paws
                WolfPose.Stand(g);
                g.Move(WolfPose.Body, y: -0.45f);
                g.Set(WolfPose.FlUp, -1.35f).Set(WolfPose.FrUp, -1.35f).Set(WolfPose.FlLo, 0.1f).Set(WolfPose.FrLo, 0.1f);
                g.Set(WolfPose.HlUp, -1.2f).Set(WolfPose.HrUp, -1.2f).Set(WolfPose.HlLo, 2.1f).Set(WolfPose.HrLo, 2.1f);
                g.Set(WolfPose.Head, 0.45f).Set(WolfPose.Tail, -0.4f, 0.6f);
                break;
            case Look.Prowl:
                if (_walk > 0 || still) WolfPose.Trot(g, ph, t);
                else
                {
                    WolfPose.Stand(g);
                    g.Set(WolfPose.Head, 0.05f).Set(WolfPose.Jaw, 0.12f + MathF.Sin(t * 6) * 0.05f).Set(WolfPose.Tail, 0.2f, MathF.Sin(t * 2) * 0.2f);
                }
                g.Set(WolfPose.EarL, -0.4f).Set(WolfPose.EarR, -0.4f); // ears back: it's hunting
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
            case Look.Stone:
            case Look.Hurt:
                // set solid mid-stride: no easing, just held where the light caught it (a blow only flashes it)
                if (still) { WolfPose.Stand(g); g.Set(WolfPose.FlUp, -0.5f).Set(WolfPose.HrUp, 0.3f).Set(WolfPose.Jaw, 0.4f); break; }
                _rig.Target.CopyFrom(_rig.Now);
                return;
            case Look.Shake:
                // shaking the dust off, nose to tail
                WolfPose.Stand(g);
                float sh = MathF.Sin(t * 38);
                g.Set(WolfPose.Body, 0, 0, sh * 0.12f).Set(WolfPose.Head, 0.1f, sh * 0.5f, sh * 0.3f).Set(WolfPose.Tail, 0.3f, -sh * 0.6f);
                g.Set(WolfPose.EarL, 0.2f, z: sh * 0.4f).Set(WolfPose.EarR, 0.2f, z: sh * 0.4f);
                rate = 30;
                break;
            case Look.Dying:
                WolfPose.Dazed(g, t, false);
                g.Move(WolfPose.Body, y: -0.1f);
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.55f);
        bool still = GalleryPose != null;
        var look = Current();
        // in stone (and asleep) it's grey and still; its eyes glow again as it wakes
        Color? tint = look is Look.Stone or Look.Hurt or Look.Asleep ? new Color(184, 188, 204) : look == Look.Dying ? new Color(220, 210, 196) : null;
        float flash = look == Look.Crouch ? MathF.Max(Flash, 0.3f + MathF.Sin(W.Time * 30) * 0.1f) : Flash;
        if (look is Look.Stone) flash = MathF.Max(flash, 0.18f); // pale as a statue
        float crumble = look == Look.Dying && !still ? (1 - MathHelper.Clamp(T / 1.6f, 0, 1)) * 0.3f : 0;
        _rig.Draw(r, Matrix.CreateScale(Size * (1 - crumble * 0.4f)) * Root(), flash, tint);
    }
}
