using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Executes decisions produced by AIManager.
    ///
    /// AIManager decides WHAT an AI faction wants to do.
    /// AIActionExecutor decides HOW to execute that action using existing systems.
    ///
    /// Prototype values below are temporary balancing defaults.
    /// They should later be replaced by configuration data.
    /// </summary>
    public class AIActionExecutor : MonoBehaviour
    {
        public static AIActionExecutor Instance { get; private set; }

        [Header("Prototype Build Costs")]
        [SerializeField] private float buildIndustrialCost = 40f;
        [SerializeField] private float buildLifeSupplyCost = 15f;

        [Header("Prototype Research Costs")]
        [SerializeField] private float researchIndustrialCost = 35f;
        [SerializeField] private float researchRareCost = 20f;

        [Header("Prototype Production Upgrade")]
        [SerializeField] private float productionUpgradeIndustrialCost = 30f;
        [SerializeField] private float productionIncreasePerTurn = 5f;

        [Header("Prototype Trade")]
        [SerializeField] private float tradeRequestAmount = 20f;

        public event Action<AIDecision, bool> OnAIActionExecuted;

        private bool isSubscribed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>
        /// Executes a single AI decision.
        /// </summary>
        public bool Execute(AIDecision decision)
        {
            if (decision == null || !CanUseSystem())
            {
                return false;
            }

            bool success;

            switch (decision.Action)
            {
                case ActionType.Build:
                    success = ExecuteBuild(decision.Faction);
                    break;

                case ActionType.Research:
                    success = ExecuteResearch(decision.Faction);
                    break;

                case ActionType.Produce:
                    success = ExecuteProductionUpgrade(decision.Faction);
                    break;

                case ActionType.Trade:
                    success = ExecuteTrade(decision.Faction);
                    break;

                default:
                    success = false;
                    break;
            }

            OnAIActionExecuted?.Invoke(decision, success);
            return success;
        }

        private bool ExecuteBuild(FactionType faction)
        {
            if (BuildingManager.Instance == null)
            {
                return false;
            }

            string buildingId = GetPrimaryBuildingId(faction);

            var costs = new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    buildIndustrialCost),

                new ResourceCost(
                    ResourceType.LifeSupplies,
                    buildLifeSupplyCost)
            };

            BuildingState current =
                BuildingManager.Instance.GetBuilding(
                    faction,
                    buildingId);

            if (current == null || current.Quantity <= 0)
            {
                return BuildingManager.Instance.TryConstruct(
                    faction,
                    buildingId,
                    costs,
                    1);
            }

            if (current.Level < 3)
            {
                return BuildingManager.Instance.TryUpgrade(
                    faction,
                    buildingId,
                    costs,
                    3);
            }

            return BuildingManager.Instance.TryConstruct(
                faction,
                buildingId,
                costs,
                current.Level);
        }

        private bool ExecuteResearch(FactionType faction)
        {
            if (TechManager.Instance == null)
            {
                return false;
            }

            TechBranch branch = ChooseResearchBranch(faction);

            if (!TechManager.Instance.CanUpgrade(faction, branch))
            {
                return false;
            }

            var costs = new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    researchIndustrialCost),

                new ResourceCost(
                    ResourceType.RareMaterials,
                    researchRareCost)
            };

            return TechManager.Instance.TryUpgrade(
                faction,
                branch,
                costs);
        }

        private bool ExecuteProductionUpgrade(FactionType faction)
        {
            if (ResourceManager.Instance == null ||
                ConsumptionSystem.Instance == null)
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(
                    faction,
                    ResourceType.IndustrialMaterials,
                    productionUpgradeIndustrialCost))
            {
                return false;
            }

            ResourceType targetResource =
                ChooseProductionResource(faction);

            float currentProduction =
                ResourceManager.Instance.GetProductionPerTurn(
                    faction,
                    targetResource);

            float factionMultiplier = 1f;

            if (FactionManager.Instance != null)
            {
                FactionModifiers modifiers =
                    FactionManager.Instance.GetModifiers(faction);

                factionMultiplier =
                    targetResource == ResourceType.RareMaterials
                        ? modifiers.MiningMultiplier
                        : modifiers.ProductionMultiplier;
            }

            float increase =
                productionIncreasePerTurn * factionMultiplier;

            return ResourceManager.Instance.SetProductionPerTurn(
                faction,
                targetResource,
                currentProduction + increase);
        }

        private bool ExecuteTrade(FactionType faction)
        {
            if (TradeManager.Instance == null ||
                ResourceManager.Instance == null)
            {
                return false;
            }

            FactionType partner = ChooseTradePartner(faction);

            ResourceType neededResource =
                FindLowestResource(faction);

            ResourceType paymentResource =
                FindHighestResource(faction);

            if (neededResource == paymentResource)
            {
                return false;
            }

            TradeOffer offer =
                TradeManager.Instance.CreateOffer(
                    partner,
                    faction,
                    neededResource,
                    tradeRequestAmount,
                    paymentResource);

            if (offer == null)
            {
                return false;
            }

            return TradeManager.Instance.AcceptOffer(offer);
        }

        private TechBranch ChooseResearchBranch(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return ChooseFirstUpgradeable(
                        faction,
                        TechBranch.Infrastructure,
                        TechBranch.DeepSpace,
                        TechBranch.Trade,
                        TechBranch.Mining);

                case FactionType.Moon:
                    return ChooseFirstUpgradeable(
                        faction,
                        TechBranch.Trade,
                        TechBranch.Infrastructure,
                        TechBranch.DeepSpace,
                        TechBranch.Mining);

                case FactionType.Mars:
                    return ChooseFirstUpgradeable(
                        faction,
                        TechBranch.DeepSpace,
                        TechBranch.Mining,
                        TechBranch.Infrastructure,
                        TechBranch.Trade);

                default:
                    return TechBranch.Infrastructure;
            }
        }

        private TechBranch ChooseFirstUpgradeable(
            FactionType faction,
            params TechBranch[] priorities)
        {
            for (int i = 0; i < priorities.Length; i++)
            {
                if (TechManager.Instance.CanUpgrade(
                        faction,
                        priorities[i]))
                {
                    return priorities[i];
                }
            }

            return priorities[0];
        }

        private ResourceType ChooseProductionResource(
            FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return ResourceType.IndustrialMaterials;

                case FactionType.Moon:
                    return FindLowestResource(faction);

                case FactionType.Mars:
                    return ResourceType.RareMaterials;

                default:
                    return ResourceType.IndustrialMaterials;
            }
        }

        private FactionType ChooseTradePartner(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return FactionType.Moon;

                case FactionType.Mars:
                    return FactionType.Moon;

                case FactionType.Moon:
                    return ChooseMoonTradePartner();

                default:
                    return FactionType.Moon;
            }
        }

        private FactionType ChooseMoonTradePartner()
        {
            float earthStock =
                SumResources(FactionType.Earth);

            float marsStock =
                SumResources(FactionType.Mars);

            return earthStock >= marsStock
                ? FactionType.Earth
                : FactionType.Mars;
        }

        private ResourceType FindLowestResource(FactionType faction)
        {
            ResourceType lowestType = ResourceType.LifeSupplies;
            float lowestAmount = float.MaxValue;

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                float amount =
                    ResourceManager.Instance.Get(
                        faction,
                        type);

                if (amount < lowestAmount)
                {
                    lowestAmount = amount;
                    lowestType = type;
                }
            }

            return lowestType;
        }

        private ResourceType FindHighestResource(FactionType faction)
        {
            ResourceType highestType = ResourceType.IndustrialMaterials;
            float highestAmount = float.MinValue;

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                float amount =
                    ResourceManager.Instance.Get(
                        faction,
                        type);

                if (amount > highestAmount)
                {
                    highestAmount = amount;
                    highestType = type;
                }
            }

            return highestType;
        }

        private float SumResources(FactionType faction)
        {
            float total = 0f;

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                total += ResourceManager.Instance.Get(
                    faction,
                    type);
            }

            return total;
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

        private void HandleAIActionChosen(AIDecision decision)
        {
            Execute(decision);
        }

        private bool CanUseSystem()
        {
            return
                GameManager.Instance != null &&
                GameManager.Instance.CurrentState != null &&
                GameManager.Instance.CurrentState.IsInitialized;
        }

        private void TrySubscribe()
        {
            if (isSubscribed || AIManager.Instance == null)
            {
                return;
            }

            AIManager.Instance.OnAIActionChosen += HandleAIActionChosen;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (AIManager.Instance != null)
            {
                AIManager.Instance.OnAIActionChosen -= HandleAIActionChosen;
            }

            isSubscribed = false;
        }
    }
}
