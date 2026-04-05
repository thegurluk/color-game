using UnityEngine;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Displays remaining blocks and queue state
    /// </summary>
    public class InventoryDisplay : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI remainingText;
        [SerializeField] private TextMeshProUGUI queueText;
        [SerializeField] private RectTransform progressBar;

        [Header("Colors")]
        [SerializeField] private Color safeColor = Color.green;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color dangerColor = Color.red;

        private float maxWidth;

        private void Start()
        {
            if (progressBar != null)
                maxWidth = progressBar.sizeDelta.x;
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated += OnInventoryUpdated;
            GameEvents.OnQueueUpdated += OnQueueUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= OnInventoryUpdated;
            GameEvents.OnQueueUpdated -= OnQueueUpdated;
        }

        private void OnInventoryUpdated(int remaining, int total)
        {
            if (remainingText != null)
            {
                remainingText.text = $"🎯 {remaining}";

                // Color based on percentage
                float percent = (float)remaining / total;
                if (percent > 0.5f)
                    remainingText.color = safeColor;
                else if (percent > 0.2f)
                    remainingText.color = warningColor;
                else
                    remainingText.color = dangerColor;
            }

            // Update progress bar
            if (progressBar != null)
            {
                float percent = (float)remaining / total;
                progressBar.sizeDelta = new Vector2(maxWidth * percent, progressBar.sizeDelta.y);
            }
        }

        private void OnQueueUpdated(BlockColor[] queue)
        {
            if (queueText == null || queue == null) return;

            // Count each color
            int red = 0, blue = 0, yellow = 0, green = 0;
            foreach (var c in queue)
            {
                switch (c)
                {
                    case BlockColor.Red: red++; break;
                    case BlockColor.Blue: blue++; break;
                    case BlockColor.Yellow: yellow++; break;
                    case BlockColor.Green: green++; break;
                }
            }

            // Display with emoji
            queueText.text = $"<color=red>●{red}</color> <color=blue>●{blue}</color> <color=yellow>●{yellow}</color> <color=green>●{green}</color>";
        }
    }
}
