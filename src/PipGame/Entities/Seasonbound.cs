using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Corvin, Seasonbound: the last fight, in the Vault of Seasons' Turning Core. Three parts:
///   Seasons: Corvin takes hold of the vault's season and wears it as a ward, and seals the season
///     crystal on his side of the room. Each season he attacks in its own way (spring rolls a ring
///     through the floor to jump, summer throws fire, autumn a fan of feathers, winter drops
///     icicles). Strike the other crystal (sword or arrow) and the year turns out from under him: the
///     ward breaks and he falls for a few strikes. Then he takes the new season and guards the other side.
///   Tide: at half health he raises the Tidestone he kept for himself and floods the room round a
///     middle island. He hovers over the water throwing water orbs: bat one back with the sword to
///     knock him down onto the island.
///   The stones break free: beaten, he can't hold them. The five stones burst out of him and settle
///     in the sockets along the north wall, the water drains, and Corvin shrinks to an ordinary crow.
/// He isn't killed: OnDefeated runs once he's a crow again, for the redemption scene.
/// </summary>
public sealed class CorvinSeasonbound : Enemy, IBoss, IShotCatcher
{
    public enum S { Dormant, Descend, Float, Cast, Stunned, Recover, Rise, Breaking, Done }
    public S State = S.Dormant;
    private float _height = 6f;
    private Vector2 _target;
    private int _anchor;
    private bool _tide;
    private int _hitsThisStun;
    private bool _rallied;
    private float _stunLen, _breakT, _shrink = 1;
    /// <summary>The season he holds (his ward's colour), and which side's crystal he guards (0 west, 1 east).</summary>
    public Season Holds { get; private set; } = Season.Grey;
    public int Guards { get; private set; }
    /// <summary>How often the year was turned on him, and how often a water orb was batted home (for the tests).</summary>
    public int Turns, Returns;
    public bool Defeated;
    public Action<GameWorld> OnDefeated { get; set; }
    public Action<GameWorld> OnAwake { get; set; }
    /// <summary>Called with true to flood the room round the island, false to drain it.</summary>
    public Action<GameWorld, bool> Flood;
    /// <summary>Where each of the five stones settles when they break free, in the order <see cref="StoneKinds"/>.</summary>
    public Vector2[] SocketPos = Array.Empty<Vector2>();
    public static readonly ItemKind[] StoneKinds = { ItemKind.Sunstone, ItemKind.Emberstone, ItemKind.Tidestone, ItemKind.Galestone, ItemKind.Snowheart };

    public const int MaxHits = 12;
    /// <summary>The middle island the tide leaves dry, in room tiles (x0, y0, x1, y1).</summary>
    public static readonly (int x0, int y0, int x1, int y1) Island = (4, 3, 11, 8);

    // where he hovers: beside the crystal he guards, or over the water in the tide
    private static readonly Vector2[][] GuardAnchors =
    {
        new[] { new Vector2(4.6f, 3.6f), new Vector2(4.8f, 6.5f), new Vector2(4.6f, 9.0f) },
        new[] { new Vector2(11.4f, 3.6f), new Vector2(11.2f, 6.5f), new Vector2(11.4f, 9.0f) },
    };
    private static readonly Vector2[] TideAnchors = { new(8, 1.9f), new(2.2f, 4.5f), new(13.8f, 4.5f), new(2.2f, 8.5f), new(13.8f, 8.5f), new(5, 10f), new(11, 10f) };

    public CorvinSeasonbound(Vector2 pos)
    {
        Pos = pos;
        Hp = MaxHits;
        Radius = 0.6f;
        ContactDamage = 0;
        DropChance = 0;
        CountsForClear = false;
    }

    public bool Awake => State != S.Dormant;
    public bool Dying => State is S.Breaking or S.Done;
    public bool Tide => _tide;
    public bool Phase2 => _tide;
    public bool IsDown => State == S.Stunned;
    public string BossName => "CORVIN, SEASONBOUND";
    public Color BarColour => _tide ? new Color(90, 170, 240) : Vault.Colour(Holds);
    public float HpFraction => MathHelper.Clamp(Hp / (float)MaxHp, 0, 1);
    public override bool Hittable => State is not (S.Dormant or S.Descend or S.Breaking or S.Done);
    protected override float GustPush => 0;
    private Vector2 RoomOrigin => W.Map.RoomRect(W.Map.RoomOf(Home)).Location.ToVector2();
    /// <summary>Whether his ward is up: always, but for while he's down.</summary>
    public bool Warded => !_tide && State is S.Float or S.Cast or S.Recover;

    /// <summary>Whether the crystal on this side (0 west, 1 east) is sealed: the one he guards, and both in the tide.</summary>
    public bool Seals(int side) => Awake && !Dying && (_tide || State == S.Rise || side == Guards);

    protected override bool Vulnerable(Hit hit) => State == S.Stunned && hit.Kind is HitKind.Sword or HitKind.Explosion;

    public override bool TakeHit(Hit hit)
    {
        if (State != S.Stunned && Hittable && hit.Kind is HitKind.Sword or HitKind.Arrow or HitKind.Hook)
        {
            // his ward, or his feathers, turn it aside
            Flash = 0.3f;
            PlaySound("clink");
            return true;
        }
        return base.TakeHit(hit);
    }

    protected override bool OnHooked(Hit hit)
    {
        PlaySound("clink");
        return true;
    }

    /// <summary>A batted-back water orb reached him: down he goes. Returns true if it's used up.</summary>
    public bool FireballReturned(EnemyShot shot)
    {
        if (!_tide || State is not (S.Float or S.Cast)) return true;
        if (Hp <= MaxHits / 4 && !_rallied && W.Rng.NextDouble() < 0.5)
        {
            _rallied = true;
            shot.Rally();
            return false;
        }
        Returns++;
        PlaySound("bosshurt");
        W.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), new Color(170, 220, 255), 18, 4, 0.12f, true);
        // the splash knocks him onto the island
        var o = RoomOrigin;
        _target = new Vector2(MathHelper.Clamp(Pos.X, o.X + Island.x0 + 0.9f, o.X + Island.x1 + 0.1f), MathHelper.Clamp(Pos.Y, o.Y + Island.y0 + 0.9f, o.Y + Island.y1 + 0.1f));
        KnockDown(3.2f);
        return true;
    }

    private void KnockDown(float time)
    {
        State = S.Stunned;
        T = time;
        _stunLen = time;
        _hitsThisStun = 0;
        W.Shake(0.3f);
        foreach (var s in W.All<EnemyShot>()) if (s.Owner == this) s.Dead = true;
        foreach (var s in W.All<Shockwave>()) s.Dead = true;
        // running low: a heart rolls out where Pip can reach it
        if (W.Save.Hp <= W.Save.MaxHp / 3 && !W.All<Pickup>().Any(p => p.Kind == ItemKind.Heart))
            W.Add(new Pickup(ItemKind.Heart, RoomOrigin + new Vector2(8, 7.5f)) { Life = 20f });
    }

    protected override void OnHurt(Hit hit)
    {
        Knock = Vector2.Zero;
        HurtTime = 0.1f;
        _hitsThisStun++;
        if (Hp <= 0) return;
        if (!_tide && Hp <= MaxHits / 2)
        {
            // half beaten: he takes up the Tidestone
            State = S.Rise;
            T = 2.2f;
            PlaySound("roar");
            W.Shake(0.5f);
            W.App.Play.Toast("Corvin raises the Tidestone! Bat his water back!");
        }
        else if (_hitsThisStun >= 2)
        {
            State = S.Recover;
            T = 0.8f;
        }
    }

    protected override void Die()
    {
        State = S.Breaking;
        _breakT = 0;
        Hp = 0;
        PlaySound("roar");
        W.App.Audio.StopMusic();
        W.Shake(0.6f);
        foreach (var e in W.All<Enemy>()) if (e != this && W.InCurrentRoom(e.Pos)) e.Dead = true;
        foreach (var s in W.All<EnemyShot>()) s.Dead = true;
        foreach (var s in W.All<Shockwave>()) s.Dead = true;
        foreach (var s in W.All<Icicle>()) s.Dead = true;
    }

    public void Wake()
    {
        if (State != S.Dormant) return;
        State = S.Descend;
        T = 2.2f;
        PlaySound("rumble");
        if (Vault.Current(W.Save) == Season.Grey) Vault.SetSeason(W, Season.Spring, true);
        Holds = Vault.Current(W.Save);
        Guards = W.Player.Pos.X < RoomOrigin.X + 8 ? 1 : 0; // the side away from Pip
        OnAwake?.Invoke(W);
    }

    private void NextAnchor()
    {
        var set = _tide ? TideAnchors : GuardAnchors[Guards];
        int n;
        do n = W.Rng.Next(set.Length); while (n == _anchor && set.Length > 1);
        _anchor = n;
        _target = RoomOrigin + set[n];
    }

    public override void Update(float dt)
    {
        T -= dt;
        if (State == S.Dormant) return;
        if (State is S.Breaking or S.Done) { UpdateBreaking(dt); return; }

        BaseUpdate(dt);
        Knock = Vector2.Zero;

        // the year turned out from under him: his ward breaks
        if (!_tide && Warded && State != S.Recover && Vault.Current(W.Save) != Holds)
        {
            Turns++;
            PlaySound("shard");
            W.Burst(new Vector3(Pos.X, _height + 0.7f, Pos.Y), Vault.Colour(Holds), 24, 4, 0.12f, true);
            _target = Pos;
            KnockDown(3.4f);
        }

        switch (State)
        {
            case S.Descend:
                _height = MathHelper.Lerp(_height, 1.5f, dt * 2);
                if (T <= 0)
                {
                    State = S.Float;
                    T = 1.0f;
                    NextAnchor();
                    PlaySound("roar");
                    W.App.Audio.PlayMusic("seasonbound");
                    W.App.Play.Toast("Strike the crystal he isn't guarding!");
                }
                break;
            case S.Float:
            {
                var d = _target - Pos;
                if (d.Length() > 0.1f) Pos += Vector2.Normalize(d) * MathF.Min(d.Length(), (_tide ? 4.2f : 3.6f) * dt);
                TurnTowards(ToPlayer, dt, 6);
                _height = MathHelper.Lerp(_height, 1.5f + MathF.Sin(W.Time * 3) * 0.15f, dt * 4);
                if (T <= 0 && d.Length() < 0.3f)
                {
                    State = S.Cast;
                    T = _tide ? (Hp <= MaxHits / 4 ? 0.7f : 0.85f) : 0.8f;
                    PlaySound("charge");
                }
                break;
            }
            case S.Cast:
                TurnTowards(ToPlayer, dt, 8);
                if (!_tide && Holds == Season.Spring) _height = MathHelper.Lerp(_height, 0.2f, dt * 6); // he dips to strike the floor
                if (T <= 0)
                {
                    Attack();
                    State = S.Float;
                    T = _tide ? 1.3f + (float)W.Rng.NextDouble() * 0.6f : 1.5f + (float)W.Rng.NextDouble() * 0.8f;
                    NextAnchor();
                }
                break;
            case S.Stunned:
            {
                var d = _target - Pos;
                if (d.Length() > 0.05f) Pos += d * MathF.Min(1, dt * 8);
                _height = MathHelper.Lerp(_height, 0, dt * 8);
                if (T <= 0)
                {
                    State = S.Recover;
                    T = 0.8f;
                }
                break;
            }
            case S.Recover:
                _height = MathHelper.Lerp(_height, 1.5f, dt * 3);
                if (T <= 0)
                {
                    if (!_tide)
                    {
                        // he seizes whatever season the vault is in now, and guards the other side
                        var now = Vault.Current(W.Save);
                        if (now != Holds) { Holds = now; Guards = 1 - Guards; }
                        else Guards = W.Player.Pos.X < RoomOrigin.X + 8 ? 1 : 0;
                    }
                    State = S.Float;
                    T = 0.8f;
                    NextAnchor();
                }
                break;
            case S.Rise:
                _height = MathHelper.Lerp(_height, 2.2f, dt * 3);
                Pos = Vector2.Lerp(Pos, RoomOrigin + new Vector2(8, 5.5f), dt * 2);
                if (!_tide && T <= 1.2f)
                {
                    _tide = true;
                    Flood?.Invoke(W, true);
                    PlaySound("tide");
                    W.Shake(0.4f);
                }
                if (T <= 0)
                {
                    State = S.Float;
                    T = 0.6f;
                    NextAnchor();
                }
                break;
        }
        Y = _height;
    }

    /// <summary>One cast: in the seasons part it depends on the season he holds; in the tide, a water orb.</summary>
    private void Attack()
    {
        var aim = Vector2.Normalize(ToPlayer + new Vector2(0.001f, 0));
        _rallied = false;
        if (_tide)
        {
            var orb = new EnemyShot(this, aim, Hp <= MaxHits / 4 ? 6.8f : 6f, EnemyShot.Kind.WaterOrb, 2) { Pos = Pos + aim * 0.8f, Reflectable = true, Life = 4f };
            orb.Radius = 0.32f;
            orb.Height = 0.9f;
            W.Add(orb);
            PlaySound("splash");
            return;
        }
        switch (Holds)
        {
            case Season.Spring:
                // a ring of roots rolls out through the floor
                W.Add(new Shockwave(Pos, 4.6f));
                PlaySound("slam");
                W.Shake(0.25f);
                W.Burst(new Vector3(Pos.X, 0.2f, Pos.Y), Vault.Colour(Season.Spring), 14, 3, 0.1f);
                break;
            case Season.Summer:
                for (int i = -1; i <= 1; i++)
                {
                    var dir = Rotate(aim, i * 0.3f);
                    W.Add(new EnemyShot(this, dir, 5.5f, EnemyShot.Kind.Fireball, 2) { Pos = Pos + dir * 0.8f, Life = 3.5f });
                }
                PlaySound("flame");
                break;
            case Season.Autumn:
                for (int i = -2; i <= 2; i++)
                {
                    var dir = Rotate(aim, i * 0.22f);
                    W.Add(new EnemyShot(this, dir, 6.5f, EnemyShot.Kind.Feather, 1) { Pos = Pos + dir * 0.9f, Life = 3f });
                }
                PlaySound("gust");
                break;
            default:
                // icicles over Pip and either side
                var p = W.Player.Pos;
                W.Add(new Icicle(p));
                for (int i = 0; i < 2; i++)
                {
                    var off = Rotate(new Vector2(1.8f, 0), (float)W.Rng.NextDouble() * MathHelper.TwoPi);
                    if (!W.BoxBlocked(p + off, 0.3f, null, ignoreEntities: true)) W.Add(new Icicle(p + off));
                }
                PlaySound("shard");
                break;
        }
    }

    private static Vector2 Rotate(Vector2 v, float a) => new(v.X * MathF.Cos(a) - v.Y * MathF.Sin(a), v.X * MathF.Sin(a) + v.Y * MathF.Cos(a));

    /// <summary>How long the stones take to burst out, circle him, and fly to their sockets; then he shrinks.</summary>
    private const float BurstTime = 1.6f, FlyTime = 1.6f, ShrinkTime = 1.4f;
    public bool StonesHome => _breakT >= BurstTime + FlyTime;

    private void UpdateBreaking(float dt)
    {
        float was = _breakT;
        _breakT += dt;
        if (was == 0 && _tide) Flood?.Invoke(W, false);
        if (_breakT < BurstTime)
        {
            _height = MathHelper.Lerp(_height, 1.8f, dt * 3);
            W.Shake(0.12f);
            if (W.Rng.NextDouble() < 0.4) W.Burst(new Vector3(Pos.X, _height + 0.6f, Pos.Y), Vault.Colour((Season)(W.Rng.Next(4) + 1)), 3, 3, 0.1f, true);
        }
        else if (_breakT < BurstTime + FlyTime)
        {
            if (was < BurstTime) PlaySound("secret");
        }
        else
        {
            if (was < BurstTime + FlyTime) { PlaySound("clear"); W.Shake(0.3f); }
            float k = MathHelper.Clamp((_breakT - BurstTime - FlyTime) / ShrinkTime, 0, 1);
            _shrink = MathHelper.Lerp(1f, 0.55f, k);
            _height = MathHelper.Lerp(_height, 0, dt * 3);
            if (k >= 1 && State == S.Breaking)
            {
                State = S.Done;
                Defeated = true;
                W.Poof(new Vector3(Pos.X, 0.4f, Pos.Y));
                OnDefeated?.Invoke(W);
            }
        }
        Y = _height;
    }

    /// <summary>Where a stone is while they break free: bursting out of him, circling, then flying to its socket.</summary>
    private Vector3 StoneAt(int i)
    {
        float a = W.Time * 2.5f + i * MathHelper.TwoPi / 5;
        float r = MathHelper.Clamp(_breakT / BurstTime, 0, 1) * 1.4f;
        var orbit = new Vector3(Pos.X + MathF.Cos(a) * r, _height + 0.8f, Pos.Y + MathF.Sin(a) * r);
        if (_breakT < BurstTime || i >= SocketPos.Length) return orbit;
        float k = MathHelper.Clamp((_breakT - BurstTime) / FlyTime, 0, 1);
        k = k * k * (3 - 2 * k);
        var dest = new Vector3(SocketPos[i].X, 0.75f, SocketPos[i].Y);
        return Vector3.Lerp(orbit, dest, k) + new Vector3(0, MathF.Sin(k * MathHelper.Pi) * 1.2f, 0);
    }

    public override void Draw(Renderer3D r)
    {
        if (State == S.Dormant) return;
        if (State == S.Done) return; // the little crow takes over
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.7f * _shrink, MathHelper.Clamp(1.2f - _height * 0.2f, 0.3f, 1f));
        float flash = Flash;
        if (State == S.Breaking && _breakT < BurstTime) flash = (int)(_breakT * 10) % 2 == 0 ? 0.6f : 0;
        bool down = State == S.Stunned;
        var tilt = down ? Matrix.CreateRotationX(-1.2f) * Matrix.CreateTranslation(0, 0.25f, 0) : Matrix.CreateRotationX(State == S.Cast ? -0.15f : 0.08f);
        float bob = down ? 0 : MathF.Sin(W.Time * 3) * 0.05f;
        var root = tilt * Matrix.CreateTranslation(0, bob, 0) * Root(1.25f * _shrink);
        r.Draw(Models.CorvinBody, root, flash: flash);
        float flap = MathF.Sin(W.Time * (State == S.Cast ? 14 : 4)) * 0.3f;
        r.Draw(Models.CorvinWing, Matrix.CreateRotationZ(-0.4f - flap) * Matrix.CreateTranslation(0.32f, 0.85f, 0) * root, flash: flash);
        r.Draw(Models.CorvinWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(0.4f + flap) * Matrix.CreateTranslation(-0.32f, 0.85f, 0) * root, flash: flash);
        r.Draw(Models.CorvinHead, Matrix.CreateTranslation(0, 1.12f, 0.02f) * root, flash: flash);
        if (State != S.Breaking)
        {
            float raise = State is S.Cast or S.Rise ? -1.1f : 0;
            var staff = Matrix.CreateRotationX(raise) * Matrix.CreateTranslation(0.45f, 0.5f, 0.2f) * root;
            r.Draw(Models.CorvinStaff, staff, flash: flash);
            if (_tide || State == S.Rise)
            {
                // the Tidestone held up on his staff
                var tip = Vector3.Transform(new Vector3(0, 1.25f, 0), staff);
                r.Draw(Models.Tidestone, Matrix.CreateScale(0.8f) * Matrix.CreateRotationY(W.Time * 2) * Matrix.CreateTranslation(tip), flash: 0.3f);
            }
        }
        if (Warded)
        {
            // the season he holds, circling him as shards
            var c = Vault.Colour(Holds);
            for (int i = 0; i < 6; i++)
            {
                float a = W.Time * 2.2f + i * MathHelper.TwoPi / 6;
                var at = new Vector3(Pos.X + MathF.Cos(a) * 1.1f, _height + 0.7f + MathF.Sin(W.Time * 3 + i) * 0.15f, Pos.Y + MathF.Sin(a) * 1.1f);
                r.Draw(Models.WardShard, Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(at), c, 0.45f, false);
            }
        }
        if (down)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = W.Time * 5 + i * MathHelper.TwoPi / 3;
                r.Draw(Models.Cube, Matrix.CreateScale(0.12f) * Matrix.CreateRotationY(a * 2) * Matrix.CreateTranslation(Pos.X + MathF.Cos(a) * 0.6f, 1.3f, Pos.Y + MathF.Sin(a) * 0.6f), Pal.Gold, 0.4f, false);
            }
        }
        if (State == S.Breaking && !StonesHome)
            for (int i = 0; i < StoneKinds.Length; i++)
                r.Draw(Pickup.MeshFor(StoneKinds[i]), Matrix.CreateRotationY(W.Time * 2 + i) * Matrix.CreateTranslation(StoneAt(i)), flash: 0.4f);
    }
}

/// <summary>The five sockets along the Turning Core's north wall, empty until the stones break free of Corvin.</summary>
public sealed class CoreSockets : Entity
{
    private readonly Func<GameWorld, bool> _filled;
    public readonly Vector2[] Spots;

    public CoreSockets(Vector2[] spots, Func<GameWorld, bool> filled)
    {
        Spots = spots;
        Pos = spots[spots.Length / 2];
        Radius = 0.01f;
        _filled = filled;
    }

    public override void Draw(Renderer3D r)
    {
        bool full = _filled(W);
        for (int i = 0; i < Spots.Length; i++)
        {
            var p = Spots[i];
            r.DrawShadow(new Vector3(p.X, 0, p.Y), 0.38f);
            r.Draw(Models.CoreSocket, Matrix.CreateTranslation(p.X, 0, p.Y));
            if (!full) continue;
            float bob = MathF.Sin(W.Time * 2f + i) * 0.05f;
            r.Draw(Pickup.MeshFor(CorvinSeasonbound.StoneKinds[i]), Matrix.CreateRotationY(W.Time * 0.9f + i) * Matrix.CreateTranslation(p.X, 0.75f + bob, p.Y), flash: 0.3f);
        }
    }
}

/// <summary>Corvin once he's beaten: an ordinary crow, a good deal smaller and a great deal sorrier, sitting by the sockets.</summary>
public sealed class SorryCrow : Entity
{
    public SorryCrow(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.3f;
        Facing = 0;
    }

    public override void Update(float dt)
    {
        var to = W.Player.Pos - Pos;
        if (to.LengthSquared() < 25) Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(AngleOf(to) - Facing) * MathF.Min(1, dt * 3));
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.35f);
        var root = Matrix.CreateRotationX(0.25f) * Root(0.55f); // head hung low
        r.Draw(Models.CorvinBody, root);
        r.Draw(Models.CorvinWing, Matrix.CreateRotationZ(-0.15f) * Matrix.CreateTranslation(0.3f, 0.85f, 0) * root);
        r.Draw(Models.CorvinWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(0.15f) * Matrix.CreateTranslation(-0.3f, 0.85f, 0) * root);
        r.Draw(Models.CorvinHead, Matrix.CreateRotationX(0.3f) * Matrix.CreateTranslation(0, 1.12f, 0.02f) * root);
    }
}
