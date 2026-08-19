using System;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Playable factions in the prototype.
    /// </summary>
    public enum FactionType
    {
        Earth = 0,
        Moon = 1,
        Mars = 2
    }

    /// <summary>
    /// Core resources used by every faction.
    /// </summary>
    public enum ResourceType
    {
        LifeSupplies = 0,
        NuclearFuel = 1,
        BioSamples = 2,
        IndustrialMaterials = 3,
        RareMaterials = 4
    }

    /// <summary>
    /// The four independent technology branches.
    /// </summary>
    public enum TechBranch
    {
        Infrastructure = 0,
        DeepSpace = 1,
        Mining = 2,
        Trade = 3
    }

    /// <summary>
    /// Main player-facing action categories.
    /// </summary>
    public enum ActionType
    {
        Build = 0,
        Research = 1,
        Produce = 2,
        Trade = 3
    }

    /// <summary>
    /// Supported game difficulty modes.
    /// </summary>
    public enum DifficultyType
    {
        Beginner = 0,
        Realistic = 1,
        Alien = 2
    }

    /// <summary>
    /// Generic mission lifecycle.
    /// </summary>
    public enum MissionStatus
    {
        Locked = 0,
        Available = 1,
        Preparing = 2,
        InFlight = 3,
        Arrived = 4,
        Failed = 5,
        Completed = 6
    }

    /// <summary>
    /// Destinations currently planned for the prototype/full design.
    /// </summary>
    public enum DestinationType
    {
        Moon = 0,
        Mars = 1,
        Europa = 2,
        Titan = 3
    }

    /// <summary>
    /// High-level outcome for a completed game.
    /// </summary>
    public enum GameResult
    {
        InProgress = 0,
        Victory = 1,
        Defeat = 2
    }
}
