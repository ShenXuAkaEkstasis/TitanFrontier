using System;
using System.Collections.Generic;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Lightweight random-event system for the prototype.
    ///
    /// Runs during TurnManager.Event phase.
    /// Events are faction-specific and may:
    /// - Add/remove resources
    /// - Increase/decrease production
    ///
    /// Prototype rule:
    /// Negative events never permanently reduce production to zero.
    /// </summary>
    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [Header("Event Frequency")]
        [Range(0f, 1f)]
        [SerializeField] private float eventChancePerFaction = 0.35f;

        [Header("Prototype Event Values")]
        [SerializeField] private float smallResourceGain = 30f;
        [SerializeField] private float largeResourceGain = 60f;
        [SerializeField] private float resourceLoss = 25f;
        [SerializeField] private float productionChange = 2f;
        [SerializeField] private float minimumProduction = 1f;

        public event Action<GameEventResult> OnEventTriggered;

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

        public void RunEventPhase()
        {
            if (!CanRun())
            {
                return;
            }

            GameState state = GameManager.Instance.CurrentState;

            for (int i = 0; i < state.Factions.Count; i++)
            {
                FactionState faction = state.Factions[i];

                if (UnityEngine.Random.value > eventChancePerFaction)
                {
                    continue;
                }

                TriggerRandomFactionEvent(faction.Faction);
            }
        }

        public GameEventResult TriggerRandomFactionEvent(
            FactionType faction)
        {
            int eventIndex = UnityEngine.Random.Range(0, 6);

            GameEventResult result;

            switch (faction)
            {
                case FactionType.Earth:
                    result = ResolveEarthEvent(eventIndex);
                    break;

                case FactionType.Moon:
                    result = ResolveMoonEvent(eventIndex);
                    break;

                case FactionType.Mars:
                    result = ResolveMarsEvent(eventIndex);
                    break;

                default:
                    return null;
            }

            if (result != null)
            {
                OnEventTriggered?.Invoke(result);
            }

            return result;
        }

        private GameEventResult ResolveEarthEvent(int index)
        {
            switch (index)
            {
                case 0:
                    AddResource(
                        FactionType.Earth,
                        ResourceType.IndustrialMaterials,
                        largeResourceGain);

                    return Result(
                        FactionType.Earth,
                        "Commercial Boom",
                        "Industrial output surged.",
                        EventTone.Positive);

                case 1:
                    AddResource(
                        FactionType.Earth,
                        ResourceType.RareMaterials,
                        smallResourceGain);

                    return Result(
                        FactionType.Earth,
                        "New Mineral Discovery",
                        "A new source of rare material was found.",
                        EventTone.Positive);

                case 2:
                    RemoveResource(
                        FactionType.Earth,
                        ResourceType.LifeSupplies,
                        resourceLoss);

                    return Result(
                        FactionType.Earth,
                        "Natural Disaster",
                        "Life supplies were consumed by emergency response.",
                        EventTone.Negative);

                case 3:
                    ChangeProduction(
                        FactionType.Earth,
                        ResourceType.IndustrialMaterials,
                        -productionChange);

                    return Result(
                        FactionType.Earth,
                        "Environmental Restrictions",
                        "Industrial production temporarily slowed.",
                        EventTone.Negative);

                case 4:
                    AddResource(
                        FactionType.Earth,
                        ResourceType.BioSamples,
                        smallResourceGain);

                    return Result(
                        FactionType.Earth,
                        "Research Exchange",
                        "A scientific exchange produced biological samples.",
                        EventTone.Neutral);

                default:
                    AddResource(
                        FactionType.Earth,
                        ResourceType.NuclearFuel,
                        smallResourceGain);

                    return Result(
                        FactionType.Earth,
                        "Energy Reassessment",
                        "Fuel reserves were revised upward.",
                        EventTone.Neutral);
            }
        }

        private GameEventResult ResolveMoonEvent(int index)
        {
            switch (index)
            {
                case 0:
                    AddResource(
                        FactionType.Moon,
                        ResourceType.RareMaterials,
                        largeResourceGain);

                    return Result(
                        FactionType.Moon,
                        "Special Mineral Discovery",
                        "Lunar mining uncovered valuable material.",
                        EventTone.Positive);

                case 1:
                    AddResource(
                        FactionType.Moon,
                        ResourceType.IndustrialMaterials,
                        smallResourceGain);

                    return Result(
                        FactionType.Moon,
                        "Ancient Ruins",
                        "Recovered structures yielded useful material.",
                        EventTone.Positive);

                case 2:
                    RemoveResource(
                        FactionType.Moon,
                        ResourceType.LifeSupplies,
                        resourceLoss);

                    return Result(
                        FactionType.Moon,
                        "Earth Trade Pause",
                        "A temporary trade disruption reduced supplies.",
                        EventTone.Negative);

                case 3:
                    RemoveResource(
                        FactionType.Moon,
                        ResourceType.NuclearFuel,
                        resourceLoss);

                    return Result(
                        FactionType.Moon,
                        "Mars Trade Protest",
                        "Logistics friction reduced fuel reserves.",
                        EventTone.Negative);

                case 4:
                    ChangeProduction(
                        FactionType.Moon,
                        ResourceType.RareMaterials,
                        productionChange);

                    return Result(
                        FactionType.Moon,
                        "Migration Toward Mars",
                        "New specialists improved extraction capacity.",
                        EventTone.Neutral);

                default:
                    ChangeProduction(
                        FactionType.Moon,
                        ResourceType.IndustrialMaterials,
                        productionChange);

                    return Result(
                        FactionType.Moon,
                        "Return-to-Earth Movement",
                        "Trade-oriented infrastructure expanded.",
                        EventTone.Neutral);
            }
        }

        private GameEventResult ResolveMarsEvent(int index)
        {
            switch (index)
            {
                case 0:
                    AddResource(
                        FactionType.Mars,
                        ResourceType.RareMaterials,
                        largeResourceGain);

                    return Result(
                        FactionType.Mars,
                        "Mining Breakthrough",
                        "New extraction methods increased rare-material reserves.",
                        EventTone.Positive);

                case 1:
                    ChangeProduction(
                        FactionType.Mars,
                        ResourceType.RareMaterials,
                        productionChange);

                    return Result(
                        FactionType.Mars,
                        "Resource Utilization Breakthrough",
                        "Mining efficiency permanently improved.",
                        EventTone.Positive);

                case 2:
                    RemoveResource(
                        FactionType.Mars,
                        ResourceType.LifeSupplies,
                        resourceLoss);

                    return Result(
                        FactionType.Mars,
                        "Population Supply Shortage",
                        "Life-support demand exceeded forecasts.",
                        EventTone.Negative);

                case 3:
                    ChangeProduction(
                        FactionType.Mars,
                        ResourceType.LifeSupplies,
                        -productionChange);

                    return Result(
                        FactionType.Mars,
                        "Overdevelopment",
                        "Environmental stress reduced supply production.",
                        EventTone.Negative);

                case 4:
                    AddResource(
                        FactionType.Mars,
                        ResourceType.IndustrialMaterials,
                        smallResourceGain);

                    return Result(
                        FactionType.Mars,
                        "Technology Exchange",
                        "A neutral exchange improved industrial reserves.",
                        EventTone.Neutral);

                default:
                    AddResource(
                        FactionType.Mars,
                        ResourceType.NuclearFuel,
                        smallResourceGain);

                    return Result(
                        FactionType.Mars,
                        "Resource Reassessment",
                        "Existing fuel reserves were reclassified.",
                        EventTone.Neutral);
            }
        }

        private void AddResource(
            FactionType faction,
            ResourceType resource,
            float amount)
        {
            ResourceManager.Instance.Add(
                faction,
                resource,
                Mathf.Max(0f, amount));
        }

        private void RemoveResource(
            FactionType faction,
            ResourceType resource,
            float amount)
        {
            float current =
                ResourceManager.Instance.Get(
                    faction,
                    resource);

            ResourceManager.Instance.Set(
                faction,
                resource,
                Mathf.Max(0f, current - amount));
        }

        private void ChangeProduction(
            FactionType faction,
            ResourceType resource,
            float delta)
        {
            float current =
                ResourceManager.Instance.GetProductionPerTurn(
                    faction,
                    resource);

            float next =
                Mathf.Max(
                    minimumProduction,
                    current + delta);

            ResourceManager.Instance.SetProductionPerTurn(
                faction,
                resource,
                next);
        }

        private GameEventResult Result(
            FactionType faction,
            string title,
            string description,
            EventTone tone)
        {
            return new GameEventResult
            {
                Faction = faction,
                Title = title,
                Description = description,
                Tone = tone,
                Turn = GameManager.Instance.CurrentState.CurrentTurn
            };
        }

        private void HandleEventPhase(int turnNumber)
        {
            RunEventPhase();
        }

        private bool CanRun()
        {
            return
                GameManager.Instance != null &&
                GameManager.Instance.CurrentState != null &&
                GameManager.Instance.CurrentState.IsInitialized &&
                ResourceManager.Instance != null;
        }

        private void TrySubscribe()
        {
            if (isSubscribed ||
                TurnManager.Instance == null)
            {
                return;
            }

            TurnManager.Instance.OnEventPhase +=
                HandleEventPhase;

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
                TurnManager.Instance.OnEventPhase -=
                    HandleEventPhase;
            }

            isSubscribed = false;
        }
    }

    public enum EventTone
    {
        Positive,
        Neutral,
        Negative
    }

    [Serializable]
    public class GameEventResult
    {
        public FactionType Faction;
        public string Title;
        public string Description;
        public EventTone Tone;
        public int Turn;
    }
}
