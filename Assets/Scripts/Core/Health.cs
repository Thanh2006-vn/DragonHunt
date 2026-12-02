using System;
using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>
    /// Reusable health component for the player, regular enemies, and the Dragon boss.
    /// Exposes events so UI and animation scripts stay decoupled from damage logic.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float hitInvincibilityDuration = 0.2f;

        private int _currentHealth;
        private float _invincibleTimer;
        private bool _externalInvincible;
        private float _damageMultiplier = 1f;

        public int MaxHealth => maxHealth;
        public int CurrentHealth => _currentHealth;
        public bool IsDead => _currentHealth <= 0;
        public bool IsInvincible => _externalInvincible || _invincibleTimer > 0f;

        /// <summary>Fired whenever health changes: (currentHealth, maxHealth).</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Fired when damage is successfully applied: (damageAmount, knockbackDirection, knockbackForce).</summary>
        public event Action<int, Vector2, float> OnDamaged;

        /// <summary>Fired once when health reaches zero.</summary>
        public event Action OnDied;

        private void Awake()
        {
            _currentHealth = maxHealth;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void Update()
        {
            if (_invincibleTimer > 0f)
            {
                _invincibleTimer -= Time.deltaTime;
            }
        }

        public void SetExternalInvincible(bool invincible)
        {
            _externalInvincible = invincible;
        }

        public void SetDamageMultiplier(float multiplier)
        {
            _damageMultiplier = Mathf.Clamp(multiplier, 0f, 10f);
        }

        public void SetMaxHealth(int newMaxHealth, bool healToFull = true)
        {
            maxHealth = Mathf.Max(1, newMaxHealth);
            if (healToFull)
            {
                _currentHealth = maxHealth;
            }
            else
            {
                _currentHealth = Mathf.Min(_currentHealth, maxHealth);
            }

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        public void TakeDamage(int amount, Vector2 knockbackDir = default, float knockbackForce = 0f)
        {
            if (IsDead || IsInvincible || amount <= 0)
            {
                return;
            }

            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(amount * _damageMultiplier));
            _currentHealth = Mathf.Max(0, _currentHealth - finalDamage);
            if (hitInvincibilityDuration > 0f)
            {
                _invincibleTimer = hitInvincibilityDuration;
            }

            bool isPlayer = CompareTag("Player");
            HitFeedbackFX.SpawnDamagePopup(transform.position, finalDamage, isPlayer);
            HitFeedbackFX.SpawnHitSparks(transform.position, isPlayer ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 0.9f, 0.4f));

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnDamaged?.Invoke(finalDamage, knockbackDir, knockbackForce);

            if (_currentHealth <= 0)
            {
                OnDied?.Invoke();
            }
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        public void ResetHealth()
        {
            _currentHealth = maxHealth;
            _invincibleTimer = 0f;
            _externalInvincible = false;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }
    }
}
