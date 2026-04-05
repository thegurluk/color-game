using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Manages the player's color queue (8 selectable blocks)
    /// New system: Player can choose ANY color from the 8 blocks
    /// </summary>
    public class QueueManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpawnManager spawnManager;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameConfig gameConfig;

        private List<BlockColor> queue = new List<BlockColor>();

        /// <summary>
        /// Initializes the queue with balanced colors
        /// </summary>
        public void InitializeQueue()
        {
            queue.Clear();

            // Start with 5 blocks (mixed colors)
            queue.Add(BlockColor.Red);
            queue.Add(BlockColor.Blue);
            queue.Add(BlockColor.Yellow);
            queue.Add(BlockColor.Green);
            queue.Add(BlockColor.Red);

            // Shuffle the queue
            ShuffleQueue();

            NotifyQueueUpdate();
        }

        /// <summary>
        /// Shuffles the queue randomly
        /// </summary>
        private void ShuffleQueue()
        {
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (queue[i], queue[j]) = (queue[j], queue[i]);
            }
        }

        /// <summary>
        /// Uses a color from the queue and adds a new one
        /// Returns the index that was used
        /// </summary>
        public int UseColor(BlockColor color)
        {
            // Find the color in queue
            int index = queue.IndexOf(color);

            if (index == -1)
            {
                Debug.LogWarning($"Color {color} not found in queue!");
                return -1;
            }

            // Remove the used color
            queue.RemoveAt(index);

            // Spawn a new color and add it
            BlockColor newColor = spawnManager.SpawnNextColor();
            queue.Add(newColor);

            // Ensure anti-stuck: grid colors must be in queue
            EnsureGridColorsInQueue();

            NotifyQueueUpdate();
            return index;
        }

        /// <summary>
        /// Ensures all colors on grid are represented in queue (anti-stuck)
        /// </summary>
        private void EnsureGridColorsInQueue()
        {
            if (gridManager == null) return;

            BlockColor[] colors = { BlockColor.Red, BlockColor.Blue, BlockColor.Yellow, BlockColor.Green };

            foreach (var color in colors)
            {
                // If this color exists on grid but not in queue
                if (gridManager.HasColorOnBoard(color) && !queue.Contains(color))
                {
                    // Force add this color (replace the last added)
                    if (queue.Count > 0)
                    {
                        queue[queue.Count - 1] = color;
                        Debug.Log($"Anti-stuck: Forced {color} into queue");
                    }
                }
            }
        }

        /// <summary>
        /// Checks if color is available in queue
        /// </summary>
        public bool HasColor(BlockColor color)
        {
            return queue.Contains(color);
        }

        /// <summary>
        /// Counts how many of a color are in queue
        /// </summary>
        public int CountColor(BlockColor color)
        {
            int count = 0;
            foreach (var c in queue)
            {
                if (c == color) count++;
            }
            return count;
        }

        /// <summary>
        /// Gets the entire queue as array
        /// </summary>
        public BlockColor[] GetQueueArray()
        {
            return queue.ToArray();
        }

        /// <summary>
        /// Gets queue size
        /// </summary>
        public int GetQueueSize()
        {
            return queue.Count;
        }

        /// <summary>
        /// Gets color at specific index
        /// </summary>
        public BlockColor GetColorAt(int index)
        {
            if (index < 0 || index >= queue.Count)
                return BlockColor.None;
            return queue[index];
        }

        /// <summary>
        /// Notifies listeners about queue update
        /// </summary>
        private void NotifyQueueUpdate()
        {
            GameEvents.QueueUpdated(queue.ToArray());
        }

        /// <summary>
        /// Resets the queue
        /// </summary>
        public void ResetQueue()
        {
            queue.Clear();
        }

        // Legacy support - these methods kept for compatibility
        public BlockColor GetCurrentColor() => queue.Count > 0 ? queue[0] : BlockColor.None;
        public void AdvanceQueue() { } // No longer used in new system

        /// <summary>
        /// Debug: Print queue state
        /// </summary>
        public void DebugPrintQueue()
        {
            string output = "=== QUEUE STATE ===\n";
            output += $"Queue Size: {queue.Count}\n";
            output += "Queue: ";

            foreach (var color in queue)
            {
                output += $"[{color}] ";
            }

            Debug.Log(output);
        }
    }
}
