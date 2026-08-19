using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Manages faction rocket inventories.
    ///
    /// Rocket counts are stored directly inside GameState/FactionState so
    /// they are automatically included in SaveSystem JSON serialization.
    /// </summary>
    public class RocketManager : MonoBehaviour
    {
        public static RocketManager Instance { get; private set; }

        public event Action<FactionType, RocketTier, int> OnRocketManufactured;
        public event Action<FactionType, RocketTier, int> OnRocketConsumed;
        public event Action<FactionType, RocketTier> OnRocketManufactureRejected;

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
        /// Returns the current available count for one rocket tier.
        /// </summary>
        public int GetAvailable(
            FactionType faction,
            RocketTier tier)
        {
            FactionState state =
                GetFactionState(faction);

            if (state == null)
            {
                return 0;
            }

            RocketTierState rocket =
                state.GetRocketState(tier);

            return rocket != null
                ? Mathf.Max(0, rocket.Count)
                : 0;
        }

        public bool HasRocket(
            FactionType faction,
            RocketTier tier)
        {
            return GetAvailable(
                faction,
                tier) > 0;
        }

        /// <summary>
        /// Attempts to manufacture one rocket.
        /// </summary>
        public bool TryManufacture(
            FactionType faction,
            RocketTier tier,
            IReadOnlyList<ResourceCost> costs)
        {
            if (!CanUseSystem())
            {
                return false;
            }

            if (!MeetsTechRequirement(
                    faction,
                    tier))
            {
                OnRocketManufactureRejected?.Invoke(
                    faction,
                    tier);

                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(
                    faction,
                    costs))
            {
                OnRocketManufactureRejected?.Invoke(
                    faction,
                    tier);

                return false;
            }

            AddRocket(
                faction,
                tier,
                1);

            OnRocketManufactured?.Invoke(
                faction,
                tier,
                GetAvailable(faction, tier));

            return true;
        }

        /// <summary>
        /// Consumes/reserves one rocket for a launch.
        /// </summary>
        public bool TryConsumeRocket(
            FactionType faction,
            RocketTier tier)
        {
            FactionState state =
                GetFactionState(faction);

            if (state == null)
            {
                return false;
            }

            RocketTierState rocket =
                state.GetRocketState(tier);

            if (rocket == null ||
                rocket.Count <= 0)
            {
                return false;
            }

            rocket.Count--;

            state.SyncAvailableRocketTotal();

            OnRocketConsumed?.Invoke(
                faction,
                tier,
                rocket.Count);

            return true;
        }

        /// <summary>
        /// Directly sets one tier count.
        /// Useful for initialization, refunds, tests, and load repair.
        /// </summary>
        public bool SetCount(
            FactionType faction,
            RocketTier tier,
            int count)
        {
            FactionState state =
                GetFactionState(faction);

            if (state == null)
            {
                return false;
            }

            RocketTierState rocket =
                state.GetRocketState(tier);

            if (rocket == null)
            {
                return false;
            }

            rocket.Count =
                Mathf.Max(0, count);

            state.SyncAvailableRocketTotal();

            return true;
        }

        public bool AddRocket(
            FactionType faction,
            RocketTier tier,
            int amount = 1)
        {
            if (amount <= 0)
            {
                return false;
            }

            FactionState state =
                GetFactionState(faction);

            if (state == null)
            {
                return false;
            }

            RocketTierState rocket =
                state.GetRocketState(tier);

            if (rocket == null)
            {
                return false;
            }

            rocket.Count += amount;

            state.SyncAvailableRocketTotal();

            return true;
        }

        /// <summary>
        /// Ensures all factions contain entries for all rocket tiers.
        /// Call after loading older prototype saves.
        /// </summary>
        public void RepairAllInventories()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return;
            }

            List<FactionState> factions =
                GameManager.Instance.CurrentState.Factions;

            for (int i = 0;
                 i < factions.Count;
                 i++)
            {
                factions[i].EnsureRocketInventory();
            }
        }

        public int GetRequiredDeepSpaceLevel(
            RocketTier tier)
        {
            switch (tier)
            {
                case RocketTier.Orbital:
                    return 1;

                case RocketTier.Interplanetary:
                    return 2;

                case RocketTier.DeepSpace:
                    return 3;

                default:
                    return 1;
            }
        }

        public bool MeetsTechRequirement(
            FactionType faction,
            RocketTier tier)
        {
            if (TechManager.Instance == null)
            {
                return false;
            }

            int requiredLevel =
                GetRequiredDeepSpaceLevel(tier);

            return TechManager.Instance.GetLevel(
                       faction,
                       TechBranch.DeepSpace) >=
                   requiredLevel;
        }

        private FactionState GetFactionState(
            FactionType faction)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return null;
            }

            FactionState state =
                GameManager.Instance.CurrentState.GetFaction(
                    faction);

            if (state != null)
            {
                state.EnsureRocketInventory();
            }

            return state;
        }

        private bool CanUseSystem()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                return false;
            }

            if (ConsumptionSystem.Instance == null ||
                TechManager.Instance == null)
            {
                Debug.LogError(
                    "RocketManager requires ConsumptionSystem and TechManager.");

                return false;
            }

            return true;
        }
    }

    public enum RocketTier
    {
        Orbital = 1,
        Interplanetary = 2,
        DeepSpace = 3
    }
}
