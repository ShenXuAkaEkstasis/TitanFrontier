using System;
using System.IO;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Minimal JSON persistence for the prototype.
    ///
    /// Saves the authoritative GameState to Application.persistentDataPath.
    /// Loading also repairs runtime-compatible fields introduced by newer
    /// prototype versions, including per-tier rocket inventories.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        [SerializeField]
        private string saveFileName =
            "titan_frontier_save.json";

        public event Action<string> OnGameSaved;
        public event Action<string> OnGameLoaded;
        public event Action<string> OnSaveFailed;
        public event Action<string> OnLoadFailed;

        private void Awake()
        {
            if (Instance != null &&
                Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public string GetSavePath()
        {
            return Path.Combine(
                Application.persistentDataPath,
                saveFileName);
        }

        public bool Save()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null)
            {
                return FailSave(
                    "No active game state.");
            }

            try
            {
                PrepareStateForSave(
                    GameManager.Instance.CurrentState);

                string json =
                    JsonUtility.ToJson(
                        GameManager.Instance.CurrentState,
                        true);

                File.WriteAllText(
                    GetSavePath(),
                    json);

                OnGameSaved?.Invoke(
                    GetSavePath());

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);

                return FailSave(
                    ex.Message);
            }
        }

        public bool Load()
        {
            string path =
                GetSavePath();

            if (!File.Exists(path))
            {
                return FailLoad(
                    "Save file does not exist.");
            }

            try
            {
                string json =
                    File.ReadAllText(path);

                if (string.IsNullOrWhiteSpace(json))
                {
                    return FailLoad(
                        "Save file is empty.");
                }

                GameState loaded =
                    JsonUtility.FromJson<GameState>(
                        json);

                if (loaded == null)
                {
                    return FailLoad(
                        "Save data could not be parsed.");
                }

                RepairLoadedState(loaded);

                if (GameManager.Instance == null)
                {
                    return FailLoad(
                        "GameManager is unavailable.");
                }

                if (!GameManager.Instance.LoadState(
                        loaded))
                {
                    return FailLoad(
                        "GameManager rejected loaded state.");
                }

                if (RocketManager.Instance != null)
                {
                    RocketManager.Instance
                        .RepairAllInventories();
                }

                OnGameLoaded?.Invoke(path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);

                return FailLoad(
                    ex.Message);
            }
        }

        public bool HasSave()
        {
            return File.Exists(
                GetSavePath());
        }

        public bool DeleteSave()
        {
            string path =
                GetSavePath();

            if (!File.Exists(path))
            {
                return true;
            }

            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return false;
            }
        }

        /// <summary>
        /// Synchronizes derived fields before serialization.
        /// </summary>
        private void PrepareStateForSave(
            GameState state)
        {
            if (state.Factions == null)
            {
                return;
            }

            for (int i = 0;
                 i < state.Factions.Count;
                 i++)
            {
                FactionState faction =
                    state.Factions[i];

                if (faction == null)
                {
                    continue;
                }

                faction.EnsureRocketInventory();
                faction.SyncAvailableRocketTotal();
            }
        }

        /// <summary>
        /// Repairs fields that may be absent in older prototype saves.
        /// </summary>
        private void RepairLoadedState(
            GameState state)
        {
            if (state.Factions == null)
            {
                state.Factions =
                    new System.Collections.Generic.List<FactionState>();
            }

            if (state.Missions == null)
            {
                state.Missions =
                    new System.Collections.Generic.List<MissionState>();
            }

            for (int i = 0;
                 i < state.Factions.Count;
                 i++)
            {
                FactionState faction =
                    state.Factions[i];

                if (faction == null)
                {
                    continue;
                }

                if (faction.Resources == null)
                {
                    faction.Resources =
                        new System.Collections.Generic.List<ResourceAmount>();
                }

                if (faction.Technologies == null)
                {
                    faction.Technologies =
                        new System.Collections.Generic.List<TechLevelState>();
                }

                if (faction.Buildings == null)
                {
                    faction.Buildings =
                        new System.Collections.Generic.List<BuildingState>();
                }

                faction.EnsureRocketInventory();
                faction.SyncAvailableRocketTotal();
            }

            state.IsInitialized = true;
        }

        private bool FailSave(
            string message)
        {
            Debug.LogWarning(
                $"Save failed: {message}");

            OnSaveFailed?.Invoke(
                message);

            return false;
        }

        private bool FailLoad(
            string message)
        {
            Debug.LogWarning(
                $"Load failed: {message}");

            OnLoadFailed?.Invoke(
                message);

            return false;
        }
    }
}
