using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>Things lying on the ground that the hero collects by touching them.</summary>
public sealed class Pickup : Entity
{
    public readonly ItemKind Kind;
    public float Life = -1;      // < 0: permanent
    public string Id;            // permanent pickups remember being taken
    private float _vy;
    private float _age;

    public Pickup(ItemKind kind, Vector2 pos, string id = null)
    {
        Kind = kind;
        Pos = pos;
        Id = id;
        Radius = 0.3f;
    }

    public override void Added()
    {
        if (Id != null && W.Save.Has("got:" + Id)) Dead = true;
    }

    /// <summary>How a floating or held-up item turns: most spin, but a key leans back to face the camera and rocks, since edge-on it is only a gold stick.</summary>
    public static Matrix Turn(Mesh m, float time, float spin)
        => m == Models.Key || m == Models.BigKey
            ? Matrix.CreateRotationY(MathF.Sin(time * 1.6f) * 0.5f) * Matrix.CreateRotationX(-0.75f)
            : Matrix.CreateRotationY(time * spin);

    public static Mesh MeshFor(ItemKind k) => k switch
    {
        ItemKind.Heart => Models.Heart,
        ItemKind.GemGreen => Models.GemGreen,
        ItemKind.GemBlue => Models.GemBlue,
        ItemKind.GemRed or ItemKind.GemHoard => Models.GemRed,
        ItemKind.Arrows => Models.ArrowBundle,
        ItemKind.Key => Models.Key,
        ItemKind.BigKey => Models.BigKey,
        ItemKind.Bow => Models.Bow,
        ItemKind.HeartContainer => Models.HeartContainer,
        ItemKind.Sunstone => Models.Sunstone,
        ItemKind.Hookshot => Models.HookshotGun,
        ItemKind.Snowheart => Models.Snowheart,
        ItemKind.Bombs => Models.Bomb,
        ItemKind.BombBag => Models.BombBag,
        ItemKind.Emberstone => Models.Emberstone,
        ItemKind.HeartPiece => Models.HeartPiece,
        ItemKind.Lure => Models.Lure,
        ItemKind.FrostLily => Models.FrostLily,
        ItemKind.Purse => Models.Purse,
        ItemKind.Pickaxe => Models.Pickaxe,
        ItemKind.FireOpal => Models.FireOpal,
        ItemKind.GaleFan => Models.GaleFan,
        ItemKind.Galestone => Models.Galestone,
        ItemKind.Kite => Models.KiteToy,
        ItemKind.EmberOre => Models.EmberOre,
        ItemKind.LensPiece => Models.LensPiece,
        ItemKind.DungeonMap => Models.DungeonMap,
        ItemKind.Compass => Models.Compass,
        ItemKind.JumpFeather => Models.JumpFeather,
        ItemKind.Moonpetal => Models.Moonpetal,
        ItemKind.CharmClover => Models.Charms[0],
        ItemKind.CharmSwift => Models.Charms[1],
        ItemKind.CharmWhirl => Models.Charms[2],
        ItemKind.CharmCloud => Models.Charms[3],
        ItemKind.CharmLodestone => Models.Charms[4],
        ItemKind.CharmHearty => Models.Charms[5],
        ItemKind.CharmGuard => Models.Charms[6],
        ItemKind.Shell => Models.Shell,
        ItemKind.GoldenShell => Models.GoldenShell,
        ItemKind.Flippers => Models.Flippers,
        ItemKind.Tidestone => Models.Tidestone,
        _ => Models.Cube,
    };

    public static void DropRandom(GameWorld w, Vector2 pos, ItemKind? forced = null, float chance = 0.4f)
    {
        ItemKind kind;
        // a pot that always holds bombs or arrows gives an ordinary drop until Pip can use them
        if (forced == ItemKind.Bombs && !w.Save.HasBombs || forced == ItemKind.Arrows && !w.Save.HasBow) forced = null;
        if (forced.HasValue) kind = forced.Value;
        else
        {
            bool clover = w.Save.Wearing("clover"); // the Clover Charm: more drops, and more of them hearts
            if (w.Rng.NextDouble() > (clover ? MathF.Min(1, chance + 0.3f) : chance)) return;
            double r = w.Rng.NextDouble();
            bool hurt = w.Save.Hp < w.Save.MaxHp;
            if (hurt && r < (clover ? 0.6 : 0.4)) kind = ItemKind.Heart;
            else if (w.Save.HasBow && w.Save.Arrows < 10 && r < 0.65) kind = ItemKind.Arrows;
            else if (w.Save.HasBombs && w.Save.Bombs < 6 && r < 0.8) kind = ItemKind.Bombs;
            else if (r < 0.9) kind = ItemKind.GemGreen;
            else kind = ItemKind.GemBlue;
        }
        var p = new Pickup(kind, pos) { Life = 10f, _vy = 4f, Y = 0.3f };
        w.Add(p);
    }

    public override void Update(float dt)
    {
        _age += dt;
        if (_vy != 0 || Y > 0)
        {
            _vy -= 18 * dt;
            Y += _vy * dt;
            if (Y <= 0)
            {
                Y = 0;
                _vy = MathF.Abs(_vy) > 2 ? -_vy * 0.35f : 0;
            }
        }
        if (Life > 0)
        {
            Life -= dt;
            if (Life <= 0)
            {
                Dead = true;
                return;
            }
        }
        // the Lodestone Charm draws loose gems in
        if (Kind is ItemKind.GemGreen or ItemKind.GemBlue or ItemKind.GemRed && W.Save.Wearing("lodestone") && _age > 0.3f && Y <= 0.01f)
        {
            var to = W.Player.Pos - Pos;
            float d = to.Length();
            if (d > 0.05f && d < 4.5f)
            {
                var next = Pos + to / d * MathF.Min(d, (3f + 6f * (1 - d / 4.5f)) * dt);
                if (!W.BoxBlocked(next, 0.08f, this, ignoreEntities: true, forFlying: true)) Pos = next;
            }
        }
        float reach = Kind is >= ItemKind.CharmClover and <= ItemKind.CharmGuard or ItemKind.GoldenShell or ItemKind.Moonpetal or ItemKind.HeartPiece or ItemKind.Lure or ItemKind.Kite or ItemKind.FrostLily or ItemKind.Sunstone or ItemKind.Snowheart or ItemKind.Emberstone or ItemKind.Tidestone or ItemKind.Flippers or ItemKind.HeartContainer or ItemKind.Key or ItemKind.BigKey ? 0.85f : 0.6f;
        float delay = Kind is ItemKind.Sunstone or ItemKind.Snowheart or ItemKind.Emberstone or ItemKind.Tidestone or ItemKind.HeartContainer ? 1.2f : 0.25f;
        if (_age > delay && Vector2.Distance(W.Player.Pos, Pos) < reach && W.Player.State is Player.St.Normal or Player.St.Swing or Player.St.Roll)
            Collect();
    }

    private void Collect()
    {
        var s = W.Save;
        switch (Kind)
        {
            case ItemKind.Heart:
                s.Hp = Math.Min(s.MaxHp, s.Hp + (s.Wearing("hearty") ? 4 : 2)); // the Hearty Charm doubles it
                PlaySound("heart");
                break;
            case ItemKind.GemGreen:
                s.Gems = Math.Min(999, s.Gems + 1 * s.GemMultiplier);
                PlaySound("gem");
                break;
            case ItemKind.GemBlue:
                s.Gems = Math.Min(999, s.Gems + 5 * s.GemMultiplier);
                PlaySound("gem");
                break;
            case ItemKind.GemRed:
                s.Gems = Math.Min(999, s.Gems + 20 * s.GemMultiplier);
                PlaySound("gem");
                break;
            case ItemKind.Arrows:
                s.Arrows = Math.Min(s.MaxArrows, s.Arrows + 5);
                PlaySound("gem");
                break;
            case ItemKind.Bombs:
                s.Bombs = Math.Min(s.MaxBombs, s.Bombs + 4);
                PlaySound("gem");
                break;
            case ItemKind.Shell:
                // no item-get pause: a glimmer shell is a quick sparkle and a word at the bottom of the screen
                s.Shells++;
                PlaySound("shell");
                W.Burst(new Vector3(Pos.X, 0.4f, Pos.Y), new Color(250, 230, 255), 10, 2.5f, 0.07f, true);
                W.App.Play.Toast(s.Shells >= Shells.Total ? $"Glimmer Shell! That's all {Shells.Total}!" : $"Glimmer Shell! {s.Shells} of {Shells.Total}");
                break;
            default:
                // big items go through the item-get sequence
                W.App.Play.GiveItem(Kind, true);
                break;
        }
        if (Id != null) s.Set("got:" + Id);
        Dead = true;
    }

    public override void Draw(Renderer3D r)
    {
        if (Life > 0 && Life < 3 && (int)(Life * 10) % 2 == 0) return;
 float hover = Kind is ItemKind.HeartContainer or ItemKind.Sunstone or ItemKind.Snowheart or ItemKind.Key ? 0.45f + MathF.Sin(W.Time * 3) * 0.1f : 0.25f;
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.25f, 0.6f);
        float scale = Kind is ItemKind.HeartContainer or ItemKind.Sunstone or ItemKind.Snowheart or ItemKind.Emberstone ? 1.2f : Kind is ItemKind.Shell or ItemKind.GoldenShell ? 1.7f : Kind == ItemKind.Bombs ? 0.8f : 1f;
        float glow = Kind is ItemKind.Sunstone or ItemKind.Snowheart or ItemKind.Emberstone ? 0.3f + MathF.Sin(W.Time * 4) * 0.15f
            : Kind is ItemKind.Shell or ItemKind.GoldenShell ? 0.12f + MathF.Max(0, MathF.Sin(W.Time * 2.2f + Pos.X)) * 0.25f : 0; // a glimmer shell shimmers now and then
        r.Draw(MeshFor(Kind), Matrix.CreateScale(scale) * Turn(MeshFor(Kind), W.Time, 2.5f) * Matrix.CreateTranslation(Pos.X, Y + hover, Pos.Y), flash: glow);
        if (Kind is ItemKind.Sunstone or ItemKind.Emberstone && W.Rng.NextDouble() < 0.2)
            W.Burst(new Vector3(Pos.X, hover + 0.3f, Pos.Y), new Color(255, 240, 150), 1, 1.5f, 0.06f, true);
    }
}

// ---------------------------------------------------------------- projectiles
public abstract class Projectile : Entity
{
    public Vector2 Vel;
    public Entity Owner;
    public float Life = 3f;
    public float Height = 0.55f;
    public int Damage = 1;

    public override void Update(float dt)
    {
        Life -= dt;
        if (Life <= 0)
        {
            Dead = true;
            return;
        }
        var next = Pos + Vel * dt;
        if (W.BoxBlocked(next, 0.08f, this, ignoreEntities: true, forFlying: true) || !W.InCurrentRoom(next) && W.Map.IsDungeon)
        {
            HitWall();
            return;
        }
        Pos = next;
        Facing = AngleOf(Vel);
        CheckHits();
    }

    protected abstract void CheckHits();

    protected virtual void HitWall()
    {
        Dead = true;
        W.Burst(new Vector3(Pos.X, Height, Pos.Y), new Color(200, 190, 170), 4, 1.5f, 0.07f);
        PlaySound("thunk");
    }
}

public sealed class Arrow : Projectile
{
    /// <summary>Lit by flying through a torch or a brazier's flame: it lights a cold brazier it strikes.</summary>
    public bool Flaming;

    public Arrow(Entity owner, Vector2 dir, float speed)
    {
        Owner = owner;
        Vel = dir * speed;
        Radius = 0.15f;
        Life = 1.6f;
        Facing = AngleOf(dir);
    }

    protected override void CheckHits()
    {
        foreach (var e in W.Entities)
        {
            if (e == Owner || e.Dead || e == this || e is Projectile || e is Pickup) continue;
            if (!W.IsActive(e)) continue;
            bool touching;
            if (e.Half != Vector2.Zero)
                touching = MathF.Abs(e.Pos.X - Pos.X) < e.Half.X + 0.1f && MathF.Abs(e.Pos.Y - Pos.Y) < e.Half.Y + 0.1f;
            else touching = Vector2.Distance(e.Pos, Pos) < e.Radius + 0.15f;
            if (!touching) continue;
            if (e is Fire fire && fire.Burning)
            {
                // through the flame: the arrow catches and flies on, burning
                if (!Flaming) { Flaming = true; PlaySound("flame", 0.6f); }
                continue;
            }
            if (e.Hittable)
            {
                e.TakeHit(new Hit { Damage = Damage, Kind = HitKind.Arrow, From = Pos - Vel * 0.05f, Source = this, Flame = Flaming });
                Dead = true;
                return;
            }
            if (e.BlocksArrows)
            {
                HitWall();
                return;
            }
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.12f, 0.5f);
        r.Draw(Models.ArrowMesh, Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y));
        if (Flaming)
        {
            var tip = Pos + FacingDir * 0.3f;
            r.Draw(Models.Flame, Matrix.CreateScale(0.55f) * Matrix.CreateRotationY(W.Time * 9) * Matrix.CreateTranslation(tip.X, Height - 0.12f, tip.Y), flash: 0.4f, outline: false);
        }
    }
}

/// <summary>Projectiles fired by enemies; the hero's shield can block them.</summary>
/// <summary>A boss whose own shots Pip can bat back at it: told when one comes home. Returns true if the shot is used up.</summary>
public interface IShotCatcher
{
    bool FireballReturned(EnemyShot shot);
}

public sealed class EnemyShot : Projectile
{
    public enum Kind { Arrow, Rock, Fireball, IceShard, BigFireball, Feather, WaterOrb, Clod, Goo }
    public readonly Kind K;
    private float _spin;
    public bool Reflectable;   // Pip's sword can bat it back
    public bool Reflected;     // currently heading back at its caster

    public override bool Hittable => Reflectable && !Reflected;

    public override bool TakeHit(Hit hit)
    {
        if (!Reflectable || Reflected || hit.Kind != HitKind.Sword) return false;
        Reflected = true;
        var target = Owner != null && !Owner.Dead ? Owner.Pos : Pos - Vel;
        var dir = target - Pos;
        if (dir.LengthSquared() < 0.001f) dir = -Vel;
        Vel = Vector2.Normalize(dir) * Vel.Length() * 1.35f;
        Life = 3f;
        PlaySound("reflect");
        W.Burst(new Vector3(Pos.X, Height, Pos.Y), Color.White, 8, 3, 0.08f, true);
        return true;
    }

    /// <summary>The caster bats it back towards Pip (a rally).</summary>
    public void Rally()
    {
        Reflected = false;
        var dir = W.Player.Pos - Pos;
        if (dir.LengthSquared() < 0.001f) dir = -Vel;
        Vel = Vector2.Normalize(dir) * MathF.Min(13f, Vel.Length() * 1.1f);
        Life = 3f;
        PlaySound("reflect");
    }

    public EnemyShot(Entity owner, Vector2 dir, float speed, Kind kind, int damage)
    {
        Owner = owner;
        Vel = dir * speed;
        K = kind;
        Damage = damage;
        Radius = kind == Kind.Rock ? 0.35f : 0.15f;
        Life = 3f;
        Facing = AngleOf(dir);
        Height = kind == Kind.Rock ? 0.5f : 0.55f;
    }

    protected override void CheckHits()
    {
        if (Reflected)
        {
            if (Owner is IShotCatcher c && !Owner.Dead && Vector2.Distance(Owner.Pos, Pos) < Owner.Radius + Radius + 0.2f)
            {
                if (c.FireballReturned(this)) Dead = true;
            }
            return;
        }
        var p = W.Player;
        if (Vector2.Distance(p.Pos, Pos) < p.Radius + Radius)
        {
            bool hit = p.TakeHit(new Hit { Damage = Damage, Kind = HitKind.Contact, From = Pos - Vel * 0.1f, Source = this });
            if (hit || p.Invuln <= 0)
            {
                Dead = true;
                if (K == Kind.Rock) W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Pal.Rock, 10, 3, 0.12f);
                if (K == Kind.Clod) W.Burst(new Vector3(Pos.X, Height, Pos.Y), Models.Soil, 8, 2.5f, 0.09f);
                if (K == Kind.Goo) W.Burst(new Vector3(Pos.X, Height, Pos.Y), Models.SnailGoo, 8, 2.2f, 0.08f);
            }
        }
    }

    protected override void HitWall()
    {
        base.HitWall();
        if (K == Kind.Clod) W.Burst(new Vector3(Pos.X, Height, Pos.Y), Models.Soil, 8, 2.5f, 0.09f);
        if (K == Kind.Goo) W.Burst(new Vector3(Pos.X, Height, Pos.Y), Models.SnailGoo, 8, 2.2f, 0.08f);
        if (K == Kind.Rock)
        {
            W.Burst(new Vector3(Pos.X, 0.5f, Pos.Y), Pal.Rock, 10, 3, 0.12f);
            PlaySound("smash");
        }
    }

    public override void Update(float dt)
    {
        _spin += dt * 10;
        if (Reflected && Owner != null && !Owner.Dead)
        {
            // a returned fireball curves after its caster
            var want = Vector2.Normalize(Owner.Pos - Pos + new Vector2(0.0001f, 0)) * Vel.Length();
            Vel = Vector2.Lerp(Vel, want, MathF.Min(1, dt * 5));
        }
        base.Update(dt);
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), Radius, 0.5f);
        switch (K)
        {
            case Kind.Arrow:
                r.Draw(Models.ArrowMesh, Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), new Color(255, 180, 180));
                break;
            case Kind.Feather:
                r.Draw(Models.Feather, Matrix.CreateRotationZ(_spin * 0.3f) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y));
                break;
            case Kind.Goo:
                r.Draw(Models.WaterOrb, Matrix.CreateScale(0.8f + MathF.Sin(_spin * 2) * 0.08f) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), Models.SnailGoo, 0.15f, false);
                break;
            case Kind.Clod:
                r.Draw(Models.DirtClod, Matrix.CreateRotationX(_spin) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y));
                break;
            case Kind.Rock:
                r.Draw(Models.Rock, Matrix.CreateRotationX(_spin) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y));
                break;
            case Kind.IceShard:
                r.Draw(Models.IceShard, Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), flash: 0.2f);
                break;
            case Kind.WaterOrb:
            {
                float s = 1.0f + MathF.Sin(_spin * 2) * 0.1f;
                r.Draw(Models.WaterOrb, Matrix.CreateScale(s) * Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), Reflected ? new Color(220, 245, 255) : null, Reflected ? 0.5f : 0.25f, false);
                if (W.Rng.NextDouble() < 0.5) W.Burst(new Vector3(Pos.X, Height, Pos.Y), new Color(150, 210, 255), 1, 0.8f, 0.07f, true);
                break;
            }
            case Kind.BigFireball:
            {
                float s = 1.6f + MathF.Sin(_spin * 2) * 0.12f;
                r.Draw(Models.Fireball, Matrix.CreateScale(s) * Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), Reflected ? new Color(200, 230, 255) : null, 0.5f, false);
                if (W.Rng.NextDouble() < 0.6) W.Burst(new Vector3(Pos.X, Height, Pos.Y), Reflected ? new Color(180, 220, 255) : Pal.Flame, 1, 0.8f, 0.08f, true);
                break;
            }
            default:
                r.Draw(Models.Fireball, Matrix.CreateScale(0.9f) * Matrix.CreateRotationY(_spin) * Matrix.CreateTranslation(Pos.X, Height, Pos.Y), flash: 0.45f, outline: false);
                break;
        }
    }
}
