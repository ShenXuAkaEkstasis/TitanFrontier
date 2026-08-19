using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Applies GameConfig values to a newly created GameState.
    ///
    /// Responsibilities:
    /// - Set starting resources for Earth, Moon, and Mars
    /// - Set starting technology levels
    /// - Set base per-turn production
    /// - Apply difficulty multipliers to player/AI production
    ///
    /// This component listens to GameManager.OnGameStarted.
    /// </summary>
    public class GameInitializer : MonoBehaviour
    {
        public static GameInitializer Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private GameConfig gameConfig;

        public GameConfig Config => gameConfig;

        public event Action<GameState> OnGameStateInitialized;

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
        /// Allows setup code/tests to assign the config at runtime.
        /// </summary>
        public void SetConfig(GameConfig config)
        {
            gameConfig = config;
        }

        /// <summary>
        /// Applies all configured starting values to the supplied GameState.
        /// </summary>
        public bool Initialize(GameState state)
        {
            if (state == null)
            {
                Debug.LogError("GameInitializer received a null GameState.");
                return false;
            }

            if (gameConfig == null)
            {
                Debug.LogError(
                    "GameInitializer requires a GameConfig asset.");
                return false;
            }

            DifficultyConfig difficulty =
                gameConfig.GetDifficulty(state.Difficulty);

            for (int i = 0; i < state.Factions.Count; i++)
            {
                FactionState factionState = state.Factions[i];

                ApplyStartingResources(
                    factionState,
                    difficulty);

                ApplyStartingTechnology(factionState);

                ApplyBaseProduction(
                    factionState,
                    difficulty);
            }

            state.IsInitialized = true;

            OnGameStateInitialized?.Invoke(state);
            return true;
        }

        private void ApplyStartingResources(
            FactionState factionState,
            DifficultyConfig difficulty)
        {
            FactionStartingResources config =
                gameConfig.GetStartingResources(
                    factionState.Faction);

            if (config == null)
            {
                Debug.LogWarning(
                    $"No starting-resource config found for {factionState.Faction}.");
                return;
            }

            for (int i = 0; i < factionState.Resources.Count; i++)
            {
                ResourceAmount resource = factionState.Resources[i];
                resource.Amount = Mathf.Max(
                    0f,
                    config.Get(resource.Type));
            }
        }

        private void ApplyStartingTechnology(
            FactionState factionState)
        {
            FactionStartingTech config =
                gameConfig.GetStartingTech(
                    factionState.Faction);

            if (config == null)
            {
                Debug.LogWarning(
                    $"No starting-tech config found for {factionState.Faction}.");
                return;
            }

            for (int i = 0; i < factionState.Technologies.Count; i++)
            {
                TechLevelState tech =
                    factionState.Technologies[i];

                tech.Level = Mathf.Clamp(
                    config.Get(tech.Branch),
                    TechManager.MinTechLevel,
                    TechManager.MaxTechLevel);

                tech.Progress = 0f;
            }
        }

        private void ApplyBaseProduction(
            FactionState factionState,
            DifficultyConfig difficulty)
        {
            FactionProductionProfile profile =
                gameConfig.GetProductionProfile(
                    factionState.Faction);

            if (profile == null)
            {
                Debug.LogWarning(
                    $"No production profile found for {factionState.Faction}.");
                return;
            }

            float difficultyMultiplier =
                factionState.IsAIControlled
                    ? difficulty.AIProductionMultiplier
                    : difficulty.PlayerProductionMultiplier;

            float factionMultiplier = 1f;

            if (FactionManager.Instance != null)
            {
                FactionModifiers modifiers =
                    FactionManager.Instance.GetModifiers(
                        factionState.Faction);

                factionMultiplier =
                    modifiers.ProductionMultiplier;
            }

            for (int i = 0; i < factionState.Resources.Count; i++)
            {
                ResourceAmount resource = factionState.Resources[i];

                float specificFactionMultiplier =
                    GetResourceSpecificFactionMultiplier(
                        factionState.Faction,
                        resource.Type);

                resource.ProductionPerTurn =
                    Mathf.Max(
                        0f,
                        profile.Get(resource.Type)
                        * difficultyMultiplier
                        * factionMultiplier
                        * specificFactionMultiplier);
            }
        }

        /// <summary>
        /// Adds prototype identity without duplicating all balancing data.
        /// These values can later move into GameConfig.
        /// </summary>
        private float GetResourceSpecificFactionMultiplier(
            FactionType faction,
            ResourceType resource)
        {
            switch (faction)
            {
                case FactionType.Earth:
                    if (resource == ResourceType.IndustrialMaterials ||
                        resource == ResourceType.LifeSupplies)
                    {
                        return 1.20f;
                    }

                    if (resource == ResourceType.RareMaterials)
                    {
                        return 0.75f;
                    }

                    break;

                case FactionType.Moon:
                    if (resource == ResourceType.LifeSupplies ||
                        resource == ResourceType.BioSamples)
                    {
                        return 0.80f;
                    }

                    break;

                case FactionType.Mars:
                    if (resource == ResourceType.RareMaterials)
                    {
                        return 1.35f;
                    }

                    if (resource == ResourceType.LifeSupplies)
                    {
                        return 0.65f;
                    }

                    break;
            }

            return 1f;
        }

        private void HandleGameStarted(GameState state)
        {
            Initialize(state);
        }

        private void TrySubscribe()
        {
            if (isSubscribed || GameManager.Instance == null)
            {
                return;
            }

            GameManager.Instance.OnGameStarted += HandleGameStarted;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStarted -= HandleGameStarted;
            }

            isSubscribed = false;
        }
    }
}
