using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Animates colored blocks moving around the grid in a Tetris-style grid-based manner
    /// Supports multiple waves simultaneously with minimum distance
    /// </summary>
    public class ColorWaveAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private MatchSystem matchSystem;

        [Header("Wave Block Settings")]
        [SerializeField] private float blockSize = 1f;
        [SerializeField] private float blockSpacing = 1.1f;

        [Header("Animation Settings")]
        [SerializeField] private float moveSpeed = 0.05f; // Time per grid cell
        [SerializeField] private int borderOffset = 1; // How far outside the grid
        [SerializeField] private int minWaveDistance = 8; // Minimum cells between waves

        [Header("Visual Effects")]
        [SerializeField] private Material redMaterial;
        [SerializeField] private Material blueMaterial;
        [SerializeField] private Material yellowMaterial;
        [SerializeField] private Material greenMaterial;

        // Active waves
        private List<ActiveWave> activeWaves = new List<ActiveWave>();
        private bool isProcessingQueue = false;

        public bool IsAnimating => activeWaves.Count > 0;
        
        /// <summary>
        /// Returns true if a new wave can be started (enough gap from last wave)
        /// </summary>
        public bool CanStartNewWave()
        {
            if (activeWaves.Count == 0) return true;
            
            // Check if the last wave is far enough
            ActiveWave lastWave = activeWaves[activeWaves.Count - 1];
            return lastWave.currentPathIndex >= minWaveDistance;
        }

        private struct WaveRequest
        {
            public BlockColor color;
            public System.Action onComplete;
        }

        private class ActiveWave
        {
            public GameObject waveBlock;
            public int currentPathIndex;
            public BlockColor color;
        }

        /// <summary>
        /// Plays wave animation - only if there's enough gap
        /// </summary>
        public void PlayWaveAnimation(BlockColor color, System.Action onComplete)
        {
            // Directly start the wave (no queue)
            StartNewWave(new WaveRequest { color = color, onComplete = onComplete });

            if (!isProcessingQueue)
            {
                StartCoroutine(ProcessWaveQueue());
            }
        }

        private IEnumerator ProcessWaveQueue()
        {
            isProcessingQueue = true;

            while (activeWaves.Count > 0)
            {
                // Move all active waves
                MoveActiveWaves();

                yield return new WaitForSeconds(moveSpeed);
            }

            isProcessingQueue = false;
        }

        private void StartNewWave(WaveRequest request)
        {
            List<WavePosition> path = GeneratePerimeterPathWithEdges();
            if (path.Count == 0)
            {
                request.onComplete?.Invoke();
                return;
            }

            GameObject waveBlock = CreateWaveBlock(request.color);
            Vector3 startPos = GridToWorldPosition(path[0].position);
            waveBlock.transform.position = startPos;

            ActiveWave wave = new ActiveWave
            {
                waveBlock = waveBlock,
                currentPathIndex = 0,
                color = request.color
            };

            activeWaves.Add(wave);

            // Start coroutine to handle completion
            StartCoroutine(WaveCompletionTracker(wave, path, request.onComplete));
        }

        private IEnumerator WaveCompletionTracker(ActiveWave wave, List<WavePosition> path, System.Action onComplete)
        {
            // Wait until wave completes the path
            while (wave.currentPathIndex < path.Count && wave.waveBlock != null)
            {
                yield return null;
            }

            // Clean up
            if (wave.waveBlock != null)
            {
                Destroy(wave.waveBlock);
            }
            activeWaves.Remove(wave);

            onComplete?.Invoke();
        }

        private void MoveActiveWaves()
        {
            List<WavePosition> path = GeneratePerimeterPathWithEdges();

            for (int i = activeWaves.Count - 1; i >= 0; i--)
            {
                ActiveWave wave = activeWaves[i];

                if (wave.currentPathIndex < path.Count)
                {
                    // Move to next position
                    WavePosition wavePos = path[wave.currentPathIndex];
                    Vector3 worldPos = GridToWorldPosition(wavePos.position);
                    wave.waveBlock.transform.position = worldPos;

                    // Hit block at this position
                    TryHitBlockFromPosition(wavePos, wave.color);

                    wave.currentPathIndex++;
                }
            }
        }

        /// <summary>
        /// Tries to hit a matching block from current wave position
        /// </summary>
        private void TryHitBlockFromPosition(WavePosition wavePos, BlockColor color)
        {
            Vector2Int? targetPos = FindFirstMatchingBlock(wavePos, color);

            if (targetPos.HasValue)
            {
                HitSingleBlock(targetPos.Value);
            }
        }

        /// <summary>
        /// Finds the first block in direction and returns it ONLY if it matches the color
        /// </summary>
        private Vector2Int? FindFirstMatchingBlock(WavePosition wavePos, BlockColor color)
        {
            if (gridManager == null) return null;
            
            int gridWidth = gridManager.GridWidth;
            int gridHeight = gridManager.GridHeight;

            switch (wavePos.edge)
            {
                case EdgeType.Bottom:
                    for (int y = 0; y < gridHeight; y++)
                    {
                        Vector2Int checkPos = new Vector2Int(wavePos.position.x, y);
                        Block block = gridManager.GetBlock(checkPos);
                        if (block != null && !block.IsDestroyed)
                        {
                            return block.Color == color ? checkPos : null;
                        }
                    }
                    break;

                case EdgeType.Right:
                    for (int x = gridWidth - 1; x >= 0; x--)
                    {
                        Vector2Int checkPos = new Vector2Int(x, wavePos.position.y);
                        Block block = gridManager.GetBlock(checkPos);
                        if (block != null && !block.IsDestroyed)
                        {
                            return block.Color == color ? checkPos : null;
                        }
                    }
                    break;

                case EdgeType.Top:
                    for (int y = gridHeight - 1; y >= 0; y--)
                    {
                        Vector2Int checkPos = new Vector2Int(wavePos.position.x, y);
                        Block block = gridManager.GetBlock(checkPos);
                        if (block != null && !block.IsDestroyed)
                        {
                            return block.Color == color ? checkPos : null;
                        }
                    }
                    break;

                case EdgeType.Left:
                    for (int x = 0; x < gridWidth; x++)
                    {
                        Vector2Int checkPos = new Vector2Int(x, wavePos.position.y);
                        Block block = gridManager.GetBlock(checkPos);
                        if (block != null && !block.IsDestroyed)
                        {
                            return block.Color == color ? checkPos : null;
                        }
                    }
                    break;
            }

            return null;
        }

        /// <summary>
        /// Hits a single block at position
        /// </summary>
        private void HitSingleBlock(Vector2Int position)
        {
            if (gridManager == null) return;
            
            Block block = gridManager.GetBlock(position);
            if (block == null || block.IsDestroyed) return;

            GameObject blockObj = gridManager.GetBlockObject(position);
            if (blockObj != null)
            {
                BlockController controller = blockObj.GetComponent<BlockController>();
                if (controller != null)
                {
                    controller.OnBlockHit();
                }
            }

            if (block.IsDestroyed)
            {
                gridManager.RemoveBlock(position);
            }
        }

        /// <summary>
        /// Generates path around the grid perimeter
        /// </summary>
        private List<WavePosition> GeneratePerimeterPathWithEdges()
        {
            List<WavePosition> path = new List<WavePosition>();

            int gridWidth = gridManager != null ? gridManager.GridWidth : 8;
            int gridHeight = gridManager != null ? gridManager.GridHeight : 6;

            int minX = -borderOffset;
            int maxX = gridWidth - 1 + borderOffset;
            int minY = -borderOffset;
            int maxY = gridHeight - 1 + borderOffset;

            // Bottom edge (left to right)
            for (int x = 0; x < gridWidth; x++)
            {
                path.Add(new WavePosition(new Vector2Int(x, minY), EdgeType.Bottom));
            }

            // Right edge (bottom to top)
            for (int y = 0; y < gridHeight; y++)
            {
                path.Add(new WavePosition(new Vector2Int(maxX, y), EdgeType.Right));
            }

            // Top edge (right to left)
            for (int x = gridWidth - 1; x >= 0; x--)
            {
                path.Add(new WavePosition(new Vector2Int(x, maxY), EdgeType.Top));
            }

            // Left edge (top to bottom)
            for (int y = gridHeight - 1; y >= 0; y--)
            {
                path.Add(new WavePosition(new Vector2Int(minX, y), EdgeType.Left));
            }

            return path;
        }

        private Vector3 GridToWorldPosition(Vector2Int gridPos)
        {
            float x = gridPos.x * blockSpacing;
            float y = gridPos.y * blockSpacing;
            return new Vector3(x, y, -0.5f);
        }

        private GameObject CreateWaveBlock(BlockColor color)
        {
            GameObject waveBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waveBlock.name = $"WaveBlock_{color}";
            waveBlock.transform.localScale = Vector3.one * blockSize;

            var collider = waveBlock.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            var meshRenderer = waveBlock.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Material mat = GetMaterialForColor(color);
                if (mat != null)
                {
                    meshRenderer.material = new Material(mat);
                }
                else
                {
                    meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    meshRenderer.material.color = GetColorValue(color);
                }

                meshRenderer.material.EnableKeyword("_EMISSION");
                meshRenderer.material.SetColor("_EmissionColor", GetColorValue(color) * 1.5f);
            }

            return waveBlock;
        }

        private Material GetMaterialForColor(BlockColor color)
        {
            return color switch
            {
                BlockColor.Red => redMaterial,
                BlockColor.Blue => blueMaterial,
                BlockColor.Yellow => yellowMaterial,
                BlockColor.Green => greenMaterial,
                _ => null
            };
        }

        private Color GetColorValue(BlockColor color)
        {
            return color switch
            {
                BlockColor.Red => new Color(1f, 0.2f, 0.2f),
                BlockColor.Blue => new Color(0.2f, 0.4f, 1f),
                BlockColor.Yellow => new Color(1f, 1f, 0.2f),
                BlockColor.Green => new Color(0.2f, 1f, 0.3f),
                _ => Color.white
            };
        }

        public void StopAnimation()
        {
            StopAllCoroutines();
            
            // Clean up all active waves
            foreach (var wave in activeWaves)
            {
                if (wave.waveBlock != null)
                {
                    Destroy(wave.waveBlock);
                }
            }
            activeWaves.Clear();
            isProcessingQueue = false;
        }

        /// <summary>
        /// Edge types for wave position
        /// </summary>
        private enum EdgeType
        {
            Bottom,
            Right,
            Top,
            Left
        }

        /// <summary>
        /// Wave position with edge information
        /// </summary>
        private struct WavePosition
        {
            public Vector2Int position;
            public EdgeType edge;

            public WavePosition(Vector2Int pos, EdgeType e)
            {
                position = pos;
                edge = e;
            }
        }
    }
}
