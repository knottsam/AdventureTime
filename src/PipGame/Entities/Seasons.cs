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
    /// <summary>While this says so the crystal won't turn (Corvin holds it with his spell).</summary>
    public Func<GameWorld, bool> Locked;
    public bool IsLocked => Locked?.Invoke(W) == true;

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
        if (IsLocked)
        {
            PlaySound("clink");
            W.App.Play.Toast("A dark spell holds this crystal fast.");
            return true;
        }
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
        bool locked = IsLocked;
        float glow = locked ? 0 : season == Season.Grey ? Flash * 0.5f : 0.25f + MathF.Sin(W.Time * 2.5f) * 0.1f + Flash * 0.5f;
        r.Draw(Models.TideGem, Matrix.CreateRotationY(W.Time * 0.8f) * Matrix.CreateTranslation(Pos.X, MathF.Sin(W.Time * 2f) * 0.04f, Pos.Y), locked ? new Color(70, 60, 90) : Vault.Colour(season), glow);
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

/// <summary>
/// A tree in the Sleeping Orchard. The small ones simply wear the vault's season. The great one sleeps,
/// bare, until Pip stays in the orchard to watch spring, summer and autumn come one after another: it
/// blossoms in spring, fruits in summer, and in autumn lets its fruit fall (a Heart Piece). A season
/// turned anywhere else, or out of order, sends it back to sleep.
/// </summary>
public sealed class OrchardTree : Entity
{
    public readonly bool Great;
    /// <summary>How far through its year the great tree has woken: 0 asleep, 1 blossom, 2 fruit, 3 fruit fallen.</summary>
    public int Stage;
    private static readonly Season[] Year = { Season.Spring, Season.Summer, Season.Autumn };
    private float _shake;

    public OrchardTree(Vector2 pos, bool great)
    {
        Pos = pos;
        Great = great;
        Solid = true;
        Radius = great ? 0.9f : 0.45f;
    }

    public override void Added()
    {
        if (Great && W.Save.Has(Vault.OrchardFlag)) Stage = 3;
    }

    public void SeasonTurned(Season season, bool watched)
    {
        if (!Great || Stage >= 3) return;
        int was = Stage;
        if (watched && season == Year[Stage]) Stage++;
        else Stage = watched && season == Season.Spring ? 1 : 0;
        if (Stage == was) return;
        _shake = 0.6f;
        if (Stage == 0) { PlaySound("tick"); return; }
        W.Burst(new Vector3(Pos.X, 2.6f, Pos.Y), Canopy(), 16, 2.5f, 0.12f);
        if (Stage < 3) { PlaySound("switch"); return; }
        // autumn: the fruit falls
        W.Save.Set(Vault.OrchardFlag);
        W.Add(new Pickup(ItemKind.HeartPiece, Vault.OrchardFruitPos, "hp_orchard") { Y = 2.2f });
        PlaySound("secret");
        W.App.Play.Toast("The old tree stirs, and lets its fruit fall.");
    }

    public override bool CanInteract => Great && Stage == 0;
    public override string InteractLabel => "Look";

    public override void Interact() =>
        W.App.Play.Say("", new[] { "An old, old tree, fast asleep. Its bark is cold.", "It seems to be waiting for something: a whole year, perhaps." });

    /// <summary>The canopy's colour: the great tree's by how far it has woken, a small one's by the season.</summary>
    private Color Canopy()
    {
        var season = Great ? Stage switch { 1 => Season.Spring, 2 => Season.Summer, 3 => Season.Autumn, _ => Season.Grey } : Vault.Current(W.Save);
        return season switch
        {
            Season.Spring => new Color(255, 190, 220),
            Season.Summer => new Color(110, 190, 90),
            Season.Autumn => new Color(232, 128, 62),
            _ => Color.Transparent,
        };
    }

    public override void Update(float dt)
    {
        if (_shake > 0) _shake -= dt;
    }

    public override void Draw(Renderer3D r)
    {
        float s = Great ? 1.7f : 1f;
        float sway = _shake > 0 ? MathF.Sin(_shake * 40) * 0.05f : MathF.Sin(W.Time * 0.8f + Pos.X) * 0.015f;
        var root = Matrix.CreateScale(s) * Matrix.CreateRotationZ(sway) * Matrix.CreateRotationY(Pos.X * 1.7f) * Matrix.CreateTranslation(Pos.X, 0, Pos.Y);
        r.DrawShadow(new Vector3(Pos.X, 0, Pos.Y), 0.6f * s);
        r.Draw(Models.OrchardTrunk, root);
        var c = Canopy();
        if (c.A == 0) return; // bare
        r.Draw(Models.OrchardCanopy, root, c);
        if (Great && Stage == 2) r.Draw(Models.OrchardFruit, root, flash: 0.2f + MathF.Sin(W.Time * 3) * 0.1f);
    }
}
