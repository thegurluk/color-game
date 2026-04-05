using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Configs;
using Game.Utils;

namespace Game.Systems
{
    /// <summary>
    /// Manages color spawning with demand-based weighted algorithm
    /// Implements anti-frustration rules
    /// </summary>
    public class SpawnManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private WizardConfig wizardConfig;

        // Anti-frustration tracking
        private List<BlockColor> spawnHistory = new List<BlockColor>();
        private Dictionary<BlockColor, int> turnsSinceLastSeen = new Dictionary<BlockColor, int>
        {
            { BlockColor.Red, 0 },
            { BlockColor.Blue, 0 },
            { BlockColor.Yellow, 0 },
            { BlockColor.Green, 0 }
        };

        private bool isWizardActive = false;

        private void OnEnable()
        {
            GameEvents.OnWizardSpawned += OnWizardSpawned;
            GameEvents.OnWizardDefeated += OnWizardDefeated;
            GameEvents.OnWizardFailed += OnWizardFailed;
        }

        private void OnDisable()
        {
            GameEvents.OnWizardSpawned -= OnWizardSpawned;
            GameEvents.OnWizardDefeated -= OnWizardDefeated;
            GameEvents.OnWizardFailed -= OnWizardFailed;
        }

        private void OnWizardSpawned()
        {
            isWizardActive = true;
        }

        private void OnWizardDefeated(int reward)
        {
            isWizardActive = false;
        }

        private void OnWizardFailed()
        {
            isWizardActive = false;
        }

        /// <summary>
        /// Spawns next color using demand-based weighted algorithm
        /// </summary>
        public BlockColor SpawnNextColor()
        {
            BlockColor color;

            // Check anti-frustration rules
            color = CheckAntiFrustrationRules();
            if (color != BlockColor.None)
            {
                RecordSpawn(color);
                return color;
            }

            // Normal weighted spawn
            color = SpawnWeightedColor();
            RecordSpawn(color);
            return color;
        }

        /// <summary>
        /// Weighted color spawn based on remaining hit
        /// </summary>
        private BlockColor SpawnWeightedColor()
        {
            // Safety check
            if (gridManager == null)
            {
                Debug.LogWarning("GridManager is null in SpawnManager!");
                return GetRandomColor();
            }

            List<BlockColor> availableColors = new List<BlockColor>();
            List<float> weights = new List<float>();

            if (isWizardActive && wizardConfig != null)
            {
                // Wizard active: adjust weights
                var (normalHit, wizardHit) = gridManager.GetSeparatedRemainingHit();

                foreach (BlockColor color in GetAllGameColors())
                {
                    if (!gridManager.HasColorOnBoard(color))
                        continue;

                    float normal = normalHit[color];
                    float wizard = wizardHit[color];

                    float weight = (normal * wizardConfig.NormalHitWeightMultiplier) +
                                   (wizard * wizardConfig.WizardHitWeightMultiplier) +
                                   (gameConfig != null ? gameConfig.BaseWeightAddition : 2f);

                    availableColors.Add(color);
                    weights.Add(weight);
                }
            }
            else
            {
                // Normal spawn
                var remainingHit = gridManager.GetRemainingHitPerColor();

                foreach (BlockColor color in GetAllGameColors())
                {
                    if (!gridManager.HasColorOnBoard(color))
                        continue;

                    float baseWeight = gameConfig != null ? gameConfig.BaseWeightAddition : 2f;
                    float weight = remainingHit[color] + baseWeight;
                    availableColors.Add(color);
                    weights.Add(weight);
                }
            }

            // Fallback if no colors available
            if (availableColors.Count == 0)
            {
                Debug.LogWarning("No colors available on board!");
                return GetRandomColor();
            }

            return WeightedRandom.Pick(availableColors, weights);
        }

        /// <summary>
        /// Returns a random color (fallback)
        /// </summary>
        private BlockColor GetRandomColor()
        {
            BlockColor[] colors = GetAllGameColors();
            return colors[Random.Range(0, colors.Length)];
        }

        /// <summary>
        /// Checks anti-frustration rules and forces colors if needed
        /// </summary>
        private BlockColor CheckAntiFrustrationRules()
        {
            if (gameConfig == null) return BlockColor.None;

            // Rule 1: Max same color in a row
            if (spawnHistory.Count >= gameConfig.MaxSameColorInRow)
            {
                BlockColor lastColor = spawnHistory[spawnHistory.Count - 1];
                int consecutiveCount = 1;

                for (int i = spawnHistory.Count - 2; i >= 0; i--)
                {
                    if (spawnHistory[i] == lastColor)
                        consecutiveCount++;
                    else
                        break;
                }

                if (consecutiveCount >= gameConfig.MaxSameColorInRow)
                {
                    // Force different color
                    return GetDifferentColor(lastColor);
                }
            }

            // Rule 2: Force color that hasn't appeared in N turns
            foreach (var kvp in turnsSinceLastSeen)
            {
                if (kvp.Value >= gameConfig.ForcedSpawnAfterTurns)
                {
                    if (gridManager != null && gridManager.HasColorOnBoard(kvp.Key))
                    {
                        Debug.Log($"Forcing color {kvp.Key} - not seen for {kvp.Value} turns");
                        return kvp.Key;
                    }
                }
            }

            return BlockColor.None; // No rule triggered
        }

        /// <summary>
        /// Gets a different color than the specified one
        /// </summary>
        private BlockColor GetDifferentColor(BlockColor excludeColor)
        {
            List<BlockColor> availableColors = new List<BlockColor>();

            foreach (BlockColor color in GetAllGameColors())
            {
                if (color != excludeColor && gridManager.HasColorOnBoard(color))
                {
                    availableColors.Add(color);
                }
            }

            if (availableColors.Count == 0)
                return excludeColor; // No choice

            return availableColors[Random.Range(0, availableColors.Count)];
        }

        /// <summary>
        /// Records a spawn in history and updates tracking
        /// </summary>
        private void RecordSpawn(BlockColor color)
        {
            spawnHistory.Add(color);

            // Update turns since last seen
            foreach (BlockColor c in GetAllGameColors())
            {
                if (c == color)
                    turnsSinceLastSeen[c] = 0;
                else
                    turnsSinceLastSeen[c]++;
            }

            // Limit history size
            if (spawnHistory.Count > 20)
            {
                spawnHistory.RemoveAt(0);
            }
        }

        /// <summary>
        /// Gets all game colors
        /// </summary>
        private BlockColor[] GetAllGameColors()
        {
            return new BlockColor[] { BlockColor.Red, BlockColor.Blue, BlockColor.Yellow, BlockColor.Green };
        }

        /// <summary>
        /// Resets spawn tracking
        /// </summary>
        public void ResetTracking()
        {
            spawnHistory.Clear();
            foreach (BlockColor color in GetAllGameColors())
            {
                turnsSinceLastSeen[color] = 0;
            }
        }

        /// <summary>
        /// Debug: Print spawn statistics
        /// </summary>
        public void DebugPrintStats()
        {
            Debug.Log("=== SPAWN STATS ===");
            Debug.Log($"History count: {spawnHistory.Count}");
            foreach (var kvp in turnsSinceLastSeen)
            {
                Debug.Log($"{kvp.Key}: {kvp.Value} turns since last seen");
            }
        }
    }
}
