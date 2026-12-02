using System.Collections.Generic;
using UnityEngine;

namespace KnightsJn.Player
{
    /// <summary>
    /// Lightweight four-direction animator for the 48x48 Pixel Knights frame set.
    /// The frame rows are down, left, right, up; attack frames are one-shot by default.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PixelKnightsSpriteAnimator : MonoBehaviour
    {
        private enum Motion { Idle, Walk, Attack }

        private static readonly string[] DirectionNames = { "down", "left", "right", "up" };
        private static readonly int[] FrameCounts = { 2, 4, 3 };
        private static readonly string[] MotionNames = { "idle", "walk", "attack" };

        [SerializeField] private string characterName;
        [SerializeField] private float idleFramesPerSecond = 2f;
        [SerializeField] private float walkFramesPerSecond = 7f;
        [SerializeField] private float attackFramesPerSecond = 9f;

        private SpriteRenderer _renderer;
        private Sprite[][][] _frames;
        private Motion _motion;
        private int _direction;
        private int _frame;
        private int _heldAttackFrame = 1;
        private float _frameTimer;
        private bool _attackHeld;
        private bool _configured;

        public bool IsConfigured => _configured;
        public float AttackFrameDuration => 1f / Mathf.Max(1f, attackFramesPerSecond);

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (!string.IsNullOrEmpty(characterName)) Configure(characterName);
        }

        public bool Configure(string newCharacterName)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (string.IsNullOrWhiteSpace(newCharacterName)) return false;

            var loaded = new Sprite[4][][];
            for (int direction = 0; direction < DirectionNames.Length; direction++)
            {
                loaded[direction] = new Sprite[MotionNames.Length][];
                for (int motion = 0; motion < MotionNames.Length; motion++)
                {
                    Sprite[] clips = new Sprite[FrameCounts[motion]];
                    for (int frame = 0; frame < clips.Length; frame++)
                    {
                        string path = $"PixelKnights/{newCharacterName}/{DirectionNames[direction]}/{MotionNames[motion]}_{frame}";
                        // Increase the visible pixel art to sit closer to the gameplay body collider.
                        clips[frame] = PixelSpriteLibrary.LoadFrame(path, new Vector2(0.5f, 5f / 48f), 20f);
                        if (clips[frame] == null)
                        {
                            Debug.LogWarning($"Pixel Knights frame missing at Resources/{path}.png", this);
                            return false;
                        }
                    }
                    loaded[direction][motion] = clips;
                }
            }

            characterName = newCharacterName;
            _frames = loaded;
            _configured = true;
            _motion = Motion.Idle;
            _frame = 0;
            _frameTimer = 0f;
            _attackHeld = false;
            _heldAttackFrame = 1;
            _renderer.color = Color.white;
            ApplyFrame();
            return true;
        }

        public void SetMotion(Vector2 movement, Vector2 facing)
        {
            if (!_configured) return;
            SetFacing(facing);
            if (_motion == Motion.Attack) return;

            Motion nextMotion = movement.sqrMagnitude > 0.01f ? Motion.Walk : Motion.Idle;
            if (_motion != nextMotion)
            {
                _motion = nextMotion;
                _frame = 0;
                _frameTimer = 0f;
                ApplyFrame();
            }
        }

        public void SetFacing(Vector2 facing)
        {
            if (!_configured || facing.sqrMagnitude < 0.0001f) return;
            int nextDirection = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                ? (facing.x < 0f ? 1 : 2)
                : (facing.y > 0f ? 3 : 0);
            if (_direction == nextDirection) return;
            _direction = nextDirection;
            ApplyFrame();
        }

        public void PlayAttack(Vector2 facing)
        {
            if (!_configured) return;
            SetFacing(facing);
            _motion = Motion.Attack;
            _frame = 0;
            _frameTimer = 0f;
            _attackHeld = false;
            _heldAttackFrame = 1;
            ApplyFrame();
        }

        /// <summary>Holds the first attack frame as a windup before the strike begins.</summary>
        public void BeginAttackWindup(Vector2 facing)
        {
            if (!_configured) return;
            SetFacing(facing);
            _motion = Motion.Attack;
            _frame = 0;
            _frameTimer = 0f;
            _attackHeld = true;
            _heldAttackFrame = 0;
            ApplyFrame();
        }

        /// <summary>Plays the strike and holds its impact pose until EndHeldAttack.</summary>
        public void BeginHeldAttack(Vector2 facing)
        {
            PlayAttack(facing);
            _attackHeld = true;
            _heldAttackFrame = 1;
        }

        /// <summary>Switches from a held windup to the impact frame without waiting for another tick.</summary>
        public void HoldStrikePose(Vector2 facing)
        {
            if (!_configured) return;
            SetFacing(facing);
            _motion = Motion.Attack;
            _frame = 1;
            _frameTimer = 0f;
            _attackHeld = true;
            _heldAttackFrame = 1;
            ApplyFrame();
        }

        public void EndHeldAttack()
        {
            if (!_configured) return;
            _attackHeld = false;
            _motion = Motion.Idle;
            _frame = 0;
            _frameTimer = 0f;
            _heldAttackFrame = 1;
            ApplyFrame();
        }

        private void Update()
        {
            if (!_configured) return;
            if (_motion == Motion.Attack && _attackHeld && _frame >= _heldAttackFrame)
            {
                if (_frame != _heldAttackFrame)
                {
                    _frame = _heldAttackFrame;
                    ApplyFrame();
                }
                return;
            }

            float fps = _motion == Motion.Idle ? idleFramesPerSecond :
                        _motion == Motion.Walk ? walkFramesPerSecond : attackFramesPerSecond;
            _frameTimer += Time.deltaTime;
            if (_frameTimer < 1f / fps) return;
            _frameTimer = 0f;

            int frameCount = _frames[_direction][(int)_motion].Length;
            if (_motion == Motion.Attack && _frame >= frameCount - 1)
            {
                if (_attackHeld)
                {
                    _frame = _heldAttackFrame;
                }
                else
                {
                    _motion = Motion.Idle;
                    _frame = 0;
                }
            }
            else
            {
                _frame = (_frame + 1) % frameCount;
            }
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            if (_configured && _renderer != null)
                _renderer.sprite = _frames[_direction][(int)_motion][_frame];
        }
    }
}
