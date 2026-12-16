using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// What the Vault of Seasons' four wing guardians share: they sleep until Pip comes into the stone
/// room, wake with a banner, show the boss bar, and break apart slowly when beaten. Each is beaten
/// with the items its wing is built around, and none can be harmed while asleep.
/// </summary>
public abstract class Guardian : Enemy, IBoss
{
    private bool _asleep = true, _dying;
    private float _dieT;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }

    public abstract string BossName { get; }
    public abstract Color BarColour { get; }
    /// <summary>The colour of the bits it breaks into.</summary>
    protected abstract Color Dust { get; }

    public bool Awake => !_asleep;
    public bool Dying => _dying;
    public bool Phase2 => Hp <= MaxHp / 2;
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public override bool Hittable => !_asleep && !_dying;
    protected override float GustPush => 0;

    protected Guardian(Vector2 pos, int hp)
    {
        Pos = pos;
        Hp = hp;
        DropChance = 0;
        Facing = 0;
    }

    public void Wake()
    {
        if (!_asleep) return;
        _asleep = false;
        PlaySound("growl");
        OnWake();
        OnAwake?.Invoke(W);
    }

    protected virtual void OnWake() { }

    protected override void Die()
    {
        _dying = true;
        _dieT = 1.4f;
        Hp = 0;
        Stun = 0;
        PlaySound("roar");
    }

    public override void Update(float dt)
    {
        if (_dying)
        {
            _dieT -= dt;
            if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.7f, Pos.Y), Dust, 2, 2, 0.12f);
            if (_dieT <= 0)
            {
                Dead = true;
                W.Poof(new Vector3(Pos.X, 0.5f, Pos.Y));
                PlaySound("enemydie");
                OnDefeated?.Invoke(W);
            }
            return;
        }
        if (_asleep) return;
        Think(dt);
    }

    protected abstract void Think(float dt);

    /// <summary>Gold stars circling its head while it's dazed.</summary>
    protected void Stars(Renderer3D r, float height)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
            r.Draw(Models.Cube, Matrix.CreateScale(0.12f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.6f, height, Pos.Y + MathF.Sin(a) * 0.6f), Pal.Gold, 0.4f, false);
        }
    }
}

/// <summary>
/// Thornroot, the spring wing's guardian: a great thorny bud rooted in the middle of the room. It
/// slams its roots down and sends a ring rolling through the floor (jump it with the feather), then
/// opens to show its glowing heart for a moment: an arrow there makes it snap shut and hurts it.
/// At half health it slams twice and stays open for less time.
/// </summary>
public sealed class Thornroot : Guardian
{
    public enum S { Shut, Slam, Open, Recoil }
    public S State = S.Shut;
    private int _slams;
    private float _open; // 0 shut .. 1 open, for drawing
    private int _arrowSpot;

    public Thornroot(Vector2 pos) : base(pos, 6)
    {
        Radius = 1.0f;
        Solid = true;
        ContactDamage = 2;
    }

    public override string BossName => "THORNROOT";
    public override Color BarColour => Phase2 ? new Color(230, 120, 160) : new Color(130, 200, 100);
    protected override Color Dust => new(150, 226, 120);
    public bool IsOpen => State == S.Open;

    protected override void OnWake() => T = 1.2f;

    protected override bool Vulnerable(Hit hit) => State == S.Open && hit.Kind == HitKind.Arrow;

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero; // rooted
        State = S.Recoil;
        T = 1.0f;
        PlaySound("roar");
        // never leave Pip without arrows to answer it with
        if (W.Save.Arrows < 5)
        {
            var spots = new[] { new Vector2(-5, 3), new Vector2(5, 3), new Vector2(-5, -3), new Vector2(5, -3) };
            W.Add(new Pickup(ItemKind.Arrows, Pos + spots[_arrowSpot++ % spots.Length]));
        }
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Think(float dt)
    {
        BaseUpdate(dt);
        Knock = Vector2.Zero;
        T -= dt;
        TurnTowards(ToPlayer, dt, 2);
        _open = MathHelper.Clamp(_open + (State == S.Open ? dt * 5 : -dt * 6), 0, 1);
        switch (State)
        {
            case S.Shut:
            case S.Recoil:
                if (T <= 0)
                {
                    State = S.Slam;
                    _slams = Phase2 ? 2 : 1;
                    T = 0.7f;
                    PlaySound("growl");
                }
                break;
            case S.Slam:
                if (T <= 0)
                {
                    W.Add(new Shockwave(Pos, Phase2 ? 5.2f : 4.4f));
                    PlaySound("slam");
                    W.Shake(0.3f);
                    W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), new Color(120, 90, 60), 16, 3.5f, 0.14f);
                    if (--_slams > 0) T = 0.9f;
                    else
                    {
                        State = S.Open;
                        T = 2.4f + (Phase2 ? 1.6f : 2.2f); // the ring rolls past first, then it opens
                    }
                }
                break;
            case S.Open:
                if (T <= 0)
                {
                    State = S.Shut;
                    T = 1.4f;
                }
                break;
        }
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 1.2f);
        float sway = MathF.Sin(W.Time * 1.6f) * 0.05f + (State == S.Slam ? MathF.Sin(W.Time * 30) * 0.06f : 0);
        var root = Matrix.CreateRotationZ(sway) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.Draw(Models.ThornrootBase, root, flash: Flash);
        // the bud's petals fold open to show the heart
        for (int i = 0; i < 5; i++)
        {
            float a = i * MathHelper.TwoPi / 5;
            var petal = Matrix.CreateRotationX(-0.15f - _open * 1.05f) * Matrix.CreateTranslation(0, 1.25f, 0) * Matrix.CreateRotationY(a);
            r.Draw(Models.ThornrootPetal, petal * root, flash: Flash);
        }
        if (_open > 0.05f)
            r.Draw(Models.ThornrootHeart, Matrix.CreateScale(_open) * Matrix.CreateTranslation(0, 1.45f, 0) * root, flash: 0.3f + MathF.Sin(W.Time * 8) * 0.15f + Flash);
    }
}

/// <summary>
/// Slagwyrm, the summer wing's guardian: a great worm of cooling slag. It burrows under the floor
/// towards Pip, rears up out of the ground and spits fire. Its slag hide turns every blade, but it
/// swallows any bomb left in front of it, and a bomb going off in it (or beside it) knocks it flat
/// and cracks its hide open for the sword. At half health it spits three at a time and rises faster.
/// </summary>
public sealed class Slagwyrm : Guardian
{
    public enum S { Burrow, Rise, Reared, Gulp, Dazed, Dive }
    public S State = S.Burrow;
    private int _spits, _dazeHits;
    private float _rise; // 0 under the floor .. 1 reared up

    public Slagwyrm(Vector2 pos) : base(pos, 6)
    {
        Radius = 0.7f;
        ContactDamage = 0;
    }

    public override string BossName => "SLAGWYRM";
    public override Color BarColour => Phase2 ? new Color(255, 120, 60) : new Color(220, 160, 70);
    protected override Color Dust => new(255, 150, 70);
    public override bool Hittable => base.Hittable && State != S.Burrow && State != S.Dive;
    public bool IsDazed => State == S.Dazed;
    public bool IsReared => State == S.Reared;

    protected override void OnWake()
    {
        State = S.Rise;
        T = 0.9f;
    }

    protected override bool Vulnerable(Hit hit)
    {
        if (State == S.Dazed) return hit.Kind is HitKind.Sword or HitKind.Arrow;
        if (hit.Kind == HitKind.Explosion && State is S.Reared or S.Rise or S.Gulp) Daze();
        return false;
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        if (++_dazeHits >= 2 && Hp > 0) Dive();
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    private void Daze()
    {
        State = S.Dazed;
        T = 3.5f;
        _dazeHits = 0;
        ContactDamage = 0;
        PlaySound("bonk");
        W.Shake(0.35f);
        W.Burst(new Vector3(Pos.X, 0.9f, Pos.Y), new Color(255, 200, 120), 16, 3.5f, 0.12f, true);
    }

    private void Dive()
    {
        State = S.Dive;
        T = 0.6f;
        ContactDamage = 0;
    }

    protected override void Think(float dt)
    {
        BaseUpdate(dt);
        Knock = Vector2.Zero;
        T -= dt;
        var room = W.Map.RoomOf(Pos);
        switch (State)
        {
            case S.Burrow:
            {
                _rise = 0;
                // a trail of embers through the floor, heading for Pip
                var to = ToPlayer;
                if (to.Length() > 2.2f) Pos += Vector2.Normalize(to) * (Phase2 ? 4.2f : 3.4f) * dt;
                Pos = Vector2.Clamp(Pos, new Vector2(room.X * Map.RoomW + 2.5f, room.Y * Map.RoomH + 2.5f), new Vector2(room.X * Map.RoomW + 13.5f, room.Y * Map.RoomH + 9.5f));
                if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X, 0.05f, Pos.Y), new Color(255, 140, 60), 1, 1.5f, 0.1f);
                if (T <= 0)
                {
                    State = S.Rise;
                    T = Phase2 ? 0.6f : 0.85f;
                    PlaySound("rumble");
                }
                break;
            }
            case S.Rise:
                _rise = MathHelper.Clamp(1 - T / 0.6f, 0, 1);
                TurnTowards(ToPlayer, dt, 6);
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(120, 90, 80), 2, 2.5f, 0.12f);
                if (T <= 0)
                {
                    State = S.Reared;
                    T = Phase2 ? 3.4f : 4.2f;
                    _spits = 2;
                    ContactDamage = 2;
                    W.Shake(0.2f);
                }
                break;
            case S.Reared:
                _rise = 1;
                TurnTowards(ToPlayer, dt, 3);
                // it gulps down any bomb left in front of it
                foreach (var b in W.All<Bomb>())
                    if (!b.Dead && Vector2.Distance(b.Pos, Pos) < 1.5f)
                    {
                        b.Dead = true;
                        State = S.Gulp;
                        T = 0.7f;
                        PlaySound("fuse");
                        return;
                    }
                if (_spits > 0 && T < (Phase2 ? 2.8f : 3.4f) - (2 - _spits) * 1.2f)
                {
                    _spits--;
                    var aim = Vector2.Normalize(ToPlayer + new Vector2(0.001f, 0));
                    foreach (float off in Phase2 ? new[] { -0.35f, 0f, 0.35f } : new[] { 0f })
                    {
                        var d = Vector2.Transform(aim, Matrix.CreateRotationZ(off));
                        W.Add(new EnemyShot(this, d, 6.5f, EnemyShot.Kind.Fireball, 2) { Pos = Pos + d * 0.8f });
                    }
                    PlaySound("flame");
                }
                if (T <= 0) Dive();
                break;
            case S.Gulp:
                if (T <= 0)
                {
                    W.Burst(new Vector3(Pos.X, 1.2f, Pos.Y), Pal.Flame, 18, 4, 0.16f, true);
                    W.App.Audio.Play("boom", at: Pos);
                    Daze();
                }
                break;
            case S.Dazed:
                _rise = 0.35f;
                if (T <= 0) Dive();
                break;
            case S.Dive:
                _rise = MathHelper.Clamp(T / 0.6f, 0, 1);
                if (T <= 0)
                {
                    State = S.Burrow;
                    T = Phase2 ? 1.6f : 2.2f;
                }
                break;
        }
    }

    public override void Draw(Renderer3D r)
    {
        if (State == S.Burrow)
        {
            r.Draw(Models.SlagMound, Matrix.CreateRotationY(W.Time * 2) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y), outline: false);
            return;
        }
        Shadow(r, 0.9f);
        // a hump of body segments arching out of the floor behind the head
        var back = -new Vector2(MathF.Sin(Facing), MathF.Cos(Facing));
        for (int i = 4; i >= 1; i--)
        {
            var p = Pos + back * (i * 0.55f);
            float h = (MathF.Sin(i / 5f * MathHelper.Pi) * 1.1f + 0.1f) * _rise - 0.3f * (1 - _rise);
            r.Draw(Models.SlagSegment, Matrix.CreateScale(1 - i * 0.08f) * Matrix.CreateTranslation(p.X, h, p.Y), flash: Flash);
        }
        float headY = State == S.Dazed ? 0.05f : 1.3f * _rise - 0.9f * (1 - _rise);
        float tilt = State == S.Dazed ? 1.1f : State == S.Gulp ? -0.3f : 0;
        float bulge = State == S.Gulp ? 1.15f + MathF.Sin(W.Time * 30) * 0.06f : 1;
        r.Draw(State == S.Dazed ? Models.SlagHeadCracked : Models.SlagHead,
            Matrix.CreateScale(bulge) * Matrix.CreateRotationX(tilt) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, headY, Pos.Y),
            flash: State == S.Gulp ? 0.5f : Flash);
        if (State == S.Dazed) Stars(r, 1.3f);
    }
}

/// <summary>
/// Old Hollowhat, the autumn wing's guardian: a hollow old scarecrow under a great pointed hat. With
/// its hat on, nothing hurts it, and it hops after Pip flinging acorns. A gust from the fan blows the
/// hat off across the room, and Hollowhat scurries after it: catch it with the hookshot to daze it and
/// strike while it's reeling. If it gets back to its hat, it's armoured again. At half health it
/// scurries faster and flings five acorns at once.
/// </summary>
public sealed class Hollowhat : Guardian, IPosable
{
    public bool Hatted = true;
    public Vector2 HatPos;
    private Vector2 _hatFrom, _hatTo;
    private float _hatFly = 1, _hop, _throw = 2f, _fling, _flinch;
    private int _dazeHits;

    // the rig, and the part numbers it uses
    private readonly Rig _rig = new(Models.HollowhatRig);
    private static readonly int Body = Models.HollowhatRig["body"], LegL = Models.HollowhatRig["legL"], LegR = Models.HollowhatRig["legR"],
        ArmL = Models.HollowhatRig["armL"], ArmR = Models.HollowhatRig["armR"], Head = Models.HollowhatRig["head"],
        Eyes = Models.HollowhatRig["eyes"], Mouth = Models.HollowhatRig["mouth"], HatPart = Models.HollowhatRig["hat"], Acorn = Models.HollowhatRig["acorn"];

    public Hollowhat(Vector2 pos) : base(pos, 8)
    {
        Radius = 0.6f;
        Solid = true;
        ContactDamage = 1;
    }

    public override string BossName => "OLD HOLLOWHAT";
    public override Color BarColour => Phase2 ? new Color(200, 90, 50) : new Color(232, 150, 70);
    protected override Color Dust => new(232, 118, 62);
    public bool Dazed => Stun > 0;
    public bool HatFlying => _hatFly < 1;

    protected override bool Vulnerable(Hit hit) => !Hatted && Stun > 0 && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Explosion;

    protected override bool OnGust(Hit hit)
    {
        if (!Hatted)
        {
            W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), Color.White, 4, 2, 0.06f, true);
            return false;
        }
        // the hat sails off with the wind and lands across the room
        Hatted = false;
        var dir = Pos - hit.From;
        dir = dir.LengthSquared() > 0.001f ? Vector2.Normalize(dir) : Vector2.UnitY;
        var room = W.Map.RoomOf(Pos);
        _hatFrom = Pos;
        _hatTo = Vector2.Clamp(Pos + dir * 5.5f, new Vector2(room.X * Map.RoomW + 2f, room.Y * Map.RoomH + 2f), new Vector2(room.X * Map.RoomW + 14f, room.Y * Map.RoomH + 10f));
        HatPos = _hatFrom;
        _hatFly = 0;
        Flash = 0.5f;
        PlaySound("gust");
        return true;
    }

    protected override bool OnHooked(Hit hit)
    {
        if (Hatted)
        {
            PlaySound("clink");
            return true;
        }
        Stun = 3f;
        _dazeHits = 0;
        Flash = 0.6f;
        var toward = hit.From - Pos;
        if (toward.LengthSquared() > 0.001f) Knock = Vector2.Normalize(toward) * 7f;
        PlaySound("bonk");
        return true;
    }

    protected override void OnHurt(Hit hit)
    {
        _flinch = 0.3f;
        // two blows and it shakes itself awake
        if (++_dazeHits >= 2) Stun = 0.01f;
    }

    protected override void Think(float dt)
    {
        if (_hatFly < 1)
        {
            _hatFly = MathF.Min(1, _hatFly + dt * 1.4f);
            HatPos = Vector2.Lerp(_hatFrom, _hatTo, _hatFly);
        }
        if (BaseUpdate(dt)) return;
        if (!Hatted)
        {
            // scurrying back for its hat
            var to = HatPos - Pos;
            TurnTowards(to, dt, 8);
            if (_hatFly >= 1 && to.Length() < 0.4f)
            {
                Hatted = true;
                _throw = 1.5f;
                PlaySound("growl");
                return;
            }
            if (_hatFly >= 1) SteerMove(to, Phase2 ? 3.2f : 2.6f, dt);
            _hop += dt * 14;
            return;
        }
        var toP = ToPlayer;
        TurnTowards(toP, dt, 4);
        if (DistToPlayer > 2.5f) SteerMove(toP, 1.3f, dt);
        _hop += dt * 6;
        _throw -= dt;
        if (_throw <= 0)
        {
            _throw = Phase2 ? 1.9f : 2.5f;
            var aim = Vector2.Normalize(toP + new Vector2(0.001f, 0));
            var spread = Phase2 ? new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f } : new[] { -0.3f, 0f, 0.3f };
            foreach (float off in spread)
            {
                var d = Vector2.Transform(aim, Matrix.CreateRotationZ(off));
                W.Add(new EnemyShot(this, d, 6f, EnemyShot.Kind.Rock, 1) { Pos = Pos + d * 0.7f });
            }
            _fling = 0.3f;
            PlaySound("throw");
        }
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Hop, Windup, Throw, Startled, Scurry, Dazed, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    /// <summary>How long before a volley the throwing arm draws back: only a tell, the volley's timing is unchanged.</summary>
    private const float WindupTime = 0.45f;

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (Dying) return Look.Dying;
        if (!Awake) return Look.Asleep;
        if (Stun > 0) return _flinch > 0 ? Look.Hurt : Look.Dazed;
        if (!Hatted) return HatFlying ? Look.Startled : Look.Scurry;
        if (_fling > 0) return Look.Throw;
        return _throw < WindupTime ? Look.Windup : Look.Hop;
    }

    private void Animate(float dt)
    {
        _fling = MathF.Max(0, _fling - dt);
        _flinch = MathF.Max(0, _flinch - dt);
        var look = Current();
        float t = GalleryPose != null ? 0.35f : W.Time;
        float ph = GalleryPose != null ? 1.2f : _hop;
        float s = MathF.Abs(MathF.Sin(ph)); // how high in its hop
        var g = _rig.Target.Clear();
        float rate = 14;

        switch (look)
        {
            case Look.Asleep:
                // slumped on its sticks, head on its chest, arms hanging, the hat tipped down over its eyes
                g.Move(Body, y: -0.08f).Set(Body, 0.12f).Move(Body, y: MathF.Sin(t * 1.4f) * 0.01f);
                g.Set(LegL, -0.12f).Set(LegR, -0.12f);
                g.Set(ArmL, 0.1f, 0, 1.15f).Set(ArmR, 0.1f, 0, -1.15f);
                g.Set(Head, 0.55f, 0, 0.12f).Set(HatPart, 0.3f);
                g.Scale(Eyes, 1, 0.2f, 1);
                rate = 6;
                break;
            case Look.Hop:
            case Look.Windup:
            case Look.Throw:
                // hopping after Pip: up on each bound, sticks tucked, arms flapping, the hat a beat behind
                g.Move(Body, y: s * 0.25f);
                g.Set(LegL, -0.5f * s, 0, -0.15f * s).Set(LegR, -0.3f * s, 0, 0.15f * s);
                g.Set(ArmL, 0, 0, -0.25f - 0.45f * s).Set(ArmR, 0, 0, 0.25f + 0.45f * s);
                g.Set(Head, -0.06f * s, 0, MathF.Sin(ph) * 0.08f).Set(HatPart, -0.12f * s, 0, -MathF.Sin(ph) * 0.07f);
                if (look == Look.Windup)
                {
                    // the right arm stretched up and back past the brim with an acorn in its fist, body turned away,
                    // hat pushed back on a squint: the tell that a volley is coming
                    g.Add(Body, -0.12f, -0.35f).Set(ArmR, -0.2f, 0.35f, 1.1f).Scale(ArmR, 1.6f, 1.1f, 1.1f).Set(ArmL, 0, -0.3f, -0.35f);
                    g.Set(HatPart, -0.3f).Scale(Eyes, 1.1f, 0.55f, 1);
                    rate = 18;
                }
                else if (look == Look.Throw)
                {
                    // the arm flung through, body turned into it
                    g.Add(Body, y: 0.3f).Set(ArmR, 0.2f, -1.25f, 0.15f).Set(ArmL, 0, 0.4f, -0.5f);
                    g.Scale(Mouth, 0.7f, 2.2f, 1);
                    rate = 30;
                }
                break;
            case Look.Startled:
                // the hat gone in a gust: jolted upright, arms flung up, eyes and mouth wide
                g.Move(Body, y: 0.18f).Set(Body, -0.18f);
                g.Set(LegL, 0.2f, 0, -0.25f).Set(LegR, 0.2f, 0, 0.25f);
                g.Set(ArmL, -0.2f, 0, -1.1f + MathF.Sin(t * 30) * 0.08f).Set(ArmR, -0.2f, 0, 1.1f - MathF.Sin(t * 30) * 0.08f);
                g.Set(Head, -0.35f);
                g.Scale(Eyes, 1.5f, 1.7f, 1).Scale(Mouth, 0.6f, 3.4f, 1);
                rate = 28;
                break;
            case Look.Scurry:
                // pattering after the hat, leant right over, arms out in front grabbing for it
                g.Set(Body, 0.38f).Move(Body, y: s * 0.07f);
                g.Set(LegL, MathF.Sin(ph * 2) * 0.85f).Set(LegR, -MathF.Sin(ph * 2) * 0.85f);
                g.Set(ArmL, -0.25f, 0.95f, -0.35f + MathF.Sin(ph * 2) * 0.25f).Set(ArmR, -0.25f, -0.95f, 0.35f + MathF.Sin(ph * 2) * 0.25f);
                g.Set(Head, -0.3f, 0, MathF.Sin(ph) * 0.1f);
                g.Scale(Eyes, 1.25f, 1.3f, 1).Scale(Mouth, 0.8f, 1.8f, 1);
                rate = 20;
                break;
            case Look.Dazed:
            case Look.Hurt:
                // hooked and reeling: listing over, head lolling, arms gone limp
                g.Set(Body, 0.05f, 0, 0.35f + MathF.Sin(t * 3) * 0.06f);
                g.Set(LegL, 0.15f, 0, 0.1f).Set(LegR, -0.1f, 0, 0.2f);
                g.Set(ArmL, 0.2f, 0, 0.7f + MathF.Sin(t * 4) * 0.1f).Set(ArmR, -0.1f, 0, -0.35f - MathF.Sin(t * 4 + 1) * 0.1f);
                g.Set(Head, 0.3f, 0, 0.4f + MathF.Sin(t * 3 + 0.5f) * 0.12f);
                g.Scale(Eyes, 1.2f, 0.35f, 1).Scale(Mouth, 1, 1.5f, 1);
                if (look == Look.Hurt)
                {
                    // a blow knocks it back a moment: straw everywhere
                    g.Add(Body, -0.3f).Add(Head, -0.35f).Add(ArmL, 0, 0, -0.9f).Add(ArmR, 0, 0, 0.9f);
                    g.Scale(Eyes, 1.5f, 1.5f, 1);
                    rate = 30;
                }
                break;
            case Look.Dying:
                // toppling slowly back off its sticks, arms out
                g.Move(Body, y: -0.25f).Set(Body, -1.1f, 0, 0.2f);
                g.Set(LegL, 0.6f, 0, -0.3f).Set(LegR, 0.4f, 0, 0.3f);
                g.Set(ArmL, 0, 0, -0.6f).Set(ArmR, 0, 0, 0.5f);
                g.Set(Head, -0.2f, 0, 0.35f);
                g.Scale(Eyes, 1.1f, 0.2f, 1);
                rate = 3;
                break;
        }
        if (GalleryPose != null) _rig.Snap();
        else _rig.Ease(dt, rate);
        // the hat is worn or it's off, no easing between: in play by whether it's on, in the gallery by the pose
        bool hatOn = GalleryPose != null ? look is Look.Asleep or Look.Hop or Look.Windup or Look.Throw : Hatted;
        _rig.Now.Size[HatPart] = hatOn ? Vector3.One : Vector3.Zero;
        // the acorn only in the wind-up, kept its own size however far the arm holding it is stretched
        var arm = _rig.Now.Size[ArmR];
        _rig.Now.Size[Acorn] = look == Look.Windup ? new Vector3(1 / arm.X, 1 / arm.Y, 1 / arm.Z) : Vector3.Zero;
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.7f);
        _rig.Draw(r, Root(), Flash);
        if (!Hatted)
        {
            float arc = _hatFly < 1 ? MathF.Sin(_hatFly * MathHelper.Pi) * 2f : 0;
            r.DrawShadow(new Vector3(HatPos.X, 0, HatPos.Y), 0.6f);
            r.Draw(Models.HollowhatHat, Matrix.CreateRotationY(W.Time * (_hatFly < 1 ? 9 : 0.5f)) * Matrix.CreateTranslation(HatPos.X, arc, HatPos.Y));
        }
        if (Current() is Look.Dazed or Look.Hurt) Stars(r, 1.6f);
    }
}

/// <summary>
/// Rimefang, the winter wing's guardian: a great white wolf on the ice. It circles Pip, crouches,
/// then lunges straight at him. Meet the lunge with the shield and it bounces off, dazed, open to
/// the sword; anything else and it bites. Hitting a wall just stops it. At half health it breathes
/// a fan of ice shards (the shield stops those too) before it lunges, and lunges faster.
/// </summary>
public sealed class Rimefang : Guardian, IPosable
{
    public enum S { Prowl, Crouch, Lunge, Dazed }
    public S State = S.Prowl;
    private Vector2 _dir, _lastPos;
    private float _orbit = 1, _walk, _stride, _skid, _flinch;
    private int _dazeHits;
    public int Blocks;

    // the rig, and the part numbers it uses
    private readonly Rig _rig = new(Models.RimefangRig);
    private static readonly int Body = Models.RimefangRig["body"], Head = Models.RimefangRig["head"], Jaw = Models.RimefangRig["jaw"],
        EarL = Models.RimefangRig["earL"], EarR = Models.RimefangRig["earR"], Tail = Models.RimefangRig["tail"],
        FlUp = Models.RimefangRig["fl_up"], FlLo = Models.RimefangRig["fl_lo"], FrUp = Models.RimefangRig["fr_up"], FrLo = Models.RimefangRig["fr_lo"],
        HlUp = Models.RimefangRig["hl_up"], HlLo = Models.RimefangRig["hl_lo"], HrUp = Models.RimefangRig["hr_up"], HrLo = Models.RimefangRig["hr_lo"];
    private readonly Random _fx = new(5); // for the skid's ice spray, so it leaves the map's own random sequence alone

    public Rimefang(Vector2 pos) : base(pos, 6)
    {
        Radius = 0.7f;
        ContactDamage = 1;
        ContactChill = 1.5f;
        _lastPos = pos;
    }

    public override string BossName => "RIMEFANG";
    public override Color BarColour => Phase2 ? new Color(120, 180, 255) : new Color(200, 230, 255);
    protected override Color Dust => new(220, 240, 255);
    public bool IsDazed => State == S.Dazed;

    protected override void OnWake() => T = 1.5f;

    protected override bool Vulnerable(Hit hit) => State == S.Dazed && hit.Kind is HitKind.Sword or HitKind.Arrow;

    protected override void OnHurt(Hit hit)
    {
        _flinch = 0.3f;
        if (++_dazeHits >= 2) T = MathF.Min(T, 0.3f);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    protected override void Think(float dt)
    {
        if (State != S.Lunge && BaseUpdate(dt)) return;
        T -= dt;
        var to = ToPlayer;
        switch (State)
        {
            case S.Prowl:
            {
                // circle at a wary distance
                var away = to.LengthSquared() > 0.01f ? Vector2.Normalize(to) : Vector2.UnitY;
                var side = new Vector2(-away.Y, away.X) * _orbit;
                var want = side + away * (to.Length() - 4f) * 0.6f;
                var start = Pos;
                SteerMove(want, Phase2 ? 3.2f : 2.6f, dt);
                if (Vector2.Distance(start, Pos) < 0.2f * dt) _orbit = -_orbit;
                TurnTowards(to, dt, 6);
                _walk += dt * 10;
                if (T <= 0)
                {
                    State = S.Crouch;
                    T = Phase2 ? 0.55f : 0.8f;
                    PlaySound("growl");
                    if (Phase2)
                        foreach (float off in new[] { -0.4f, 0f, 0.4f })
                        {
                            var d = Vector2.Transform(away, Matrix.CreateRotationZ(off));
                            W.Add(new EnemyShot(this, d, 7f, EnemyShot.Kind.IceShard, 1) { Pos = Pos + d * 0.8f });
                        }
                }
                break;
            }
            case S.Crouch:
                TurnTowards(to, dt, 10);
                if (T <= 0)
                {
                    _dir = to.LengthSquared() > 0.01f ? Vector2.Normalize(to) : new Vector2(MathF.Sin(Facing), MathF.Cos(Facing));
                    Facing = AngleOf(_dir);
                    State = S.Lunge;
                    T = 1.3f;
                    ContactDamage = 0; // the lunge itself decides what happens when it reaches Pip
                    PlaySound("roar");
                }
                break;
            case S.Lunge:
            {
                var (bx, by) = W.Move(this, _dir * (Phase2 ? 10.5f : 9f) * dt);
                _walk += dt * 24;
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(230, 245, 255), 1, 1.5f, 0.1f);
                var p = P;
                if (Vector2.Distance(p.Pos, Pos) < Radius + p.Radius + 0.1f && p.State != Player.St.Dead)
                {
                    var toMe = Pos - p.Pos;
                    bool blocked = p.Blocking && toMe.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toMe), p.FacingDir) > (W.Save.Wearing("guard") ? -0.2f : 0.4f);
                    if (blocked)
                    {
                        // met by the shield: it rebounds, dazed
                        Blocks++;
                        W.App.Audio.Play("block");
                        W.Burst(new Vector3(p.Pos.X, 0.6f, p.Pos.Y) + new Vector3(p.FacingDir.X, 0, p.FacingDir.Y) * 0.4f, Pal.Gold, 10, 3.5f, 0.08f, true);
                        W.Move(p, _dir * 0.6f);
                        Knock = -_dir * 9f;
                        State = S.Dazed;
                        T = 3.2f;
                        _dazeHits = 0;
                        ContactDamage = 0;
                        PlaySound("bonk");
                        W.Shake(0.3f);
                    }
                    else
                    {
                        p.TakeHit(new Hit { Damage = 2, Kind = HitKind.Contact, From = Pos, Source = this, Chill = 2f });
                        EndLunge(false);
                    }
                    break;
                }
                if (bx || by || T <= 0) EndLunge(true);
                break;
            }
            case S.Dazed:
                if (T <= 0)
                {
                    State = S.Prowl;
                    T = 1.6f;
                    ContactDamage = 1;
                    PlaySound("growl");
                }
                break;
        }
    }

    /// <summary>A missed lunge ends in a skid on the ice (only for looks: it prowls on as before).</summary>
    private void EndLunge(bool missed)
    {
        State = S.Prowl;
        T = Phase2 ? 1.6f : 2.2f;
        ContactDamage = 1;
        if (missed) _skid = 0.5f;
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Asleep, Prowl, Crouch, Lunge, Skid, Dazed, Hurt, Dying }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (Dying) return Look.Dying;
        if (!Awake) return Look.Asleep;
        return State switch
        {
            S.Crouch => Look.Crouch,
            S.Lunge => Look.Lunge,
            S.Dazed => _flinch > 0 ? Look.Hurt : Look.Dazed,
            _ => _skid > 0 ? Look.Skid : Look.Prowl,
        };
    }

    private void Animate(float dt)
    {
        _skid = MathF.Max(0, _skid - dt);
        _flinch = MathF.Max(0, _flinch - dt);
        float moved = Vector2.Distance(Pos, _lastPos);
        _lastPos = Pos;
        if (moved < 1f) _stride += moved * 4.2f; // about a stride and a half each step cycle
        var look = Current();
        float t = GalleryPose != null ? 0.35f : W.Time;
        float ph = GalleryPose != null ? 0.6f : _stride;
        var g = _rig.Target.Clear();
        float rate = 12;

        switch (look)
        {
            case Look.Asleep:
                // curled on the ice with its head on its paws, breathing slowly
                g.Move(Body, y: -0.68f).Set(Body, z: 0.04f);
                g.Move(Body, y: MathF.Sin(t * 1.6f) * 0.015f);
                g.Set(FlUp, -1.42f).Set(FrUp, -1.42f).Set(FlLo, 0.1f).Set(FrLo, 0.1f);
                g.Set(HlUp, -1.3f, z: -0.3f).Set(HrUp, -1.3f, z: 0.3f).Set(HlLo, 2.5f).Set(HrLo, 2.5f);
                g.Set(Head, 0.38f, 0.15f).Move(Head, y: -0.08f);
                g.Set(EarL, -0.5f).Set(EarR, -0.5f);
                g.Set(Tail, -0.35f, 0.9f);
                break;
            case Look.Prowl:
                WolfPose.Trot(g, ph, t);
                break;
            case Look.Crouch:
                WolfPose.Crouch(g, t);
                rate = 16;
                break;
            case Look.Lunge:
                WolfPose.Lunge(g, MathF.Sin(GalleryPose != null ? MathF.PI / 2 : _walk * 0.55f));
                rate = 30;
                break;
            case Look.Skid:
                WolfPose.Skid(g);
                rate = 20;
                if (GalleryPose == null && _fx.NextDouble() < 0.6) Spray();
                break;
            case Look.Dazed:
            case Look.Hurt:
                WolfPose.Dazed(g, t, look == Look.Hurt);
                if (look == Look.Hurt) rate = 30;
                break;
            case Look.Dying:
                // slumped over on its side
                g.Move(Body, y: -0.6f).Set(Body, z: 1.35f);
                g.Set(FlUp, -0.5f).Set(FrUp, -0.35f).Set(FlLo, 0.8f).Set(FrLo, 0.6f).Set(HlUp, -0.4f).Set(HrUp, -0.25f).Set(HlLo, 0.9f).Set(HrLo, 0.7f);
                g.Set(Head, 0.25f, 0, -0.2f).Set(Jaw, 0.2f);
                g.Set(EarL, -0.9f).Set(EarR, -0.9f);
                g.Set(Tail, -0.2f);
                rate = 4;
                break;
        }
        if (GalleryPose != null) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    /// <summary>Ice kicked up from under its forepaws.</summary>
    private void Spray()
    {
        var f = FacingDir;
        var at = new Vector3(Pos.X + f.X * 0.9f, 0.08f, Pos.Y + f.Y * 0.9f);
        var dir = new Vector3(f.X + ((float)_fx.NextDouble() - 0.5f) * 0.8f, 0.8f, f.Y + ((float)_fx.NextDouble() - 0.5f) * 0.8f);
        W.Particles.Add(new Particle
        {
            Pos = at,
            Vel = dir * (2 + (float)_fx.NextDouble() * 1.5f),
            Color = new Color(230, 245, 255),
            Size = 0.08f + (float)_fx.NextDouble() * 0.06f,
            Life = 0.5f,
            MaxLife = 0.5f,
        });
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 1.0f);
        var look = Current();
        float flash = look == Look.Crouch ? MathF.Max(Flash, 0.3f + MathF.Sin(W.Time * 30) * 0.1f) : Flash;
        _rig.Draw(r, Root(), flash);
        if (look is Look.Dazed or Look.Hurt) Stars(r, 1.3f);
    }
}
