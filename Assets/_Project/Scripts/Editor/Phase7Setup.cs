#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class Phase7Setup
    {
        public const string Root = "Assets/_Project/";
        public static GameObject Node(string name, Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        public static void Guard() { if (Application.isPlaying || !Application.dataPath.Replace('\\', '/').EndsWith("/VintageSecretRoom/Assets") || SceneManager.GetActiveScene().path != Root + "Scenes/VintageRoom_Main.unity") throw new InvalidOperationException("Wrong project, scene or mode."); }
        public static void Checkpoint(string stage)
        {
            Guard(); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Directory.CreateDirectory("Backups/Phase7-Checkpoints"); EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Backups/Phase7-Checkpoints/" + stage + ".unity", true);
        }
        static Material Lit(string name, Color color)
        {
            Directory.CreateDirectory(Root + "Materials/FinalEscape"); string path = Root + "Materials/FinalEscape/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); m.SetColor("_BaseColor", color); AssetDatabase.CreateAsset(m, path); } return m;
        }
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = mat; return go;
        }
        static Transform Leaf(string sourceName, string name, Transform parent)
        {
            var source = GameObject.Find("GameObject/Walls/wall_with_big_door/" + sourceName); var copy = Object.Instantiate(source, parent, true); copy.name = name;
            var mesh = copy.GetComponent<MeshFilter>().sharedMesh; var solid = copy.AddComponent<BoxCollider>(); solid.center = mesh.bounds.center; solid.size = mesh.bounds.size;
            source.GetComponent<Renderer>().enabled = false; GameObject.Find("Gameplay/EnvironmentCollision/Walls_" + sourceName).GetComponent<Collider>().enabled = false; return copy.transform;
        }
        static void FitFrame(string name)
        {
            var source = GameObject.Find("GameObject/Walls/wall_with_big_door/" + name); var proxy = GameObject.Find("Gameplay/EnvironmentCollision/Walls_" + name);
            var child = Node("ExactOpeningCollision", proxy.transform); child.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation); child.transform.localScale = source.transform.lossyScale;
            child.AddComponent<MeshCollider>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh; proxy.GetComponent<BoxCollider>().enabled = false;
        }
        public static object InstallEscape()
        {
            Guard(); if (GameObject.Find("Gameplay/FinalEscape_Root") != null) throw new InvalidOperationException("Final escape already installed.");
            var session = Object.FindAnyObjectByType<GameplaySession>(); var root = Node("FinalEscape_Root", GameObject.Find("Gameplay").transform); root.transform.position = new Vector3(1.585f, 0, 0);
            var door = root.AddComponent<EscapeDoorController>(); door.game = session.game; door.interactionDistance = 2.6f;
            door.leftLeaf = Leaf("big_door_left", "ExitLeaf_Left", root.transform); door.rightLeaf = Leaf("big_door_right", "ExitLeaf_Right", root.transform);
            FitFrame("big_door_frame"); FitFrame("wall.001");
            var zone = Node("DoorInteractionZone", root.transform).AddComponent<BoxCollider>(); zone.isTrigger = true; zone.center = new Vector3(0, .95f, .125f); zone.size = new Vector3(1.55f, 1.75f, .12f); door.interactionZone = zone;
            var lockRoot = Node("FinalPadlock_Root", door.leftLeaf); lockRoot.transform.SetPositionAndRotation(new Vector3(1.585f, 1.08f, .255f), Quaternion.identity);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/ModelLibrary/Sketchfab_2021_06_06_17_56_03.prefab")); PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); model.name = "OriginalRiggedPadlock"; model.transform.SetParent(lockRoot.transform, false); model.transform.localPosition = Vector3.zero;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(); skin.updateWhenOffscreen = true; model.transform.localScale *= .18f / Mathf.Max(skin.bounds.size.x, skin.bounds.size.y, skin.bounds.size.z); model.transform.position += lockRoot.transform.position - skin.bounds.center;
            var padlock = lockRoot.AddComponent<FinalPadlockPuzzle>(); padlock.session = session; padlock.interactionDistance = 2.5f;
            padlock.wheels = skin.bones.Where(b => b.name.StartsWith("Round")).OrderBy(b => lockRoot.transform.InverseTransformPoint(b.position).x).ToArray(); padlock.shackle = skin.bones.Single(b => b.name == "MetalPipe");
            foreach (var wheel in padlock.wheels) { var euler = wheel.localEulerAngles; wheel.localRotation = Quaternion.Euler(0, euler.y, euler.z); }
            padlock.closeup = Node("CameraTarget", lockRoot.transform).transform; padlock.closeup.localPosition = new Vector3(0, .025f, .39f); padlock.lookAtTarget = Node("LookAtTarget", lockRoot.transform).transform;
            var lockZone = Node("InteractionZone", lockRoot.transform).AddComponent<BoxCollider>(); lockZone.isTrigger = true; lockZone.size = new Vector3(.205f, .205f, .16f); padlock.interactionZone = lockZone; door.padlock = padlock;
            padlock.audioSource = lockRoot.AddComponent<AudioSource>(); padlock.audioSource.playOnAwake = false; padlock.clickSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Chess/WoodTap.wav"); padlock.incorrectSound = padlock.clickSound; padlock.unlockSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/FrozenTime/MechanicalTicks.wav");
            door.audioSource = root.AddComponent<AudioSource>(); door.audioSource.playOnAwake = false; door.openingSound = padlock.unlockSound;
            var brass = Lit("OldLatchBrass", new Color(.45f, .32f, .13f));
            var plate = Box("Latch plate left", door.leftLeaf, Vector3.zero, new Vector3(.10f, .08f, .012f), brass); plate.transform.position = new Vector3(1.665f, 1.13f, .105f);
            plate = Box("Latch plate right", door.rightLeaf, Vector3.zero, new Vector3(.10f, .08f, .012f), brass); plate.transform.position = new Vector3(1.505f, 1.13f, .105f);
            var dark = Lit("ShadowedExit", new Color(.018f, .014f, .010f));
            Box("Threshold floor", root.transform, new Vector3(0, -.07f, -.65f), new Vector3(2.3f, .14f, 1.8f), dark);
            Box("Shadowed exit backdrop", root.transform, new Vector3(0, 1.1f, -1.1f), new Vector3(2.3f, 2.3f, .08f), dark);
            Box("Exit side left", root.transform, new Vector3(-1.12f, 1.1f, -.55f), new Vector3(.10f, 2.3f, 1.2f), dark); Box("Exit side right", root.transform, new Vector3(1.12f, 1.1f, -.55f), new Vector3(.10f, 2.3f, 1.2f), dark);
            var threshold = Node("ExitThreshold", root.transform); threshold.transform.localPosition = new Vector3(0, .85f, -.42f); var trigger = threshold.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(1.45f, 1.7f, .35f); threshold.AddComponent<EscapeThreshold>().door = door;
            var rb = threshold.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var cinematic = Node("EscapeCameraTarget", root.transform).transform; cinematic.localPosition = new Vector3(0, 1.62f, -.65f); cinematic.localRotation = Quaternion.Euler(0, 180, 0); session.game.escapeCameraTarget = cinematic;
            var temporary = GameObject.Find("Phase7_PadlockInspection"); if (temporary != null) Object.DestroyImmediate(temporary);
            Physics.SyncTransforms(); Checkpoint("C-Escape");
            return new { padlock = lockRoot.transform.position.ToString("F4"), leftHinge = door.leftLeaf.position.ToString("F4"), rightHinge = door.rightLeaf.position.ToString("F4"), wheels = padlock.wheels.Select(w => w.name).ToArray(), model = skin.sharedMesh.vertexCount };
        }
        public static void InstallHUD()
        {
            Guard(); var session = Object.FindAnyObjectByType<GameplaySession>(); var hud = session.ui.GetComponent<GameHUDController>(); if (hud == null) hud = session.ui.gameObject.AddComponent<GameHUDController>(); hud.game = session.game; hud.legacy = session.ui;
            FixExitBoundary();
            var frozen = Object.FindAnyObjectByType<FrozenTimePuzzle>(); frozen.watch.closeup.localPosition = new Vector3(0, .28f, -.010f); frozen.watch.lookAtTarget.localPosition = new Vector3(0, 0, -.010f);
            var lockRoot = Object.FindAnyObjectByType<FinalPadlockPuzzle>().transform;
            var exit = Object.FindAnyObjectByType<EscapeDoorController>().transform;
            exit.Find("Exit side left").localPosition = new Vector3(-1.12f, 1.1f, -.55f); exit.Find("Exit side right").localPosition = new Vector3(1.12f, 1.1f, -.55f);
            exit.Find("Threshold floor").localScale = new Vector3(2.3f, .14f, 1.8f); exit.Find("Shadowed exit backdrop").localScale = new Vector3(2.3f, 2.3f, .08f);
            var padlock = lockRoot.GetComponent<FinalPadlockPuzzle>(); padlock.closeup.localPosition = new Vector3(0, .015f, .46f); padlock.lookAtTarget.localPosition = new Vector3(0, -.016f, 0);
            if (lockRoot.Find("HaspGeometry") == null)
            {
                lockRoot.position -= lockRoot.forward * .07f;
                var hasp = Node("HaspGeometry", lockRoot); Box("Hasp tongue through shackle", hasp.transform, new Vector3(0, .060f, -.034f), new Vector3(.075f, .014f, .11f), Lit("OldLatchBrass", new Color(.45f, .32f, .13f)));
            }
            if (lockRoot.Find("ReadingLight") == null)
            {
                var template = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Point && l.GetComponents<Component>().Length == 3 && l.transform.childCount == 0);
                var copy = Object.Instantiate(template.gameObject, lockRoot); copy.name = "ReadingLight"; copy.transform.localPosition = new Vector3(0, .18f, .28f); copy.transform.localScale = Vector3.one;
                var light = copy.GetComponent<Light>(); light.lightUnit = UnityEngine.Rendering.LightUnit.Candela; light.intensity = .6f; light.range = .9f; light.color = new Color(1, .85f, .65f); light.shadows = LightShadows.None;
            }
            Checkpoint("E-HUD");
        }
        public static void FixExitBoundary()
        {
            Guard(); var original = GameObject.Find("Gameplay/EnvironmentCollision/SouthBoundary").GetComponent<BoxCollider>();
            if (original.transform.Find("Exit aperture left") != null) return;
            var bounds = original.bounds; var door = Object.FindAnyObjectByType<EscapeDoorController>(); float min = door.rightLeaf.position.x + .06f, max = door.leftLeaf.position.x - .06f, top = door.transform.position.y + 1.92f;
            var parts = new[] { new Bounds(new Vector3((bounds.min.x + min) / 2, bounds.center.y, bounds.center.z), new Vector3(min - bounds.min.x, bounds.size.y, bounds.size.z)), new Bounds(new Vector3((max + bounds.max.x) / 2, bounds.center.y, bounds.center.z), new Vector3(bounds.max.x - max, bounds.size.y, bounds.size.z)), new Bounds(new Vector3((min + max) / 2, (top + bounds.max.y) / 2, bounds.center.z), new Vector3(max - min, bounds.max.y - top, bounds.size.z)) };
            string[] names = { "Exit aperture left", "Exit aperture right", "Exit aperture lintel" };
            for (int i = 0; i < parts.Length; i++) { var go = Node(names[i], original.transform); go.transform.position = parts[i].center; var collider = go.AddComponent<BoxCollider>(); collider.size = parts[i].size; }
            original.enabled = false; Physics.SyncTransforms();
        }
        public static void InstallMenus()
        {
            Guard(); var session = Object.FindAnyObjectByType<GameplaySession>(); var menu = session.ui.GetComponent<MenuController>(); if (menu == null) menu = session.ui.gameObject.AddComponent<MenuController>(); menu.game = session.game; menu.hud = session.ui.GetComponent<GameHUDController>(); Checkpoint("F-Menus");
        }
        static NarratorEntry[] DefaultVoices()
        {
            return NarratorEventIds.Expected.Select(id => {
                var entry = new NarratorEntry { eventId = id, subtitle = KeeperSubtitleRegistration.Original(id), subtitleVerified = true,
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(KeeperNarratorSetup.Folder + "/" + id + ".mp3") };
                KeeperNarratorSetup.Configure(entry); return entry;
            }).ToArray();
        }
        public static void InstallNarrator()
        {
            Guard(); string folder = Root + "Audio/VoiceOver/";
            foreach (string category in new[] { "Introduction", "Puzzles", "Hints", "Reactions", "Warnings", "Ending" }) Directory.CreateDirectory(folder + category);
            AssetDatabase.Refresh(); var library = AssetDatabase.LoadAssetAtPath<NarratorVoiceLibrary>(folder + "NarratorVoiceLibrary.asset");
            if (library == null) { library = ScriptableObject.CreateInstance<NarratorVoiceLibrary>(); library.entries = DefaultVoices(); AssetDatabase.CreateAsset(library, folder + "NarratorVoiceLibrary.asset"); }
            var session = Object.FindAnyObjectByType<GameplaySession>(); var narrator = session.GetComponent<NarratorManager>(); if (narrator == null) narrator = session.gameObject.AddComponent<NarratorManager>();
            narrator.game = session.game; narrator.hud = session.ui.GetComponent<GameHUDController>(); narrator.library = library;
            var audio = session.transform.Find("Audio"); if (audio == null) audio = Node("Audio", session.transform).transform;
            narrator.source = Source("Narrator", audio);
            var hints = session.GetComponent<ContextualHintDirector>(); if (hints == null) hints = session.gameObject.AddComponent<ContextualHintDirector>(); hints.game = session.game; hints.narrator = narrator;
            var lines = new System.Text.StringBuilder("Event ID\tTone\tPriority\tSubtitle\n"); foreach (var entry in library.entries) lines.AppendLine(entry.eventId + "\t" + entry.tone + "\t" + entry.priority + "\t" + entry.subtitle);
            File.WriteAllText(folder + "NarratorScript.tsv", lines.ToString()); AssociateVoices(); Checkpoint("G-Narrator");
        }
        static AudioSource Source(string name, Transform parent)
        {
            var t = parent.Find(name); var go = t != null ? t.gameObject : Node(name, parent); var source = go.GetComponent<AudioSource>(); if (source == null) source = go.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0; return source;
        }
        [MenuItem("VintageSecretRoom/Phase 7/Associate voice clips by event ID")]
        public static void AssociateVoices()
        {
            string folder = Root + "Audio/VoiceOver/"; var library = AssetDatabase.LoadAssetAtPath<NarratorVoiceLibrary>(folder + "NarratorVoiceLibrary.asset"); if (library == null) throw new InvalidOperationException("Install narrator library first.");
            var files = AssetDatabase.FindAssets("t:AudioClip", new[] { folder.TrimEnd('/') }).Select(id => AssetDatabase.GUIDToAssetPath(id)).ToArray();
            foreach (var entry in library.entries) { string path = files.FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), entry.eventId, StringComparison.OrdinalIgnoreCase)); if (path != null) entry.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); }
            EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
        }
        public static object InstallAudio()
        {
            Guard(); string folder = Root + "Audio/FinalEscape/"; Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
            var type = TypeCache.GetTypesDerivedFrom<UnityEngine.Audio.AudioMixer>().First(t => t.Name == "AudioMixerController");
            string path = folder + "VintageRoom.mixer"; var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(path);
            if (mixer == null)
            {
                mixer = (UnityEngine.Audio.AudioMixer)type.GetMethod("CreateMixerControllerAtPath", flags).Invoke(null, new object[] { path });
                var master = type.GetProperty("masterGroup", flags).GetValue(mixer); var create = type.GetMethod("CreateNewGroup", flags); var add = type.GetMethod("AddChildToParent", flags);
                foreach (string name in new[] { "Narrator", "Music", "Ambience", "SFX" }) { var group = create.Invoke(mixer, new object[] { name, true }); add.Invoke(add.IsStatic ? null : mixer, new object[] { group, master }); }
                EditorUtility.SetDirty(mixer); AssetDatabase.SaveAssets();
            }
            var session = Object.FindAnyObjectByType<GameplaySession>(); var director = session.GetComponent<AudioDirector>(); if (director == null) director = session.gameObject.AddComponent<AudioDirector>(); director.game = session.game; director.narrator = session.GetComponent<NarratorManager>(); director.mixer = mixer;
            director.narratorGroup = mixer.FindMatchingGroups("Narrator").First(); director.musicGroup = mixer.FindMatchingGroups("Music").First(); director.ambienceGroup = mixer.FindMatchingGroups("Ambience").First(); director.sfxGroup = mixer.FindMatchingGroups("SFX").First();
            var parent = session.transform.Find("Audio"); director.lowMusic = Source("CalmMusic", parent); director.highMusic = Source("TensionMusic", parent); director.ambience = Source("RoomAmbience", parent); director.heart = Source("Heartbeat", parent); director.ending = Source("Ending", parent);
            director.roomAmbience = Foley(folder, "RoomTone", 4); director.heartbeat = Foley(folder, "Heartbeat", 1.25f); director.defeatEvent = Foley(folder, "Defeat", 1.5f); director.victoryEvent = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Piano/Completion.wav");
            Object.FindAnyObjectByType<EscapeDoorController>().openingSound = Foley(folder, "DoorCreak", 1.4f); Checkpoint("H-Audio"); return mixer.FindMatchingGroups("").Select(g => g.name).ToArray();
        }
        [MenuItem("VintageSecretRoom/Phase 7/Complete presentation and audio installation")]
        public static void CompletePresentation()
        {
            Guard();
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
                UnityEditor.AssetPackage.Package.Import("Library/PackageCache/com.unity.ugui@0727b404f3a0/Package Resources/TMP Essential Resources.unitypackage", false);
            InstallHUD(); InstallMenus(); InstallNarrator(); InstallAudio();
            var scenes = EditorBuildSettings.scenes.ToList(); if (!scenes.Any(s => s.path == SceneManager.GetActiveScene().path)) { scenes.Add(new EditorBuildSettingsScene(SceneManager.GetActiveScene().path, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }
        static AudioClip Foley(string folder, string name, float duration)
        {
            string path = folder + name + ".wav"; if (File.Exists(path)) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            const int rate = 22050; int count = (int)(duration * rate); var random = new System.Random(47); double low = 0;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + count * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    double t = i / (double)rate; low = low * .97 + (random.NextDouble() * 2 - 1) * .03; double sample;
                    if (name == "RoomTone") sample = low * .04 * Math.Sin(Math.PI * t / duration);
                    else if (name == "Heartbeat") { double a = t % 1.25; sample = Math.Sin(2 * Math.PI * 65 * t) * (Math.Exp(-Math.Abs(a - .12) * 42) + .6 * Math.Exp(-Math.Abs(a - .33) * 52)) * .26; }
                    else if (name == "DoorCreak") sample = (low * .5 + Math.Sin(t * (220 - 60 * t)) * .07) * Math.Sin(Math.PI * t / duration);
                    else sample = Math.Sin(2 * Math.PI * (95 * t - 17 * t * t)) * Math.Exp(-t * 2) * .25;
                    w.Write((short)(Math.Max(-1, Math.Min(1, sample)) * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
#endif
