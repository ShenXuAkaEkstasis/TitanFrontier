using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Controls the turn lifecycle for the prototype.
    ///
    /// Current responsibility:
    /// - Start a turn
    /// - Open the player action phase
    /// - End a turn
    /// - Advance the turn counter
    ///
    /// Production, events, AI, transport, and mission logic will subscribe
    /// to the events exposed here instead of being hard-coded into TurnManager.
    /// </summary>
    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance { get; private set; }

        public enum TurnPhase
        {
            Idle = 0,
            TurnStart = 1,
            Production = 2,
            Transport = 3,
            Events = 4,
            PlayerAction = 5,
            AIAction = 6,
            TurnEnd = 7
        }

        [Header("Runtime")]
        [SerializeField] private TurnPhase currentPhase = TurnPhase.Idle;
        [SerializeField] private bool isTurnRunning = false;

        public TurnPhase CurrentPhase => currentPhase;
        public bool IsTurnRunning => isTurnRunning;

        public int CurrentTurn
        {
            get
            {
                GameState state = GameManager.Instance?.CurrentState;
                return state != null ? state.CurrentTurn : 0;
            }
        }

        public event Action<int> OnTurnStarted;
        public event Action<int> OnProductionPhase;
        public event Action<int> OnTransportPhase;
        public event Action<int> OnEventPhase;
        public event Action<int> OnPlayerActionPhase;
        public event Action<int> OnAIActionPhase;
        public event Action<int> OnTurnEnded;
        public event Action<TurnPhase> OnPhaseChanged;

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
        /// Starts the current turn and advances automatically through
        /// all pre-player phases.
        /// </summary>
        public void StartTurn()
        {
            if (!CanRunTurn())
            {
                return;
            }

            if (isTurnRunning)
            {
                Debug.LogWarning("TurnManager.StartTurn called while a turn is already running.");
                return;
            }

            isTurnRunning = true;

            int turn = CurrentTurn;

            SetPhase(TurnPhase.TurnStart);
            OnTurnStarted?.Invoke(turn);

            RunProductionPhase();
            RunTransportPhase();
            RunEventPhase();
            OpenPlayerActionPhase();
        }

        /// <summary>
        /// Called when the human player has finished all actions for this turn.
        /// The AI phase then runs before the turn ends.
        /// </summary>
        public void EndPlayerActions()
        {
            if (!isTurnRunning)
            {
                Debug.LogWarning("EndPlayerActions called while no turn is running.");
                return;
            }

            if (currentPhase != TurnPhase.PlayerAction)
            {
                Debug.LogWarning(
                    $"EndPlayerActions called during phase {currentPhase}. " +
                    $"Expected {TurnPhase.PlayerAction}.");
                return;
            }

            RunAIPhase();
            EndTurn();
        }

        private void RunProductionPhase()
        {
            SetPhase(TurnPhase.Production);
            OnProductionPhase?.Invoke(CurrentTurn);
        }

        private void RunTransportPhase()
        {
            SetPhase(TurnPhase.Transport);
            OnTransportPhase?.Invoke(CurrentTurn);
        }

        private void RunEventPhase()
        {
            SetPhase(TurnPhase.Events);
            OnEventPhase?.Invoke(CurrentTurn);
        }

        private void OpenPlayerActionPhase()
        {
            SetPhase(TurnPhase.PlayerAction);
            OnPlayerActionPhase?.Invoke(CurrentTurn);
        }

        private void RunAIPhase()
        {
            SetPhase(TurnPhase.AIAction);
            OnAIActionPhase?.Invoke(CurrentTurn);
        }

        private void EndTurn()
        {
            SetPhase(TurnPhase.TurnEnd);

            int completedTurn = CurrentTurn;
            OnTurnEnded?.Invoke(completedTurn);

            GameState state = GameManager.Instance.CurrentState;
            state.CurrentTurn++;

            isTurnRunning = false;
            SetPhase(TurnPhase.Idle);
        }

        private void SetPhase(TurnPhase nextPhase)
        {
            currentPhase = nextPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        private bool CanRunTurn()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("TurnManager requires an active GameManager.");
                return false;
            }

            GameState state = GameManager.Instance.CurrentState;

            if (state == null || !state.IsInitialized)
            {
                Debug.LogWarning("Cannot start a turn before StartNewGame is called.");
                return false;
            }

            if (state.Result != GameResult.InProgress)
            {
                Debug.LogWarning("Cannot start a new turn after the game has ended.");
                return false;
            }

            return true;
        }
    }
}
