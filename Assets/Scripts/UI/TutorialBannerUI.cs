using System.Collections;
using TMPro;
using UnityEngine;

namespace KnightsJn.UI
{
    /// <summary>
    /// Displays non-intrusive control hints that automatically fade out after 5-7 seconds
    /// without requiring manual dismissal.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class TutorialBannerUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text bannerText;

        [Header("Timing")]
        [SerializeField] private float fadeInDuration = 0.3f;
        [SerializeField] private float defaultDuration = 6f;
        [SerializeField] private float fadeOutDuration = 0.6f;

        [Header("Initial Hint")]
        [SerializeField] private bool showMovementHintOnStart = true;
        [SerializeField] private string startHintMessage = "Use [WASD] to Move";

        private CanvasGroup _canvasGroup;
        private Coroutine _activeRoutine;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
        }

        private void Start()
        {
            if (showMovementHintOnStart && !string.IsNullOrEmpty(startHintMessage))
            {
                ShowBanner(startHintMessage, defaultDuration);
            }
        }

        public void ShowBanner(string message, float duration = -1f)
        {
            if (bannerText == null) return;

            float showTime = duration > 0f ? duration : defaultDuration;
            bannerText.text = message;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            _activeRoutine = StartCoroutine(ShowRoutine(showTime));
        }

        private IEnumerator ShowRoutine(float visibleDuration)
        {
            // Fade in
            float t = 0f;
            while (t < fadeInDuration)
            {
                t += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
                yield return null;
            }
            _canvasGroup.alpha = 1f;

            // Stay visible
            yield return new WaitForSeconds(visibleDuration);

            // Fade out
            t = 0f;
            while (t < fadeOutDuration)
            {
                t += Time.deltaTime;
                _canvasGroup.alpha = 1f - Mathf.Clamp01(t / fadeOutDuration);
                yield return null;
            }
            _canvasGroup.alpha = 0f;
            _activeRoutine = null;
        }
    }
}
