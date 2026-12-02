using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>Plays the Tiny TileSet villager idle and talk frames and faces the player.</summary>
    [DisallowMultipleComponent]
    public sealed class VillagerSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private Transform lookTarget;
        [SerializeField] private float visualScale = 1.6f;
        [SerializeField] private float idleFramesPerSecond = 2f;
        [SerializeField] private float talkFramesPerSecond = 7f;

        [SerializeField] private Sprite[] idleDown;
        [SerializeField] private Sprite[] idleLeft;
        [SerializeField] private Sprite[] idleRight;
        [SerializeField] private Sprite[] idleUp;
        [SerializeField] private Sprite[] talkDown;
        [SerializeField] private Sprite[] talkLeft;
        [SerializeField] private Sprite[] talkRight;
        [SerializeField] private Sprite[] talkUp;

        private bool _isTalking;
        private int _direction;
        private int _frame;
        private float _frameTimer;

        private void Awake()
        {
            if (visualRenderer == null)
            {
                Transform visual = transform.Find("VillagerVisual");
                if (visual != null) visualRenderer = visual.GetComponent<SpriteRenderer>();
            }
            ApplyCurrentFrame();
        }

        private void Start()
        {
            if (lookTarget == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) lookTarget = player.transform;
            }
        }

        private void Update()
        {
            UpdateFacing();
            Sprite[] frames = CurrentFrames;
            if (frames == null || frames.Length == 0) return;

            _frameTimer += Time.deltaTime;
            float fps = _isTalking ? talkFramesPerSecond : idleFramesPerSecond;
            if (_frameTimer >= 1f / Mathf.Max(1f, fps))
            {
                _frameTimer = 0f;
                _frame = (_frame + 1) % frames.Length;
                ApplyCurrentFrame();
            }
        }

        public void SetTalking(bool talking)
        {
            if (_isTalking == talking) return;
            _isTalking = talking;
            _frame = 0;
            _frameTimer = 0f;
            ApplyCurrentFrame();
        }

        private void UpdateFacing()
        {
            if (lookTarget == null) return;
            Vector2 toPlayer = (Vector2)lookTarget.position - (Vector2)transform.position;
            if (toPlayer.sqrMagnitude < 0.0001f) return;

            int nextDirection = Mathf.Abs(toPlayer.x) > Mathf.Abs(toPlayer.y)
                ? (toPlayer.x < 0f ? 1 : 2)
                : (toPlayer.y > 0f ? 3 : 0);
            if (_direction == nextDirection) return;
            _direction = nextDirection;
            _frame = 0;
            _frameTimer = 0f;
            ApplyCurrentFrame();
        }

        private Sprite[] CurrentFrames
        {
            get
            {
                if (_isTalking)
                {
                    switch (_direction)
                    {
                        case 1: return talkLeft;
                        case 2: return talkRight;
                        case 3: return talkUp;
                        default: return talkDown;
                    }
                }

                switch (_direction)
                {
                    case 1: return idleLeft;
                    case 2: return idleRight;
                    case 3: return idleUp;
                    default: return idleDown;
                }
            }
        }

        private void ApplyCurrentFrame()
        {
            Sprite[] frames = CurrentFrames;
            if (visualRenderer == null || frames == null || frames.Length == 0) return;
            _frame = Mathf.Clamp(_frame, 0, frames.Length - 1);
            Sprite sprite = frames[_frame];
            if (sprite == null) return;

            visualRenderer.sprite = sprite;
            visualRenderer.color = Color.white;
            Transform visual = visualRenderer.transform;
            visual.localScale = Vector3.one * visualScale;
            // Source frames use a bottom-left pivot; offset each frame so the feet stay centered.
            visual.localPosition = new Vector3(-sprite.bounds.extents.x * visualScale, 0f, 0f);
        }
    }
}
