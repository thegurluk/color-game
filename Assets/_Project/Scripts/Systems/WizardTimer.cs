using System;
using UnityEngine;

namespace Game.Systems
{
    /// <summary>
    /// Manages the wizard event countdown timer
    /// </summary>
    public class WizardTimer : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float defaultDuration = 30f;

        // State
        private float remainingTime;
        private float totalDuration;
        private bool isRunning;

        // Events
        public event Action OnTimerComplete;
        public event Action<float, float> OnTimerUpdate; // remaining, total

        // Properties
        public float RemainingTime => remainingTime;
        public float TotalDuration => totalDuration;
        public bool IsRunning => isRunning;
        public float Progress => totalDuration > 0 ? remainingTime / totalDuration : 0f;

        private void Update()
        {
            if (!isRunning) return;

            remainingTime -= Time.deltaTime;
            remainingTime = Mathf.Max(0, remainingTime);

            OnTimerUpdate?.Invoke(remainingTime, totalDuration);

            if (remainingTime <= 0)
            {
                isRunning = false;
                OnTimerComplete?.Invoke();
            }
        }

        /// <summary>
        /// Starts the timer with specified duration
        /// </summary>
        public void StartTimer(float duration = -1f)
        {
            totalDuration = duration > 0 ? duration : defaultDuration;
            remainingTime = totalDuration;
            isRunning = true;

            Debug.Log($"Wizard timer started: {totalDuration} seconds");
            OnTimerUpdate?.Invoke(remainingTime, totalDuration);
        }

        /// <summary>
        /// Stops the timer
        /// </summary>
        public void StopTimer()
        {
            isRunning = false;
            Debug.Log("Wizard timer stopped");
        }

        /// <summary>
        /// Pauses the timer
        /// </summary>
        public void PauseTimer()
        {
            isRunning = false;
        }

        /// <summary>
        /// Resumes the timer
        /// </summary>
        public void ResumeTimer()
        {
            if (remainingTime > 0)
            {
                isRunning = true;
            }
        }

        /// <summary>
        /// Resets the timer
        /// </summary>
        public void ResetTimer()
        {
            isRunning = false;
            remainingTime = 0;
            totalDuration = 0;
        }

        /// <summary>
        /// Adds time to the timer (bonus)
        /// </summary>
        public void AddTime(float seconds)
        {
            remainingTime += seconds;
            totalDuration += seconds;
        }
    }
}
