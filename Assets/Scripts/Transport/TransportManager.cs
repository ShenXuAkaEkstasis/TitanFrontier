using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Advances transport and mission travel over turns.
    ///
    /// Rocket compatibility:
    /// - Moon: Orbital+
    /// - Mars: Interplanetary+
    /// - Europa: Interplanetary+
    /// - Titan: DeepSpace
    ///
    /// Travel times are read from GameConfig when available.
    /// </summary>
    public class TransportManager : MonoBehaviour
    {
        public static TransportManager Instance { get; private set; }

        [Header("Fallback Travel Times")]
        [SerializeField] private int earthMoonTurns = 1;
        [SerializeField] private int moonMarsTurns = 4;
        [SerializeField] private int europaTurns = 12;
        [SerializeField] private int titanTurns = 20;

        public event Action<MissionState> OnMissionLaunched;
        public event Action<MissionState> OnMissionAdvanced;
        public event Action<MissionState> OnMissionArrived;
        public event Action<MissionState> OnMissionLaunchRejected;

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

        public MissionState TryLaunchMission(
            FactionType owner,
            DestinationType destination,
            RocketTier rocketTier,
            string missionId = null)
        {
            if (!CanUseSystem())
            {
                return null;
            }

            if (!IsRocketTierValidForDestination(
                    rocketTier,
                    destination))
            {
                MissionState rejected =
                    CreatePreviewMission(
                        owner,
                        destination,
                        missionId);

                OnMissionLaunchRejected?.Invoke(rejected);
                return null;
            }

            if (!RocketManager.Instance.TryConsumeRocket(
                    owner,
                    rocketTier))
            {
                MissionState rejected =
                    CreatePreviewMission(
                        owner,
                        destination,
                        missionId);

                OnMissionLaunchRejected?.Invoke(rejected);
                return null;
            }

            int travelTurns =
                GetTravelTurns(
                    owner,
                    destination);

            if (travelTurns <= 0)
            {
                RocketManager.Instance.AddRocket(
                    owner,
                    rocketTier,
                    1);

                return null;
            }

            GameState state =
                GameManager.Instance.CurrentState;

            MissionState mission =
                new MissionState
                {
                    MissionId =
                        string.IsNullOrWhiteSpace(missionId)
                            ? Guid.NewGuid().ToString("N")
                            : missionId,

                    Owner = owner,
                    Destination = destination,
                    Status = MissionStatus.InFlight,
                    StartTurn = state.CurrentTurn,
                    TotalTravelTurns = travelTurns,
                    RemainingTurns = travelTurns
                };

            state.Missions.Add(mission);

            OnMissionLaunched?.Invoke(mission);
            return mission;
        }

        public void AdvanceAllMissions()
        {
            if (!CanUseSystem())
            {
                return;
            }

            GameState state =
                GameManager.Instance.CurrentState;

            for (int i = 0;
                 i < state.Missions.Count;
                 i++)
            {
                MissionState mission =
                    state.Missions[i];

                if (mission.Status !=
                    MissionStatus.InFlight)
                {
                    continue;
                }

                AdvanceMission(mission);
            }
        }

        public void AdvanceMission(MissionState mission)
        {
            if (mission == null ||
                mission.Status != MissionStatus.InFlight)
            {
                return;
            }

            mission.RemainingTurns =
                Mathf.Max(
                    0,
                    mission.RemainingTurns - 1);

            OnMissionAdvanced?.Invoke(mission);

            if (mission.RemainingTurns <= 0)
            {
                mission.Status =
                    MissionStatus.Arrived;

                OnMissionArrived?.Invoke(mission);
            }
        }

        public int GetTravelTurns(
            FactionType origin,
            DestinationType destination)
        {
            GameConfig config =
                GameInitializer.Instance != null
                    ? GameInitializer.Instance.Config
                    : null;

            switch (destination)
            {
                case DestinationType.Moon:
                    return config != null
                        ? config.earthMoonTravelTurns
                        : earthMoonTurns;

                case DestinationType.Mars:
                    return config != null
                        ? config.moonMarsTravelTurns
                        : moonMarsTurns;

                case DestinationType.Europa:
                    return config != null
                        ? config.europaTravelTurns
                        : europaTurns;

                case DestinationType.Titan:
                    return config != null
                        ? config.titanTravelTurns
                        : titanTurns;

                default:
                    return 0;
            }
        }

        public bool IsRocketTierValidForDestination(
            RocketTier tier,
            DestinationType destination)
        {
            switch (destination)
            {
                case DestinationType.Moon:
                    return tier >= RocketTier.Orbital;

                case DestinationType.Mars:
                    return tier >= RocketTier.Interplanetary;

                case DestinationType.Europa:
                    return tier >= RocketTier.Interplanetary;

                case DestinationType.Titan:
                    return tier >= RocketTier.DeepSpace;

                default:
                    return false;
            }
        }

        public List<MissionState> GetActiveMissions(
            FactionType owner)
        {
            List<MissionState> results =
                new List<MissionState>();

            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return results;
            }

            List<MissionState> missions =
                GameManager.Instance.CurrentState.Missions;

            for (int i = 0;
                 i < missions.Count;
                 i++)
            {
                MissionState mission =
                    missions[i];

                if (mission.Owner == owner &&
                    (mission.Status ==
                        MissionStatus.InFlight ||
                     mission.Status ==
                        MissionStatus.Preparing ||
                     mission.Status ==
                        MissionStatus.Arrived))
                {
                    results.Add(mission);
                }
            }

            return results;
        }

        private MissionState CreatePreviewMission(
            FactionType owner,
            DestinationType destination,
            string missionId)
        {
            return new MissionState
            {
                MissionId =
                    string.IsNullOrWhiteSpace(missionId)
                        ? "RejectedMission"
                        : missionId,

                Owner = owner,
                Destination = destination,
                Status = MissionStatus.Failed
            };
        }

        private void HandleTransportPhase(
            int turnNumber)
        {
            AdvanceAllMissions();
        }

        private bool CanUseSystem()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                return false;
            }

            if (RocketManager.Instance == null)
            {
                Debug.LogError(
                    "TransportManager requires RocketManager.");

                return false;
            }

            return true;
        }

        private void TrySubscribe()
        {
            if (isSubscribed ||
                TurnManager.Instance == null)
            {
                return;
            }

            TurnManager.Instance.OnTransportPhase +=
                HandleTransportPhase;

            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTransportPhase -=
                    HandleTransportPhase;
            }

            isSubscribed = false;
        }
    }
}
