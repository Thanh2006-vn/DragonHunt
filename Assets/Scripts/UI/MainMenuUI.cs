using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KnightsJn.Core;
using KnightsJn.Player;

namespace KnightsJn.UI
{
    /// <summary>
    /// Controls the Dragon Hunt MainMenu scene:
    /// HUNT -> DragonFight, TUTORIALS -> Forest, OPTIONS -> Audio/Display settings,
    /// QUIT -> Exit game, and bottom Left/Right character selector.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string huntSceneName = "DragonFight";
        [SerializeField] private string tutorialsSceneName = "Forest";

        [Header("Panels")]
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private GameObject difficultyPanel;

        [Header("Character Selector (Bottom)")]
        [SerializeField] private Image characterPreviewImage;
        [SerializeField] private TMP_Text characterNameText;
        [SerializeField] private TMP_Text characterSummaryText;

        [Header("Options Controls")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private TMP_Dropdown resolutionDropdown;

        private IReadOnlyList<CharacterData> _roster;
        private int _currentIndex;

        private void Start()
        {
            Time.timeScale = 1f;
            GameSettings.ApplySavedSettings();

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            if (difficultyPanel != null)
            {
                difficultyPanel.SetActive(false);
            }

            SetupCharacterSelector();
            SetupOptionsUI();
        }

        private void SetupCharacterSelector()
        {
            _roster = GameSession.GetRoster();
            _currentIndex = Mathf.Clamp(GameSession.SelectedIndex, 0, _roster.Count - 1);
            RefreshCharacterDisplay();
        }

        private void SetupOptionsUI()
        {
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
                musicSlider.onValueChanged.AddListener(val => GameSettings.MusicVolume = val);
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
                sfxSlider.onValueChanged.AddListener(val => GameSettings.SfxVolume = val);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(GameSettings.IsFullscreen);
                fullscreenToggle.onValueChanged.AddListener(val => GameSettings.IsFullscreen = val);
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                List<string> labels = new List<string>();
                foreach (var res in GameSettings.Resolutions)
                {
                    labels.Add(res.label);
                }
                resolutionDropdown.AddOptions(labels);
                resolutionDropdown.SetValueWithoutNotify(GameSettings.ResolutionIndex);
                resolutionDropdown.onValueChanged.AddListener(idx => GameSettings.ResolutionIndex = idx);
            }
        }

        public void NextCharacter()
        {
            if (_roster == null || _roster.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _roster.Count;
            GameSession.SelectedIndex = _currentIndex;
            RefreshCharacterDisplay();
        }

        public void PreviousCharacter()
        {
            if (_roster == null || _roster.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _roster.Count) % _roster.Count;
            GameSession.SelectedIndex = _currentIndex;
            RefreshCharacterDisplay();
        }

        private void RefreshCharacterDisplay()
        {
            CharacterData current = _roster[_currentIndex];
            if (characterNameText != null)
            {
                characterNameText.text = current.displayName.ToUpperInvariant();
            }

            if (characterSummaryText != null)
            {
                characterSummaryText.text = current.summary;
            }

            if (characterPreviewImage != null)
            {
                if (current.characterSprite != null)
                {
                    characterPreviewImage.sprite = current.characterSprite;
                    characterPreviewImage.color = Color.white;
                }
                else
                {
                    characterPreviewImage.color = current.bodyColor;
                }
            }
        }

        public void OnHuntClicked()
        {
            if (difficultyPanel != null)
            {
                difficultyPanel.SetActive(true);
            }
            else
            {
                StartHuntWithDifficulty(HuntDifficulty.Normal);
            }
        }

        public void OnSelectEasyClicked() => StartHuntWithDifficulty(HuntDifficulty.Easy);
        public void OnSelectNormalClicked() => StartHuntWithDifficulty(HuntDifficulty.Normal);
        public void OnSelectHardClicked() => StartHuntWithDifficulty(HuntDifficulty.Hard);

        public void OnCloseDifficultyClicked()
        {
            if (difficultyPanel != null)
            {
                difficultyPanel.SetActive(false);
            }
        }

        private void StartHuntWithDifficulty(HuntDifficulty difficulty)
        {
            GameSession.IsTutorialMode = false;
            GameSession.SelectedDifficulty = difficulty;
            GameSession.PlayAgainSceneName = huntSceneName;
            SceneManager.LoadScene(huntSceneName);
        }

        public void OnTutorialsClicked()
        {
            GameSession.IsTutorialMode = true;
            GameSession.SelectedDifficulty = HuntDifficulty.Easy;
            GameSession.PlayAgainSceneName = tutorialsSceneName;
            SceneManager.LoadScene(tutorialsSceneName);
        }

        public void OnOptionsClicked()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(true);
            }
        }

        public void OnCloseOptionsClicked()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            if (difficultyPanel != null)
            {
                difficultyPanel.SetActive(false);
            }
        }

        public void OnQuitClicked()
        {
            Debug.Log("Quit Game requested.");
            Application.Quit();
        }
    }
}
