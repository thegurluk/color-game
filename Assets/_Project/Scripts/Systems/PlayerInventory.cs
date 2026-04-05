using UnityEngine;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Tracks player's block inventory - how many blocks they can use
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Header("Difficulty Settings")]
        [SerializeField] private float extraBlocksPercentage = 0.15f; // 15% extra for normal mode

        [Header("References")]
        [SerializeField] private GridManager gridManager;

        private int totalBlocksAllowed;
        private int blocksUsed;
        private int blocksRemaining;

        // Per-color tracking
        private int redUsed, blueUsed, yellowUsed, greenUsed;

        public int TotalBlocksAllowed => totalBlocksAllowed;
        public int BlocksUsed => blocksUsed;
        public int BlocksRemaining => blocksRemaining;

        public int RedUsed => redUsed;
        public int BlueUsed => blueUsed;
        public int YellowUsed => yellowUsed;
        public int GreenUsed => greenUsed;

        /// <summary>
        /// Calculates and sets the total blocks allowed based on grid state
        /// Call this after level generation
        /// </summary>
        public void InitializeFromGrid()
        {
            if (gridManager == null)
            {
                Debug.LogError("GridManager not assigned to PlayerInventory!");
                return;
            }

            // Get total hits needed per color
            var hitPerColor = gridManager.GetRemainingHitPerColor();

            int totalHitsNeeded = 0;
            foreach (var kvp in hitPerColor)
            {
                totalHitsNeeded += kvp.Value;
            }

            // Calculate allowed blocks with extra percentage
            int extraBlocks = Mathf.CeilToInt(totalHitsNeeded * extraBlocksPercentage);
            totalBlocksAllowed = totalHitsNeeded + extraBlocks;

            blocksUsed = 0;
            blocksRemaining = totalBlocksAllowed;

            // Reset per-color usage
            redUsed = blueUsed = yellowUsed = greenUsed = 0;

            Debug.Log($"PlayerInventory initialized: {totalHitsNeeded} hits needed + {extraBlocks} extra = {totalBlocksAllowed} total blocks");

            // Fire event
            GameEvents.InventoryUpdated(blocksRemaining, totalBlocksAllowed);
        }

        /// <summary>
        /// Uses a block of specified color
        /// Returns false if no blocks remaining
        /// </summary>
        public bool UseBlock(BlockColor color)
        {
            if (blocksRemaining <= 0)
            {
                Debug.Log("No blocks remaining!");
                return false;
            }

            blocksUsed++;
            blocksRemaining--;

            // Track per-color usage
            switch (color)
            {
                case BlockColor.Red: redUsed++; break;
                case BlockColor.Blue: blueUsed++; break;
                case BlockColor.Yellow: yellowUsed++; break;
                case BlockColor.Green: greenUsed++; break;
            }

            GameEvents.InventoryUpdated(blocksRemaining, totalBlocksAllowed);

            // Check for game over
            if (blocksRemaining <= 0 && gridManager.CurrentBlockCount > 0)
            {
                GameEvents.GameOver(false); // Lost - ran out of blocks
            }

            return true;
        }

        /// <summary>
        /// Gets how many times a color has been used
        /// </summary>
        public int GetColorUsage(BlockColor color)
        {
            return color switch
            {
                BlockColor.Red => redUsed,
                BlockColor.Blue => blueUsed,
                BlockColor.Yellow => yellowUsed,
                BlockColor.Green => greenUsed,
                _ => 0
            };
        }

        /// <summary>
        /// Checks if player can still make moves
        /// </summary>
        public bool CanPlay()
        {
            return blocksRemaining > 0;
        }

        /// <summary>
        /// Sets difficulty (extra blocks percentage)
        /// </summary>
        public void SetDifficulty(float extraPercentage)
        {
            extraBlocksPercentage = extraPercentage;
        }
    }
}
