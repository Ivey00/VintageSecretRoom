#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    // Presentation audition bypasses event eligibility only. Separate regressions test real event routing.
    public sealed class KeeperSubtitlePlayChecks : MonoBehaviour
    {
        public static string Status = "Not started";
        readonly List<object> checks = new List<object>();
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        NarratorManager narrator; GameManager game; KeeperDialoguePresenter view;
        void Check(string name, bool passed, object detail = null) { checks.Add(new { name, passed, detail }); Write(); }
        void Write() { Directory.CreateDirectory("Captures/KeeperSubtitleResume"); File.WriteAllText("Captures/KeeperSubtitleResume/native-32-dialogues.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { status = Status, note = "32 original clips played natively in a presentation audition; event eligibility bypassed only here. Native introductions and event regressions are tested separately. No subtitle replacement, no ASR.", checks }, Newtonsoft.Json.Formatting.Indented)); }
        public static void Run()
        {
            if (!Application.isPlaying || Object.FindAnyObjectByType<GameManager>().State != GameState.MainMenu) throw new InvalidOperationException("Fresh Play-mode Main Menu required.");
            new GameObject("KeeperSubtitlePlayChecks_TEMP").AddComponent<KeeperSubtitlePlayChecks>().StartCoroutine("Sequence");
        }
        IEnumerator Sequence()
        {
            Status = "Running"; Application.runInBackground = true;
            game = Object.FindAnyObjectByType<GameManager>(); narrator = Object.FindAnyObjectByType<NarratorManager>(); view = Object.FindAnyObjectByType<KeeperDialoguePresenter>();
            game.BeginIntroduction(); game.FinishIntroduction(); yield return new WaitForSecondsRealtime(1.2f);
            var originals = JObject.Parse(File.ReadAllText("Assets/_Project/UI/Narrator/OriginalDialogueScripts.json"))["entries"];
            foreach (string id in NarratorEventIds.Expected)
            {
                var entry = narrator.library.entries.Single(e => e.eventId == id);
                narrator.GetType().GetMethod("StopCurrent", Flags).Invoke(narrator, null);
                narrator.GetType().GetField("current", Flags).SetValue(narrator, entry);
                narrator.GetType().GetField("currentDuration", Flags).SetValue(narrator, entry.clip.length);
                narrator.GetType().GetField("observedPlayback", Flags).SetValue(narrator, false);
                narrator.source.clip = entry.clip; narrator.source.Play(); narrator.hud.SetSubtitle(entry.subtitle);
                yield return new WaitForSecondsRealtime(.35f);
                int early = view.VisibleCharacters;
                bool native = narrator.source.isPlaying && narrator.source.clip.name == id && narrator.PlaybackSeconds > 0;
                bool identity = entry.subtitle == (string)originals.Single(e => (string)e["eventId"] == id)["subtitle"] && entry.subtitleVerified;
                bool speaker = view.Panel.GetComponentsInChildren<TMPro.TMP_Text>().Single(t => t.name == "Keeper speaker").text == "THE KEEPER";
                narrator.source.timeSamples = Mathf.RoundToInt(entry.clip.samples * .45f);
                yield return new WaitForSecondsRealtime(.12f);
                bool progressing = view.VisibleCharacters > early || view.CurrentSegment > 1;
                bool content = entry.subtitle.Contains(view.DialogueText.text) && !view.DialogueText.text.Contains("[") && !view.DialogueText.text.Contains("THE KEEPER");
                if (id != "INTRO_01") content &= !view.DialogueText.text.Contains("Firdaous Bakkali");
                int segments = view.SegmentCount;
                narrator.source.timeSamples = Mathf.Min(entry.clip.samples - 4096, Mathf.RoundToInt(entry.clip.samples * .98f));
                yield return new WaitForSecondsRealtime(.08f);
                bool final;
                // Leave the native source to finish from its actual final samples.
                float until = Time.realtimeSinceStartup + 2;
                while (narrator.IsSpeaking && Time.realtimeSinceStartup < until) yield return null;
                bool finished = !narrator.IsSpeaking && view.IsVisible;
                final = view.VisibleCharacters == view.DialogueText.textInfo.characterCount && view.CurrentSegment == view.SegmentCount;
                Check(id + " original AudioClip + exact subtitle + animated display", native && identity && speaker && content && progressing && final && finished,
                    new { native, identity, speaker, content, progressing, final, finished, segments, duration = entry.clip.length, clip = entry.clip.name, subtitle = entry.subtitle });
                yield return new WaitForSecondsRealtime(1.15f);
            }
            Check("End of audition hides portrait and panel", !view.IsVisible && !view.Panel.gameObject.activeSelf);
            Check("Original library has exactly 32 verified and unique entries", narrator.library.entries.Length == 32 && narrator.library.entries.All(e => e.subtitleVerified) && narrator.library.entries.Select(e => e.eventId).Distinct().Count() == 32);
            Check("One manager, presenter, camera and narrator source", Object.FindObjectsByType<NarratorManager>().Length == 1 && Object.FindObjectsByType<KeeperDialoguePresenter>().Length == 1 && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1 && Object.FindObjectsByType<AudioSource>().Count(s => s.outputAudioMixerGroup != null && s.outputAudioMixerGroup.name == "Narrator") == 1);
            Status = "Complete"; Write();
        }
    }
}
#endif
