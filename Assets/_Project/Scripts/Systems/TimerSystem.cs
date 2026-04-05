using UnityEngine;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Countdown timer system for wizard events
    /// </summary>
    public class TimerSystem : MonoBehaviour
    {
        private float remainingTime;
        private float totalTime;
        private bool isRunning;

        public bool IsRunning => isRunning;
        public float RemainingTime => remainingTime;
        public float TotalTime => totalTime;
        public float Progress => totalTime > 0 ? remainingTime / totalTime : 0f;

        private void Update()
        {
            if (isRunning)
            {
                remainingTime -= Time.deltaTime;

                // Update event
                GameEvents.WizardTimerUpdate(remainingTime);

                // Check timeout
                if (remainingTime <= 0f)
                {
                    TimeOut();
                }
            }
        }

        /// <summary>
        /// Starts the timer
        /// </summary>
        public void StartTimer(float duration)
        {
            totalTime = duration;
            remainingTime = duration;
            isRunning = true;

            Debug.Log($"Timer started: {duration} seconds");
        }

        /// <summary>
        /// Stops the timer
        /// </summary>
        public void StopTimer()
        {
            isRunning = false;
            remainingTime = 0f;

            Debug.Log("Timer stopped");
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
            if (remainingTime > 0f)
            {
                isRunning = true;
            }
        }

        /// <summary>
        /// Adds time to the timer
        /// </summary>
        public void AddTime(float seconds)
        {
            remainingTime += seconds;
            totalTime += seconds;
        }

        /// <summary>
        /// Called when timer reaches zero
        /// </summary>
        private void TimeOut()
        {
            isRunning = false;
            remainingTime = 0f;

            Debug.Log("Timer timeout!");

            // Trigger wizard fail event
            GameEvents.WizardFailed();
        }

        /// <summary>
        /// Resets the timer
        /// </summary>
        public void ResetTimer()
        {
            isRunning = false;
            remainingTime = 0f;
            totalTime = 0f;
        }

        /// <summary>
        /// Gets remaining time as formatted string
        /// </summary>
        public string GetFormattedTime()
        {
            int minutes = Mathf.FloorToInt(remainingTime / 60f);
            int seconds = Mathf.FloorToInt(remainingTime % 60f);
            return $"{minutes:00}:{seconds:00}";
        }
    }
}
