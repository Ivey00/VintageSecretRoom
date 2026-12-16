using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace VintageSecretRoom.Editor
{
    // Authoritative user-supplied ElevenLabs scripts. No speech recognition or audio rewriting.
    public static class KeeperSubtitleRegistration
    {
        public const string SourcePath = "Assets/_Project/UI/Narrator/OriginalDialogueScripts.json";
        public static JObject Source => JObject.Parse(File.ReadAllText(SourcePath));
        public static string Original(string id) => (string)Source["entries"].Single(e => (string)e["eventId"] == id)["subtitle"];

        [MenuItem("Tools/Vintage Secret Room/Register Original Keeper Subtitles")]
        public static void Register()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || new DirectoryInfo(Application.dataPath).Parent.Name != "VintageSecretRoom")
                throw new InvalidOperationException("VintageSecretRoom in compiled Edit mode required.");
            var source = Source["entries"].ToArray();
            var library = KeeperNarratorSetup.Library;
            if (source.Length != 32 || source.Select(e => (string)e["eventId"]).Distinct().Count() != 32 || library == null)
                throw new InvalidOperationException("Exactly 32 unique original scripts and the existing library required.");
            foreach (var id in NarratorEventIds.Expected)
            {
                var e = library.entries.Single(x => x.eventId == id);
                if (e.clip == null || Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(e.clip)) != id || string.IsNullOrWhiteSpace(Original(id)))
                    throw new InvalidOperationException("Missing or mismatched original recording/script: " + id);
            }
            Undo.RecordObject(library, "Associate 32 original Keeper scripts");
            // Two obsolete, unrecorded draft-only hints are not used by any gameplay event.
            library.entries = library.entries.Where(e => NarratorEventIds.Expected.Contains(e.eventId)).ToArray();
            foreach (var e in library.entries) { e.subtitle = Original(e.eventId); e.subtitleVerified = true; }
            EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
        }

        public static object Validate(NarratorVoiceLibrary library = null)
        {
            if (library == null) library = KeeperNarratorSetup.Library;
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { KeeperNarratorSetup.Folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => Path.GetExtension(p).Equals(".mp3", StringComparison.OrdinalIgnoreCase)).ToArray();
            var rows = NarratorEventIds.Expected.Select(id => {
                var matching = library.entries.Where(e => e.eventId == id).ToArray(); var e = matching.FirstOrDefault();
                string path = e == null || e.clip == null ? "" : AssetDatabase.GetAssetPath(e.clip);
                return new { eventId = id, matches = matching.Length, audioPath = path, duration = e == null || e.clip == null ? 0 : e.clip.length,
                    subtitle = e == null ? "" : e.subtitle, verified = e != null && e.subtitleVerified,
                    passed = matching.Length == 1 && e.clip != null && e.clip.samples > 0 && clips.Count(p => Path.GetFileNameWithoutExtension(p) == id) == 1 && Path.GetFileNameWithoutExtension(path) == id && e.subtitleVerified && e.subtitle == Original(id) && !e.subtitle.Contains("[") && (id == "INTRO_01" || !e.subtitle.Contains("Firdaous Bakkali")) };
            }).ToArray();
            return new { discoveredMp3 = clips.Length, entries = library.entries.Length, allPassed = rows.All(r => r.passed) && library.entries.Length == 32, rows };
        }
    }
}
