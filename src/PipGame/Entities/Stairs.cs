using Microsoft.Xna.Framework;
using PipGame.Core;

namespace PipGame.Entities;

/// <summary>
/// A stair between two floors of a dungeon, one tile. Stepping onto it fades out and puts Pip by the
/// stair at the other end (To, facing ToFacing), in the same map, so nothing Pip has done is undone.
/// The steps run north: build a stair with a wall to its north. A stair down can be sealed with a
/// stone lid (IsOpen false) until something opens it, such as climbing up to it from below (OnUse); a stair up
/// can be barred the same way, by a hatch bolted from above, until someone comes down it.
/// </summary>
public sealed class Stairs : Entity
{
    public readonly bool Down;
    public readonly Vector2 To;
    public readonly float ToFacing;
    public Func<World.GameWorld, bool> IsOpen;
    public Action<World.GameWorld> OnUse;

    public Stairs(Vector2 pos, bool down, Vector2 to, float toFacing)
    {
        Pos = pos;
        Down = down;
        To = to;
        ToFacing = toFacing;
        Radius = 0.01f;
    }

    public bool Open => IsOpen?.Invoke(W) ?? true;

    public override void Update(float dt)
    {
        var p = W.Player;
        if (!Open || p.State != Player.St.Normal || W.App.Play.Fading || W.RoomTransition > 0) return;
        if (MathF.Abs(p.Pos.X - Pos.X) < 0.4f && MathF.Abs(p.Pos.Y - Pos.Y) < 0.4f && W.App.Play.MoveWithin(To, ToFacing))
            OnUse?.Invoke(W);
    }

    public override bool CanInteract => !Open;
    public override string InteractLabel => "Look";
    public override void Interact() => W.App.Play.Say("", new[] { Down ? "A stone lid seals a stair going down. It won't budge from up here." : "The stair climbs to a hatch, bolted shut from above. It won't budge from down here." });

    public override void Draw(Renderer3D r)
    {
        var at = Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        if (!Down)
        {
            r.Draw(Models.StairUp, at);
            if (!Open) r.Draw(Models.StairBarred, at); // boards nailed across, the hatch bolted above
            return;
        }
        r.Draw(!Open ? Models.StairLid : Models.StairDown, at, outline: !Open);
    }
}
