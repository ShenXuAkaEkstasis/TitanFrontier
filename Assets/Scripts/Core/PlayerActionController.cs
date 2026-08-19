using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Executes the four core player actions:
    /// Build, Research, Produce, and Trade.
    ///
    /// This controller is intentionally simple for the prototype.
    /// It validates that:
    /// - A game is active
    /// - It is currently the PlayerAction phase
    /// - The acting faction is the human-controlled faction
    ///
    /// Balancing values should later come entirely from GameConfig.
    /// </summary>
    public class PlayerActionController : MonoBehaviour
    {
        public static PlayerActionController Instance { get; private set; }

        [Header("Prototype Production Upgrade")]
        [SerializeField] private float productionUpgradeIndustrialCost = 30f;
        [SerializeField] private float productionIncreasePerTurn = 5f;

        [Header("Prototype Trade")]
        [SerializeField] private float defaultTradeAmount = 20f;

        public event Action<ActionType, bool> OnPlayerActionResolved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Constructs or upgrades the player's primary faction building.
        /// </summary>
        public bool TryBuild()
        {
            if (!CanPlayerAct())
            {
                return Resolve(ActionType.Build, false);
            }

            FactionType faction = GetPlayerFaction();
            string buildingId = GetPrimaryBuildingId(faction);

            BuildingState building =
                BuildingManager.Instance.GetBuilding(
                    faction,
                    buildingId);

            int targetLevel =
                building == null || building.Quantity <= 0
                    ? 1
                    : Mathf.Min(building.Level + 1, 3);

            IReadOnlyList<ResourceCost> costs =
                GetBuildingCosts(
                    buildingId,
                    targetLevel);

            bool success;

            if (building == null || building.Quantity <= 0)
            {
                success =
                    BuildingManager.Instance.TryConstruct(
                        faction,
                        buildingId,
                        costs,
                        1);
            }
            else if (building.Level < 3)
            {
                success =
                    BuildingManager.Instance.TryUpgrade(
                        faction,
                        buildingId,
                        costs,
                        3);
            }
            else
            {
                success =
                    BuildingManager.Instance.TryConstruct(
                        faction,
                        buildingId,
                        costs,
                        building.Level);
            }

            return Resolve(ActionType.Build, success);
        }

        /// <summary>
        /// Upgrades one technology branch by one level.
        /// </summary>
        public bool TryResearch(TechBranch branch)
        {
            if (!CanPlayerAct())
            {
                return Resolve(ActionType.Research, false);
            }

            FactionType faction = GetPlayerFaction();

            if (!TechManager.Instance.CanUpgrade(
                    faction,
                    branch))
            {
                return Resolve(ActionType.Research, false);
            }

            int targetLevel =
                TechManager.Instance.GetLevel(
                    faction,
                    branch) + 1;

            IReadOnlyList<ResourceCost> costs =
                GetTechnologyCosts(
                    branch,
                    targetLevel);

            bool success =
                TechManager.Instance.TryUpgrade(
                    faction,
                    branch,
                    costs);

            return Resolve(ActionType.Research, success);
        }

        /// <summary>
        /// Improves automatic production of one selected resource.
        /// </summary>
        public bool TryImproveProduction(ResourceType resource)
        {
            if (!CanPlayerAct())
            {
                return Resolve(ActionType.Produce, false);
            }

            FactionType faction = GetPlayerFaction();

            if (!ConsumptionSystem.Instance.TryConsume(
                    faction,
                    ResourceType.IndustrialMaterials,
                    productionUpgradeIndustrialCost))
            {
                return Resolve(ActionType.Produce, false);
            }

            float current =
                ResourceManager.Instance.GetProductionPerTurn(
                    faction,
                    resource);

            float factionMultiplier =
                GetProductionMultiplier(
                    faction,
                    resource);

            bool success =
                ResourceManager.Instance.SetProductionPerTurn(
                    faction,
                    resource,
                    current +
                    (productionIncreasePerTurn * factionMultiplier));

            return Resolve(ActionType.Produce, success);
        }

        /// <summary>
        /// Requests a system-priced trade and immediately accepts it.
        /// For prototype use only; later UI can separate quote and acceptance.
        /// </summary>
        public bool TryTrade(
            FactionType partner,
            ResourceType requestedResource,
            ResourceType paymentResource,
            float requestedAmount = -1f)
        {
            if (!CanPlayerAct())
            {
                return Resolve(ActionType.Trade, false);
            }

            FactionType player =
                GetPlayerFaction();

            if (requestedAmount <= 0f)
            {
                requestedAmount =
                    defaultTradeAmount;
            }

            TradeOffer offer =
                TradeManager.Instance.CreateOffer(
                    partner,
                    player,
                    requestedResource,
                    requestedAmount,
                    paymentResource);

            if (offer == null)
            {
                return Resolve(ActionType.Trade, false);
            }

            bool success =
                TradeManager.Instance.AcceptOffer(offer);

            return Resolve(ActionType.Trade, success);
        }

        /// <summary>
        /// Manufactures one rocket using GameConfig costs.
        /// </summary>
        public bool TryManufactureRocket(RocketTier tier)
        {
            if (!CanPlayerAct())
            {
                return false;
            }

            FactionType faction = GetPlayerFaction();

            IReadOnlyList<ResourceCost> costs =
                GetRocketCosts(tier);

            return RocketManager.Instance.TryManufacture(
                faction,
                tier,
                costs);
        }

        /// <summary>
        /// Launches Titan Stage 1 using configured placeholder mission costs.
        /// </summary>
        public bool TryLaunchTitanStageOne()
        {
            if (!CanPlayerAct())
            {
                return false;
            }

            var costs = new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    500f),

                new ResourceCost(
                    ResourceType.NuclearFuel,
                    300f),

                new ResourceCost(
                    ResourceType.RareMaterials,
                    200f)
            };

            return TitanMissionManager.Instance.TryLaunchStageOne(
                GetPlayerFaction(),
                costs);
        }

        /// <summary>
        /// Launches Titan Stage 2 using configured placeholder colony costs.
        /// </summary>
        public bool TryLaunchTitanStageTwo()
        {
            if (!CanPlayerAct())
            {
                return false;
            }

            var costs = new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.LifeSupplies,
                    500f),

                new ResourceCost(
                    ResourceType.BioSamples,
                    100f),

                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    500f)
            };

            return TitanMissionManager.Instance.TryLaunchStageTwo(
                GetPlayerFaction(),
                costs);
        }

        private bool CanPlayerAct()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                return false;
            }

            if (GameManager.Instance.CurrentState.Result !=
                GameResult.InProgress)
            {
                return false;
            }

            if (TurnManager.Instance == null ||
                !TurnManager.Instance.IsTurnRunning ||
                TurnManager.Instance.CurrentPhase !=
                    TurnManager.TurnPhase.PlayerAction)
            {
                return false;
            }

            return
                ResourceManager.Instance != null &&
                ConsumptionSystem.Instance != null &&
                TechManager.Instance != null &&
                BuildingManager.Instance != null &&
                TradeManager.Instance != null &&
                RocketManager.Instance != null &&
                TitanMissionManager.Instance != null;
        }

        private FactionType GetPlayerFaction()
        {
            return GameManager.Instance.CurrentState.PlayerFaction;
        }

        private IReadOnlyList<ResourceCost> GetTechnologyCosts(
            TechBranch branch,
            int targetLevel)
        {
            GameConfig config =
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;

            TechUpgradeCost configured =
                config != null
                    ? config.GetTechUpgradeCost(
                        branch,
                        targetLevel)
                    : null;

            if (configured != null &&
                configured.Costs != null &&
                configured.Costs.Count > 0)
            {
                return ApplyTechDifficultyMultiplier(
                    configured.Costs);
            }

            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    50f * targetLevel),

                new ResourceCost(
                    ResourceType.RareMaterials,
                    20f * targetLevel)
            };
        }

        private IReadOnlyList<ResourceCost> GetBuildingCosts(
            string buildingId,
            int targetLevel)
        {
            GameConfig config =
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;

            if (config != null)
            {
                for (int i = 0;
                     i < config.buildingCosts.Count;
                     i++)
                {
                    BuildingCostConfig entry =
                        config.buildingCosts[i];

                    if (entry.BuildingId == buildingId &&
                        entry.TargetLevel == targetLevel)
                    {
                        return ApplyBuildingDifficultyMultiplier(
                            entry.Costs);
                    }
                }
            }

            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    50f * targetLevel),

                new ResourceCost(
                    ResourceType.LifeSupplies,
                    20f * targetLevel)
            };
        }

        private IReadOnlyList<ResourceCost> GetRocketCosts(
            RocketTier tier)
        {
            GameConfig config =
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;

            RocketCostConfig configured =
                config != null
                    ? config.GetRocketCost(tier)
                    : null;

            if (configured != null &&
                configured.Costs != null &&
                configured.Costs.Count > 0)
            {
                return configured.Costs;
            }

            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    100f),

                new ResourceCost(
                    ResourceType.NuclearFuel,
                    50f)
            };
        }

        private IReadOnlyList<ResourceCost>
            ApplyTechDifficultyMultiplier(
                IReadOnlyList<ResourceCost> source)
        {
            float multiplier =
                GetDifficulty().TechCostMultiplier;

            return CloneWithMultiplier(
                source,
                multiplier);
        }

        private IReadOnlyList<ResourceCost>
            ApplyBuildingDifficultyMultiplier(
                IReadOnlyList<ResourceCost> source)
        {
            float multiplier =
                GetDifficulty().BuildingCostMultiplier;

            return CloneWithMultiplier(
                source,
                multiplier);
        }

        private List<ResourceCost> CloneWithMultiplier(
            IReadOnlyList<ResourceCost> source,
            float multiplier)
        {
            var result =
                new List<ResourceCost>();

            if (source == null)
            {
                return result;
            }

            for (int i = 0;
                 i < source.Count;
                 i++)
            {
                ResourceCost cost = source[i];

                if (cost == null)
                {
                    continue;
                }

                result.Add(
                    new ResourceCost(
                        cost.Resource,
                        cost.Amount * multiplier));
            }

            return result;
        }

        private DifficultyConfig GetDifficulty()
        {
            GameConfig config =
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;

            if (config == null)
            {
                return new DifficultyConfig
                {
                    Difficulty =
                        GameManager.Instance.CurrentState.Difficulty
                };
            }

            return config.GetDifficulty(
                GameManager.Instance.CurrentState.Difficulty);
        }

        private float GetProductionMultiplier(
            FactionType faction,
            ResourceType resource)
        {
            if (FactionManager.Instance == null)
            {
                return 1f;
            }

            FactionModifiers modifiers =
                FactionManager.Instance.GetModifiers(faction);

            if (resource == ResourceType.RareMaterials)
            {
                return modifiers.MiningMultiplier;
            }

            return modifiers.ProductionMultiplier;
        }

        private string GetPrimaryBuildingId(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return "EARTH_INDUSTRIAL_COMPLEX";

                case FactionType.Moon:
                    return "MOON_TRADE_PORT";

                case FactionType.Mars:
                    return "MARS_MINING_BASE";

                default:
                    return "GENERIC_BASE";
            }
        }

        private bool Resolve(
            ActionType action,
            bool success)
        {
            OnPlayerActionResolved?.Invoke(
                action,
                success);

            return success;
        }
    }
}
