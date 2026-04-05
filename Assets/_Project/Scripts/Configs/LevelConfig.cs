using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Configuration for level generation
    /// </summary>
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Game/Config/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Grid Settings")]
        [SerializeField] private int gridWidth = 6;
        [SerializeField] private int gridHeight = 8;
        [SerializeField] private float blockSpacing = 1.1f;

        [Header("Color Distribution (must total 100%)")]
        [Range(0, 100)][SerializeField] private float redPercentage = 30f;
        [Range(0, 100)][SerializeField] private float bluePercentage = 25f;
        [Range(0, 100)][SerializeField] private float yellowPercentage = 25f;
        [Range(0, 100)][SerializeField] private float greenPercentage = 20f;

        [Header("Cluster Settings")]
        [SerializeField] private int minClusterSize = 2;
        [SerializeField] private int maxClusterSize = 3;
        [SerializeField][Range(0f, 1f)] private float clusterProbability = 0.6f;

        [Header("Hit Distribution (Distance-based Gradient)")]
        [SerializeField] private Vector2Int outerHitRange = new Vector2Int(1, 2);
        [SerializeField] private Vector2Int layer2HitRange = new Vector2Int(2, 3);
        [SerializeField] private Vector2Int layer3HitRange = new Vector2Int(3, 4);
        [SerializeField] private Vector2Int layer4HitRange = new Vector2Int(4, 5);
        [SerializeField] private Vector2Int centerHitRange = new Vector2Int(5, 6);

        // Properties
        public int GridWidth => gridWidth;
        public int GridHeight => gridHeight;
        public float BlockSpacing => blockSpacing;
        public int TotalBlocks => gridWidth * gridHeight;

        public float RedPercentage => redPercentage;
        public float BluePercentage => bluePercentage;
        public float YellowPercentage => yellowPercentage;
        public float GreenPercentage => greenPercentage;

        public int MinClusterSize => minClusterSize;
        public int MaxClusterSize => maxClusterSize;
        public float ClusterProbability => clusterProbability;

        /// <summary>
        /// Returns hit range based on distance from edge
        /// </summary>
        public Vector2Int GetHitRangeForDistance(int distanceFromEdge)
        {
            return distanceFromEdge switch
            {
                0 => outerHitRange,
                1 => layer2HitRange,
                2 => layer3HitRange,
                3 => layer4HitRange,
                _ => centerHitRange
            };
        }

        private void OnValidate()
        {
            // Ensure percentages total 100%
            float total = redPercentage + bluePercentage + yellowPercentage + greenPercentage;
            if (Mathf.Abs(total - 100f) > 0.01f)
            {
                Debug.LogWarning($"Color percentages total {total}%, should be 100%");
            }
        }
    }
}
