using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Manages the game grid - stores blocks, calculates board state
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private LevelConfig levelConfig;

        [Header("Visual Settings")]
        [SerializeField] private Transform gridRoot;
        [SerializeField] private Vector3 gridOffset = Vector3.zero;
        
        [Header("Rail Track")]
        [SerializeField] private Material railMaterial; // Assign your rail material here
        [SerializeField] private Color railColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        [SerializeField] private float blockSpacing = 1.1f;

        // Grid data structure: [x, y]
        private Block[,] grid;
        private Dictionary<Vector2Int, GameObject> blockObjects = new Dictionary<Vector2Int, GameObject>();
        private List<GameObject> railObjects = new List<GameObject>();

        // Stats
        private int totalBlocksAtStart;
        private int currentBlockCount;

        // Freeze state
        private bool isMainGridFrozen = false;

        // Properties
        public int GridWidth => levelConfig.GridWidth;
        public int GridHeight => levelConfig.GridHeight;
        public int TotalBlocks => totalBlocksAtStart;
        public int CurrentBlockCount => currentBlockCount;
        public float ClearedPercentage => totalBlocksAtStart > 0 ? (float)(totalBlocksAtStart - currentBlockCount) / totalBlocksAtStart : 0f;
        public bool IsMainGridFrozen => isMainGridFrozen;

        private void Awake()
        {
            if (levelConfig == null)
            {
                Debug.LogError("GridManager: LevelConfig is not assigned in Inspector!");
                return;
            }
            InitializeGrid();
            CreateRailTrack();
        }

        /// <summary>
        /// Initializes empty grid
        /// </summary>
        private void InitializeGrid()
        {
            if (levelConfig == null) return;
            grid = new Block[levelConfig.GridWidth, levelConfig.GridHeight];
            blockObjects.Clear();
            totalBlocksAtStart = 0;
            currentBlockCount = 0;
        }
        
        /// <summary>
        /// Creates visual rail track around the grid where waves travel
        /// </summary>
        private void CreateRailTrack()
        {
            // Clear old rails
            foreach (var rail in railObjects)
            {
                if (rail != null) Destroy(rail);
            }
            railObjects.Clear();

            float railZ = 0.1f; // Slightly behind blocks
            float waveOffset = 1f * blockSpacing; // Wave is 1 grid unit from main grid
            float actualRailWidth = 1.0f;
            int gridWidth = levelConfig.GridWidth;
            int gridHeight = levelConfig.GridHeight;

            // Left rail (vertical)
            CreateRailSegment(
                new Vector3(-waveOffset, (gridHeight - 1) * blockSpacing / 2f, railZ),
                new Vector3(actualRailWidth, gridHeight * blockSpacing + waveOffset * 2, 0.1f),
                "LeftRail"
            );

            // Right rail (vertical)
            CreateRailSegment(
                new Vector3(gridWidth * blockSpacing - blockSpacing + waveOffset, (gridHeight - 1) * blockSpacing / 2f, railZ),
                new Vector3(actualRailWidth, gridHeight * blockSpacing + waveOffset * 2, 0.1f),
                "RightRail"
            );

            // Top rail (horizontal)
            CreateRailSegment(
                new Vector3((gridWidth - 1) * blockSpacing / 2f, gridHeight * blockSpacing - blockSpacing + waveOffset, railZ),
                new Vector3(gridWidth * blockSpacing + waveOffset * 2, actualRailWidth, 0.1f),
                "TopRail"
            );

            // Bottom rail (horizontal)
            CreateRailSegment(
                new Vector3((gridWidth - 1) * blockSpacing / 2f, -waveOffset, railZ),
                new Vector3(gridWidth * blockSpacing + waveOffset * 2, actualRailWidth, 0.1f),
                "BottomRail"
            );
        }

        private void CreateRailSegment(Vector3 position, Vector3 scale, string name)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.parent = gridRoot != null ? gridRoot : transform;
            rail.transform.localPosition = position;
            rail.transform.localScale = scale;

            // Remove collider
            var collider = rail.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            // Set material
            var renderer = rail.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                if (railMaterial != null)
                {
                    renderer.material = railMaterial;
                }
                else
                {
                    renderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    renderer.material.color = railColor;
                }
            }

            railObjects.Add(rail);
        }

        /// <summary>
        /// Sets a block at grid position
        /// </summary>
        public void SetBlock(Vector2Int position, Block block, GameObject blockObject = null)
        {
            if (!IsValidPosition(position)) return;

            // Remove old block if exists
            if (grid[position.x, position.y] != null)
            {
                RemoveBlock(position);
            }

            grid[position.x, position.y] = block;
            currentBlockCount++;

            if (blockObject != null)
            {
                blockObjects[position] = blockObject;
            }
        }

        /// <summary>
        /// Gets block at position
        /// </summary>
        public Block GetBlock(Vector2Int position)
        {
            if (!IsValidPosition(position)) return null;
            return grid[position.x, position.y];
        }

        /// <summary>
        /// Gets block GameObject at position
        /// </summary>
        public GameObject GetBlockObject(Vector2Int position)
        {
            return blockObjects.TryGetValue(position, out GameObject obj) ? obj : null;
        }

        /// <summary>
        /// Removes block at position
        /// </summary>
        public void RemoveBlock(Vector2Int position)
        {
            if (!IsValidPosition(position)) return;

            Block block = grid[position.x, position.y];
            if (block != null)
            {
                grid[position.x, position.y] = null;
                currentBlockCount--;

                // Remove visual object
                if (blockObjects.TryGetValue(position, out GameObject obj))
                {
                    blockObjects.Remove(position);
                    if (obj != null)
                    {
                        Destroy(obj);
                    }
                }

                GameEvents.BlockDestroyed(block);
            }
        }

        /// <summary>
        /// Checks if position is within grid bounds
        /// </summary>
        public bool IsValidPosition(Vector2Int position)
        {
            return position.x >= 0 && position.x < levelConfig.GridWidth &&
                   position.y >= 0 && position.y < levelConfig.GridHeight;
        }

        /// <summary>
        /// Gets world position for grid coordinates
        /// </summary>
        public Vector3 GetWorldPosition(Vector2Int gridPosition)
        {
            float x = gridPosition.x * levelConfig.BlockSpacing;
            float y = gridPosition.y * levelConfig.BlockSpacing;
            return gridOffset + new Vector3(x, y, 0);
        }

        /// <summary>
        /// Gets all blocks of specific color
        /// </summary>
        public List<Block> GetBlocksByColor(BlockColor color)
        {
            List<Block> blocks = new List<Block>();

            if (grid == null || levelConfig == null)
            {
                Debug.LogWarning("Grid or LevelConfig is null!");
                return blocks;
            }

            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    Block block = grid[x, y];
                    if (block != null && block.Color == color)
                    {
                        blocks.Add(block);
                    }
                }
            }
            return blocks;
        }

        /// <summary>
        /// Gets total remaining hit for each color
        /// </summary>
        public Dictionary<BlockColor, int> GetRemainingHitPerColor()
        {
            Dictionary<BlockColor, int> hitMap = new Dictionary<BlockColor, int>
            {
                { BlockColor.Red, 0 },
                { BlockColor.Blue, 0 },
                { BlockColor.Yellow, 0 },
                { BlockColor.Green, 0 }
            };

            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    Block block = grid[x, y];
                    if (block != null && !block.IsDestroyed)
                    {
                        if (hitMap.ContainsKey(block.Color))
                        {
                            hitMap[block.Color] += block.CurrentHit;
                        }
                    }
                }
            }

            return hitMap;
        }

        /// <summary>
        /// Gets remaining hit separated by wizard/normal blocks
        /// </summary>
        public (Dictionary<BlockColor, int> normal, Dictionary<BlockColor, int> wizard) GetSeparatedRemainingHit()
        {
            Dictionary<BlockColor, int> normalHit = new Dictionary<BlockColor, int>
            {
                { BlockColor.Red, 0 },
                { BlockColor.Blue, 0 },
                { BlockColor.Yellow, 0 },
                { BlockColor.Green, 0 }
            };

            Dictionary<BlockColor, int> wizardHit = new Dictionary<BlockColor, int>
            {
                { BlockColor.Red, 0 },
                { BlockColor.Blue, 0 },
                { BlockColor.Yellow, 0 },
                { BlockColor.Green, 0 }
            };

            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    Block block = grid[x, y];
                    if (block != null && !block.IsDestroyed)
                    {
                        var targetMap = block.IsWizardBlock ? wizardHit : normalHit;
                        if (targetMap.ContainsKey(block.Color))
                        {
                            targetMap[block.Color] += block.CurrentHit;
                        }
                    }
                }
            }

            return (normalHit, wizardHit);
        }

        /// <summary>
        /// Gets all wizard blocks
        /// </summary>
        public List<Block> GetWizardBlocks()
        {
            List<Block> wizardBlocks = new List<Block>();
            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    Block block = grid[x, y];
                    if (block != null && block.IsWizardBlock && !block.IsDestroyed)
                    {
                        wizardBlocks.Add(block);
                    }
                }
            }
            return wizardBlocks;
        }

        /// <summary>
        /// Checks if grid has any blocks of given color
        /// </summary>
        public bool HasColorOnBoard(BlockColor color)
        {
            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    Block block = grid[x, y];
                    if (block != null && block.Color == color && !block.IsDestroyed)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Sets total blocks at start (called after level generation)
        /// </summary>
        public void SetTotalBlocksAtStart(int count)
        {
            totalBlocksAtStart = count;
        }

        /// <summary>
        /// Clears entire grid
        /// </summary>
        public void ClearGrid()
        {
            if (grid == null || levelConfig == null) return;
            
            for (int x = 0; x < levelConfig.GridWidth; x++)
            {
                for (int y = 0; y < levelConfig.GridHeight; y++)
                {
                    if (grid[x, y] != null)
                    {
                        RemoveBlock(new Vector2Int(x, y));
                    }
                }
            }
            InitializeGrid();
        }

        /// <summary>
        /// Debug: Prints grid state
        /// </summary>
        public void DebugPrintGrid()
        {
            string output = "=== GRID STATE ===\n";
            output += $"Cleared: {ClearedPercentage:P0}\n";
            output += $"Blocks: {currentBlockCount}/{totalBlocksAtStart}\n";

            var hitMap = GetRemainingHitPerColor();
            foreach (var kvp in hitMap)
            {
                output += $"{kvp.Key}: {kvp.Value} hit\n";
            }

            Debug.Log(output);
        }

        /// <summary>
        /// Freezes the main grid - blocks cannot be hit
        /// </summary>
        public void FreezeMainGrid()
        {
            isMainGridFrozen = true;
            Debug.Log("Main grid FROZEN");

            // Visual effect - dim all blocks
            foreach (var kvp in blockObjects)
            {
                if (kvp.Value != null)
                {
                    var renderer = kvp.Value.GetComponent<MeshRenderer>();
                    if (renderer != null)
                    {
                        Color c = renderer.material.color;
                        c.a = 0.4f;
                        renderer.material.color = c;
                    }
                }
            }
        }

        /// <summary>
        /// Unfreezes the main grid - blocks can be hit again
        /// </summary>
        public void UnfreezeMainGrid()
        {
            isMainGridFrozen = false;
            Debug.Log("Main grid UNFROZEN");

            // Restore visual
            foreach (var kvp in blockObjects)
            {
                if (kvp.Value != null)
                {
                    var renderer = kvp.Value.GetComponent<MeshRenderer>();
                    if (renderer != null)
                    {
                        Color c = renderer.material.color;
                        c.a = 1f;
                        renderer.material.color = c;
                    }
                }
            }
        }
    }
}
