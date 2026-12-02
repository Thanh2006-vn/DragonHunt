using UnityEngine;

namespace KnightsJn.Core
{
    /// <summary>
    /// Stores and applies audio & display settings across scenes using PlayerPrefs.
    /// </summary>
    public static class GameSettings
    {
        private const string MusicVolKey = "DragonHunt_MusicVolume";
        private const string SfxVolKey = "DragonHunt_SfxVolume";
        private const string FullscreenKey = "DragonHunt_Fullscreen";
        private const string ResolutionKey = "DragonHunt_ResolutionIndex";

        public static readonly (int width, int height, string label)[] Resolutions = new[]
        {
            (1920, 1080, "1920 x 1080"),
            (1600, 900, "1600 x 900"),
            (1280, 720, "1280 x 720")
        };

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolKey, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(MusicVolKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxVolKey, 0.9f);
            set
            {
                PlayerPrefs.SetFloat(SfxVolKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                AudioListener.volume = Mathf.Max(MusicVolume, SfxVolume);
            }
        }

        public static bool IsFullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Screen.fullScreen = value;
            }
        }

        public static int ResolutionIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, 0), 0, Resolutions.Length - 1);
            set
            {
                int idx = Mathf.Clamp(value, 0, Resolutions.Length - 1);
                PlayerPrefs.SetInt(ResolutionKey, idx);
                PlayerPrefs.Save();
                var res = Resolutions[idx];
                Screen.SetResolution(res.width, res.height, IsFullscreen);
            }
        }

        public static void ApplySavedSettings()
        {
            AudioListener.volume = Mathf.Max(MusicVolume, SfxVolume);
#if !UNITY_WEBGL
            var res = Resolutions[ResolutionIndex];
            Screen.SetResolution(res.width, res.height, IsFullscreen);
#endif
        }
    }
}
