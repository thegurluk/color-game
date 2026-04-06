using System;
using UnityEngine;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Manages the wizard event - triggers when 60% of grid is cleared
    /// Controls wizard blocks, timer, and outcomes
    /// </summary>
    public class WizardEventManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private WizardBlockGrid wizardBlockGrid;
        [SerializeField] private WizardTimer wizardTimer;
        [SerializeField] private WizardUI wizardUI;

        [Header("Trigger Settings")]
        [SerializeField] private float triggerThreshold = 0.6f; // 60% cleared
        [SerializeField] private float eventDuration = 30f;

        [Header("Penalty Settings")]
        [SerializeField] private int hitMultiplierOnEscape = 2;

        // State
        private bool isWizardActive = false;
        private bool hasWizardTriggered = false; // Only trigger once per level
        private bool mustClearWizardBlocks = false; // True when timer expired but wizard blocks remain
        private int maxWizardHP;
        private int currentWizardHP;

        // Events
        public event Action OnWizardAppear;
        public event Action OnWizardDeath;
        public event Action OnWizardEscape;
        public event Action<int, int> OnWizardHPChanged; // current, max

        // Properties
        public bool IsWizardActive => isWizardActive;
        public bool HasWizardTriggered => hasWizardTriggered;
        public bool MustClearWizardBlocks => mustClearWizardBlocks; // Wizard escaped but blocks remain
        public bool HasWizardBlocksToHit => isWizardActive || mustClearWizardBlocks; // Should hit wizard blocks
        public int CurrentWizardHP => currentWizardHP;
        public int MaxWizardHP => maxWizardHP;

        private void Start()
        {
            if (wizardTimer != null)
            {
                wizardTimer.OnTimerComplete += HandleTimerComplete;
            }
        }

        private void OnDestroy()
        {
            if (wizardTimer != null)
            {
                wizardTimer.OnTimerComplete -= HandleTimerComplete;
            }
        }

        private void Update()
        {
            if (!isWizardActive && !hasWizardTriggered)
            {
                CheckTriggerCondition();
            }
        }

        /// <summary>
        /// Check if wizard should appear
        /// </summary>
        private void CheckTriggerCondition()
        {
            if (gridManager == null) return;

            float clearedPercentage = gridManager.ClearedPercentage;
            if (clearedPercentage >= triggerThreshold)
            {
                TriggerWizardEvent();
            }
        }

        /// <summary>
        /// Triggers the wizard event
        /// </summary>
        public void TriggerWizardEvent()
        {
            if (hasWizardTriggered) return;

            Debug.Log("=== WIZARD EVENT TRIGGERED ===");
            isWizardActive = true;
            hasWizardTriggered = true;

            // Freeze main grid
            if (gridManager != null)
            {
                gridManager.FreezeMainGrid();
            }

            // Spawn wizard blocks
            if (wizardBlockGrid != null)
            {
                wizardBlockGrid.SpawnSurroundingBlocks();
                maxWizardHP = wizardBlockGrid.GetTotalHits();
                currentWizardHP = maxWizardHP;
            }

            // Show wizard UI
            if (wizardUI != null)
            {
                wizardUI.ShowWizard();
                wizardUI.UpdateHealth(currentWizardHP, maxWizardHP);
            }

            // Start timer
            if (wizardTimer != null)
            {
                wizardTimer.StartTimer(eventDuration);
            }

            OnWizardAppear?.Invoke();
        }

        /// <summary>
        /// Called when a wizard block is hit
        /// </summary>
        public void OnWizardBlockHit(int damage = 1)
        {
            // Works when wizard is active OR when must clear remaining blocks
            if (!isWizardActive && !mustClearWizardBlocks) return;

            currentWizardHP -= damage;
            currentWizardHP = Mathf.Max(0, currentWizardHP);

            Debug.Log($"Wizard HP: {currentWizardHP}/{maxWizardHP}");

            OnWizardHPChanged?.Invoke(currentWizardHP, maxWizardHP);

            if (wizardUI != null)
            {
                wizardUI.UpdateHealth(currentWizardHP, maxWizardHP);
            }

            // Only check HP, not HasWizardBlocks (blocks may not be removed yet)
            if (currentWizardHP <= 0)
            {
                if (isWizardActive)
                {
                    HandleWizardDefeated();
                }
                else if (mustClearWizardBlocks)
                {
                    HandleWizardBlocksCleared();
                }
            }
        }

        /// <summary>
        /// Called when wizard blocks are cleared after escape
        /// </summary>
        private void HandleWizardBlocksCleared()
        {
            Debug.Log("=== WIZARD BLOCKS CLEARED (After Escape) ===");
            mustClearWizardBlocks = false;

            // Now unfreeze main grid
            if (gridManager != null)
            {
                gridManager.UnfreezeMainGrid();
            }

            // Clear wizard block visuals
            if (wizardBlockGrid != null)
            {
                wizardBlockGrid.ClearAllBlocks();
            }
        }

        /// <summary>
        /// Called when all wizard blocks are destroyed
        /// </summary>
        private void HandleWizardDefeated()
        {
            Debug.Log("=== WIZARD DEFEATED ===");
            isWizardActive = false;
            mustClearWizardBlocks = false;

            // Stop timer
            if (wizardTimer != null)
            {
                wizardTimer.StopTimer();
            }

            // Hide wizard
            if (wizardUI != null)
            {
                wizardUI.PlayDeathAnimation();
            }

            // Clear wizard block visuals
            if (wizardBlockGrid != null)
            {
                wizardBlockGrid.ClearAllBlocks();
            }

            // Unfreeze main grid
            if (gridManager != null)
            {
                gridManager.UnfreezeMainGrid();
            }

            OnWizardDeath?.Invoke();
        }

        /// <summary>
        /// Called when timer runs out
        /// </summary>
        private void HandleTimerComplete()
        {
            if (!isWizardActive) return;

            Debug.Log("=== WIZARD ESCAPED ===");
            isWizardActive = false;

            // Apply penalty - remaining wizard blocks have hit * 2
            if (wizardBlockGrid != null)
            {
                Debug.Log($"Calling ApplyPenalty on wizardBlockGrid, multiplier: {hitMultiplierOnEscape}");
                wizardBlockGrid.ApplyPenalty(hitMultiplierOnEscape);

                // Check if wizard blocks still exist
                if (wizardBlockGrid.HasWizardBlocks())
                {
                    mustClearWizardBlocks = true;
                    // Recalculate HP after penalty
                    currentWizardHP = wizardBlockGrid.GetTotalHits();
                    maxWizardHP = currentWizardHP;
                    Debug.Log($"Wizard blocks remain - HP recalculated: {currentWizardHP}");

                    // Update UI
                    if (wizardUI != null)
                    {
                        wizardUI.UpdateHealth(currentWizardHP, maxWizardHP);
                    }
                }
            }
            else
            {
                Debug.LogError("WizardEventManager: wizardBlockGrid is NULL!");
            }

            // Hide wizard (escape animation)
            if (wizardUI != null)
            {
                wizardUI.PlayEscapeAnimation();
            }

            // Do NOT unfreeze main grid yet if wizard blocks remain
            // Main grid stays frozen until wizard blocks are cleared
            if (!mustClearWizardBlocks && gridManager != null)
            {
                gridManager.UnfreezeMainGrid();
            }

            OnWizardEscape?.Invoke();
        }

        /// <summary>
        /// Reset wizard for new game
        /// </summary>
        public void ResetWizard()
        {
            isWizardActive = false;
            hasWizardTriggered = false;
            mustClearWizardBlocks = false;
            currentWizardHP = 0;
            maxWizardHP = 0;

            if (wizardTimer != null)
            {
                wizardTimer.StopTimer();
            }

            if (wizardUI != null)
            {
                wizardUI.HideWizard();
            }

            if (wizardBlockGrid != null)
            {
                wizardBlockGrid.ClearAllBlocks();
            }
        }

        /// <summary>
        /// Check if wizard blocks still exist (for game flow)
        /// </summary>
        public bool HasRemainingWizardBlocks()
        {
            return wizardBlockGrid != null && wizardBlockGrid.HasWizardBlocks();
        }
    }
}
