using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// General game configuration
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Game/Config/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Queue Settings")]
        [SerializeField] private int queueSize = 8;

        [Header("Anti-Frustration Rules")]
        [SerializeField] private int maxSameColorInRow = 3;
        [SerializeField] private int forcedSpawnAfterTurns = 5;

        [Header("Wizard Trigger")]
        [Range(0f, 1f)]
        [SerializeField] private float wizardTriggerPercent = 0.6f; // 60% cleared

        [Header("Spawn Weights Base")]
        [SerializeField] private float baseWeightAddition = 2f;

        [Header("Animation & Feedback")]
        [SerializeField] private float blockDestroyDelay = 0.3f;
        [SerializeField] private float matchFeedbackDuration = 0.2f;

        // Properties
        public int QueueSize => queueSize;
        public int MaxSameColorInRow => maxSameColorInRow;
        public int ForcedSpawnAfterTurns => forcedSpawnAfterTurns;
        public float WizardTriggerPercent => wizardTriggerPercent;
        public float BaseWeightAddition => baseWeightAddition;
        public float BlockDestroyDelay => blockDestroyDelay;
        public float MatchFeedbackDuration => matchFeedbackDuration;

        private void OnValidate()
        {
            if (queueSize < 1)
            {
                queueSize = 1;
                Debug.LogWarning("Queue size must be at least 1");
            }

            if (maxSameColorInRow < 2)
            {
                maxSameColorInRow = 2;
                Debug.LogWarning("Max same color in row must be at least 2");
            }
        }
    }
}
