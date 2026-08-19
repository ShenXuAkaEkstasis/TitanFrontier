using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Applies automatic resource production at the start of each turn.
    ///
    /// Production values are read from the current GameState through ResourceManager.
    /// Final balancing values should be loaded from configuration later.
    ///
    /// This system subscribes to TurnManager.OnProductionPhase.
    /// </summary>
    public class ProductionSystem : MonoBehaviour
    {
        public static ProductionSystem Instance { get; private set; }

        public event Action<FactionType, ResourceType, float> OnResourceProduced;
        public event Action<int> OnProductionCompleted;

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
        /// Runs automatic production for every faction and every resource.
        /// </summary>
        public void ProduceAllResources()
        {
            if (!CanProduce())
            {
                return;
            }

            GameState state = GameManager.Instance.CurrentState;

            for (int factionIndex = 0; factionIndex < state.Factions.Count; factionIndex++)
            {
                FactionState factionState = state.Factions[factionIndex];

                for (int resourceIndex = 0;
                     resourceIndex < factionState.Resources.Count;
                     resourceIndex++)
                {
                    ResourceAmount resource = factionState.Resources[resourceIndex];

                    float amountToProduce = Mathf.Max(0f, resource.ProductionPerTurn);

                    if (amountToProduce <= 0f)
                    {
                        continue;
                    }

                    bool added = ResourceManager.Instance.Add(
                        factionState.Faction,
                        resource.Type,
                        amountToProduce);

                    if (added)
                    {
                        OnResourceProduced?.Invoke(
                            factionState.Faction,
                            resource.Type,
                            amountToProduce);
                    }
                }
            }

            OnProductionCompleted?.Invoke(state.CurrentTurn);
        }

        /// <summary>
        /// Runs production for a single faction.
        /// Useful for tests and future event effects.
        /// </summary>
        public void ProduceForFaction(FactionType faction)
        {
            if (!CanProduce())
            {
                return;
            }

            GameState state = GameManager.Instance.CurrentState;
            FactionState factionState = state.GetFaction(faction);

            if (factionState == null)
            {
                Debug.LogError($"ProductionSystem could not find faction: {faction}");
                return;
            }

            for (int i = 0; i < factionState.Resources.Count; i++)
            {
                ResourceAmount resource = factionState.Resources[i];
                float amountToProduce = Mathf.Max(0f, resource.ProductionPerTurn);

                if (amountToProduce <= 0f)
                {
                    continue;
                }

                bool added = ResourceManager.Instance.Add(
                    faction,
                    resource.Type,
                    amountToProduce);

                if (added)
                {
                    OnResourceProduced?.Invoke(
                        faction,
                        resource.Type,
                        amountToProduce);
                }
            }
        }

        private void HandleProductionPhase(int turnNumber)
        {
            ProduceAllResources();
        }

        private bool CanProduce()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("ProductionSystem requires an active GameManager.");
                return false;
            }

            if (ResourceManager.Instance == null)
            {
                Debug.LogError("ProductionSystem requires an active ResourceManager.");
                return false;
            }

            GameState state = GameManager.Instance.CurrentState;

            if (state == null || !state.IsInitialized)
            {
                Debug.LogWarning(
                    "ProductionSystem cannot run before a game has been initialized.");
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

            TurnManager.Instance.OnProductionPhase += HandleProductionPhase;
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
                TurnManager.Instance.OnProductionPhase -= HandleProductionPhase;
            }

            isSubscribed = false;
        }
    }
}
