using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Handles multi-resource costs for gameplay actions.
    ///
    /// Responsibilities:
    /// - Validate whether a faction can afford a cost
    /// - Consume multiple resources atomically
    /// - Prevent partial consumption when any required resource is missing
    ///
    /// Final action costs should come from configuration data rather than being hard-coded here.
    /// </summary>
    public class ConsumptionSystem : MonoBehaviour
    {
        public static ConsumptionSystem Instance { get; private set; }

        public event Action<FactionType, IReadOnlyList<ResourceCost>> OnCostConsumed;
        public event Action<FactionType, IReadOnlyList<ResourceCost>> OnCostRejected;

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
        /// Returns true only if the faction has every required resource.
        /// </summary>
        public bool CanAfford(FactionType faction, IReadOnlyList<ResourceCost> costs)
        {
            if (!CanUseSystem() || costs == null)
            {
                return false;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ResourceCost cost = costs[i];

                if (cost == null || cost.Amount <= 0f)
                {
                    continue;
                }

                if (!ResourceManager.Instance.HasEnough(
                        faction,
                        cost.Resource,
                        cost.Amount))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Attempts to consume the full cost.
        /// No resources are removed unless every required resource is available.
        /// </summary>
        public bool TryConsume(FactionType faction, IReadOnlyList<ResourceCost> costs)
        {
            if (!CanAfford(faction, costs))
            {
                OnCostRejected?.Invoke(faction, costs);
                return false;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ResourceCost cost = costs[i];

                if (cost == null || cost.Amount <= 0f)
                {
                    continue;
                }

                bool consumed = ResourceManager.Instance.Consume(
                    faction,
                    cost.Resource,
                    cost.Amount);

                if (!consumed)
                {
                    Debug.LogError(
                        $"ConsumptionSystem failed after affordability validation: " +
                        $"{faction} / {cost.Resource} / {cost.Amount}");

                    return false;
                }
            }

            OnCostConsumed?.Invoke(faction, costs);
            return true;
        }

        /// <summary>
        /// Convenience overload for a single-resource cost.
        /// </summary>
        public bool TryConsume(
            FactionType faction,
            ResourceType resource,
            float amount)
        {
            var costs = new List<ResourceCost>
            {
                new ResourceCost(resource, amount)
            };

            return TryConsume(faction, costs);
        }

        private bool CanUseSystem()
        {
            if (ResourceManager.Instance == null)
            {
                Debug.LogError("ConsumptionSystem requires an active ResourceManager.");
                return false;
            }

            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                Debug.LogWarning(
                    "ConsumptionSystem cannot run before a game is initialized.");
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Serializable resource cost entry used by buildings, technology,
    /// rockets, missions, and other gameplay actions.
    /// </summary>
    [Serializable]
    public class ResourceCost
    {
        public ResourceType Resource;
        public float Amount;

        public ResourceCost()
        {
        }

        public ResourceCost(ResourceType resource, float amount)
        {
            Resource = resource;
            Amount = Mathf.Max(0f, amount);
        }
    }
}
