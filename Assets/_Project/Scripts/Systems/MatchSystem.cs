using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Handles color matching and block hit logic
    /// NEW: Hits ALL blocks of a color when that color is selected
    /// </summary>
    public class MatchSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameConfig gameConfig;

        [Header("Audio/VFX")]
        [SerializeField] private AudioSource matchSound;
        [SerializeField] private GameObject matchParticlePrefab;

        [Header("Color Wave Animation")]
        [SerializeField] private float waveSpeed = 0.1f; // Delay between each block hit
        [SerializeField] private bool useWaveAnimation = true;

        /// <summary>
        /// Hits ALL blocks of the specified color
        /// Returns number of blocks hit
        /// </summary>
        public int HitAllBlocksOfColor(BlockColor color)
        {
            List<Block> blocksToHit = gridManager.GetBlocksByColor(color);

            if (blocksToHit.Count == 0)
            {
                Debug.Log($"No {color} blocks on board!");
                return 0;
            }

            if (useWaveAnimation)
            {
                StartCoroutine(HitBlocksWithWaveAnimation(blocksToHit));
            }
            else
            {
                foreach (Block block in blocksToHit)
                {
                    HitBlock(block.GridPosition, block);
                }
            }

            Debug.Log($"Hit {blocksToHit.Count} {color} blocks!");
            return blocksToHit.Count;
        }

        /// <summary>
        /// Hits blocks with wave animation (one by one with delay)
        /// </summary>
        private IEnumerator HitBlocksWithWaveAnimation(List<Block> blocks)
        {
            // Sort blocks by position for wave effect (left to right, bottom to top)
            blocks.Sort((a, b) => {
                int result = a.GridPosition.y.CompareTo(b.GridPosition.y);
                if (result == 0)
                    result = a.GridPosition.x.CompareTo(b.GridPosition.x);
                return result;
            });

            foreach (Block block in blocks)
            {
                if (block != null && !block.IsDestroyed)
                {
                    HitBlock(block.GridPosition, block);
                    yield return new WaitForSeconds(waveSpeed);
                }
            }
        }

        /// <summary>
        /// Hits a single block and handles destruction if needed
        /// </summary>
        private void HitBlock(Vector2Int position, Block block)
        {
            if (block == null || block.IsDestroyed) return;

            block.Hit();

            // Update visual
            GameObject blockObj = gridManager.GetBlockObject(position);
            if (blockObj != null)
            {
                BlockController controller = blockObj.GetComponent<BlockController>();
                if (controller != null)
                {
                    controller.OnBlockHit();
                }
            }

            // Play feedback
            PlayMatchFeedback(position);

            // Trigger event
            GameEvents.BlockHit(block);

            // Check if block is destroyed
            if (block.IsDestroyed)
            {
                // Remove from grid
                gridManager.RemoveBlock(position);
            }
        }

        /// <summary>
        /// Plays match feedback (sound + particles)
        /// </summary>
        private void PlayMatchFeedback(Vector2Int position)
        {
            if (matchSound != null)
            {
                matchSound.Play();
            }

            if (matchParticlePrefab != null)
            {
                Vector3 worldPos = gridManager.GetWorldPosition(position);
                Instantiate(matchParticlePrefab, worldPos, Quaternion.identity);
            }
        }

        /// <summary>
        /// Gets count of blocks with specific color
        /// </summary>
        public int GetMatchingBlockCount(BlockColor color)
        {
            return gridManager.GetBlocksByColor(color).Count;
        }

        /// <summary>
        /// Checks if a color exists on the board
        /// </summary>
        public bool ColorExistsOnBoard(BlockColor color)
        {
            return gridManager.HasColorOnBoard(color);
        }
    }
}
