using UnityEngine;
using Game.Core;
using Game.Systems;
using Game.Configs;

namespace Game.Gameplay
{
    /// <summary>
    /// Main game manager - coordinates all systems and manages game flow
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private LevelGenerator levelGenerator;
        [SerializeField] private MatchSystem matchSystem;
        [SerializeField] private QueueManager queueManager;
        [SerializeField] private SpawnManager spawnManager;
        [SerializeField] private WizardSystem wizardSystem;
        [SerializeField] private TimerSystem timerSystem;
        [SerializeField] private RewardSystem rewardSystem;
        [SerializeField] private InputHandler inputHandler;
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private WizardEventManager wizardEventManager;
        [SerializeField] private WizardBlockGrid wizardBlockGrid;

        [Header("Configurations")]
        [SerializeField] private LevelConfig levelConfig;
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private WizardConfig wizardConfig;

        [Header("Game State")]
        [SerializeField] private bool autoStartOnAwake = true;

        private GameState currentState = GameState.Idle;

        // Game stats
        private int totalMoves;
        private int successfulMatches;
        private float gameTime;

        private void Awake()
        {
            ValidateReferences();
        }

        private void Start()
        {
            if (autoStartOnAwake)
            {
                StartNewGame();
            }
        }

        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                gameTime += Time.deltaTime;
            }
        }

        private void OnEnable()
        {
            // Subscribe to events
            GameEvents.OnBlockDestroyed += OnBlockDestroyed;
            GameEvents.OnWizardDefeated += OnWizardDefeated;
            GameEvents.OnColorSelected += OnColorSelected;
            GameEvents.OnGameOver += OnGameOver;

            // Subscribe to wizard event manager
            if (wizardEventManager != null)
            {
                wizardEventManager.OnWizardAppear += HandleWizardAppear;
                wizardEventManager.OnWizardDeath += HandleWizardDeath;
                wizardEventManager.OnWizardEscape += HandleWizardEscape;
            }
        }

        private void OnDisable()
        {
            // Unsubscribe from events
            GameEvents.OnBlockDestroyed -= OnBlockDestroyed;
            GameEvents.OnWizardDefeated -= OnWizardDefeated;
            GameEvents.OnColorSelected -= OnColorSelected;
            GameEvents.OnGameOver -= OnGameOver;

            // Unsubscribe from wizard event manager
            if (wizardEventManager != null)
            {
                wizardEventManager.OnWizardAppear -= HandleWizardAppear;
                wizardEventManager.OnWizardDeath -= HandleWizardDeath;
                wizardEventManager.OnWizardEscape -= HandleWizardEscape;
            }
        }

        private void HandleWizardAppear()
        {
            Debug.Log("GameManager: Wizard appeared!");
            currentState = GameState.WizardEvent;
        }

        private void HandleWizardDeath()
        {
            Debug.Log("GameManager: Wizard defeated!");
            currentState = GameState.Playing;
        }

        private void HandleWizardEscape()
        {
            Debug.Log("GameManager: Wizard escaped - penalty applied!");
            currentState = GameState.Playing;
        }

        /// <summary>
        /// Starts a new game
        /// </summary>
        public void StartNewGame()
        {
            Debug.Log("=== STARTING NEW GAME ===");

            currentState = GameState.Loading;

            // Reset all systems
            ResetAllSystems();

            // Generate level
            if (levelGenerator != null)
                levelGenerator.GenerateLevel();

            // Initialize player inventory AFTER level generation
            if (playerInventory != null)
            {
                playerInventory.InitializeFromGrid();
            }

            // Initialize queue
            if (queueManager != null)
                queueManager.InitializeQueue();

            // Enable input
            if (inputHandler != null)
                inputHandler.SetInputEnabled(true);

            // Reset stats
            totalMoves = 0;
            successfulMatches = 0;
            gameTime = 0f;

            currentState = GameState.Playing;

            GameEvents.LevelStarted();

            Debug.Log("Game started!");
        }

        /// <summary>
        /// Resets all game systems
        /// </summary>
        private void ResetAllSystems()
        {
            if (gridManager != null) gridManager.ClearGrid();
            if (spawnManager != null) spawnManager.ResetTracking();
            if (queueManager != null) queueManager.ResetQueue();
            if (wizardSystem != null) wizardSystem.ResetWizard();
            if (timerSystem != null) timerSystem.ResetTimer();
            if (wizardEventManager != null) wizardEventManager.ResetWizard();
            if (wizardBlockGrid != null) wizardBlockGrid.ClearAllBlocks();
        }

        /// <summary>
        /// Called when a block is destroyed
        /// </summary>
        private void OnBlockDestroyed(Block block)
        {
            // Check win condition
            if (gridManager.CurrentBlockCount == 0 && !wizardSystem.IsWizardActive())
            {
                LevelCompleted();
            }
        }

        /// <summary>
        /// Called when wizard is defeated
        /// </summary>
        private void OnWizardDefeated(int reward)
        {
            Debug.Log($"Wizard defeated! Reward: {reward} diamonds");
        }

        /// <summary>
        /// Called when a color is selected
        /// </summary>
        private void OnColorSelected(BlockColor color)
        {
            totalMoves++;
            successfulMatches++;
        }

        /// <summary>
        /// Called when game ends
        /// </summary>
        private void OnGameOver(bool won)
        {
            if (won)
            {
                currentState = GameState.Won;
                Debug.Log("=== YOU WON! ===");
            }
            else
            {
                currentState = GameState.Lost;
                Debug.Log("=== GAME OVER - OUT OF BLOCKS ===");
            }

            if (inputHandler != null)
                inputHandler.SetInputEnabled(false);

            PrintGameStats();
        }

        /// <summary>
        /// Called when level is completed
        /// </summary>
        private void LevelCompleted()
        {
            Debug.Log("=== LEVEL COMPLETED ===");

            currentState = GameState.Won;
            if (inputHandler != null)
                inputHandler.SetInputEnabled(false);

            GameEvents.LevelCompleted();
            GameEvents.GameOver(true);

            PrintGameStats();
        }

        /// <summary>
        /// Restarts current level
        /// </summary>
        public void RestartLevel()
        {
            StartNewGame();
        }

        /// <summary>
        /// Pauses the game
        /// </summary>
        public void PauseGame()
        {
            if (currentState == GameState.Playing)
            {
                currentState = GameState.Paused;
                if (inputHandler != null)
                    inputHandler.SetInputEnabled(false);
                timerSystem.PauseTimer();
                Time.timeScale = 0f;

                Debug.Log("Game paused");
            }
        }

        /// <summary>
        /// Resumes the game
        /// </summary>
        public void ResumeGame()
        {
            if (currentState == GameState.Paused)
            {
                currentState = GameState.Playing;
                if (inputHandler != null)
                    inputHandler.SetInputEnabled(true);
                timerSystem.ResumeTimer();
                Time.timeScale = 1f;

                Debug.Log("Game resumed");
            }
        }

        /// <summary>
        /// Validates all references are set
        /// </summary>
        private void ValidateReferences()
        {
            if (gridManager == null) Debug.LogError("GridManager not assigned!");
            if (levelGenerator == null) Debug.LogError("LevelGenerator not assigned!");
            if (matchSystem == null) Debug.LogError("MatchSystem not assigned!");
            if (queueManager == null) Debug.LogError("QueueManager not assigned!");
            if (spawnManager == null) Debug.LogError("SpawnManager not assigned!");
            if (wizardSystem == null) Debug.LogError("WizardSystem not assigned!");
            if (timerSystem == null) Debug.LogError("TimerSystem not assigned!");
            if (rewardSystem == null) Debug.LogError("RewardSystem not assigned!");
            if (playerInventory == null) Debug.LogWarning("PlayerInventory not assigned!");
        }

        /// <summary>
        /// Prints game statistics
        /// </summary>
        private void PrintGameStats()
        {
            Debug.Log($"=== GAME STATS ===");
            Debug.Log($"Total Moves: {totalMoves}");
            Debug.Log($"Successful Matches: {successfulMatches}");
            Debug.Log($"Game Time: {gameTime:F1}s");
            if (rewardSystem != null)
                Debug.Log($"Diamonds: {rewardSystem.GetCurrentDiamonds()}");
        }

        /// <summary>
        /// Gets current game state
        /// </summary>
        public GameState GetGameState()
        {
            return currentState;
        }

        [ContextMenu("Debug: Print Grid State")]
        private void DebugPrintGrid() => gridManager.DebugPrintGrid();

        [ContextMenu("Debug: Print Queue State")]
        private void DebugPrintQueue() => queueManager.DebugPrintQueue();

        [ContextMenu("Debug: Print Spawn Stats")]
        private void DebugPrintSpawnStats() => spawnManager.DebugPrintStats();
    }

    public enum GameState
    {
        Idle,
        Loading,
        Playing,
        WizardEvent,
        Paused,
        Won,
        Lost
    }
}
