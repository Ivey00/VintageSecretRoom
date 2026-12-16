using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class PerformanceSetup
    {
        const string Folder = "Assets/_Project/Settings/Graphics";
        static void Guard()
        {
            if (!Application.dataPath.EndsWith("/VintageSecretRoom/Assets") || SceneManager.GetActiveScene().path != "Assets/_Project/Scenes/VintageRoom_Main.unity" || Application.isPlaying) throw new InvalidOperationException("Expected VintageSecretRoom / VintageRoom_Main in Edit mode.");
            if (!Directory.Exists("Backups/PerformanceOptimization/Before-20261202")) throw new InvalidOperationException("Preserve original settings before setup.");
        }
        static void Bool(SerializedObject so, string path, bool value) { var p = so.FindProperty("m_RenderPipelineSettings." + path); if (p == null) throw new InvalidOperationException("HDRP property missing: " + path); p.boolValue = value; }
        static void Int(SerializedObject so, string path, int value) { var p = so.FindProperty("m_RenderPipelineSettings." + path); if (p == null) throw new InvalidOperationException("HDRP property missing: " + path); p.intValue = value; }
        static void Float(SerializedObject so, string path, float value) { var p = so.FindProperty("m_RenderPipelineSettings." + path); if (p == null) throw new InvalidOperationException("HDRP property missing: " + path); p.floatValue = value; }
        public static object Install()
        {
            Guard(); Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            string profilePath = Folder + "/VintageGraphicsProfiles.asset";
            if (AssetDatabase.LoadAssetAtPath<VintageGraphicsProfile>(profilePath) != null) throw new InvalidOperationException("Graphics setup already exists; inspect it before reapplying.");
            var original = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>("Assets/_Project/Settings/VintageRoom_HDRP.asset");
            var volume = Object.FindObjectsByType<Volume>().Single(v => v.isGlobal && v.sharedProfile != null);
            var profile = ScriptableObject.CreateInstance<VintageGraphicsProfile>(); profile.presets = new VintageGraphicsPreset[3];
            string[] labels = { "LOW", "MEDIUM", "HIGH" };
            for (int i = 0; i < 3; i++)
            {
                string pipelinePath = Folder + "/" + labels[i] + "_HDRP.asset", volumePath = Folder + "/" + labels[i] + "_Volume.asset";
                if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), pipelinePath) || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(volume.sharedProfile), volumePath)) throw new InvalidOperationException("Could not copy original HDRP assets.");
                var pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(pipelinePath); var effects = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
                var preset = new VintageGraphicsPreset { label = labels[i], pipeline = pipeline, volume = effects, width = i == 0 ? 1280 : i == 1 ? 1600 : 1920, height = i == 0 ? 720 : i == 1 ? 900 : 1080, renderPercentage = i == 0 ? 80 : i == 1 ? 90 : 100, shadowLightBudget = i == 0 ? 4 : i == 1 ? 8 : 1000, shadowResolution = i == 0 ? 512 : 1024 };
                profile.presets[i] = preset;
                if (i < 2)
                {
                    var so = new SerializedObject(pipeline);
                    Bool(so, "supportRayTracing", false); Bool(so, "supportVFXRayTracing", false); Bool(so, "supportSSR", false); Bool(so, "supportSSRTransparent", false); Bool(so, "supportSSGI", false); Bool(so, "supportVolumetrics", false); Bool(so, "supportVolumetricClouds", false); Bool(so, "supportSSAO", i == 1);
                    Bool(so, "hdShadowInitParams.supportContactShadows", false);
                    if (Object.FindObjectsByType<DecalProjector>().Length == 0) Bool(so, "supportDecals", false);
                    Int(so, "hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution", i == 0 ? 2048 : 4096);
                    Int(so, "hdShadowInitParams.areaLightShadowAtlas.shadowAtlasResolution", i == 0 ? 1024 : 2048);
                    Int(so, "hdShadowInitParams.cachedPunctualLightShadowAtlas", 1024); Int(so, "hdShadowInitParams.cachedAreaLightShadowAtlas", 1024);
                    Int(so, "hdShadowInitParams.maxPunctualShadowMapResolution", preset.shadowResolution); Int(so, "hdShadowInitParams.maxAreaShadowMapResolution", preset.shadowResolution); Int(so, "hdShadowInitParams.maxDirectionalShadowMapResolution", 1024);
                    Int(so, "lightLoopSettings.reflectionProbeTexCacheSize", i == 0 ? 1024 : 2048); Int(so, "lightLoopSettings.cookieAtlasSize", 1024); Int(so, "lightLoopSettings.skyReflectionSize", 128);
                    Bool(so, "dynamicResolutionSettings.enabled", true); Bool(so, "dynamicResolutionSettings.forceResolution", true);
                    Int(so, "dynamicResolutionSettings.dynResType", (int)DynamicResolutionType.Software); Int(so, "dynamicResolutionSettings.upsampleFilter", (int)DynamicResUpscaleFilter.CatmullRom);
                    Float(so, "dynamicResolutionSettings.minPercentage", preset.renderPercentage); Float(so, "dynamicResolutionSettings.maxPercentage", preset.renderPercentage); Float(so, "dynamicResolutionSettings.forcedPercentage", preset.renderPercentage);
                    so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pipeline);
                    foreach (var effect in effects.components)
                    {
                        if (effect is ScreenSpaceReflection || effect is GlobalIllumination || effect is ContactShadows || effect is MotionBlur) effect.active = false;
                        var fog = effect as Fog; if (fog != null) fog.enableVolumetricFog.Override(false);
                        var ao = effect as ScreenSpaceAmbientOcclusion; if (ao != null) { ao.active = i == 1; if (i == 1) { ao.quality.Override(0); ao.intensity.Override(1.2f); } }
                        EditorUtility.SetDirty(effect);
                    }
                    EditorUtility.SetDirty(effects);
                }
            }
            AssetDatabase.CreateAsset(profile, profilePath);
            var session = Object.FindAnyObjectByType<GameplaySession>(); var controller = session.GetComponent<GraphicsQualityController>(); if (controller != null) throw new InvalidOperationException("Graphics controller already exists.");
            controller = session.gameObject.AddComponent<GraphicsQualityController>(); controller.profile = profile; controller.roomVolume = volume; controller.gameplayCamera = session.player.view.GetComponent<HDAdditionalCameraData>(); session.player.view.allowDynamicResolution = true;
            var sceneLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            var ranked = sceneLights.Where(l => l.enabled && l.gameObject.activeInHierarchy && l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked).OrderBy(l => l.name == "ChessReadingLight" ? 0 : l.type == LightType.Rectangle ? 1 : 2).ThenBy(l => AnimationUtility.CalculateTransformPath(l.transform, null), StringComparer.Ordinal).ToArray();
            controller.lights = sceneLights.Select(l => { var hd = l.GetComponent<HDAdditionalLightData>(); return new GraphicsLightBinding { light = l, originalShadows = l.shadows, shadowRank = Array.IndexOf(ranked, l), resolutionOverride = hd != null && hd.shadowResolution.useOverride, originalResolution = hd == null ? 512 : hd.shadowResolution.@override, originalLevel = hd == null ? 0 : hd.shadowResolution.level }; }).ToArray();
            ConfigureQualityLevels(profile);
            controller.Apply(0, 30);
            foreach (var binding in controller.lights) { EditorUtility.SetDirty(binding.light); var hd = binding.light.GetComponent<HDAdditionalLightData>(); if (hd != null) EditorUtility.SetDirty(hd); }
            foreach (SceneView view in SceneView.sceneViews) { view.sceneViewState.alwaysRefresh = false; view.sceneViewState.showImageEffects = false; view.sceneViewState.showFog = false; view.sceneViewState.showFlares = false; }
            EditorUtility.SetDirty(controller); EditorUtility.SetDirty(volume); EditorUtility.SetDirty(session.player.view); EditorUtility.SetDirty(controller.gameplayCamera);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return new { presets = labels, defaultPreset = "LOW", shadowedLights = Object.FindObjectsByType<Light>().Count(l => l.enabled && l.shadows != LightShadows.None), totalLights = ranked.Length, component = AnimationUtility.CalculateTransformPath(controller.transform, null) };
        }
        static void ConfigureQualityLevels(VintageGraphicsProfile profile)
        {
            var target = Unsupported.GetSerializedAssetInterfaceSingleton("QualitySettings"); var so = new SerializedObject(target); var array = so.FindProperty("m_QualitySettings");
            int originalIndex = Array.IndexOf(QualitySettings.names, "PC"); if (originalIndex < 0) originalIndex = QualitySettings.GetQualityLevel();
            if (originalIndex != 0) array.MoveArrayElement(originalIndex, 0);
            array.arraySize = 1; array.InsertArrayElementAtIndex(0); array.InsertArrayElementAtIndex(0);
            for (int i = 0; i < 3; i++)
            {
                var item = array.GetArrayElementAtIndex(i); item.FindPropertyRelative("name").stringValue = profile.presets[i].label; item.FindPropertyRelative("customRenderPipeline").objectReferenceValue = profile.presets[i].pipeline;
                item.FindPropertyRelative("excludedTargetPlatforms").ClearArray(); item.FindPropertyRelative("vSyncCount").intValue = 0;
            }
            so.FindProperty("m_CurrentQuality").intValue = 0;
            var platforms = so.FindProperty("m_PerPlatformDefaultQuality");
            if (platforms != null) { var it = platforms.Copy(); var end = platforms.GetEndProperty(); while (it.Next(true) && !SerializedProperty.EqualContents(it, end)) if (it.name == "second" && it.propertyType == SerializedPropertyType.Integer) it.intValue = 0; }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target); QualitySettings.SetQualityLevel(0, true);
        }
        public static void SaveCheckpoint()
        {
            Guard(); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            string checkpoint = "Backups/PerformanceOptimization/After-" + DateTime.Now.ToString("yyyyMMdd"); Directory.CreateDirectory(checkpoint);
            File.Copy(SceneManager.GetActiveScene().path, checkpoint + "/VintageRoom_Main.unity", true);
        }
    }
}
