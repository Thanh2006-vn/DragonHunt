using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KnightsJn.Player;

namespace KnightsJn.UI
{
    /// <summary>
    /// Displays Dash cooldown progress (Knight / Archer) or Shield Block status (Paladin).
    /// </summary>
    public class AbilityStatusUI : MonoBehaviour
    {
        [SerializeField] private KnightController targetPlayer;
        [SerializeField] private Slider cooldownSlider;
        [SerializeField] private Image fillImage;
        [SerializeField] private TMP_Text statusLabel;

        [Header("Colors")]
        [SerializeField] private Color readyColor = new Color(0.25f, 0.85f, 1f, 1f);
        [SerializeField] private Color rechargingColor = new Color(0.45f, 0.55f, 0.65f, 1f);
        [SerializeField] private Color blockingColor = new Color(1f, 0.82f, 0.25f, 1f);

        private void Awake()
        {
            if (targetPlayer == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) targetPlayer = playerObj.GetComponent<KnightController>();
            }
        }

        private void Update()
        {
            if (targetPlayer == null) return;

            if (targetPlayer.UsesBlockAbility)
            {
                bool blocking = targetPlayer.IsBlockingNow;
                if (cooldownSlider != null)
                {
                    cooldownSlider.maxValue = 1f;
                    cooldownSlider.value = 1f;
                }

                if (fillImage != null)
                {
                    fillImage.color = blocking ? blockingColor : readyColor;
                }

                if (statusLabel != null)
                {
                    statusLabel.text = blocking ? "SHIELD: BLOCKING" : "SHIELD [Hold Space]";
                }
            }
            else
            {
                float ratio = targetPlayer.DashReadyRatio;
                bool ready = ratio >= 0.99f;

                if (cooldownSlider != null)
                {
                    cooldownSlider.maxValue = 1f;
                    cooldownSlider.value = ratio;
                }

                if (fillImage != null)
                {
                    fillImage.color = ready ? readyColor : rechargingColor;
                }

                if (statusLabel != null)
                {
                    statusLabel.text = ready ? "DASH [Space] READY" : "DASH RECHARGING...";
                }
            }
        }
    }
}
