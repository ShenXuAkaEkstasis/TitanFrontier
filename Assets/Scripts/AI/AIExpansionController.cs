using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Adds late-game expansion behavior to AI factions.
    ///
    /// Priority per AI faction:
    /// 1. Titan Stage 2
    /// 2. Titan Stage 1
    /// 3. Europa side mission
    /// 4. Manufacture a DeepSpace rocket when needed
    ///
    /// Runs after AIManager has chosen/executed its normal economic action.
    /// Only one expansion action is attempted per AI faction per turn.
    /// </summary>
    public class AIExpansionController : MonoBehaviour
    {
        public static AIExpansionController Instance { get; private set; }

        [Header("Europa Behavior")]
        [Range(0f, 1f)]
        [SerializeField] private float europaAttemptChance = 0.55f;

        [Header("Titan Stage 1 Prototype Cost")]
        [SerializeField] private float titanOneIndustrial = 500f;
        [SerializeField] private float titanOneFuel = 300f;
        [SerializeField] private float titanOneRare = 200f;

        [Header("Titan Stage 2 Prototype Cost")]
        [SerializeField] private float titanTwoLife = 500f;
        [SerializeField] private float titanTwoBio = 100f;
        [SerializeField] private float titanTwoIndustrial = 500f;

        public event Action<FactionType, string, bool> OnAIExpansionAction;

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
        /// Evaluates all AI factions once after their normal AI actions.
        /// </summary>
        public void RunExpansionPhase()
        {
            if (!CanRun())
            {
                return;
            }

            GameState state = GameManager.Instance.CurrentState;

            for (int i = 0; i < state.Factions.Count; i++)
            {
                if (state.Result != GameResult.InProgress)
                {
                    return;
                }

                FactionState factionState = state.Factions[i];

                if (!factionState.IsAIControlled)
                {
                    continue;
                }

                EvaluateFaction(factionState.Faction);
            }
        }

        private void EvaluateFaction(FactionType faction)
        {
            if (TryTitanStageTwo(faction))
            {
                return;
            }

            if (TryTitanStageOne(faction))
            {
                return;
            }

            if (TryEuropa(faction))
            {
                return;
            }

            TryPrepareDeepSpaceRocket(faction);
        }

        private bool TryTitanStageTwo(FactionType faction)
        {
            if (TitanMissionManager.Instance == null)
            {
                return false;
            }

            if (!TitanMissionManager.Instance.HasCompletedStageOne(faction) ||
                TitanMissionManager.Instance.HasCompletedStageTwo(faction))
            {
                return false;
            }

            IReadOnlyList<ResourceCost> costs =
                GetTitanStageTwoCosts();

            if (!CanAfford(faction, costs))
            {
                return false;
            }

            if (!HasDeepSpaceRocket(faction))
            {
                bool manufactured =
                    TryManufactureDeepSpaceRocket(faction);

                Report(
                    faction,
                    "Prepare Titan Stage 2 rocket",
                    manufactured);

                return manufactured;
            }

            bool launched =
                TitanMissionManager.Instance.TryLaunchStageTwo(
                    faction,
                    costs);

            Report(
                faction,
                "Launch Titan Stage 2",
                launched);

            return launched;
        }

        private bool TryTitanStageOne(FactionType faction)
        {
            if (TitanMissionManager.Instance == null ||
                !TitanMissionManager.Instance.IsTitanUnlocked(faction) ||
                TitanMissionManager.Instance.HasCompletedStageOne(faction))
            {
                return false;
            }

            IReadOnlyList<ResourceCost> costs =
                GetTitanStageOneCosts();

            if (!CanAfford(faction, costs))
            {
                return false;
            }

            if (!HasDeepSpaceRocket(faction))
            {
                bool manufactured =
                    TryManufactureDeepSpaceRocket(faction);

                Report(
                    faction,
                    "Prepare Titan Stage 1 rocket",
                    manufactured);

                return manufactured;
            }

            bool launched =
                TitanMissionManager.Instance.TryLaunchStageOne(
                    faction,
                    costs);

            Report(
                faction,
                "Launch Titan Stage 1",
                launched);

            return launched;
        }

        private bool TryEuropa(FactionType faction)
        {
            if (EuropaMissionManager.Instance == null)
            {
                return false;
            }

            if (!EuropaMissionManager.Instance.IsEuropaUnlocked(faction) ||
                EuropaMissionManager.Instance.HasCompletedEuropaMission(faction) ||
                EuropaMissionManager.Instance.HasActiveEuropaMission(faction))
            {
                return false;
            }

            if (UnityEngine.Random.value > europaAttemptChance)
            {
                return false;
            }

            if (!HasRocket(
                    faction,
                    RocketTier.Interplanetary))
            {
                bool manufactured =
                    TryManufactureRocket(
                        faction,
                        RocketTier.Interplanetary);

                Report(
                    faction,
                    "Prepare Europa rocket",
                    manufactured);

                return manufactured;
            }

            bool launched =
                EuropaMissionManager.Instance.TryLaunchEuropaMission(
                    faction);

            Report(
                faction,
                "Launch Europa mission",
                launched);

            return launched;
        }

        /// <summary>
        /// If the faction is developing toward deep space but has no rocket,
        /// manufacture one when affordable.
        /// </summary>
        private bool TryPrepareDeepSpaceRocket(FactionType faction)
        {
            if (HasDeepSpaceRocket(faction))
            {
                return false;
            }

            if (TechManager.Instance == null ||
                TechManager.Instance.GetLevel(
                    faction,
                    TechBranch.DeepSpace) <
                (int)RocketTier.DeepSpace)
            {
                return false;
            }

            bool manufactured =
                TryManufactureDeepSpaceRocket(faction);

            Report(
                faction,
                "Manufacture DeepSpace rocket",
                manufactured);

            return manufactured;
        }

        private bool TryManufactureDeepSpaceRocket(
            FactionType faction)
        {
            return TryManufactureRocket(
                faction,
                RocketTier.DeepSpace);
        }

        private bool TryManufactureRocket(
            FactionType faction,
            RocketTier tier)
        {
            if (RocketManager.Instance == null)
            {
                return false;
            }

            IReadOnlyList<ResourceCost> costs =
                GetRocketCosts(tier);

            return RocketManager.Instance.TryManufacture(
                faction,
                tier,
                costs);
        }

        private bool HasRocket(
            FactionType faction,
            RocketTier tier)
        {
            return
                RocketManager.Instance != null &&
                RocketManager.Instance.HasRocket(
                    faction,
                    tier);
        }

        private IReadOnlyList<ResourceCost>
            GetRocketCosts(RocketTier tier)
        {
            GameConfig config = GetConfig();

            if (config != null)
            {
                RocketCostConfig rocket =
                    config.GetRocketCost(tier);

                if (rocket != null &&
                    rocket.Costs != null &&
                    rocket.Costs.Count > 0)
                {
                    return rocket.Costs;
                }
            }

            if (tier == RocketTier.Interplanetary)
            {
                return new List<ResourceCost>
                {
                    new ResourceCost(
                        ResourceType.IndustrialMaterials,
                        150f),

                    new ResourceCost(
                        ResourceType.NuclearFuel,
                        80f),

                    new ResourceCost(
                        ResourceType.RareMaterials,
                        20f)
                };
            }

            return new List<ResourceCost>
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
        }

        private IReadOnlyList<ResourceCost>
            GetTitanStageOneCosts()
        {
            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    titanOneIndustrial),

                new ResourceCost(
                    ResourceType.NuclearFuel,
                    titanOneFuel),

                new ResourceCost(
                    ResourceType.RareMaterials,
                    titanOneRare)
            };
        }

        private IReadOnlyList<ResourceCost>
            GetTitanStageTwoCosts()
        {
            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.LifeSupplies,
                    titanTwoLife),

                new ResourceCost(
                    ResourceType.BioSamples,
                    titanTwoBio),

                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    titanTwoIndustrial)
            };
        }

        private bool CanAfford(
            FactionType faction,
            IReadOnlyList<ResourceCost> costs)
        {
            return
                ConsumptionSystem.Instance != null &&
                ConsumptionSystem.Instance.CanAfford(
                    faction,
                    costs);
        }

        private bool HasDeepSpaceRocket(
            FactionType faction)
        {
            return HasRocket(
                faction,
                RocketTier.DeepSpace);
        }

        private GameConfig GetConfig()
        {
            return
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;
        }

        private void Report(
            FactionType faction,
            string action,
            bool success)
        {
            OnAIExpansionAction?.Invoke(
                faction,
                action,
                success);
        }

        private void HandleAllAIActionsChosen(
            int turnNumber)
        {
            RunExpansionPhase();
        }

        private bool CanRun()
        {
            return
                GameManager.Instance != null &&
                GameManager.Instance.CurrentState != null &&
                GameManager.Instance.CurrentState.IsInitialized &&
                GameManager.Instance.CurrentState.Result ==
                    GameResult.InProgress &&
                AIManager.Instance != null &&
                TechManager.Instance != null &&
                RocketManager.Instance != null &&
                ConsumptionSystem.Instance != null;
        }

        private void TrySubscribe()
        {
            if (isSubscribed ||
                AIManager.Instance == null)
            {
                return;
            }

            AIManager.Instance.OnAllAIActionsChosen +=
                HandleAllAIActionsChosen;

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
                AIManager.Instance.OnAllAIActionsChosen -=
                    HandleAllAIActionsChosen;
            }

            isSubscribed = false;
        }
    }
}
