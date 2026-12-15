using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>Pip the fox: walks, swings a sword, rolls, blocks with a shield and fires a bow.</summary>
public sealed class Player : Entity
{
    public enum St { Normal, Swing, Roll, Bow, Hurt, Falling, Hold, Dead, Transition, Hook, Pulled, Spin, Fan, Jump, Ride }

    public St State = St.Normal;
    private float _stateTime;
    private float _walkPhase;
    private float _speedNow;
    private Vector2 _knock;
    private readonly HashSet<Entity> _swingHits = new();
    private float _rollCooldown;
    private float _pushTime;
    private Vector2 _pushDir;
    private Vector2 _transDir;
    private bool _arrowFired;
    public bool Blocking;
    public float WarpCooldown = 0.6f;
    public Mesh HeldMesh;
    public float DeadTime;
    private Vector2 _lastSafe;
    private Vector2 _vel;           // used for sliding on ice
    private bool _burning;          // fell into lava rather than a pit
    private bool _dropping;         // fell through a hole to the floor below: waiting for the fade
    private bool _charging;         // holding the sword button after a swing
    public float Charge;            // seconds held; a spin attack is ready at ChargeTime
    public const float ChargeTime = 0.75f;
    /// <summary>How long a spin attack takes to charge: quicker with the Whirl Charm.</summary>
    public float ChargeNeeded => S.Wearing("whirl") ? 0.4f : ChargeTime;
    public Hookshot Hook;           // the hookshot head while it's out
    private Vector2 _pullTarget;
    public float Chill;             // frostbitten: walks slowly while > 0
    public Vector2 Drift;           // wind pushing Pip along this frame (set by wind vents, cleared after use)

    public const float WalkSpeed = 4.7f;
    public const float RollSpeed = 9.5f;
    public const float SwingTime = 0.27f;
    public const float RollTime = 0.32f;
    /// <summary>How long a roll lasts: longer (so further) with the Swift Charm.</summary>
    public float RollFor => S.Wearing("swift") ? 0.46f : RollTime;
    public const float SwordReach = 1.4f;
    // the Jump Feather: a hop of 1.8 tiles clears a one-tile gap but never two
    public const float JumpTime = 0.46f;
    public const float JumpDist = 1.8f;
    public const float JumpHeight = 0.75f;
    private Vector2 _jumpDir;

    /// <summary>In the air on a jump: over water, holes and lava, and clear of shockwaves.</summary>
    public bool Airborne => State == St.Jump;

    /// <summary>Pip can swim here: he has Ottilie's Flippers and the map allows it (outdoors, and the Mirewood Sanctum).</summary>
    public bool CanSwim => W != null && S.HasFlippers && W.Map.Swimmable;

    /// <summary>Paddling in deep water: slower, and no sword, shield, roll or items until back on land.</summary>
    public bool Swimming => W != null && State is St.Normal or St.Hurt && W.TileAt(Pos) == Tile.Water;
    private bool _wasSwimming;

    public bool CanWarp => WarpCooldown <= 0 && State is St.Normal or St.Swing or St.Roll;

    public Player()
    {
        Radius = 0.3f;
        Persistent = true;
    }

    private SaveData S => W.Save;
    private Mesh SwordMesh => S.HasBlade ? Models.EmberBlade : Models.Sword;
    private Color SparkColor => S.HasBlade ? new Color(255, 170, 80) : Color.White;
    private Input In => W.App.Input;

    public override void Update(float dt)
    {
        _stateTime += dt;
        if (WarpCooldown > 0) WarpCooldown -= dt;
        if (_rollCooldown > 0) _rollCooldown -= dt;
        Blocking = false;
        if (Chill > 0)
        {
            Chill -= dt;
            if (W.Rng.NextDouble() < 0.25)
                W.Burst(new Vector3(Pos.X, 0.4f + (float)W.Rng.NextDouble() * 0.5f, Pos.Y), new Color(200, 235, 255), 1, 0.6f, 0.06f, true);
        }

        switch (State)
        {
            case St.Normal: UpdateNormal(dt); break;
            case St.Swing: UpdateSwing(dt); break;
            case St.Spin: UpdateSpin(dt); break;
            case St.Roll: UpdateRoll(dt); break;
            case St.Bow: UpdateBow(dt); break;
            case St.Hook:
                if (Hook == null || Hook.Dead) HookFinished();
                break;
            case St.Pulled: UpdatePulled(dt); break;
            case St.Fan:
                if (_stateTime > 0.28f) SetState(St.Normal);
                break;
            case St.Jump: UpdateJump(dt); break;
            case St.Ride:
                break; // the mine cart carries Pip, and puts him down at the end of the line
            case St.Hurt:
                W.Move(this, _knock * dt);
                _knock *= MathF.Pow(0.02f, dt);
                if (_stateTime > 0.25f) SetState(St.Normal);
                break;
            case St.Falling:
                if (_dropping) break;
                if (_stateTime > 0.7f)
                {
                    // some holes in a dungeon floor drop Pip to the floor below, unhurt
                    var drop = !_burning && W.Map.IsDungeon ? W.Map.DropAt((int)MathF.Floor(Pos.X), (int)MathF.Floor(Pos.Y)) : null;
                    if (drop != null)
                    {
                        if (W.App.Play.MoveWithin(Pos + drop.Offset, Facing, Landed)) _dropping = true;
                        break;
                    }
                    Pos = W.Map.IsDungeon ? W.RoomEntryPos : _lastSafe;
                    Facing = W.Map.IsDungeon ? W.RoomEntryFacing : Facing;
                    Y = 0;
                    SetState(St.Normal);
                    // the Cloud Charm lets Pip down gently: only lava still hurts
                    if (_burning || !S.Wearing("cloud")) Damage(_burning ? 2 : 1, null);
                    _burning = false;
                    Invuln = 1.2f;
                }
                break;
            case St.Hold:
                break; // released by the item-get overlay
            case St.Dead:
                DeadTime += dt;
                break;
        }

        if (Drift != Vector2.Zero)
        {
            if (State is St.Normal or St.Swing or St.Roll or St.Fan or St.Bow or St.Hurt) W.Move(this, Drift * (Blocking ? 0.35f : 1f) * dt);
            Drift = Vector2.Zero;
        }
        bool swimming = Swimming;
        if (swimming != _wasSwimming)
        {
            W.App.Audio.Play(swimming ? "splash" : "land");
            W.Burst(new Vector3(Pos.X, -0.2f, Pos.Y), new Color(210, 235, 255), swimming ? 10 : 5, 2f, 0.08f);
            _wasSwimming = swimming;
        }
        if (State != St.Normal) { _charging = false; Charge = 0; }
        if (State is St.Normal or St.Swing && !Map.IsHole(W.TileAt(Pos))) _lastSafe = Pos;
        CheckPit();
    }

    /// <summary>Climbs into a mine cart: the cart moves him from now on (stood up in it), till <see cref="LeaveCart"/>.</summary>
    public void Board(Vector2 at, float facing)
    {
        SetState(St.Ride);
        Pos = at;
        Facing = facing;
        Y = 0.42f;
        StopMomentum();
    }

    /// <summary>The ice under him has thawed to water: in he goes (back to the room's door, a little hurt), unless he can swim.</summary>
    public void Plunge()
    {
        if (CanSwim || State is St.Falling or St.Dead or St.Transition or St.Jump or St.Ride) return;
        SetState(St.Falling);
        W.App.Audio.Play("splash");
        W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(200, 230, 255), 14, 2.5f, 0.1f);
    }

    /// <summary>Hops out of the cart onto the ground.</summary>
    public void LeaveCart(Vector2 at)
    {
        Pos = at;
        Y = 0;
        SetState(St.Normal);
        _lastSafe = at;
    }

    private void SetState(St s)
    {
        if (State == St.Jump && s != St.Jump) Y = 0;
        if (State == St.Ride && s != St.Ride) Y = 0;
        State = s;
        _stateTime = 0;
    }

    private void CheckPit()
    {
        if (State is St.Falling or St.Dead or St.Transition or St.Hold or St.Pulled or St.Jump or St.Ride) return;
        var under = W.TileAt(Pos);
        if (Map.IsDrop(under))
        {
            SetState(St.Falling);
            W.App.Audio.Play("fall");
        }
        else if (under == Tile.Lava)
        {
            SetState(St.Falling);
            _burning = true;
            W.App.Audio.Play("burn");
            W.Burst(new Vector3(Pos.X, 0.3f, Pos.Y), Pal.Flame, 14, 3, 0.12f, true);
        }
    }

    private float _stuckTime;

    /// <summary>The file beside the save where <see cref="Unstick"/> notes each time Pip was found stuck, to find out how.</summary>
    public static string StuckLogPath => Path.Combine(SaveData.SaveDir, "stuck.log");

    /// <summary>Whether Pip can't take even a small step in any of eight directions.</summary>
    public bool Boxed()
    {
        for (int k = 0; k < 8; k++)
        {
            float a = k * MathF.PI / 4;
            if (!W.BoxBlocked(Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.06f, Radius, this)) return false;
        }
        return true;
    }

    /// <summary>
    /// Pip has been walking into nothing but walls for half a second: writes where and how to <see cref="StuckLogPath"/>
    /// (the tiles round him and anything solid near), then puts him on the nearest spot he can stand.
    /// </summary>
    private void Unstick()
    {
        _stuckTime = 0;
        var to = W.NearestClear(Pos, Radius, this);
        try
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} stuck in {W.Map.Name} at {Pos.X:0.000},{Pos.Y:0.000} facing {Facing:0.00}, chapter {S.Chapter}, ");
            sb.AppendLine(to is Vector2 t ? $"moved to {t.X:0.000},{t.Y:0.000}" : "nowhere clear to move to");
            int tx = (int)MathF.Floor(Pos.X), ty = (int)MathF.Floor(Pos.Y);
            for (int y = ty - 1; y <= ty + 1; y++)
            {
                sb.Append("  tiles");
                for (int x = tx - 1; x <= tx + 1; x++) sb.Append($" {x},{y}:{W.Map[x, y]}");
                sb.AppendLine();
            }
            foreach (var e in W.Entities.Where(e => e.Solid && !e.Dead && Vector2.Distance(e.Pos, Pos) < 3f))
                sb.AppendLine($"  solid {e.GetType().Name} at {e.Pos.X:0.000},{e.Pos.Y:0.000} half {e.CollHalf.X:0.00},{e.CollHalf.Y:0.00}");
            foreach (var e in W.Entities.Where(e => e is Enemy && !e.Dead && Vector2.Distance(e.Pos, Pos) < 4f))
                sb.AppendLine($"  enemy {e.GetType().Name} at {e.Pos.X:0.000},{e.Pos.Y:0.000}");
            Console.Write("[stuck] " + sb);
            Directory.CreateDirectory(SaveData.SaveDir);
            File.AppendAllText(StuckLogPath, sb.ToString());
        }
        catch
        {
            // the log is only a help; never let it stop the game
        }
        if (to is Vector2 clear)
        {
            Pos = clear;
            _lastSafe = clear;
            _vel = Vector2.Zero;
        }
    }

    private void UpdateNormal(float dt)
    {
        var move = In.Move;
        bool swim = Swimming;
        if (swim) _charging = false;
        bool shield = In.Down(Btn.Shield) && S.HasShield && !swim;
        Blocking = shield;
        float speed = WalkSpeed * (shield ? 0.45f : _charging ? 0.6f : 1f) * (Chill > 0 ? 0.55f : 1f) * (swim ? 0.62f : 1f);

        // charging a spin attack: keep holding the sword button, release to spin
        if (_charging)
        {
            if (In.Down(Btn.Sword) && !shield)
            {
                bool wasReady = Charge >= ChargeNeeded;
                Charge += dt;
                if (!wasReady && Charge >= ChargeNeeded) W.App.Audio.Play("charge2");
            }
            else
            {
                bool ready = Charge >= ChargeNeeded;
                _charging = false;
                Charge = 0;
                if (ready)
                {
                    SetState(St.Spin);
                    _swingHits.Clear();
                    W.App.Audio.Play("spin");
                    return;
                }
            }
        }

        bool onIce = W.TileAt(Pos) == Tile.Ice;
        var desired = move * speed;
        if (onIce) _vel = Vector2.Lerp(_vel, desired, 1 - MathF.Exp(-dt * 1.4f));
        else _vel = desired;

        if (_vel.LengthSquared() > 0.0004f || move.LengthSquared() > 0.01f)
        {
            if (!shield && !_charging && move.LengthSquared() > 0.01f) Facing = AngleOf(move);
            var before = Pos;
            var (bx, by) = W.Move(this, _vel * dt, true);
            // a safeguard: walking, yet unable to take a step any way at all, Pip is somewhere he never should be
            if (move.LengthSquared() > 0.01f && Pos == before && Boxed()) _stuckTime += dt;
            else _stuckTime = 0;
            if (_stuckTime > 0.5f) Unstick();
            if (bx) _vel.X = 0;
            if (by) _vel.Y = 0;
            float sp = MathF.Min(1, _vel.Length() / WalkSpeed);
            if (onIce && move.LengthSquared() < 0.01f) sp *= 0.2f; // gliding, feet still
            _walkPhase += dt * 13f * sp * (shield ? 0.6f : 1);
            _speedNow = sp;
            if (onIce && W.Rng.NextDouble() < 0.15 * sp) W.Burst(new Vector3(Pos.X, 0.05f, Pos.Y), new Color(230, 245, 255), 1, 0.8f, 0.06f);

            // pushing blocks
            var card = Cardinal(move);
            if ((bx || by) && card != Vector2.Zero && TryFindPushable(card) is PushBlock pb)
            {
                if (_pushDir == card) _pushTime += dt;
                else
                {
                    _pushDir = card;
                    _pushTime = 0;
                }
                if (_pushTime > 0.35f)
                {
                    pb.TryPush(card);
                    _pushTime = 0;
                }
            }
            else _pushTime = 0;
        }
        else
        {
            _speedNow = 0;
            _walkPhase = 0;
            _pushTime = 0;
        }

        // interact (talk / read / open) — also on the sword button when something is in front,
        // except a sign: fighting next to one mustn't keep reading it
        var target = FindInteractable();
        if (target != null && (In.Pressed(Btn.Interact) || (In.Pressed(Btn.Sword) && target is not SignPost)))
        {
            if (W.App.Play.TalkBlocked(target)) return; // a mashed press just after this conversation ended
            Facing = AngleOf(target.Pos - Pos);
            W.App.Play.Talking = target;
            target.Interact();
            W.App.Play.Talking = null;
            return;
        }

        if (swim)
        {
            // paddling: a ring of ripples, and nothing else to do until Pip is ashore
            if (_speedNow > 0.1f && W.Rng.NextDouble() < 0.2) W.Burst(new Vector3(Pos.X, -0.22f, Pos.Y), new Color(220, 240, 255), 1, 0.7f, 0.07f);
            if (In.Pressed(Btn.Sword) || In.Pressed(Btn.Item) || In.Pressed(Btn.Roll)) W.App.Audio.Play("splash");
            return;
        }

        if (In.Pressed(Btn.Sword) && S.HasSword && !shield)
        {
            SetState(St.Swing);
            _swingHits.Clear();
            W.App.Audio.Play("swing");
            return;
        }
        if (In.Pressed(Btn.Roll) && _rollCooldown <= 0)
        {
            if (move.LengthSquared() > 0.01f) Facing = AngleOf(move);
            SetState(St.Roll);
            W.App.Audio.Play("roll");
            return;
        }
        if (In.Pressed(Btn.Swap) && S.OwnedItems.Count > 1)
        {
            S.CycleItem();
            W.App.Audio.Play("menu");
            W.App.Play.Toast(S.ActiveItem switch { "bow" => "Bow ready", "hookshot" => "Hookshot ready", "fan" => "Gale Fan ready", "feather" => "Jump Feather ready", _ => "Bombs ready" });
        }
        if (In.Pressed(Btn.Item))
        {
            switch (S.ActiveItem)
            {
                case "bow":
                    if (S.Arrows <= 0)
                    {
                        W.App.Audio.Play("error");
                        return;
                    }
                    if (move.LengthSquared() > 0.01f) Facing = AngleOf(move);
                    SetState(St.Bow);
                    _arrowFired = false;
                    break;
                case "bombs":
                    if (S.Bombs <= 0 || W.All<Bomb>().Count() >= 2)
                    {
                        W.App.Audio.Play("error");
                        return;
                    }
                    S.Bombs--;
                    var spot = Pos + FacingDir * 0.7f;
                    if (W.BoxBlocked(spot, 0.2f, this, ignoreEntities: true) || Map.IsHole(W.TileAt(spot))) spot = Pos;
                    W.Add(new Bomb(spot));
                    W.App.Audio.Play("fuse");
                    break;
                case "fan":
                    if (W.All<Gust>().Any()) return; // one gust at a time
                    if (move.LengthSquared() > 0.01f) Facing = AngleOf(move);
                    _vel = Vector2.Zero;
                    SetState(St.Fan);
                    W.Add(new Gust(this, Pos + FacingDir * 0.5f, FacingDir));
                    W.App.Audio.Play("gust");
                    break;
                case "hookshot":
                    if (move.LengthSquared() > 0.01f) Facing = AngleOf(move);
                    _vel = Vector2.Zero;
                    SetState(St.Hook);
                    Hook = new Hookshot(this, FacingDir) { Pos = Pos + FacingDir * 0.4f };
                    W.Add(Hook);
                    W.App.Audio.Play("hookshot");
                    break;
                case "feather":
                    // a standing jump goes straight up; a moving one carries Pip forward
                    _jumpDir = Vector2.Zero;
                    if (move.LengthSquared() > 0.01f)
                    {
                        Facing = AngleOf(move);
                        _jumpDir = FacingDir;
                    }
                    _vel = Vector2.Zero;
                    SetState(St.Jump);
                    W.App.Audio.Play("jump");
                    break;
            }
        }
    }

    /// <summary>Called by the hookshot when it bites into a post: Pip is reeled in.</summary>
    public void BeginPull(Vector2 anchor)
    {
        var d = anchor - Pos;
        float len = d.Length();
        _pullTarget = len > 1.05f ? anchor - d / len * 1.0f : Pos;
        SetState(St.Pulled);
        Invuln = MathF.Max(Invuln, 0.05f);
    }

    public void HookFinished()
    {
        Hook = null;
        if (State is St.Hook or St.Pulled) SetState(St.Normal);
    }

    private void UpdatePulled(float dt)
    {
        Invuln = MathF.Max(Invuln, 0.05f);
        var d = _pullTarget - Pos;
        float step = 15f * dt;
        if (d.Length() <= step || _stateTime > 1.5f)
        {
            if (d.Length() <= step) Pos = _pullTarget;
            Hook?.Finish();
            HookFinished();
            // never leave Pip hovering over a chasm
            if (Map.IsHole(W.TileAt(Pos))) Pos = _lastSafe;
            return;
        }
        Pos += Vector2.Normalize(d) * step;
        _walkPhase += dt * 4;
    }

    public Entity FindInteractable()
    {
        Entity best = null;
        float bestD = 1.4f;
        foreach (var e in W.Entities)
        {
            if (e.Dead || !e.CanInteract || e == this) continue;
            var d = e.Pos - Pos;
            float dist;
            if (e.Half != Vector2.Zero)
            {
                // distance to the edge of a rectangular thing (doors, ice walls)
                float dx = MathF.Max(0, MathF.Abs(d.X) - e.Half.X), dy = MathF.Max(0, MathF.Abs(d.Y) - e.Half.Y);
                dist = MathF.Sqrt(dx * dx + dy * dy);
            }
            else dist = d.Length() - e.Radius;
            if (dist > bestD) continue;
            if (d.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(d), FacingDir) < 0.35f) continue;
            best = e;
            bestD = dist;
        }
        return best;
    }

    private PushBlock TryFindPushable(Vector2 dir)
    {
        foreach (var pb in W.All<PushBlock>())
        {
            var d = pb.Pos - Pos;
            if (Vector2.Dot(d, dir) > 0.3f && Vector2.Dot(d, dir) < 1.0f && MathF.Abs(Vector2.Dot(d, new Vector2(dir.Y, dir.X))) < 0.45f)
                return pb;
        }
        return null;
    }

    private static Vector2 Cardinal(Vector2 v)
    {
        if (MathF.Abs(v.X) > MathF.Abs(v.Y) * 1.5f) return new Vector2(MathF.Sign(v.X), 0);
        if (MathF.Abs(v.Y) > MathF.Abs(v.X) * 1.5f) return new Vector2(0, MathF.Sign(v.Y));
        return Vector2.Zero;
    }

    private void UpdateSwing(float dt)
    {
        // small lunge
        if (_stateTime < 0.1f) W.Move(this, FacingDir * 2.5f * dt);
        if (_stateTime > 0.03f && _stateTime < 0.2f)
        {
            foreach (var e in W.Entities.ToArray())
            {
                if (e == this || e.Dead || !e.Hittable || _swingHits.Contains(e)) continue;
                if (!W.IsActive(e)) continue;
                var d = e.Pos - Pos;
                float dist = d.Length();
                if (dist > SwordReach + e.Radius) continue;
                if (dist > 0.3f)
                {
                    float dot = Vector2.Dot(d / dist, FacingDir);
                    if (dot < 0.05f) continue;
                }
                _swingHits.Add(e);
                if (e.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = Pos, Source = this, Blade = S.HasBlade }))
                {
                    W.Burst(new Vector3(e.Pos.X, 0.6f, e.Pos.Y), SparkColor, 6, 3, 0.08f, true);
                    if (e is Enemy) W.HitStop = 0.06f;
                }
            }
        }
        if (_stateTime > SwingTime)
        {
            SetState(St.Normal);
            if (In.Down(Btn.Sword))
            {
                _charging = true;
                Charge = 0;
            }
        }
    }

    private void UpdateSpin(float dt)
    {
        // a full circle of steel that hits everything around Pip for double damage
        if (_stateTime < 0.3f)
        {
            foreach (var e in W.Entities.ToArray())
            {
                if (e == this || e.Dead || !e.Hittable || _swingHits.Contains(e) || !W.IsActive(e)) continue;
                if (Vector2.Distance(e.Pos, Pos) > 1.75f + e.Radius) continue;
                _swingHits.Add(e);
                if (e.TakeHit(new Hit { Damage = 2, Kind = HitKind.Sword, From = Pos, Source = this, Blade = S.HasBlade }))
                {
                    W.Burst(new Vector3(e.Pos.X, 0.6f, e.Pos.Y), SparkColor, 8, 3, 0.09f, true);
                    if (e is Enemy) W.HitStop = 0.07f;
                }
            }
        }
        if (_stateTime > 0.36f) SetState(St.Normal);
    }

    private void UpdateRoll(float dt)
    {
        Invuln = MathF.Max(Invuln, 0.02f);
        float t = _stateTime / RollFor;
        float sp = RollSpeed * (1 - t * 0.5f);
        W.Move(this, FacingDir * sp * dt, true);
        if (W.Rng.NextDouble() < 0.4) W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(230, 220, 190), 1, 1f, 0.1f);
        if (_stateTime > RollFor)
        {
            SetState(St.Normal);
            _rollCooldown = 0.15f;
        }
    }

    private void UpdateJump(float dt)
    {
        float t = MathF.Min(1, _stateTime / JumpTime);
        Y = 4 * JumpHeight * t * (1 - t);
        _walkPhase = 0.6f;
        _speedNow = 0.5f;
        if (_jumpDir != Vector2.Zero) W.Move(this, _jumpDir * (JumpDist / JumpTime) * dt);
        if (t >= 1) Land();
    }

    /// <summary>Back on the ground: never half inside the bank, and into the water if that's where the jump ended.</summary>
    private void Land()
    {
        SetState(St.Normal);
        if (W.BoxBlocked(Pos, Radius, this, ignoreEntities: true))
        {
            var dir = _jumpDir != Vector2.Zero ? _jumpDir : FacingDir;
            foreach (float k in new[] { 0.1f, 0.2f, 0.3f, 0.4f, -0.1f, -0.2f, -0.3f, -0.4f })
                if (!W.BoxBlocked(Pos + dir * k, Radius, this, ignoreEntities: true)) { Pos += dir * k; break; }
        }
        if (W.TileAt(Pos) == Tile.Water && CanSwim)
        {
            _wasSwimming = true;
            W.App.Audio.Play("splash");
            W.Burst(new Vector3(Pos.X, -0.1f, Pos.Y), new Color(200, 230, 255), 14, 2.5f, 0.1f);
            return;
        }
        if (W.TileAt(Pos) == Tile.Water || W.BoxBlocked(Pos, Radius, this, ignoreEntities: true))
        {
            SetState(St.Falling);
            W.App.Audio.Play("splash");
            W.Burst(new Vector3(Pos.X, 0.1f, Pos.Y), new Color(200, 230, 255), 14, 2.5f, 0.1f);
            return;
        }
        W.App.Audio.Play("land");
        W.Burst(new Vector3(Pos.X, 0.05f, Pos.Y), new Color(230, 220, 190), 4, 1.2f, 0.08f);
    }

    private void UpdateBow(float dt)
    {
        var move = In.Move;
        if (move.LengthSquared() > 0.01f) Facing = AngleOf(move); // allow re-aiming while drawing
        if (!_arrowFired && _stateTime > 0.14f)
        {
            _arrowFired = true;
            S.Arrows--;
            var a = new Arrow(this, FacingDir, 15f);
            a.Pos = Pos + FacingDir * 0.5f;
            W.Add(a);
            W.App.Audio.Play("arrow");
        }
        if (_stateTime > 0.32f) SetState(St.Normal);
    }

    public override bool TakeHit(Hit hit)
    {
        if (State is St.Dead or St.Falling or St.Transition or St.Hold or St.Pulled or St.Ride) return false;
        if (Invuln > 0) return false;
        // the shield blocks blows from in front; with the Guard Charm, from the sides as well
        if (Blocking && hit.Kind != HitKind.Explosion)
        {
            var toSrc = hit.From - Pos;
            if (toSrc.LengthSquared() > 0.0001f && Vector2.Dot(Vector2.Normalize(toSrc), FacingDir) > (S.Wearing("guard") ? -0.2f : 0.4f))
            {
                W.App.Audio.Play("block");
                W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y) + new Vector3(FacingDir.X, 0, FacingDir.Y) * 0.4f, Pal.Gold, 5, 2.5f, 0.07f, true);
                W.Move(this, -Vector2.Normalize(toSrc) * 0.25f);
                return true;
            }
        }
        Damage(hit.Damage, hit.Source);
        if (hit.Chill > 0 && State != St.Dead) Chill = MathF.Max(Chill, hit.Chill);
        if (Hook != null) { Hook.Finish(); Hook = null; }
        var away = Pos - hit.From;
        if (away.LengthSquared() < 0.0001f) away = -FacingDir;
        _knock = Vector2.Normalize(away) * 9f;
        if (State != St.Dead) SetState(St.Hurt);
        return true;
    }

    public void Damage(int amount, Entity src)
    {
        S.Hp = Math.Max(0, S.Hp - amount);
        Flash = 1f;
        Invuln = 1.2f;
        W.App.Audio.Play("hurt");
        W.Shake(0.25f);
        W.App.Rumble(0.6f, 0.2f);
        if (S.Hp <= 0 && S.HasTonic)
        {
            // Mira's Healing Tonic: drunk on the spot instead of falling
            S.Tonics--;
            S.Hp = Math.Min(S.MaxHp, 8);
            Invuln = 2f;
            Chill = 0;
            W.App.Audio.Play("heart");
            W.App.Audio.Play("secret");
            W.Burst(new Vector3(Pos.X, 0.6f, Pos.Y), new Color(120, 240, 160), 24, 3.5f, 0.1f, true);
            W.App.Play.Toast(S.Tonics > 0 ? "You drank a Healing Tonic! One left." : "You drank the Healing Tonic!");
            return;
        }
        if (S.Hp <= 0)
        {
            SetState(St.Dead);
            DeadTime = 0;
            W.App.Audio.Play("die");
        }
    }

    /// <summary>Puts Pip down somewhere new in the same map, standing and still (stairs, a drop).</summary>
    public void Arrive(Vector2 pos, float facing)
    {
        Pos = pos;
        Facing = facing;
        _vel = Vector2.Zero;
        _lastSafe = pos;
        _dropping = false;
        _burning = false;
        SetState(St.Normal);
        Y = 0;
    }

    private void Landed()
    {
        W.App.Audio.Play("land");
        W.Burst(new Vector3(Pos.X, 0.05f, Pos.Y), new Color(235, 242, 255), 10, 2f, 0.1f);
        Invuln = 1f;
    }

    /// <summary>Starts the short walk into a new room, in the direction Pip crossed its edge.</summary>
    public void BeginTransition(Vector2 dir)
    {
        SetState(St.Transition);
        _transDir = dir;
        if (_transDir != Vector2.Zero) Facing = AngleOf(_transDir);
    }

    public void TransitionWalk(float dt)
    {
        Pos += _transDir * 3.2f * dt;
        _walkPhase += dt * 13f;
        _speedNow = 1;
        if (W.RoomTransition <= 0)
        {
            SetState(St.Normal);
            W.RoomEntryPos = Pos;
            W.RoomEntryFacing = Facing;
        }
    }

    /// <summary>Kills any sliding momentum (used when Pip is placed somewhere directly).</summary>
    public void StopMomentum() => _vel = Vector2.Zero;

    public void BeginHold(Mesh m)
    {
        HeldMesh = m;
        SetState(St.Hold);
        Facing = 0;
    }

    public void EndHold()
    {
        HeldMesh = null;
        SetState(St.Normal);
    }

    public void Revive()
    {
        SetState(St.Normal);
        Invuln = 1.5f;
        Flash = 0;
    }

    // ------------------------------------------------------------ drawing
    public override void Draw(Renderer3D r)
    {
        float scaleY = 1f;
        float sink = 0;
        if (State == St.Falling)
        {
            float t = MathHelper.Clamp(_stateTime / 0.6f, 0, 1);
            scaleY = 1 - t;
            sink = -t * 0.8f;
        }
        bool inWater = Swimming;
        if (inWater)
        {
            sink = -0.62f;
            r.Draw(Models.SwimRing, Matrix.CreateScale(1f + MathF.Sin(W.Time * 3f) * 0.06f) * Matrix.CreateTranslation(Pos.X, -0.27f, Pos.Y));
        }
        else         r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.42f * scaleY + 0.01f);
        if (State == St.Falling && _stateTime > 0.6f) return;
        if (Invuln > 0.05f && State != St.Roll && State != St.Dead && (int)(Invuln * 14) % 2 == 0) return;

        float flash = Flash;
        float bob = MathF.Abs(MathF.Sin(_walkPhase)) * 0.05f * _speedNow;
        var root = Matrix.CreateScale(1, scaleY, 1) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Y + sink, Pos.Y);

        if (State == St.Dead)
        {
            float t = MathHelper.Clamp(DeadTime / 0.6f, 0, 1);
            root = Matrix.CreateTranslation(0, -0.15f, 0) * Matrix.CreateRotationX(-t * MathHelper.PiOver2 * 0.95f) * Matrix.CreateTranslation(0, 0.15f + t * 0.1f, 0) * root;
        }
        if (State == St.Roll)
        {
            float t = MathHelper.Clamp(_stateTime / RollFor, 0, 1);
            root = Matrix.CreateTranslation(0, -0.45f, 0) * Matrix.CreateRotationX(t * MathHelper.TwoPi) * Matrix.CreateTranslation(0, 0.45f, 0) * root;
        }

        float legSwing = MathF.Sin(_walkPhase) * 0.7f * _speedNow;
        var bodyM = Matrix.CreateTranslation(0, bob, 0);

        // legs
        r.Draw(Models.PipLeg, Matrix.CreateRotationX(legSwing) * Matrix.CreateTranslation(-0.11f, 0.28f, 0) * root, flash: flash);
        r.Draw(Models.PipLeg, Matrix.CreateRotationX(-legSwing) * Matrix.CreateTranslation(0.11f, 0.28f, 0) * root, flash: flash);
        // body
        r.Draw(Models.PipBody, bodyM * root, flash: flash);
        // tail
        float wag = MathF.Sin(W.Time * 7f) * 0.35f + MathF.Sin(_walkPhase) * 0.2f;
        r.Draw(Models.PipTail, Matrix.CreateRotationY(wag) * Matrix.CreateTranslation(0, 0.34f + bob, -0.2f) * root, flash: flash);
        // head
        float headTilt = State == St.Hold ? -0.25f : 0;
        r.Draw(Models.PipHead, Matrix.CreateRotationX(headTilt) * Matrix.CreateTranslation(0, 0.62f + bob, 0.02f) * root, flash: flash);

        // arms, sword, shield, bow
        var shoulderR = new Vector3(-0.26f, 0.56f + bob, 0.02f);
        var shoulderL = new Vector3(0.26f, 0.56f + bob, 0.02f);
        float armSwing = MathF.Sin(_walkPhase) * 0.6f * _speedNow;

        if (State == St.Spin)
        {
            float t = MathHelper.Clamp(_stateTime / 0.3f, 0, 1);
            float phi = -1.9f + t * MathHelper.TwoPi;
            var dir = Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateRotationY(phi);
            r.Draw(Models.PipArm, Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateRotationY(phi) * Matrix.CreateTranslation(shoulderR) * root, flash: flash);
            var hand = Vector3.Transform(new Vector3(0, 0, 0.26f), Matrix.CreateRotationY(phi)) + shoulderR;
            r.Draw(SwordMesh, dir * Matrix.CreateTranslation(hand) * root, flash: 0.3f);
            DrawSwoosh(r, root, phi, shoulderR, MathHelper.TwoPi * 0.8f, 1.6f);
        }
        else if (State == St.Swing)
        {
            float t = MathHelper.Clamp(_stateTime / (SwingTime * 0.75f), 0, 1);
            t = 1 - (1 - t) * (1 - t);
            float phi = MathHelper.Lerp(-1.9f, 1.7f, t);
            var dir = Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateRotationY(phi);
            var armM = Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateRotationY(phi) * Matrix.CreateTranslation(shoulderR) * root;
            r.Draw(Models.PipArm, armM, flash: flash);
            var hand = Vector3.Transform(new Vector3(0, 0, 0.26f), Matrix.CreateRotationY(phi)) + shoulderR;
            r.Draw(SwordMesh, Matrix.CreateRotationZ(0) * dir * Matrix.CreateTranslation(hand) * root, flash: flash);
            // swoosh trail
            DrawSwoosh(r, root, phi, shoulderR);
        }
        else if (State == St.Hold)
        {
            r.Draw(Models.PipArm, Matrix.CreateRotationX(MathHelper.Pi) * Matrix.CreateRotationZ(0.3f) * Matrix.CreateTranslation(shoulderR) * root, flash: flash);
            r.Draw(Models.PipArm, Matrix.CreateRotationX(MathHelper.Pi) * Matrix.CreateRotationZ(-0.3f) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
            if (HeldMesh != null)
                r.Draw(HeldMesh, Matrix.CreateScale(1.4f) * Pickup.Turn(HeldMesh, W.Time, 2) * Matrix.CreateTranslation(Pos.X, 1.75f, Pos.Y), flash: 0.15f);
        }
        else
        {
            if (_charging)
            {
                // sword held out front, glinting when the spin is ready
                r.Draw(Models.PipArm, Matrix.CreateRotationX(-1.2f) * Matrix.CreateTranslation(shoulderR) * root, flash: flash);
                bool ready = Charge >= ChargeNeeded;
                r.Draw(SwordMesh, Matrix.CreateRotationX(1.35f) * Matrix.CreateTranslation(shoulderR + new Vector3(0, -0.12f, 0.25f)) * root, flash: ready && (int)(W.Time * 12) % 2 == 0 ? 0.7f : flash);
                if (ready && W.Rng.NextDouble() < 0.3)
                {
                    var tip = Vector3.Transform(shoulderR + new Vector3(0, -0.05f, 0.95f), root);
                    W.Burst(tip, Color.White, 1, 1, 0.05f, true);
                }
            }
            else
            {
                r.Draw(Models.PipArm, Matrix.CreateRotationX(armSwing) * Matrix.CreateTranslation(shoulderR) * root, flash: flash);
                if (S.HasSword)
                    r.Draw(SwordMesh, Matrix.CreateRotationZ(0.7f) * Matrix.CreateRotationX(0.2f) * Matrix.CreateTranslation(0.08f, 0.3f + bob, -0.27f) * root, flash: flash);
            }
        }

        if (State is St.Hook or St.Pulled)
        {
            r.Draw(Models.PipArm, Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
            r.Draw(Models.HookshotGun, Matrix.CreateTranslation(0.12f, 0.52f + bob, 0.32f) * root, flash: flash);
        }
        else if (State == St.Fan)
        {
            float sweep = MathHelper.Clamp(_stateTime / 0.15f, 0, 1);
            r.Draw(Models.PipArm, Matrix.CreateRotationX(-MathHelper.PiOver2 + 0.6f - sweep * 1.0f) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
            r.Draw(Models.GaleFan, Matrix.CreateRotationX(0.5f - sweep * 1.2f) * Matrix.CreateTranslation(0.1f, 0.6f + bob, 0.36f) * root, flash: flash);
        }
        else if (State == St.Bow)
        {
            r.Draw(Models.PipArm, Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
            r.Draw(Models.Bow, Matrix.CreateTranslation(0.0f, 0.55f + bob, 0.38f) * root, flash: flash);
            if (S.HasShield)
                r.Draw(Models.Shield, Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(0.3f, 0.4f + bob, -0.05f) * root, flash: flash);
        }
        else if (State != St.Hold)
        {
            if (Blocking)
            {
                r.Draw(Models.PipArm, Matrix.CreateRotationX(-1.3f) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
                r.Draw(Models.Shield, Matrix.CreateTranslation(0.08f, 0.5f + bob, 0.36f) * root, flash: flash);
            }
            else
            {
                r.Draw(Models.PipArm, Matrix.CreateRotationX(-armSwing) * Matrix.CreateTranslation(shoulderL) * root, flash: flash);
                if (S.HasShield)
                    r.Draw(Models.Shield, Matrix.CreateRotationY(0.5f) * Matrix.CreateTranslation(0.33f, 0.42f + bob, 0.06f) * root, flash: flash);
            }
        }
    }

    private void DrawSwoosh(Renderer3D r, Matrix root, float phi, Vector3 shoulder, float span = 1.6f, float reach = 1.15f)
    {
        const int segs = 12;
        var verts = new Microsoft.Xna.Framework.Graphics.VertexPositionColor[segs * 6];
        float start = span > 2 ? phi - span : MathF.Max(-1.9f, phi - span);
        int n = 0;
        for (int i = 0; i < segs; i++)
        {
            float a0 = MathHelper.Lerp(start, phi, i / (float)segs);
            float a1 = MathHelper.Lerp(start, phi, (i + 1) / (float)segs);
            float alpha0 = i / (float)segs, alpha1 = (i + 1) / (float)segs;
            Vector3 P(float a, float rad) => Vector3.Transform(Vector3.Transform(new Vector3(0, 0, rad), Matrix.CreateRotationY(a)) + shoulder + new Vector3(0, -0.05f, 0), root);
            var c0 = new Color(255, 255, 255) * (alpha0 * 0.6f);
            var c1 = new Color(255, 255, 255) * (alpha1 * 0.6f);
            var in0 = P(a0, 0.45f); var out0 = P(a0, reach);
            var in1 = P(a1, 0.45f); var out1 = P(a1, reach);
            verts[n++] = new(in0, c0 * 0.2f); verts[n++] = new(out0, c0); verts[n++] = new(out1, c1);
            verts[n++] = new(in0, c0 * 0.2f); verts[n++] = new(out1, c1); verts[n++] = new(in1, c1 * 0.2f);
        }
        r.DrawTransparent(verts, n / 3);
    }
}
