using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>Draws lightweight world-space outlines for enemy attack areas during windup.</summary>
    public sealed class CombatTelegraph2D
    {
        private const int ArcSegments = 32;
        private readonly GameObject _gameObject;
        private readonly LineRenderer _line;
        private readonly Material _material;
        private readonly Vector3[] _points = new Vector3[ArcSegments + 3];

        public CombatTelegraph2D(string objectName, int sortingOrder = -1)
        {
            _gameObject = new GameObject(objectName);
            _line = _gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.loop = false;
            _line.alignment = LineAlignment.View;
            _line.textureMode = LineTextureMode.Stretch;
            _line.numCapVertices = 2;
            _line.numCornerVertices = 2;
            _line.sortingOrder = sortingOrder;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.enabled = false;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _material = new Material(shader) { name = $"{objectName} Material" };
                _line.material = _material;
            }
        }

        public void ShowCircle(Vector2 center, float radius, float progress, Color color)
        {
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = 2f * Mathf.PI * i / ArcSegments;
                _points[i] = new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + Mathf.Sin(angle) * radius, 0f);
            }
            SetPoints(ArcSegments + 1, progress, color);
        }

        public void ShowSector(Vector2 origin, Vector2 direction, float radius, float halfAngle, float progress, Color color)
        {
            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _points[0] = new Vector3(origin.x, origin.y, 0f);
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = (baseAngle - halfAngle + 2f * halfAngle * i / ArcSegments) * Mathf.Deg2Rad;
                _points[i + 1] = new Vector3(origin.x + Mathf.Cos(angle) * radius, origin.y + Mathf.Sin(angle) * radius, 0f);
            }
            _points[ArcSegments + 2] = _points[0];
            SetPoints(ArcSegments + 3, progress, color);
        }

        public void ShowBox(Vector2 origin, Vector2 direction, float length, float width, float progress, Color color)
        {
            Vector2 forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Vector2 side = new Vector2(-forward.y, forward.x) * (width * 0.5f);
            Vector2 end = origin + forward * length;
            _points[0] = origin - side;
            _points[1] = end - side;
            _points[2] = end + side;
            _points[3] = origin + side;
            _points[4] = _points[0];
            SetPoints(5, progress, color);
        }

        private void SetPoints(int count, float progress, Color color)
        {
            if (_line == null) return;
            _line.positionCount = count;
            for (int i = 0; i < count; i++) _line.SetPosition(i, _points[i]);
            color.a = Mathf.Lerp(0.2f, 0.9f, Mathf.Clamp01(progress));
            _line.startColor = color;
            _line.endColor = color;
            _line.widthMultiplier = Mathf.Lerp(0.045f, 0.075f, Mathf.Clamp01(progress));
            _line.enabled = true;
        }

        public void Hide()
        {
            if (_line == null) return;
            _line.positionCount = 0;
            _line.enabled = false;
        }

        public void Dispose()
        {
            Hide();
            if (_gameObject != null) Object.Destroy(_gameObject);
            if (_material != null) Object.Destroy(_material);
        }
    }
}
