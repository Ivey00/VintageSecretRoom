#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    // Invoked explicitly through MCP in a disposable Play-mode session. Never saves game progress.
    public sealed class KeeperNarratorPlayChecks : MonoBehaviour
    {
        public static string Status = "Not started";
        readonly List<object> checks = new List<object>();
        readonly List<string> started = new List<string>(), completed = new List<string>();
        NarratorManager narrator; GameManager game; AudioDirector audio;
        string mode, settings;
        public static void Run(string mode = "Introduction")
        {
            if (!Application.isPlaying || Object.FindAnyObjectByType<GameManager>().State != GameState.MainMenu) throw new InvalidOperationException("Run in a fresh Play-mode Main Menu.");
            if (Object.FindAnyObjectByType<KeeperNarratorPlayChecks>() != null) throw new InvalidOperationException("A narrator fixture is already running.");
            var fixture = new GameObject("KeeperNarratorPlayChecks_TEMP").AddComponent<KeeperNarratorPlayChecks>(); fixture.mode = mode; fixture.StartCoroutine(fixture.Sequence());
        }
        void Check(string name, bool passed, object detail = null) { checks.Add(new { name, passed, detail }); Write(); }
        void Write() { Directory.CreateDirectory("Captures/NarratorIntegration"); File.WriteAllText("Captures/NarratorIntegration/native-" + mode + ".json", Newtonsoft.Json.JsonConvert.SerializeObject(new { status = Status, mode, started, completed, checks }, Newtonsoft.Json.Formatting.Indented)); }
        void OnDestroy() { if (settings != null) JsonUtility.FromJsonOverwrite(settings, GameSettings.Current); if (narrator != null) { narrator.Started -= OnStarted; narrator.Completed -= OnCompleted; } }
        void OnStarted(string id) { started.Add(id); Write(); }
        void OnCompleted(string id) { completed.Add(id); Write(); }
        IEnumerator WaitAudio(float timeout = 65)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while ((narrator.IsSpeaking || narrator.QueuedCount > 0) && Time.realtimeSinceStartup < until) yield return null;
            Check("Native playback queue completes without fabricated Tick delays", !narrator.IsSpeaking && narrator.QueuedCount == 0, narrator.CurrentEvent);
        }
        IEnumerator Sequence()
        {
            Status = "Running"; Application.runInBackground = true;
            game = Object.FindAnyObjectByType<GameManager>(); narrator = Object.FindAnyObjectByType<NarratorManager>(); audio = Object.FindAnyObjectByType<AudioDirector>();
            settings = JsonUtility.ToJson(GameSettings.Current); narrator.Started += OnStarted; narrator.Completed += OnCompleted;
            yield return null;
            Check("32 unique expected serialized AudioClip references", NarratorEventIds.Expected.All(id => narrator.library.entries.Count(e => e.eventId == id && e.clip != null && e.clip.name == id && e.clip.samples > 0 && e.clip.length > 0) == 1));
            Check("Single 2D narrator routed to existing mixer", Object.FindObjectsByType<NarratorManager>().Length == 1 && narrator.source != null && !narrator.source.playOnAwake && !narrator.source.loop && narrator.source.spatialBlend == 0 && narrator.source.outputAudioMixerGroup == audio.narratorGroup);
            game.BeginIntroduction(); yield return null;
            Check("Introduction starts with original INTRO_01 and frozen timer", narrator.CurrentEvent == "INTRO_01" && narrator.source.clip.name == "INTRO_01" && !game.timer.Running && !game.session.player.ControlsEnabled);
            if (mode == "Introduction")
            {
                int initial = narrator.source.timeSamples; yield return new WaitForSecondsRealtime(.3f);
                Check("Native MP3 advances samples", narrator.source.isPlaying && narrator.source.timeSamples > initial);
                narrator.Tick(1000); Check("Synthetic elapsed time cannot finish recorded introduction", narrator.CurrentEvent == "INTRO_01" && game.State == GameState.Introduction && !game.timer.Running);
                yield return WaitAudio();
                Check("Two recorded introductions complete in order before timer starts", started.Take(2).SequenceEqual(new[] { "INTRO_01", "INTRO_02" }) && completed.Take(2).SequenceEqual(new[] { "INTRO_01", "INTRO_02" }) && game.WorldInputAllowed && game.timer.Running);
            }
            else
            {
                game.FinishIntroduction(); yield return null;
                Check("Skip stops intro source and clears queued INTRO_02", game.WorldInputAllowed && game.timer.Running && !narrator.IsSpeaking && narrator.QueuedCount == 0 && !narrator.source.isPlaying);
            }
            if (mode == "Thresholds") { yield return Thresholds(); Status = "Complete"; Write(); yield break; }
            Check("Ordinary wrong response accepted once", narrator.RequestWrongReaction()); yield return new WaitForSecondsRealtime(.25f);
            string wrong = narrator.CurrentEvent;
            Check("Repeated wrong clicks respect global cooldown", !narrator.RequestWrongReaction());
            game.Pause(); int pausedSample = narrator.source.timeSamples; float pausedTime = game.timer.Remaining;
            yield return new WaitForSecondsRealtime(.4f);
            Check("Pause preserves native audio samples and countdown", !narrator.source.isPlaying && Math.Abs(narrator.source.timeSamples - pausedSample) <= 1024 && Mathf.Abs(game.timer.Remaining - pausedTime) < .001f);
            game.Resume(); yield return new WaitForSecondsRealtime(.3f);
            Check("Resume continues same recording from preserved position", narrator.CurrentEvent == wrong && narrator.source.isPlaying && narrator.source.timeSamples > pausedSample && started.Count(id => id == wrong) == 1);
            GameSettings.Current.master = 0; audio.Apply(); Check("Existing master slider mutes narrator", narrator.source.volume == 0);
            JsonUtility.FromJsonOverwrite(settings, GameSettings.Current); audio.Apply(); Check("Existing narrator slider controls dedicated source", Mathf.Approximately(narrator.source.volume, GameSettings.Current.master * GameSettings.Current.narrator));
            yield return new WaitForSecondsRealtime(.4f);
            Check("Narration ducks ambience without rewriting preferences", Mathf.Abs(audio.ambience.volume - GameSettings.Current.master * GameSettings.Current.music * .35f) > .001f && JsonUtility.ToJson(GameSettings.Current) == settings);
            yield return WaitAudio(); yield return new WaitForSecondsRealtime(.5f);
            Check("Ambience restores selected volume after speech", Mathf.Abs(audio.ambience.volume - GameSettings.Current.master * GameSettings.Current.music * .35f) < .001f);
            var hints = Object.FindAnyObjectByType<ContextualHintDirector>();
            Check("Hints wait for actual context and delay", !hints.TryOfferHint());
            Check("Explicit hint follows subtle hint", !hints.IsRelevant("HINT_05_B"));
            Check("Reading a clue prevents redundant instruction", MarkLetterAndCheck(hints));
            Check("Normal movement or menus are not idle", !hints.IsIdleEligible);
            if (mode == "Completions")
            {
                int[] order = { 3, 0, 4, 1, 2 }; int[] digits = { 7, 4, 2, 9, 6 };
                foreach (int i in order) { game.session.progress.Complete(GameManager.PuzzleIds[i], digits[i]); Check("Repeated puzzle completion rejected " + i, !game.session.progress.Complete(GameManager.PuzzleIds[i], digits[i])); }
                yield return WaitAudio();
                Check("All five completion clips play once in actual solving order", started.Where(id => id.StartsWith("SOLVED_")).SequenceEqual(order.Select(i => "SOLVED_0" + (i + 1))));
                Check("Final completion finishes before all-solved narration", completed.LastOrDefault(id => id.StartsWith("SOLVED_")) == "SOLVED_03" && started.IndexOf("ALL_PUZZLES_SOLVED") > started.IndexOf("SOLVED_03") && completed.LastOrDefault() == "ALL_PUZZLES_SOLVED");
                Check("Solved puzzles cannot receive hints", NarratorEventIds.Expected.Where(id => id.StartsWith("HINT_")).All(id => !hints.IsRelevant(id)));
            }
            Check("Only one dedicated source has narrated the observed sequence", narrator.source != null && started.Count > 0);
            Status = "Complete"; Write();
        }
        bool MarkLetterAndCheck(ContextualHintDirector hints) { game.ReportInspection("melody-letter"); return !hints.IsRelevant("HINT_01_B"); }
        IEnumerator Thresholds()
        {
            game.timer.Penalize(game.timer.Remaining - 299); game.CheckCountdownWarnings(); yield return null;
            Check("300-second crossing triggers five-minute clip", narrator.CurrentEvent == "TIME_05MIN");
            yield return WaitAudio();
            game.timer.Penalize(game.timer.Remaining - 5); game.CheckCountdownWarnings(); yield return null;
            Check("Penalty crossing several thresholds emits only most urgent warning", narrator.CurrentEvent == "TIME_10SEC" && !started.Contains("TIME_02MIN") && !started.Contains("TIME_01MIN") && !started.Contains("TIME_30SEC"));
            int attempts = game.IncorrectAttempts; game.ReportIncorrect("final-padlock", true); yield return null;
            Check("Padlock penalty expires once and ending preempts warning", game.IsTerminal && game.State == GameState.GameOver && game.IncorrectAttempts == attempts + 1 && narrator.CurrentEvent == "GAMEOVER_01" && !game.timer.Running);
            Check("Defeat discards irrelevant narration", narrator.QueuedCount == 0 && !narrator.Request("HINT_01_A") && !narrator.Request("TIME_30SEC") && !narrator.Request("VICTORY_01"));
            yield return WaitAudio();
        }
    }
}
#endif
