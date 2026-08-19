using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Creates all prototype runtime systems automatically.
    ///
    /// Expected config:
    /// Assets/Resources/GameConfig.asset
    /// </summary>
    public class PrototypeBootstrap : MonoBehaviour
    {
        private const string RootObjectName =
            "TitanFrontier_Runtime";

        private const string ResourcesConfigName =
            "GameConfig";

        private static bool bootstrapped;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
            if (bootstrapped)
            {
                return;
            }

            bootstrapped = true;

            GameObject existing =
                GameObject.Find(RootObjectName);

            GameObject root =
                existing != null
                    ? existing
                    : new GameObject(RootObjectName);

            Object.DontDestroyOnLoad(root);

            // Core lifecycle
            EnsureComponent<GameManager>(root);
            EnsureComponent<TurnManager>(root);
            EnsureComponent<GameInitializer>(root);

            // Economy
            EnsureComponent<ResourceManager>(root);
            EnsureComponent<ProductionSystem>(root);
            EnsureComponent<ConsumptionSystem>(root);
            EnsureComponent<FactionManager>(root);
            EnsureComponent<TechManager>(root);
            EnsureComponent<BuildingManager>(root);

            // Trade
            EnsureComponent<PriceCalculator>(root);
            EnsureComponent<TradeManager>(root);

            // Transport and missions
            EnsureComponent<RocketManager>(root);
            EnsureComponent<TransportManager>(root);
            EnsureComponent<EuropaMissionManager>(root);
            EnsureComponent<TitanMissionManager>(root);

            // Events
            EnsureComponent<EventManager>(root);

            // AI
            EnsureComponent<AIManager>(root);
            EnsureComponent<AIActionExecutor>(root);
            EnsureComponent<AIExpansionController>(root);

            // Player interaction
            EnsureComponent<PlayerActionController>(root);

            // Persistence
            EnsureComponent<SaveSystem>(root);

            ApplyGameConfig(root);
        }

        private static void ApplyGameConfig(GameObject root)
        {
            GameInitializer initializer =
                root.GetComponent<GameInitializer>();

            if (initializer == null)
            {
                Debug.LogError(
                    "PrototypeBootstrap could not find GameInitializer.");

                return;
            }

            GameConfig config =
                Resources.Load<GameConfig>(
                    ResourcesConfigName);

            if (config != null)
            {
                initializer.SetConfig(config);
                return;
            }

            Debug.LogWarning(
                "GameConfig.asset not found. " +
                "Use Titan Frontier -> Create Default Game Config.");
        }

        public static T EnsureComponent<T>(GameObject target)
            where T : Component
        {
            T component =
                target.GetComponent<T>();

            if (component == null)
            {
                component =
                    target.AddComponent<T>();
            }

            return component;
        }

        public static void ResetBootstrapFlag()
        {
            bootstrapped = false;
        }
    }
}
