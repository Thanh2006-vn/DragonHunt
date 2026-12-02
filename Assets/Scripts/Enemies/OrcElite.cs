using System.Collections;
using UnityEngine;
using KnightsJn.Core;

namespace KnightsJn.Enemies
{
    /// <summary>
    /// Forest tutorial Elite enemy (Orc).
    /// Spawns after Goblins are defeated. Features a close melee attack and a telegraphed
    /// heavy mace slam with a narrow, long hitbox and matching windup warning shapes.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public class OrcElite : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 2.6f;

        [Header("Basic Melee Attack")]
        [SerializeField] private float basicAttackRange = 1.6f;
        [SerializeField] private int basicDamage = 15;
        [SerializeField] private float basicWindup = 1.0f;

        [Header("Heavy Mace Slam (Narrow & Long)")]
        [SerializeField] private float slamTriggerRange = 4.8f;
        [SerializeField] private float slamLength = 5.5f;
        [SerializeField] private float slamWidth = 1.15f;
        [SerializeField] private int slamDamage = 25;
        [SerializeField] private float slamWindup = 1.2f;
        [SerializeField] private float slamAimLockTime = 0.4f;
        [SerializeField] private float slamRecovery = 0.65f;
        [SerializeField] private float slamCooldown = 3.2f;

        [Header("General Combat")]
        [SerializeField] private float attackCooldown = 1.4f;
        [SerializeField] private float knockbackForce = 7f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Transform maceVisual;
        [SerializeField] private Transform slamImpactVisual;

        private Rigidbody2D _rb;
        private Health _health;
        private KnightsJn.Player.PixelKnightsSpriteAnimator _pixelAnimator;
        private Transform _target;
        private Color _originalColor = Color.white;
        private Vector3 _originalScale;
        private CombatTelegraph2D _attackTelegraph;

        private bool _isActive;
        private bool _isPerformingAction;
        private bool _isHitFlashing;
        private Coroutine _flashCoroutine;
        private float _attackTimer;
        private float _slamTimer;
        private float _knockbackTimer;
        private Vector2 _knockbackVel;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _attackTelegraph = new CombatTelegraph2D("OrcAttackWarning");
            _pixelAnimator = GetComponent<KnightsJn.Player.PixelKnightsSpriteAnimator>();
            if (_pixelAnimator == null) _pixelAnimator = gameObject.AddComponent<KnightsJn.Player.PixelKnightsSpriteAnimator>();

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _originalScale = transform.localScale;

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                _originalColor = bodyRenderer.color;
            }

            if (_pixelAnimator != null && _pixelAnimator.Configure("Orc_Brute"))
            {
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = Color.white;
                    _originalColor = Color.white;
                }
                Animator legacyAnimator = GetComponent<Animator>();
                if (legacyAnimator != null) legacyAnimator.enabled = false;
                if (maceVisual != null)
                {
                    SpriteRenderer[] oldMaceSprites = maceVisual.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (SpriteRenderer oldMaceSprite in oldMaceSprites) oldMaceSprite.enabled = false;
                }
            }

            if (slamImpactVisual != null)
            {
                slamImpactVisual.gameObject.SetActive(false);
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
            _slamTimer = 1.2f;
        }

        private void Update()
        {
            if (!_isActive || _health.IsDead || _target == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_slamTimer > 0f) _slamTimer -= dt;
            if (_knockbackTimer > 0f) _knockbackTimer -= dt;

            if (!_isPerformingAction)
            {
                FaceTarget();

                float dist = Vector2.Distance(transform.position, _target.position);
                if (_slamTimer <= 0f && dist <= slamTriggerRange)
                {
                    StartCoroutine(HeavyMaceSlamRoutine());
                }
                else if (_attackTimer <= 0f && dist <= basicAttackRange)
                {
                    StartCoroutine(BasicAttackRoutine());
                }
            }

            if (_pixelAnimator != null && _target != null && !_isPerformingAction)
            {
                Vector2 facing = (Vector2)_target.position - (Vector2)transform.position;
                _pixelAnimator.SetMotion(_rb.linearVelocity, facing);
            }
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

            if (_isPerformingAction)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
            if (toTarget.magnitude > basicAttackRange * 0.85f)
            {
                _rb.linearVelocity = toTarget.normalized * moveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private void FaceTarget()
        {
            if (bodyRenderer == null || _target == null) return;

            if (_pixelAnimator == null || !_pixelAnimator.IsConfigured)
                bodyRenderer.flipX = _target.position.x < transform.position.x;
            else
                bodyRenderer.flipX = false;
            _pixelAnimator?.SetFacing((Vector2)_target.position - (Vector2)transform.position);
        }

        private IEnumerator BasicAttackRoutine()
        {
            _isPerformingAction = true;
            _attackTimer = attackCooldown;
            Vector2 attackDir = _target != null
                ? (Vector2)_target.position - (Vector2)transform.position
                : Vector2.down;
            _pixelAnimator?.BeginAttackWindup(attackDir);

            if (bodyRenderer != null)
            {
                bodyRenderer.color = new Color(1f, 0.65f, 0.3f);
            }

            float elapsed = 0f;
            while (elapsed < basicWindup)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / basicWindup);
                _attackTelegraph?.ShowCircle(transform.position, basicAttackRange + 0.4f, t, new Color(1f, 0.66f, 0.12f));
                if (bodyRenderer != null && !_isHitFlashing)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 14f);
                    bodyRenderer.color = Color.Lerp(_originalColor, new Color(1f, 0.64f, 0.18f), 0.35f + pulse * 0.4f);
                }
                yield return null;
            }
            _attackTelegraph?.Hide();

            if (!_health.IsDead && _target != null)
            {
                float dist = Vector2.Distance(transform.position, _target.position);
                if (dist <= basicAttackRange + 0.4f && _target.TryGetComponent<Health>(out Health playerHealth))
                {
                    _pixelAnimator?.HoldStrikePose(attackDir);
                    Vector2 kbDir = ((Vector2)_target.position - (Vector2)transform.position).normalized;
                    playerHealth.TakeDamage(basicDamage, kbDir, knockbackForce * 0.7f);
                }
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.color = _originalColor;
            }

            _pixelAnimator?.EndHeldAttack();
            _isPerformingAction = false;
        }

        private IEnumerator HeavyMaceSlamRoutine()
        {
            _isPerformingAction = true;
            _slamTimer = slamCooldown;
            _attackTimer = attackCooldown;

            // Aim at the player's current position during the windup, then lock briefly before impact.
            Vector2 slamDir = ((Vector2)_target.position - (Vector2)transform.position).normalized;
            if (slamDir.sqrMagnitude < 0.001f) slamDir = Vector2.left;
            _pixelAnimator?.BeginAttackWindup(slamDir);

            float slamAngle = Mathf.Atan2(slamDir.y, slamDir.x) * Mathf.Rad2Deg;
            float aimLockStart = Mathf.Max(0f, slamWindup - slamAimLockTime);
            float strikePoseStart = Mathf.Max(0f, slamWindup - (_pixelAnimator != null
                ? _pixelAnimator.AttackFrameDuration
                : 0.16f));
            bool strikePoseShown = false;

            // Orc raises the mace while a matching narrow rectangular danger lane grows brighter.
            float elapsed = 0f;
            while (elapsed < slamWindup)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slamWindup);

                if (elapsed < aimLockStart && _target != null)
                {
                    Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
                    if (toTarget.sqrMagnitude > 0.001f)
                    {
                        slamDir = toTarget.normalized;
                        slamAngle = Mathf.Atan2(slamDir.y, slamDir.x) * Mathf.Rad2Deg;
                    }
                }
                _pixelAnimator?.SetFacing(slamDir);
                _attackTelegraph?.ShowBox(transform.position, slamDir, slamLength, slamWidth, t, new Color(1f, 0.2f, 0.12f));
                if (!strikePoseShown && elapsed >= strikePoseStart)
                {
                    _pixelAnimator?.HoldStrikePose(slamDir);
                    strikePoseShown = true;
                }

                transform.localScale = _originalScale * Mathf.Lerp(1f, 1.22f, t);

                if (bodyRenderer != null && !_isHitFlashing)
                {
                    bodyRenderer.color = Color.Lerp(_originalColor, new Color(1f, 0.85f, 0.2f), t);
                }

                if (maceVisual != null)
                {
                    maceVisual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 110f, t));
                }

                yield return null;
            }

            transform.localScale = _originalScale;
            if (maceVisual != null)
            {
                maceVisual.localRotation = Quaternion.Euler(0f, 0f, -20f);
            }
            _attackTelegraph?.Hide();

            // Execute narrow & long slam hitbox
            Vector2 boxCenter = (Vector2)transform.position + slamDir * (slamLength * 0.5f);
            Vector2 boxSize = new Vector2(slamLength, slamWidth);
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, slamAngle);

            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Player") && hit.TryGetComponent<Health>(out Health playerHealth))
                {
                    playerHealth.TakeDamage(slamDamage, slamDir, knockbackForce);
                }
            }

            // Brief impact visual so the narrow long strike feels weighty
            if (slamImpactVisual != null)
            {
                slamImpactVisual.position = boxCenter;
                slamImpactVisual.rotation = Quaternion.Euler(0f, 0f, slamAngle);
                slamImpactVisual.localScale = new Vector3(slamLength, slamWidth, 1f);
                slamImpactVisual.gameObject.SetActive(true);
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.color = _originalColor;
            }

            yield return new WaitForSeconds(0.16f);

            if (slamImpactVisual != null)
            {
                slamImpactVisual.gameObject.SetActive(false);
            }

            if (maceVisual != null)
            {
                maceVisual.localRotation = Quaternion.identity;
            }

            _pixelAnimator?.EndHeldAttack();

            yield return new WaitForSeconds(slamRecovery);
            _isPerformingAction = false;
        }

        private void HandleDamaged(int amount, Vector2 kbDir, float kbForce)
        {
            // Elite Orc resists heavy knockback while winding up a slam
            if (!_isPerformingAction && kbForce > 0f && kbDir.sqrMagnitude > 0.001f)
            {
                _knockbackVel = kbDir.normalized * (kbForce * 0.5f);
                _knockbackTimer = 0.08f;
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
                bodyRenderer.color = _originalColor;
            }
        }

        private void HandleDied()
        {
            _isActive = false;
            StopAllCoroutines();
            if (slamImpactVisual != null)
            {
                slamImpactVisual.gameObject.SetActive(false);
            }
            _attackTelegraph?.Hide();
            HitFeedbackFX.SpawnHitSparks(transform.position, new Color(1f, 0.6f, 0.2f), 12);
            HitFeedbackFX.TriggerHitstop(0.05f);
            Destroy(gameObject, 0.05f);
        }

        private void OnDestroy()
        {
            _attackTelegraph?.Dispose();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.left * (slamLength * 0.5f), new Vector3(slamLength, slamWidth, 0.1f));
        }
    }
}
