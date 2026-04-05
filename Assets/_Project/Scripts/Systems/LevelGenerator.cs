using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Generates levels with cluster-based color distribution and hit gradients
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private LevelConfig levelConfig;

        [Header("Block Data")]
        [SerializeField] private BlockData redBlockData;
        [SerializeField] private BlockData blueBlockData;
        [SerializeField] private BlockData yellowBlockData;
        [SerializeField] private BlockData greenBlockData;

        [Header("Prefabs")]
        [SerializeField] private GameObject blockPrefab;

        private Dictionary<BlockColor, BlockData> blockDataMap;
        private System.Random random;

        private void Awake()
        {
            random = new System.Random();
            InitializeBlockDataMap();
        }

        private void InitializeBlockDataMap()
        {
            blockDataMap = new Dictionary<BlockColor, BlockData>
            {
                { BlockColor.Red, redBlockData },
                { BlockColor.Blue, blueBlockData },
                { BlockColor.Yellow, yellowBlockData },
                { BlockColor.Green, greenBlockData }
            };
        }

        /// <summary>
        /// Generates a new level
        /// </summary>
        public void GenerateLevel()
        {
            gridManager.ClearGrid();

            // Generate color layout with clusters
            BlockColor[,] colorLayout = GenerateColorLayout();

            // Generate blocks with hit gradient
            int blockCount = 0;
            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    BlockColor color = colorLayout[x, y];
                    int hitValue = CalculateHitValue(x, y);

                    Vector2Int position = new Vector2Int(x, y);
                    Block block = new Block(color, hitValue, position, false);

                    // Create visual block
                    GameObject blockObj = CreateBlockObject(block, position);

                    gridManager.SetBlock(position, block, blockObj);
                    blockCount++;
                }
            }

            gridManager.SetTotalBlocksAtStart(blockCount);
            Debug.Log($"Level generated: {blockCount} blocks");
        }

        /// <summary>
        /// Generates color layout with clusters
        /// </summary>
        private BlockColor[,] GenerateColorLayout()
        {
            BlockColor[,] layout = new BlockColor[levelConfig.GridWidth, levelConfig.GridHeight];
            bool[,] visited = new bool[levelConfig.GridWidth, levelConfig.GridHeight];

            // Calculate color counts based on percentages
            int totalBlocks = levelConfig.TotalBlocks;
            Dictionary<BlockColor, int> targetCounts = new Dictionary<BlockColor, int>
            {
                { BlockColor.Red, Mathf.RoundToInt(totalBlocks * levelConfig.RedPercentage / 100f) },
                { BlockColor.Blue, Mathf.RoundToInt(totalBlocks * levelConfig.BluePercentage / 100f) },
                { BlockColor.Yellow, Mathf.RoundToInt(totalBlocks * levelConfig.YellowPercentage / 100f) },
                { BlockColor.Green, Mathf.RoundToInt(totalBlocks * levelConfig.GreenPercentage / 100f) }
            };

            // Adjust for rounding errors
            int sum = targetCounts[BlockColor.Red] + targetCounts[BlockColor.Blue] +
                      targetCounts[BlockColor.Yellow] + targetCounts[BlockColor.Green];
            if (sum != totalBlocks)
            {
                targetCounts[BlockColor.Red] += totalBlocks - sum;
            }

            Dictionary<BlockColor, int> currentCounts = new Dictionary<BlockColor, int>
            {
                { BlockColor.Red, 0 },
                { BlockColor.Blue, 0 },
                { BlockColor.Yellow, 0 },
                { BlockColor.Green, 0 }
            };

            // Fill grid with clusters
            List<Vector2Int> positions = GetRandomizedPositions();

            foreach (Vector2Int pos in positions)
            {
                if (visited[pos.x, pos.y]) continue;

                // Pick color based on remaining quota
                BlockColor color = PickColorFromQuota(targetCounts, currentCounts);

                // Create cluster
                int clusterSize = random.Next(levelConfig.MinClusterSize, levelConfig.MaxClusterSize + 1);

                if (random.NextDouble() < levelConfig.ClusterProbability)
                {
                    // Create cluster
                    List<Vector2Int> cluster = GetClusterPositions(pos, clusterSize, visited);
                    foreach (Vector2Int clusterPos in cluster)
                    {
                        if (currentCounts[color] < targetCounts[color])
                        {
                            layout[clusterPos.x, clusterPos.y] = color;
                            visited[clusterPos.x, clusterPos.y] = true;
                            currentCounts[color]++;
                        }
                    }
                }
                else
                {
                    // Single block
                    layout[pos.x, pos.y] = color;
                    visited[pos.x, pos.y] = true;
                    currentCounts[color]++;
                }
            }

            return layout;
        }

        /// <summary>
        /// Gets cluster positions around a start position
        /// </summary>
        private List<Vector2Int> GetClusterPositions(Vector2Int start, int maxSize, bool[,] visited)
        {
            List<Vector2Int> cluster = new List<Vector2Int>();
            Queue<Vector2Int> toProcess = new Queue<Vector2Int>();
            toProcess.Enqueue(start);

            Vector2Int[] neighbors = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (toProcess.Count > 0 && cluster.Count < maxSize)
            {
                Vector2Int current = toProcess.Dequeue();

                if (visited[current.x, current.y] || cluster.Contains(current))
                    continue;

                if (!gridManager.IsValidPosition(current))
                    continue;

                cluster.Add(current);

                // Add neighbors
                foreach (Vector2Int dir in neighbors)
                {
                    Vector2Int neighbor = current + dir;
                    if (gridManager.IsValidPosition(neighbor) && !visited[neighbor.x, neighbor.y])
                    {
                        if (random.NextDouble() < 0.7f) // 70% chance to continue cluster
                        {
                            toProcess.Enqueue(neighbor);
                        }
                    }
                }
            }

            return cluster;
        }

        /// <summary>
        /// Picks a color based on remaining quota
        /// </summary>
        private BlockColor PickColorFromQuota(Dictionary<BlockColor, int> target, Dictionary<BlockColor, int> current)
        {
            List<BlockColor> availableColors = new List<BlockColor>();
            List<int> weights = new List<int>();

            foreach (var kvp in target)
            {
                int remaining = kvp.Value - current[kvp.Key];
                if (remaining > 0)
                {
                    availableColors.Add(kvp.Key);
                    weights.Add(remaining);
                }
            }

            if (availableColors.Count == 0)
                return BlockColor.Red; // Fallback

            return WeightedRandomPick(availableColors, weights);
        }

        /// <summary>
        /// Weighted random selection
        /// </summary>
        private BlockColor WeightedRandomPick(List<BlockColor> colors, List<int> weights)
        {
            int totalWeight = 0;
            foreach (int w in weights) totalWeight += w;

            int randomValue = random.Next(0, totalWeight);
            int cumulative = 0;

            for (int i = 0; i < colors.Count; i++)
            {
                cumulative += weights[i];
                if (randomValue < cumulative)
                    return colors[i];
            }

            return colors[colors.Count - 1];
        }

        /// <summary>
        /// Calculates hit value based on distance from edge
        /// </summary>
        private int CalculateHitValue(int x, int y)
        {
            int distanceFromEdge = Mathf.Min(
                Mathf.Min(x, levelConfig.GridWidth - 1 - x),
                Mathf.Min(y, levelConfig.GridHeight - 1 - y)
            );

            Vector2Int hitRange = levelConfig.GetHitRangeForDistance(distanceFromEdge);
            return random.Next(hitRange.x, hitRange.y + 1);
        }

        /// <summary>
        /// Gets randomized list of all grid positions
        /// </summary>
        private List<Vector2Int> GetRandomizedPositions()
        {
            List<Vector2Int> positions = new List<Vector2Int>();
            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    positions.Add(new Vector2Int(x, y));
                }
            }

            // Shuffle
            for (int i = positions.Count - 1; i > 0; i--)
            {
                int j = random.Next(0, i + 1);
                Vector2Int temp = positions[i];
                positions[i] = positions[j];
                positions[j] = temp;
            }

            return positions;
        }

        /// <summary>
        /// Creates block GameObject
        /// </summary>
        private GameObject CreateBlockObject(Block block, Vector2Int position)
        {
            Vector3 worldPos = gridManager.GetWorldPosition(position);
            GameObject blockObj = Instantiate(blockPrefab, worldPos, Quaternion.identity, gridManager.transform);
            blockObj.name = $"Block_{block.Color}_{position.x}_{position.y}";

            // Set up block controller
            var controller = blockObj.GetComponent<BlockController>();
            if (controller != null)
            {
                BlockData data = blockDataMap[block.Color];
                controller.Initialize(block, data);
            }

            return blockObj;
        }

        /// <summary>
        /// Gets BlockData for color
        /// </summary>
        public BlockData GetBlockData(BlockColor color)
        {
            return blockDataMap.TryGetValue(color, out BlockData data) ? data : null;
        }
    }
}
