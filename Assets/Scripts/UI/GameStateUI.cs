using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using KnightsJn.Core;
using KnightsJn.Enemies;
using KnightsJn.Player;

namespace KnightsJn.UI
{
    /// <summary>
    /// Manages Pause (Esc), Game Over (when Knight dies), and Victory (when Dragon dies).
    /// Always resets Time.timeScale to 1 before reloading or switching scenes.
    /// </summary>
    public class GameStateUI : MonoBehaviour
    {
        [Header("Tracked Health")]
        [SerializeField] private Health knightHealth;
        [SerializeField] private Health dragonHealth; // Optional: only needed in BossArenaScene

        [Header("Panels")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private TMP_Text victoryStatsText;

        [Header("Ending Dialogue (DragonFight)")]
        [SerializeField] private DialogueLine[] victoryDialogue = new DialogueLine[]
        {
            new DialogueLine { speaker = "Ancient Dragon", text = "Impossible... defeated by a lone hunter..." },
            new DialogueLine { speaker = "Commission Complete", text = "The Dragon has been slain! Your bounty awaits." }
        };

        [Header("Scene Names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private KnightController _knightController;
        private DialogueUI _dialogueUI;
        private bool _isEnded;
        private bool _isPaused;

        private void Awake()
        {
            Time.timeScale = 1f;

            if (knightHealth == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) knightHealth = playerObj.GetComponent<Health>();
            }

            if (knightHealth != null)
            {
                _knightController = knightHealth.GetComponent<KnightController>();
            }

            _dialogueUI = FindAnyObjectByType<DialogueUI>();

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (knightHealth != null) knightHealth.OnDied += HandleGameOver;
            if (dragonHealth != null) dragonHealth.OnDied += HandleVictory;
        }

        private void OnDisable()
        {
            if (knightHealth != null) knightHealth.OnDied -= HandleGameOver;
            if (dragonHealth != null) dragonHealth.OnDied -= HandleVictory;
        }

        private void Update()
        {
            if (_isEnded) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(_isPaused);
            }

            if (_knightController != null)
            {
                bool allowControls = !_isPaused && (_dialogueUI == null || !_dialogueUI.IsOpen);
                _knightController.SetControlsEnabled(allowControls);
            }
        }

        public void RetryCurrentScene()
        {
            Time.timeScale = 1f;
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.name);
        }

        public void RestartFromForest()
        {
            Time.timeScale = 1f;
            string targetScene = string.IsNullOrEmpty(GameSession.PlayAgainSceneName)
                ? SceneManager.GetActiveScene().name
                : GameSession.PlayAgainSceneName;
            SceneManager.LoadScene(targetScene);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void HandleGameOver()
        {
            if (_isEnded) return;
            _isEnded = true;

            if (_knightController != null)
            {
                _knightController.SetControlsEnabled(false);
            }

            Time.timeScale = 0f;

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }
        }

        private void HandleVictory()
        {
            if (_isEnded) return;
            _isEnded = true;

            if (_knightController != null)
            {
                _knightController.SetControlsEnabled(false);
            }

            string statsSummary = BuildVictoryStatsSummary();
            StartCoroutine(VictorySequenceRoutine(statsSummary));
        }

        private string BuildVictoryStatsSummary()
        {
            CharacterData selected = GameSession.GetSelectedCharacter();
            string charName = selected != null ? selected.displayName : "Knight";
            string modeLabel = GameSession.IsTutorialMode ? "Tutorial (Easy)" : GameSession.SelectedDifficulty.ToString();

            float elapsedSeconds = Time.timeSinceLevelLoad;
            if (dragonHealth != null && dragonHealth.TryGetComponent<DragonBoss>(out DragonBoss boss))
            {
                elapsedSeconds = boss.FightDuration;
            }

            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            float secs = elapsedSeconds % 60f;
            string timeFormatted = $"{mins:00}:{secs:00.0}";

            string hpRemaining = knightHealth != null
                ? $"{knightHealth.CurrentHealth} / {knightHealth.MaxHealth}"
                : "-";

            return $"Character: {charName}\nDifficulty: {modeLabel}\nClear Time: {timeFormatted}\nHP Remaining: {hpRemaining}";
        }

        private IEnumerator VictorySequenceRoutine(string statsSummary)
        {
            yield return new WaitForSeconds(0.75f);

            if (_dialogueUI != null && victoryDialogue != null && victoryDialogue.Length > 0)
            {
                _dialogueUI.StartDialogue(victoryDialogue, _knightController, () => ShowVictoryPanel(statsSummary));
            }
            else
            {
                ShowVictoryPanel(statsSummary);
            }
        }

        private void ShowVictoryPanel(string statsSummary)
        {
            if (_knightController != null)
            {
                _knightController.SetControlsEnabled(false);
            }

            if (victoryStatsText != null)
            {
                victoryStatsText.text = statsSummary;
            }

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }
        }
    }
}
