using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KnightsJn.Core;

namespace KnightsJn.UI
{
    /// <summary>
    /// Binds a UI Slider and optional label to a Health component via events.
    /// Works for both the Knight HUD and the Dragon Boss health bar.
    /// </summary>
    public class HealthBarUI : MonoBehaviour
    {
        [SerializeField] private Health targetHealth;
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text hpText;

        private void OnEnable()
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged += UpdateBar;
                UpdateBar(targetHealth.CurrentHealth, targetHealth.MaxHealth);
            }
        }

        private void OnDisable()
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged -= UpdateBar;
            }
        }

        public void Bind(Health health)
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged -= UpdateBar;
            }

            targetHealth = health;
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged += UpdateBar;
                UpdateBar(targetHealth.CurrentHealth, targetHealth.MaxHealth);
            }
        }

        private void UpdateBar(int current, int max)
        {
            if (slider != null)
            {
                slider.maxValue = max;
                slider.value = current;
            }

            if (hpText != null)
            {
                hpText.text = $"{current} / {max}";
            }
        }
    }
}
