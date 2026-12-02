using System.Collections;
using UnityEngine;
using KnightsJn.Core;

namespace KnightsJn.Enemies
{
    /// <summary>
    /// Basic melee enemy (Goblin) for the forest tutorial.
    /// Waits until activated by the merchant encounter, then chases and strikes the player.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public class GoblinEnemy : MonoBehaviour
    {
        [Header("Movement & Combat")]
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float windupDuration = 0.95f;
        [SerializeField] private float attackAnimationHitDelay = 0.25f;
        [SerializeField] private float attackCooldown = 1.1f;
        [SerializeField] private float knockbackForce = 4f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        private Rigidbody2D _rb;
        private Health _health;
        private Animator _animator;
        private Transform _target;
        private Color _originalColor = Color.white;
        private Vector2 _lastFacingDir = Vector2.down;
        private CombatTelegraph2D _attackTelegraph;

        private bool _isActive;
        private bool _isAttacking;
        private bool _isHitFlashing;
        private Coroutine _flashCoroutine;
        private float _cooldownTimer;
        private float _knockbackTimer;
        private Vector2 _knockbackVel;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _animator = GetComponent<Animator>();
            _attackTelegraph = new CombatTelegraph2D("GoblinAttackWarning");

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                _originalColor = bodyRenderer.color;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetFloat("MoveX", 0f);
                _animator.SetFloat("MoveY", -1f);
                _animator.SetBool("IsMoving", false);
            }
        }

        private void OnEnable()
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            _health.OnDamaged -= HandleDamaged;
            _health.OnDied -= HandleDied;
            _attackTelegraph?.Hide();
        }

        public void Activate(Transform playerTarget)
        {
            _target = playerTarget;
            _isActive = true;
        }

        private void Update()
        {
            if (!_isActive || _health.IsDead || _target == null)
            {
                UpdateAnimator(false);
                return;
            }

            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
            if (_knockbackTimer > 0f) _knockbackTimer -= Time.deltaTime;

            Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                _lastFacingDir = toTarget.normalized;
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.flipX = _animator == null && toTarget.x < -0.05f;
            }

            if (!_isAttacking && _cooldownTimer <= 0f)
            {
                float dist = toTarget.magnitude;
                if (dist <= attackRange)
                {
                    StartCoroutine(AttackRoutine());
                }
            }

            float targetDistance = toTarget.magnitude;
            bool shouldMove = !_isAttacking && (_knockbackTimer > 0f || targetDistance > attackRange * 0.85f);
            UpdateAnimator(shouldMove);
        }

        private void FixedUpdate()
        {
            if (!_isActive || _health.IsDead || _target == null)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_knockbackTimer > 0f)
            {
                _rb.linearVelocity = _knockbackVel;
                return;
            }

            if (_isAttacking)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
            if (toTarget.magnitude > attackRange * 0.85f)
            {
                _rb.linearVelocity = toTarget.normalized * moveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private IEnumerator AttackRoutine()
        {
            _isAttacking = true;
            _cooldownTimer = attackCooldown;
            bool playAttackAnimation = _animator != null && _animator.enabled &&
                                       _animator.runtimeAnimatorController != null;

            // Telegraph first, then start the swing so the visual hit lands with the damage.
            float animationLeadIn = playAttackAnimation ? attackAnimationHitDelay : 0f;
            float windupTime = Mathf.Max(0f, windupDuration - animationLeadIn);
            float elapsed = 0f;
            while (elapsed < windupTime)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, windupTime));
                _attackTelegraph?.ShowCircle(transform.position, attackRange + 0.35f, progress, new Color(1f, 0.66f, 0.12f));
                if (bodyRenderer != null && !_isHitFlashing)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 15f);
                    bodyRenderer.color = Color.Lerp(_originalColor, new Color(1f, 0.68f, 0.22f), 0.35f + pulse * 0.4f);
                }
                yield return null;
            }
            _attackTelegraph?.Hide();

            if (playAttackAnimation)
            {
                _animator.SetTrigger("Attack");
                yield return new WaitForSeconds(animationLeadIn);
            }

            if (!_health.IsDead && _target != null)
            {
                float dist = Vector2.Distance(transform.position, _target.position);
                if (dist <= attackRange + 0.35f && _target.TryGetComponent<Health>(out Health playerHealth))
                {
                    Vector2 kbDir = ((Vector2)_target.position - (Vector2)transform.position).normalized;
                    playerHealth.TakeDamage(attackDamage, kbDir, knockbackForce);
                }
            }

            if (bodyRenderer != null && !_isHitFlashing)
            {
                bodyRenderer.color = _originalColor;
            }

            _isAttacking = false;
        }

        private void OnDestroy()
        {
            _attackTelegraph?.Dispose();
        }

        private void UpdateAnimator(bool isMoving)
        {
            if (_animator == null || !_animator.enabled || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            Vector2 facing = _lastFacingDir;
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            {
                facing = new Vector2(Mathf.Sign(facing.x), 0f);
            }
            else
            {
                facing = new Vector2(0f, Mathf.Sign(facing.y));
            }

            _animator.SetFloat("MoveX", facing.x);
            _animator.SetFloat("MoveY", facing.y);
            _animator.SetBool("IsMoving", isMoving && !_isAttacking);
        }

        private void HandleDamaged(int amount, Vector2 kbDir, float kbForce)
        {
            if (kbForce > 0f && kbDir.sqrMagnitude > 0.001f)
            {
                _knockbackVel = kbDir.normalized * kbForce;
                _knockbackTimer = 0.12f;
            }

            if (bodyRenderer != null)
            {
                if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
                _flashCoroutine = StartCoroutine(FlashHit());
            }
        }

        private IEnumerator FlashHit()
        {
            _isHitFlashing = true;
            bodyRenderer.color = Color.white;
            yield return new WaitForSeconds(0.07f);
            _isHitFlashing = false;
            _flashCoroutine = null;
            if (!_health.IsDead && bodyRenderer != null)
            {
                bodyRenderer.color = _isAttacking ? new Color(1f, 0.75f, 0.35f) : _originalColor;
            }
        }

        private void HandleDied()
        {
            _isActive = false;
            _attackTelegraph?.Hide();
            StopAllCoroutines();
            Destroy(gameObject, 0.05f);
        }
    }
}
