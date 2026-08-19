using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Handles the Europa high-risk / high-reward side mission.
    ///
    /// Design intent:
    /// - Unlocks earlier than Titan
    /// - Requires all four technology branches
    /// - Uses one Interplanetary rocket
    /// - Has a higher failure rate than standard missions
    /// - Successful completion grants a catch-up boost
    ///
    /// Europa is optional and is not a victory condition.
    /// </summary>
    public class EuropaMissionManager : MonoBehaviour
    {
        public static EuropaMissionManager Instance { get; private set; }

        [Header("Prototype Unlock Requirements")]
        [SerializeField] private int requiredInfrastructureLevel = 2;
        [SerializeField] private int requiredDeepSpaceLevel = 2;
        [SerializeField] private int requiredMiningLevel = 2;
        [SerializeField] private int requiredTradeLevel = 2;

        [Header("Prototype Success Rates")]
        [Range(0f, 1f)]
        [SerializeField] private float beginnerSuccessRate = 0.85f;

        [Range(0f, 1f)]
        [SerializeField] private float realisticSuccessRate = 0.70f;

        [Range(0f, 1f)]
        [SerializeField] private float alienSuccessRate = 0.50f;

        [Header("Prototype Mission Cost")]
        [SerializeField] private float industrialMaterialCost = 260f;
        [SerializeField] private float nuclearFuelCost = 160f;
        [SerializeField] private float rareMaterialCost = 90f;

        [Header("Prototype Success Reward")]
        [SerializeField] private float rareMaterialReward = 220f;
        [SerializeField] private float industrialMaterialReward = 120f;
        [SerializeField] private float rareProductionBonus = 3f;
        [SerializeField] private bool grantCatchUpTechLevel = true;

        public event Action<FactionType> OnEuropaUnlocked;
        public event Action<FactionType> OnEuropaMissionLaunched;
        public event Action<FactionType> OnEuropaMissionCompleted;
        public event Action<FactionType> OnEuropaMissionFailed;
        public event Action<FactionType, TechBranch> OnEuropaTechBoostGranted;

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
        /// Europa requires balanced mid-game development across all four branches.
        /// </summary>
        public bool IsEuropaUnlocked(FactionType faction)
        {
            if (TechManager.Instance == null)
            {
                return false;
            }

            bool unlocked =
                TechManager.Instance.MeetsAllBranchRequirements(
                    faction,
                    requiredInfrastructureLevel,
                    requiredDeepSpaceLevel,
                    requiredMiningLevel,
                    requiredTradeLevel);

            if (unlocked)
            {
                OnEuropaUnlocked?.Invoke(faction);
            }

            return unlocked;
        }

        /// <summary>
        /// Attempts to launch the optional Europa research mission.
        /// A faction may retry after failure, but not after successful completion.
        /// </summary>
        public bool TryLaunchEuropaMission(FactionType faction)
        {
            if (!CanUseSystem())
            {
                return false;
            }

            if (!IsEuropaUnlocked(faction))
            {
                return false;
            }

            if (HasCompletedEuropaMission(faction) ||
                HasActiveEuropaMission(faction))
            {
                return false;
            }

            IReadOnlyList<ResourceCost> costs =
                GetMissionCosts();

            if (!ConsumptionSystem.Instance.CanAfford(
                    faction,
                    costs))
            {
                return false;
            }

            if (!RocketManager.Instance.HasRocket(
                    faction,
                    RocketTier.Interplanetary))
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(
                    faction,
                    costs))
            {
                return false;
            }

            MissionState mission =
                TransportManager.Instance.TryLaunchMission(
                    faction,
                    DestinationType.Europa,
                    RocketTier.Interplanetary,
                    CreateMissionId(faction));

            if (mission == null)
            {
                RefundCosts(
                    faction,
                    costs);

                return false;
            }

            OnEuropaMissionLaunched?.Invoke(faction);
            return true;
        }

        public bool HasCompletedEuropaMission(
            FactionType faction)
        {
            MissionState mission =
                FindLatestEuropaMission(faction);

            return mission != null &&
                   mission.Status == MissionStatus.Completed;
        }

        public bool HasActiveEuropaMission(
            FactionType faction)
        {
            MissionState mission =
                FindLatestEuropaMission(faction);

            if (mission == null)
            {
                return false;
            }

            return mission.Status == MissionStatus.Preparing ||
                   mission.Status == MissionStatus.InFlight ||
                   mission.Status == MissionStatus.Arrived;
        }

        private void HandleMissionArrived(
            MissionState mission)
        {
            if (mission == null ||
                mission.Destination != DestinationType.Europa)
            {
                return;
            }

            if (!RollMissionSuccess())
            {
                mission.Status =
                    MissionStatus.Failed;

                OnEuropaMissionFailed?.Invoke(
                    mission.Owner);

                return;
            }

            mission.Status =
                MissionStatus.Completed;

            ApplyEuropaReward(
                mission.Owner);

            OnEuropaMissionCompleted?.Invoke(
                mission.Owner);
        }

        private void ApplyEuropaReward(
            FactionType faction)
        {
            ResourceManager.Instance.Add(
                faction,
                ResourceType.RareMaterials,
                rareMaterialReward);

            ResourceManager.Instance.Add(
                faction,
                ResourceType.IndustrialMaterials,
                industrialMaterialReward);

            float currentRareProduction =
                ResourceManager.Instance.GetProductionPerTurn(
                    faction,
                    ResourceType.RareMaterials);

            ResourceManager.Instance.SetProductionPerTurn(
                faction,
                ResourceType.RareMaterials,
                currentRareProduction +
                rareProductionBonus);

            if (grantCatchUpTechLevel)
            {
                GrantCatchUpTechLevel(faction);
            }
        }

        /// <summary>
        /// Raises the faction's lowest technology branch by one level,
        /// up to the normal maximum.
        /// </summary>
        private void GrantCatchUpTechLevel(
            FactionType faction)
        {
            TechBranch bestBranch =
                TechBranch.Infrastructure;

            int lowestLevel =
                int.MaxValue;

            foreach (TechBranch branch in
                     Enum.GetValues(typeof(TechBranch)))
            {
                int level =
                    TechManager.Instance.GetLevel(
                        faction,
                        branch);

                if (level < lowestLevel)
                {
                    lowestLevel = level;
                    bestBranch = branch;
                }
            }

            if (lowestLevel >= TechManager.MaxTechLevel)
            {
                return;
            }

            TechManager.Instance.SetLevel(
                faction,
                bestBranch,
                lowestLevel + 1);

            OnEuropaTechBoostGranted?.Invoke(
                faction,
                bestBranch);
        }

        private IReadOnlyList<ResourceCost>
            GetMissionCosts()
        {
            return new List<ResourceCost>
            {
                new ResourceCost(
                    ResourceType.IndustrialMaterials,
                    industrialMaterialCost),

                new ResourceCost(
                    ResourceType.NuclearFuel,
                    nuclearFuelCost),

                new ResourceCost(
                    ResourceType.RareMaterials,
                    rareMaterialCost)
            };
        }

        private float GetCurrentSuccessRate()
        {
            DifficultyType difficulty =
                GameManager.Instance.CurrentState.Difficulty;

            switch (difficulty)
            {
                case DifficultyType.Beginner:
                    return beginnerSuccessRate;

                case DifficultyType.Alien:
                    return alienSuccessRate;

                case DifficultyType.Realistic:
                default:
                    return realisticSuccessRate;
            }
        }

        private bool RollMissionSuccess()
        {
            return UnityEngine.Random.value <=
                   GetCurrentSuccessRate();
        }

        private MissionState FindLatestEuropaMission(
            FactionType faction)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return null;
            }

            List<MissionState> missions =
                GameManager.Instance.CurrentState.Missions;

            for (int i = missions.Count - 1;
                 i >= 0;
                 i--)
            {
                MissionState mission =
                    missions[i];

                if (mission.Owner == faction &&
                    mission.Destination ==
                        DestinationType.Europa)
                {
                    return mission;
                }
            }

            return null;
        }

        private string CreateMissionId(
            FactionType faction)
        {
            return
                $"EUROPA_{faction}_{Guid.NewGuid():N}";
        }

        private void RefundCosts(
            FactionType faction,
            IReadOnlyList<ResourceCost> costs)
        {
            if (costs == null ||
                ResourceManager.Instance == null)
            {
                return;
            }

            for (int i = 0;
                 i < costs.Count;
                 i++)
            {
                ResourceCost cost =
                    costs[i];

                if (cost == null ||
                    cost.Amount <= 0f)
                {
                    continue;
                }

                ResourceManager.Instance.Add(
                    faction,
                    cost.Resource,
                    cost.Amount);
            }
        }

        private bool CanUseSystem()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                return false;
            }

            if (TechManager.Instance == null ||
                ConsumptionSystem.Instance == null ||
                ResourceManager.Instance == null ||
                RocketManager.Instance == null ||
                TransportManager.Instance == null)
            {
                Debug.LogError(
                    "EuropaMissionManager is missing one or more required systems.");

                return false;
            }

            return true;
        }

        private void TrySubscribe()
        {
            if (isSubscribed ||
                TransportManager.Instance == null)
            {
                return;
            }

            TransportManager.Instance.OnMissionArrived +=
                HandleMissionArrived;

            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (TransportManager.Instance != null)
            {
                TransportManager.Instance.OnMissionArrived -=
                    HandleMissionArrived;
            }

            isSubscribed = false;
        }
    }
}
