using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A rock crawler of Cinder Peak and Dagny's mine: a soft-bellied creature under plates of obsidian. It
/// plods about with its armour up (the sword and arrows glance off), then curls into a ball and rolls
/// straight at Pip, bouncing off the first wall it meets. A roll met by the shield, or a ball that hits a
/// second wall, leaves it on its back with its belly up, open to the sword; the hookshot flips it over
/// too, and a bomb hurts it anyway. It rights itself after a while.
/// </summary>
public sealed class RockCrawler : Enemy, IPosable
{
    public enum S { Walk, Curl, Roll, Uncurl, OnBack, Righting }
    public S State = S.Walk;
    /// <summary>Times it has been flipped, by each cause (for the tests).</summary>
    public int Blocked, Walled, Hooked;

    public const float SeeRange = 6.5f, CurlTime = 0.6f, RollSpeed = 7.5f, RollTime = 2.6f, BackTime = 2.8f;

    private Vector2 _dir, _wander, _lastPos;
    private int _bounces;
    private float _roll, _stride;
    private readonly Rig _rig = new(Models.CrawlerRig);
    private static readonly int Body = Models.CrawlerRig["body"], Head = Models.CrawlerRig["head"], ShellF = Models.CrawlerRig["shellF"],
        ShellM = Models.CrawlerRig["shellM"], ShellR = Models.CrawlerRig["shellR"], Ball = Models.CrawlerRig["ball"],
        Fl = Models.CrawlerRig["fl"], Fr = Models.CrawlerRig["fr"], Hl = Models.CrawlerRig["hl"], Hr = Models.CrawlerRig["hr"];

    public RockCrawler(Vector2 pos)
    {
        Pos = pos;
        Hp = 3;
        Radius = 0.42f;
        ContactDamage = 1;
        DropChance = 0.55f;
        _lastPos = pos;
    }

    public override void Added()
    {
        base.Added();
        _wander = Pos;
        T = 1.2f + (Pos.X * 0.29f + Pos.Y * 0.41f) % 1.5f;
    }

    public bool OnItsBack => State == S.OnBack;
    protected override float GustPush => State == S.Roll ? 0 : 5f;

    protected override bool Vulnerable(Hit hit) => State == S.OnBack || hit.Kind == HitKind.Explosion;

    protected override bool OnHooked(Hit hit)
    {
        if (State == S.OnBack) return false; // on its back the chain just hurts it
        Hooked++;
        Flip();
        return true;
    }

    protected override void OnDeflect(Hit hit)
    {
        // the blade skids off its plates
        if (hit.Source is Player p && hit.Kind == HitKind.Sword)
        {
            var away = p.Pos - Pos;
            if (away.LengthSquared() > 0.001f) W.Move(p, Vector2.Normalize(away) * 0.3f);
        }
    }

    /// <summary>Over on its back, legs waving, belly up.</summary>
    private void Flip()
    {
        State = S.OnBack;
        T = BackTime;
        ContactDamage = 0;
        PlaySound("bonk");
        W.Shake(0.12f);
        W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), new Color(160, 150, 150), 8, 2.4f, 0.1f);
    }

    public override void Update(float dt)
    {
        if (GalleryPose != null) { Animate(dt); return; }
        if (State != S.Roll && BaseUpdate(dt)) { Animate(dt); return; }
        T -= dt;
        var to = ToPlayer;
        float dist = to.Length();
        switch (State)
        {
            case S.Walk:
            {
                if (Vector2.Distance(Pos, _wander) < 0.3f || T < -2.5f) _wander = Home + RandomDir() * 2.2f;
                SteerMove(_wander - Pos, 1.1f, dt);
                TurnTowards(_wander - Pos, dt, 3);
                if (T <= 0 && dist < SeeRange && P.State != Player.St.Dead && W.InCurrentRoom(Pos))
                {
                    State = S.Curl;
                    T = CurlTime;
                    PlaySound("draw");
                }
                break;
            }
            case S.Curl:
                TurnTowards(to, dt, 10);
                if (T <= 0)
                {
                    _dir = dist > 0.01f ? to / dist : FacingDir;
                    Facing = AngleOf(_dir);
                    State = S.Roll;
                    T = RollTime;
                    _bounces = 0;
                    ContactDamage = 0; // the roll decides what happens when it reaches Pip
                    PlaySound("roll");
                }
                break;
            case S.Roll:
            {
                if (Knock.LengthSquared() > 0.01f) { W.Move(this, Knock * dt); Knock *= MathF.Pow(0.004f, dt); }
                var (bx, by) = W.Move(this, _dir * RollSpeed * dt);
                _roll += RollSpeed * dt / 0.42f;
                if (W.Rng.NextDouble() < 0.35) W.Burst(new Vector3(Pos.X, 0.08f, Pos.Y), new Color(120, 110, 110), 1, 1.2f, 0.07f);
                var p = P;
                if (Vector2.Distance(p.Pos, Pos) < Radius + p.Radius + 0.05f && p.State != Player.St.Dead && p.Y < 0.35f)
                {
                    var toMe = Pos - p.Pos;
                    bool blocked = p.Blocking && toMe.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toMe), p.FacingDir) > (W.Save.Wearing("guard") ? -0.2f : 0.4f);
                    if (blocked)
                    {
                        Blocked++;
                        W.App.Audio.Play("block");
                        W.Burst(new Vector3(p.Pos.X, 0.5f, p.Pos.Y) + new Vector3(p.FacingDir.X, 0, p.FacingDir.Y) * 0.35f, Pal.Gold, 8, 3f, 0.07f, true);
                        Knock = -_dir * 6f;
                        Flip();
                    }
                    else
                    {
                        p.TakeHit(new Hit { Damage = 1, Kind = HitKind.Contact, From = Pos, Source = this });
                        _dir = -_dir; // it rebounds off Pip and rolls on
                        W.Move(this, _dir * 0.3f);
                    }
                    break;
                }
                if (bx || by)
                {
                    if (_bounces == 0)
                    {
                        // off the first wall it meets
                        _bounces = 1;
                        if (bx) _dir.X = -_dir.X;
                        if (by) _dir.Y = -_dir.Y;
                        Facing = AngleOf(_dir);
                        PlaySound("clink");
                        W.Burst(new Vector3(Pos.X + _dir.X * -0.4f, 0.4f, Pos.Y + _dir.Y * -0.4f), Models.Ember, 6, 2f, 0.06f, true);
                    }
                    else
                    {
                        // a second wall, hard: over it goes
                        Walled++;
                        Flip();
                    }
                    break;
                }
                if (T <= 0) { State = S.Uncurl; T = 0.4f; ContactDamage = 1; }
                break;
            }
            case S.Uncurl:
                if (T <= 0) { State = S.Walk; T = 1.6f; ContactDamage = 1; }
                break;
            case S.OnBack:
                if (W.Rng.NextDouble() < 0.08) W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), Pal.Gold, 1, 1, 0.06f, true);
                if (T <= 0) { State = S.Righting; T = 0.4f; PlaySound("land"); }
                break;
            case S.Righting:
                if (T <= 0) { State = S.Walk; T = 1.4f; ContactDamage = 1; }
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ poses
    private enum Look { Walk, Curl, Roll, OnBack, Righting, Hurt }

    public IReadOnlyList<string> Poses { get; } = Enum.GetNames<Look>().Select(n => n.ToLowerInvariant()).ToArray();
    public string GalleryPose { get; set; }

    private Look Current()
    {
        if (GalleryPose != null) return Enum.Parse<Look>(GalleryPose, true);
        if (HurtTime > 0) return Look.Hurt;
        return State switch
        {
            S.Curl or S.Uncurl => Look.Curl,
            S.Roll => Look.Roll,
            S.OnBack => Look.OnBack,
            S.Righting => Look.Righting,
            _ => Look.Walk,
        };
    }

    private void Animate(float dt)
    {
        float moved = Vector2.Distance(Pos, _lastPos);
        _lastPos = Pos;
        if (moved < 1f) _stride += moved * 9f;
        bool still = GalleryPose != null;
        float t = still ? 0.4f : W.Time + Pos.X;
        float ph = still ? 0.8f : _stride;
        var g = _rig.Target.Clear();
        float rate = 14;
        g.Scale(Ball, 0);
        switch (Current())
        {
            case Look.Walk:
            {
                // a plod: legs in pairs, the plates rocking a little, head nodding
                float a = MathF.Sin(ph), b = -a;
                g.Set(Fl, a * 0.5f).Set(Hr, a * 0.5f).Set(Fr, b * 0.5f).Set(Hl, b * 0.5f);
                g.Set(Body, 0, 0, MathF.Sin(ph) * 0.05f);
                g.Set(Head, MathF.Sin(t * 3) * 0.1f, MathF.Sin(t * 1.3f) * 0.2f);
                break;
            }
            case Look.Curl:
                // rolling up: head tucked under, the end plates folding in, legs drawn up
                g.Set(Head, 1.3f).Move(Head, y: -0.1f, z: -0.12f);
                g.Set(ShellF, 0.7f).Set(ShellR, -0.7f).Move(ShellF, y: -0.05f, z: -0.08f).Move(ShellR, y: -0.05f, z: 0.08f);
                foreach (int leg in new[] { Fl, Fr, Hl, Hr }) g.Scale(leg, 0.3f);
                g.Scale(Body, 0.9f, 1.0f, 0.75f);
                rate = 18;
                break;
            case Look.Roll:
                // all ball, turning over and over the way it rolls
                g.Scale(Body, 0);
                g.Scale(Ball, 1).Set(Ball, still ? 0.6f : _roll);
                rate = 40;
                break;
            case Look.OnBack:
            {
                // flipped over, belly to the sky, legs waving helplessly
                g.Set(Body, 0, 0, MathF.PI).Move(Body, y: 0.42f);
                float w = MathF.Sin(t * 14);
                g.Set(Fl, w * 0.6f).Set(Hr, w * 0.6f).Set(Fr, -w * 0.6f).Set(Hl, -w * 0.6f);
                g.Set(Head, -0.3f + MathF.Sin(t * 5) * 0.2f);
                foreach (int sh in new[] { ShellF, ShellM, ShellR }) g.Scale(sh, 1, 0.5f, 1); // the plates flat underneath, the soft belly on top
                break;
            }
            case Look.Righting:
                // rocking over onto its feet
                g.Set(Body, 0, 0, MathF.PI * 0.45f).Move(Body, y: 0.25f);
                g.Set(Fl, -0.8f).Set(Fr, 0.8f);
                rate = 20;
                break;
            case Look.Hurt:
                g.Set(Body, 0, 0, MathF.PI).Move(Body, y: 0.48f);
                g.Set(Fl, 1f).Set(Fr, -1f).Set(Hl, 1f).Set(Hr, -1f).Set(Head, -0.6f);
                g.Scale(Body, 1.1f, 0.9f, 1.1f);
                foreach (int sh in new[] { ShellF, ShellM, ShellR }) g.Scale(sh, 1, 0.5f, 1);
                rate = 30;
                break;
        }
        if (still) _rig.Snap();
        else _rig.Ease(dt, rate);
    }

    public override void Draw(Renderer3D r)
    {
        Shadow(r, 0.5f);
        var look = Current();
        float flash = look == Look.Curl && State == S.Curl ? MathF.Max(Flash, 0.12f + MathF.Sin(W.Time * 30) * 0.06f) : Flash;
        _rig.Draw(r, Root(), flash);
    }
}

/// <summary>
/// A lever by a junction in a mine-cart line. Struck with the sword (or an arrow, from across a gap), it
/// throws the points: a cart coming up the trunk goes down the other branch. An arrow painted on the
/// junction shows which way. A cart coming the other way, off either branch, always takes the trunk.
/// </summary>
public sealed class PointsLever : Entity
{
    public readonly Point Junction, Trunk, BranchA, BranchB;
    /// <summary>Set to the second branch.</summary>
    public bool Thrown;
    private float _cool, _arm;

    public PointsLever(Vector2 pos, Point junction, Point trunk, Point branchA, Point branchB)
    {
        Pos = pos;
        Junction = junction;
        Trunk = trunk;
        BranchA = branchA;
        BranchB = branchB;
        Solid = true;
        Radius = 0.3f;
    }

    public Point Branch => Thrown ? BranchB : BranchA;
    public override bool Hittable => true;
    public override bool BlocksArrows => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind is not (HitKind.Sword or HitKind.Arrow or HitKind.Hook) || _cool > 0) return false;
        Thrown = !Thrown;
        _cool = 0.4f;
        PlaySound("switch");
        W.Burst(new Vector3(Pos.X, 0.8f, Pos.Y), Pal.Gold, 6, 2f, 0.06f, true);
        return true;
    }

    public override void Update(float dt)
    {
        _cool = MathF.Max(0, _cool - dt);
        _arm = MathHelper.Lerp(_arm, Thrown ? 0.6f : -0.6f, MathF.Min(1, dt * 14));
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.3f, 0.6f);
        r.Draw(Models.LeverBase, Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
        r.Draw(Models.LeverArm, Matrix.CreateRotationZ(_arm) * Matrix.CreateTranslation(Pos.X, 0.4f, Pos.Y));
        float a = MathF.Atan2(Branch.X - Junction.X, Branch.Y - Junction.Y);
        r.Draw(Models.PointsArrow, Matrix.CreateRotationY(a) * Matrix.CreateTranslation(Junction.X + 0.5f, 0, Junction.Y + 0.5f), outline: false);
    }
}

/// <summary>
/// A mine cart, waiting at the end of a line. Pip climbs in (talk to it) and it rolls along the track,
/// over drops and lava, round its bends and through any points the way their lever is set, to the end of
/// the line, where he hops out. It waits there to take him back.
/// </summary>
public sealed class MineCart : Entity
{
    public const float Speed = 5.5f;
    private Point _tile, _next, _dir;
    private float _t, _rattle;
    public bool Moving { get; private set; }
    public int Rides;

    public MineCart(Point tile)
    {
        _tile = tile;
        Pos = Centre(tile);
        Solid = true;
        Radius = 0.45f;
    }

    private static Vector2 Centre(Point p) => new(p.X + 0.5f, p.Y + 0.5f);
    public Point Tile => _tile;

    public override bool CanInteract => !Moving && W.Player.State == Player.St.Normal;
    public override string InteractLabel => "Ride";

    /// <summary>The rail tiles next to one.</summary>
    public static IEnumerable<Point> Neighbours(Map m, Point p)
    {
        foreach (var d in new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) })
        {
            var q = new Point(p.X + d.X, p.Y + d.Y);
            if (m.Rails.Contains(q)) yield return q;
        }
    }

    /// <summary>Every end of the line in the network a cart stands on (for the trap search: every way a cart can go).</summary>
    public static List<Point> Ends(Map m, Point start)
    {
        var seen = new HashSet<Point> { start };
        var q = new Queue<Point>();
        q.Enqueue(start);
        var ends = new List<Point>();
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            var n = Neighbours(m, p).ToList();
            if (n.Count <= 1) ends.Add(p);
            foreach (var x in n)
                if (seen.Add(x)) q.Enqueue(x);
        }
        return ends;
    }

    public override void Interact()
    {
        var first = Neighbours(W.Map, _tile).FirstOrDefault(new Point(-999, -999));
        if (first.X == -999) return;
        _dir = new Point(first.X - _tile.X, first.Y - _tile.Y);
        _next = first;
        _t = 0;
        Moving = true;
        Solid = false;
        Facing = AngleOf(new Vector2(_dir.X, _dir.Y));
        Rides++;
        W.Player.Board(Pos, Facing);
        PlaySound("roll");
    }

    /// <summary>Where the cart goes from the tile it has just reached, having come from <paramref name="came"/>; null at the end of the line.</summary>
    private Point? NextTile(Point came)
    {
        var n = Neighbours(W.Map, _tile).Where(p => p != came).ToList();
        if (n.Count == 0) return null;
        var lever = W.All<PointsLever>().FirstOrDefault(l => l.Junction == _tile);
        if (lever != null)
        {
            var trunk = lever.Trunk;
            if (came == trunk) return lever.Branch;
            if (n.Contains(trunk)) return trunk;
        }
        var ahead = new Point(_tile.X + _dir.X, _tile.Y + _dir.Y);
        return n.Contains(ahead) ? ahead : n[0];
    }

    public override void Update(float dt)
    {
        _rattle = MathF.Max(0, _rattle - dt);
        if (!Moving) return;
        var p = W.Player;
        _t += Speed * dt;
        while (_t >= 1)
        {
            _t -= 1;
            var came = _tile;
            _tile = _next;
            var nx = NextTile(came);
            if (nx == null)
            {
                Stop();
                return;
            }
            var turn = new Point(nx.Value.X - _tile.X, nx.Value.Y - _tile.Y);
            if (turn != _dir) { _rattle = 0.25f; PlaySound("clink", 0.5f); }
            _dir = turn;
            _next = nx.Value;
        }
        Pos = Vector2.Lerp(Centre(_tile), Centre(_next), _t);
        Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(AngleOf(new Vector2(_dir.X, _dir.Y)) - Facing) * MathF.Min(1, dt * 12));
        if (p.State == Player.St.Ride) { p.Pos = Pos; p.Facing = Facing; }
        if (W.Rng.NextDouble() < 0.2) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), Models.Ember, 1, 1.4f, 0.05f, true);
    }

    /// <summary>The end of the line: the cart stops, and Pip hops out ahead of it, or to one side.</summary>
    private void Stop()
    {
        Moving = false;
        _t = 0;
        Pos = Centre(_tile);
        Solid = true;
        PlaySound("land");
        W.Shake(0.1f);
        var p = W.Player;
        if (p.State != Player.St.Ride) return;
        var d = new Vector2(_dir.X, _dir.Y);
        var side = new Vector2(-d.Y, d.X);
        foreach (var off in new[] { d, side, -side, -d })
        {
            var at = Pos + off * 0.95f;
            var tile = W.TileAt(at);
            if (Map.IsSolid(tile) || Map.IsHole(tile) || W.Map.Rails.Contains(new Point((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)))) continue;
            if (W.BoxBlocked(at, p.Radius, p)) continue;
            p.LeaveCart(at);
            p.Facing = AngleOf(off);
            return;
        }
        p.LeaveCart(Pos + d * 0.95f); // nowhere better: shouldn't happen on a line built right
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.55f, 0.6f);
        float shake = Moving ? MathF.Sin(W.Time * 40) * 0.015f + (_rattle > 0 ? MathF.Sin(W.Time * 70) * 0.03f : 0) : 0;
        r.Draw(Models.MineCart, Matrix.CreateRotationZ(shake) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, 0.05f, Pos.Y));
    }
}
