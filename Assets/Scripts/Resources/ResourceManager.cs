using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Central API for reading and modifying faction resources.
    /// This class contains resource bookkeeping only.
    /// Production formulas and action costs belong in separate systems/configuration.
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }

        public event Action<FactionType, ResourceType, float, float> OnResourceChanged;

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
        /// Returns the current amount of a resource for a faction.
        /// </summary>
        public float Get(FactionType faction, ResourceType resource)
        {
            ResourceAmount entry = GetResourceEntry(faction, resource);

            if (entry == null)
            {
                return 0f;
            }

            return entry.Amount;
        }

        /// <summary>
        /// Adds a positive amount of a resource.
        /// </summary>
        public bool Add(FactionType faction, ResourceType resource, float amount)
        {
            if (amount < 0f)
            {
                Debug.LogWarning("ResourceManager.Add received a negative amount.");
                return false;
            }

            ResourceAmount entry = GetResourceEntry(faction, resource);

            if (entry == null)
            {
                return false;
            }

            float previous = entry.Amount;
            entry.Amount += amount;

            OnResourceChanged?.Invoke(faction, resource, previous, entry.Amount);
            return true;
        }

        /// <summary>
        /// Removes a resource amount if the faction has enough.
        /// Resources are never allowed to become negative.
        /// </summary>
        public bool Consume(FactionType faction, ResourceType resource, float amount)
        {
            if (amount < 0f)
            {
                Debug.LogWarning("ResourceManager.Consume received a negative amount.");
                return false;
            }

            ResourceAmount entry = GetResourceEntry(faction, resource);

            if (entry == null)
            {
                return false;
            }

            if (entry.Amount < amount)
            {
                return false;
            }

            float previous = entry.Amount;
            entry.Amount -= amount;

            OnResourceChanged?.Invoke(faction, resource, previous, entry.Amount);
            return true;
        }

        /// <summary>
        /// Checks whether a faction owns at least the requested amount.
        /// </summary>
        public bool HasEnough(FactionType faction, ResourceType resource, float amount)
        {
            if (amount < 0f)
            {
                return false;
            }

            ResourceAmount entry = GetResourceEntry(faction, resource);
            return entry != null && entry.Amount >= amount;
        }

        /// <summary>
        /// Sets the current resource amount directly.
        /// Intended for initialization, loading saves, debug tools, and configuration.
        /// </summary>
        public bool Set(FactionType faction, ResourceType resource, float amount)
        {
            if (amount < 0f)
            {
                amount = 0f;
            }

            ResourceAmount entry = GetResourceEntry(faction, resource);

            if (entry == null)
            {
                return false;
            }

            float previous = entry.Amount;
            entry.Amount = amount;

            OnResourceChanged?.Invoke(faction, resource, previous, entry.Amount);
            return true;
        }

        /// <summary>
        /// Reads the configured/current per-turn production value stored in GameState.
        /// </summary>
        public float GetProductionPerTurn(FactionType faction, ResourceType resource)
        {
            ResourceAmount entry = GetResourceEntry(faction, resource);
            return entry != null ? entry.ProductionPerTurn : 0f;
        }

        /// <summary>
        /// Updates the stored per-turn production value.
        /// Final production calculations will later be handled by ProductionSystem.
        /// </summary>
        public bool SetProductionPerTurn(
            FactionType faction,
            ResourceType resource,
            float amount)
        {
            ResourceAmount entry = GetResourceEntry(faction, resource);

            if (entry == null)
            {
                return false;
            }

            entry.ProductionPerTurn = Mathf.Max(0f, amount);
            return true;
        }

        private ResourceAmount GetResourceEntry(
            FactionType faction,
            ResourceType resource)
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("ResourceManager requires an active GameManager.");
                return null;
            }

            GameState state = GameManager.Instance.CurrentState;

            if (state == null)
            {
                Debug.LogWarning("ResourceManager cannot access resources before a game is started.");
                return null;
            }

            FactionState factionState = state.GetFaction(faction);

            if (factionState == null)
            {
                Debug.LogError($"Faction state not found: {faction}");
                return null;
            }

            ResourceAmount entry = factionState.GetResource(resource);

            if (entry == null)
            {
                Debug.LogError($"Resource state not found: {faction} / {resource}");
            }

            return entry;
        }
    }
}
