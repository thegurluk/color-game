using UnityEngine;
using UnityEngine.InputSystem;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Handles player input - now just for keyboard shortcuts (optional)
    /// Main gameplay is handled by ColorButtonHandler
    /// </summary>
    public class InputHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchSystem matchSystem;
        [SerializeField] private QueueManager queueManager;

        [Header("Keyboard Shortcuts (Optional)")]
        [SerializeField] private bool enableKeyboardShortcuts = true;

        private bool inputEnabled = true;

        private void Update()
        {
            if (!inputEnabled || !enableKeyboardShortcuts) return;

            HandleKeyboardInput();
        }

        /// <summary>
        /// Handles keyboard shortcuts for colors
        /// </summary>
        private void HandleKeyboardInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            BlockColor currentColor = queueManager.GetCurrentColor();

            // Number keys or R/B/Y/G for colors
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame)
            {
                TryUseColor(BlockColor.Red, currentColor);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.bKey.wasPressedThisFrame)
            {
                TryUseColor(BlockColor.Blue, currentColor);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.yKey.wasPressedThisFrame)
            {
                TryUseColor(BlockColor.Yellow, currentColor);
            }
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.gKey.wasPressedThisFrame)
            {
                TryUseColor(BlockColor.Green, currentColor);
            }
        }

        /// <summary>
        /// Tries to use a color
        /// </summary>
        private void TryUseColor(BlockColor clickedColor, BlockColor currentColor)
        {
            if (clickedColor != currentColor)
            {
                Debug.Log($"Wrong color! Current is {currentColor}, you pressed {clickedColor}");
                return;
            }

            int blocksHit = matchSystem.HitAllBlocksOfColor(clickedColor);

            if (blocksHit > 0)
            {
                queueManager.AdvanceQueue();
                GameEvents.ColorSelected(clickedColor);
            }
            else
            {
                // No blocks of this color, still advance
                queueManager.AdvanceQueue();
            }
        }

        /// <summary>
        /// Enables/disables input
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }
    }
}
