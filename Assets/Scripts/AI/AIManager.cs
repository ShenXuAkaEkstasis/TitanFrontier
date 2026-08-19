using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Lightweight rule-based AI controller for the prototype.
    ///
    /// Responsibilities:
    /// - Run once during TurnManager.AIAction phase
    /// - Evaluate every AI-controlled faction
    /// - Choose one primary strategic action based on faction identity,
    ///   current game stage, and simple resource pressure
    /// - Emit the chosen action for an action-resolution layer to execute
    ///
    /// This class deliberately does not hard-code building/technology costs.
    /// AI action execution is handled later by AIActionExecutor/configuration.
    /// </summary>
    public class AIManager : MonoBehaviour
    {
        public static AIManager Instance { get; private set; }

        [Header("Prototype Strategy Weights")]
        [SerializeField] private AIStrategyWeights earthWeights =
            new AIStrategyWeights
            {
                BuildWeight = 40f,
                ResearchWeight = 20f,
                ProduceWeight = 25f,
                TradeWeight = 15f
            };

        [SerializeField] private AIStrategyWeights moonWeights =
            new AIStrategyWeights
            {
                BuildWeight = 25f,
                ResearchWeight = 20f,
                ProduceWeight = 10f,
                TradeWeight = 45f
            };

        [SerializeField] private AIStrategyWeights marsWeights =
            new AIStrategyWeights
            {
                BuildWeight = 25f,
                ResearchWeight = 35f,
                ProduceWeight = 30f,
                TradeWeight = 10f
            };

        [Header("Resource Pressure Thresholds")]
        [SerializeField] private float lowResourceThreshold = 40f;
        [SerializeField] private float highResourceThreshold = 150f;

        public event Action<AIDecision> OnAIActionChosen;
        public event Action<int> OnAllAIActionsChosen;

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
        /// Evaluates all AI factions for the current turn.
        /// </summary>
        public void RunAITurn()
        {
            if (!CanRun())
            {
                return;
            }

            GameState state = GameManager.Instance.CurrentState;

            for (int i = 0; i < state.Factions.Count; i++)
            {
                FactionState factionState = state.Factions[i];

                if (!factionState.IsAIControlled)
                {
                    continue;
                }

                AIDecision decision = ChooseAction(factionState);
                OnAIActionChosen?.Invoke(decision);
            }

            OnAllAIActionsChosen?.Invoke(state.CurrentTurn);
        }

        /// <summary>
        /// Returns a single primary action for one AI faction.
        /// </summary>
        public AIDecision ChooseAction(FactionState factionState)
        {
            if (factionState == null)
            {
                return AIDecision.None(FactionType.Earth);
            }

            AIStrategyWeights weights = GetWeights(factionState.Faction).Clone();

            ApplyGameStageBias(weights);
            ApplyResourcePressureBias(factionState, weights);
            ApplyFactionSpecificBias(factionState, weights);

            ActionType chosenAction = WeightedChoice(weights);

            return new AIDecision
            {
                Faction = factionState.Faction,
                Action = chosenAction,
                Turn = GameManager.Instance.CurrentState.CurrentTurn,
                Reason = BuildReason(factionState, chosenAction)
            };
        }

        private void ApplyGameStageBias(AIStrategyWeights weights)
        {
            int turn = GameManager.Instance.CurrentState.CurrentTurn;

            if (turn <= 5)
            {
                weights.BuildWeight += 15f;
                weights.ProduceWeight += 10f;
            }
            else if (turn <= 15)
            {
                weights.ResearchWeight += 10f;
                weights.TradeWeight += 5f;
            }
            else if (turn <= 25)
            {
                weights.ResearchWeight += 15f;
                weights.BuildWeight += 5f;
            }
            else
            {
                // Late-game factions should focus on becoming Titan-ready.
                weights.ResearchWeight += 20f;
                weights.BuildWeight += 10f;
            }
        }

        private void ApplyResourcePressureBias(
            FactionState factionState,
            AIStrategyWeights weights)
        {
            float lifeSupplies = GetResourceAmount(
                factionState,
                ResourceType.LifeSupplies);

            float industrial = GetResourceAmount(
                factionState,
                ResourceType.IndustrialMaterials);

            float rare = GetResourceAmount(
                factionState,
                ResourceType.RareMaterials);

            if (lifeSupplies < lowResourceThreshold ||
                industrial < lowResourceThreshold)
            {
                weights.ProduceWeight += 25f;
                weights.TradeWeight += 15f;
            }

            if (rare < lowResourceThreshold)
            {
                weights.TradeWeight += 15f;
                weights.ProduceWeight += 10f;
            }

            if (industrial > highResourceThreshold &&
                rare > highResourceThreshold)
            {
                weights.ResearchWeight += 20f;
                weights.BuildWeight += 10f;
            }
        }

        private void ApplyFactionSpecificBias(
            FactionState factionState,
            AIStrategyWeights weights)
        {
            switch (factionState.Faction)
            {
                case FactionType.Earth:
                    weights.BuildWeight += 10f;
                    break;

                case FactionType.Moon:
                    weights.TradeWeight += 15f;
                    break;

                case FactionType.Mars:
                    weights.ResearchWeight += 10f;
                    weights.ProduceWeight += 10f;
                    break;
            }
        }

        private ActionType WeightedChoice(AIStrategyWeights weights)
        {
            float build = Mathf.Max(0f, weights.BuildWeight);
            float research = Mathf.Max(0f, weights.ResearchWeight);
            float produce = Mathf.Max(0f, weights.ProduceWeight);
            float trade = Mathf.Max(0f, weights.TradeWeight);

            float total = build + research + produce + trade;

            if (total <= 0f)
            {
                return ActionType.Build;
            }

            float roll = UnityEngine.Random.Range(0f, total);

            if (roll < build)
            {
                return ActionType.Build;
            }

            roll -= build;

            if (roll < research)
            {
                return ActionType.Research;
            }

            roll -= research;

            if (roll < produce)
            {
                return ActionType.Produce;
            }

            return ActionType.Trade;
        }

        private float GetResourceAmount(
            FactionState factionState,
            ResourceType type)
        {
            ResourceAmount resource = factionState.GetResource(type);
            return resource != null ? resource.Amount : 0f;
        }

        private AIStrategyWeights GetWeights(FactionType faction)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    return earthWeights;

                case FactionType.Moon:
                    return moonWeights;

                case FactionType.Mars:
                    return marsWeights;

                default:
                    return earthWeights;
            }
        }

        private string BuildReason(
            FactionState factionState,
            ActionType action)
        {
            switch (action)
            {
                case ActionType.Build:
                    return $"{factionState.Faction}: strengthen infrastructure";

                case ActionType.Research:
                    return $"{factionState.Faction}: improve technology";

                case ActionType.Produce:
                    return $"{factionState.Faction}: increase resource production";

                case ActionType.Trade:
                    return $"{factionState.Faction}: rebalance resources through trade";

                default:
                    return $"{factionState.Faction}: no strategic action";
            }
        }

        private void HandleAIActionPhase(int turnNumber)
        {
            RunAITurn();
        }

        private bool CanRun()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                Debug.LogWarning(
                    "AIManager cannot run before a game is initialized.");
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

            if (TurnManager.Instance == null)
            {
                return;
            }

            TurnManager.Instance.OnAIActionPhase += HandleAIActionPhase;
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
                TurnManager.Instance.OnAIActionPhase -= HandleAIActionPhase;
            }

            isSubscribed = false;
        }
    }

    [Serializable]
    public class AIStrategyWeights
    {
        public float BuildWeight = 25f;
        public float ResearchWeight = 25f;
        public float ProduceWeight = 25f;
        public float TradeWeight = 25f;

        public AIStrategyWeights Clone()
        {
            return new AIStrategyWeights
            {
                BuildWeight = BuildWeight,
                ResearchWeight = ResearchWeight,
                ProduceWeight = ProduceWeight,
                TradeWeight = TradeWeight
            };
        }
    }

    [Serializable]
    public class AIDecision
    {
        public FactionType Faction;
        public ActionType Action;
        public int Turn;
        public string Reason = string.Empty;

        public static AIDecision None(FactionType faction)
        {
            return new AIDecision
            {
                Faction = faction,
                Action = ActionType.Build,
                Turn = 0,
                Reason = "No decision"
            };
        }
    }
}
