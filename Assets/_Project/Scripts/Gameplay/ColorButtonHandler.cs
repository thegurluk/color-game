using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Handles color button interactions
    /// New system: Player can click ANY color in the queue
    /// </summary>
    public class ColorButtonHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QueueManager queueManager;
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private ColorWaveAnimator waveAnimator;
        [SerializeField] private GridManager gridManager;

        [Header("Color Buttons")]
        [SerializeField] private Button redButton;
        [SerializeField] private Button blueButton;
        [SerializeField] private Button yellowButton;
        [SerializeField] private Button greenButton;

        [Header("Button Visuals")]
        [SerializeField] private Image redButtonImage;
        [SerializeField] private Image blueButtonImage;
        [SerializeField] private Image yellowButtonImage;
        [SerializeField] private Image greenButtonImage;

        [Header("Inventory Display")]
        [SerializeField] private TextMeshProUGUI remainingBlocksText;
        [SerializeField] private TextMeshProUGUI queueDisplayText;

        private bool inputEnabled = true;

        private void Start()
        {
            SetupButtonListeners();
            
            // Enable all buttons at start
            EnableAllButtons();
        }

        private void OnEnable()
        {
            GameEvents.OnQueueUpdated += OnQueueUpdated;
            GameEvents.OnInventoryUpdated += OnInventoryUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnQueueUpdated -= OnQueueUpdated;
            GameEvents.OnInventoryUpdated -= OnInventoryUpdated;
        }

        private void EnableAllButtons()
        {
            if (redButton != null) redButton.interactable = true;
            if (blueButton != null) blueButton.interactable = true;
            if (yellowButton != null) yellowButton.interactable = true;
            if (greenButton != null) greenButton.interactable = true;
        }

        private void SetupButtonListeners()
        {
            if (redButton != null)
                redButton.onClick.AddListener(() => OnColorButtonClicked(BlockColor.Red));

            if (blueButton != null)
                blueButton.onClick.AddListener(() => OnColorButtonClicked(BlockColor.Blue));

            if (yellowButton != null)
                yellowButton.onClick.AddListener(() => OnColorButtonClicked(BlockColor.Yellow));

            if (greenButton != null)
                greenButton.onClick.AddListener(() => OnColorButtonClicked(BlockColor.Green));
        }

        /// <summary>
        /// Called when a color button is clicked
        /// </summary>
        private void OnColorButtonClicked(BlockColor clickedColor)
        {
            if (!inputEnabled) return;
            if (waveAnimator != null && waveAnimator.IsAnimating) return;

            // Check if this color is in the queue
            if (!queueManager.HasColor(clickedColor))
            {
                Debug.Log($"{clickedColor} is not in your queue!");
                return;
            }

            // Check if player has blocks remaining
            if (playerInventory != null && !playerInventory.CanPlay())
            {
                Debug.Log("No blocks remaining!");
                return;
            }

            // Check if this color exists on the grid
            if (!gridManager.HasColorOnBoard(clickedColor))
            {
                Debug.Log($"No {clickedColor} blocks on the grid!");
                return;
            }

            // Disable input during animation
            inputEnabled = false;

            // Use the block from inventory
            if (playerInventory != null)
            {
                playerInventory.UseBlock(clickedColor);
            }

            // Use the color from queue (removes and adds new)
            queueManager.UseColor(clickedColor);

            GameEvents.ColorSelected(clickedColor);

            // Play wave animation
            if (waveAnimator != null)
            {
                waveAnimator.PlayWaveAnimation(clickedColor, () =>
                {
                    inputEnabled = true;
                    CheckWinCondition();
                });
            }
            else
            {
                inputEnabled = true;
                CheckWinCondition();
            }
        }

        /// <summary>
        /// Checks if player has won (all blocks destroyed)
        /// </summary>
        private void CheckWinCondition()
        {
            if (gridManager != null && gridManager.CurrentBlockCount == 0)
            {
                GameEvents.LevelCompleted();
                GameEvents.GameOver(true); // Won!
            }
        }

        /// <summary>
        /// Called when queue is updated - show available colors
        /// </summary>
        private void OnQueueUpdated(BlockColor[] queue)
        {
            if (queue == null) return;

            // Count each color in queue
            int red = 0, blue = 0, yellow = 0, green = 0;
            foreach (var color in queue)
            {
                switch (color)
                {
                    case BlockColor.Red: red++; break;
                    case BlockColor.Blue: blue++; break;
                    case BlockColor.Yellow: yellow++; break;
                    case BlockColor.Green: green++; break;
                }
            }

            // Enable buttons if color is in queue AND on grid
            bool redAvailable = red > 0 && (gridManager == null || gridManager.HasColorOnBoard(BlockColor.Red));
            bool blueAvailable = blue > 0 && (gridManager == null || gridManager.HasColorOnBoard(BlockColor.Blue));
            bool yellowAvailable = yellow > 0 && (gridManager == null || gridManager.HasColorOnBoard(BlockColor.Yellow));
            bool greenAvailable = green > 0 && (gridManager == null || gridManager.HasColorOnBoard(BlockColor.Green));

            if (redButton != null) redButton.interactable = redAvailable;
            if (blueButton != null) blueButton.interactable = blueAvailable;
            if (yellowButton != null) yellowButton.interactable = yellowAvailable;
            if (greenButton != null) greenButton.interactable = greenAvailable;

            // Update button visuals with count
            UpdateButtonCount(redButtonImage, red);
            UpdateButtonCount(blueButtonImage, blue);
            UpdateButtonCount(yellowButtonImage, yellow);
            UpdateButtonCount(greenButtonImage, green);

            // Update queue display text
            if (queueDisplayText != null)
            {
                queueDisplayText.text = $"🔴{red} 🔵{blue} 🟡{yellow} 🟢{green}";
            }
        }

        /// <summary>
        /// Updates button visual to show count
        /// </summary>
        private void UpdateButtonCount(Image buttonImage, int count)
        {
            if (buttonImage == null) return;

            // Scale based on count
            float scale = count > 0 ? 1f : 0.5f;
            buttonImage.transform.localScale = Vector3.one * scale;

            // Update child text if exists
            var countText = buttonImage.GetComponentInChildren<TextMeshProUGUI>();
            if (countText != null)
            {
                countText.text = count.ToString();
            }
        }

        /// <summary>
        /// Called when inventory is updated
        /// </summary>
        private void OnInventoryUpdated(int remaining, int total)
        {
            if (remainingBlocksText != null)
            {
                remainingBlocksText.text = $"Blocks: {remaining}/{total}";
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }
    }
}
