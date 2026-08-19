#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Editor utility that creates the default prototype GameConfig asset.
    ///
    /// Menu:
    /// Titan Frontier -> Create Default Game Config
    ///
    /// Output:
    /// Assets/Resources/GameConfig.asset
    ///
    /// This is editor-only code and must stay inside an Editor folder.
    /// </summary>
    public static class DefaultGameConfigFactory
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string ConfigPath = "Assets/Resources/GameConfig.asset";

        [MenuItem("Titan Frontier/Create Default Game Config")]
        public static void CreateDefaultConfig()
        {
            EnsureResourcesFolder();

            GameConfig existing =
                AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            if (existing != null)
            {
                bool replace = EditorUtility.DisplayDialog(
                    "Titan Frontier",
                    "GameConfig.asset already exists. Replace it with the default prototype values?",
                    "Replace",
                    "Cancel");

                if (!replace)
                {
                    Selection.activeObject = existing;
                    return;
                }

                AssetDatabase.DeleteAsset(ConfigPath);
            }

            GameConfig config =
                ScriptableObject.CreateInstance<GameConfig>();

            PopulateGlobalValues(config);
            PopulateStartingResources(config);
            PopulateStartingTechnology(config);
            PopulateProductionProfiles(config);
            PopulateTechnologyCosts(config);
            PopulateBuildingCosts(config);
            PopulateRocketCosts(config);
            PopulateDifficultyValues(config);

            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);

            Debug.Log(
                $"Titan Frontier default GameConfig created at {ConfigPath}");
        }

        private static void PopulateGlobalValues(GameConfig config)
        {
            config.targetMinimumVictoryTurn = 25;
            config.targetAverageVictoryTurn = 35;
            config.softMaximumTurn = 45;

            config.earthMoonTravelTurns = 1;
            config.moonMarsTravelTurns = 4;
            config.europaTravelTurns = 12;
            config.titanTravelTurns = 20;

            config.beginnerTitanSuccessRate = 0.90f;
            config.realisticTitanSuccessRate = 0.80f;
            config.alienTitanSuccessRate = 0.65f;
        }

        private static void PopulateStartingResources(GameConfig config)
        {
            config.startingResources =
                new List<FactionStartingResources>
                {
                    new FactionStartingResources
                    {
                        Faction = FactionType.Earth,
                        LifeSupplies = 120f,
                        NuclearFuel = 100f,
                        BioSamples = 80f,
                        IndustrialMaterials = 150f,
                        RareMaterials = 50f
                    },

                    new FactionStartingResources
                    {
                        Faction = FactionType.Moon,
                        LifeSupplies = 70f,
                        NuclearFuel = 80f,
                        BioSamples = 50f,
                        IndustrialMaterials = 75f,
                        RareMaterials = 65f
                    },

                    new FactionStartingResources
                    {
                        Faction = FactionType.Mars,
                        LifeSupplies = 50f,
                        NuclearFuel = 90f,
                        BioSamples = 55f,
                        IndustrialMaterials = 85f,
                        RareMaterials = 120f
                    }
                };
        }

        private static void PopulateStartingTechnology(GameConfig config)
        {
            config.startingTechnology =
                new List<FactionStartingTech>
                {
                    new FactionStartingTech
                    {
                        Faction = FactionType.Earth,
                        Infrastructure = 2,
                        DeepSpace = 1,
                        Mining = 1,
                        Trade = 1
                    },

                    new FactionStartingTech
                    {
                        Faction = FactionType.Moon,
                        Infrastructure = 1,
                        DeepSpace = 1,
                        Mining = 1,
                        Trade = 2
                    },

                    new FactionStartingTech
                    {
                        Faction = FactionType.Mars,
                        Infrastructure = 1,
                        DeepSpace = 2,
                        Mining = 2,
                        Trade = 1
                    }
                };
        }

        private static void PopulateProductionProfiles(GameConfig config)
        {
            config.productionProfiles =
                new List<FactionProductionProfile>
                {
                    new FactionProductionProfile
                    {
                        Faction = FactionType.Earth,
                        LifeSuppliesPerTurn = 12f,
                        NuclearFuelPerTurn = 7f,
                        BioSamplesPerTurn = 2f,
                        IndustrialMaterialsPerTurn = 14f,
                        RareMaterialsPerTurn = 3f
                    },

                    new FactionProductionProfile
                    {
                        Faction = FactionType.Moon,
                        LifeSuppliesPerTurn = 7f,
                        NuclearFuelPerTurn = 6f,
                        BioSamplesPerTurn = 2f,
                        IndustrialMaterialsPerTurn = 7f,
                        RareMaterialsPerTurn = 4f
                    },

                    new FactionProductionProfile
                    {
                        Faction = FactionType.Mars,
                        LifeSuppliesPerTurn = 5f,
                        NuclearFuelPerTurn = 7f,
                        BioSamplesPerTurn = 2f,
                        IndustrialMaterialsPerTurn = 8f,
                        RareMaterialsPerTurn = 10f
                    }
                };
        }

        private static void PopulateTechnologyCosts(GameConfig config)
        {
            config.techUpgradeCosts =
                new List<TechUpgradeCost>();

            AddTechCost(
                config,
                TechBranch.Infrastructure,
                2,
                Cost(ResourceType.IndustrialMaterials, 120f),
                Cost(ResourceType.LifeSupplies, 50f));

            AddTechCost(
                config,
                TechBranch.Infrastructure,
                3,
                Cost(ResourceType.IndustrialMaterials, 300f),
                Cost(ResourceType.LifeSupplies, 150f));

            AddTechCost(
                config,
                TechBranch.DeepSpace,
                2,
                Cost(ResourceType.IndustrialMaterials, 150f),
                Cost(ResourceType.NuclearFuel, 80f),
                Cost(ResourceType.RareMaterials, 30f));

            AddTechCost(
                config,
                TechBranch.DeepSpace,
                3,
                Cost(ResourceType.IndustrialMaterials, 400f),
                Cost(ResourceType.NuclearFuel, 200f),
                Cost(ResourceType.RareMaterials, 150f));

            AddTechCost(
                config,
                TechBranch.Mining,
                2,
                Cost(ResourceType.IndustrialMaterials, 120f),
                Cost(ResourceType.RareMaterials, 30f));

            AddTechCost(
                config,
                TechBranch.Mining,
                3,
                Cost(ResourceType.IndustrialMaterials, 300f),
                Cost(ResourceType.RareMaterials, 100f));

            AddTechCost(
                config,
                TechBranch.Trade,
                2,
                Cost(ResourceType.IndustrialMaterials, 150f),
                Cost(ResourceType.NuclearFuel, 50f));

            AddTechCost(
                config,
                TechBranch.Trade,
                3,
                Cost(ResourceType.IndustrialMaterials, 350f),
                Cost(ResourceType.RareMaterials, 100f));
        }

        private static void PopulateBuildingCosts(GameConfig config)
        {
            config.buildingCosts =
                new List<BuildingCostConfig>
                {
                    BuildingCost(
                        "EARTH_INDUSTRIAL_COMPLEX",
                        1,
                        Cost(ResourceType.IndustrialMaterials, 70f),
                        Cost(ResourceType.LifeSupplies, 20f)),

                    BuildingCost(
                        "EARTH_INDUSTRIAL_COMPLEX",
                        2,
                        Cost(ResourceType.IndustrialMaterials, 130f),
                        Cost(ResourceType.LifeSupplies, 40f)),

                    BuildingCost(
                        "EARTH_INDUSTRIAL_COMPLEX",
                        3,
                        Cost(ResourceType.IndustrialMaterials, 260f),
                        Cost(ResourceType.LifeSupplies, 80f)),

                    BuildingCost(
                        "MOON_TRADE_PORT",
                        1,
                        Cost(ResourceType.IndustrialMaterials, 60f),
                        Cost(ResourceType.NuclearFuel, 20f)),

                    BuildingCost(
                        "MOON_TRADE_PORT",
                        2,
                        Cost(ResourceType.IndustrialMaterials, 120f),
                        Cost(ResourceType.NuclearFuel, 40f)),

                    BuildingCost(
                        "MOON_TRADE_PORT",
                        3,
                        Cost(ResourceType.IndustrialMaterials, 240f),
                        Cost(ResourceType.NuclearFuel, 80f)),

                    BuildingCost(
                        "MARS_MINING_BASE",
                        1,
                        Cost(ResourceType.IndustrialMaterials, 65f),
                        Cost(ResourceType.LifeSupplies, 15f)),

                    BuildingCost(
                        "MARS_MINING_BASE",
                        2,
                        Cost(ResourceType.IndustrialMaterials, 125f),
                        Cost(ResourceType.LifeSupplies, 30f)),

                    BuildingCost(
                        "MARS_MINING_BASE",
                        3,
                        Cost(ResourceType.IndustrialMaterials, 250f),
                        Cost(ResourceType.LifeSupplies, 60f))
                };
        }

        private static void PopulateRocketCosts(GameConfig config)
        {
            config.rocketCosts =
                new List<RocketCostConfig>
                {
                    new RocketCostConfig
                    {
                        Tier = RocketTier.Orbital,
                        Costs = new List<ResourceCost>
                        {
                            Cost(ResourceType.IndustrialMaterials, 50f),
                            Cost(ResourceType.NuclearFuel, 20f)
                        }
                    },

                    new RocketCostConfig
                    {
                        Tier = RocketTier.Interplanetary,
                        Costs = new List<ResourceCost>
                        {
                            Cost(ResourceType.IndustrialMaterials, 150f),
                            Cost(ResourceType.NuclearFuel, 80f),
                            Cost(ResourceType.RareMaterials, 20f)
                        }
                    },

                    new RocketCostConfig
                    {
                        Tier = RocketTier.DeepSpace,
                        Costs = new List<ResourceCost>
                        {
                            Cost(ResourceType.IndustrialMaterials, 500f),
                            Cost(ResourceType.NuclearFuel, 300f),
                            Cost(ResourceType.RareMaterials, 200f)
                        }
                    }
                };
        }

        private static void PopulateDifficultyValues(GameConfig config)
        {
            config.beginner =
                new DifficultyConfig
                {
                    Difficulty = DifficultyType.Beginner,
                    PlayerProductionMultiplier = 1.20f,
                    AIProductionMultiplier = 0.80f,
                    TechCostMultiplier = 0.80f,
                    BuildingCostMultiplier = 0.80f,
                    NegativeEventMultiplier = 0.60f
                };

            config.realistic =
                new DifficultyConfig
                {
                    Difficulty = DifficultyType.Realistic,
                    PlayerProductionMultiplier = 1.00f,
                    AIProductionMultiplier = 1.00f,
                    TechCostMultiplier = 1.00f,
                    BuildingCostMultiplier = 1.00f,
                    NegativeEventMultiplier = 1.00f
                };

            config.alien =
                new DifficultyConfig
                {
                    Difficulty = DifficultyType.Alien,
                    PlayerProductionMultiplier = 0.90f,
                    AIProductionMultiplier = 1.20f,
                    TechCostMultiplier = 1.10f,
                    BuildingCostMultiplier = 1.10f,
                    NegativeEventMultiplier = 1.50f
                };
        }

        private static void AddTechCost(
            GameConfig config,
            TechBranch branch,
            int targetLevel,
            params ResourceCost[] costs)
        {
            config.techUpgradeCosts.Add(
                new TechUpgradeCost
                {
                    Branch = branch,
                    TargetLevel = targetLevel,
                    Costs = new List<ResourceCost>(costs)
                });
        }

        private static BuildingCostConfig BuildingCost(
            string buildingId,
            int targetLevel,
            params ResourceCost[] costs)
        {
            return new BuildingCostConfig
            {
                BuildingId = buildingId,
                TargetLevel = targetLevel,
                Costs = new List<ResourceCost>(costs)
            };
        }

        private static ResourceCost Cost(
            ResourceType resource,
            float amount)
        {
            return new ResourceCost(resource, amount);
        }

        private static void EnsureResourcesFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder(
                    "Assets",
                    "Resources");
            }
        }
    }
}
#endif
