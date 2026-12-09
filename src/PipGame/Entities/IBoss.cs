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
