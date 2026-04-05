using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Displays game over and win screens
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private Button restartButton;

        [Header("References")]
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private GridManager gridManager;

        private void Awake()
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnGameOver += OnGameOver;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= OnGameOver;
        }

        private void Start()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClicked);
            }
        }

        private void OnGameOver(bool won)
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);

            if (resultText != null)
            {
                if (won)
                {
                    resultText.text = "🎉 KAZANDIN!";
                    resultText.color = Color.green;
                }
                else
                {
                    resultText.text = "💀 KAYBETTİN!";
                    resultText.color = Color.red;
                }
            }

            if (statsText != null && playerInventory != null)
            {
                int used = playerInventory.BlocksUsed;
                int total = playerInventory.TotalBlocksAllowed;
                int remaining = gridManager != null ? gridManager.CurrentBlockCount : 0;

                statsText.text = $"Kullanılan: {used}/{total}\n" +
                                $"Kalan Bloklar: {remaining}";
            }
        }

        private void OnRestartClicked()
        {
            // Reload current scene
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
            );
        }
    }
}
