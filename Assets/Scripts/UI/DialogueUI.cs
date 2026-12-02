using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using KnightsJn.Player;

namespace KnightsJn.UI
{
    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        [TextArea(2, 3)]
        public string text;
    }

    /// <summary>
    /// Simple bottom dialogue box for short NPC conversations (Click / Space / E to continue).
    /// Temporarily pauses Knight controls while open so inputs don't trigger accidental attacks.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;

        private DialogueLine[] _lines;
        private int _currentIndex;
        private bool _isOpen;
        private float _inputGraceTimer;
        private Action _onCompleted;
        private Action<int> _onLineShown;
        private KnightController _knight;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void StartDialogue(string speakerName, string[] lines, KnightController knight, Action onCompleted = null)
        {
            if (lines == null || lines.Length == 0)
            {
                onCompleted?.Invoke();
                return;
            }

            DialogueLine[] converted = new DialogueLine[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                converted[i] = new DialogueLine { speaker = speakerName, text = lines[i] };
            }

            StartDialogue(converted, knight, onCompleted);
        }

        public void StartDialogue(DialogueLine[] lines, KnightController knight, Action onCompleted = null, Action<int> onLineShown = null)
        {
            if (lines == null || lines.Length == 0)
            {
                onCompleted?.Invoke();
                return;
            }

            _lines = lines;
            _currentIndex = 0;
            _onCompleted = onCompleted;
            _onLineShown = onLineShown;
            _knight = knight;
            _isOpen = true;
            _inputGraceTimer = 0.2f;

            if (_knight != null)
            {
                _knight.SetControlsEnabled(false);
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            UpdateLineText();
        }

        private void Update()
        {
            if (!_isOpen || Time.timeScale == 0f) return;

            if (_inputGraceTimer > 0f)
            {
                _inputGraceTimer -= Time.deltaTime;
                return;
            }

            bool advancePressed = false;

            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                advancePressed = true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                advancePressed = true;
            }

            if (advancePressed)
            {
                _currentIndex++;
                if (_currentIndex >= _lines.Length)
                {
                    CloseDialogue();
                }
                else
                {
                    UpdateLineText();
                }
            }
        }

        private void UpdateLineText()
        {
            DialogueLine current = _lines[_currentIndex];
            if (speakerText != null)
            {
                speakerText.text = current.speaker;
            }

            if (bodyText != null)
            {
                bodyText.text = current.text;
            }

            _onLineShown?.Invoke(_currentIndex);
        }

        private void CloseDialogue()
        {
            _isOpen = false;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            if (_knight != null)
            {
                _knight.SetControlsEnabled(true);
            }

            _onCompleted?.Invoke();
        }
    }
}
