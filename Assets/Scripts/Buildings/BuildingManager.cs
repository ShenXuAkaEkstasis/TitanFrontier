using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Manages faction buildings for the prototype.
    ///
    /// Responsibilities:
    /// - Read building state
    /// - Validate construction/upgrade costs
    /// - Construct new buildings
    /// - Upgrade existing buildings
    ///
    /// Building definitions, effects, and costs should come from external configuration.
    /// </summary>
    public class BuildingManager : MonoBehaviour
    {
        public static BuildingManager Instance { get; private set; }

        public event Action<FactionType, string, int> OnBuildingConstructed;
        public event Action<FactionType, string, int, int> OnBuildingUpgraded;
        public event Action<FactionType, string> OnBuildingActionRejected;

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
        /// Returns the building state for a faction and building ID.
        /// </summary>
        public BuildingState GetBuilding(
            FactionType faction,
            string buildingId)
        {
            FactionState factionState = GetFactionState(faction);

            if (factionState == null || string.IsNullOrWhiteSpace(buildingId))
            {
                return null;
            }

            for (int i = 0; i < factionState.Buildings.Count; i++)
            {
                if (factionState.Buildings[i].BuildingId == buildingId)
                {
                    return factionState.Buildings[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the quantity currently owned.
        /// </summary>
        public int GetQuantity(
            FactionType faction,
            string buildingId)
        {
            BuildingState building = GetBuilding(faction, buildingId);
            return building != null ? building.Quantity : 0;
        }

        /// <summary>
        /// Returns the current building level.
        /// A missing building returns level 0.
        /// </summary>
        public int GetLevel(
            FactionType faction,
            string buildingId)
        {
            BuildingState building = GetBuilding(faction, buildingId);
            return building != null ? building.Level : 0;
        }

        /// <summary>
        /// Attempts to construct one instance of a building.
        /// Costs must be supplied from configuration.
        /// </summary>
        public bool TryConstruct(
            FactionType faction,
            string buildingId,
            IReadOnlyList<ResourceCost> costs,
            int startingLevel = 1)
        {
            if (!CanUseSystem() || string.IsNullOrWhiteSpace(buildingId))
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(faction, costs))
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            FactionState factionState = GetFactionState(faction);
            BuildingState building = GetBuilding(faction, buildingId);

            if (building == null)
            {
                building = new BuildingState
                {
                    BuildingId = buildingId,
                    Level = Mathf.Max(1, startingLevel),
                    Quantity = 1
                };

                factionState.Buildings.Add(building);
            }
            else
            {
                building.Quantity++;
            }

            OnBuildingConstructed?.Invoke(
                faction,
                buildingId,
                building.Quantity);

            return true;
        }

        /// <summary>
        /// Attempts to upgrade a building by one level.
        /// Costs must be supplied from configuration.
        /// </summary>
        public bool TryUpgrade(
            FactionType faction,
            string buildingId,
            IReadOnlyList<ResourceCost> costs,
            int maxLevel = 3)
        {
            if (!CanUseSystem() || string.IsNullOrWhiteSpace(buildingId))
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            BuildingState building = GetBuilding(faction, buildingId);

            if (building == null || building.Quantity <= 0)
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            if (building.Level >= maxLevel)
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(faction, costs))
            {
                OnBuildingActionRejected?.Invoke(faction, buildingId);
                return false;
            }

            int previousLevel = building.Level;
            building.Level = Mathf.Min(building.Level + 1, maxLevel);

            OnBuildingUpgraded?.Invoke(
                faction,
                buildingId,
                previousLevel,
                building.Level);

            return true;
        }

        /// <summary>
        /// Adds or updates a building state directly.
        /// Intended for initialization, loading saves, tests, and debug tools.
        /// </summary>
        public void SetBuildingState(
            FactionType faction,
            string buildingId,
            int level,
            int quantity)
        {
            FactionState factionState = GetFactionState(faction);

            if (factionState == null || string.IsNullOrWhiteSpace(buildingId))
            {
                return;
            }

            BuildingState building = GetBuilding(faction, buildingId);

            if (building == null)
            {
                building = new BuildingState
                {
                    BuildingId = buildingId,
                    Level = Mathf.Max(1, level),
                    Quantity = Mathf.Max(0, quantity)
                };

                factionState.Buildings.Add(building);
            }
            else
            {
                building.Level = Mathf.Max(1, level);
                building.Quantity = Mathf.Max(0, quantity);
            }
        }

        private bool CanUseSystem()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                Debug.LogWarning(
                    "BuildingManager cannot run before a game is initialized.");
                return false;
            }

            if (ConsumptionSystem.Instance == null)
            {
                Debug.LogError(
                    "BuildingManager requires an active ConsumptionSystem.");
                return false;
            }

            return true;
        }

        private FactionState GetFactionState(FactionType faction)
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError(
                    "BuildingManager requires an active GameManager.");
                return null;
            }

            GameState state = GameManager.Instance.CurrentState;

            if (state == null || !state.IsInitialized)
            {
                Debug.LogWarning(
                    "BuildingManager cannot access building state before a game is initialized.");
                return null;
            }

            FactionState factionState = state.GetFaction(faction);

            if (factionState == null)
            {
                Debug.LogError(
                    $"BuildingManager could not find faction: {faction}");
            }

            return factionState;
        }
    }
}
