using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Handles the two-stage Titan victory mission.
    ///
    /// Stage 1:
    /// - Requires Titan unlock conditions
    /// - Consumes configured resources and one DeepSpace rocket
    /// - Launches a Titan transport mission
    /// - On arrival, establishes an unmanned outpost
    ///
    /// Stage 2:
    /// - Requires Stage 1 completion
    /// - Consumes configured colony resources and one DeepSpace rocket
    /// - Launches a second Titan transport mission
    /// - On arrival, establishes the permanent colony and wins the game
    ///
    /// Costs and success/failure probabilities must be supplied by configuration.
    /// </summary>
    public class TitanMissionManager : MonoBehaviour
    {
        public static TitanMissionManager Instance { get; private set; }

        public event Action<FactionType> OnTitanUnlocked;
        public event Action<FactionType, int> OnTitanStageLaunched;
        public event Action<FactionType, int> OnTitanStageCompleted;
        public event Action<FactionType, int> OnTitanStageFailed;
        public event Action<FactionType> OnTitanVictory;

        [Header("Prototype Unlock Requirements")]
        [SerializeField] private int requiredInfrastructureLevel = 3;
        [SerializeField] private int requiredDeepSpaceLevel = 3;
        [SerializeField] private int requiredMiningLevel = 3;
        [SerializeField] private int requiredTradeLevel = 2;

        [Header("Prototype Success Rates")]
        [Range(0f, 1f)]
        [SerializeField] private float realisticSuccessRate = 0.80f;

        [Range(0f, 1f)]
        [SerializeField] private float beginnerSuccessRate = 0.90f;

        [Range(0f, 1f)]
        [SerializeField] private float alienSuccessRate = 0.65f;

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
        /// Returns whether the faction has all technology requirements
        /// needed to begin Titan colonization.
        /// </summary>
        public bool IsTitanUnlocked(FactionType faction)
        {
            if (TechManager.Instance == null)
            {
                return false;
            }

            return TechManager.Instance.MeetsAllBranchRequirements(
                faction,
                requiredInfrastructureLevel,
                requiredDeepSpaceLevel,
                requiredMiningLevel,
                requiredTradeLevel);
        }

        /// <summary>
        /// Attempts to launch Titan Stage 1: unmanned outpost.
        /// </summary>
        public bool TryLaunchStageOne(
            FactionType faction,
            IReadOnlyList<ResourceCost> costs)
        {
            if (!CanUseSystem())
            {
                return false;
            }

            if (!IsTitanUnlocked(faction))
            {
                return false;
            }

            if (HasCompletedStageOne(faction))
            {
                return false;
            }

            if (HasActiveTitanStage(faction, 1))
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.CanAfford(faction, costs))
            {
                return false;
            }

            if (!RocketManager.Instance.HasRocket(
                    faction,
                    RocketTier.DeepSpace))
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(faction, costs))
            {
                return false;
            }

            MissionState mission =
                TransportManager.Instance.TryLaunchMission(
                    faction,
                    DestinationType.Titan,
                    RocketTier.DeepSpace,
                    CreateMissionId(faction, 1));

            if (mission == null)
            {
                RefundCosts(faction, costs);
                return false;
            }

            mission.IsTitanPhaseOne = true;
            mission.IsTitanPhaseTwo = false;

            OnTitanStageLaunched?.Invoke(faction, 1);
            return true;
        }

        /// <summary>
        /// Attempts to launch Titan Stage 2: permanent colony.
        /// </summary>
        public bool TryLaunchStageTwo(
            FactionType faction,
            IReadOnlyList<ResourceCost> costs)
        {
            if (!CanUseSystem())
            {
                return false;
            }

            if (!HasCompletedStageOne(faction))
            {
                return false;
            }

            if (HasCompletedStageTwo(faction))
            {
                return false;
            }

            if (HasActiveTitanStage(faction, 2))
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.CanAfford(faction, costs))
            {
                return false;
            }

            if (!RocketManager.Instance.HasRocket(
                    faction,
                    RocketTier.DeepSpace))
            {
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(faction, costs))
            {
                return false;
            }

            MissionState mission =
                TransportManager.Instance.TryLaunchMission(
                    faction,
                    DestinationType.Titan,
                    RocketTier.DeepSpace,
                    CreateMissionId(faction, 2));

            if (mission == null)
            {
                RefundCosts(faction, costs);
                return false;
            }

            mission.IsTitanPhaseOne = false;
            mission.IsTitanPhaseTwo = true;

            OnTitanStageLaunched?.Invoke(faction, 2);
            return true;
        }

        /// <summary>
        /// Returns true if Stage 1 has completed successfully.
        /// </summary>
        public bool HasCompletedStageOne(FactionType faction)
        {
            MissionState mission = FindTitanMission(faction, 1);
            return mission != null && mission.Status == MissionStatus.Completed;
        }

        /// <summary>
        /// Returns true if Stage 2 has completed successfully.
        /// </summary>
        public bool HasCompletedStageTwo(FactionType faction)
        {
            MissionState mission = FindTitanMission(faction, 2);
            return mission != null && mission.Status == MissionStatus.Completed;
        }

        private void HandleMissionArrived(MissionState mission)
        {
            if (mission == null ||
                mission.Destination != DestinationType.Titan)
            {
                return;
            }

            int stage = mission.IsTitanPhaseOne
                ? 1
                : mission.IsTitanPhaseTwo
                    ? 2
                    : 0;

            if (stage == 0)
            {
                return;
            }

            bool success = RollMissionSuccess();

            if (!success)
            {
                mission.Status = MissionStatus.Failed;
                OnTitanStageFailed?.Invoke(mission.Owner, stage);
                return;
            }

            mission.Status = MissionStatus.Completed;
            OnTitanStageCompleted?.Invoke(mission.Owner, stage);

            if (stage == 2)
            {
                ResolveVictory(mission.Owner);
            }
        }

        private void ResolveVictory(FactionType winner)
        {
            GameState state = GameManager.Instance.CurrentState;

            if (state.Result != GameResult.InProgress)
            {
                return;
            }

            if (winner == state.PlayerFaction)
            {
                GameManager.Instance.EndGame(GameResult.Victory);
            }
            else
            {
                GameManager.Instance.EndGame(GameResult.Defeat);
            }

            OnTitanVictory?.Invoke(winner);
        }

        private bool RollMissionSuccess()
        {
            float successRate = GetCurrentSuccessRate();
            return UnityEngine.Random.value <= successRate;
        }

        private float GetCurrentSuccessRate()
        {
            GameState state = GameManager.Instance.CurrentState;

            switch (state.Difficulty)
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

        private bool HasActiveTitanStage(
            FactionType faction,
            int stage)
        {
            MissionState mission = FindTitanMission(faction, stage);

            if (mission == null)
            {
                return false;
            }

            return mission.Status == MissionStatus.Preparing ||
                   mission.Status == MissionStatus.InFlight ||
                   mission.Status == MissionStatus.Arrived;
        }

        private MissionState FindTitanMission(
            FactionType faction,
            int stage)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return null;
            }

            List<MissionState> missions =
                GameManager.Instance.CurrentState.Missions;

            for (int i = missions.Count - 1; i >= 0; i--)
            {
                MissionState mission = missions[i];

                if (mission.Owner != faction ||
                    mission.Destination != DestinationType.Titan)
                {
                    continue;
                }

                if (stage == 1 && mission.IsTitanPhaseOne)
                {
                    return mission;
                }

                if (stage == 2 && mission.IsTitanPhaseTwo)
                {
                    return mission;
                }
            }

            return null;
        }

        private string CreateMissionId(
            FactionType faction,
            int stage)
        {
            return $"TITAN_{faction}_STAGE_{stage}_{Guid.NewGuid():N}";
        }

        private void RefundCosts(
            FactionType faction,
            IReadOnlyList<ResourceCost> costs)
        {
            if (costs == null || ResourceManager.Instance == null)
            {
                return;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ResourceCost cost = costs[i];

                if (cost == null || cost.Amount <= 0f)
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
                RocketManager.Instance == null ||
                TransportManager.Instance == null)
            {
                Debug.LogError(
                    "TitanMissionManager is missing one or more required systems.");
                return false;
            }

            return true;
        }

        private void TrySubscribe()
        {
            if (isSubscribed)
            {
                return;
            }

            if (TransportManager.Instance == null)
            {
                return;
            }

            TransportManager.Instance.OnMissionArrived += HandleMissionArrived;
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
                TransportManager.Instance.OnMissionArrived -= HandleMissionArrived;
            }

            isSubscribed = false;
        }
    }
}
