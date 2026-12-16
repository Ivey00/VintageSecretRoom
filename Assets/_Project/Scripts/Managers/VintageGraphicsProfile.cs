using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace VintageSecretRoom
{
    [Serializable]
    public sealed class VintageGraphicsPreset
    {
        public string label;
        public HDRenderPipelineAsset pipeline;
        public VolumeProfile volume;
        public int width = 1280, height = 720, shadowLightBudget = 4, shadowResolution = 512;
        public float renderPercentage = 80;
    }
    [CreateAssetMenu(menuName = "Vintage Secret Room/Graphics Profiles")]
    public sealed class VintageGraphicsProfile : ScriptableObject
    {
        public VintageGraphicsPreset[] presets = Array.Empty<VintageGraphicsPreset>();
    }
}
