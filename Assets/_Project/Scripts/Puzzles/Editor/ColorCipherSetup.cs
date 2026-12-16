#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace VintageSecretRoom.Editor
{
    public static class ColorCipherSetup
    {
        const string Root = "Assets/_Project/";
        const string Model = Root + "Prefabs/ModelLibrary/Meshy_AI_The_Chromatic_Codex_20261124_texture.prefab";
        public static object Inspect()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (model == null) throw new InvalidOperationException("The prepared original sketchbook prefab is missing.");
            return new {
                project = Application.dataPath, scene = SceneManager.GetActiveScene().path,
                nodes = model.GetComponentsInChildren<Transform>(true).Select(t => new { t.name, localPosition = t.localPosition.ToString(), localRotation = t.localEulerAngles.ToString() }).ToArray(),
                renderers = model.GetComponentsInChildren<Renderer>(true).Select(r => new { r.name, bounds = r.bounds.ToString(), materials = r.sharedMaterials.Select(m => new { m.name, shader = m.shader.name, supported = m.shader.isSupported, textures = m.GetTexturePropertyNames().Where(n => m.GetTexture(n) != null).Select(n => new { slot = n, path = AssetDatabase.GetAssetPath(m.GetTexture(n)) }).ToArray() }).ToArray() }).ToArray(),
                animations = model.GetComponentsInChildren<Animator>(true).Length,
                existingPuzzle = Object.FindAnyObjectByType<ColorCipherPuzzle>() != null
            };
        }
        public static object Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode before setup.");
            if (!Application.dataPath.Replace('\\', '/').EndsWith("/VintageSecretRoom/Assets")) throw new InvalidOperationException("Wrong project.");
            if (SceneManager.GetActiveScene().path != Root + "Scenes/VintageRoom_Main.unity") throw new InvalidOperationException("Open VintageRoom_Main first.");
            var existing = Object.FindAnyObjectByType<ColorCipherPuzzle>(); if (existing != null) return Audit();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var deskSource = GameObject.Find("GameObject/Assets/photo_frame_desk");
            var gameplay = GameObject.Find("Gameplay");
            if (source == null || deskSource == null || gameplay == null) throw new InvalidOperationException("Existing scene or sketchbook assets are missing.");
            var illustration = ImportSprite(Root + "UI/ColorCipher/BotanicalStudy_Blue.png");
            var stamp = MakePaintStroke();
            var root = new GameObject("PuzzleII"); root.transform.SetParent(gameplay.transform, false);
            var desk = Object.Instantiate(deskSource, root.transform); desk.name = "ArtistDesk";
            var deskBounds = BoundsOf(desk);
            desk.transform.position += new Vector3(1.6f, .045f, 11.1f) - new Vector3(deskBounds.center.x, deskBounds.min.y, deskBounds.center.z);
            deskBounds = BoundsOf(desk);
            var deskCollision = new GameObject("DeskCollision"); deskCollision.transform.SetParent(desk.transform, false); deskCollision.transform.position = deskBounds.center; deskCollision.transform.rotation = Quaternion.identity;
            deskCollision.AddComponent<BoxCollider>().size = deskBounds.size;
            var book = new GameObject("Sketchbook"); book.transform.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source); model.name = "OriginalSketchbook"; model.transform.SetParent(book.transform, false);
            var bounds = BoundsOf(model);
            if (bounds.size.z < bounds.size.x && bounds.size.z < bounds.size.y) model.transform.Rotate(-90, 0, 0, Space.World);
            else if (bounds.size.x < bounds.size.y && bounds.size.x < bounds.size.z) model.transform.Rotate(0, 0, 90, Space.World);
            bounds = BoundsOf(model);
            model.transform.localScale *= .44f / Mathf.Max(bounds.size.x, bounds.size.z);
            bounds = BoundsOf(model);
            model.transform.position += new Vector3(deskBounds.center.x, deskBounds.max.y + .004f, deskBounds.center.z) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = BoundsOf(model);
            var puzzle = book.AddComponent<ColorCipherPuzzle>(); puzzle.interactionDistance = 2.4f; puzzle.botanicalStudy = illustration; puzzle.paintedSwatch = stamp;
            var zone = new GameObject("ExamineSketchbook"); zone.transform.SetParent(book.transform, false); zone.transform.position = bounds.center;
            var trigger = zone.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = Vector3.Max(bounds.size, new Vector3(.30f, .055f, .22f));
            var view = new GameObject("InspectionView"); view.transform.SetParent(book.transform, false);
            view.transform.position = bounds.center + new Vector3(0, .69f, -.48f);
            view.transform.rotation = Quaternion.LookRotation(bounds.center - view.transform.position, Vector3.up); puzzle.closeup = view.transform;
            puzzle.audioSource = book.AddComponent<AudioSource>(); puzzle.audioSource.playOnAwake = false; puzzle.audioSource.spatialBlend = 0;
            puzzle.completionSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Piano/Completion.wav");
            Physics.SyncTransforms();
            PrefabUtility.SaveAsPrefabAsset(book, Root + "Prefabs/ColorCipherSketchbook.prefab");
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Audit();
        }
        static Bounds BoundsOf(GameObject obj)
        {
            var rs = obj.GetComponentsInChildren<Renderer>(); var bounds = rs[0].bounds;
            foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); if (importer == null) throw new InvalidOperationException("Illustration not found: " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static Sprite MakePaintStroke()
        {
            const string path = Root + "UI/ColorCipher/PaintedSwatch.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(256, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 256; x++)
                {
                    float edge = Mathf.Min(x - 8 - Mathf.PerlinNoise(y * .4f, 2) * 12, 248 - x - Mathf.PerlinNoise(y * .3f, 5) * 10,
                        y - 5 - Mathf.PerlinNoise(x * .11f, 1) * 8, 59 - y - Mathf.PerlinNoise(x * .13f, 4) * 8);
                    float alpha = Mathf.Clamp01(edge / 2) * (.78f + Mathf.PerlinNoise(x * .25f, y * .7f) * .22f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
                tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            return ImportSprite(path);
        }
        public static object Audit()
        {
            var puzzle = Object.FindAnyObjectByType<ColorCipherPuzzle>();
            var model = puzzle.transform.Find("OriginalSketchbook").gameObject;
            var bounds = BoundsOf(model);
            var desk = GameObject.Find("Gameplay/PuzzleII/ArtistDesk"); var deskBounds = BoundsOf(desk);
            var report = new {
                scene = SceneManager.GetActiveScene().path, sketchbook = "Gameplay/PuzzleII/Sketchbook", desk = "Gameplay/PuzzleII/ArtistDesk",
                center = bounds.center.ToString("F4"), dimensions = bounds.size.ToString("F4"), bottom = bounds.min.y,
                tabletop = deskBounds.max.y, clearance = bounds.min.y - deskBounds.max.y,
                camera = puzzle.closeup.position.ToString("F4"), meshCount = model.GetComponentsInChildren<MeshFilter>().Length,
                animators = model.GetComponentsInChildren<Animator>().Length,
                sourcePrefab = Model, illustration = AssetDatabase.GetAssetPath(puzzle.botanicalStudy),
                originalArtworkLimitation = "The atlas mixes similarly prominent red, yellow and blue flowers and fragments of riddle text. A separate readable blue-dominant botanical study is used in the inspection UI; source textures and mesh are unchanged.",
                materials = model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().Select(m => new { m.name, shader = m.shader.name, supported = m.shader.isSupported, textures = m.GetTexturePropertyNames().Where(n => m.GetTexture(n) != null).Select(n => new { slot = n, path = AssetDatabase.GetAssetPath(m.GetTexture(n)) }).ToArray() }).ToArray()
            };
            Directory.CreateDirectory("Captures/Phase3"); File.WriteAllText("Captures/Phase3/setup-audit.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
            return report;
        }
    }
}
#endif
