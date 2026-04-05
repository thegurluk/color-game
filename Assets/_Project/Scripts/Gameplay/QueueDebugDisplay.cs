using UnityEngine;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Displays queue information on screen
    /// </summary>
    public class QueueDebugDisplay : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QueueManager queueManager;

        [Header("Display Settings")]
        [SerializeField] private TextMeshProUGUI currentColorText;
        [SerializeField] private TextMeshProUGUI queueText;

        private void OnEnable()
        {
            GameEvents.OnQueueUpdated += OnQueueUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnQueueUpdated -= OnQueueUpdated;
        }

        private void OnQueueUpdated(BlockColor[] queue)
        {
            if (queue == null || queue.Length == 0) return;

            // Show current color - bigger and clearer
            if (currentColorText != null)
            {
                BlockColor current = queue[0];
                currentColorText.text = $"<size=72>{current}</size>\n<size=36>Click the {current} button below!</size>";
                currentColorText.color = GetColorForBlock(current);
            }

            // Show upcoming queue
            if (queueText != null)
            {
                string queueStr = "NEXT: ";
                for (int i = 1; i < Mathf.Min(queue.Length, 5); i++)
                {
                    queueStr += GetColorEmoji(queue[i]) + " ";
                }
                queueText.text = queueStr;
            }
        }

        private string GetColorEmoji(BlockColor color)
        {
            return color switch
            {
                BlockColor.Red => "<color=red>■</color>",
                BlockColor.Blue => "<color=blue>■</color>",
                BlockColor.Yellow => "<color=yellow>■</color>",
                BlockColor.Green => "<color=green>■</color>",
                _ => "□"
            };
        }

        private Color GetColorForBlock(BlockColor blockColor)
        {
            return blockColor switch
            {
                BlockColor.Red => Color.red,
                BlockColor.Blue => Color.blue,
                BlockColor.Yellow => Color.yellow,
                BlockColor.Green => Color.green,
                _ => Color.white
            };
        }
    }
}
