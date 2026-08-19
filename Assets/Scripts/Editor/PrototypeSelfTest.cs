#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TitanFrontier.Core.EditorTools
{
    /// <summary>
    /// Simple compile-safe prototype sanity check.
    /// Does not require NUnit or Unity Test Framework configuration.
    ///
    /// Menu:
    /// Titan Frontier -> Run Prototype Sanity Check
    /// </summary>
    public static class PrototypeSelfTest
    {
        [MenuItem("Titan Frontier/Run Prototype Sanity Check")]
        public static void Run()
        {
            int failures = 0;

            GameState state =
                new GameState();

            if (state.CurrentTurn != 1)
            {
                failures++;
                Debug.LogError(
                    "FAIL: GameState default turn should be 1.");
            }

            FactionState earth =
                new FactionState
                {
                    Faction = FactionType.Earth
                };

            earth.Resources.Add(
                new ResourceAmount
                {
                    Type =
                        ResourceType.IndustrialMaterials,
                    Amount = 100f
                });

            ResourceAmount industrial =
                earth.GetResource(
                    ResourceType.IndustrialMaterials);

            if (industrial == null ||
                industrial.Amount != 100f)
            {
                failures++;
                Debug.LogError(
                    "FAIL: Faction resource lookup.");
            }

            earth.Technologies.Add(
                new TechLevelState
                {
                    Branch =
                        TechBranch.DeepSpace,
                    Level = 3
                });

            TechLevelState deepSpace =
                earth.GetTechnology(
                    TechBranch.DeepSpace);

            if (deepSpace == null ||
                deepSpace.Level != 3)
            {
                failures++;
                Debug.LogError(
                    "FAIL: Technology lookup.");
            }

            if (failures == 0)
            {
                Debug.Log(
                    "Titan Frontier sanity check PASSED.");
            }
            else
            {
                Debug.LogError(
                    $"Titan Frontier sanity check FAILED: {failures} issue(s).");
            }
        }
    }
}
#endif
