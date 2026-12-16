using System;
using UnityEngine;
namespace VintageSecretRoom
{
    [Serializable]
    public sealed class GameSettings
    {
        public float master = .8f, narrator = 1, music = .6f, sfx = .8f, sensitivity = .085f;
        public bool subtitles = true;
        public int graphicsQuality = 0;
        public int frameRateLimit = 30;
        const string Key = "VintageSecretRoom.Settings.v1";
        public static GameSettings Current { get; private set; } = new GameSettings();
        public static event Action Changed;
        public static void Load()
        {
            try { Current = JsonUtility.FromJson<GameSettings>(PlayerPrefs.GetString(Key, "")) ?? new GameSettings(); } catch { Current = new GameSettings(); }
            Current.Clamp(); Changed?.Invoke();
        }
        void Clamp() { master = Mathf.Clamp01(master); narrator = Mathf.Clamp01(narrator); music = Mathf.Clamp01(music); sfx = Mathf.Clamp01(sfx); sensitivity = Mathf.Clamp(sensitivity, .01f, .30f); graphicsQuality = Mathf.Clamp(graphicsQuality, 0, 2); frameRateLimit = frameRateLimit >= 60 ? 60 : 30; }
        public static void Save() { Current.Clamp(); PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current)); PlayerPrefs.Save(); Changed?.Invoke(); }
    }
}
