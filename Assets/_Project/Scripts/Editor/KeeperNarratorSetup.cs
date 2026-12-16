using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class KeeperNarratorSetup
    {
        public const string Folder = "Assets/_Project/Audio/Narrator";
        public const string LibraryPath = "Assets/_Project/Audio/VoiceOver/NarratorVoiceLibrary.asset";
        public static NarratorVoiceLibrary Library => AssetDatabase.LoadAssetAtPath<NarratorVoiceLibrary>(LibraryPath);
        static void Guard()
        {
            if (new DirectoryInfo(Application.dataPath).Parent.Name != "VintageSecretRoom" || SceneManager.GetActiveScene().path != "Assets/_Project/Scenes/VintageRoom_Main.unity") throw new InvalidOperationException("Open VintageSecretRoom / VintageRoom_Main first.");
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Wait for Edit mode and compilation to finish.");
        }
        public static void Configure(NarratorEntry e)
        {
            string id = e.eventId;
            e.priority = id == "VICTORY_01" || id == "GAMEOVER_01" ? 100 : id == "TIME_10SEC" ? 95 : id == "TIME_30SEC" ? 93 : id == "TIME_01MIN" ? 91 : id.StartsWith("TIME_") ? 85 : id.StartsWith("PADLOCK_") ? 75 : id.StartsWith("INTRO_") ? 70 : id == "ALL_PUZZLES_SOLVED" ? 65 : id.StartsWith("SOLVED_") ? 60 : id.StartsWith("HINT_") ? 30 : id.StartsWith("WRONG_") ? 20 : 10;
            e.once = !id.StartsWith("WRONG_") && !id.StartsWith("IDLE_") && id != "PADLOCK_WRONG";
            e.cooldown = id.StartsWith("WRONG_") || id == "PADLOCK_WRONG" ? 25 : id.StartsWith("IDLE_") ? 120 : 45;
            e.maximumQueueAge = id.StartsWith("HINT_") ? 15 : id.StartsWith("WRONG_") ? 5 : id.StartsWith("IDLE_") ? 10 : id == "PADLOCK_WRONG" ? 5 : 0;
            if (id.StartsWith("HINT_"))
            {
                int index = int.Parse(id.Substring(5, 2)) - 1; e.puzzleId = GameManager.PuzzleIds[index]; e.conditions = NarratorCondition.UnsolvedPuzzle;
                if (id == "HINT_04_A") e.conditions |= NarratorCondition.MissingFragments;
                if (id.StartsWith("HINT_05_")) e.conditions |= NarratorCondition.ClueUnread;
                if (id == "HINT_05_B") e.conditions |= NarratorCondition.MissingMagnifier;
            }
        }
        [MenuItem("Tools/Vintage Secret Room/Register Existing Narrator Recordings")]
        public static void Register()
        {
            Guard(); var library = Library; if (library == null) throw new InvalidOperationException("Existing narrator library is missing. Do not reinstall Phase 7.");
            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => Path.GetExtension(p).Equals(".mp3", StringComparison.OrdinalIgnoreCase)).ToArray();
            var missing = NarratorEventIds.Expected.Where(id => paths.Count(p => Path.GetFileNameWithoutExtension(p) == id) != 1).ToArray();
            if (missing.Length > 0) throw new InvalidOperationException("Missing/duplicate recordings: " + string.Join(", ", missing));
            var manager = Object.FindObjectsByType<NarratorManager>();
            if (manager.Length != 1) throw new InvalidOperationException("Expected exactly one existing NarratorManager.");
            Undo.RecordObject(library, "Register Keeper recordings");
            foreach (string id in NarratorEventIds.Expected)
            {
                var matching = library.entries.Where(e => e.eventId == id).ToArray();
                if (matching.Length != 1) throw new InvalidOperationException("Expected one library entry: " + id);
                var entry = matching[0]; entry.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths.Single(p => Path.GetFileNameWithoutExtension(p) == id));
                if (entry.clip == null || entry.clip.samples <= 0 || entry.clip.length <= 0) throw new InvalidOperationException("Invalid imported recording: " + id);
                Configure(entry);
                if (library.keeperIntegrationVersion == 0) entry.subtitleVerified = false;
            }
            library.keeperIntegrationVersion = 1; EditorUtility.SetDirty(library);
            var narrator = manager[0]; if (narrator.source == null) throw new InvalidOperationException("Existing dedicated AudioSource is missing.");
            var audio = Object.FindAnyObjectByType<AudioDirector>();
            if (audio == null || audio.narratorGroup == null) throw new InvalidOperationException("Existing Narrator mixer group is missing.");
            Undo.RecordObject(narrator.source, "Configure Keeper source");
            narrator.source.playOnAwake = false; narrator.source.loop = false; narrator.source.spatialBlend = 0; narrator.source.outputAudioMixerGroup = audio.narratorGroup;
            narrator.wrongReactionCooldown = 25; EditorUtility.SetDirty(narrator); EditorUtility.SetDirty(narrator.source);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Keeper recordings registered: 32/32. Subtitles require recording-by-recording verification. Run validation and Play-mode checks before final checkpoint.");
        }
        public static string Validate()
        {
            var library = Library;
            if (library == null) return "Narrator library missing.";
            return string.Join("\n", NarratorEventIds.Expected.Select(id => {
                var entries = library.entries.Where(e => e.eventId == id).ToArray();
                if (entries.Length != 1) return id + ": INVALID entry count " + entries.Length;
                var e = entries[0];
                return id + ": " + (e.clip == null || e.clip.samples <= 0 ? "MISSING/INVALID" : e.clip.length.ToString("F2") + "s | " + AssetDatabase.GetAssetPath(e.clip)) + " | priority=" + e.priority + " cooldown=" + e.cooldown + " | " + (e.subtitleVerified ? "subtitle verified" : "DRAFT subtitle");
            }));
        }
        public static void SaveCheckpoint()
        {
            Guard(); if (NarratorEventIds.Expected.Any(id => Library.entries.Count(e => e.eventId == id && e.clip != null && e.clip.samples > 0) != 1)) throw new InvalidOperationException("Validate all 32 imported recordings before saving.");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Directory.CreateDirectory("Backups/NarratorIntegration");
            File.Copy(SceneManager.GetActiveScene().path, "Backups/NarratorIntegration/RegisteredNarrator.unity", true);
            File.WriteAllText("Captures/NarratorIntegration/unity-registration.txt", Validate());
        }
    }
    public sealed class KeeperNarratorValidationWindow : EditorWindow
    {
        Vector2 scroll;
        [MenuItem("Tools/Vintage Secret Room/Validate Narrator Audio")]
        static void Open() { GetWindow<KeeperNarratorValidationWindow>("The Keeper · Audio"); }
        void OnGUI()
        {
            var library = KeeperNarratorSetup.Library;
            if (library == null) { EditorGUILayout.HelpBox("Existing library missing.", MessageType.Error); return; }
            EditorGUILayout.HelpBox("32 original recordings. Subtitles use the original scripts supplied by the creator. Preview uses the Editor audio preview bus.", MessageType.Info);
            if (GUILayout.Button("Register original supplied subtitles")) KeeperSubtitleRegistration.Register();
            if (GUILayout.Button("Register original MP3 references")) KeeperNarratorSetup.Register();
            if (GUILayout.Button("Stop preview")) Preview(null);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (string id in NarratorEventIds.Expected)
            {
                var entry = library.entries.SingleOrDefault(e => e.eventId == id);
                if (entry == null) { EditorGUILayout.LabelField(id + " — MISSING"); continue; }
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(id + (entry.clip != null ? " · " + entry.clip.length.ToString("F2") + " s" : " — MISSING CLIP"), EditorStyles.boldLabel);
                EditorGUILayout.ObjectField("Recording", entry.clip, typeof(AudioClip), false);
                EditorGUILayout.LabelField("Priority / cooldown", entry.priority + " / " + entry.cooldown + " s");
                EditorGUI.BeginChangeCheck();
                string subtitle = EditorGUILayout.TextArea(entry.subtitle ?? "", GUILayout.MinHeight(50));
                bool verified = EditorGUILayout.Toggle("Original subtitle verified", entry.subtitleVerified);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(library, "Edit Keeper subtitle"); entry.subtitle = subtitle; entry.subtitleVerified = verified; EditorUtility.SetDirty(library); }
                if (GUILayout.Button("Preview " + id) && entry.clip != null) Preview(entry.clip);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Save subtitle edits")) AssetDatabase.SaveAssets();
        }
        static void Preview(AudioClip clip)
        {
            var type = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            type?.GetMethod("StopAllPreviewClips", flags)?.Invoke(null, null);
            if (clip != null) type?.GetMethod("PlayPreviewClip", flags, null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null)?.Invoke(null, new object[] { clip, 0, false });
        }
    }
}
