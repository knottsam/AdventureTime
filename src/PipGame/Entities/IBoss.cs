using System;
using Microsoft.Xna.Framework;
using PipGame.World;

namespace PipGame.Entities;

/// <summary>What the HUD health bar and the shared boss-lair setup need from a boss.</summary>
public interface IBoss
{
    /// <summary>Shown over the health bar and on the wake-up banner.</summary>
    string BossName { get; }
    bool Awake { get; }
    bool Dying { get; }
    bool Phase2 { get; }
    float HpFraction { get; }
    /// <summary>Health-bar fill colour, which changes in phase two.</summary>
    Color BarColour { get; }
    Action<GameWorld> OnDefeated { get; set; }
    Action<GameWorld> OnAwake { get; set; }
    void Wake();
}

/// <summary>
/// A creature the model gallery (the `gallery` test script) can hold in each of its poses in turn.
/// Setting <see cref="GalleryPose"/> to one of <see cref="Poses"/> holds it there, still; null lets it move as usual.
/// </summary>
public interface IPosable
{
    IReadOnlyList<string> Poses { get; }
    string GalleryPose { get; set; }
}
