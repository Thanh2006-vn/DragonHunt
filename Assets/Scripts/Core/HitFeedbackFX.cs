using System.Collections;
using TMPro;
using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>
    /// Spawns lightweight world-space damage popups, hit sparks, dash dust,
    /// dragon fire breath particles, and hitstop freezes without requiring prefab wiring.
    /// </summary>
    public class HitFeedbackFX : MonoBehaviour
    {
        private static Sprite _pixelSprite;
        private static HitFeedbackFX _runner;
        private Coroutine _hitstopCoroutine;

        private static HitFeedbackFX GetRunner()
        {
            if (_runner == null)
            {
                GameObject obj = new GameObject("HitFeedbackFX_Runner");
                DontDestroyOnLoad(obj);
                _runner = obj.AddComponent<HitFeedbackFX>();
            }
            return _runner;
        }

        public static void TriggerHitstop(float duration = 0.05f)
        {
            if (Time.timeScale < 0.99f)
            {
                return; // Do not interfere with Pause (Time.timeScale == 0)
            }

            HitFeedbackFX runner = GetRunner();
            if (runner._hitstopCoroutine != null)
            {
                runner.StopCoroutine(runner._hitstopCoroutine);
            }
            runner._hitstopCoroutine = runner.StartCoroutine(runner.HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale > 0f && Time.timeScale < 0.99f)
            {
                Time.timeScale = 1f;
            }
            _hitstopCoroutine = null;
        }

        public static void SpawnDamagePopup(Vector3 worldPosition, int damageAmount, bool isPlayerHit)
        {
            Color color = isPlayerHit ? new Color(1f, 0.3f, 0.3f, 1f) : new Color(1f, 0.95f, 0.4f, 1f);
            SpawnFloatingText(worldPosition + new Vector3(Random.Range(-0.25f, 0.25f), 0.75f, 0f),
                $"-{damageAmount}", color, isPlayerHit ? 4.5f : 5.5f);
        }

        public static void SpawnStatusText(Vector3 worldPosition, string label, Color color)
        {
            SpawnFloatingText(worldPosition + new Vector3(0f, 1.3f, 0f), label, color, 6.2f);
        }

        private static void SpawnFloatingText(Vector3 position, string text, Color color, float fontSize)
        {
            GameObject obj = new GameObject("FloatingText");
            obj.transform.position = position;

            TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.sortingOrder = 30;

            PopupBehaviour behaviour = obj.AddComponent<PopupBehaviour>();
            behaviour.Play(tmp);
        }

        public static void SpawnHitSparks(Vector3 worldPosition, Color sparkColor, int count = 6)
        {
            Sprite sprite = GetPixelSprite();
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(0.1f, 0.18f);
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(3.5f, 7f);
                SpawnParticleSprite(sprite, worldPosition, size, sparkColor, velocity, 0.22f, 25);
            }
        }

        public static void SpawnDustPuff(Vector3 worldPosition, int count = 2)
        {
            Sprite sprite = GetPixelSprite();
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = worldPosition + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.25f, 0.05f), 0f);
                float size = Random.Range(0.16f, 0.28f);
                Vector2 velocity = new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.3f, 1.4f));
                Color color = new Color(0.85f, 0.85f, 0.88f, 0.65f);
                SpawnParticleSprite(sprite, pos, size, color, velocity, 0.28f, 3);
            }
        }

        public static void SpawnFireBreathFlames(Vector3 origin, float centerAngleDeg, float halfSpreadDeg, float range, int count = 4)
        {
            Sprite sprite = GetPixelSprite();
            for (int i = 0; i < count; i++)
            {
                float angleDeg = centerAngleDeg + Random.Range(-halfSpreadDeg * 0.9f, halfSpreadDeg * 0.9f);
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                float life = Random.Range(0.24f, 0.42f);
                float speed = (range / life) * Random.Range(0.7f, 1.05f);
                float size = Random.Range(0.25f, 0.5f);

                Color flameColor = Random.value < 0.35f
                    ? new Color(1f, 0.9f, 0.25f, 0.95f)
                    : (Random.value < 0.65f ? new Color(1f, 0.48f, 0.1f, 0.9f) : new Color(0.95f, 0.2f, 0.08f, 0.85f));

                SpawnParticleSprite(sprite, origin + (Vector3)(dir * 0.6f), size, flameColor, dir * speed, life, 18);
            }
        }

        private static void SpawnParticleSprite(Sprite sprite, Vector3 pos, float size, Color color, Vector2 velocity, float duration, int sortingOrder)
        {
            GameObject obj = new GameObject("FxParticle");
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(size, size, 1f);
            obj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            ParticleBehaviour behaviour = obj.AddComponent<ParticleBehaviour>();
            behaviour.Play(sr, velocity, duration);
        }

        private static Sprite GetPixelSprite()
        {
            if (_pixelSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _pixelSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 4f);
            }
            return _pixelSprite;
        }

        private class PopupBehaviour : MonoBehaviour
        {
            public void Play(TextMeshPro tmp)
            {
                StartCoroutine(AnimateRoutine(tmp));
            }

            private IEnumerator AnimateRoutine(TextMeshPro tmp)
            {
                const float duration = 0.55f;
                Vector3 startPos = transform.position;
                Color startColor = tmp.color;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);

                    transform.position = startPos + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f);
                    float scale = t < 0.2f ? Mathf.Lerp(1.3f, 1f, t / 0.2f) : 1f;
                    transform.localScale = Vector3.one * scale;

                    Color c = startColor;
                    c.a = t > 0.5f ? Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f) : 1f;
                    tmp.color = c;

                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        private class ParticleBehaviour : MonoBehaviour
        {
            public void Play(SpriteRenderer sr, Vector2 velocity, float duration)
            {
                StartCoroutine(AnimateRoutine(sr, velocity, duration));
            }

            private IEnumerator AnimateRoutine(SpriteRenderer sr, Vector2 velocity, float duration)
            {
                Vector3 startScale = transform.localScale;
                Color startColor = sr.color;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);

                    transform.position += (Vector3)(velocity * (1f - t * 0.4f) * Time.deltaTime);
                    transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);

                    Color c = startColor;
                    c.a = startColor.a * (1f - t);
                    sr.color = c;

                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
