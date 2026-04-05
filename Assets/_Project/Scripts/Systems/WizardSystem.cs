using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Manages wizard event - spawns special blocks, tracks wizard HP
    /// </summary>
    public class WizardSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private LevelGenerator levelGenerator;
        [SerializeField] private TimerSystem timerSystem;
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private WizardConfig wizardConfig;

        [Header("Wizard Visual")]
        [SerializeField] private GameObject wizardPrefab;

        private bool isWizardActive = false;
        private GameObject wizardObject;
        private List<Block> wizardBlocks = new List<Block>();
        private bool hasTriggered = false;

        private void OnEnable()
        {
            GameEvents.OnBlockDestroyed += OnBlockDestroyed;
            GameEvents.OnWizardFailed += OnWizardFailed;
        }

        private void OnDisable()
        {
            GameEvents.OnBlockDestroyed -= OnBlockDestroyed;
            GameEvents.OnWizardFailed -= OnWizardFailed;
        }

        private void Update()
        {
            if (!hasTriggered && !isWizardActive && gridManager != null)
            {
                CheckWizardTrigger();
            }
        }

        /// <summary>
        /// Checks if wizard should be triggered
        /// </summary>
        private void CheckWizardTrigger()
        {
            if (gridManager == null || gameConfig == null) return;

            float clearedPercent = gridManager.ClearedPercentage;

            if (clearedPercent >= gameConfig.WizardTriggerPercent)
            {
                TriggerWizard();
            }
        }

        /// <summary>
        /// Triggers wizard event
        /// </summary>
        private void TriggerWizard()
        {
            if (isWizardActive || hasTriggered) return;

            hasTriggered = true;
            isWizardActive = true;

            Debug.Log("=== WIZARD EVENT TRIGGERED ===");

            // Spawn wizard visual
            SpawnWizardVisual();

            // Get dominant colors
            List<BlockColor> dominantColors = GetDominantColors();

            // Spawn wizard blocks
            SpawnWizardBlocks(dominantColors);

            // Start timer
            float timerDuration = wizardConfig.GetRandomTimerDuration();
            timerSystem.StartTimer(timerDuration);

            // Trigger event
            GameEvents.WizardSpawned();

            Debug.Log($"Wizard spawned with {wizardBlocks.Count} blocks, {timerDuration}s timer");
        }

        /// <summary>
        /// Spawns wizard blocks in center area
        /// </summary>
        private void SpawnWizardBlocks(List<BlockColor> colors)
        {
            wizardBlocks.Clear();

            // Calculate center area
            int centerX = gridManager.GridWidth / 2;
            int centerY = gridManager.GridHeight / 2;

            int halfWidth = wizardConfig.BlockAreaSize.x / 2;
            int halfHeight = wizardConfig.BlockAreaSize.y / 2;

            // Get spawn positions in center
            List<Vector2Int> spawnPositions = new List<Vector2Int>();

            for (int x = centerX - halfWidth; x < centerX + halfWidth; x++)
            {
                for (int y = centerY - halfHeight; y < centerY + halfHeight; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (gridManager.IsValidPosition(pos))
                    {
                        spawnPositions.Add(pos);
                    }
                }
            }

            // Spawn wizard blocks
            foreach (Vector2Int pos in spawnPositions)
            {
                // Pick color from dominant colors
                BlockColor color = colors[Random.Range(0, colors.Count)];
                int hitValue = wizardConfig.GetRandomWizardBlockHit();

                // Remove existing block
                Block existingBlock = gridManager.GetBlock(pos);
                if (existingBlock != null)
                {
                    gridManager.RemoveBlock(pos);
                }

                // Create wizard block
                Block wizardBlock = new Block(color, hitValue, pos, isWizardBlock: true);

                // Create visual
                GameObject blockObj = CreateWizardBlockObject(wizardBlock, pos);

                gridManager.SetBlock(pos, wizardBlock, blockObj);
                wizardBlocks.Add(wizardBlock);
            }

            Debug.Log($"Spawned {wizardBlocks.Count} wizard blocks");
        }

        /// <summary>
        /// Creates wizard block GameObject
        /// </summary>
        private GameObject CreateWizardBlockObject(Block block, Vector2Int position)
        {
            Vector3 worldPos = gridManager.GetWorldPosition(position);

            // Use LevelGenerator's CreateBlockObject method
            // For now, create simple version
            GameObject blockObj = new GameObject($"WizardBlock_{block.Color}_{position.x}_{position.y}");
            blockObj.transform.position = worldPos;
            blockObj.transform.parent = gridManager.transform;

            // Add primitive cube for visual
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.parent = blockObj.transform;
            cube.transform.localPosition = Vector3.zero;

            // Add block controller
            BlockController controller = blockObj.AddComponent<BlockController>();
            BlockData data = levelGenerator.GetBlockData(block.Color);
            if (data != null)
            {
                controller.Initialize(block, data);
            }

            // Special wizard visual (scale up, add glow)
            cube.transform.localScale = Vector3.one * 1.2f;

            return blockObj;
        }

        /// <summary>
        /// Spawns wizard visual GameObject
        /// </summary>
        private void SpawnWizardVisual()
        {
            if (wizardPrefab != null)
            {
                Vector3 spawnPos = new Vector3(gridManager.GridWidth / 2f, gridManager.GridHeight + 2f, 0);
                wizardObject = Instantiate(wizardPrefab, spawnPos, Quaternion.identity);
            }
        }

        /// <summary>
        /// Gets dominant colors (highest remaining hit)
        /// </summary>
        private List<BlockColor> GetDominantColors()
        {
            var hitMap = gridManager.GetRemainingHitPerColor();

            // Sort by hit value
            var sorted = hitMap.OrderByDescending(x => x.Value).ToList();

            List<BlockColor> dominantColors = new List<BlockColor>();
            for (int i = 0; i < Mathf.Min(wizardConfig.DominantColorsCount, sorted.Count); i++)
            {
                if (sorted[i].Value > 0)
                {
                    dominantColors.Add(sorted[i].Key);
                }
            }

            // Fallback
            if (dominantColors.Count == 0)
            {
                dominantColors.Add(BlockColor.Red);
                dominantColors.Add(BlockColor.Blue);
            }

            Debug.Log($"Dominant colors: {string.Join(", ", dominantColors)}");
            return dominantColors;
        }

        /// <summary>
        /// Called when a block is destroyed
        /// </summary>
        private void OnBlockDestroyed(Block block)
        {
            if (!isWizardActive) return;

            // Check if it's a wizard block
            if (wizardBlocks.Contains(block))
            {
                wizardBlocks.Remove(block);

                Debug.Log($"Wizard block destroyed! Remaining: {wizardBlocks.Count}");

                // Check if all wizard blocks are destroyed
                if (wizardBlocks.Count == 0)
                {
                    WizardDefeated();
                }
            }
        }

        /// <summary>
        /// Called when all wizard blocks are destroyed
        /// </summary>
        private void WizardDefeated()
        {
            Debug.Log("=== WIZARD DEFEATED ===");

            isWizardActive = false;
            timerSystem.StopTimer();

            // Calculate reward
            int reward = wizardConfig.GetRandomDiamondReward();

            // Remove wizard visual
            if (wizardObject != null)
            {
                Destroy(wizardObject);
            }

            // Trigger event
            GameEvents.WizardDefeated(reward);
        }

        /// <summary>
        /// Called when wizard timer expires
        /// </summary>
        private void OnWizardFailed()
        {
            if (!isWizardActive) return;

            Debug.Log("=== WIZARD FAILED ===");

            isWizardActive = false;

            // Multiply wizard block hits
            foreach (Block block in wizardBlocks)
            {
                if (!block.IsDestroyed)
                {
                    block.MultiplyHit(wizardConfig.FailHitMultiplier);

                    // Update visual
                    GameObject blockObj = gridManager.GetBlockObject(block.GridPosition);
                    if (blockObj != null)
                    {
                        BlockController controller = blockObj.GetComponent<BlockController>();
                        if (controller != null)
                        {
                            controller.MultiplyHit(wizardConfig.FailHitMultiplier);
                        }
                    }
                }
            }

            // Remove wizard visual
            if (wizardObject != null)
            {
                Destroy(wizardObject);
            }

            Debug.Log($"Wizard blocks hit multiplied by {wizardConfig.FailHitMultiplier}");
        }

        /// <summary>
        /// Gets current wizard HP (sum of wizard block hits)
        /// </summary>
        public int GetWizardHP()
        {
            int hp = 0;
            foreach (Block block in wizardBlocks)
            {
                if (!block.IsDestroyed)
                {
                    hp += block.CurrentHit;
                }
            }
            return hp;
        }

        /// <summary>
        /// Checks if wizard is active
        /// </summary>
        public bool IsWizardActive()
        {
            return isWizardActive;
        }

        /// <summary>
        /// Resets wizard system
        /// </summary>
        public void ResetWizard()
        {
            isWizardActive = false;
            hasTriggered = false;
            wizardBlocks.Clear();

            if (wizardObject != null)
            {
                Destroy(wizardObject);
            }
        }
    }
}
