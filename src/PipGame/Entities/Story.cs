using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// One of the twelve carved stones of the Old Song (see <see cref="Story"/>). Read with Interact, it shows
/// its verse and records it ("verse:N"); its carving glows gold from then on.
/// </summary>
public sealed class SongStone : Entity
{
    public readonly int Verse;

    public SongStone(int verse, Vector2 pos)
    {
        Verse = verse;
        Pos = pos;
        Solid = true;
        Radius = 0.32f;
    }

    public override bool CanInteract => true;
    public override string InteractLabel => "Read";
    public bool Read => W.Save.Has(Story.VerseFlag(Verse));

    public override void Interact()
    {
        bool first = !Read;
        PlaySound("talk");
        W.Save.Set(Story.VerseFlag(Verse));
        int found = Story.Found(W.Save);
        W.App.Play.Say("", new[] { "An old stone, carved with a verse of the Old Song.\n\n" + Story.Verses[Verse - 1] }, () =>
        {
            if (!first) return;
            W.App.Audio.Play("secret");
            W.App.Play.Toast(found == Story.VerseCount ? "The Old Song is whole!" : $"Old Song: {found} of {Story.VerseCount} verses");
            if (found == Story.VerseCount)
                W.App.Play.Say("", new[] { "Pip knows every verse of the Old Song now. Somewhere deep below the meadow, something old is listening." });
        });
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.42f);
        var root = Root(1.15f);
        r.Draw(Models.SongStone, root);
        if (Read) r.Draw(Models.SongStoneGlyphs, root, null, 0.25f + 0.1f * MathF.Sin(W.Time * 1.6f + Verse));
        else r.Draw(Models.SongStoneGlyphs, root, new Color(120, 112, 128));
    }
}

/// <summary>
/// A glimpse of Corvin as a crow in his pointed hat, watching Pip from a perch (or circling high over
/// the water) until Pip comes near, then flapping away for good. Seen, it sets its flag; it only appears
/// while <see cref="When"/> holds and the flag isn't set.
/// </summary>
public sealed class WatchingCrow : Entity
{
    public readonly string Flag;
    private readonly Func<SaveData, bool> _when;
    private readonly float _near;
    private readonly Vector2 _circle; // the middle of the circle it wheels round, if it's flying
    private readonly float _circleR;
    private float _flying = -1;       // seconds since it took off, or -1 while it's watching
    private Vector2 _away;
    private float _phase;

    public WatchingCrow(Vector2 pos, float height, string flag, Func<SaveData, bool> when, float near = 4.5f)
    {
        Pos = pos;
        Y = height;
        Flag = flag;
        _when = when;
        _near = near;
        Radius = 0.2f;
        Persistent = true;
    }

    /// <summary>A crow wheeling round a point high in the air, rather than perched.</summary>
    public WatchingCrow(Vector2 centre, float radius, float height, string flag, Func<SaveData, bool> when, float near)
        : this(centre + new Vector2(radius, 0), height, flag, when, near)
    {
        _circle = centre;
        _circleR = radius;
    }

    public bool Flown => _flying >= 0;

    public override void Added()
    {
        if (W.Save.Has(Flag) || !_when(W.Save)) Dead = true;
    }

    public override void Update(float dt)
    {
        _phase += dt;
        if (_flying < 0)
        {
            if (_circleR > 0)
            {
                float a = _phase * 0.7f;
                var was = Pos;
                Pos = _circle + new Vector2(MathF.Cos(a), MathF.Sin(a)) * _circleR;
                if (Pos != was) Facing = AngleOf(Pos - was);
            }
            else
            {
                var to = W.Player.Pos - Pos;
                if (to.LengthSquared() < 100) Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(AngleOf(to) - Facing) * MathF.Min(1, dt * 2));
            }
            if (Vector2.Distance(W.Player.Pos, Pos) < _near && W.RoomTransition <= 0)
            {
                // seen: off it goes, away from Pip and up
                W.Save.Set(Flag);
                _flying = 0;
                var d = Pos - W.Player.Pos;
                _away = d.LengthSquared() > 0.01f ? Vector2.Normalize(d) : new Vector2(0, -1);
                _away = Vector2.Normalize(_away + new Vector2(0, -0.6f));
                Facing = AngleOf(_away);
                PlaySound("swing", 0.6f, 0.4f);
            }
            return;
        }
        _flying += dt;
        Pos += _away * dt * MathF.Min(7, 2 + _flying * 4);
        Y += dt * MathF.Min(4, 1 + _flying * 3);
        if (_flying > 3.5f) Dead = true;
    }

    public override void Draw(Renderer3D r)
    {
        if (Y < 0.6f) r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.22f);
        bool air = _flying >= 0 || _circleR > 0;
        float flap = air ? MathF.Sin(_phase * (_flying >= 0 ? 22 : 9)) * 0.8f : 0;
        float bob = air ? 0 : MathF.Max(0, MathF.Sin(_phase * 1.3f)) * 0.03f;
        // in the air it leans forward into its flight, rather than hanging upright
        var root = Matrix.CreateTranslation(0, bob, 0) * Matrix.CreateRotationX(air ? 0.75f : 0) * Root(0.5f);
        r.Draw(Models.CorvinBody, root);
        r.Draw(Models.CorvinWing, Matrix.CreateRotationZ(-0.15f - flap) * Matrix.CreateTranslation(0.3f, 0.85f, 0) * root);
        r.Draw(Models.CorvinWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(0.15f + flap) * Matrix.CreateTranslation(-0.3f, 0.85f, 0) * root);
        float tilt = air ? 0 : MathF.Sin(_phase * 0.8f) * 0.25f; // a slow, curious tilt of the head
        r.Draw(Models.CorvinHead, Matrix.CreateRotationZ(tilt) * Matrix.CreateTranslation(0, 1.12f, 0.02f) * root);
    }
}

/// <summary>A big black feather left where Corvin watched from: looked at with Interact, it's picked up and its flag set.</summary>
public sealed class BlackFeather : Entity
{
    public readonly string Flag;
    private readonly Func<SaveData, bool> _when;
    private readonly string[] _text;

    public BlackFeather(Vector2 pos, float facing, string flag, Func<SaveData, bool> when, params string[] text)
    {
        Pos = pos;
        Facing = facing;
        Flag = flag;
        _when = when;
        _text = text;
        Radius = 0.3f;
    }

    public override void Added()
    {
        if (W.Save.Has(Flag) || !_when(W.Save)) Dead = true;
    }

    public override bool CanInteract => true;
    public override string InteractLabel => "Look";

    public override void Interact()
    {
        PlaySound("talk");
        W.Save.Set(Flag);
        Dead = true;
        W.App.Play.Say("", _text);
    }

    public override void Draw(Renderer3D r)
    {
        // the feather stirs a little in the draught
        var sway = Matrix.CreateRotationY(MathF.Sin(W.Time * 1.1f + Pos.X) * 0.08f);
        r.Draw(Models.BlackFeather, sway * Root(1.3f));
    }
}

/// <summary>
/// The quiet room in the Vault of Seasons that the whole Old Song opens: a bare tree, an empty nest, and
/// the memory of a young crow calling for the seasons from its one long branch. When Pip comes near, the
/// memory plays out once (setting <see cref="Story.MemoryFlag"/>), and then the branch is empty.
/// </summary>
public sealed class CrowMemory : Entity
{
    private bool _playing;
    private float _calling; // how far the young crow has his head thrown back to call
    private const float Size = 1.4f; // the tree's scale
    private static readonly Vector3 Perch = new(0.92f, 1.74f, 0); // on the long branch, in the tree's space

    public CrowMemory(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.3f;
    }

    public bool Seen => W.Save.Has(Story.MemoryFlag);
    public bool Playing => _playing;
    private Vector3 CrowAt => new(Pos.X + Perch.X * Size, Perch.Y * Size, Pos.Y + Perch.Z * Size);

    public override void Update(float dt)
    {
        float callTarget = _playing ? 0.5f + 0.5f * MathF.Sin(W.Time * 5) : 0;
        _calling += (callTarget - _calling) * MathF.Min(1, dt * 8);
        if (_playing || Seen || W.RoomTransition > 0) return;
        if (W.CurrentRoom != Vault.MemoryRoom || Vector2.Distance(W.Player.Pos, Pos) > 4.8f) return;
        _playing = true;
        var play = W.App.Play;
        bool redeemed = W.Save.Has(Vault.RedeemedFlag);
        play.Say("", new[]
        {
            "The room is very still. A bare tree grows out of the stone, and on its one long branch sits a young crow: small and round, with no hat at all.",
        }, () => play.Say("Young crow", new[]
        {
            "Spring! Spring, it's me! Please come now. The snow's so deep, and I'm so cold.",
            "...Summer, then? Anyone? I'll be ever so good. I'll wait right here.",
            "Somebody? Please?",
        }, () => play.Say("", new[]
        {
            "Nobody answers. The young crow calls until his voice is thin as a reed, and the year goes on turning the way it always has: slowly, in its own good time.",
            "Then the branch is empty, and Pip is alone. It was a memory, kept down here among the seasons, from long ago, when a young crow climbed the hill to call.",
            redeemed
                ? "Pip thinks of Corvin back in Bramblewick, sweeping the square every morning, and is glad that someone answers him now."
                : "From somewhere beyond the walls comes the same voice, older now, and very tired, waiting in the Turning Core.",
        }, () =>
        {
            _playing = false;
            W.Save.Set(Story.MemoryFlag);
            W.Burst(CrowAt, Models.CrowSheen, 10, 1.2f, 0.08f, true);
        })));
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.6f);
        r.Draw(Models.BareTree, Matrix.CreateScale(Size) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y));
        r.Draw(Models.OldNest, Matrix.CreateScale(1.2f) * Matrix.CreateTranslation(Pos.X - 0.9f, 0, Pos.Y + 0.8f));
        if (Seen && !_playing) return;
        // the young crow, facing south over the room, his head thrown back as he calls
        var root = Matrix.CreateScale(1.6f) * Matrix.CreateTranslation(CrowAt);
        const float ghost = 0.75f; // a memory, not quite there
        r.Draw(Models.YoungCrowBody, root, null, 0, true, ghost);
        r.Draw(Models.YoungCrowWing, Matrix.CreateRotationZ(-0.1f - _calling * 0.3f) * Matrix.CreateTranslation(0.16f, 0.4f, 0) * root, null, 0, true, ghost);
        r.Draw(Models.YoungCrowWing, Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationZ(0.1f + _calling * 0.3f) * Matrix.CreateTranslation(-0.16f, 0.4f, 0) * root, null, 0, true, ghost);
        r.Draw(Models.YoungCrowHead, Matrix.CreateRotationX(-0.7f * _calling) * Matrix.CreateTranslation(0, 0.46f, 0.08f) * root, null, 0, true, ghost);
    }
}
