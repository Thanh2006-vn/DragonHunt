using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KnightsJn.Core;
using KnightsJn.Player;
using KnightsJn.UI;

namespace KnightsJn.Enemies
{
    /// <summary>
    /// Dragon Boss AI driven by an explicit State Machine:
    /// FlyingToSpot (hidden & no collider, winged flyover across screen -> landing shadow)
    /// -> Telegraphing -> Attacking -> Resting -> repeat.
    /// Picks a random cardinal direction without repeating the immediately previous spot,
    /// and uses a 3-skill shuffle bag so all 3 skills appear each 3 turns without back-to-back repeats.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DragonBoss : MonoBehaviour
    {
        public enum BossState
        {
            Idle,
            FlyingToSpot,
            Telegraphing,
            Attacking,
            Resting,
            Dead
        }

        public enum DragonSkill
        {
            ClawSwipe,      // Raises Left/Right arm & swipes wide fan in front -> dodge away
            FakeBreath,     // Tilts head to one side (long delay), breathes fire on the OPPOSITE side
            MenacingBite    // Locks menacing gaze straight ahead -> straight narrow bite -> dodge sideways
        }

        [Header("Arena & 4-Direction Landing")]
        [SerializeField] private Transform[] landingPoints; // Assign 4 spots: North, South, East, West
        [SerializeField] private Transform arenaCenter;
        [SerializeField] private float flyDuration = 0.95f;
        [SerializeField] private float flySpanX = 14f;
        [SerializeField] private float flySpanY = 9.5f;
        [SerializeField] private float landingShadowDuration = 0.35f;
        [SerializeField] private float restDuration = 1.7f;
        [SerializeField] private float startDelay = 1.0f;

        [Header("Landing Impact (Shadow Zone Damage)")]
        [SerializeField] private float landingImpactRadius = 1.9f;
        [SerializeField] private int landingDamage = 15;
        [SerializeField] private float landingKnockbackForce = 9f;

        [Header("Difficulty & Phase 2 Enrage")]
        [SerializeField] private int easyMaxHealth = 350;
        [SerializeField] private int normalMaxHealth = 480;
        [SerializeField] private int hardMaxHealth = 620;
        [SerializeField] private float enrageThresholdRatio = 0.5f;
        [SerializeField] private float enrageComboDelay = 0.35f;

        [Header("Skill 1: Claw Swipe (Fan in Front - Dodge Away)")]
        [SerializeField] private float swipeWindup = 0.9f;
        [SerializeField] private float swipeRadius = 5.2f;
        [SerializeField] private float swipeHalfAngle = 95f;
        [SerializeField] private int swipeDamage = 20;

        [Header("Skill 2: Fake-Out Fire Breath (Tilt 1 Side, Breathe Opposite)")]
        [SerializeField] private float breathWindup = 1.5f;
        [SerializeField] private float breathActiveDuration = 0.65f;
        [SerializeField] private float breathRange = 11.5f;
        [SerializeField] private float breathConeHalfAngle = 50f;
        [SerializeField] private float breathOffsetAngle = 46f;
        [SerializeField] private int breathDamage = 25;

        [Header("Skill 3: Menacing Gaze -> Straight Bite (Dodge Sideways)")]
        [SerializeField] private float biteWindup = 1.2f;
        [SerializeField] private float biteLength = 11.5f;
        [SerializeField] private float biteWidth = 2.0f;
        [SerializeField] private int biteDamage = 30;

        [Header("Knockback & References")]
        [SerializeField] private float hitKnockbackForce = 8f;
        [SerializeField] private Transform playerTarget;
        [SerializeField] private CameraFollow2D cameraFollow;

        [Header("Landed Body & Two Arms (Optional Sprites)")]
        [SerializeField] private GameObject landedBodyRoot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private DragonFullBodyVisual fullBodyVisual;
        [SerializeField] private Transform headPivot;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private SpriteRenderer eyesRenderer;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private SpriteRenderer leftArmRenderer;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private SpriteRenderer rightArmRenderer;
        [SerializeField] private float armForwardOffset = 1.1f;
        [SerializeField] private float armSideOffset = 1.75f;

        [Header("Flyover & Attack Visuals")]
        [SerializeField] private Transform flyoverVisual;
        [SerializeField] private Transform landingShadowVisual;
        [SerializeField] private Transform swipeArcVisual;
        [SerializeField] private Transform breathConeVisual;
        [SerializeField] private Transform biteBeamVisual;

        [Header("Intro Dialogue")]
        [SerializeField] private DialogueUI introDialogueUI;
        [SerializeField] private DialogueLine[] introDialogue = new DialogueLine[]
        {
            new DialogueLine { speaker = "Ancient Dragon", text = "ROAAAR! Another mortal dares answer the bounty on my head? Show me what you've got!" }
        };

        private Health _health;
        private Collider2D[] _allColliders;
        private BossState _state = BossState.Idle;

        private int _lastSpotIndex = -1;

        private readonly List<DragonSkill> _skillBag = new List<DragonSkill>();
        private DragonSkill _lastSkill;
        private bool _hasLastSkill;

        private Vector2 _facingDir = Vector2.down;
        private Color _originalBodyColor = Color.white;
        private Color _originalHeadColor = Color.white;
        private Color _originalEyesColor = Color.yellow;
        private Color _originalLeftArmColor = Color.white;
        private Color _originalRightArmColor = Color.white;
        private Vector3 _originalScale;
        private Vector3 _flyoverBaseScale = new Vector3(4.5f, 3.2f, 1f);
        private Vector3 _shadowBaseScale = new Vector3(3.8f, 2.8f, 1f);
        private bool _isHitFlashing;
        private Coroutine _flashCoroutine;
        private CombatTelegraph2D _attackTelegraph;
        private DragonFullBodyVisual.WindupKind _windupKind;
        private float _windupProgress;
        private Vector2 _windupDirection = Vector2.down;

        private bool _enrageEnabled;
        private bool _doubleCastInPhase2;
        private bool _isPhase2;
        private float _baseSpeedFactor = 1f;
        private float _enrageSpeedFactor = 0.8f;
        private float _enrageRestDuration = 1.25f;
        private float _fightStartTime = -1f;
        private float _finalFightDuration;

        private float CurrentTimeFactor => _isPhase2 ? _enrageSpeedFactor : _baseSpeedFactor;
        public float FightDuration => _finalFightDuration > 0f
            ? _finalFightDuration
            : (_fightStartTime >= 0f ? Time.time - _fightStartTime : 0f);

        private static Sprite _fallbackSprite;

        public BossState CurrentState => _state;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _allColliders = GetComponentsInChildren<Collider2D>(true);
            _originalScale = transform.localScale;

            if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
            fullBodyVisual = GetComponent<DragonFullBodyVisual>();
            if (fullBodyVisual == null) fullBodyVisual = gameObject.AddComponent<DragonFullBodyVisual>();
            fullBodyVisual.Initialize();
            if (fullBodyVisual.IsReady)
            {
                if (bodyRenderer != null) bodyRenderer.enabled = false;
                bodyRenderer = fullBodyVisual.Renderer;
                if (headPivot != null) headPivot.gameObject.SetActive(false);
                if (leftArmPivot != null) leftArmPivot.gameObject.SetActive(false);
                if (rightArmPivot != null) rightArmPivot.gameObject.SetActive(false);
                if (headRenderer != null) headRenderer.enabled = false;
                if (eyesRenderer != null) eyesRenderer.enabled = false;
                if (leftArmRenderer != null) leftArmRenderer.enabled = false;
                if (rightArmRenderer != null) rightArmRenderer.enabled = false;
            }
            if (bodyRenderer != null) _originalBodyColor = bodyRenderer.color;
            if (headRenderer != null) _originalHeadColor = headRenderer.color;
            if (eyesRenderer != null) _originalEyesColor = eyesRenderer.color;
            if (leftArmRenderer != null) _originalLeftArmColor = leftArmRenderer.color;
            if (rightArmRenderer != null) _originalRightArmColor = rightArmRenderer.color;

            EnsureFallbackFlyoverAndShadow();
            _attackTelegraph = new CombatTelegraph2D("DragonAttackWarning");

            if (flyoverVisual != null) _flyoverBaseScale = flyoverVisual.localScale;
            if (landingShadowVisual != null) _shadowBaseScale = landingShadowVisual.localScale;

            DetachVisual(flyoverVisual);
            DetachVisual(landingShadowVisual);
            DetachVisual(swipeArcVisual);
            DetachVisual(breathConeVisual);
            DetachVisual(biteBeamVisual);
            HideAllAttackVisuals();
            ApplyDifficultySettings();
        }

        private void ApplyDifficultySettings()
        {
            switch (GameSession.SelectedDifficulty)
            {
                case HuntDifficulty.Easy:
                    _health.SetMaxHealth(easyMaxHealth, true);
                    restDuration = 1.8f;
                    _baseSpeedFactor = 1.0f;
                    _enrageEnabled = false;
                    _doubleCastInPhase2 = false;
                    break;

                case HuntDifficulty.Hard:
                    _health.SetMaxHealth(hardMaxHealth, true);
                    restDuration = 1.4f;
                    _baseSpeedFactor = 0.9f;
                    _enrageEnabled = true;
                    _enrageSpeedFactor = 0.75f;
                    _enrageRestDuration = 1.15f;
                    _doubleCastInPhase2 = true;
                    break;

                case HuntDifficulty.Normal:
                default:
                    _health.SetMaxHealth(normalMaxHealth, true);
                    restDuration = 1.55f;
                    _baseSpeedFactor = 1.0f;
                    _enrageEnabled = true;
                    _enrageSpeedFactor = 0.8f;
                    _enrageRestDuration = 1.25f;
                    _doubleCastInPhase2 = false;
                    break;
            }
        }

        private void EnsureFallbackFlyoverAndShadow()
        {
            if (flyoverVisual == null)
            {
                GameObject flyObj = new GameObject("DragonFlyover_Fallback");
                flyObj.transform.localScale = fullBodyVisual != null && fullBodyVisual.IsReady
                    ? new Vector3(1.3f, 1.3f, 1f)
                    : _flyoverBaseScale;
                SpriteRenderer sr = flyObj.AddComponent<SpriteRenderer>();
                sr.sprite = fullBodyVisual != null && fullBodyVisual.IsReady
                    ? fullBodyVisual.GetSprite(Vector2.down, false)
                    : GetFallbackSprite();
                sr.color = fullBodyVisual != null && fullBodyVisual.IsReady
                    ? Color.white
                    : new Color(0.85f, 0.2f, 0.2f, 0.9f);
                sr.sortingOrder = 15;
                flyoverVisual = flyObj.transform;
            }

            if (landingShadowVisual == null)
            {
                GameObject shadowObj = new GameObject("DragonLandingShadow_Fallback");
                shadowObj.transform.localScale = _shadowBaseScale;
                SpriteRenderer sr = shadowObj.AddComponent<SpriteRenderer>();
                sr.sprite = GetFallbackSprite();
                sr.color = new Color(0f, 0f, 0f, 0.55f);
                sr.sortingOrder = -2;
                landingShadowVisual = shadowObj.transform;
            }
        }

        private static Sprite GetFallbackSprite()
        {
            if (_fallbackSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 4f);
            }
            return _fallbackSprite;
        }

        private void DetachVisual(Transform visual)
        {
            if (visual != null)
            {
                visual.SetParent(null, true);
            }
        }

        private void OnDestroy()
        {
            if (flyoverVisual != null) Destroy(flyoverVisual.gameObject);
            if (landingShadowVisual != null) Destroy(landingShadowVisual.gameObject);
            if (swipeArcVisual != null) Destroy(swipeArcVisual.gameObject);
            if (breathConeVisual != null) Destroy(breathConeVisual.gameObject);
            if (biteBeamVisual != null) Destroy(biteBeamVisual.gameObject);
            _attackTelegraph?.Dispose();
        }

        private void LateUpdate()
        {
            if (fullBodyVisual == null || !fullBodyVisual.IsReady) return;
            fullBodyVisual.SetFacing(_facingDir);
            if (_state == BossState.Telegraphing && _windupKind != DragonFullBodyVisual.WindupKind.None)
                fullBodyVisual.SetWindup(_windupKind, _windupDirection, _windupProgress);
            else
                fullBodyVisual.SetWindup(DragonFullBodyVisual.WindupKind.None, _facingDir, 0f);
            fullBodyVisual.SetAttacking(_state == BossState.Attacking);
        }

        private void ShowWindup(DragonFullBodyVisual.WindupKind kind, Vector2 direction, float progress)
        {
            _windupKind = kind;
            _windupDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : _facingDir;
            _windupProgress = Mathf.Clamp01(progress);
        }

        private void HideWindupWarning()
        {
            _windupKind = DragonFullBodyVisual.WindupKind.None;
            _windupProgress = 0f;
            _attackTelegraph?.Hide();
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
            HideWindupWarning();
        }

        private void Start()
        {
            if (playerTarget == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) playerTarget = playerObj.transform;
            }

            if (cameraFollow == null && Camera.main != null)
            {
                cameraFollow = Camera.main.GetComponent<CameraFollow2D>();
            }

            UpdateFacingTowardArenaOrPlayer(aimAtPlayer: false);
            ResetArmsPose();

            if (introDialogueUI == null)
            {
                introDialogueUI = FindAnyObjectByType<DialogueUI>();
            }

            if (introDialogueUI != null && introDialogue != null && introDialogue.Length > 0)
            {
                KnightController knight = playerTarget != null ? playerTarget.GetComponent<KnightController>() : null;
                introDialogueUI.StartDialogue(introDialogue, knight, () => StartCoroutine(BossLoop(0.5f)));
            }
            else
            {
                StartCoroutine(BossLoop(startDelay));
            }
        }

        private IEnumerator BossLoop(float initialDelay)
        {
            _fightStartTime = Time.time;
            yield return new WaitForSeconds(initialDelay);

            while (_state != BossState.Dead && !_health.IsDead)
            {
                // 1. Disappear from arena, fly across screen toward target direction, show landing shadow, then land
                int nextSpot = DrawNextLandingSpotIndex();
                if (nextSpot >= 0)
                {
                    yield return StartCoroutine(FlyToSpotRoutine(landingPoints[nextSpot].position));
                }

                if (_health.IsDead) yield break;

                // 2. Choose skill(s): 1 skill normally, or 2 in Hard Phase 2
                int castCount = (_isPhase2 && _doubleCastInPhase2) ? 2 : 1;
                for (int i = 0; i < castCount; i++)
                {
                    if (_health.IsDead) yield break;
                    DragonSkill chosenSkill = PickNextSkill();
                    yield return StartCoroutine(ExecuteSkillRoutine(chosenSkill));

                    if (i < castCount - 1 && !_health.IsDead)
                    {
                        yield return new WaitForSeconds(enrageComboDelay);
                    }
                }

                if (_health.IsDead) yield break;

                // 3. Rest window so player can close in and deal damage
                yield return StartCoroutine(RestRoutine());
            }
        }

        private IEnumerator ExecuteSkillRoutine(DragonSkill skill)
        {
            switch (skill)
            {
                case DragonSkill.ClawSwipe:
                    yield return StartCoroutine(ClawSwipeRoutine());
                    break;
                case DragonSkill.FakeBreath:
                    yield return StartCoroutine(FakeBreathRoutine());
                    break;
                case DragonSkill.MenacingBite:
                    yield return StartCoroutine(MenacingBiteRoutine());
                    break;
            }
        }

        private int DrawNextLandingSpotIndex()
        {
            if (landingPoints == null || landingPoints.Length == 0)
            {
                return -1;
            }

            if (landingPoints.Length == 1)
            {
                _lastSpotIndex = 0;
                return 0;
            }

            // Pick any spot other than the immediately previous spot so player must watch the flyover
            int chosen;
            if (_lastSpotIndex < 0)
            {
                chosen = Random.Range(0, landingPoints.Length);
            }
            else
            {
                chosen = Random.Range(0, landingPoints.Length - 1);
                if (chosen >= _lastSpotIndex)
                {
                    chosen++;
                }
            }

            _lastSpotIndex = chosen;
            return chosen;
        }

        private DragonSkill PickNextSkill()
        {
            DragonSkill[] allSkills =
            {
                DragonSkill.ClawSwipe,
                DragonSkill.FakeBreath,
                DragonSkill.MenacingBite
            };

            return DrawFromShuffleBag(_skillBag, allSkills, ref _lastSkill, ref _hasLastSkill);
        }

        private static T DrawFromShuffleBag<T>(List<T> bag, T[] items, ref T lastItem, ref bool hasLast)
        {
            if (bag.Count == 0)
            {
                bag.AddRange(items);

                for (int i = bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }

                // Prevent immediate repeat across cycle boundaries
                if (hasLast && bag.Count > 1 && EqualityComparer<T>.Default.Equals(bag[0], lastItem))
                {
                    (bag[0], bag[1]) = (bag[1], bag[0]);
                }
            }

            T chosen = bag[0];
            bag.RemoveAt(0);
            lastItem = chosen;
            hasLast = true;
            return chosen;
        }

        private void SetLandedPresence(bool visible)
        {
            if (_allColliders != null)
            {
                foreach (Collider2D col in _allColliders)
                {
                    if (col != null) col.enabled = visible;
                }
            }

            _health.SetExternalInvincible(!visible);

            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = visible;
            }

            if (fullBodyVisual != null && fullBodyVisual.IsReady)
            {
                fullBodyVisual.SetVisible(visible);
                return;
            }

            if (landedBodyRoot != null)
            {
                landedBodyRoot.SetActive(visible);
            }
            else
            {
                if (headPivot != null) headPivot.gameObject.SetActive(visible);
                if (leftArmPivot != null) leftArmPivot.gameObject.SetActive(visible);
                if (rightArmPivot != null) rightArmPivot.gameObject.SetActive(visible);
            }
        }

        private IEnumerator FlyToSpotRoutine(Vector3 targetPos)
        {
            _state = BossState.FlyingToSpot;
            ResetHeadPose();
            ResetArmsPose();

            // Completely hide landed dragon & disable collider so it cannot block or push player
            SetLandedPresence(false);

            // Compute flyover path across screen pointing toward target landing direction
            Vector3 center = arenaCenter != null ? arenaCenter.position : Vector3.zero;
            Vector2 dirToSpot = ((Vector2)targetPos - (Vector2)center).normalized;

            Vector3 flyStart;
            Vector3 flyEnd;
            float flyAngle;

            if (Mathf.Abs(dirToSpot.y) >= Mathf.Abs(dirToSpot.x))
            {
                bool goingNorth = dirToSpot.y >= 0f;
                flyStart = new Vector3(center.x, center.y + (goingNorth ? -flySpanY : flySpanY), 0f);
                flyEnd = new Vector3(center.x, center.y + (goingNorth ? flySpanY : -flySpanY), 0f);
                flyAngle = goingNorth ? 90f : -90f;
            }
            else
            {
                bool goingEast = dirToSpot.x >= 0f;
                flyStart = new Vector3(center.x + (goingEast ? -flySpanX : flySpanX), center.y, 0f);
                flyEnd = new Vector3(center.x + (goingEast ? flySpanX : -flySpanX), center.y, 0f);
                flyAngle = goingEast ? 0f : 180f;
            }

            // 1. Winged flyover gliding across the screen to telegraph the upcoming direction
            float scaledFlyDuration = flyDuration * CurrentTimeFactor;
            if (flyoverVisual != null)
            {
                flyoverVisual.gameObject.SetActive(true);
                flyoverVisual.rotation = Quaternion.Euler(0f, 0f, flyAngle);

                float elapsed = 0f;
                while (elapsed < scaledFlyDuration)
                {
                    if (_health.IsDead) yield break;
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / scaledFlyDuration);
                    flyoverVisual.position = Vector3.Lerp(flyStart, flyEnd, t);

                    // Subtle wing-flap oscillation
                    float flap = 1f + Mathf.Sin(elapsed * 18f) * 0.14f;
                    flyoverVisual.localScale = new Vector3(_flyoverBaseScale.x, _flyoverBaseScale.y * flap, _flyoverBaseScale.z);
                    yield return null;
                }

                flyoverVisual.localScale = _flyoverBaseScale;
                flyoverVisual.gameObject.SetActive(false);
            }
            else
            {
                yield return new WaitForSeconds(scaledFlyDuration);
            }

            if (_health.IsDead) yield break;

            // 2. Show landing shadow for 0.35s at target spot before slamming down
            float scaledShadowDuration = landingShadowDuration * CurrentTimeFactor;
            if (landingShadowVisual != null && scaledShadowDuration > 0f)
            {
                landingShadowVisual.position = targetPos;
                landingShadowVisual.gameObject.SetActive(true);

                float shadowElapsed = 0f;
                while (shadowElapsed < scaledShadowDuration)
                {
                    if (_health.IsDead) yield break;
                    shadowElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(shadowElapsed / scaledShadowDuration);
                    landingShadowVisual.localScale = _shadowBaseScale * Mathf.Lerp(0.55f, 1.15f, t);
                    yield return null;
                }

                landingShadowVisual.localScale = _shadowBaseScale;
                landingShadowVisual.gameObject.SetActive(false);
            }

            // 3. Land at the new spot, restore body + collider, and deal landing impact damage
            transform.position = targetPos;
            transform.localScale = _originalScale;
            SetLandedPresence(true);

            UpdateFacingTowardArenaOrPlayer(aimAtPlayer: false);
            ResetHeadPose();
            ResetArmsPose();
            ApplyLandingImpact(targetPos);

            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.18f, 0.22f);
            }
        }

        private void ApplyLandingImpact(Vector3 impactCenter)
        {
            HitFeedbackFX.SpawnHitSparks(impactCenter, new Color(1f, 0.55f, 0.2f), 10);

            Collider2D[] hits = Physics2D.OverlapCircleAll(impactCenter, landingImpactRadius);
            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Player") && hit.TryGetComponent<Health>(out Health playerHealth))
                {
                    Vector2 pushDir = ((Vector2)hit.transform.position - (Vector2)impactCenter).normalized;
                    if (pushDir.sqrMagnitude < 0.001f) pushDir = _facingDir;
                    playerHealth.TakeDamage(landingDamage, pushDir, landingKnockbackForce);
                }
            }
        }

        private IEnumerator ClawSwipeRoutine()
        {
            _state = BossState.Telegraphing;
            UpdateFacingTowardArenaOrPlayer(aimAtPlayer: true);
            ResetArmsPose();

            Vector2 leftPerp = new Vector2(-_facingDir.y, _facingDir.x);
            bool useLeftArm = playerTarget != null
                ? Vector2.Dot(leftPerp, (Vector2)playerTarget.position - (Vector2)transform.position) >= 0f
                : Random.value < 0.5f;

            Transform activeArm = useLeftArm ? leftArmPivot : rightArmPivot;
            SpriteRenderer activeArmRenderer = useLeftArm ? leftArmRenderer : rightArmRenderer;
            Color originalArmColor = useLeftArm ? _originalLeftArmColor : _originalRightArmColor;
            float armSign = useLeftArm ? 1f : -1f;
            float baseAngle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;

            // Telegraph: clearly raise & pull back the chosen arm so player knows a swipe is coming
            float windup = swipeWindup * CurrentTimeFactor;
            float elapsed = 0f;
            while (elapsed < windup)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windup);
                ShowWindup(DragonFullBodyVisual.WindupKind.Swipe, _facingDir, t);
                _attackTelegraph?.ShowSector(transform.position, _facingDir, swipeRadius, swipeHalfAngle, t, new Color(1f, 0.62f, 0.12f));

                if (activeArm != null)
                {
                    activeArm.rotation = Quaternion.Euler(0f, 0f, baseAngle + armSign * Mathf.Lerp(25f, 90f, t));
                }

                if (activeArmRenderer != null)
                {
                    activeArmRenderer.color = Color.Lerp(originalArmColor, new Color(1f, 0.75f, 0.2f), t);
                }

                if (bodyRenderer != null && !_isHitFlashing)
                {
                    bodyRenderer.color = Color.Lerp(_originalBodyColor, new Color(1f, 0.75f, 0.35f), t * 0.5f);
                }

                yield return null;
            }

            HideWindupWarning();
            if (bodyRenderer != null) bodyRenderer.color = _originalBodyColor;

            // Attack: wide fan in front of dragon
            _state = BossState.Attacking;
            if (playerTarget != null && playerTarget.TryGetComponent<Health>(out Health playerHealth))
            {
                Vector2 toPlayer = (Vector2)playerTarget.position - (Vector2)transform.position;
                float angle = Vector2.Angle(_facingDir, toPlayer);
                if (toPlayer.magnitude <= swipeRadius && angle <= swipeHalfAngle)
                {
                    playerHealth.TakeDamage(swipeDamage, toPlayer.normalized, hitKnockbackForce);
                }
            }

            // Sweep the raised arm and fan visual across the front
            if (swipeArcVisual != null)
            {
                swipeArcVisual.gameObject.SetActive(true);
                swipeArcVisual.localScale = new Vector3(swipeRadius, swipeRadius * 0.35f, 1f);
            }

            float sweepElapsed = 0f;
            const float sweepDuration = 0.22f;
            while (sweepElapsed < sweepDuration)
            {
                sweepElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(sweepElapsed / sweepDuration);
                float currentAngle = baseAngle + armSign * Mathf.Lerp(swipeHalfAngle, -swipeHalfAngle, t);

                if (activeArm != null)
                {
                    activeArm.rotation = Quaternion.Euler(0f, 0f, currentAngle);
                }

                if (swipeArcVisual != null)
                {
                    Vector2 sweepDir = new Vector2(Mathf.Cos(currentAngle * Mathf.Deg2Rad), Mathf.Sin(currentAngle * Mathf.Deg2Rad));
                    swipeArcVisual.position = transform.position + (Vector3)(sweepDir * (swipeRadius * 0.5f));
                    swipeArcVisual.rotation = Quaternion.Euler(0f, 0f, currentAngle);
                }

                yield return null;
            }

            if (swipeArcVisual != null) swipeArcVisual.gameObject.SetActive(false);
            if (activeArmRenderer != null) activeArmRenderer.color = originalArmColor;
            ResetArmsPose();
        }

        private IEnumerator FakeBreathRoutine()
        {
            _state = BossState.Telegraphing;
            UpdateFacingTowardArenaOrPlayer(aimAtPlayer: true);
            ResetArmsPose();

            float tiltSign = Random.value < 0.5f ? 1f : -1f;
            float baseAngle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;
            float breathAngle = baseAngle + (-tiltSign) * breathOffsetAngle;
            Vector2 breathDir = new Vector2(Mathf.Cos(breathAngle * Mathf.Deg2Rad), Mathf.Sin(breathAngle * Mathf.Deg2Rad));

            // Long windup: Dragon visibly tilts & leans head toward tiltSign side
            float windup = breathWindup * CurrentTimeFactor;
            float elapsed = 0f;
            while (elapsed < windup)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windup);
                ShowWindup(DragonFullBodyVisual.WindupKind.Breath, breathDir, t);
                _attackTelegraph?.ShowSector(transform.position, breathDir, breathRange, breathConeHalfAngle, t, new Color(1f, 0.24f, 0.04f));

                if (headPivot != null)
                {
                    headPivot.rotation = Quaternion.Euler(0f, 0f, baseAngle + tiltSign * Mathf.Lerp(0f, 52f, t));
                    headPivot.localPosition = Quaternion.Euler(0f, 0f, baseAngle + tiltSign * 90f) * Vector3.right * Mathf.Lerp(0f, 0.45f, t);
                }

                if (headRenderer != null && !_isHitFlashing)
                {
                    headRenderer.color = Color.Lerp(_originalHeadColor, new Color(1f, 0.5f, 0.1f), t);
                }

                yield return null;
            }

            HideWindupWarning();
            // Attack: Breathe fire on the OPPOSITE side (-tiltSign)!
            _state = BossState.Attacking;

            if (headPivot != null)
            {
                headPivot.rotation = Quaternion.Euler(0f, 0f, breathAngle);
                headPivot.localPosition = Vector3.zero;
            }

            if (breathConeVisual != null)
            {
                breathConeVisual.position = transform.position + (Vector3)(breathDir * (breathRange * 0.5f));
                breathConeVisual.rotation = Quaternion.Euler(0f, 0f, breathAngle);
                breathConeVisual.localScale = new Vector3(breathRange, breathRange * 0.85f, 1f);
                breathConeVisual.gameObject.SetActive(true);
            }

            float activeElapsed = 0f;
            float flameSpawnTimer = 0f;
            bool damagedThisBreath = false;
            while (activeElapsed < breathActiveDuration)
            {
                if (_health.IsDead) yield break;
                activeElapsed += Time.deltaTime;
                flameSpawnTimer -= Time.deltaTime;
                if (flameSpawnTimer <= 0f)
                {
                    flameSpawnTimer = 0.045f;
                    HitFeedbackFX.SpawnFireBreathFlames(transform.position, breathAngle, breathConeHalfAngle, breathRange, 5);
                }

                if (!damagedThisBreath && playerTarget != null && playerTarget.TryGetComponent<Health>(out Health playerHealth))
                {
                    Vector2 toPlayer = (Vector2)playerTarget.position - (Vector2)transform.position;
                    float angle = Vector2.Angle(breathDir, toPlayer);
                    if (toPlayer.magnitude <= breathRange && angle <= breathConeHalfAngle)
                    {
                        playerHealth.TakeDamage(breathDamage, breathDir, hitKnockbackForce);
                        damagedThisBreath = true;
                    }
                }

                yield return null;
            }

            if (breathConeVisual != null) breathConeVisual.gameObject.SetActive(false);
            ResetHeadPose();
        }

        private IEnumerator MenacingBiteRoutine()
        {
            _state = BossState.Telegraphing;

            UpdateFacingTowardArenaOrPlayer(aimAtPlayer: true);
            ResetArmsPose();
            float gazeAngle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;

            if (headPivot != null)
            {
                headPivot.rotation = Quaternion.Euler(0f, 0f, gazeAngle);
            }

            // Menacing gaze telegraph: eyes flare crimson, head pulls back slightly
            float windup = biteWindup * CurrentTimeFactor;
            float elapsed = 0f;
            while (elapsed < windup)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windup);
                ShowWindup(DragonFullBodyVisual.WindupKind.Bite, _facingDir, t);
                _attackTelegraph?.ShowBox(transform.position, _facingDir, biteLength, biteWidth, t, new Color(1f, 0.12f, 0.12f));

                if (eyesRenderer != null)
                {
                    eyesRenderer.color = Color.Lerp(_originalEyesColor, Color.red, t);
                    eyesRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.8f, t);
                }

                if (headPivot != null)
                {
                    headPivot.localPosition = -(Vector3)_facingDir * Mathf.Lerp(0f, 0.35f, t);
                }

                yield return null;
            }

            HideWindupWarning();
            // Attack: Snap head forward and bite straight ahead (narrow long hitbox)
            _state = BossState.Attacking;
            if (headPivot != null)
            {
                headPivot.localPosition = (Vector3)_facingDir * 0.7f;
            }

            Vector2 boxCenter = (Vector2)transform.position + _facingDir * (biteLength * 0.5f);
            Vector2 boxSize = new Vector2(biteLength, biteWidth);
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, gazeAngle);

            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Player") && hit.TryGetComponent<Health>(out Health playerHealth))
                {
                    playerHealth.TakeDamage(biteDamage, _facingDir, hitKnockbackForce);
                }
            }

            if (biteBeamVisual != null)
            {
                biteBeamVisual.position = boxCenter;
                biteBeamVisual.rotation = Quaternion.Euler(0f, 0f, gazeAngle);
                biteBeamVisual.localScale = new Vector3(biteLength, biteWidth, 1f);
                biteBeamVisual.gameObject.SetActive(true);
            }

            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.15f, 0.2f);
            }

            yield return new WaitForSeconds(0.25f);

            if (biteBeamVisual != null) biteBeamVisual.gameObject.SetActive(false);
            ResetHeadPose();
        }

        private IEnumerator RestRoutine()
        {
            _state = BossState.Resting;

            float duration = _isPhase2 ? _enrageRestDuration : restDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (_health.IsDead) yield break;
                elapsed += Time.deltaTime;
                float pulse = 1f + Mathf.Sin(elapsed * 6f) * 0.04f;
                transform.localScale = _originalScale * pulse;
                yield return null;
            }

            transform.localScale = _originalScale;
        }

        private void UpdateFacingTowardArenaOrPlayer(bool aimAtPlayer)
        {
            Vector3 lookTarget;
            if (aimAtPlayer && playerTarget != null)
            {
                lookTarget = playerTarget.position;
            }
            else if (arenaCenter != null)
            {
                lookTarget = arenaCenter.position;
            }
            else
            {
                lookTarget = Vector3.zero;
            }

            Vector2 dir = (Vector2)lookTarget - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                _facingDir = dir.normalized;
            }

            if (bodyRenderer != null && Mathf.Abs(_facingDir.x) > 0.05f)
            {
                bodyRenderer.flipX = _facingDir.x < 0f;
            }

            if (headPivot != null)
            {
                float angle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;
                headPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void ResetHeadPose()
        {
            if (headPivot != null)
            {
                headPivot.localPosition = Vector3.zero;
                float angle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;
                headPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (headRenderer != null) headRenderer.color = _originalHeadColor;
            if (eyesRenderer != null)
            {
                eyesRenderer.color = _originalEyesColor;
                eyesRenderer.transform.localScale = Vector3.one;
            }
        }

        private void ResetArmsPose()
        {
            Vector2 leftPerp = new Vector2(-_facingDir.y, _facingDir.x);
            float baseAngle = Mathf.Atan2(_facingDir.y, _facingDir.x) * Mathf.Rad2Deg;

            if (leftArmPivot != null)
            {
                leftArmPivot.position = transform.position + (Vector3)(_facingDir * armForwardOffset + leftPerp * armSideOffset);
                leftArmPivot.rotation = Quaternion.Euler(0f, 0f, baseAngle + 25f);
            }

            if (rightArmPivot != null)
            {
                rightArmPivot.position = transform.position + (Vector3)(_facingDir * armForwardOffset - leftPerp * armSideOffset);
                rightArmPivot.rotation = Quaternion.Euler(0f, 0f, baseAngle - 25f);
            }

            if (leftArmRenderer != null) leftArmRenderer.color = _originalLeftArmColor;
            if (rightArmRenderer != null) rightArmRenderer.color = _originalRightArmColor;
        }

        private void HideAllAttackVisuals()
        {
            HideWindupWarning();
            if (flyoverVisual != null) flyoverVisual.gameObject.SetActive(false);
            if (landingShadowVisual != null) landingShadowVisual.gameObject.SetActive(false);
            if (swipeArcVisual != null) swipeArcVisual.gameObject.SetActive(false);
            if (breathConeVisual != null) breathConeVisual.gameObject.SetActive(false);
            if (biteBeamVisual != null) biteBeamVisual.gameObject.SetActive(false);
        }

        private void HandleDamaged(int amount, Vector2 kbDir, float kbForce)
        {
            if (!_isPhase2 && _enrageEnabled && !_health.IsDead && _health.CurrentHealth <= _health.MaxHealth * enrageThresholdRatio)
            {
                EnterPhase2();
            }

            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.08f, 0.08f);
            }

            if (bodyRenderer != null)
            {
                if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
                _flashCoroutine = StartCoroutine(FlashHit());
            }
        }

        private void EnterPhase2()
        {
            _isPhase2 = true;
            _originalBodyColor = Color.Lerp(_originalBodyColor, new Color(1f, 0.15f, 0.05f), 0.55f);
            _originalEyesColor = Color.red;

            if (bodyRenderer != null && !_isHitFlashing)
            {
                bodyRenderer.color = _originalBodyColor;
            }

            if (eyesRenderer != null)
            {
                eyesRenderer.color = _originalEyesColor;
            }

            HitFeedbackFX.SpawnStatusText(transform.position, "ENRAGED!", new Color(1f, 0.3f, 0.1f, 1f));
            HitFeedbackFX.SpawnHitSparks(transform.position, new Color(1f, 0.35f, 0.1f), 14);

            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.28f, 0.24f);
            }
        }

        private IEnumerator FlashHit()
        {
            _isHitFlashing = true;
            if (bodyRenderer != null) bodyRenderer.color = Color.white;
            if (headRenderer != null) headRenderer.color = Color.white;

            yield return new WaitForSeconds(0.07f);

            _isHitFlashing = false;
            _flashCoroutine = null;
            if (!_health.IsDead)
            {
                if (bodyRenderer != null) bodyRenderer.color = _originalBodyColor;
                if (headRenderer != null) headRenderer.color = _originalHeadColor;
            }
        }

        private void HandleDied()
        {
            _state = BossState.Dead;
            if (_fightStartTime >= 0f)
            {
                _finalFightDuration = Time.time - _fightStartTime;
            }
            StopAllCoroutines();
            HideAllAttackVisuals();
            SetLandedPresence(true);
            ResetHeadPose();
            ResetArmsPose();
            transform.localScale = _originalScale;

            HitFeedbackFX.SpawnHitSparks(transform.position, new Color(1f, 0.55f, 0.1f), 20);
            HitFeedbackFX.TriggerHitstop(0.07f);

            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.35f, 0.25f);
            }

            Destroy(gameObject, 0.45f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, swipeRadius);
        }
    }
}
