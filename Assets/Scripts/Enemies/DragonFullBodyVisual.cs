using UnityEngine;
using KnightsJn.Player;

namespace KnightsJn.Enemies
{
    /// <summary>
    /// Keeps a full-body dragon visible in the arena while the existing boss logic
    /// continues to control its movement, hitboxes, and attack timings.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragonFullBodyVisual : MonoBehaviour
    {
        public enum WindupKind { None, Swipe, Breath, Bite }

        private static readonly string[] DirectionNames = { "down", "right", "left", "up" };
        private readonly Sprite[] _idle = new Sprite[4];
        private readonly Sprite[] _attack = new Sprite[4];

        private SpriteRenderer _renderer;
        private Transform _visualTransform;
        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale;
        private Color _baseColor = Color.white;
        private int _direction;
        private bool _isAttacking;
        private WindupKind _windupKind;
        private Vector2 _windupFacing = Vector2.down;
        private float _windupProgress;

        public SpriteRenderer Renderer => _renderer;
        public bool IsReady => _renderer != null && _idle[0] != null && _attack[0] != null;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            Transform visual = transform.Find("DragonFullBodySprite");
            if (visual == null)
            {
                var child = new GameObject("DragonFullBodySprite");
                visual = child.transform;
                visual.SetParent(transform, false);
                visual.localPosition = Vector3.zero;
            }

            // The old half scale made the full-body dragon much smaller than its body collider.
            // This child-only scale leaves the boss root and all combat hitboxes unchanged.
            visual.localScale = Vector3.one;

            _visualTransform = visual;
            _renderer = visual.GetComponent<SpriteRenderer>();
            if (_renderer == null) _renderer = visual.gameObject.AddComponent<SpriteRenderer>();
            _renderer.sortingOrder = 0;
            _renderer.color = Color.white;
            _baseLocalPosition = visual.localPosition;
            _baseLocalScale = visual.localScale;
            _baseColor = _renderer.color;

            for (int i = 0; i < DirectionNames.Length; i++)
            {
                string root = $"Dragons/FireDragon/{DirectionNames[i]}/";
                Vector2 pivot = new Vector2(0.5f, 0.18f);
                _idle[i] = PixelSpriteLibrary.LoadFrame(root + "idle", pivot, 32f);
                _attack[i] = PixelSpriteLibrary.LoadFrame(root + "attack", pivot, 32f);
            }

            ApplySprite();
        }

        public void SetVisible(bool visible)
        {
            if (_renderer != null) _renderer.enabled = visible;
        }

        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            _direction = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x >= 0f ? 1 : 2)
                : (direction.y < 0f ? 0 : 3);
            ApplySprite();
        }

        public void SetAttacking(bool attacking)
        {
            if (_isAttacking == attacking) return;
            _isAttacking = attacking;
            ApplySprite();
        }

        /// <summary>Applies a readable, procedural anticipation pose using the existing full-body sprite.</summary>
        public void SetWindup(WindupKind kind, Vector2 facing, float progress)
        {
            _windupKind = kind;
            if (facing.sqrMagnitude > 0.0001f) _windupFacing = facing.normalized;
            _windupProgress = Mathf.Clamp01(progress);
            ApplyWindupPose();
        }

        private void Update()
        {
            if (_windupKind != WindupKind.None) ApplyWindupPose();
        }

        private void ApplyWindupPose()
        {
            if (_visualTransform == null || _renderer == null) return;
            if (_windupKind == WindupKind.None)
            {
                _visualTransform.localPosition = _baseLocalPosition;
                _visualTransform.localScale = _baseLocalScale;
                _renderer.color = _baseColor;
                return;
            }

            float t = _windupProgress;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
            Vector3 away = -(Vector3)_windupFacing;
            Color cue;
            switch (_windupKind)
            {
                case WindupKind.Swipe:
                    _visualTransform.localPosition = _baseLocalPosition + away * (0.08f + 0.22f * t);
                    _visualTransform.localScale = Vector3.Scale(_baseLocalScale, new Vector3(1f + 0.08f * t, 1f - 0.04f * t, 1f));
                    cue = new Color(1f, 0.72f, 0.32f);
                    break;
                case WindupKind.Breath:
                    _visualTransform.localPosition = _baseLocalPosition + away * (0.04f + 0.10f * t);
                    _visualTransform.localScale = Vector3.Scale(_baseLocalScale, new Vector3(1f + 0.05f * t, 1f + 0.16f * t + pulse * 0.035f, 1f));
                    cue = new Color(1f, 0.38f + pulse * 0.2f, 0.12f);
                    break;
                default: // Bite: pull the head/body back, then tense before the lunge.
                    _visualTransform.localPosition = _baseLocalPosition + away * (0.10f + 0.28f * t);
                    _visualTransform.localScale = Vector3.Scale(_baseLocalScale, new Vector3(1f - 0.04f * t, 1f + 0.08f * t, 1f));
                    cue = new Color(1f, 0.30f + pulse * 0.14f, 0.26f);
                    break;
            }
            _renderer.color = Color.Lerp(_baseColor, cue, 0.22f + t * 0.22f + pulse * 0.08f);
        }

        public Sprite GetSprite(Vector2 direction, bool attacking)
        {
            int selectedDirection = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x >= 0f ? 1 : 2)
                : (direction.y < 0f ? 0 : 3);
            Sprite[] sprites = attacking ? _attack : _idle;
            return sprites[selectedDirection] != null ? sprites[selectedDirection] : sprites[0];
        }

        private void ApplySprite()
        {
            if (_renderer == null) return;
            Sprite[] sprites = _isAttacking ? _attack : _idle;
            if (sprites[_direction] != null) _renderer.sprite = sprites[_direction];
        }
    }
}
