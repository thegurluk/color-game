using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Configuration for wizard event system
    /// </summary>
    [CreateAssetMenu(fileName = "WizardConfig", menuName = "Game/Config/Wizard Config")]
    public class WizardConfig : ScriptableObject
    {
        [Header("Wizard Block Area")]
        [SerializeField] private Vector2Int blockAreaSize = new Vector2Int(4, 3); // 4x3 or 3x3

        [Header("Wizard Block Settings")]
        [SerializeField] private Vector2Int wizardBlockHitRange = new Vector2Int(2, 3);
        [SerializeField] private int dominantColorsCount = 2; // Use top 2 colors

        [Header("Timer Settings")]
        [SerializeField] private float minTimerDuration = 12f;
        [SerializeField] private float maxTimerDuration = 15f;

        [Header("Fail Penalty")]
        [SerializeField] private int failHitMultiplier = 2;

        [Header("Rewards")]
        [SerializeField] private int minDiamondReward = 10;
        [SerializeField] private int maxDiamondReward = 20;

        [Header("Spawn Weight Adjustment During Wizard")]
        [SerializeField] private float normalHitWeightMultiplier = 0.6f;
        [SerializeField] private float wizardHitWeightMultiplier = 1.4f;

        // Properties
        public Vector2Int BlockAreaSize => blockAreaSize;
        public Vector2Int WizardBlockHitRange => wizardBlockHitRange;
        public int DominantColorsCount => dominantColorsCount;
        public float MinTimerDuration => minTimerDuration;
        public float MaxTimerDuration => maxTimerDuration;
        public int FailHitMultiplier => failHitMultiplier;
        public int MinDiamondReward => minDiamondReward;
        public int MaxDiamondReward => maxDiamondReward;
        public float NormalHitWeightMultiplier => normalHitWeightMultiplier;
        public float WizardHitWeightMultiplier => wizardHitWeightMultiplier;

        /// <summary>
        /// Returns random timer duration
        /// </summary>
        public float GetRandomTimerDuration()
        {
            return Random.Range(minTimerDuration, maxTimerDuration);
        }

        /// <summary>
        /// Returns random hit value for wizard blocks
        /// </summary>
        public int GetRandomWizardBlockHit()
        {
            return Random.Range(wizardBlockHitRange.x, wizardBlockHitRange.y + 1);
        }

        /// <summary>
        /// Returns random diamond reward
        /// </summary>
        public int GetRandomDiamondReward()
        {
            return Random.Range(minDiamondReward, maxDiamondReward + 1);
        }

        private void OnValidate()
        {
            if (blockAreaSize.x < 2) blockAreaSize.x = 2;
            if (blockAreaSize.y < 2) blockAreaSize.y = 2;

            if (minTimerDuration < 5f) minTimerDuration = 5f;
            if (maxTimerDuration < minTimerDuration) maxTimerDuration = minTimerDuration;
        }
    }
}
