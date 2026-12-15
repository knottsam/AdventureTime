using Microsoft.Xna.Framework;
using PipGame.Core;

namespace PipGame.Entities;

public enum HitKind { Sword, Arrow, Contact, Explosion, Roll, Hook, Gust }

public struct Hit
{
    public int Damage;
    public HitKind Kind;
    public Vector2 From;      // world XZ of the attacker
    public Entity Source;
    public float Chill;       // seconds of frostbite (slow walking) it gives Pip if it lands
    public bool Blade;        // struck with the Ember Blade: one extra damage to anything but a boss
    public bool Flame;        // a burning arrow, lit by passing through a torch or brazier: lights what it strikes
}

public abstract class Entity
{
    public World.GameWorld W;
    public Vector2 Pos;           // world X, Z
    public float Y;               // height above ground (for hops, item lifts)
    public float Radius = 0.35f;
    public float Facing;          // radians; 0 = facing south (+Z)
    public bool Dead;
    public bool Solid;            // blocks other entities' movement
    public Vector2 Half;          // optional rectangular collision half-size (else Radius square)
    public Vector2 CollHalf => Half != Vector2.Zero ? Half : new Vector2(Radius);
    public bool Persistent;       // always updated, even outside the active room
    public float Flash;           // white damage flash
    public float Invuln;

    public Vector3 Pos3 => new(Pos.X, Y, Pos.Y);
    public Vector2 FacingDir => new(MathF.Sin(Facing), MathF.Cos(Facing));

    /// <summary>Plays a sound effect from where this is, so it pans and fades by its place on screen.</summary>
    public void PlaySound(string name, float vol = 1f, float pitch = 0f) => W.App.Audio.Play(name, vol, pitch, Pos);

    public static float AngleOf(Vector2 dir) => MathF.Atan2(dir.X, dir.Y);

    public virtual void Added() { }
    public virtual void Update(float dt) { }
    public abstract void Draw(Renderer3D r);

    /// <summary>Called when a sword, arrow etc. hits this entity. Returns true if the hit counted.</summary>
    public virtual bool TakeHit(Hit hit) => false;

    /// <summary>True when the hero can press Interact on this entity.</summary>
    public virtual bool CanInteract => false;
    public virtual void Interact() { }
    public virtual string InteractLabel => "Talk";

    /// <summary>Whether this entity takes sword hits / blocks arrows.</summary>
    public virtual bool Hittable => false;

    /// <summary>The hookshot bites into this and pulls Pip across (posts, targets).</summary>
    public virtual bool HookAnchor => false;
    public virtual bool BlocksArrows => Solid;

    public bool Overlaps(Entity o, float extra = 0) => Vector2.Distance(Pos, o.Pos) < Radius + o.Radius + extra;

    protected Matrix Root(float scale = 1f) =>
        Matrix.CreateScale(scale) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Pos.X, Y, Pos.Y);
}
