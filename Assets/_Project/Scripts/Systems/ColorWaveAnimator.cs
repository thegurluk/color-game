using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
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
        [SerializeField] private WizardBlockGrid wizardBlockGrid;
        [SerializeField] private WizardEventManager wizardEventManager;

        [Header("Wave Block Settings")]
        [SerializeField] private float blockSize = 0.8f; // Slightly smaller to fit in rail
        [SerializeField] private float blockSpacing = 1.1f;

        [Header("Animation Settings")]
        [SerializeField] private float moveSpeed = 0.05f; // Time per grid cell
        [SerializeField] private int borderOffset = 1; // 1 grid unit outside main grid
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
        /// Handles both main grid and wizard blocks
        /// Priority: Wizard blocks first (if active or must clear), then main grid
        /// </summary>
        private void TryHitBlockFromPosition(WavePosition wavePos, BlockColor color)
        {
            // Check if wizard blocks should be hit (active wizard OR must clear after escape)
            bool shouldHitWizardBlocks = wizardEventManager != null && wizardEventManager.HasWizardBlocksToHit;

            // Try wizard blocks first if needed
            if (shouldHitWizardBlocks && wizardBlockGrid != null)
            {
                if (TryHitWizardBlock(wavePos, color))
                {
                    return; // Hit a wizard block, don't check main grid
                }
            }

            // If main grid is frozen, don't hit it (wizard active or must clear wizard blocks)
            if (gridManager != null && gridManager.IsMainGridFrozen)
            {
                return;
            }

            // Try main grid
            Vector2Int? targetPos = FindFirstMatchingBlock(wavePos, color);

            if (targetPos.HasValue)
            {
                HitSingleBlock(targetPos.Value);
            }
        }

        /// <summary>
        /// Tries to hit wizard blocks based on wave position
        /// Returns true if a block was hit
        /// </summary>
        private bool TryHitWizardBlock(WavePosition wavePos, BlockColor color)
        {
            if (wizardBlockGrid == null) return false;

            // Based on edge, determine which wizard block area to check
            switch (wavePos.edge)
            {
                case EdgeType.Bottom:
                    // Wave is at bottom - no wizard blocks at bottom
                    return false;

                case EdgeType.Left:
                    // Wave is at left edge - check LEFT wizard blocks
                    // Look from left edge toward center (right direction)
                    return TryHitWizardBlockInArea(WizardBlockGrid.WizardBlockArea.Left, wavePos.position.y, color);

                case EdgeType.Right:
                    // Wave is at right edge - check RIGHT wizard blocks
                    // Look from right edge toward center (left direction)
                    return TryHitWizardBlockInArea(WizardBlockGrid.WizardBlockArea.Right, wavePos.position.y, color);

                case EdgeType.Top:
                    // Wave is at top edge - check TOP wizard blocks
                    // Look from top toward center (down direction)
                    return TryHitWizardBlockInArea(WizardBlockGrid.WizardBlockArea.Top, wavePos.position.x, color);
            }

            return false;
        }

        /// <summary>
        /// Attempts to hit a wizard block in specified area
        /// Wave hits the block closest to main grid first
        /// </summary>
        private bool TryHitWizardBlockInArea(WizardBlockGrid.WizardBlockArea area, int rowOrColumn, BlockColor color)
        {
            if (wizardBlockGrid == null) return false;

            // Wave hits block closest to main grid first:
            // - Left blocks: wave comes from right, so x=1 (inner) first, then x=0 (outer)
            // - Right blocks: wave comes from left, so x=0 (inner) first, then x=1 (outer)
            // - Top blocks: wave comes from bottom, so y=0 (inner) first, then y=1 (outer)

            int maxIndex = 2; // 2 columns/rows

            // Determine iteration order based on area
            int start, end, step;
            if (area == WizardBlockGrid.WizardBlockArea.Left)
            {
                // Left: x=1 (inner/closer to main grid) first
                start = maxIndex - 1;
                end = -1;
                step = -1;
            }
            else
            {
                // Right and Top: x=0 or y=0 (inner/closer to main grid) first
                start = 0;
                end = maxIndex;
                step = 1;
            }

            for (int i = start; i != end; i += step)
            {
                Vector2Int pos;
                if (area == WizardBlockGrid.WizardBlockArea.Top)
                {
                    pos = new Vector2Int(rowOrColumn, i);
                }
                else
                {
                    pos = new Vector2Int(i, rowOrColumn);
                }

                Block block = wizardBlockGrid.GetBlock(area, pos);
                if (block != null && !block.IsDestroyed)
                {
                    // Found a block - check if color matches
                    if (block.Color == color)
                    {
                        // Hit this block
                        block.Hit();

                        // Update visual
                        UpdateWizardBlockVisual(area, pos, block);

                        // Notify for HP update (always, whether destroyed or not)
                        if (wizardEventManager != null)
                        {
                            wizardEventManager.OnWizardBlockHit(1);
                        }

                        if (block.IsDestroyed)
                        {
                            wizardBlockGrid.RemoveBlock(area, pos);
                        }
                        return true;
                    }
                    else
                    {
                        // First block doesn't match - stop looking
                        return false;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Updates wizard block visual after hit
        /// </summary>
        private void UpdateWizardBlockVisual(WizardBlockGrid.WizardBlockArea area, Vector2Int pos, Block block)
        {
            Debug.Log($"UpdateWizardBlockVisual called: area={area}, pos={pos}, hit={block.CurrentHit}");
            
            GameObject blockObj = wizardBlockGrid.GetBlockObject(area, pos);
            if (blockObj == null)
            {
                Debug.LogWarning($"GetBlockObject returned null for {area} at {pos}");
                return;
            }

            if (block.IsDestroyed)
            {
                // Block destroyed - hide or destroy visual
                Debug.Log($"Block destroyed, hiding visual at {pos}");
                blockObj.SetActive(false);
            }
            else
            {
                // Update hit text
                Transform hitTextTransform = blockObj.transform.Find("HitText");
                if (hitTextTransform != null)
                {
                    // Try TextMesh
                    var textMesh = hitTextTransform.GetComponent<TextMesh>();
                    if (textMesh != null)
                    {
                        textMesh.text = block.CurrentHit.ToString();
                        Debug.Log($"Updated TextMesh to {block.CurrentHit}");
                    }
                    else
                    {
                        // Try TextMeshPro
                        var tmpText = hitTextTransform.GetComponent<TextMeshPro>();
                        if (tmpText != null)
                        {
                            tmpText.text = block.CurrentHit.ToString();
                            Debug.Log($"Updated TMP to {block.CurrentHit}");
                        }
                        else
                        {
                            Debug.LogWarning($"No TextMesh or TMP found on HitText at {pos}");
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"No HitText child found at {pos}");
                }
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
        /// Wave travels between main grid and wizard blocks (in the gap)
        /// </summary>
        private List<WavePosition> GeneratePerimeterPathWithEdges()
        {
            List<WavePosition> path = new List<WavePosition>();

            int gridWidth = gridManager != null ? gridManager.GridWidth : 6;
            int gridHeight = gridManager != null ? gridManager.GridHeight : 8;

            // Wave always goes around MAIN GRID only (between main grid and wizard blocks)
            int minX = -borderOffset;
            int maxX = gridWidth - 1 + borderOffset;
            int minY = -borderOffset;
            int maxY = gridHeight - 1 + borderOffset;

            // Bottom edge (left to right)
            for (int x = minX; x <= maxX; x++)
            {
                path.Add(new WavePosition(new Vector2Int(x, minY), EdgeType.Bottom));
            }

            // Right edge (bottom to top)
            for (int y = minY; y <= maxY; y++)
            {
                path.Add(new WavePosition(new Vector2Int(maxX, y), EdgeType.Right));
            }

            // Top edge (right to left)
            for (int x = maxX; x >= minX; x--)
            {
                path.Add(new WavePosition(new Vector2Int(x, maxY), EdgeType.Top));
            }

            // Left edge (top to bottom)
            for (int y = maxY; y >= minY; y--)
            {
                path.Add(new WavePosition(new Vector2Int(minX, y), EdgeType.Left));
            }

            return path;
        }

        private Vector3 GridToWorldPosition(Vector2Int gridPos)
        {
            // Wave travels 2 units outside main grid (borderOffset = 2)
            // This positions wave between main grid and wizard blocks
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
