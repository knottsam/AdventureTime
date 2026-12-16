using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

public sealed class Particle
{
    public Vector3 Pos, Vel;
    public Color Color;
    public float Size, Life, MaxLife, Gravity = 9f;
    public bool Glow;
}

public sealed class Camera
{
    public Vector3 Target;
    public float Pitch = MathHelper.ToRadians(56);
    public float Distance = 15.5f;
    public float Fov = MathHelper.ToRadians(38);
    public Vector2 Shake;
    public float ShakeTime;

    public Vector3 Position => Target + new Vector3(0, MathF.Sin(Pitch), MathF.Cos(Pitch)) * Distance + new Vector3(Shake.X, Shake.Y, 0);

    public Matrix View => Matrix.CreateLookAt(Position, Target + new Vector3(Shake.X, Shake.Y, 0), Vector3.Up);

    public Matrix Projection(float aspect) => Matrix.CreatePerspectiveFieldOfView(Fov, aspect, 0.5f, 80f);

    /// <summary>Roughly half the width and depth of the ground on screen around the target (the view is 16:9; depth is foreshortened by the pitch).</summary>
    public Vector2 GroundHalfSize
    {
        get
        {
            float h = Distance * MathF.Tan(Fov / 2);
            return new Vector2(h * PipApp.ViewW / PipApp.ViewH, h / MathF.Sin(Pitch));
        }
    }
}

/// <summary>The playable world: the current map, its entities, the hero and the camera.</summary>
public sealed class GameWorld : IDisposable
{
    public readonly PipApp App;
    public Map Map;
    public StaticBatch Static;
    public readonly List<Entity> Entities = new();
    private readonly List<Entity> _added = new();
    public Player Player;
    public readonly Camera Camera = new();
    public readonly List<Particle> Particles = new();
    public float Time;
    /// <summary>The random sequence for drops and fights: restarted for each map as it loads (see MapSeed).</summary>
    public Random Rng = new(1234);

    // Dungeon room handling
    public Point CurrentRoom = new(-1, -1);
    public Point PrevRoom = new(-1, -1);
    public float RoomTransition; // > 0 while the camera pans between rooms
    private Vector3 _transFrom, _transTo;
    public Vector2 RoomEntryPos; // where to respawn after falling into a pit
    public float RoomEntryFacing;
    public event Action<Point> RoomEntered;

    public SaveData Save => App.Save;
    public float HitStop;
    public bool HidePlayer;     // title screen: no hero
    public bool FreezePlayer;   // ending: hero stands still
    public Vector3? CameraOverride;
    /// <summary>False for the title and ending scenes, which always show the lands in colour.</summary>
    public bool AllowGrey = true;

    public GameWorld(PipApp app)
    {
        App = app;
    }

    public void Load(MapDef def, Vector2 playerPos, float facing)
    {
        Static?.Dispose();
        Entities.Clear();
        _added.Clear();
        Particles.Clear();
        RoomEntered = null;
        RoomDark = null;
        Map = def.Map;
        Rng = new Random(MapSeed(Map.Name));
        // while Corvin has the stones, the colour drains out of every land (but not the dungeons and caves)
        Map.Greyed = AllowGrey && !Map.IsDungeon && Vault.ColourGone(Save);
        Static = Map.BuildStatic(App.Renderer);
        Player = new Player();
        Player.Pos = playerPos;
        Player.Facing = facing;
        Add(Player);
        foreach (var e in def.Entities) Add(e);
        FlushAdded();
        def.OnLoad?.Invoke(this);
        CurrentRoom = new Point(-1, -1);
        RoomTransition = 0;
        UpdateRoom(true);
        Camera.Target = CameraGoal();
        RoomEntryPos = playerPos;
        RoomEntryFacing = facing;
    }

    /// <summary>The pack's map page fills in with whatever of a land has been on screen.</summary>
    private void Explore()
    {
        if (Map.IsDungeon || !Maps.Lands.Contains(Map.Name) || App.Play?.World != this || HidePlayer) return;
        int b = SaveData.ExploreBlock, bw = (Map.W + b - 1) / b, bh = (Map.H + b - 1) / b;
        var c = Camera.Target;
        for (int by = (int)MathF.Floor((c.Z - 6) / b); by <= (int)MathF.Floor((c.Z + 6) / b); by++)
        for (int bx = (int)MathF.Floor((c.X - 10) / b); bx <= (int)MathF.Floor((c.X + 10) / b); bx++)
            Save.Explore(Map.Name, bx, by, bw, bh);
    }

    private readonly Dictionary<string, int> _loads = new();

    /// <summary>
    /// Each map starts its own random sequence when it loads, from its name and how many times it has been
    /// loaded: what happens in one land (a tree moved, a fight changed) can't change the drops in another.
    /// </summary>
    private int MapSeed(string name)
    {
        _loads.TryGetValue(name, out int n);
        _loads[name] = n + 1;
        return Seed = SeedFor(name, n);
    }

    /// <summary>The seed the current map's random sequence started from.</summary>
    public int Seed { get; private set; }

    /// <summary>The seed for a map's nth load (counting from 0).</summary>
    public static int SeedFor(string name, int load)
    {
        uint h = 2166136261; // FNV-1a: string.GetHashCode differs from run to run
        foreach (char c in name) h = (h ^ c) * 16777619;
        return (int)(h & 0x7FFFFFFF) ^ (load * 7919);
    }

    public void RebuildStatic()
    {
        Static?.Dispose();
        Static = Map.BuildStatic(App.Renderer);
    }

    public void Add(Entity e)
    {
        e.W = this;
        _added.Add(e);
    }

    private void FlushAdded()
    {
        if (_added.Count == 0) return;
        var batch = _added.ToArray();
        _added.Clear();
        Entities.AddRange(batch);
        foreach (var e in batch) e.Added();
    }

    public IEnumerable<T> All<T>() where T : Entity
    {
        foreach (var e in Entities)
            if (e is T t && !e.Dead) yield return t;
    }

    public bool IsActive(Entity e)
    {
        if (e.Persistent || e == Player) return true;
        if (Map.IsDungeon) return Map.RoomOf(e.Pos) == CurrentRoom;
        return Vector2.DistanceSquared(e.Pos, Player.Pos) < 22 * 22;
    }

    public bool NearRoom(Vector2 p, Point room, float margin)
    {
        var r = Map.RoomRect(room);
        return p.X > r.Left - margin && p.X < r.Right + margin && p.Y > r.Top - margin && p.Y < r.Bottom + margin;
    }

    public bool InCurrentRoom(Vector2 p) => !Map.IsDungeon || Map.RoomOf(p) == CurrentRoom;

    // ------------------------------------------------------------ update
    public void Update(float dt)
    {
        Time += dt;
        // placed sounds pan and fade by what's on screen
        App.Audio.SetView(new Vector2(Camera.Target.X, Camera.Target.Z), Camera.GroundHalfSize);
        FlushAdded();

        if (HitStop > 0)
        {
            // a split-second freeze when a blow lands makes hits feel weighty
            HitStop -= dt;
            UpdateParticles(dt);
            return;
        }

        if (RoomTransition > 0)
        {
            RoomTransition -= dt;
            float t = 1 - MathHelper.Clamp(RoomTransition / 0.55f, 0, 1);
            t = t * t * (3 - 2 * t);
            Camera.Target = Vector3.Lerp(_transFrom, _transTo, t);
            Player.TransitionWalk(dt);
            UpdateParticles(dt);
            return;
        }

        foreach (var e in Entities)
        {
            if (e.Dead || !IsActive(e)) continue;
            if (e == Player && (HidePlayer || FreezePlayer)) continue;
            if (e.Invuln > 0) e.Invuln -= dt;
            if (e.Flash > 0) e.Flash -= dt * 4;
            e.Update(dt);
        }
        Entities.RemoveAll(e => e.Dead);
        FlushAdded();

        UpdateRoom(false);
        UpdateParticles(dt);
        Explore();

        // camera
        var goal = CameraGoal();
        float k = 1 - MathF.Exp(-dt * 6f);
        if (RoomTransition <= 0) Camera.Target = Vector3.Lerp(Camera.Target, goal, k);
        if (Camera.ShakeTime > 0)
        {
            Camera.ShakeTime -= dt;
            float s = Camera.ShakeTime * 0.6f;
            Camera.Shake = new Vector2((float)(Rng.NextDouble() - 0.5) * s, (float)(Rng.NextDouble() - 0.5) * s);
        }
        else Camera.Shake = Vector2.Zero;

        // warps
        if (!Player.Dead && Player.CanWarp && !HidePlayer && !FreezePlayer)
        {
            int tx = (int)MathF.Floor(Player.Pos.X), ty = (int)MathF.Floor(Player.Pos.Y);
            foreach (var w in Map.Warps)
                if (w.Area.Contains(tx, ty))
                {
                    App.Play.WarpTo(w.TargetMap, w.TargetPos, w.TargetFacing);
                    break;
                }
        }
    }

    private void UpdateRoom(bool instant)
    {
        if (!Map.IsDungeon) return;
        var r = Map.RoomOf(Player.Pos);
        if (r == CurrentRoom) return;
        var old = CurrentRoom;
        PrevRoom = old;
        CurrentRoom = r;
        bool slide = !instant && old.X >= 0;
        // which way Pip crossed out of the old room (the rooms' names can't say: a big room is named by its corner)
        var d = Vector2.Zero;
        if (slide)
        {
            var o = Map.RoomRect(old);
            var p = Player.Pos;
            bool stepped = p.X > o.Left - 1 && p.X < o.Right + 1 && p.Y > o.Top - 1 && p.Y < o.Bottom + 1;
            if (stepped) d = p.X >= o.Right ? new Vector2(1, 0) : p.X < o.Left ? new Vector2(-1, 0) : p.Y >= o.Bottom ? new Vector2(0, 1) : new Vector2(0, -1);
            else d = new Vector2(r.X - old.X, r.Y - old.Y); // put somewhere further off (tests do this): head the way the rooms lie
            _transFrom = Camera.Target;
            // aim where Pip will be once the slide's short walk is done
            _transTo = CameraGoal(p + d * TransitionWalk);
            RoomTransition = 0.55f;
            Player.BeginTransition(d);
        }
        RoomEntryPos = Player.Pos;
        RoomEntryFacing = Player.Facing;
        // Respawn just inside the room, in the direction of travel.
        if (slide) RoomEntryPos = Player.Pos + d * 1.6f;
        Save.Set($"room:{Map.Name}:{r.X},{r.Y}");
        RoomEntered?.Invoke(r);
    }

    /// <summary>
    /// Puts Pip somewhere else in this map at once (stairs, a drop to the floor below): no slide and
    /// no reload, so everything Pip has done here stays done. The camera cuts to the new room.
    /// </summary>
    public void Relocate(Vector2 pos, float facing)
    {
        Player.Arrive(pos, facing);
        RoomTransition = 0;
        UpdateRoom(true);
        RoomEntryPos = pos;
        RoomEntryFacing = facing;
        Camera.Target = CameraGoal();
    }

    /// <summary>How far Pip walks during a room transition (0.55 s at 3.2 tiles a second).</summary>
    public const float TransitionWalk = 0.55f * 3.2f;

    public Vector3 CameraGoal() => CameraGoal(Player.Pos);

    private Vector3 CameraGoal(Vector2 pip)
    {
        if (CameraOverride.HasValue) return CameraOverride.Value;
        if (Map.IsDungeon)
        {
            // a one-cell room is framed whole; a big room scrolls with Pip but never looks past its own walls
            var r = Map.RoomRect(CurrentRoom);
            float cx = MathHelper.Clamp(pip.X, r.Left + Map.RoomW / 2f, r.Right - Map.RoomW / 2f);
            float cz = MathHelper.Clamp(pip.Y, r.Top + Map.RoomH / 2f, r.Bottom - Map.RoomH / 2f);
            return new Vector3(cx, 0, cz + 0.6f);
        }
        // follow the player, clamped so the map edge isn't overshot too much
        var p = pip;
        float halfW = 9.5f, halfTop = 4.5f, halfBottom = 6.5f;
        float x = MathHelper.Clamp(p.X, halfW, Map.W - halfW);
        float z = MathHelper.Clamp(p.Y, halfTop, Map.H - halfBottom);
        return new Vector3(x, 0, z);
    }

    // ------------------------------------------------------------ collision
    public bool BoxBlocked(Vector2 centre, float half, Entity self, bool ignoreEntities = false, bool forFlying = false)
    {
        int x0 = (int)MathF.Floor(centre.X - half), x1 = (int)MathF.Floor(centre.X + half - 0.0001f);
        int y0 = (int)MathF.Floor(centre.Y - half), y1 = (int)MathF.Floor(centre.Y + half - 0.0001f);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            var t = Map[x, y];
            if (t == Tile.Water && self is Player pl && (pl.Airborne || pl.CanSwim)) continue; // jumping over it, or swimming in it
            if (t == Tile.Water && self is Enemy sk && sk.SkimsWater) continue;
            if (forFlying ? Map.BlocksProjectiles(t) : Map.IsSolid(t)) return true;
            if (self is Enemy en && Map.IsHole(t) && !en.Flies && en.Blown <= 0) return true;
        }
        if (self is Enemy && Map.IsDungeon && Map.RoomOf(centre) != CurrentRoom) return true;
        if (ignoreEntities) return false;
        foreach (var e in Entities)
        {
            if (e == self || e.Dead || !e.Solid) continue;
            if (self is Player && e is Pickup) continue;
            var h = e.CollHalf;
            if (MathF.Abs(e.Pos.X - centre.X) < h.X + half - 0.001f && MathF.Abs(e.Pos.Y - centre.Y) < h.Y + half - 0.001f)
            {
                // Pip already overlapping something (arriving through a door, say) may always
                // walk out of it rather than being frozen in place
                if (self is Player && MathF.Abs(e.Pos.X - self.Pos.X) < h.X + half - 0.001f && MathF.Abs(e.Pos.Y - self.Pos.Y) < h.Y + half - 0.001f)
                    continue;
                return true;
            }
        }
        return false;
    }

    /// <summary>Moves an entity by delta with axis-separated collision. Returns which axes were blocked.</summary>
    public (bool bx, bool by) Move(Entity e, Vector2 delta, bool cornerAssist = false)
    {
        bool bx = false, by = false;
        float half = e.Radius;
        // sub-step so fast movers don't tunnel
        int steps = Math.Max(1, (int)MathF.Ceiling(delta.Length() / 0.2f));
        var step = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            if (step.X != 0)
            {
                var np = new Vector2(e.Pos.X + step.X, e.Pos.Y);
                if (!BoxBlocked(np, half, e)) e.Pos = np;
                else
                {
                    bx = true;
                    if (cornerAssist && step.Y == 0) Nudge(e, new Vector2(step.X, 0), half);
                }
            }
            if (step.Y != 0)
            {
                var np = new Vector2(e.Pos.X, e.Pos.Y + step.Y);
                if (!BoxBlocked(np, half, e)) e.Pos = np;
                else
                {
                    by = true;
                    if (cornerAssist && step.X == 0) Nudge(e, new Vector2(0, step.Y), half);
                }
            }
        }
        return (bx, by);
    }

    /// <summary>Slides an entity sideways around a corner it is barely clipping (Zelda-style corner assist).</summary>
    private void Nudge(Entity e, Vector2 dir, float half)
    {
        var perp = new Vector2(dir.Y, dir.X);
        perp = new Vector2(MathF.Abs(perp.X), MathF.Abs(perp.Y));
        if (perp == Vector2.Zero) return;
        var probe = Vector2.Normalize(dir) * 0.12f;
        for (float off = 0.05f; off <= 0.45f; off += 0.05f)
        {
            foreach (var sgn in new[] { 1f, -1f })
            {
                var test = e.Pos + perp * off * sgn;
                if (!BoxBlocked(test, half, e) && !BoxBlocked(test + probe, half, e))
                {
                    var nudge = perp * sgn * MathF.Min(0.06f, off);
                    if (!BoxBlocked(e.Pos + nudge, half, e)) e.Pos += nudge;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Whether a box is somewhere it could stand: clear of solid tiles and of every solid thing (with no
    /// allowance for one it already overlaps, unlike <see cref="BoxBlocked"/>), not over a hole, and in a
    /// dungeon inside the current room.
    /// </summary>
    public bool Clear(Vector2 p, float half, Entity self)
    {
        if (BoxBlocked(p, half, self, ignoreEntities: true) || Map.IsHole(TileAt(p))) return false;
        if (Map.IsDungeon && Map.RoomOf(p) != CurrentRoom) return false;
        foreach (var e in Entities)
        {
            if (e == self || e.Dead || !e.Solid || e is Pickup) continue;
            var h = e.CollHalf;
            if (MathF.Abs(e.Pos.X - p.X) < h.X + half && MathF.Abs(e.Pos.Y - p.Y) < h.Y + half) return false;
        }
        return true;
    }

    /// <summary>The nearest point to pos where a box can stand (see <see cref="Clear"/>), searched in rings a fifth of a tile apart out to within; null if there is none.</summary>
    public Vector2? NearestClear(Vector2 pos, float half, Entity self, float within = 3f)
    {
        if (Clear(pos, half, self)) return pos;
        for (float r = 0.2f; r <= within + 0.001f; r += 0.2f)
        {
            int n = Math.Max(8, (int)MathF.Ceiling(r * MathF.Tau / 0.2f));
            for (int k = 0; k < n; k++)
            {
                float a = k * MathF.Tau / n;
                var p = pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                if (Clear(p, half, self)) return p;
            }
        }
        return null;
    }

    public Tile TileAt(Vector2 p) => Map[(int)MathF.Floor(p.X), (int)MathF.Floor(p.Y)];

    // ------------------------------------------------------------ effects
    public void Burst(Vector3 at, Color c, int count, float speed = 3f, float size = 0.12f, bool glow = false)
    {
        for (int i = 0; i < count; i++)
        {
            var dir = new Vector3((float)Rng.NextDouble() * 2 - 1, (float)Rng.NextDouble() * 1.2f + 0.3f, (float)Rng.NextDouble() * 2 - 1);
            Particles.Add(new Particle
            {
                Pos = at,
                Vel = dir * speed * (0.5f + (float)Rng.NextDouble() * 0.7f),
                Color = c,
                Size = size * (0.6f + (float)Rng.NextDouble() * 0.8f),
                Life = 0.5f + (float)Rng.NextDouble() * 0.4f,
                MaxLife = 0.9f,
                Glow = glow,
            });
        }
    }

    public void Poof(Vector3 at)
    {
        Burst(at, new Color(240, 235, 230), 14, 2.5f, 0.18f);
        Burst(at, new Color(180, 170, 200), 6, 2f, 0.14f);
    }

    private void UpdateParticles(float dt)
    {
        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            var p = Particles[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                Particles.RemoveAt(i);
                continue;
            }
            p.Vel.Y -= p.Gravity * dt;
            p.Pos += p.Vel * dt;
            if (p.Pos.Y < 0.02f)
            {
                p.Pos.Y = 0.02f;
                p.Vel *= new Vector3(0.6f, -0.3f, 0.6f);
            }
        }
    }

    public void Shake(float amount) => Camera.ShakeTime = MathF.Max(Camera.ShakeTime, amount);

    /// <summary>How dark a dungeon room is, 0 (as lit as the rest) to 1 (the dim blue of a shuttered room); null when no room is dark. The Sunken Ruin's east wing sets it.</summary>
    public Func<Point, float> RoomDark;

    /// <summary>The light a room is drawn in.</summary>
    public Vector3 LightOf(Point room) => RoomDark == null ? Vector3.One : Vector3.Lerp(Vector3.One, DarkLight, MathHelper.Clamp(RoomDark(room), 0, 1));

    public static readonly Vector3 DarkLight = new(0.36f, 0.38f, 0.52f);

    // ------------------------------------------------------------ draw
    public void Draw(Renderer3D r, float aspect)
    {
        r.View = Camera.View;
        r.Projection = Camera.Projection(aspect);
        r.CameraPosition = Camera.Position;
        r.Ambient = Map.Ambient;
        float grey = Map.Greyed ? Map.GreyAmount : 0;
        r.BeginFrame();
        r.DrawStatic(Static, room => room == CurrentRoom || (RoomTransition > 0 && room == PrevRoom), RoomDark == null ? null : LightOf);

        var camT = Camera.Target;
        foreach (var e in Entities)
        {
            if (e.Dead) continue;
            if (e == Player && HidePlayer) continue;
            if (Map.IsDungeon)
            {
                // draw this room and the one being panned into
                var room = Map.RoomOf(e.Pos);
                bool visibleRoom = room == CurrentRoom || (RoomTransition > 0 && room == PrevRoom);
                if (!visibleRoom && e != Player && !(e is Door && NearRoom(e.Pos, CurrentRoom, 1f))) continue;
            }
            else if (MathF.Abs(e.Pos.X - camT.X) > 16 || MathF.Abs(e.Pos.Y - camT.Z) > 13) continue;
            // living things (and what they drop) keep their colour in a greyed land
            r.Grey = e is PipGame.Entities.Player or Npc or Enemy or Pickup ? 0 : grey;
            if (RoomDark != null) r.Light = LightOf(Map.RoomOf(e.Pos));
            e.Draw(r);
        }
        r.Grey = grey;

        foreach (var p in Particles)
        {
            if (RoomDark != null) r.Light = LightOf(Map.RoomOf(new Vector2(p.Pos.X, p.Pos.Z)));
            float s = p.Size * MathHelper.Clamp(p.Life / 0.3f, 0, 1);
            r.Draw(Models.Cube, Matrix.CreateScale(s) * Matrix.CreateRotationY(p.Life * 5) * Matrix.CreateTranslation(p.Pos), p.Color, p.Glow ? 0.5f : 0, false);
        }
        r.Grey = 0;
        r.Ambient = Color.White;
        r.Light = Vector3.One;
    }

    public void Dispose() => Static?.Dispose();
}

/// <summary>A map plus the entities that start on it.</summary>
public sealed class MapDef
{
    public Map Map;
    public readonly List<Entity> Entities = new();
    public Action<GameWorld> OnLoad;
}
