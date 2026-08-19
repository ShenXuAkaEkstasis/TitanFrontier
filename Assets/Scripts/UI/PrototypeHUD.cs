using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Temporary IMGUI prototype interface.
    ///
    /// Provides:
    /// - New game setup
    /// - Turn controls
    /// - Resources / technology / faction status
    /// - Build / research / production / trade
    /// - Rocket manufacturing
    /// - Europa side mission
    /// - Titan two-stage mission
    /// - Recent random event display
    /// - Save / load controls
    /// </summary>
    public class PrototypeHUD : MonoBehaviour
    {
        private static bool created;

        private FactionType selectedFaction = FactionType.Earth;
        private DifficultyType selectedDifficulty = DifficultyType.Beginner;

        private TechBranch selectedTech = TechBranch.Infrastructure;
        private ResourceType selectedProductionResource =
            ResourceType.IndustrialMaterials;

        private FactionType tradePartner = FactionType.Moon;
        private ResourceType tradeRequestedResource =
            ResourceType.RareMaterials;
        private ResourceType tradePaymentResource =
            ResourceType.IndustrialMaterials;
        private float tradeAmount = 20f;

        private Vector2 scrollPosition;
        private string statusMessage = "Ready.";
        private string latestEventMessage = "No events yet.";

        private GUIStyle titleStyle;
        private GUIStyle headerStyle;
        private GUIStyle normalStyle;
        private GUIStyle smallStyle;
        private GUIStyle boxStyle;

        private bool eventSubscribed;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (created)
            {
                return;
            }

            created = true;

            GameObject existing =
                GameObject.Find("TitanFrontier_PrototypeHUD");

            if (existing != null)
            {
                if (existing.GetComponent<PrototypeHUD>() == null)
                {
                    existing.AddComponent<PrototypeHUD>();
                }

                return;
            }

            GameObject hudObject =
                new GameObject("TitanFrontier_PrototypeHUD");

            DontDestroyOnLoad(hudObject);
            hudObject.AddComponent<PrototypeHUD>();
        }

        private void OnEnable()
        {
            TrySubscribeToEvents();
        }

        private void Start()
        {
            TrySubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void OnGUI()
        {
            InitializeStyles();
            TrySubscribeToEvents();

            GameState state =
                GameManager.Instance != null
                    ? GameManager.Instance.CurrentState
                    : null;

            if (state == null)
            {
                DrawStartScreen();
                return;
            }

            DrawGameScreen(state);
        }

        private void DrawStartScreen()
        {
            GUILayout.BeginArea(
                new Rect(20, 20, 580, 700),
                boxStyle);

            GUILayout.Label(
                "TITAN FRONTIER — PROTOTYPE",
                titleStyle);

            GUILayout.Space(10);

            GUILayout.Label(
                "Select Faction",
                headerStyle);

            GUILayout.BeginHorizontal();
            DrawFactionButton(FactionType.Earth);
            DrawFactionButton(FactionType.Moon);
            DrawFactionButton(FactionType.Mars);
            GUILayout.EndHorizontal();

            GUILayout.Space(14);

            GUILayout.Label(
                "Select Difficulty",
                headerStyle);

            GUILayout.BeginHorizontal();
            DrawDifficultyButton(DifficultyType.Beginner);
            DrawDifficultyButton(DifficultyType.Realistic);
            DrawDifficultyButton(DifficultyType.Alien);
            GUILayout.EndHorizontal();

            GUILayout.Space(20);

            GUILayout.Label(
                $"Faction: {selectedFaction}",
                normalStyle);

            GUILayout.Label(
                $"Difficulty: {selectedDifficulty}",
                normalStyle);

            GUILayout.Space(15);

            bool canStart =
                GameManager.Instance != null &&
                GameInitializer.Instance != null &&
                GameInitializer.Instance.Config != null;

            GUI.enabled = canStart;

            if (GUILayout.Button(
                    "START NEW GAME",
                    GUILayout.Height(45)))
            {
                GameManager.Instance.StartNewGame(
                    selectedFaction,
                    selectedDifficulty);

                UpdateTradePartnerForPlayer(
                    selectedFaction);

                latestEventMessage =
                    "No events yet.";

                statusMessage =
                    $"Started {selectedFaction} / {selectedDifficulty}.";
            }

            GUI.enabled = true;

            GUILayout.Space(8);

            DrawLoadButtonOnStart();

            if (!canStart)
            {
                GUILayout.Space(8);

                GUILayout.Label(
                    "GameConfig.asset not found. Create it from: " +
                    "Titan Frontier -> Create Default Game Config",
                    smallStyle);
            }

            GUILayout.Space(12);

            GUILayout.Label(
                statusMessage,
                smallStyle);

            GUILayout.EndArea();
        }

        private void DrawLoadButtonOnStart()
        {
            if (SaveSystem.Instance == null ||
                !SaveSystem.Instance.HasSave())
            {
                return;
            }

            if (GUILayout.Button(
                    "LOAD SAVED GAME",
                    GUILayout.Height(36)))
            {
                bool ok =
                    SaveSystem.Instance.Load();

                if (ok &&
                    GameManager.Instance.CurrentState != null)
                {
                    GameState state =
                        GameManager.Instance.CurrentState;

                    selectedFaction =
                        state.PlayerFaction;

                    selectedDifficulty =
                        state.Difficulty;

                    UpdateTradePartnerForPlayer(
                        state.PlayerFaction);

                    statusMessage =
                        $"Loaded Turn {state.CurrentTurn}.";
                }
                else
                {
                    statusMessage =
                        "Load failed.";
                }
            }
        }

        private void DrawGameScreen(GameState state)
        {
            GUILayout.BeginArea(
                new Rect(
                    15,
                    15,
                    820,
                    Screen.height - 30),
                boxStyle);

            GUILayout.Label(
                "TITAN FRONTIER",
                titleStyle);

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                $"Turn {state.CurrentTurn}",
                headerStyle);

            GUILayout.FlexibleSpace();

            GUILayout.Label(
                $"{state.PlayerFaction} | {state.Difficulty}",
                headerStyle);

            GUILayout.EndHorizontal();

            GUILayout.Label(
                $"Game Status: {state.Result}",
                normalStyle);

            GUILayout.Space(8);

            DrawTurnControls(state);

            GUILayout.Space(8);

            DrawSaveControls();

            GUILayout.Space(8);

            DrawLatestEvent();

            scrollPosition =
                GUILayout.BeginScrollView(
                    scrollPosition);

            FactionState player =
                state.GetFaction(
                    state.PlayerFaction);

            if (player != null)
            {
                GUILayout.Space(10);

                DrawFactionPanel(
                    player,
                    true);

                if (CanShowPlayerActions())
                {
                    GUILayout.Space(12);
                    DrawPlayerActions(state);
                }
            }

            GUILayout.Space(12);

            GUILayout.Label(
                "Other Factions",
                headerStyle);

            for (int i = 0;
                 i < state.Factions.Count;
                 i++)
            {
                FactionState faction =
                    state.Factions[i];

                if (faction.Faction ==
                    state.PlayerFaction)
                {
                    continue;
                }

                DrawFactionPanel(
                    faction,
                    false);

                GUILayout.Space(8);
            }

            GUILayout.Space(12);

            DrawMissionPanel(state);

            GUILayout.Space(12);

            GUILayout.Label(
                $"Status: {statusMessage}",
                smallStyle);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawPlayerActions(
            GameState state)
        {
            PlayerActionController controller =
                PlayerActionController.Instance;

            if (controller == null)
            {
                GUILayout.Label(
                    "PlayerActionController unavailable.",
                    smallStyle);

                return;
            }

            GUILayout.BeginVertical(
                GUI.skin.box);

            GUILayout.Label(
                "PLAYER ACTIONS",
                headerStyle);

            GUILayout.Space(5);

            DrawBuildAction(controller);

            GUILayout.Space(8);

            DrawResearchAction(controller);

            GUILayout.Space(8);

            DrawProductionAction(controller);

            GUILayout.Space(8);

            DrawTradeAction(
                controller,
                state);

            GUILayout.Space(8);

            DrawRocketActions(
                controller);

            GUILayout.Space(8);

            DrawEuropaAction(
                state);

            GUILayout.Space(8);

            DrawTitanActions(
                controller,
                state);

            GUILayout.EndVertical();
        }

        private void DrawBuildAction(
            PlayerActionController controller)
        {
            GUILayout.Label(
                "Build",
                normalStyle);

            if (GUILayout.Button(
                    "BUILD / UPGRADE PRIMARY FACILITY",
                    GUILayout.Height(30)))
            {
                bool ok =
                    controller.TryBuild();

                statusMessage =
                    ok
                        ? "Construction action completed."
                        : "Construction failed.";
            }
        }

        private void DrawResearchAction(
            PlayerActionController controller)
        {
            GUILayout.Label(
                "Research",
                normalStyle);

            GUILayout.BeginHorizontal();

            foreach (TechBranch branch in
                     Enum.GetValues(typeof(TechBranch)))
            {
                string label =
                    selectedTech == branch
                        ? $"[{branch}]"
                        : branch.ToString();

                if (GUILayout.Button(
                        label,
                        GUILayout.Height(28)))
                {
                    selectedTech = branch;
                }
            }

            GUILayout.EndHorizontal();

            if (GUILayout.Button(
                    $"UPGRADE {selectedTech}",
                    GUILayout.Height(30)))
            {
                bool ok =
                    controller.TryResearch(
                        selectedTech);

                statusMessage =
                    ok
                        ? $"{selectedTech} upgraded."
                        : $"{selectedTech} upgrade failed.";
            }
        }

        private void DrawProductionAction(
            PlayerActionController controller)
        {
            GUILayout.Label(
                "Production / Mining",
                normalStyle);

            GUILayout.BeginHorizontal();

            foreach (ResourceType resource in
                     Enum.GetValues(typeof(ResourceType)))
            {
                string label =
                    selectedProductionResource == resource
                        ? $"[{ShortResourceName(resource)}]"
                        : ShortResourceName(resource);

                if (GUILayout.Button(
                        label,
                        GUILayout.Height(26)))
                {
                    selectedProductionResource =
                        resource;
                }
            }

            GUILayout.EndHorizontal();

            if (GUILayout.Button(
                    $"IMPROVE {selectedProductionResource} PRODUCTION",
                    GUILayout.Height(30)))
            {
                bool ok =
                    controller.TryImproveProduction(
                        selectedProductionResource);

                statusMessage =
                    ok
                        ? $"{selectedProductionResource} production increased."
                        : "Production upgrade failed.";
            }
        }

        private void DrawTradeAction(
            PlayerActionController controller,
            GameState state)
        {
            GUILayout.Label(
                "Trade",
                normalStyle);

            FactionType player =
                state.PlayerFaction;

            if (player == FactionType.Earth ||
                player == FactionType.Mars)
            {
                tradePartner =
                    FactionType.Moon;
            }
            else
            {
                GUILayout.BeginHorizontal();

                if (GUILayout.Button(
                        tradePartner ==
                        FactionType.Earth
                            ? "[Earth]"
                            : "Earth"))
                {
                    tradePartner =
                        FactionType.Earth;
                }

                if (GUILayout.Button(
                        tradePartner ==
                        FactionType.Mars
                            ? "[Mars]"
                            : "Mars"))
                {
                    tradePartner =
                        FactionType.Mars;
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.Label(
                $"Partner: {tradePartner}",
                smallStyle);

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Want:",
                GUILayout.Width(55));

            tradeRequestedResource =
                DrawResourceSelector(
                    tradeRequestedResource);

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Pay:",
                GUILayout.Width(55));

            tradePaymentResource =
                DrawResourceSelector(
                    tradePaymentResource);

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                $"Amount: {tradeAmount:0}",
                GUILayout.Width(110));

            tradeAmount =
                GUILayout.HorizontalSlider(
                    tradeAmount,
                    5f,
                    100f,
                    GUILayout.Width(220));

            GUILayout.EndHorizontal();

            if (GUILayout.Button(
                    "REQUEST TRADE",
                    GUILayout.Height(30)))
            {
                bool ok =
                    controller.TryTrade(
                        tradePartner,
                        tradeRequestedResource,
                        tradePaymentResource,
                        tradeAmount);

                statusMessage =
                    ok
                        ? "Trade completed."
                        : "Trade failed or was unaffordable.";
            }
        }

        private void DrawRocketActions(
            PlayerActionController controller)
        {
            GUILayout.Label(
                "Rocket Manufacturing",
                normalStyle);

            GUILayout.BeginHorizontal();

            foreach (RocketTier tier in
                     Enum.GetValues(typeof(RocketTier)))
            {
                int count =
                    RocketManager.Instance != null
                        ? RocketManager.Instance.GetAvailable(
                            GameManager.Instance.CurrentState.PlayerFaction,
                            tier)
                        : 0;

                if (GUILayout.Button(
                        $"BUILD {tier}\nOwned: {count}",
                        GUILayout.Height(45)))
                {
                    bool ok =
                        controller.TryManufactureRocket(
                            tier);

                    statusMessage =
                        ok
                            ? $"{tier} rocket manufactured."
                            : $"{tier} rocket manufacture failed.";
                }
            }

            GUILayout.EndHorizontal();
        }

        private void DrawEuropaAction(
            GameState state)
        {
            GUILayout.Label(
                "Europa Research Mission",
                normalStyle);

            if (EuropaMissionManager.Instance == null)
            {
                GUILayout.Label(
                    "EuropaMissionManager unavailable.",
                    smallStyle);

                return;
            }

            FactionType player =
                state.PlayerFaction;

            bool unlocked =
                EuropaMissionManager.Instance.IsEuropaUnlocked(
                    player);

            bool active =
                EuropaMissionManager.Instance.HasActiveEuropaMission(
                    player);

            bool completed =
                EuropaMissionManager.Instance.HasCompletedEuropaMission(
                    player);

            GUILayout.Label(
                $"Unlocked: {unlocked} | Active: {active} | Completed: {completed}",
                smallStyle);

            GUI.enabled =
                unlocked &&
                !active &&
                !completed;

            if (GUILayout.Button(
                    "LAUNCH EUROPA MISSION",
                    GUILayout.Height(34)))
            {
                bool ok =
                    EuropaMissionManager.Instance.TryLaunchEuropaMission(
                        player);

                statusMessage =
                    ok
                        ? "Europa mission launched."
                        : "Europa mission launch failed.";
            }

            GUI.enabled = true;
        }

        private void DrawTitanActions(
            PlayerActionController controller,
            GameState state)
        {
            GUILayout.Label(
                "Titan Program",
                normalStyle);

            FactionType player =
                state.PlayerFaction;

            bool unlocked =
                TitanMissionManager.Instance != null &&
                TitanMissionManager.Instance.IsTitanUnlocked(
                    player);

            bool stageOne =
                TitanMissionManager.Instance != null &&
                TitanMissionManager.Instance.HasCompletedStageOne(
                    player);

            bool stageTwo =
                TitanMissionManager.Instance != null &&
                TitanMissionManager.Instance.HasCompletedStageTwo(
                    player);

            GUILayout.Label(
                $"Unlocked: {unlocked} | Stage 1: {stageOne} | Stage 2: {stageTwo}",
                smallStyle);

            GUILayout.BeginHorizontal();

            GUI.enabled =
                unlocked &&
                !stageOne &&
                !stageTwo;

            if (GUILayout.Button(
                    "LAUNCH TITAN STAGE 1",
                    GUILayout.Height(35)))
            {
                bool ok =
                    controller.TryLaunchTitanStageOne();

                statusMessage =
                    ok
                        ? "Titan Stage 1 launched."
                        : "Titan Stage 1 launch failed.";
            }

            GUI.enabled =
                stageOne &&
                !stageTwo;

            if (GUILayout.Button(
                    "LAUNCH TITAN STAGE 2",
                    GUILayout.Height(35)))
            {
                bool ok =
                    controller.TryLaunchTitanStageTwo();

                statusMessage =
                    ok
                        ? "Titan Stage 2 launched."
                        : "Titan Stage 2 launch failed.";
            }

            GUI.enabled = true;

            GUILayout.EndHorizontal();
        }

        private void DrawLatestEvent()
        {
            GUILayout.BeginVertical(
                GUI.skin.box);

            GUILayout.Label(
                "LATEST EVENT",
                headerStyle);

            GUILayout.Label(
                latestEventMessage,
                smallStyle);

            GUILayout.EndVertical();
        }

        private void DrawSaveControls()
        {
            if (SaveSystem.Instance == null)
            {
                return;
            }

            bool idle =
                TurnManager.Instance == null ||
                !TurnManager.Instance.IsTurnRunning;

            GUILayout.BeginHorizontal();

            GUI.enabled = idle;

            if (GUILayout.Button(
                    "SAVE",
                    GUILayout.Width(100),
                    GUILayout.Height(28)))
            {
                bool ok =
                    SaveSystem.Instance.Save();

                statusMessage =
                    ok
                        ? "Game saved."
                        : "Save failed.";
            }

            GUI.enabled =
                idle &&
                SaveSystem.Instance.HasSave();

            if (GUILayout.Button(
                    "LOAD",
                    GUILayout.Width(100),
                    GUILayout.Height(28)))
            {
                bool ok =
                    SaveSystem.Instance.Load();

                statusMessage =
                    ok
                        ? $"Loaded Turn {GameManager.Instance.CurrentState.CurrentTurn}."
                        : "Load failed.";
            }

            GUI.enabled = true;

            GUILayout.EndHorizontal();
        }

        private ResourceType DrawResourceSelector(
            ResourceType selected)
        {
            GUILayout.BeginHorizontal();

            foreach (ResourceType resource in
                     Enum.GetValues(typeof(ResourceType)))
            {
                string label =
                    selected == resource
                        ? $"[{ShortResourceName(resource)}]"
                        : ShortResourceName(resource);

                if (GUILayout.Button(
                        label,
                        GUILayout.Height(24)))
                {
                    selected = resource;
                }
            }

            GUILayout.EndHorizontal();

            return selected;
        }

        private void DrawTurnControls(
            GameState state)
        {
            if (state.Result !=
                GameResult.InProgress)
            {
                GUILayout.Label(
                    state.Result == GameResult.Victory
                        ? "VICTORY — Titan colony established."
                        : "DEFEAT — Another faction reached Titan first.",
                    headerStyle);

                return;
            }

            TurnManager turnManager =
                TurnManager.Instance;

            if (turnManager == null)
            {
                return;
            }

            GUILayout.BeginHorizontal();

            if (!turnManager.IsTurnRunning)
            {
                if (GUILayout.Button(
                        "START TURN",
                        GUILayout.Width(150),
                        GUILayout.Height(34)))
                {
                    turnManager.StartTurn();

                    statusMessage =
                        $"Turn {state.CurrentTurn} started.";
                }
            }
            else if (turnManager.CurrentPhase ==
                     TurnManager.TurnPhase.PlayerAction)
            {
                if (GUILayout.Button(
                        "END PLAYER ACTIONS",
                        GUILayout.Width(190),
                        GUILayout.Height(34)))
                {
                    turnManager.EndPlayerActions();

                    statusMessage =
                        $"Turn completed. Now Turn {state.CurrentTurn}.";
                }
            }

            GUILayout.Space(10);

            GUILayout.Label(
                $"Phase: {turnManager.CurrentPhase}",
                normalStyle);

            GUILayout.EndHorizontal();
        }

        private bool CanShowPlayerActions()
        {
            return
                TurnManager.Instance != null &&
                TurnManager.Instance.IsTurnRunning &&
                TurnManager.Instance.CurrentPhase ==
                    TurnManager.TurnPhase.PlayerAction &&
                GameManager.Instance.CurrentState.Result ==
                    GameResult.InProgress;
        }

        private void DrawFactionPanel(
            FactionState faction,
            bool isPlayer)
        {
            GUILayout.BeginVertical(
                GUI.skin.box);

            string role =
                FactionManager.Instance != null
                    ? FactionManager.Instance.GetFactionRole(
                        faction.Faction)
                    : string.Empty;

            GUILayout.Label(
                isPlayer
                    ? $"{faction.Faction} — PLAYER"
                    : $"{faction.Faction} — AI",
                headerStyle);

            GUILayout.Label(
                role,
                smallStyle);

            GUILayout.Label(
                "Resources",
                normalStyle);

            for (int i = 0;
                 i < faction.Resources.Count;
                 i++)
            {
                ResourceAmount resource =
                    faction.Resources[i];

                GUILayout.Label(
                    $"{resource.Type}: " +
                    $"{resource.Amount:0.0} " +
                    $"(+{resource.ProductionPerTurn:0.0}/turn)",
                    smallStyle);
            }

            GUILayout.Space(5);

            GUILayout.Label(
                "Technology",
                normalStyle);

            for (int i = 0;
                 i < faction.Technologies.Count;
                 i++)
            {
                TechLevelState tech =
                    faction.Technologies[i];

                GUILayout.Label(
                    $"{tech.Branch}: Lv.{tech.Level}",
                    smallStyle);
            }

            GUILayout.Label(
                $"Rockets: {faction.AvailableRockets}",
                smallStyle);

            GUILayout.Label(
                $"Buildings: {GetBuildingCount(faction)}",
                smallStyle);

            GUILayout.EndVertical();
        }

        private void DrawMissionPanel(
            GameState state)
        {
            GUILayout.Label(
                "Missions",
                headerStyle);

            int count = 0;

            for (int i = 0;
                 i < state.Missions.Count;
                 i++)
            {
                MissionState mission =
                    state.Missions[i];

                count++;

                string missionType =
                    mission.IsTitanPhaseOne
                        ? "Titan Stage 1"
                        : mission.IsTitanPhaseTwo
                            ? "Titan Stage 2"
                            : mission.Destination.ToString();

                GUILayout.Label(
                    $"{mission.Owner} → {missionType} | " +
                    $"{mission.Status} | " +
                    $"{mission.RemainingTurns}/{mission.TotalTravelTurns}",
                    smallStyle);
            }

            if (count == 0)
            {
                GUILayout.Label(
                    "No missions.",
                    smallStyle);
            }
        }

        private int GetBuildingCount(
            FactionState faction)
        {
            int total = 0;

            for (int i = 0;
                 i < faction.Buildings.Count;
                 i++)
            {
                total +=
                    faction.Buildings[i].Quantity;
            }

            return total;
        }

        private void DrawFactionButton(
            FactionType faction)
        {
            string label =
                selectedFaction == faction
                    ? $"[{faction}]"
                    : faction.ToString();

            if (GUILayout.Button(
                    label,
                    GUILayout.Width(165),
                    GUILayout.Height(34)))
            {
                selectedFaction = faction;
            }
        }

        private void DrawDifficultyButton(
            DifficultyType difficulty)
        {
            string label =
                selectedDifficulty == difficulty
                    ? $"[{difficulty}]"
                    : difficulty.ToString();

            if (GUILayout.Button(
                    label,
                    GUILayout.Width(165),
                    GUILayout.Height(34)))
            {
                selectedDifficulty =
                    difficulty;
            }
        }

        private void UpdateTradePartnerForPlayer(
            FactionType faction)
        {
            tradePartner =
                faction == FactionType.Moon
                    ? FactionType.Earth
                    : FactionType.Moon;
        }

        private string ShortResourceName(
            ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.LifeSupplies:
                    return "Life";

                case ResourceType.NuclearFuel:
                    return "Fuel";

                case ResourceType.BioSamples:
                    return "Bio";

                case ResourceType.IndustrialMaterials:
                    return "Industry";

                case ResourceType.RareMaterials:
                    return "Rare";

                default:
                    return resource.ToString();
            }
        }

        private void HandleEventTriggered(
            GameEventResult result)
        {
            if (result == null)
            {
                return;
            }

            latestEventMessage =
                $"Turn {result.Turn} — {result.Faction}: " +
                $"{result.Title} [{result.Tone}] — " +
                result.Description;
        }

        private void TrySubscribeToEvents()
        {
            if (eventSubscribed ||
                EventManager.Instance == null)
            {
                return;
            }

            EventManager.Instance.OnEventTriggered +=
                HandleEventTriggered;

            eventSubscribed = true;
        }

        private void UnsubscribeFromEvents()
        {
            if (!eventSubscribed)
            {
                return;
            }

            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventTriggered -=
                    HandleEventTriggered;
            }

            eventSubscribed = false;
        }

        private void InitializeStyles()
        {
            if (titleStyle != null)
            {
                return;
            }

            titleStyle =
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold
                };

            headerStyle =
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold
                };

            normalStyle =
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14
                };

            smallStyle =
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    wordWrap = true
                };

            boxStyle =
                new GUIStyle(GUI.skin.box)
                {
                    padding =
                        new RectOffset(
                            14,
                            14,
                            14,
                            14)
                };
        }

        public static void ResetCreatedFlag()
        {
            created = false;
        }
    }
}
