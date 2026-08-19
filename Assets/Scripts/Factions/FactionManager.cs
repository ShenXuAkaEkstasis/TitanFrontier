using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Provides faction-level accessors and initializes faction-specific
    /// prototype modifiers.
    ///
    /// This manager does not calculate production, trade, research, or AI decisions.
    /// It only stores and exposes faction identity and static faction modifiers.
    /// Final values should later be loaded from external configuration.
    /// </summary>
    public class FactionManager : MonoBehaviour
    {
        public static FactionManager Instance { get; private set; }

        [Header("Prototype Faction Modifiers")]
        [SerializeField] private FactionModifiers earthModifiers =
            new FactionModifiers
            {
                ProductionMultiplier = 1.30f,
                TechnologyMultiplier = 0.90f,
                TradeMultiplier = 1.00f,
                MiningMultiplier = 1.00f,
                RocketManufacturingMultiplier = 1.20f
            };

        [SerializeField] private FactionModifiers moonModifiers =
            new FactionModifiers
            {
                ProductionMultiplier = 0.80f,
                TechnologyMultiplier = 1.00f,
                TradeMultiplier = 1.50f,
                MiningMultiplier = 0.75f,
                RocketManufacturingMultiplier = 1.00f
            };

        [SerializeField] private FactionModifiers marsModifiers =
            new FactionModifiers
            {
                ProductionMultiplier = 1.00f,
                TechnologyMultiplier = 1.30f,
                TradeMultiplier = 0.85f,
                MiningMultiplier = 1.35f,
                RocketManufacturingMultiplier = 1.10f
            };

        public event Action<FactionType> OnPlayerFactionChanged;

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
        /// Returns the runtime state for a faction.
        /// </summary>
        public FactionState GetFactionState(FactionType faction)
        {
            if (!TryGetGameState(out GameState state))
            {
                return null;
            }

            return state.GetFaction(faction);
        }

        /// <summary>
        /// Returns true when the requested faction is controlled by the human player.
        /// </summary>
        public bool IsPlayerFaction(FactionType faction)
        {
            if (!TryGetGameState(out GameState state))
            {
                return false;
            }

            return state.PlayerFaction == faction;
        }

        /// <summary>
        /// Returns true when the requested faction is AI controlled.
        /// </summary>
        public bool IsAIControlled(FactionType faction)
        {
            FactionState factionState = GetFactionState(faction);
            return factionState != null && factionState.IsAIControlled;
        }

        /// <summary>
        /// Changes which faction is controlled by the human player.
        /// Intended for setup/debug use before meaningful gameplay begins.
        /// </summary>
        public bool SetPlayerFaction(FactionType faction)
        {
            if (!TryGetGameState(out GameState state))
            {
                return false;
            }

            state.PlayerFaction = faction;

            for (int i = 0; i < state.Factions.Count; i++)
            {
                state.Factions[i].IsAIControlled =
                    state.Factions[i].Faction != faction;
            }

            OnPlayerFactionChanged?.Invoke(faction);
            return true;
        }

        /// <summary>
        /// Returns the static prototype modifiers for a faction.
        /// </summary>
        public FactionModifiers GetModifiers(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return earthModifiers;

                case FactionType.Moon:
                    return moonModifiers;

                case FactionType.Mars:
                    return marsModifiers;

                default:
                    Debug.LogError($"Unsupported faction: {faction}");
                    return FactionModifiers.Default;
            }
        }

        /// <summary>
        /// Returns a short human-readable role for UI/debug output.
        /// </summary>
        public string GetFactionRole(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return "Industrial Production";

                case FactionType.Moon:
                    return "Trade and Logistics";

                case FactionType.Mars:
                    return "Technology and Mining";

                default:
                    return "Unknown";
            }
        }

        private bool TryGetGameState(out GameState state)
        {
            state = null;

            if (GameManager.Instance == null)
            {
                Debug.LogError("FactionManager requires an active GameManager.");
                return false;
            }

            state = GameManager.Instance.CurrentState;

            if (state == null || !state.IsInitialized)
            {
                Debug.LogWarning(
                    "FactionManager cannot access faction state before a game is initialized.");
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Static faction identity modifiers used by gameplay systems.
    /// These values are prototype defaults and should later come from configuration.
    /// </summary>
    [Serializable]
    public class FactionModifiers
    {
        public float ProductionMultiplier = 1f;
        public float TechnologyMultiplier = 1f;
        public float TradeMultiplier = 1f;
        public float MiningMultiplier = 1f;
        public float RocketManufacturingMultiplier = 1f;

        public static FactionModifiers Default =>
            new FactionModifiers
            {
                ProductionMultiplier = 1f,
                TechnologyMultiplier = 1f,
                TradeMultiplier = 1f,
                MiningMultiplier = 1f,
                RocketManufacturingMultiplier = 1f
            };
    }
}
