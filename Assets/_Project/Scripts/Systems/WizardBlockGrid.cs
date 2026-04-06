using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Game.Core;
using Game.Configs;

namespace Game.Systems
{
    /// <summary>
    /// Manages wizard blocks around the main grid
    /// Spawns left, right, and top blocks when wizard appears
    /// </summary>
    public class WizardBlockGrid : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager mainGridManager;
        [SerializeField] private LevelConfig levelConfig;
        [SerializeField] private WizardEventManager wizardEventManager;

        [Header("Block Settings")]
        [SerializeField] private GameObject blockPrefab;
        [SerializeField] private float blockSpacing = 1.1f;
        [SerializeField] private float gapFromMainGrid = 4.6f; // Extra block spacing added (3.5 + 1.1)

        [Header("Wizard Block Config")]
        [SerializeField] private int leftColumns = 2;
        [SerializeField] private int rightColumns = 2;
        [SerializeField] private int topRows = 2;
        [SerializeField] private Vector2Int wizardBlockHitRange = new Vector2Int(1, 2);

        [Header("Rail Visual")]
        [SerializeField] private Color railColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        [SerializeField] private float railWidth = 0.8f;

        [Header("Visual")]
        [SerializeField] private Material redMaterial;
        [SerializeField] private Material blueMaterial;
        [SerializeField] private Material yellowMaterial;
        [SerializeField] private Material greenMaterial;

        // Rail objects
        private List<GameObject> railObjects = new List<GameObject>();

        // Block storage
        private Dictionary<Vector2Int, Block> leftBlocks = new Dictionary<Vector2Int, Block>();
        private Dictionary<Vector2Int, Block> rightBlocks = new Dictionary<Vector2Int, Block>();
        private Dictionary<Vector2Int, Block> topBlocks = new Dictionary<Vector2Int, Block>();

        private Dictionary<Vector2Int, GameObject> leftBlockObjects = new Dictionary<Vector2Int, GameObject>();
        private Dictionary<Vector2Int, GameObject> rightBlockObjects = new Dictionary<Vector2Int, GameObject>();
        private Dictionary<Vector2Int, GameObject> topBlockObjects = new Dictionary<Vector2Int, GameObject>();

        // Grid dimensions from main grid
        private int mainGridWidth => levelConfig != null ? levelConfig.GridWidth : 6;
        private int mainGridHeight => levelConfig != null ? levelConfig.GridHeight : 8;

        public enum WizardBlockArea { Left, Right, Top }

        /// <summary>
        /// Spawns all wizard blocks around the main grid
        /// </summary>
        public void SpawnSurroundingBlocks()
        {
            ClearAllBlocks();

            SpawnLeftBlocks();
            SpawnRightBlocks();
            SpawnTopBlocks();
            // Rail is now created by GridManager at game start

            Debug.Log($"Wizard blocks spawned: Left={leftBlocks.Count}, Right={rightBlocks.Count}, Top={topBlocks.Count}");
        }

        /// <summary>
        /// Creates a visual rail around the main grid where waves travel
        /// Rail is positioned between main grid and wizard blocks
        /// NOTE: This is now handled by GridManager at game start
        /// </summary>
        private void CreateRailVisual()
        {
            // Clear old rails
            foreach (var rail in railObjects)
            {
                if (rail != null) Destroy(rail);
            }
            railObjects.Clear();

            float railZ = 0.1f; // Slightly behind blocks

            // Wave travels at -1 and gridWidth grid positions (borderOffset=1)
            // Position rail exactly where wave travels: 1 unit from main grid edge
            float waveOffset = 1f * blockSpacing; // Wave is 1 grid unit from main grid
            float actualRailWidth = 1.0f; // Thin rail showing wave path

            // Left rail (vertical) - where wave travels on left side
            CreateRailSegment(
                new Vector3(-waveOffset, (mainGridHeight - 1) * blockSpacing / 2f, railZ),
                new Vector3(actualRailWidth, mainGridHeight * blockSpacing + waveOffset * 2, 0.1f),
                "LeftRail"
            );

            // Right rail (vertical) - where wave travels on right side
            CreateRailSegment(
                new Vector3(mainGridWidth * blockSpacing - blockSpacing + waveOffset, (mainGridHeight - 1) * blockSpacing / 2f, railZ),
                new Vector3(actualRailWidth, mainGridHeight * blockSpacing + waveOffset * 2, 0.1f),
                "RightRail"
            );

            // Top rail (horizontal) - where wave travels on top
            CreateRailSegment(
                new Vector3((mainGridWidth - 1) * blockSpacing / 2f, mainGridHeight * blockSpacing - blockSpacing + waveOffset, railZ),
                new Vector3(mainGridWidth * blockSpacing + waveOffset * 2, actualRailWidth, 0.1f),
                "TopRail"
            );

            // Bottom rail (horizontal) - where wave travels on bottom
            CreateRailSegment(
                new Vector3((mainGridWidth - 1) * blockSpacing / 2f, -waveOffset, railZ),
                new Vector3(mainGridWidth * blockSpacing + waveOffset * 2, actualRailWidth, 0.1f),
                "BottomRail"
            );
        }

        private void CreateRailSegment(Vector3 position, Vector3 scale, string name)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.parent = transform;
            rail.transform.position = position;
            rail.transform.localScale = scale;

            // Remove collider
            var collider = rail.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            // Set material
            var renderer = rail.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                renderer.material.color = railColor;
            }

            railObjects.Add(rail);
        }

        private void SpawnLeftBlocks()
        {
            // Left blocks: 2 columns x 8 rows (same height as main grid)
            // Main grid left edge is at x=0, so left wizard blocks start further left
            // Wave travels at x = -1.1 (borderOffset=1), so wizard blocks must be at x < -2.2
            float leftStartX = -3.3f; // 3 block spacings to the left of main grid origin

            for (int x = 0; x < leftColumns; x++)
            {
                for (int y = 0; y < mainGridHeight; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    Block block = CreateWizardBlock(pos);
                    leftBlocks[pos] = block;

                    // World position: x=1 is closer to main grid, x=0 is further left
                    float worldX = leftStartX - (leftColumns - 1 - x) * blockSpacing;
                    float worldY = y * blockSpacing;
                    GameObject blockObj = CreateBlockVisual(block, new Vector3(worldX, worldY, 0));
                    leftBlockObjects[pos] = blockObj;
                }
            }
        }

        private void SpawnRightBlocks()
        {
            // Right blocks: 2 columns x 8 rows
            // Main grid right edge is at x = (gridWidth-1)*blockSpacing = 5*1.1 = 5.5
            // Wave travels at x = 6.6 (gridWidth*spacing), so wizard blocks must be at x > 7.7
            float rightStartX = (mainGridWidth + 2) * blockSpacing; // 2 block spacings after main grid right edge

            for (int x = 0; x < rightColumns; x++)
            {
                for (int y = 0; y < mainGridHeight; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    Block block = CreateWizardBlock(pos);
                    rightBlocks[pos] = block;

                    // World position: x=0 is closer to main grid, x=1 is further right
                    float worldX = rightStartX + x * blockSpacing;
                    float worldY = y * blockSpacing;
                    GameObject blockObj = CreateBlockVisual(block, new Vector3(worldX, worldY, 0));
                    rightBlockObjects[pos] = blockObj;
                }
            }
        }

        private void SpawnTopBlocks()
        {
            // Top blocks: 6 columns x 2 rows (same width as main grid)
            // Main grid top edge is at y = (gridHeight-1)*blockSpacing = 7*1.1 = 7.7
            // Wave travels at y = 8.8 (gridHeight*spacing), so wizard blocks must be at y > 9.9
            float topStartY = (mainGridHeight + 2) * blockSpacing; // 2 block spacings above main grid top edge

            for (int x = 0; x < mainGridWidth; x++)
            {
                for (int y = 0; y < topRows; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    Block block = CreateWizardBlock(pos);
                    topBlocks[pos] = block;

                    // World position: y=0 is closer to main grid, y=1 is further up
                    float worldX = x * blockSpacing;
                    float worldY = topStartY + y * blockSpacing;
                    GameObject blockObj = CreateBlockVisual(block, new Vector3(worldX, worldY, 0));
                    topBlockObjects[pos] = blockObj;
                }
            }
        }

        private Block CreateWizardBlock(Vector2Int gridPos)
        {
            // Random color (equal distribution)
            BlockColor[] colors = { BlockColor.Red, BlockColor.Blue, BlockColor.Yellow, BlockColor.Green };
            BlockColor color = colors[Random.Range(0, colors.Length)];

            // Random hit value
            int hit = Random.Range(wizardBlockHitRange.x, wizardBlockHitRange.y + 1);

            return new Block(color, hit, gridPos, true); // isWizardBlock = true
        }

        private GameObject CreateBlockVisual(Block block, Vector3 position)
        {
            GameObject blockObj;

            if (blockPrefab != null)
            {
                blockObj = Instantiate(blockPrefab, position, Quaternion.identity, transform);
            }
            else
            {
                blockObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blockObj.transform.position = position;
                blockObj.transform.parent = transform;
            }

            blockObj.name = $"WizardBlock_{block.Color}_{block.CurrentHit}";

            // Setup visual
            var meshRenderer = blockObj.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Material mat = GetMaterialForColor(block.Color);
                if (mat != null)
                {
                    meshRenderer.material = new Material(mat);
                }
                else
                {
                    meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    meshRenderer.material.color = GetColorValue(block.Color);
                }
            }

            // Note: We use our own hit text instead of BlockController for wizard blocks
            // This avoids dependency on BlockData ScriptableObject

            // Add hit text
            CreateHitText(blockObj, block.CurrentHit);

            return blockObj;
        }

        private void CreateHitText(GameObject blockObj, int hitValue)
        {
            // Create TextMesh for hit display (same size as main grid blocks)
            GameObject textObj = new GameObject("HitText");
            textObj.transform.SetParent(blockObj.transform);
            textObj.transform.localPosition = new Vector3(0, 0, -0.6f);
            textObj.transform.localScale = Vector3.one * 0.15f; // Smaller scale

            var textMesh = textObj.AddComponent<TextMesh>();
            textMesh.text = hitValue.ToString();
            textMesh.fontSize = 32; // Smaller font
            textMesh.alignment = TextAlignment.Center;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = Color.white;
            textMesh.characterSize = 0.5f;
        }

        /// <summary>
        /// Gets total hits of all wizard blocks
        /// </summary>
        public int GetTotalHits()
        {
            int total = 0;

            foreach (var block in leftBlocks.Values)
                if (block != null && !block.IsDestroyed) total += block.CurrentHit;

            foreach (var block in rightBlocks.Values)
                if (block != null && !block.IsDestroyed) total += block.CurrentHit;

            foreach (var block in topBlocks.Values)
                if (block != null && !block.IsDestroyed) total += block.CurrentHit;

            return total;
        }

        /// <summary>
        /// Gets remaining hits (current wizard HP)
        /// </summary>
        public int GetRemainingHits()
        {
            return GetTotalHits();
        }

        /// <summary>
        /// Check if any wizard blocks remain
        /// </summary>
        public bool HasWizardBlocks()
        {
            foreach (var block in leftBlocks.Values)
                if (block != null && !block.IsDestroyed) return true;

            foreach (var block in rightBlocks.Values)
                if (block != null && !block.IsDestroyed) return true;

            foreach (var block in topBlocks.Values)
                if (block != null && !block.IsDestroyed) return true;

            return false;
        }

        /// <summary>
        /// Apply penalty to remaining blocks (multiply hits)
        /// </summary>
        public void ApplyPenalty(int multiplier)
        {
            Debug.Log($"ApplyPenalty called with multiplier: {multiplier}");
            ApplyPenaltyToArea(leftBlocks, leftBlockObjects, multiplier, "Left");
            ApplyPenaltyToArea(rightBlocks, rightBlockObjects, multiplier, "Right");
            ApplyPenaltyToArea(topBlocks, topBlockObjects, multiplier, "Top");
        }

        private void ApplyPenaltyToArea(Dictionary<Vector2Int, Block> blocks, Dictionary<Vector2Int, GameObject> objects, int multiplier, string areaName)
        {
            int count = 0;
            foreach (var kvp in blocks)
            {
                Block block = kvp.Value;
                if (block != null && !block.IsDestroyed)
                {
                    int oldHit = block.CurrentHit;
                    block.MultiplyHit(multiplier);
                    int newHit = block.CurrentHit;
                    count++;
                    Debug.Log($"{areaName} block at {kvp.Key}: {oldHit} -> {newHit}");

                    // Update visual
                    if (objects.TryGetValue(kvp.Key, out GameObject blockObj))
                    {
                        // Find HitText child object
                        Transform hitTextTransform = blockObj.transform.Find("HitText");
                        if (hitTextTransform != null)
                        {
                            // Try TextMesh first
                            var textMesh = hitTextTransform.GetComponent<TextMesh>();
                            if (textMesh != null)
                            {
                                textMesh.text = newHit.ToString();
                                Debug.Log($"Updated TextMesh to: {textMesh.text}");
                            }
                            else
                            {
                                // Try TextMeshPro
                                var tmpText = hitTextTransform.GetComponent<TextMeshPro>();
                                if (tmpText != null)
                                {
                                    tmpText.text = newHit.ToString();
                                    Debug.Log($"Updated TMP to: {tmpText.text}");
                                }
                                else
                                {
                                    // Try TextMeshProUGUI (UI version)
                                    var tmpuiText = hitTextTransform.GetComponent<TextMeshProUGUI>();
                                    if (tmpuiText != null)
                                    {
                                        tmpuiText.text = newHit.ToString();
                                        Debug.Log($"Updated TMPUI to: {tmpuiText.text}");
                                    }
                                    else
                                    {
                                        Debug.LogWarning($"No text component found on HitText at {kvp.Key}");
                                    }
                                }
                            }
                        }
                        else
                        {
                            Debug.LogWarning($"No HitText child found for block at {kvp.Key}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"No GameObject found for block at {kvp.Key}");
                    }
                }
            }
            Debug.Log($"{areaName} area: {count} blocks penalized");
        }

        private void UpdateBlockText(Vector2Int pos, Dictionary<Vector2Int, Block> blocks, int newHit)
        {
            Dictionary<Vector2Int, GameObject> objects = null;
            if (blocks == leftBlocks) objects = leftBlockObjects;
            else if (blocks == rightBlocks) objects = rightBlockObjects;
            else if (blocks == topBlocks) objects = topBlockObjects;

            if (objects != null && objects.TryGetValue(pos, out GameObject blockObj))
            {
                var textMesh = blockObj.GetComponentInChildren<TextMesh>();
                if (textMesh != null)
                {
                    textMesh.text = newHit.ToString();
                }
            }
        }

        /// <summary>
        /// Clears all wizard blocks
        /// </summary>
        public void ClearAllBlocks()
        {
            ClearBlockArea(leftBlockObjects);
            ClearBlockArea(rightBlockObjects);
            ClearBlockArea(topBlockObjects);

            leftBlocks.Clear();
            rightBlocks.Clear();
            topBlocks.Clear();

            // Clear rails
            foreach (var rail in railObjects)
            {
                if (rail != null) Destroy(rail);
            }
            railObjects.Clear();
        }

        private void ClearBlockArea(Dictionary<Vector2Int, GameObject> blockObjects)
        {
            foreach (var obj in blockObjects.Values)
            {
                if (obj != null) Destroy(obj);
            }
            blockObjects.Clear();
        }

        /// <summary>
        /// Gets block at wizard grid position
        /// </summary>
        public Block GetBlock(WizardBlockArea area, Vector2Int position)
        {
            var blocks = area switch
            {
                WizardBlockArea.Left => leftBlocks,
                WizardBlockArea.Right => rightBlocks,
                WizardBlockArea.Top => topBlocks,
                _ => null
            };

            if (blocks != null && blocks.TryGetValue(position, out Block block))
            {
                return block;
            }
            return null;
        }

        /// <summary>
        /// Gets block GameObject at position
        /// </summary>
        public GameObject GetBlockObject(WizardBlockArea area, Vector2Int position)
        {
            var objects = area switch
            {
                WizardBlockArea.Left => leftBlockObjects,
                WizardBlockArea.Right => rightBlockObjects,
                WizardBlockArea.Top => topBlockObjects,
                _ => null
            };

            if (objects != null && objects.TryGetValue(position, out GameObject obj))
            {
                return obj;
            }
            return null;
        }

        /// <summary>
        /// Removes block at position
        /// </summary>
        public void RemoveBlock(WizardBlockArea area, Vector2Int position)
        {
            Dictionary<Vector2Int, Block> blocks = null;
            Dictionary<Vector2Int, GameObject> objects = null;

            switch (area)
            {
                case WizardBlockArea.Left:
                    blocks = leftBlocks;
                    objects = leftBlockObjects;
                    break;
                case WizardBlockArea.Right:
                    blocks = rightBlocks;
                    objects = rightBlockObjects;
                    break;
                case WizardBlockArea.Top:
                    blocks = topBlocks;
                    objects = topBlockObjects;
                    break;
            }

            if (blocks != null && objects != null)
            {
                if (objects.TryGetValue(position, out GameObject obj))
                {
                    Destroy(obj);
                    objects.Remove(position);
                }
                blocks.Remove(position);
            }

            // Notify wizard event manager
            if (wizardEventManager != null)
            {
                wizardEventManager.OnWizardBlockHit(1);
            }
        }

        /// <summary>
        /// Check if color exists in wizard blocks
        /// </summary>
        public bool HasColorOnBoard(BlockColor color)
        {
            foreach (var block in leftBlocks.Values)
                if (block != null && !block.IsDestroyed && block.Color == color) return true;

            foreach (var block in rightBlocks.Values)
                if (block != null && !block.IsDestroyed && block.Color == color) return true;

            foreach (var block in topBlocks.Values)
                if (block != null && !block.IsDestroyed && block.Color == color) return true;

            return false;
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
    }
}
