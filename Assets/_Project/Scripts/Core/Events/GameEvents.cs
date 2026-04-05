using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Centralized event system for game-wide communication
    /// </summary>
    public static class GameEvents
    {
        // Block Events
        public static event Action<Block> OnBlockHit;
        public static event Action<Block> OnBlockDestroyed;
        public static event Action<Block, Vector2Int> OnBlockSpawned;

        // Wizard Events
        public static event Action OnWizardSpawned;
        public static event Action<int> OnWizardDefeated; // int = reward amount
        public static event Action OnWizardFailed;
        public static event Action<float> OnWizardTimerUpdate; // float = remaining time

        // Game Flow Events
        public static event Action OnLevelStarted;
        public static event Action OnLevelCompleted;
        public static event Action<bool> OnGameOver; // bool = won (true) or lost (false)

        // Queue Events
        public static event Action<BlockColor[]> OnQueueUpdated;
        public static event Action<BlockColor> OnColorSelected;

        // Inventory Events
        public static event Action<int, int> OnInventoryUpdated; // remaining, total

        // Currency Events
        public static event Action<int> OnDiamondsChanged; // int = new total

        // Invoke Methods
        public static void BlockHit(Block block) => OnBlockHit?.Invoke(block);
        public static void BlockDestroyed(Block block) => OnBlockDestroyed?.Invoke(block);
        public static void BlockSpawned(Block block, Vector2Int position) => OnBlockSpawned?.Invoke(block, position);

        public static void WizardSpawned() => OnWizardSpawned?.Invoke();
        public static void WizardDefeated(int reward) => OnWizardDefeated?.Invoke(reward);
        public static void WizardFailed() => OnWizardFailed?.Invoke();
        public static void WizardTimerUpdate(float remainingTime) => OnWizardTimerUpdate?.Invoke(remainingTime);

        public static void LevelStarted() => OnLevelStarted?.Invoke();
        public static void LevelCompleted() => OnLevelCompleted?.Invoke();
        public static void GameOver(bool won) => OnGameOver?.Invoke(won);

        public static void QueueUpdated(BlockColor[] queue) => OnQueueUpdated?.Invoke(queue);
        public static void ColorSelected(BlockColor color) => OnColorSelected?.Invoke(color);

        public static void InventoryUpdated(int remaining, int total) => OnInventoryUpdated?.Invoke(remaining, total);

        public static void DiamondsChanged(int newTotal) => OnDiamondsChanged?.Invoke(newTotal);

        /// <summary>
        /// Clears all event subscriptions (use when changing scenes)
        /// </summary>
        public static void ClearAllEvents()
        {
            OnBlockHit = null;
            OnBlockDestroyed = null;
            OnBlockSpawned = null;
            OnWizardSpawned = null;
            OnWizardDefeated = null;
            OnWizardFailed = null;
            OnWizardTimerUpdate = null;
            OnLevelStarted = null;
            OnLevelCompleted = null;
            OnGameOver = null;
            OnQueueUpdated = null;
            OnColorSelected = null;
            OnInventoryUpdated = null;
            OnDiamondsChanged = null;
        }
    }
}
