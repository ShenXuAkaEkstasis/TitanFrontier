using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Manages the four independent technology branches for each faction.
    ///
    /// Responsibilities:
    /// - Read current technology level
    /// - Validate upgrade availability
    /// - Consume configured upgrade costs
    /// - Increase technology level
    ///
    /// Technology costs are intentionally passed in from configuration/UI systems
    /// so balancing values are not hard-coded here.
    /// </summary>
    public class TechManager : MonoBehaviour
    {
        public static TechManager Instance { get; private set; }

        public const int MinTechLevel = 1;
        public const int MaxTechLevel = 3;

        public event Action<FactionType, TechBranch, int, int> OnTechLevelChanged;
        public event Action<FactionType, TechBranch> OnTechUpgradeRejected;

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
        /// Returns the current level of one technology branch.
        /// </summary>
        public int GetLevel(FactionType faction, TechBranch branch)
        {
            TechLevelState tech = GetTechState(faction, branch);

            if (tech == null)
            {
                return MinTechLevel;
            }

            return tech.Level;
        }

        /// <summary>
        /// Returns true when the branch has not reached its maximum level.
        /// </summary>
        public bool CanUpgrade(FactionType faction, TechBranch branch)
        {
            TechLevelState tech = GetTechState(faction, branch);
            return tech != null && tech.Level < MaxTechLevel;
        }

        /// <summary>
        /// Returns true when the branch can be upgraded and the faction can afford
        /// the externally supplied upgrade cost.
        /// </summary>
        public bool CanUpgrade(
            FactionType faction,
            TechBranch branch,
            IReadOnlyList<ResourceCost> costs)
        {
            if (!CanUpgrade(faction, branch))
            {
                return false;
            }

            if (ConsumptionSystem.Instance == null)
            {
                Debug.LogError("TechManager requires an active ConsumptionSystem.");
                return false;
            }

            return ConsumptionSystem.Instance.CanAfford(faction, costs);
        }

        /// <summary>
        /// Attempts to upgrade a technology branch by one level.
        /// Costs must come from configuration data.
        /// </summary>
        public bool TryUpgrade(
            FactionType faction,
            TechBranch branch,
            IReadOnlyList<ResourceCost> costs)
        {
            TechLevelState tech = GetTechState(faction, branch);

            if (tech == null || tech.Level >= MaxTechLevel)
            {
                OnTechUpgradeRejected?.Invoke(faction, branch);
                return false;
            }

            if (ConsumptionSystem.Instance == null)
            {
                Debug.LogError("TechManager requires an active ConsumptionSystem.");
                OnTechUpgradeRejected?.Invoke(faction, branch);
                return false;
            }

            if (!ConsumptionSystem.Instance.TryConsume(faction, costs))
            {
                OnTechUpgradeRejected?.Invoke(faction, branch);
                return false;
            }

            int previousLevel = tech.Level;
            tech.Level = Mathf.Clamp(tech.Level + 1, MinTechLevel, MaxTechLevel);
            tech.Progress = 0f;

            OnTechLevelChanged?.Invoke(
                faction,
                branch,
                previousLevel,
                tech.Level);

            return true;
        }

        /// <summary>
        /// Directly sets a technology level.
        /// Intended for initialization, save loading, debug tools, and tests.
        /// </summary>
        public bool SetLevel(
            FactionType faction,
            TechBranch branch,
            int level)
        {
            TechLevelState tech = GetTechState(faction, branch);

            if (tech == null)
            {
                return false;
            }

            int previousLevel = tech.Level;
            tech.Level = Mathf.Clamp(level, MinTechLevel, MaxTechLevel);

            if (previousLevel != tech.Level)
            {
                OnTechLevelChanged?.Invoke(
                    faction,
                    branch,
                    previousLevel,
                    tech.Level);
            }

            return true;
        }

        /// <summary>
        /// Returns true if all four branches meet or exceed the required level.
        /// Useful for future Europa/Titan unlock checks.
        /// </summary>
        public bool MeetsAllBranchRequirements(
            FactionType faction,
            int infrastructureLevel,
            int deepSpaceLevel,
            int miningLevel,
            int tradeLevel)
        {
            return
                GetLevel(faction, TechBranch.Infrastructure) >= infrastructureLevel &&
                GetLevel(faction, TechBranch.DeepSpace) >= deepSpaceLevel &&
                GetLevel(faction, TechBranch.Mining) >= miningLevel &&
                GetLevel(faction, TechBranch.Trade) >= tradeLevel;
        }

        private TechLevelState GetTechState(
            FactionType faction,
            TechBranch branch)
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("TechManager requires an active GameManager.");
                return null;
            }

            GameState state = GameManager.Instance.CurrentState;

            if (state == null || !state.IsInitialized)
            {
                Debug.LogWarning(
                    "TechManager cannot access technology before a game is initialized.");
                return null;
            }

            FactionState factionState = state.GetFaction(faction);

            if (factionState == null)
            {
                Debug.LogError($"TechManager could not find faction: {faction}");
                return null;
            }

            TechLevelState tech = factionState.GetTechnology(branch);

            if (tech == null)
            {
                Debug.LogError(
                    $"TechManager could not find technology: {faction} / {branch}");
            }

            return tech;
        }
    }
}
