using UnityEngine;
using UnityEngine.SceneManagement;

namespace KnightsJn.Core
{
    /// <summary>
    /// Transitions the player to the target scene once unlocked.
    /// </summary>
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "BossArenaScene";
        [SerializeField] private SpriteRenderer portalVisual;
        [SerializeField] private Color lockedColor = new Color(0.4f, 0.4f, 0.4f, 0.5f);
        [SerializeField] private Color unlockedColor = new Color(0.3f, 0.9f, 1f, 1f);

        private bool _isLocked = true;

        public void SetLocked(bool locked)
        {
            _isLocked = locked;
            if (portalVisual != null)
            {
                portalVisual.color = _isLocked ? lockedColor : unlockedColor;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isLocked || !other.CompareTag("Player"))
            {
                return;
            }

            SceneManager.LoadScene(targetSceneName);
        }
    }
}
