using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Central configuration asset for prototype balancing values.
    ///
    /// Create via:
    /// Assets -> Create -> Titan Frontier -> Game Config
    ///
    /// Systems should gradually read from this asset instead of keeping
    /// balancing values hard-coded inside MonoBehaviours.
    /// </summary>
    [CreateAssetMenu(
        fileName = "GameConfig",
        menuName = "Titan Frontier/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Global")]
        public int targetMinimumVictoryTurn = 25;
        public int targetAverageVictoryTurn = 35;
        public int softMaximumTurn = 45;

        [Header("Starting Resources")]
        public List<FactionStartingResources> startingResources =
            new List<FactionStartingResources>();

        [Header("Starting Technology")]
        public List<FactionStartingTech> startingTechnology =
            new List<FactionStartingTech>();

        [Header("Base Production")]
        public List<FactionProductionProfile> productionProfiles =
            new List<FactionProductionProfile>();

        [Header("Technology Costs")]
        public List<TechUpgradeCost> techUpgradeCosts =
            new List<TechUpgradeCost>();

        [Header("Building Costs")]
        public List<BuildingCostConfig> buildingCosts =
            new List<BuildingCostConfig>();

        [Header("Rocket Costs")]
        public List<RocketCostConfig> rocketCosts =
            new List<RocketCostConfig>();

        [Header("Travel Times")]
        public int earthMoonTravelTurns = 1;
        public int moonMarsTravelTurns = 4;
        public int europaTravelTurns = 12;
        public int titanTravelTurns = 20;

        [Header("Titan Mission")]
        [Range(0f, 1f)]
        public float beginnerTitanSuccessRate = 0.90f;

        [Range(0f, 1f)]
        public float realisticTitanSuccessRate = 0.80f;

        [Range(0f, 1f)]
        public float alienTitanSuccessRate = 0.65f;

        [Header("Difficulty")]
        public DifficultyConfig beginner =
            new DifficultyConfig
            {
                Difficulty = DifficultyType.Beginner,
                PlayerProductionMultiplier = 1.20f,
                AIProductionMultiplier = 0.80f,
                TechCostMultiplier = 0.80f,
                BuildingCostMultiplier = 0.80f,
                NegativeEventMultiplier = 0.60f
            };

        public DifficultyConfig realistic =
            new DifficultyConfig
            {
                Difficulty = DifficultyType.Realistic,
                PlayerProductionMultiplier = 1.00f,
                AIProductionMultiplier = 1.00f,
                TechCostMultiplier = 1.00f,
                BuildingCostMultiplier = 1.00f,
                NegativeEventMultiplier = 1.00f
            };

        public DifficultyConfig alien =
            new DifficultyConfig
            {
                Difficulty = DifficultyType.Alien,
                PlayerProductionMultiplier = 0.90f,
                AIProductionMultiplier = 1.20f,
                TechCostMultiplier = 1.10f,
                BuildingCostMultiplier = 1.10f,
                NegativeEventMultiplier = 1.50f
            };

        public DifficultyConfig GetDifficulty(DifficultyType difficulty)
        {
            switch (difficulty)
            {
                case DifficultyType.Beginner:
                    return beginner;

                case DifficultyType.Alien:
                    return alien;

                case DifficultyType.Realistic:
                default:
                    return realistic;
            }
        }

        public FactionStartingResources GetStartingResources(
            FactionType faction)
        {
            for (int i = 0; i < startingResources.Count; i++)
            {
                if (startingResources[i].Faction == faction)
                {
                    return startingResources[i];
                }
            }

            return null;
        }

        public FactionStartingTech GetStartingTech(
            FactionType faction)
        {
            for (int i = 0; i < startingTechnology.Count; i++)
            {
                if (startingTechnology[i].Faction == faction)
                {
                    return startingTechnology[i];
                }
            }

            return null;
        }

        public FactionProductionProfile GetProductionProfile(
            FactionType faction)
        {
            for (int i = 0; i < productionProfiles.Count; i++)
            {
                if (productionProfiles[i].Faction == faction)
                {
                    return productionProfiles[i];
                }
            }

            return null;
        }

        public TechUpgradeCost GetTechUpgradeCost(
            TechBranch branch,
            int targetLevel)
        {
            for (int i = 0; i < techUpgradeCosts.Count; i++)
            {
                TechUpgradeCost entry = techUpgradeCosts[i];

                if (entry.Branch == branch &&
                    entry.TargetLevel == targetLevel)
                {
                    return entry;
                }
            }

            return null;
        }

        public RocketCostConfig GetRocketCost(RocketTier tier)
        {
            for (int i = 0; i < rocketCosts.Count; i++)
            {
                if (rocketCosts[i].Tier == tier)
                {
                    return rocketCosts[i];
                }
            }

            return null;
        }
    }

    [Serializable]
    public class DifficultyConfig
    {
        public DifficultyType Difficulty;

        public float PlayerProductionMultiplier = 1f;
        public float AIProductionMultiplier = 1f;

        public float TechCostMultiplier = 1f;
        public float BuildingCostMultiplier = 1f;

        public float NegativeEventMultiplier = 1f;
    }

    [Serializable]
    public class FactionStartingResources
    {
        public FactionType Faction;

        public float LifeSupplies = 100f;
        public float NuclearFuel = 100f;
        public float BioSamples = 50f;
        public float IndustrialMaterials = 100f;
        public float RareMaterials = 50f;

        public float Get(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.LifeSupplies:
                    return LifeSupplies;

                case ResourceType.NuclearFuel:
                    return NuclearFuel;

                case ResourceType.BioSamples:
                    return BioSamples;

                case ResourceType.IndustrialMaterials:
                    return IndustrialMaterials;

                case ResourceType.RareMaterials:
                    return RareMaterials;

                default:
                    return 0f;
            }
        }
    }

    [Serializable]
    public class FactionStartingTech
    {
        public FactionType Faction;

        [Range(1, 3)]
        public int Infrastructure = 1;

        [Range(1, 3)]
        public int DeepSpace = 1;

        [Range(1, 3)]
        public int Mining = 1;

        [Range(1, 3)]
        public int Trade = 1;

        public int Get(TechBranch branch)
        {
            switch (branch)
            {
                case TechBranch.Infrastructure:
                    return Infrastructure;

                case TechBranch.DeepSpace:
                    return DeepSpace;

                case TechBranch.Mining:
                    return Mining;

                case TechBranch.Trade:
                    return Trade;

                default:
                    return 1;
            }
        }
    }

    [Serializable]
    public class FactionProductionProfile
    {
        public FactionType Faction;

        public float LifeSuppliesPerTurn = 10f;
        public float NuclearFuelPerTurn = 5f;
        public float BioSamplesPerTurn = 1f;
        public float IndustrialMaterialsPerTurn = 10f;
        public float RareMaterialsPerTurn = 3f;

        public float Get(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.LifeSupplies:
                    return LifeSuppliesPerTurn;

                case ResourceType.NuclearFuel:
                    return NuclearFuelPerTurn;

                case ResourceType.BioSamples:
                    return BioSamplesPerTurn;

                case ResourceType.IndustrialMaterials:
                    return IndustrialMaterialsPerTurn;

                case ResourceType.RareMaterials:
                    return RareMaterialsPerTurn;

                default:
                    return 0f;
            }
        }
    }

    [Serializable]
    public class TechUpgradeCost
    {
        public TechBranch Branch;

        [Range(2, 3)]
        public int TargetLevel = 2;

        public List<ResourceCost> Costs =
            new List<ResourceCost>();
    }

    [Serializable]
    public class BuildingCostConfig
    {
        public string BuildingId = string.Empty;

        [Range(1, 3)]
        public int TargetLevel = 1;

        public List<ResourceCost> Costs =
            new List<ResourceCost>();
    }

    [Serializable]
    public class RocketCostConfig
    {
        public RocketTier Tier;

        public List<ResourceCost> Costs =
            new List<ResourceCost>();
    }
}
