using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.Systems
{
    /// <summary>
    /// Manages wizard UI elements - sprite, health bar, timer
    /// </summary>
    public class WizardUI : MonoBehaviour
    {
        [Header("Wizard Visual")]
        [SerializeField] private GameObject wizardContainer;
        [SerializeField] private Image wizardSprite;
        [SerializeField] private RectTransform wizardRect;

        [Header("Health Bar")]
        [SerializeField] private Slider healthBar;
        [SerializeField] private Image healthFill;
        [SerializeField] private TextMeshProUGUI healthText;

        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private WizardTimer wizardTimer;

        [Header("Colors")]
        [SerializeField] private Color healthFullColor = Color.red;
        [SerializeField] private Color healthLowColor = new Color(0.5f, 0f, 0f, 1f); // Dark red
        [SerializeField] private float lowHealthThreshold = 0.3f;

        [Header("Animation")]
        [SerializeField] private float appearDuration = 0.5f;
        [SerializeField] private float deathDuration = 1f;
        [SerializeField] private float escapeDuration = 0.8f;

        private bool isVisible = false;

        private void Start()
        {
            if (wizardTimer != null)
            {
                wizardTimer.OnTimerUpdate += UpdateTimerDisplay;
            }

            // Initially hidden
            HideWizard();
        }

        private void OnDestroy()
        {
            if (wizardTimer != null)
            {
                wizardTimer.OnTimerUpdate -= UpdateTimerDisplay;
            }
        }

        /// <summary>
        /// Shows the wizard UI
        /// </summary>
        public void ShowWizard()
        {
            if (wizardContainer != null)
            {
                wizardContainer.SetActive(true);
            }

            isVisible = true;

            // Appear animation (simple scale)
            if (wizardRect != null)
            {
                StartCoroutine(AppearAnimation());
            }
        }

        /// <summary>
        /// Hides the wizard UI
        /// </summary>
        public void HideWizard()
        {
            if (wizardContainer != null)
            {
                wizardContainer.SetActive(false);
            }

            isVisible = false;
        }

        /// <summary>
        /// Updates health bar display
        /// </summary>
        public void UpdateHealth(int current, int max)
        {
            if (healthBar != null)
            {
                healthBar.maxValue = max;
                healthBar.value = current;
            }

            if (healthText != null)
            {
                healthText.text = $"{current}/{max}";
            }

            // Update color based on health percentage
            if (healthFill != null && max > 0)
            {
                float percentage = (float)current / max;
                healthFill.color = percentage <= lowHealthThreshold ? healthLowColor : healthFullColor;
            }
        }

        /// <summary>
        /// Updates timer display
        /// </summary>
        private void UpdateTimerDisplay(float remaining, float total)
        {
            if (timerText != null)
            {
                int seconds = Mathf.CeilToInt(remaining);
                timerText.text = seconds.ToString();

                // Flash when low
                if (remaining <= 5f)
                {
                    timerText.color = Color.red;
                }
                else
                {
                    timerText.color = Color.white;
                }
            }
        }

        /// <summary>
        /// Plays wizard death animation
        /// </summary>
        public void PlayDeathAnimation()
        {
            StartCoroutine(DeathAnimationCoroutine());
        }

        /// <summary>
        /// Plays wizard escape animation
        /// </summary>
        public void PlayEscapeAnimation()
        {
            StartCoroutine(EscapeAnimationCoroutine());
        }

        private System.Collections.IEnumerator AppearAnimation()
        {
            if (wizardRect == null) yield break;

            float elapsed = 0f;
            wizardRect.localScale = Vector3.zero;

            while (elapsed < appearDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / appearDuration;
                float scale = Mathf.SmoothStep(0f, 1f, t);
                wizardRect.localScale = Vector3.one * scale;
                yield return null;
            }

            wizardRect.localScale = Vector3.one;
        }

        private System.Collections.IEnumerator DeathAnimationCoroutine()
        {
            if (wizardRect == null)
            {
                HideWizard();
                yield break;
            }

            float elapsed = 0f;

            // Shake and fade
            Vector3 originalPos = wizardRect.anchoredPosition;
            Color originalColor = wizardSprite != null ? wizardSprite.color : Color.white;

            while (elapsed < deathDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / deathDuration;

                // Shake
                float shake = (1f - t) * 10f;
                wizardRect.anchoredPosition = originalPos + new Vector3(
                    Random.Range(-shake, shake),
                    Random.Range(-shake, shake),
                    0
                );

                // Fade
                if (wizardSprite != null)
                {
                    Color c = originalColor;
                    c.a = 1f - t;
                    wizardSprite.color = c;
                }

                yield return null;
            }

            wizardRect.anchoredPosition = originalPos;
            HideWizard();
        }

        private System.Collections.IEnumerator EscapeAnimationCoroutine()
        {
            if (wizardRect == null)
            {
                HideWizard();
                yield break;
            }

            float elapsed = 0f;
            Vector3 originalPos = wizardRect.anchoredPosition;

            while (elapsed < escapeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / escapeDuration;

                // Move to the right (escape)
                wizardRect.anchoredPosition = originalPos + Vector3.right * (t * 500f);

                // Scale down
                wizardRect.localScale = Vector3.one * (1f - t);

                yield return null;
            }

            wizardRect.anchoredPosition = originalPos;
            wizardRect.localScale = Vector3.one;
            HideWizard();
        }
    }
}
