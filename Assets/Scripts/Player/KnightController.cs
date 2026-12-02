using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using KnightsJn.Core;

namespace KnightsJn.Player
{
    /// <summary>
    /// Handles 8-directional top-down movement (WASD), character-specific Space action
    /// (Dash with i-frames for Knight/Archer, Hold Shield Block for Paladin), and character-specific
    /// Left Click attack (Sword Slash, Lance Thrust, or Ranged Arrow).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public class KnightController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;

        [Header("Dash (Space - Knight & Archer)")]
        [SerializeField] private float dashSpeed = 16f;
        [SerializeField] private float dashDuration = 0.18f;
        [SerializeField] private float dashCooldown = 0.7f;
        [SerializeField] private bool invincibleDuringDash = true;

        [Header("Block (Space Hold - Paladin)")]
        [SerializeField] private bool canBlockWithSpace = false;
        [SerializeField] private float blockDamageMultiplier = 0.5f;
        [SerializeField] private float blockMoveSpeedMultiplier = 0.6f;
        [SerializeField] private GameObject shieldVisual;

        [Header("Attack (Left Click)")]
        [SerializeField] private WeaponStyle weaponStyle = WeaponStyle.SwordSlash;
        [SerializeField] private int attackDamage = 20;
        [SerializeField] private float attackRange = 1.2f;
        [SerializeField] private float attackRadius = 0.65f;
        [SerializeField] private float attackCooldown = 0.35f;
        [SerializeField] private float pixelAttackHitDelay = 0.16f;
        [SerializeField] private float knockbackForce = 6f;
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Ranged Attack (Archer)")]
        [SerializeField] private ArrowProjectile arrowPrefab;
        [SerializeField] private float projectileSpeed = 15f;

        [Header("Visual Feedback (Optional)")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Color dashTint = new Color(0.7f, 0.9f, 1f, 0.75f);
        [SerializeField] private Color blockTint = new Color(0.85f, 0.95f, 1f, 1f);

        private Rigidbody2D _rb;
        private Health _health;
        private Animator _animator;
        private PixelKnightsSpriteAnimator _pixelAnimator;
        private Camera _mainCamera;

        private Vector2 _moveInput;
        private Vector2 _lastFacingDir = Vector2.right;
        private Vector2 _dashDir;
        private Vector2 _knockbackVel;

        private bool _controlsEnabled = true;
        private bool _isDashing;
        private bool _isBlocking;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _attackCooldownTimer;
        private float _knockbackTimer;
        private float _actionResumeLockTimer;
        private float _dashDustTimer;
        private Color _originalColor = Color.white;
        private TrailRenderer _weaponTrail;

        private static Sprite _fallbackSquareSprite;

        public bool UsesBlockAbility => canBlockWithSpace;
        public bool IsBlockingNow => _isBlocking;
        public float DashReadyRatio => dashCooldown <= 0f ? 1f : Mathf.Clamp01(1f - (_dashCooldownTimer / dashCooldown));

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _animator = GetComponent<Animator>();
            _pixelAnimator = GetComponent<PixelKnightsSpriteAnimator>();
            if (_pixelAnimator == null) _pixelAnimator = gameObject.AddComponent<PixelKnightsSpriteAnimator>();
            _mainCamera = Camera.main;

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            ApplySelectedCharacter();

            if (bodyRenderer != null)
            {
                _originalColor = bodyRenderer.color;
            }

            if (shieldVisual != null)
            {
                shieldVisual.SetActive(false);
            }

            EnsureWeaponTrail();
        }

        private void EnsureWeaponTrail()
        {
            if (weaponPivot == null) return;

            _weaponTrail = weaponPivot.GetComponentInChildren<TrailRenderer>(true);
            if (_weaponTrail != null) return;

            Transform trailHost = weaponPivot.childCount > 0 ? weaponPivot.GetChild(0) : weaponPivot;
            _weaponTrail = trailHost.gameObject.AddComponent<TrailRenderer>();
            _weaponTrail.time = 0.12f;
            _weaponTrail.startWidth = 0.35f;
            _weaponTrail.endWidth = 0.02f;
            _weaponTrail.sortingOrder = 5;
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                _weaponTrail.material = new Material(spriteShader);
            }
            _weaponTrail.startColor = new Color(0.95f, 0.97f, 1f, 0.7f);
            _weaponTrail.endColor = new Color(0.95f, 0.97f, 1f, 0f);
        }

        private void ApplySelectedCharacter()
        {
            CharacterData data = GameSession.GetSelectedCharacter();
            if (data == null) return;

            string pixelArtCharacter = data.characterClass switch
            {
                CharacterClass.Paladin => "Paladin",
                CharacterClass.Archer => "Archer",
                _ => "Knight_Blue"
            };
            bool useNewPixelArt = _pixelAnimator != null && _pixelAnimator.Configure(pixelArtCharacter);
            bool useLegacyKnightAnimator = data.characterClass == CharacterClass.Knight &&
                                           _animator != null &&
                                           _animator.runtimeAnimatorController != null;
            if (_animator != null)
            {
                _animator.enabled = !useNewPixelArt && useLegacyKnightAnimator;
            }

            moveSpeed = data.moveSpeed;
            attackDamage = data.attackDamage;
            attackCooldown = data.attackCooldown;
            weaponStyle = data.weaponStyle;
            attackRange = data.attackRange;
            attackRadius = data.attackRadius;
            projectileSpeed = data.projectileSpeed;
            canBlockWithSpace = data.canBlockWithSpace;
            blockDamageMultiplier = data.blockDamageMultiplier;
            blockMoveSpeedMultiplier = data.blockMoveSpeedMultiplier;

            _health.SetMaxHealth(data.maxHealth, true);

            if (bodyRenderer != null)
            {
                if (data.characterSprite != null)
                {
                    bodyRenderer.sprite = data.characterSprite;
                    bodyRenderer.color = Color.white;
                }
                else
                {
                    bodyRenderer.color = (useNewPixelArt || useLegacyKnightAnimator) ? Color.white : data.bodyColor;
                }
            }

            if (weaponPivot != null)
            {
                SpriteRenderer weaponSprite = weaponPivot.GetComponentInChildren<SpriteRenderer>(true);
                if (weaponSprite != null)
                {
                    weaponSprite.color = data.weaponColor;
                    if (useNewPixelArt) weaponSprite.enabled = false;
                }
            }
        }

        public void SetControlsEnabled(bool enabled)
        {
            _controlsEnabled = enabled;
            if (!enabled)
            {
                _moveInput = Vector2.zero;
                if (_isDashing) EndDash();
                if (_isBlocking) SetBlocking(false);
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
            }
            else
            {
                // Prevent the click/key used to close Dialogue or Pause from triggering an attack/dash on the same frame
                _actionResumeLockTimer = 0.12f;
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
        }

        private void Update()
        {
            if (_health.IsDead || !_controlsEnabled)
            {
                _moveInput = Vector2.zero;
                UpdateAnimator();
                return;
            }

            UpdateTimers();
            ReadInput();
            UpdateFacingVisual();
            UpdateAnimator();
        }

        private void UpdateAnimator()
        {
            if (_pixelAnimator != null && _pixelAnimator.IsConfigured)
            {
                _pixelAnimator.SetMotion(_moveInput, _lastFacingDir);
                return;
            }

            if (_animator == null || !_animator.enabled || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            Vector2 facing = _lastFacingDir;
            if (facing.sqrMagnitude < 0.0001f)
            {
                facing = Vector2.down;
            }

            // The current sprite set has four facings, so reduce mouse/diagonal directions to one axis.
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
            _animator.SetBool("IsMoving", _moveInput.sqrMagnitude > 0.01f || _isDashing || _knockbackTimer > 0f);
        }

        private void FixedUpdate()
        {
            if (_health.IsDead || !_controlsEnabled)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_knockbackTimer > 0f)
            {
                _rb.linearVelocity = _knockbackVel;
                return;
            }

            if (_isDashing)
            {
                _rb.linearVelocity = _dashDir * dashSpeed;
                return;
            }

            float currentSpeed = _isBlocking ? moveSpeed * blockMoveSpeedMultiplier : moveSpeed;
            _rb.linearVelocity = _moveInput * currentSpeed;
        }

        private void UpdateTimers()
        {
            float dt = Time.deltaTime;

            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;
            if (_knockbackTimer > 0f) _knockbackTimer -= dt;
            if (_actionResumeLockTimer > 0f) _actionResumeLockTimer -= dt;

            if (_isDashing)
            {
                _dashTimer -= dt;
                _dashDustTimer -= dt;
                if (_dashDustTimer <= 0f)
                {
                    _dashDustTimer = 0.045f;
                    HitFeedbackFX.SpawnDustPuff(transform.position, 1);
                }

                if (_dashTimer <= 0f)
                {
                    EndDash();
                }
            }
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 rawMove = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) rawMove.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) rawMove.y -= 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) rawMove.x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) rawMove.x += 1f;
            }

            _moveInput = rawMove.sqrMagnitude > 0.01f ? rawMove.normalized : Vector2.zero;

            if (_moveInput.sqrMagnitude > 0.01f)
            {
                _lastFacingDir = _moveInput;
            }

            bool canTriggerActions = _actionResumeLockTimer <= 0f;

            // Space: Hold to Block (Paladin) or Tap to Dash (Knight / Archer)
            if (canBlockWithSpace)
            {
                bool holdingSpace = canTriggerActions && keyboard != null && keyboard.spaceKey.isPressed;
                if (holdingSpace != _isBlocking)
                {
                    SetBlocking(holdingSpace);
                }
            }
            else if (canTriggerActions && keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !_isDashing && _dashCooldownTimer <= 0f)
            {
                StartDash();
            }

            // Left Click: Character-specific attack aimed toward mouse cursor
            if (canTriggerActions && mouse != null && mouse.leftButton.wasPressedThisFrame && _attackCooldownTimer <= 0f && !_isDashing)
            {
                PerformAttack();
            }
        }

        private void SetBlocking(bool blocking)
        {
            _isBlocking = blocking;
            _health.SetDamageMultiplier(_isBlocking ? blockDamageMultiplier : 1f);

            if (shieldVisual != null)
            {
                shieldVisual.SetActive(_isBlocking);
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.color = _isBlocking ? blockTint : _originalColor;
            }
        }

        private void StartDash()
        {
            _isDashing = true;
            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;

            _dashDir = _moveInput.sqrMagnitude > 0.01f ? _moveInput : GetMouseAimDirection();

            if (invincibleDuringDash)
            {
                _health.SetExternalInvincible(true);
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.color = dashTint;
            }

            _dashDustTimer = 0.04f;
            HitFeedbackFX.SpawnDustPuff(transform.position, 3);
        }

        private void EndDash()
        {
            _isDashing = false;
            _health.SetExternalInvincible(false);

            if (bodyRenderer != null)
            {
                bodyRenderer.color = _isBlocking ? blockTint : _originalColor;
            }
        }

        private void PerformAttack()
        {
            _attackCooldownTimer = attackCooldown;

            Vector2 aimDir = GetMouseAimDirection();
            _lastFacingDir = aimDir;

            // Use the sprite attack pose and land melee/projectile effects on its strike frame.
            bool playPixelArtAttack = _pixelAnimator != null && _pixelAnimator.IsConfigured;
            bool playLegacyAnimatorAttack = _animator != null && _animator.enabled &&
                                            _animator.runtimeAnimatorController != null &&
                                            HasAnimatorTrigger("Attack");
            if (playPixelArtAttack)
            {
                _pixelAnimator.PlayAttack(aimDir);
            }
            else if (playLegacyAnimatorAttack)
            {
                _animator.SetTrigger("Attack");
            }

            switch (weaponStyle)
            {
                case WeaponStyle.SwordSlash:
                    if (playPixelArtAttack || playLegacyAnimatorAttack)
                    {
                        StartCoroutine(PerformCircleMeleeHitAfterDelay(aimDir));
                    }
                    else
                    {
                        PerformCircleMeleeHit(aimDir);
                    }
                    if (weaponPivot != null && !playPixelArtAttack)
                    {
                        StopCoroutine(nameof(PlaySlashVisual));
                        StartCoroutine(PlaySlashVisual(aimDir));
                    }
                    break;

                case WeaponStyle.LanceThrust:
                    if (playPixelArtAttack)
                    {
                        StartCoroutine(PerformLanceThrustHitAfterDelay(aimDir));
                    }
                    else
                    {
                        PerformLanceThrustHit(aimDir);
                    }
                    if (weaponPivot != null)
                    {
                        StopCoroutine(nameof(PlayThrustVisual));
                        StartCoroutine(PlayThrustVisual(aimDir));
                    }
                    break;

                case WeaponStyle.BowRanged:
                    if (playPixelArtAttack)
                    {
                        StartCoroutine(FireArrowAfterDelay(aimDir));
                    }
                    else
                    {
                        FireArrow(aimDir);
                    }
                    break;
            }
        }

        private IEnumerator PerformLanceThrustHitAfterDelay(Vector2 aimDir)
        {
            yield return new WaitForSeconds(pixelAttackHitDelay);
            PerformLanceThrustHit(aimDir);
        }

        private IEnumerator FireArrowAfterDelay(Vector2 aimDir)
        {
            yield return new WaitForSeconds(pixelAttackHitDelay);
            FireArrow(aimDir);
        }

        private IEnumerator PerformCircleMeleeHitAfterDelay(Vector2 aimDir)
        {
            yield return new WaitForSeconds(pixelAttackHitDelay);
            PerformCircleMeleeHit(aimDir);
        }

        private bool HasAnimatorTrigger(string parameterName)
        {
            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    return true;
                }
            }

            return false;
        }

        private void PerformCircleMeleeHit(Vector2 aimDir)
        {
            Vector2 hitCenter = (Vector2)transform.position + aimDir * attackRange;
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRadius, targetLayers);
            ApplyMeleeDamage(hits);
        }

        private void PerformLanceThrustHit(Vector2 aimDir)
        {
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            Vector2 boxCenter = (Vector2)transform.position + aimDir * (attackRange * 0.55f);
            Vector2 boxSize = new Vector2(attackRange, attackRadius);
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, angle, targetLayers);
            ApplyMeleeDamage(hits);
        }

        private void ApplyMeleeDamage(Collider2D[] hits)
        {
            HashSet<Health> damagedTargets = new HashSet<Health>();

            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject == gameObject || hit.CompareTag("Player"))
                {
                    continue;
                }

                Health targetHealth = hit.GetComponentInParent<Health>();
                if (targetHealth == null || targetHealth == _health || targetHealth.CompareTag("Player"))
                {
                    continue;
                }

                // Prevent multi-collider bosses (e.g. Body + Head) from taking double damage in one swing
                if (!damagedTargets.Add(targetHealth))
                {
                    continue;
                }

                Vector2 kbDir = ((Vector2)targetHealth.transform.position - (Vector2)transform.position).normalized;
                targetHealth.TakeDamage(attackDamage, kbDir, knockbackForce);
            }
        }

        private void FireArrow(Vector2 aimDir)
        {
            Vector3 spawnPos = transform.position + (Vector3)(aimDir * 0.7f);
            ArrowProjectile arrow;

            if (arrowPrefab != null)
            {
                arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                arrow = CreateFallbackArrow(spawnPos);
            }

            arrow.Launch(aimDir, projectileSpeed, attackDamage, attackRange);
        }

        private ArrowProjectile CreateFallbackArrow(Vector3 spawnPos)
        {
            GameObject arrowObj = new GameObject("Arrow");
            arrowObj.transform.position = spawnPos;

            SpriteRenderer sr = arrowObj.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteLibrary.LoadFrame(
                "PixelKnights/Arrow/arrow_right", new Vector2(0.5f, 0.5f), 32f);
            bool hasPixelArrow = sr.sprite != null;
            if (!hasPixelArrow) sr.sprite = GetFallbackSquareSprite();
            arrowObj.transform.localScale = hasPixelArrow ? Vector3.one * 2f : new Vector3(0.55f, 0.14f, 1f);
            sr.color = hasPixelArrow ? Color.white : new Color(1f, 0.95f, 0.55f, 1f);
            sr.sortingOrder = 2;

            return arrowObj.AddComponent<ArrowProjectile>();
        }

        private static Sprite GetFallbackSquareSprite()
        {
            if (_fallbackSquareSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _fallbackSquareSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 4f);
            }
            return _fallbackSquareSprite;
        }

        private Vector2 GetMouseAimDirection()
        {
            if (Mouse.current == null)
            {
                return _lastFacingDir;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera == null)
            {
                return _lastFacingDir;
            }

            Vector2 mouseScreen = Mouse.current.position.ReadValue();
            Vector3 mouseWorld = _mainCamera.ScreenToWorldPoint(
                new Vector3(mouseScreen.x, mouseScreen.y, -_mainCamera.transform.position.z));

            Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
            return dir.sqrMagnitude > 0.001f ? dir.normalized : _lastFacingDir;
        }

        private void UpdateFacingVisual()
        {
            if (bodyRenderer == null)
            {
                return;
            }

            Vector2 aimDir = GetMouseAimDirection();
            if (Mathf.Abs(aimDir.x) > 0.05f)
            {
                bodyRenderer.flipX = aimDir.x < 0f;
            }

            if (shieldVisual != null && _isBlocking)
            {
                float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                shieldVisual.transform.localPosition = (Vector3)(aimDir * 0.6f);
                shieldVisual.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private IEnumerator PlaySlashVisual(Vector2 aimDir)
        {
            weaponPivot.gameObject.SetActive(true);
            weaponPivot.localPosition = Vector3.zero;
            if (_weaponTrail != null) _weaponTrail.Clear();
            float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            float elapsed = 0f;
            const float swingDuration = 0.12f;

            while (elapsed < swingDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / swingDuration);
                float angle = baseAngle + Mathf.Lerp(-60f, 60f, t);
                weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }

            weaponPivot.gameObject.SetActive(false);
        }

        private IEnumerator PlayThrustVisual(Vector2 aimDir)
        {
            weaponPivot.gameObject.SetActive(true);
            if (_weaponTrail != null) _weaponTrail.Clear();
            float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            weaponPivot.rotation = Quaternion.Euler(0f, 0f, baseAngle);

            float elapsed = 0f;
            const float thrustDuration = 0.2f;
            while (elapsed < thrustDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / thrustDuration);
                float offset = Mathf.Sin(t * Mathf.PI) * 1.15f;
                weaponPivot.localPosition = (Vector3)(aimDir * offset);
                yield return null;
            }

            weaponPivot.localPosition = Vector3.zero;
            weaponPivot.gameObject.SetActive(false);
        }

        private void HandleDamaged(int amount, Vector2 kbDir, float kbForce)
        {
            float effectiveKb = _isBlocking ? kbForce * 0.15f : kbForce;
            if (effectiveKb > 0f && kbDir.sqrMagnitude > 0.001f)
            {
                _knockbackVel = kbDir.normalized * effectiveKb;
                _knockbackTimer = 0.12f;
            }

            if (bodyRenderer != null)
            {
                StartCoroutine(FlashRed());
            }
        }

        private IEnumerator FlashRed()
        {
            bodyRenderer.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            if (!_isDashing && bodyRenderer != null)
            {
                bodyRenderer.color = _isBlocking ? blockTint : _originalColor;
            }
        }

        private void HandleDied()
        {
            _isDashing = false;
            SetBlocking(false);
            _health.SetExternalInvincible(false);
            _rb.linearVelocity = Vector2.zero;
            Debug.Log("Player died!");
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 dir = Application.isPlaying ? _lastFacingDir : Vector2.right;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere((Vector2)transform.position + dir * attackRange, attackRadius);
        }
    }
}
