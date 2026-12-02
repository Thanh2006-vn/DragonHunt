using System.Collections;
using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>
    /// Smoothly follows a target transform in 2D and supports screen shake for combat feedback.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Follow Settings")]
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

        [Header("Camera Bounds")]
        [SerializeField] private bool clampToBounds;
        [SerializeField] private Vector2 boundsMin;
        [SerializeField] private Vector2 boundsMax;

        private Camera _camera;
        private float _baseOrthographicSize;
        private Vector3 _velocity;
        private Vector3 _shakeOffset;
        private Coroutine _shakeCoroutine;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null)
            {
                _baseOrthographicSize = _camera.orthographicSize;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            FitCameraToBounds();

            Vector3 desiredPos = target.position + offset;
            Vector3 basePos = Vector3.SmoothDamp(transform.position - _shakeOffset, desiredPos, ref _velocity, smoothTime);
            basePos = ClampPosition(basePos);
            transform.position = ClampPosition(basePos + _shakeOffset);
        }

        private void FitCameraToBounds()
        {
            if (!clampToBounds || _camera == null || !_camera.orthographic || _camera.aspect <= 0f)
            {
                return;
            }

            // A wide Game view can be wider than the boss arena even when its center is clamped.
            // Zoom in just enough to keep the full viewport inside the map bounds.
            float maxSizeByHeight = (boundsMax.y - boundsMin.y) * 0.5f;
            float maxSizeByWidth = (boundsMax.x - boundsMin.x) / (2f * _camera.aspect);
            float maxSize = Mathf.Min(maxSizeByHeight, maxSizeByWidth);
            _camera.orthographicSize = Mathf.Min(_baseOrthographicSize, maxSize);
        }

        private Vector3 ClampPosition(Vector3 position)
        {
            if (!clampToBounds || _camera == null || !_camera.orthographic)
            {
                return position;
            }

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            position.x = ClampAxis(position.x, boundsMin.x, boundsMax.x, halfWidth);
            position.y = ClampAxis(position.y, boundsMin.y, boundsMax.y, halfHeight);
            return position;
        }

        private static float ClampAxis(float value, float min, float max, float halfViewSize)
        {
            float minCenter = min + halfViewSize;
            float maxCenter = max - halfViewSize;
            if (minCenter > maxCenter)
            {
                return (min + max) * 0.5f;
            }

            return Mathf.Clamp(value, minCenter, maxCenter);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void Shake(float duration = 0.12f, float magnitude = 0.15f)
        {
            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
            }

            _shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _shakeOffset = (Vector3)(Random.insideUnitCircle * magnitude);
                yield return null;
            }

            _shakeOffset = Vector3.zero;
            _shakeCoroutine = null;
        }
    }
}
