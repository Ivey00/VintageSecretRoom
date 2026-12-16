#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace VintageSecretRoom.Editor
{
    public static class Phase2Setup
    {
        const string Root = "Assets/_Project/";
        const string PianoSource = Root + "Models/piano-vintage/source/Piano Sketchfab.fbx";
        const string LetterSource = Root + "Models/secret-letter/source/Extracted/Clips_Letter.fbx";
        public static object Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before setup.");
            if (!Application.dataPath.Replace('\\', '/').EndsWith("/VintageSecretRoom/Assets")) throw new InvalidOperationException("Wrong project.");
            if (SceneManager.GetActiveScene().path != Root + "Scenes/VintageRoom_Main.unity") throw new InvalidOperationException("Open VintageRoom_Main first.");
            if (GameObject.Find("Gameplay") != null) throw new InvalidOperationException("Gameplay already exists; setup will not overwrite it.");
            foreach (var path in new[] { "Scripts/Interaction", "Scripts/Editor", "Materials/CustomModels", "Textures/CustomModels", "Audio/Piano", "UI", "Prefabs" }) Directory.CreateDirectory(Root + path);
            AssetDatabase.Refresh();
            int keyLayer = EnsureLayer("PianoKeys");
            var gameplay = new GameObject("Gameplay");
            var collisionRoot = Child(gameplay.transform, "EnvironmentCollision");
            AddEnvironmentCollision(collisionRoot.transform);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) c.enabled = false;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) l.enabled = false;
            foreach (var d in Object.FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include)) { d.playOnAwake = false; d.enabled = false; }
            foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects().Where(r => r.name.StartsWith("Camera_"))) r.SetActive(false);

            var manager = Child(gameplay.transform, "Session");
            var progress = manager.AddComponent<PuzzleProgressManager>();
            var session = manager.AddComponent<GameplaySession>(); session.progress = progress;
            var playerObj = Child(gameplay.transform, "Player"); playerObj.layer = 2;
            playerObj.transform.SetPositionAndRotation(new Vector3(2.3f, .06f, 1.8f), Quaternion.Euler(0, -52, 0));
            var controller = playerObj.AddComponent<CharacterController>();
            controller.height = 1.75f; controller.radius = .23f; controller.center = new Vector3(0, .875f, 0);
            controller.skinWidth = .025f; controller.stepOffset = .20f; controller.slopeLimit = 48f; controller.minMoveDistance = 0;
            var cameraObj = Child(playerObj.transform, "GameplayCamera"); cameraObj.tag = "MainCamera";
            cameraObj.transform.localPosition = new Vector3(0, 1.62f, 0);
            var camera = cameraObj.AddComponent<Camera>(); camera.fieldOfView = 67; camera.nearClipPlane = .04f; camera.farClipPlane = 60;
            cameraObj.AddComponent<AudioListener>(); cameraObj.AddComponent<HDAdditionalCameraData>();
            var player = playerObj.AddComponent<VintageFirstPersonController>(); player.view = camera; session.player = player;
            var interactor = playerObj.AddComponent<PlayerInteractor>(); interactor.session = session; interactor.sightMask = ~((1 << 2) | (1 << keyLayer));
            var ui = Child(gameplay.transform, "VintageUI").AddComponent<VintageUI>(); ui.session = session; session.ui = ui;
            ui.paper = CreatePaper();
            var existingSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            var events = existingSystems.FirstOrDefault();
            if (events == null) { events = Child(gameplay.transform, "EventSystem").AddComponent<EventSystem>(); events.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
            foreach (var duplicate in existingSystems.Skip(1)) duplicate.gameObject.SetActive(false);

            var puzzles = Child(gameplay.transform, "PuzzleI");
            var piano = BuildPiano(puzzles.transform, keyLayer);
            BuildLetter(puzzles.transform);
            Physics.SyncTransforms();
            PrefabUtility.SaveAsPrefabAsset(piano.gameObject, Root + "Prefabs/SilentMelodyPiano.prefab");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Audit();
            Selection.activeGameObject = piano.gameObject;
            return new { scene = SceneManager.GetActiveScene().path, piano = "Gameplay/PuzzleI/Piano", letter = "Gameplay/PuzzleI/SecretLetter", keys = piano.GetComponentsInChildren<PianoKey>().Length, colliders = gameplay.GetComponentsInChildren<Collider>().Length };
        }
        static SilentMelodyPiano BuildPiano(Transform parent, int keyLayer)
        {
            var root = Child(parent, "Piano");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PianoSource);
            if (source == null) throw new InvalidOperationException("Piano FBX is not imported.");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.name = "OriginalPiano"; model.transform.SetParent(root.transform, false); model.transform.localScale = Vector3.one * .2f;
            var pianoTexture = Root + "Models/piano-vintage/textures/";
            var pianoMaterial = Material("Piano", pianoTexture + "Piano_Base_color.png", pianoTexture + "Piano_Normal_OpenGL.png", pianoTexture + "Piano_Metallic.png", pianoTexture + "Piano_Roughness.png", pianoTexture + "Piano_Ambient_occlusion.png");
            var stoolMaterial = Material("Tabouret", pianoTexture + "Tabouret_Base_color.png", pianoTexture + "Tabouret_Normal_OpenGL.png", pianoTexture + "Tabouret_Metallic.png", pianoTexture + "Tabouret_Roughness.png", null);
            var scoreMaterial = Material("Partition", pianoTexture + "Partition_Base_color.png", pianoTexture + "Partition_Normal_OpenGL.png", null, pianoTexture + "Partition_Roughness.png", null);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("Tabouret") ? stoolMaterial : m.name.Contains("Partition") ? scoreMaterial : pianoMaterial).ToArray();
            var bounds = BoundsOf(model);
            model.transform.localPosition += Vector3.up * (.045f - bounds.min.y);
            root.transform.SetPositionAndRotation(new Vector3(-.32f, 0, 3.65f), Quaternion.Euler(0, 90, 0));
            var piano = root.AddComponent<SilentMelodyPiano>(); piano.interactionDistance = 2.6f; piano.keyMask = 1 << keyLayer;
            piano.audioSource = root.AddComponent<AudioSource>(); piano.audioSource.playOnAwake = false; piano.audioSource.spatialBlend = .45f; piano.audioSource.minDistance = .5f; piano.audioSource.maxDistance = 8f;
            var focus = model.transform.TransformPoint(new Vector3(.04f, 3.44f, 1.98f));
            var closeup = Child(root.transform, "KeyboardView").transform;
            closeup.position = model.transform.TransformPoint(new Vector3(.04f, 6.20f, 5.9f));
            closeup.rotation = Quaternion.LookRotation(focus - closeup.position, Vector3.up); piano.closeup = closeup;
            var body = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in model.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterials.Any(m => m == pianoMaterial))) body.Encapsulate(r.bounds);
            var bodyCollider = Child(root.transform, "PianoBodyCollision").AddComponent<BoxCollider>();
            bodyCollider.transform.position = body.center; bodyCollider.transform.rotation = Quaternion.identity; bodyCollider.size = body.size;
            var stoolBounds = model.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterials.Any(m => m == stoolMaterial)).Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Box(root.transform, "StoolCollision", stoolBounds);
            var zone = Child(root.transform, "InteractionZone"); zone.transform.position = model.transform.TransformPoint(new Vector3(0, 4.8f, 2.75f));
            var zoneBox = zone.AddComponent<BoxCollider>(); zoneBox.isTrigger = true; zoneBox.size = new Vector3(1.55f, .5f, .23f);
            var keyRoot = Child(root.transform, "PlayableKeys");
            var glow = new Material(Shader.Find("HDRP/Unlit")); glow.SetColor("_UnlitColor", new Color(.64f, .38f, .085f));
            AssetDatabase.CreateAsset(glow, Root + "Materials/PianoKeyFeedback.mat");
            const int whiteCount = 52;
            float width = 7.30f / whiteCount;
            var whiteMidi = new List<int>();
            for (int midi = 21; midi <= 108; midi++) if (!new[] { 1, 3, 6, 8, 10 }.Contains(midi % 12)) whiteMidi.Add(midi);
            var blackMeshes = model.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Cube.") && r.bounds.size.y < .035f && r.bounds.size.y > .012f && r.bounds.size.z < .025f && r.bounds.size.x > .075f && r.bounds.size.x < .12f).ToArray();
            for (int i = 0; i < whiteCount; i++)
            {
                float x = 3.65f - (i + .5f) * width;
                CreateKey(piano, keyRoot.transform, model.transform, x, 3.43f, 2.13f, new Vector3(width * .88f, .11f, .43f), whiteMidi[i], null, keyLayer, glow);
                if (i < whiteCount - 1 && whiteMidi[i + 1] - whiteMidi[i] == 2)
                {
                    float bx = x - width * .5f;
                    var closest = blackMeshes.OrderBy(r => Mathf.Abs(model.transform.InverseTransformPoint(r.bounds.center).x - bx)).FirstOrDefault();
                    Transform moving = closest != null && Mathf.Abs(model.transform.InverseTransformPoint(closest.bounds.center).x - bx) < .10f ? closest.transform : null;
                    CreateKey(piano, keyRoot.transform, model.transform, bx, 3.46f, 1.73f, new Vector3(.062f, .13f, .43f), whiteMidi[i] + 1, moving, keyLayer, glow);
                }
            }
            piano.completionSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Piano/Completion.wav");
            AlignKeys(piano);
            return piano;
        }
        static void AlignKeys(SilentMelodyPiano piano)
        {
            var model = piano.transform.Find("OriginalPiano");
            var meshKeys = model.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Cube.") && r.bounds.size.y < .035f && r.bounds.size.y > .012f && r.bounds.size.z < .025f && r.bounds.size.x > .075f && r.bounds.size.x < .12f).OrderByDescending(r => model.InverseTransformPoint(r.bounds.center).x).ToArray();
            var keys = piano.GetComponentsInChildren<PianoKey>();
            var black = keys.Where(k => k.note.Contains("#")).OrderBy(k => k.midiNote).ToArray();
            var white = keys.Where(k => !k.note.Contains("#")).OrderBy(k => k.midiNote).ToArray();
            if (black.Length != meshKeys.Length) throw new InvalidOperationException("Black key mesh count does not match note map.");
            var anchors = new List<Vector2>();
            for (int i = 0; i < black.Length; i++)
            {
                var p = model.InverseTransformPoint(meshKeys[i].bounds.center);
                black[i].movingMesh = meshKeys[i].transform;
                black[i].transform.position = model.TransformPoint(new Vector3(p.x, 3.46f, p.z));
                int preceding = Array.FindLastIndex(white, k => k.midiNote < black[i].midiNote);
                anchors.Add(new Vector2(preceding + .5f, p.x));
                EditorUtility.SetDirty(black[i]);
            }
            for (int i = 0; i < white.Length; i++)
            {
                int upper = anchors.FindIndex(a => a.x >= i);
                if (upper < 1) upper = 1;
                if (i > anchors[anchors.Count - 1].x) upper = anchors.Count - 1;
                var a = anchors[upper - 1]; var b = anchors[upper];
                float x = Mathf.LerpUnclamped(a.y, b.y, (i - a.x) / (b.x - a.x));
                white[i].transform.position = model.TransformPoint(new Vector3(x, 3.43f, 2.13f));
                EditorUtility.SetDirty(white[i]);
            }
        }
        public static object AlignKeyboard()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            var piano = Object.FindFirstObjectByType<SilentMelodyPiano>(); AlignKeys(piano);
            PrefabUtility.SaveAsPrefabAsset(piano.gameObject, Root + "Prefabs/SilentMelodyPiano.prefab");
            Physics.SyncTransforms(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return new { keys = piano.GetComponentsInChildren<PianoKey>().Length, animated = piano.GetComponentsInChildren<PianoKey>().Count(k => k.movingMesh != null) };
        }
        static void CreateKey(SilentMelodyPiano piano, Transform parent, Transform model, float x, float y, float z, Vector3 size, int midi, Transform moving, int layer, Material glow)
        {
            var names = new[] { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            var key = Child(parent, names[midi % 12] + (midi / 12 - 1)).AddComponent<PianoKey>(); key.gameObject.layer = layer;
            key.transform.position = model.TransformPoint(new Vector3(x, y, z));
            key.transform.rotation = model.rotation;
            key.piano = piano; key.note = names[midi % 12]; key.midiNote = midi; key.movingMesh = moving;
            key.sample = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Piano/Note_" + midi + ".wav");
            var collider = key.gameObject.AddComponent<BoxCollider>(); collider.size = size * .2f; collider.isTrigger = true;
            var highlight = GameObject.CreatePrimitive(PrimitiveType.Cube); highlight.name = moving != null ? "IndependentKeyFeedback" : "CombinedWhiteKeyFeedback";
            Object.DestroyImmediate(highlight.GetComponent<Collider>());
            highlight.transform.SetParent(key.transform, false); highlight.transform.localPosition = new Vector3(0, .0125f, 0); highlight.transform.localScale = new Vector3(size.x * .18f, .001f, size.z * .16f);
            key.feedback = highlight.GetComponent<Renderer>(); key.feedback.sharedMaterial = glow; key.feedback.enabled = false;
        }
        static void BuildLetter(Transform parent)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(LetterSource);
            if (source == null) throw new InvalidOperationException("Extracted letter FBX is not imported.");
            var root = Child(parent, "SecretLetter");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source); model.name = "OriginalLetter"; model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * .30f;
            ArrangeLetterClips(model);
            var folder = Root + "Models/secret-letter/textures/";
            var page = Material("SecretLetterPaper", folder + "Free_Letter.jpeg", null, null, null, null);
            var clips = Material("SecretLetterClip", folder + "Clip_Carta_ClipCarta_BaseColor.jpeg", folder + "Clip_Carta_ClipCarta_Normal.jpeg", folder + "Clip_Carta_ClipCarta_Metallic.jpeg", folder + "Clip_Carta_ClipCarta_Roughness.jpeg", folder + "Clip_Carta_ClipCarta_ao.jpeg");
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("Clip") ? clips : page).ToArray();
            root.transform.position = new Vector3(3.90f, .928f, 3.04f);
            var bounds = BoundsOf(model); model.transform.position += Vector3.up * (.928f - bounds.min.y);
            var letter = root.AddComponent<SecretLetter>(); letter.interactionDistance = 2.2f;
            bounds = BoundsOf(model);
            var collider = Box(root.transform, "ExamineLetter", bounds); collider.isTrigger = true; collider.size = Vector3.Max(collider.size, new Vector3(.20f, .045f, .18f));
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/SecretMelodyLetter.prefab");
        }
        static void AddEnvironmentCollision(Transform parent)
        {
            var environment = GameObject.Find("GameObject").transform;
            foreach (var branchName in new[] { "Floors", "Walls" })
            {
                var branch = environment.Find(branchName); if (branch == null) continue;
                foreach (var r in branch.GetComponentsInChildren<Renderer>())
                {
                    var bounds = r.bounds;
                    if (branchName == "Floors") { bounds.SetMinMax(new Vector3(bounds.min.x, bounds.max.y - .16f, bounds.min.z), bounds.max); }
                    if (branchName == "Walls" && r.name.Contains("corner") && r.GetComponent<MeshFilter>() != null)
                        CornerCollision(parent, r);
                    else Box(parent, branchName + "_" + r.name, bounds);
                }
            }
            foreach (var branchName in new[] { "Assets", "Indoor Lighting" })
            {
                var branch = environment.Find(branchName); if (branch == null) continue;
                foreach (Transform t in branch)
                {
                    if (t.name.StartsWith("carpet") || t.name.StartsWith("curtain") || t.name.StartsWith("painting") || t.name.StartsWith("book_") || t.name.StartsWith("photo_") && t.name != "photo_frame_desk") continue;
                    var renderers = t.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) continue;
                    var b = BoundsOf(t.gameObject);
                    if (b.size.y < .25f && Mathf.Max(b.size.x, b.size.z) < .45f) continue;
                    Box(parent, "Furniture_" + t.name, b);
                }
            }
            // The imported windows and closed doors remain physically closed in Phase 2.
            Box(parent, "NorthBoundary", new Bounds(new Vector3(3.35f, 1.5f, 12.85f), new Vector3(9.2f, 3, .15f)));
            Box(parent, "SouthBoundary", new Bounds(new Vector3(3.35f, 1.5f, -.12f), new Vector3(9.2f, 3, .15f)));
            Box(parent, "WestBoundary", new Bounds(new Vector3(-1.1f, 1.5f, 6.3f), new Vector3(.15f, 3, 13f)));
            Box(parent, "EastBoundary", new Bounds(new Vector3(7.85f, 1.5f, 6.3f), new Vector3(.15f, 3, 13f)));
        }
        static BoxCollider Box(Transform parent, string name, Bounds bounds)
        {
            var obj = Child(parent, name); obj.transform.position = bounds.center;
            var box = obj.AddComponent<BoxCollider>(); box.size = Vector3.Max(bounds.size, new Vector3(.025f, .025f, .025f)); return box;
        }
        static void CornerCollision(Transform parent, Renderer renderer)
        {
            var obj = Child(parent, "Walls_" + renderer.name);
            obj.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
            obj.transform.localScale = renderer.transform.lossyScale;
            obj.AddComponent<MeshCollider>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        }
        static void ArrangeLetterClips(GameObject model)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Clip") && t != model.transform)
                {
                    t.gameObject.SetActive(t.name == "Clip");
                    if (t.name == "Clip") t.position += model.transform.TransformPoint(new Vector3(.30f, .045f, .20f)) - t.GetComponent<Renderer>().bounds.center;
                }
            }
        }
        public static object RefineReachability()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            var root = GameObject.Find("Gameplay/EnvironmentCollision").transform;
            var walls = GameObject.Find("GameObject/Walls").GetComponentsInChildren<Renderer>(); int corners = 0;
            foreach (var r in walls.Where(r => r.name.Contains("corner") && r.GetComponent<MeshFilter>() != null))
            {
                var old = root.Find("Walls_" + r.name); if (old != null) Object.DestroyImmediate(old.gameObject);
                CornerCollision(root, r); corners++;
            }
            var letter = GameObject.Find("Gameplay/PuzzleI/SecretLetter");
            var model = letter.transform.Find("OriginalLetter").gameObject;
            model.transform.localScale = Vector3.one * .30f;
            ArrangeLetterClips(model);
            letter.transform.position = new Vector3(3.90f, .928f, 3.04f);
            var bounds = BoundsOf(model); model.transform.position += Vector3.up * (.928f - bounds.min.y);
            bounds = BoundsOf(model);
            var box = letter.GetComponentInChildren<BoxCollider>(); box.transform.position = bounds.center; box.size = Vector3.Max(bounds.size, new Vector3(.20f, .045f, .18f));
            Physics.SyncTransforms();
            PrefabUtility.SaveAsPrefabAsset(letter, Root + "Prefabs/SecretMelodyLetter.prefab");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return new { preciseCornerColliders = corners, letter = letter.transform.position.ToString() };
        }
        static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        static GameObject Child(Transform parent, string name) { var obj = new GameObject(name); obj.transform.SetParent(parent, false); return obj; }
        static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name); if (existing >= 0) return existing;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            for (int i = 8; i < 32; i++) if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { layers.GetArrayElementAtIndex(i).stringValue = name; tags.ApplyModifiedProperties(); return i; }
            throw new InvalidOperationException("No free layer for piano keys.");
        }
        static Material Material(string name, string albedo, string normal, string metallic, string roughness, string ao, bool gloss = false)
        {
            var path = Root + "Materials/CustomModels/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("HDRP/Lit")); material.name = name;
            material.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo)); material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", .45f);
            if (normal != null && File.Exists(normal))
            {
                var copy = Root + "Textures/CustomModels/" + name + "_Normal" + Path.GetExtension(normal);
                if (!File.Exists(copy)) AssetDatabase.CopyAsset(normal, copy);
                var importer = (TextureImporter)AssetImporter.GetAtPath(copy); importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false; importer.SaveAndReimport();
                material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(copy));
            }
            if (roughness != null || metallic != null || ao != null)
            {
                var metal = Pixels(metallic); var rough = Pixels(roughness); var ambient = Pixels(ao);
                int size = 1024; var mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) { float u = (x + .5f) / size, v = (y + .5f) / size; pixels[y * size + x] = new Color(metal == null ? 0 : metal.GetPixelBilinear(u, v).r, ambient == null ? 1 : ambient.GetPixelBilinear(u, v).r, 1, rough == null ? .5f : gloss ? rough.GetPixelBilinear(u, v).r : 1 - rough.GetPixelBilinear(u, v).r); }
                mask.SetPixels(pixels); mask.Apply(); var maskPath = Root + "Textures/CustomModels/" + name + "_Mask.png"; File.WriteAllBytes(maskPath, mask.EncodeToPNG()); Object.DestroyImmediate(mask);
                if (metal != null) Object.DestroyImmediate(metal); if (rough != null) Object.DestroyImmediate(rough); if (ambient != null) Object.DestroyImmediate(ambient);
                AssetDatabase.ImportAsset(maskPath); var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath); importer.sRGBTexture = false; importer.SaveAndReimport();
                material.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            }
            HDMaterial.ValidateMaterial(material); AssetDatabase.CreateAsset(material, path); return material;
        }
        static Texture2D Pixels(string path) { if (path == null || !File.Exists(path)) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(path)); return t; }
        static Sprite CreatePaper()
        {
            var path = Root + "UI/AgedPaper.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(256, 256, TextureFormat.RGB24, false);
                for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                { float edge = Mathf.Min(x, y, 255 - x, 255 - y) / 32f; float value = .70f + .25f * Mathf.Clamp01(edge) + .035f * Mathf.PerlinNoise(x * .17f, y * .17f); tex.SetPixel(x, y, new Color(value, value * .92f, value * .77f)); }
                tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        public static object Audit()
        {
            Directory.CreateDirectory("Captures/Phase2");
            var files = Directory.GetFiles(Root + "Models", "*", SearchOption.AllDirectories).Where(p => !p.EndsWith(".meta")).ToArray();
            var models = files.Where(p => new[] { ".fbx", ".obj", ".glb", ".gltf", ".blend" }.Contains(Path.GetExtension(p).ToLowerInvariant())).Select(p => p.Replace('\\', '/')).Distinct().Select(path => {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                return new { path, imported = model != null, nodes = model == null ? null : model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray(), materials = model == null ? null : model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Select(m => new { m.name, shader = m.shader.name, supported = m.shader.isSupported, textures = m.GetTexturePropertyNames().Where(n => m.GetTexture(n) != null).Select(n => new { slot = n, path = AssetDatabase.GetAssetPath(m.GetTexture(n)) }).ToArray() }).ToArray() };
            }).ToArray();
            File.WriteAllText("Captures/Phase2/model-audit.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { files, models }, Newtonsoft.Json.Formatting.Indented));
            return new { modelCount = models.Length, files = files.Length };
        }
        public static object PrepareModelLibrary()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play mode before preparing model prefabs.");
            var folder = Root + "Prefabs/ModelLibrary"; Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            var sources = Directory.GetFiles(Root + "Models", "*", SearchOption.AllDirectories).Where(p => new[] { ".fbx", ".obj", ".glb", ".gltf", ".blend" }.Contains(Path.GetExtension(p).ToLowerInvariant())).Select(p => p.Replace('\\', '/')).ToArray();
            var prepared = new List<string>();
            foreach (var path in sources)
            {
                if (path.Contains("piano-vintage") || path.Contains("secret-letter")) continue;
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (source == null) continue;
                var temp = (GameObject)PrefabUtility.InstantiatePrefab(source);
                try
                {
                    foreach (var renderer in temp.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => LibraryMaterial(path, m)).ToArray();
                    }
                    var destination = folder + "/" + Path.GetFileNameWithoutExtension(path) + ".prefab";
                    if (!File.Exists(destination)) PrefabUtility.SaveAsPrefabAsset(temp, destination);
                    prepared.Add(destination);
                }
                finally { Object.DestroyImmediate(temp); }
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); Audit();
            return prepared;
        }
        static Material LibraryMaterial(string path, Material original)
        {
            if (original == null || path.EndsWith(".glb") || path.EndsWith(".gltf")) return original;
            string name = original.name, prefix = null, normal = "_Normal.png", baseSuffix = "_BaseColor.png", metal = "_Metallic.png", rough = "_Roughness.png", ao = null;
            var parts = path.Split('/'); string group = parts[3];
            string tex = Root + "Models/" + group + "/textures/";
            if (group == "antique-chest") prefix = "JapaneseChest_blinn2";
            else if (group == "antique-watch") prefix = "PocketWatch_DefaultMaterial";
            else if (group == "loupe") prefix = "zoomGlasses_low_zoom";
            else if (group == "Parchment") { prefix = "Rose"; normal = "_Normal_OpenGL.png"; baseSuffix = "_Base_color.png"; ao = "_Mixed_AO.png"; }
            else if (group == "classic-chessboard") { prefix = name; normal = "_Normal_OpenGL.png"; baseSuffix = "_Base_Color.png"; metal = null; ao = "_Mixed_AO.png"; }
            else if (group == "antique-key")
            {
                var key = Material("Library_AntiqueKey", tex + "Albedo.jpg", tex + "Normal.jpg", null, tex + "Gloss.jpg", null, true);
                key.SetFloat("_MaterialID", 4); key.SetTexture("_SpecularColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "Specular.jpg")); HDMaterial.ValidateMaterial(key); EditorUtility.SetDirty(key); return key;
            }
            else if (group.StartsWith("painted-wall-fragment-"))
            {
                var texture = Directory.GetFiles(tex, "*.jpg").FirstOrDefault();
                return Material("Library_" + group, texture, null, null, null, null);
            }
            else if (group == "Carnet-artiste")
            {
                tex = Path.GetDirectoryName(path).Replace('\\', '/') + "/"; prefix = Path.GetFileNameWithoutExtension(path); baseSuffix = ".png"; normal = "_normal.png"; metal = "_metallic.png"; rough = "_roughness.png";
            }
            else if (group == "five-digit-padlock")
            {
                return Material("Library_Padlock", tex + "Padlock_Albedo.png", tex + "Padlock_Normal.png", tex + "Padlock_Metalness-Padlock_Roughness@channels=B.png", tex + "Padlock_Metalness-Padlock_Roughness@channels=G.png", null);
            }
            if (prefix == null) return original;
            var result = Material("Library_" + group + "_" + prefix, tex + prefix + baseSuffix, tex + prefix + normal, metal == null ? null : tex + prefix + metal, tex + prefix + rough, ao == null ? null : tex + prefix + ao);
            if (group == "loupe") { result.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + prefix + "_Emissive.png")); result.SetColor("_EmissiveColor", Color.white); HDMaterial.ValidateMaterial(result); EditorUtility.SetDirty(result); }
            return result;
        }
    }
}
#endif
