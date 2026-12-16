using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// Ottilie's ferry: a punt tied up at Reedholm's jetty that carries Pip down the brook to the Mirewood, and the one
/// waiting at the Mirewood's landing that takes him back.
/// </summary>
public sealed class Ferry : Entity
{
    private readonly bool _toMirewood;

    /// <param name="yaw">Which way the punt lies: 0 along Z, a quarter turn along X.</param>
    public Ferry(Vector2 pos, float yaw, bool toMirewood)
    {
        Pos = pos;
        Facing = yaw;
        _toMirewood = toMirewood;
        Solid = true;
        Radius = 0.6f;
    }

    public override bool CanInteract => W.Player.State == Player.St.Normal && !W.Player.Swimming;
    public override string InteractLabel => "Ferry";

    public override void Interact()
    {
        var play = W.App.Play;
        PlaySound("talk");
        if (_toMirewood)
        {
            bool flood = W.Save.Has("got:galestone") && !W.Save.Has("got:tidestone");
            string ask = flood ? "The brook's so high it'd carry us to the Mirewood on its own. Hop in, if you're going." : "Down the brook to the Mirewood? Hop in, and mind the pole.";
            play.Ask("Ottilie", ask, new[] { "All aboard", "Not now" }, i => { if (i == 0) Go("mirewood", Mirewood.ArrivalPos, Entity.AngleOf(new Vector2(1, 0))); });
        }
        else
            play.Ask("", "Ottilie's ferry is tied up at the landing. Back up the brook to Reedholm?", new[] { "Back to Reedholm", "Stay" },
                i => { if (i == 0) Go("mossbrook", Mirewood.JettyPos, 0); });
    }

    private void Go(string map, Vector2 pos, float facing)
    {
        W.App.Audio.Play("splash");
        W.App.Play.WarpTo(map, pos, facing);
    }

    public override void Draw(Renderer3D r)
    {
        float bob = MathF.Sin(W.Time * 1.4f + Pos.X) * 0.03f;
        float roll = MathF.Sin(W.Time * 1.1f + Pos.Y) * 0.03f;
        r.Draw(Models.Punt, Matrix.CreateRotationZ(roll) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, -0.12f + bob, Pos.Y));
    }
}

/// <summary>
/// One of the Mirewood's three ferry lanterns, blown out by the marsh lights. Pip lights it with a touch; lit, it
/// keeps the marsh lights away from the water round it (<see cref="MarshLight.LanternRange"/>). Fen's errand.
/// </summary>
public sealed class FerryLantern : Entity
{
    public readonly string Id;
    private float _flicker;

    public FerryLantern(string id, Vector2 pos)
    {
        Id = id;
        Pos = pos;
        Solid = true;
        Radius = 0.3f;
    }

    public bool Lit => W.Save.Has(Mirewood.LitFlag(Id));
    public override bool CanInteract => !Lit && W.Player.State == Player.St.Normal;
    public override string InteractLabel => "Light";
    private Vector3 Glass => new(Pos.X + 0.34f, 1.07f, Pos.Y);

    public override void Interact()
    {
        if (Lit) return;
        W.Save.Set(Mirewood.LitFlag(Id));
        PlaySound("secret");
        W.Burst(Glass, Models.LanternGold, 14, 2f, 0.07f, true);
        int n = Mirewood.Lit(W.Save);
        W.App.Play.Toast(n >= Mirewood.LanternIds.Length ? "The last ferry lantern is lit! Tell Fen." : $"A ferry lantern is lit! {n} of {Mirewood.LanternIds.Length}.");
        // the marsh lights near it shy away at once
        foreach (var l in W.All<MarshLight>()) if (!l.Dead && Vector2.Distance(l.Pos, Pos) < MarshLight.LanternRange) l.Shy();
    }

    public override void Update(float dt)
    {
        _flicker = MathF.Sin(W.Time * 7 + Pos.X) * 0.06f + MathF.Sin(W.Time * 13 + Pos.Y) * 0.04f;
        if (Lit && W.Rng.NextDouble() < 0.03)
            W.Particles.Add(new Particle { Pos = Glass + new Vector3(0, 0.1f, 0), Vel = new Vector3(0, 0.5f, 0), Color = Models.LanternGold, Size = 0.04f, Life = 0.8f, MaxLife = 0.8f, Gravity = 0 });
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.3f, 0.6f);
        r.Draw(Models.FerryLantern, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
        var at = Matrix.CreateTranslation(Glass);
        if (Lit)
        {
            r.Draw(Models.LanternGlass, at, flash: 0.35f + _flicker, outline: false);
            r.Draw(Models.LanternGlass, Matrix.CreateScale(1.9f + _flicker * 2) * at, flash: 0.3f, outline: false, alpha: 0.3f); // its glow
        }
        else r.Draw(Models.LanternGlass, at, new Color(80, 74, 70), outline: false);
    }
}

/// <summary>
/// A marsh light of the Mirewood: a soft glowing wisp that drifts over the water. When Pip comes near the water it
/// floats out over the deep and beckons, tugging him gently towards it, and if he lets himself be drawn to the edge
/// for a moment without the Flippers, in he goes (back to the bank, a little hurt) and it flits off pleased with
/// itself. Bright, nothing touches it; a gust from the Gale Fan or an arrow snuffs its glow, and while it flickers low,
/// dim and dizzy, the sword finds it. The shield braces Pip against the tug. It keeps away from a lit ferry lantern.
/// </summary>
public sealed class MarshLight : Enemy, IPosable
{
    public enum S { Drift, Lure, Snuffed, Flee }
    public S State = S.Drift;
    /// <summary>Times it has beckoned, times it pulled Pip into the water, and times it was snuffed (for the tests).</summary>
    public int Lures, Plunges, Snuffs;

    public const float SeeRange = 5.5f, TugStrength = 2.4f, SnuffTime = 3.2f, TeeterTime = 0.9f, LanternRange = 6f, LureTime = 4f;

    private Vector2 _wander;
    private float _bob, _orbit, _teeter;
    private readonly Rig _rig = new(Models.MarshLightRig);
    private static readonly int Glow = Models.MarshLightRig["glow"], Core = Models.MarshLightRig["core"], MoteA = Models.MarshLightRig["moteA"],
        MoteB = Models.MarshLightRig["moteB"], MoteC = Models.MarshLightRig["moteC"], Tail = Models.MarshLightRig["tail"];

    public MarshLight(Vector2 pos)
    {
        Pos = pos;
        Hp = 2;
        Radius = 0.3f;
        ContactDamage = 0;
        DropChance = 0.6f;
    }

    public override bool Flies => true;
    public override bool SkimsWater => true;
    protected override float GustPush => 0;
    public bool Bright => State != S.Snuffed;
    /// <summary>How hard it is tugging Pip just now (for the tests).</summary>
    public bool Tugging { get; private set; }

    public override void Added()
    {
        base.Added();
        _wander = Pos;
        _bob = (Pos.X * 0.7f + Pos.Y * 0.3f) % 6;
        T = 0.8f + (Pos.X * 0.37f + Pos.Y * 0.23f) % 1.0f;
    }

    protected override bool Vulnerable(Hit hit) => State == S.Snuffed || hit.Kind == HitKind.Explosion;
    protected override bool OnHooked(Hit hit) => State == S.Snuffed && base.OnHooked(hit);

    public override bool TakeHit(Hit hit)
    {
        // an arrow through its glow snuffs it, like a gust
        if (!Dead && Bright && hit.Kind == HitKind.Arrow) { Snuff(hit.From); return true; }
        return base.TakeHit(hit);
    }

    protected override bool OnGust(Hit hit)
    {
        if (!Bright) return false;
        Snuff(hit.From);
        return true;
    }

    private void Snuff(Vector2 from)
    {
        State = S.Snuffed;
        T = SnuffTime;
        Snuffs++;
        Tugging = false;
        _teeter = 0;
        var away = Pos - from;
        if (away.LengthSquared() > 0.0001f) Knock = Vector2.Normalize(away) * 2.5f;
        Flash = 0.4f;
        PlaySound("shut", 0.6f);
        W.Burst(new Vector3(Pos.X, Y, Pos.Y), new Color(150, 170, 150), 10, 1.6f, 0.07f, true);
    }

    /// <summary>A ferry lantern was lit near it: it flits away.</summary>
    public void Shy()
    {
        if (!Bright) return;
        State = S.Flee;
        T = 2.5f;
        Tugging = false;
    }

    private bool NearLitLantern(Vector2 p) => W.All<FerryLantern>().Any(l => l.Lit && Vector2.Distance(l.Pos, p) < LanternRange);

    /// <summary>The middle of the deep water nearest Pip, at least a tile out from him: where it hovers to beckon.</summary>
    private bool LureSpot(Vector2 p, out Vector2 spot)
    {
        spot = Vector2.Zero;
        float best = float.MaxValue;
        int px = (int)MathF.Floor(p.X), py = (int)MathF.Floor(p.Y);
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                if (W.Map[px + dx, py + dy] != Tile.Water) continue;
                var c = new Vector2(px + dx + 0.5f, py + dy + 0.5f);
                float d = Vector2.Distance(c, p);
                if (d < 1.2f || d >= best) continue;
                best = d;
                spot = c;
            }
        return best < 3.2f;
    }

    public override void Update(float dt)
    {
        _bob += dt;
        _orbit += dt * (Bright ? 2.6f : 0.6f);
        Y = Bright ? 0.85f + MathF.Sin(_bob * 2.1f) * 0.12f : 0.45f + MathF.Sin(_bob * 5f) * 0.04f;
        Tugging = false;
        if (GalleryPose != null) { Animate(dt); return; }
        if (BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        bool pipFree = P.State is Player.St.Normal or Player.St.Swing or Player.St.Bow or Player.St.Fan && P.Invuln <= 0;
        bool sees = dist < SeeRange && pipFree && !NearLitLantern(P.Pos) && !NearLitLantern(Pos);
        switch (State)
        {
            case S.Drift:
            {
                if (Vector2.Distance(Pos, _wander) < 0.3f || T < -3) _wander = Home + RandomDir() * 2.0f;
                var aim = _wander - Pos;
                // a lit lantern near its home: it keeps out of the light
                var lamp = W.All<FerryLantern>().FirstOrDefault(l => l.Lit && Vector2.Distance(l.Pos, Pos) < LanternRange);
                if (lamp != null) aim = Pos - lamp.Pos;
                W.Move(this, Vector2.Normalize(aim + new Vector2(0.001f, 0)) * 1.0f * dt);
                TurnTowards(sees ? to : aim, dt, 3);
                if (T <= 0 && sees && LureSpot(P.Pos, out _))
                {
                    State = S.Lure;
                    T = LureTime;
                    Lures++;
                    PlaySound("charge", 0.4f);
                }
                break;
            }
            case S.Lure:
            {
                if (!sees || T <= 0 || !LureSpot(P.Pos, out var spot))
                {
                    State = S.Drift;
                    T = 2.5f;
                    _teeter = 0;
                    break;
                }
                var go = spot - Pos;
                if (go.Length() > 0.1f) W.Move(this, Vector2.Normalize(go) * MathF.Min(2.8f, go.Length() * 4) * dt);
                TurnTowards(to, dt, 6);
                // the tug: gently towards it (the player's own move keeps him out of water he can't swim in)
                var pull = Pos - P.Pos;
                if (pull.LengthSquared() < 0.01f) break;
                var dir = Vector2.Normalize(pull);
                P.Drift += dir * TugStrength;
                Tugging = true;
                // held at the very edge of deep water, unbraced and unable to swim, over he goes
                var edge = P.Pos + dir * (P.Radius + 0.2f);
                if (!P.CanSwim && !P.Blocking && W.TileAt(edge) == Tile.Water)
                {
                    _teeter += dt;
                    if (_teeter >= TeeterTime)
                    {
                        P.Plunge();
                        Plunges++;
                        _teeter = 0;
                        State = S.Flee;
                        T = 4f;
                        PlaySound("talk", 0.5f); // a giggle
                    }
                }
                else _teeter = MathF.Max(0, _teeter - dt);
                break;
            }
            case S.Snuffed:
                W.Move(this, Vector2.Normalize(Home - Pos + new Vector2(0.001f, 0)) * 0.4f * dt);
                if (W.Rng.NextDouble() < 0.08) W.Burst(new Vector3(Pos.X, Y + 0.3f, Pos.Y), Pal.Gold, 1, 1, 0.05f, true);
                if (T <= 0)
                {
                    State = S.Drift;
                    T = 1.5f;
                    W.Burst(new Vector3(Pos.X, Y, Pos.Y), Models.MarshGlow, 8, 1.6f, 0.06f, true);
                }
                break;
            case S.Flee:
            {
                var away = dist > 0.01f ? -to / dist : RandomDir();
                if (Vector2.Distance(Pos, Home) > 6) away = Vector2.Normalize(Home - Pos + new Vector2(0.001f, 0));
                W.Move(this, away * 3.2f * dt);
                TurnTowards(away, dt, 6);
                if (T <= 0) { State = S.Drift; T = 2f; }
                break;
            }
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Drift, Lure, Snuffed, Flee, Hurt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0) return Look.Hurt;
        return State switch
        {
            S.Lure => Look.Lure,
            S.Snuffed => Look.Snuffed,
            S.Flee => Look.Flee,
            _ => Look.Drift,
        };
    }

    private void Animate(float dt)
    {
        bool still = GalleryPose != null;
        float t = still ? 0.6f : _bob, orbit = still ? 0.8f : _orbit;
        var g = _rig.Target.Clear();
        float rate = 10;
        g.Set(MoteA, 0, orbit).Set(MoteB, 0, orbit).Set(MoteC, 0, orbit);
        switch (Current())
        {
            case Look.Drift:
                g.Scale(Glow, 1 + MathF.Sin(t * 3) * 0.05f);
                g.Scale(Core, 1 + MathF.Sin(t * 3 + 1) * 0.08f);
                g.Set(Tail, MathF.Sin(t * 2) * 0.2f, MathF.Sin(t * 1.6f) * 0.4f);
                break;
            case Look.Lure:
                // swelling and leaning in, its motes reaching out like a beckoning hand
                g.Scale(Glow, 1.15f + MathF.Sin(t * 6) * 0.06f).Set(Glow, 0.25f);
                g.Scale(Core, 1.25f);
                g.Move(MoteA, 0, 0.05f, 0.22f).Move(MoteB, 0, 0.1f, 0.22f).Move(MoteC, 0, -0.02f, 0.22f);
                g.Set(Tail, 0.5f, MathF.Sin(t * 5) * 0.5f);
                break;
            case Look.Snuffed:
                // dim, shrunk and sagging, its motes drooping
                g.Scale(Glow, 0.72f, 0.62f, 0.72f).Set(Glow, 0, 0, MathF.Sin(t * 6) * 0.25f);
                g.Scale(Core, 0.6f);
                g.Move(MoteA, 0, -0.18f, 0).Move(MoteB, 0, -0.2f, 0).Move(MoteC, 0, -0.16f, 0);
                g.Set(Tail, -0.6f);
                rate = 16;
                break;
            case Look.Flee:
                // stretched long, darting away, its motes streaming behind
                g.Scale(Glow, 0.85f, 0.85f, 1.35f).Set(Glow, -0.3f);
                g.Move(MoteA, 0, 0, -0.3f).Move(MoteB, 0, 0, -0.32f).Move(MoteC, 0, 0, -0.28f);
                g.Set(Tail, 0, MathF.Sin(t * 14) * 0.6f);
                rate = 18;
                break;
            case Look.Hurt:
                g.Scale(Glow, 1.3f, 0.6f, 1.3f);
                g.Scale(Core, 0.5f);
                rate = 30;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.25f, Bright ? 0.25f : 0.45f);
        bool snuffed = GalleryPose != null ? GalleryPose == "snuffed" : !Bright;
        float glow = snuffed ? 0 : 0.35f + MathF.Sin(_bob * 4) * 0.08f;
        _rig.Draw(r, Root(), MathF.Max(Flash, glow), snuffed ? new Color(130, 150, 130) : null);
    }
}
