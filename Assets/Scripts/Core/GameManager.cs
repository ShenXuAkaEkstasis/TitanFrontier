using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Top-level lifecycle controller for the prototype.
    /// Owns the current GameState and coordinates high-level game startup/reset.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Runtime State")]
        [SerializeField] private GameState currentState;

        public GameState CurrentState => currentState;

        public event Action<GameState> OnGameStarted;
        public event Action<GameState> OnGameReset;
        public event Action<GameState> OnGameLoaded;
        public event Action<GameResult> OnGameEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void StartNewGame(
            FactionType playerFaction,
            DifficultyType difficulty)
        {
            currentState =
                CreateDefaultGameState(
                    playerFaction,
                    difficulty);

            OnGameStarted?.Invoke(currentState);
        }

        public void ResetGame()
        {
            if (currentState == null)
            {
                Debug.LogWarning(
                    "GameManager.ResetGame called before a game was started.");
                return;
            }

            FactionType playerFaction =
                currentState.PlayerFaction;

            DifficultyType difficulty =
                currentState.Difficulty;

            currentState =
                CreateDefaultGameState(
                    playerFaction,
                    difficulty);

            OnGameReset?.Invoke(currentState);
            OnGameStarted?.Invoke(currentState);
        }

        /// <summary>
        /// Replaces the runtime state with loaded save data.
        /// </summary>
        public bool LoadState(GameState loadedState)
        {
            if (loadedState == null)
            {
                return false;
            }

            loadedState.IsInitialized = true;
            currentState = loadedState;

            OnGameLoaded?.Invoke(currentState);
            return true;
        }

        public void EndGame(GameResult result)
        {
            if (currentState == null)
            {
                Debug.LogWarning(
                    "GameManager.EndGame called before a game was started.");
                return;
            }

            currentState.Result = result;
            OnGameEnded?.Invoke(result);
        }

        private GameState CreateDefaultGameState(
            FactionType playerFaction,
            DifficultyType difficulty)
        {
            var state = new GameState
            {
                CurrentTurn = 1,
                PlayerFaction = playerFaction,
                Difficulty = difficulty,
                Result = GameResult.InProgress,
                IsInitialized = false
            };

            state.Factions.Add(
                CreateFactionState(
                    FactionType.Earth,
                    playerFaction != FactionType.Earth));

            state.Factions.Add(
                CreateFactionState(
                    FactionType.Moon,
                    playerFaction != FactionType.Moon));

            state.Factions.Add(
                CreateFactionState(
                    FactionType.Mars,
                    playerFaction != FactionType.Mars));

            return state;
        }

        private FactionState CreateFactionState(
            FactionType factionType,
            bool isAIControlled)
        {
            var factionState = new FactionState
            {
                Faction = factionType,
                IsAIControlled = isAIControlled,
                AvailableRockets = 0
            };

            foreach (ResourceType resourceType in
                     Enum.GetValues(typeof(ResourceType)))
            {
                factionState.Resources.Add(
                    new ResourceAmount
                    {
                        Type = resourceType,
                        Amount = 0f,
                        ProductionPerTurn = 0f
                    });
            }

            foreach (TechBranch branch in
                     Enum.GetValues(typeof(TechBranch)))
            {
                factionState.Technologies.Add(
                    new TechLevelState
                    {
                        Branch = branch,
                        Level = 1,
                        Progress = 0f
                    });
            }

            return factionState;
        }
    }
}
