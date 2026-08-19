using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Serializable runtime state for one complete game.
    /// This object is the authoritative source for save/load.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public int CurrentTurn = 1;

        public FactionType PlayerFaction =
            FactionType.Earth;

        public DifficultyType Difficulty =
            DifficultyType.Beginner;

        public GameResult Result =
            GameResult.InProgress;

        public bool IsInitialized = false;

        public List<FactionState> Factions =
            new List<FactionState>();

        public List<MissionState> Missions =
            new List<MissionState>();

        public FactionState GetFaction(
            FactionType faction)
        {
            for (int i = 0;
                 i < Factions.Count;
                 i++)
            {
                if (Factions[i].Faction == faction)
                {
                    return Factions[i];
                }
            }

            return null;
        }

        public void ResetRuntimeState()
        {
            for (int i = 0;
                 i < Factions.Count;
                 i++)
            {
                Factions[i].ResetRuntimeState();
            }
        }
    }

    /// <summary>
    /// Serializable state for Earth, Moon, or Mars.
    /// </summary>
    [Serializable]
    public class FactionState
    {
        public FactionType Faction;

        public List<ResourceAmount> Resources =
            new List<ResourceAmount>();

        public List<TechLevelState> Technologies =
            new List<TechLevelState>();

        public List<BuildingState> Buildings =
            new List<BuildingState>();

        /// <summary>
        /// Detailed rocket inventory used by RocketManager and SaveSystem.
        /// </summary>
        public List<RocketTierState> Rockets =
            new List<RocketTierState>();

        /// <summary>
        /// Legacy total retained for simple HUD/backward compatibility.
        /// RocketManager keeps this synchronized with Rockets.
        /// </summary>
        public int AvailableRockets = 0;

        public bool IsAIControlled;

        public ResourceAmount GetResource(
            ResourceType type)
        {
            for (int i = 0;
                 i < Resources.Count;
                 i++)
            {
                if (Resources[i].Type == type)
                {
                    return Resources[i];
                }
            }

            return null;
        }

        public TechLevelState GetTechnology(
            TechBranch branch)
        {
            for (int i = 0;
                 i < Technologies.Count;
                 i++)
            {
                if (Technologies[i].Branch == branch)
                {
                    return Technologies[i];
                }
            }

            return null;
        }

        public BuildingState GetBuilding(
            string buildingId)
        {
            for (int i = 0;
                 i < Buildings.Count;
                 i++)
            {
                if (Buildings[i].BuildingId ==
                    buildingId)
                {
                    return Buildings[i];
                }
            }

            return null;
        }

        public RocketTierState GetRocketState(
            RocketTier tier)
        {
            EnsureRocketInventory();

            for (int i = 0;
                 i < Rockets.Count;
                 i++)
            {
                if (Rockets[i].Tier == tier)
                {
                    return Rockets[i];
                }
            }

            return null;
        }

        public void EnsureRocketInventory()
        {
            if (Rockets == null)
            {
                Rockets =
                    new List<RocketTierState>();
            }

            foreach (RocketTier tier in
                     Enum.GetValues(typeof(RocketTier)))
            {
                bool exists = false;

                for (int i = 0;
                     i < Rockets.Count;
                     i++)
                {
                    if (Rockets[i].Tier == tier)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    Rockets.Add(
                        new RocketTierState
                        {
                            Tier = tier,
                            Count = 0
                        });
                }
            }

            SyncAvailableRocketTotal();
        }

        public void SyncAvailableRocketTotal()
        {
            int total = 0;

            if (Rockets != null)
            {
                for (int i = 0;
                     i < Rockets.Count;
                     i++)
                {
                    total +=
                        Mathf.Max(
                            0,
                            Rockets[i].Count);
                }
            }

            AvailableRockets = total;
        }

        public void ResetRuntimeState()
        {
            EnsureRocketInventory();
            SyncAvailableRocketTotal();
        }
    }

    [Serializable]
    public class ResourceAmount
    {
        public ResourceType Type;
        public float Amount;
        public float ProductionPerTurn;
    }

    [Serializable]
    public class TechLevelState
    {
        public TechBranch Branch;
        public int Level = 1;
        public float Progress = 0f;
    }

    [Serializable]
    public class BuildingState
    {
        public string BuildingId =
            string.Empty;

        public int Level = 1;
        public int Quantity = 0;
    }

    /// <summary>
    /// Serializable per-tier rocket inventory.
    /// </summary>
    [Serializable]
    public class RocketTierState
    {
        public RocketTier Tier;
        public int Count = 0;
    }

    [Serializable]
    public class MissionState
    {
        public string MissionId =
            string.Empty;

        public FactionType Owner;
        public DestinationType Destination;

        public MissionStatus Status =
            MissionStatus.Locked;

        public int StartTurn = 0;
        public int TotalTravelTurns = 0;
        public int RemainingTurns = 0;

        public bool IsTitanPhaseOne = false;
        public bool IsTitanPhaseTwo = false;
    }
}
