using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>
/// A season crystal in the Vault of Seasons. Strike it (sword, arrow, hookshot or bomb) and the vault
/// turns to the next season Pip has the stone for. It glows the colour of the season it's in, and is
/// cold and grey until the first stone is home.
/// </summary>
public sealed class SeasonCrystal : Entity
{
    private float _cool;

    public SeasonCrystal(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.36f;
    }

    public override bool Hittable => true;

    public override bool TakeHit(Hit hit)
    {
        if (hit.Kind is not (HitKind.Sword or HitKind.Arrow or HitKind.Hook or HitKind.Explosion)) return false;
        if (_cool > 0) return true;
        _cool = 1.0f;
        var next = Vault.Next(W.Save);
        if (next == Season.Grey)
        {
            PlaySound("clink");
            W.App.Play.Toast("The crystal is cold. It needs a season stone's power.");
            return true;
        }
        Flash = 1;
        Vault.SetSeason(W, next);
        return true;
    }

    public override void Update(float dt)
    {
        if (_cool > 0) _cool -= dt;
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.4f);
        r.Draw(Models.TideBase, Root());
        var season = Vault.Current(W.Save);
        float glow = season == Season.Grey ? Flash * 0.5f : 0.25f + MathF.Sin(W.Time * 2.5f) * 0.1f + Flash * 0.5f;
        r.Draw(Models.TideGem, Matrix.CreateRotationY(W.Time * 0.8f) * Matrix.CreateTranslation(Pos.X, MathF.Sin(W.Time * 2f) * 0.04f, Pos.Y), Vault.Colour(season), glow);
    }
}

/// <summary>The four sockets of the Dial Hall's season dial: each holds its stone once Pip has taken it back, and the season's own stone glows.</summary>
public sealed class SeasonSockets : Entity
{
    public SeasonSockets(Vector2 centre)
    {
        Pos = centre;
        Radius = 0.01f;
    }

    /// <summary>Where each season's socket is: spring north, summer east, autumn south, winter west.</summary>
    public static Vector2 Offset(Season season) => season switch
    {
        Season.Spring => new Vector2(0, -1.62f),
        Season.Summer => new Vector2(1.62f, 0),
        Season.Autumn => new Vector2(0, 1.62f),
        _ => new Vector2(-1.62f, 0),
    };

    public override void Draw(Renderer3D r)
    {
        var cur = Vault.Current(W.Save);
        foreach (var st in Vault.Stones)
        {
            if (!W.Save.Has("got:" + st.id)) continue;
            var p = Pos + Offset(st.season);
            float bob = MathF.Sin(W.Time * 2f + (int)st.season) * 0.04f;
            float glow = st.season == cur ? 0.3f + MathF.Sin(W.Time * 3f) * 0.1f : 0;
            r.Draw(Pickup.MeshFor(st.kind), Matrix.CreateScale(0.8f) * Matrix.CreateRotationY(W.Time * 0.6f) * Matrix.CreateTranslation(p.X, 0.12f + bob, p.Y), flash: glow);
        }
    }
}

/// <summary>
/// The great sails beside the winter wing's gate: far too heavy for the Gale Fan, they turn only in
/// the vault's autumn wind. Once they've turned, the gate stays open (see Vault.SetSeason).
/// </summary>
public sealed class SeasonSails : Entity
{
    private float _angle, _spin;

    public SeasonSails(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Radius = 0.35f;
    }

    public override void Update(float dt)
    {
        float target = Vault.Current(W.Save) == Season.Autumn ? 5f : 0f;
        _spin += (target - _spin) * MathF.Min(1, dt * 1.5f);
        _angle += _spin * dt;
        if (_spin > 1f && W.Rng.NextDouble() < 0.2)
        {
            // leaves on the wind
            var at = new Vector3(Pos.X + (float)W.Rng.NextDouble() * 2 - 1, 1.2f + (float)W.Rng.NextDouble(), Pos.Y + 0.4f);
            W.Particles.Add(new Particle { Pos = at, Vel = new Vector3(-2.5f, 0.3f, 0.6f), Color = Vault.Colour(Season.Autumn), Size = 0.08f, Life = 1.2f, MaxLife = 1.2f, Gravity = 0.6f });
        }
    }

    public override void Draw(Renderer3D r)
    {
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.5f);
        r.Draw(Models.SailPost, Root());
        r.Draw(Models.PinwheelSails, Matrix.CreateScale(2.4f) * Matrix.CreateRotationZ(_angle) * Matrix.CreateTranslation(Pos.X, 1.9f, Pos.Y + 0.3f));
    }
}

/// <summary>
/// A wall of old ice across the doorway to the vault's autumn wing. It melts away the first time
/// summer comes to the vault, and stays gone.
/// </summary>
public sealed class VaultIce : Entity
{
    private float _melt = -1;

    public VaultIce(Vector2 pos)
    {
        Pos = pos;
        Solid = true;
        Half = new Vector2(0.5f, 1.0f);
        Radius = 0.5f;
    }

    public override void Added()
    {
        if (Vault.GateOpen(W.Save, Season.Autumn)) Dead = true;
    }

    public override bool CanInteract => _melt < 0;
    public override string InteractLabel => "Look";

    public override void Interact() =>
        W.App.Play.Say("", new[] { "Ice, old and blue and very thick. The sword just skids off it.", "Only summer's warmth could melt this." });

    public override void Update(float dt)
    {
        // it melts while Pip watches: the first time Pip is in the room after summer has come
        if (_melt < 0 && Vault.GateOpen(W.Save, Season.Autumn))
        {
            _melt = 0;
            PlaySound("secret");
        }
        if (_melt < 0) return;
        _melt += dt * 0.8f;
        if (W.Rng.NextDouble() < 0.5)
            W.Burst(new Vector3(Pos.X + (float)W.Rng.NextDouble() - 0.5f, 0.5f + (float)W.Rng.NextDouble(), Pos.Y + (float)W.Rng.NextDouble() * 2 - 1), new Color(200, 235, 255), 2, 1.5f, 0.08f);
        if (_melt >= 1)
        {
            Dead = true;
            W.Poof(new Vector3(Pos.X, 0.6f, Pos.Y));
        }
    }

    public override void Draw(Renderer3D r)
    {
        float s = _melt < 0 ? 1 : 1 - _melt;
        foreach (float i in new[] { -0.5f, 0.5f })
            r.Draw(Models.IceBlock, Matrix.CreateScale(1, s, 1) * Matrix.CreateRotationY(i * 0.5f + Pos.X) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y + i), flash: _melt > 0 ? _melt * 0.5f : 0);
    }
}

/// <summary>The stair down into the Vault of Seasons, opened in the Sunken Ruin's entrance hall when Corvin takes the stones.</summary>
public sealed class Stairway : Entity
{
    public Stairway(Vector2 pos)
    {
        Pos = pos;
        Radius = 0.01f;
    }

    public override void Draw(Renderer3D r) => r.Draw(Models.Stairway, Matrix.CreateTranslation(Pos.X, 0, Pos.Y), outline: false);
}
