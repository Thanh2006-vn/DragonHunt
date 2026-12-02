using UnityEngine;
using KnightsJn.Core;

namespace KnightsJn.Player
{
    /// <summary>
    /// Straight-flying arrow projectile fired by the Archer character.
    /// Destroys on hitting an enemy or wall.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class ArrowProjectile : MonoBehaviour
    {
        [SerializeField] private float lifetime = 2.5f;
        [SerializeField] private float knockbackForce = 3.5f;

        private Rigidbody2D _rb;
        private int _damage;
        private Vector2 _direction;
        private bool _hasHit;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;

            EnsureTrail();
        }

        private void EnsureTrail()
        {
            if (TryGetComponent<TrailRenderer>(out _)) return;

            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0.01f;
            trail.sortingOrder = 2;
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                trail.material = new Material(spriteShader);
            }
            trail.startColor = new Color(1f, 0.95f, 0.6f, 0.85f);
            trail.endColor = new Color(1f, 0.95f, 0.6f, 0f);
        }

        public void Launch(Vector2 direction, float speed, int damage, float maxRange = 0f)
        {
            _direction = direction.normalized;
            _damage = damage;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            _rb.linearVelocity = _direction * speed;

            float destroyDelay = maxRange > 0f && speed > 0.01f ? maxRange / speed : lifetime;
            Destroy(gameObject, destroyDelay);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasHit || other.CompareTag("Player"))
            {
                return;
            }

            Health targetHealth = other.GetComponentInParent<Health>();
            if (targetHealth != null && !targetHealth.CompareTag("Player"))
            {
                _hasHit = true;
                targetHealth.TakeDamage(_damage, _direction, knockbackForce);
                Destroy(gameObject);
                return;
            }

            // Ignore other triggers (such as encounter zones or portals), stop on solid walls
            if (!other.isTrigger)
            {
                _hasHit = true;
                Destroy(gameObject);
            }
        }
    }
}
