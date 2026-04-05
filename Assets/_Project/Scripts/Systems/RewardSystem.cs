using UnityEngine;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Manages game rewards (diamonds, currency)
    /// </summary>
    public class RewardSystem : MonoBehaviour
    {
        [Header("Currency")]
        [SerializeField] private int currentDiamonds = 0;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject rewardParticlePrefab;
        [SerializeField] private AudioSource rewardSound;

        // Events
        public System.Action<int> OnDiamondsEarned;

        private void OnEnable()
        {
            GameEvents.OnWizardDefeated += OnWizardDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnWizardDefeated -= OnWizardDefeated;
        }

        /// <summary>
        /// Called when wizard is defeated
        /// </summary>
        private void OnWizardDefeated(int rewardAmount)
        {
            AddDiamonds(rewardAmount);

            Debug.Log($"Wizard defeated! Earned {rewardAmount} diamonds");

            // Play feedback
            PlayRewardFeedback();
        }

        /// <summary>
        /// Adds diamonds to player
        /// </summary>
        public void AddDiamonds(int amount)
        {
            if (amount <= 0) return;

            currentDiamonds += amount;

            // Notify listeners
            OnDiamondsEarned?.Invoke(amount);
            GameEvents.DiamondsChanged(currentDiamonds);

            Debug.Log($"Diamonds added: {amount} (Total: {currentDiamonds})");
        }

        /// <summary>
        /// Removes diamonds from player
        /// </summary>
        public bool SpendDiamonds(int amount)
        {
            if (amount <= 0) return false;

            if (currentDiamonds >= amount)
            {
                currentDiamonds -= amount;
                GameEvents.DiamondsChanged(currentDiamonds);

                Debug.Log($"Diamonds spent: {amount} (Remaining: {currentDiamonds})");
                return true;
            }

            Debug.LogWarning($"Not enough diamonds! Need {amount}, have {currentDiamonds}");
            return false;
        }

        /// <summary>
        /// Gets current diamond count
        /// </summary>
        public int GetCurrentDiamonds()
        {
            return currentDiamonds;
        }

        /// <summary>
        /// Sets diamond count (for testing/loading)
        /// </summary>
        public void SetDiamonds(int amount)
        {
            currentDiamonds = Mathf.Max(0, amount);
            GameEvents.DiamondsChanged(currentDiamonds);
        }

        /// <summary>
        /// Plays reward feedback
        /// </summary>
        private void PlayRewardFeedback()
        {
            // Play sound
            if (rewardSound != null)
            {
                rewardSound.Play();
            }

            // Spawn particles
            if (rewardParticlePrefab != null)
            {
                Instantiate(rewardParticlePrefab, transform.position, Quaternion.identity);
            }
        }

        /// <summary>
        /// Resets rewards (for new game)
        /// </summary>
        public void ResetRewards()
        {
            currentDiamonds = 0;
            GameEvents.DiamondsChanged(currentDiamonds);
        }
    }
}
