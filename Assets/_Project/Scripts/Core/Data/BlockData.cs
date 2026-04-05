using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// ScriptableObject data for each block color
    /// </summary>
    [CreateAssetMenu(fileName = "BlockData_", menuName = "Game/Block Data")]
    public class BlockData : ScriptableObject
    {
        [Header("Block Settings")]
        [SerializeField] private BlockColor blockColor;
        [SerializeField] private Material blockMaterial;
        [SerializeField] private float baseSpawnWeight = 1f;

        [Header("Visual Settings")]
        [SerializeField] private UnityEngine.Color highlightColor = UnityEngine.Color.white;
        [SerializeField] private GameObject particleEffectPrefab;

        public BlockColor BlockColorType => blockColor;
        public Material Material => blockMaterial;
        public float BaseSpawnWeight => baseSpawnWeight;
        public UnityEngine.Color HighlightColor => highlightColor;
        public GameObject ParticleEffect => particleEffectPrefab;
    }
}
