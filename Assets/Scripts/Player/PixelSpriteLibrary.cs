using System.Collections.Generic;
using UnityEngine;

namespace KnightsJn.Player
{
    /// <summary>Creates cached runtime sprites from the small, pre-cut PNG frames in Resources.</summary>
    public static class PixelSpriteLibrary
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite LoadFrame(string resourcePath, Vector2 pivot, float pixelsPerUnit)
        {
            string key = $"{resourcePath}|{pivot.x:F4}|{pivot.y:F4}|{pixelsPerUnit:F2}";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Sprite importedSprite = Resources.Load<Sprite>(resourcePath);
                if (importedSprite != null) texture = importedSprite.texture;
            }
            if (texture == null) return null;

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                pivot,
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            sprite.name = resourcePath.Substring(resourcePath.LastIndexOf('/') + 1);
            Cache[key] = sprite;
            return sprite;
        }
    }
}
