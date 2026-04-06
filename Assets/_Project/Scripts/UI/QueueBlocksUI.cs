using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Manages 8 queue block buttons - player can click any to send as wave
    /// </summary>
    public class QueueBlocksUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QueueManager queueManager;
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private ColorWaveAnimator waveAnimator;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private WizardBlockGrid wizardBlockGrid;
        [SerializeField] private WizardEventManager wizardEventManager;

        [Header("Block Buttons (5 total)")]
        [SerializeField] private Button[] blockButtons = new Button[5];
        [SerializeField] private Image[] blockImages = new Image[5];

        [Header("Colors")]
        [SerializeField] private Color redColor = new Color(1f, 0.2f, 0.2f);
        [SerializeField] private Color blueColor = new Color(0.2f, 0.4f, 1f);
        [SerializeField] private Color yellowColor = new Color(1f, 1f, 0.2f);
        [SerializeField] private Color greenColor = new Color(0.2f, 0.9f, 0.3f);

        [Header("Remaining Blocks Display")]
        [SerializeField] private TextMeshProUGUI remainingText;

        private bool inputEnabled = true;
        private BlockColor[] currentQueue;

        private void Start()
        {
            SetupButtonListeners();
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

        private void SetupButtonListeners()
        {
            Debug.Log($"Setting up {blockButtons.Length} button listeners");
            for (int i = 0; i < blockButtons.Length; i++)
            {
                if (blockButtons[i] != null)
                {
                    int index = i; // Capture for closure
                    blockButtons[i].onClick.AddListener(() => OnBlockClicked(index));
                    Debug.Log($"Button {i} listener added: {blockButtons[i].name}");
                }
                else
                {
                    Debug.LogWarning($"Button {i} is NULL!");
                }
            }
        }

        /// <summary>
        /// Called when a block button is clicked
        /// </summary>
        private void OnBlockClicked(int index)
        {
            Debug.Log($"Button {index} clicked!");
            
            if (!inputEnabled)
            {
                Debug.Log("Input disabled!");
                return;
            }
            
            // Check if wave gap is ready (no queuing - block input)
            if (waveAnimator != null && !waveAnimator.CanStartNewWave())
            {
                Debug.Log("Wave gap not ready - wait!");
                return;
            }
            
            if (currentQueue == null || index >= currentQueue.Length)
            {
                Debug.Log($"Queue invalid: currentQueue={currentQueue}, index={index}");
                return;
            }

            BlockColor color = currentQueue[index];

            if (color == BlockColor.None)
            {
                Debug.Log("Color is None!");
                return;
            }

            // Check if this color exists on grid (main grid OR wizard blocks)
            if (!HasColorAvailable(color))
            {
                Debug.Log($"No {color} blocks available!");
                return;
            }

            // Check if player has blocks remaining
            if (playerInventory != null && !playerInventory.CanPlay())
            {
                Debug.Log("No blocks remaining!");
                return;
            }

            // Use the block from inventory
            if (playerInventory != null)
            {
                playerInventory.UseBlock(color);
            }

            // Use the color from queue
            if (queueManager != null)
            {
                queueManager.UseColor(color);
            }

            GameEvents.ColorSelected(color);

            // Play wave animation - waves are now queued automatically
            if (waveAnimator != null)
            {
                waveAnimator.PlayWaveAnimation(color, () =>
                {
                    CheckWinCondition();
                });
            }
            else
            {
                CheckWinCondition();
            }
        }

        private void CheckWinCondition()
        {
            if (gridManager != null && gridManager.CurrentBlockCount == 0)
            {
                GameEvents.LevelCompleted();
                GameEvents.GameOver(true);
            }
        }

        /// <summary>
        /// Updates button visuals when queue changes
        /// </summary>
        private void OnQueueUpdated(BlockColor[] queue)
        {
            currentQueue = queue;

            for (int i = 0; i < blockButtons.Length; i++)
            {
                if (i < queue.Length)
                {
                    BlockColor color = queue[i];

                    // Enable button
                    if (blockButtons[i] != null)
                        blockButtons[i].gameObject.SetActive(true);

                    // Set color
                    if (blockImages[i] != null)
                        blockImages[i].color = GetColor(color);

                    // Check if usable (color exists on grid OR wizard blocks)
                    bool usable = HasColorAvailable(color);
                    if (blockButtons[i] != null)
                        blockButtons[i].interactable = usable;
                }
                else
                {
                    // Hide extra buttons
                    if (blockButtons[i] != null)
                        blockButtons[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnInventoryUpdated(int remaining, int total)
        {
            if (remainingText != null)
            {
                remainingText.text = $"{remaining}";

                float percent = (float)remaining / total;
                if (percent > 0.5f)
                    remainingText.color = Color.white;
                else if (percent > 0.2f)
                    remainingText.color = Color.yellow;
                else
                    remainingText.color = Color.red;
            }
        }

        private Color GetColor(BlockColor blockColor)
        {
            return blockColor switch
            {
                BlockColor.Red => redColor,
                BlockColor.Blue => blueColor,
                BlockColor.Yellow => yellowColor,
                BlockColor.Green => greenColor,
                _ => Color.gray
            };
        }

        /// <summary>
        /// Check if color is available to hit (main grid or wizard blocks)
        /// </summary>
        private bool HasColorAvailable(BlockColor color)
        {
            // Check wizard blocks first if wizard event is active
            bool wizardActive = wizardEventManager != null && wizardEventManager.HasWizardBlocksToHit;
            if (wizardActive && wizardBlockGrid != null)
            {
                if (wizardBlockGrid.HasColorOnBoard(color))
                    return true;
            }

            // Check main grid (only if not frozen)
            if (gridManager != null && !gridManager.IsMainGridFrozen)
            {
                if (gridManager.HasColorOnBoard(color))
                    return true;
            }

            return false;
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }
    }
}
