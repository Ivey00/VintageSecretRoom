using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace VintageSecretRoom
{
    [Serializable]
    public sealed class GraphicsLightBinding
    {
        public Light light;
        public LightShadows originalShadows;
        public bool resolutionOverride;
        public int originalResolution, originalLevel;
        public int shadowRank;
    }
    [DefaultExecutionOrder(100)]
    public sealed class GraphicsQualityController : MonoBehaviour
    {
        public VintageGraphicsProfile profile;
        public Volume roomVolume;
        public HDAdditionalCameraData gameplayCamera;
        public GraphicsLightBinding[] lights = Array.Empty<GraphicsLightBinding>();
        int appliedQuality = -1, appliedCap = -1;
        public int CurrentQuality => appliedQuality;
        void Start() { GameSettings.Changed += ApplySettings; ApplySettings(); }
        void OnDestroy() { GameSettings.Changed -= ApplySettings; }
        void ApplySettings()
        {
            if (profile == null || profile.presets.Length != 3) return;
            Apply(GameSettings.Current.graphicsQuality, GameSettings.Current.frameRateLimit);
        }
        public void Apply(int quality, int frameRate = 30)
        {
            quality = Mathf.Clamp(quality, 0, 2); frameRate = frameRate >= 60 ? 60 : 30;
            if (appliedQuality == quality && appliedCap == frameRate) return;
            var preset = profile.presets[quality];
            if (appliedQuality != quality)
            {
                int level = Array.IndexOf(QualitySettings.names, preset.label);
                if (level >= 0) QualitySettings.SetQualityLevel(level, true);
                QualitySettings.renderPipeline = preset.pipeline;
                if (roomVolume != null) roomVolume.sharedProfile = preset.volume;
                if (gameplayCamera != null) gameplayCamera.allowDynamicResolution = quality < 2;
                foreach (var binding in lights)
                {
                    if (binding.light == null) continue;
                    bool keep = quality == 2 || binding.shadowRank >= 0 && binding.shadowRank < preset.shadowLightBudget;
                    binding.light.shadows = keep ? binding.originalShadows : LightShadows.None;
                    var hd = binding.light.GetComponent<HDAdditionalLightData>();
                    if (hd == null) continue;
                    if (quality == 2) { hd.SetShadowResolution(binding.originalResolution); hd.SetShadowResolutionLevel(binding.originalLevel); hd.SetShadowResolutionOverride(binding.resolutionOverride); }
                    else { hd.SetShadowResolutionOverride(true); hd.SetShadowResolution(preset.shadowResolution); }
                }
                // UI remains native resolution; HDRP scales only the 3D render targets.
                if (Application.isPlaying && !Application.isEditor) Screen.SetResolution(preset.width, preset.height, Screen.fullScreenMode);
                appliedQuality = quality;
            }
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = frameRate; appliedCap = frameRate;
        }
    }
}
