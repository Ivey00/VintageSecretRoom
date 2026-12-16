#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class KeeperDialoguePlayChecks : MonoBehaviour
    {
        public static string Status = "Not started";
        readonly List<object> checks = new List<object>();
        GameManager game; NarratorManager narrator; KeeperDialoguePresenter view;
        NarratorEntry edited; string oldText; bool oldVerified;
        public static void Run()
        {
            if (!Application.isPlaying || Object.FindAnyObjectByType<GameManager>().State != GameState.MainMenu) throw new InvalidOperationException("Fresh Play-mode Main Menu required.");
            if (Object.FindAnyObjectByType<KeeperDialoguePlayChecks>() != null) throw new InvalidOperationException("Fixture already running.");
            new GameObject("KeeperDialoguePlayChecks_TEMP").AddComponent<KeeperDialoguePlayChecks>().StartCoroutine("Sequence");
        }
        void Check(string name, bool passed, object detail = null) { checks.Add(new { name, passed, detail }); Write(); }
        void Write() { Directory.CreateDirectory("Captures/KeeperSubtitleResume"); File.WriteAllText("Captures/KeeperSubtitleResume/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { status = Status, checks, note = "Original supplied scripts exercise UI timing. Any test edits are restored; original recordings are unchanged." }, Newtonsoft.Json.Formatting.Indented)); }
        void RestoreText() { if (edited != null) { edited.subtitle = oldText; edited.subtitleVerified = oldVerified; edited = null; } }
        void OnDestroy() => RestoreText();
        IEnumerator UntilQuiet(float timeout = 15)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (narrator.IsSpeaking && Time.realtimeSinceStartup < end) yield return null;
        }
        IEnumerator Transition() { float end = Time.realtimeSinceStartup + 5; while (game.session.IsTransitioning && Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Sequence()
        {
            Status = "Running"; Application.runInBackground = true;
            game = Object.FindAnyObjectByType<GameManager>(); narrator = Object.FindAnyObjectByType<NarratorManager>(); view = Object.FindAnyObjectByType<KeeperDialoguePresenter>();
            yield return null;
            Check("One presenter replaces old subtitle panel", Object.FindObjectsByType<KeeperDialoguePresenter>().Length == 1 && game.session.ui.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Keeper cinematic dialogue") == 1 && !game.session.ui.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Narrator subtitle reserved area"));
            Check("Existing four canvas layers and one active camera", game.session.ui.GetComponentsInChildren<Canvas>(true).Length == 4 && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1);
            Check("Portrait is serialized and bounded for integrated GPU", view.portrait != null && view.portrait.texture.width <= 512 && view.PortraitImage.sprite == view.portrait);
            Check("Dialogue does not intercept pointer input", !view.Panel.GetComponent<CanvasGroup>().blocksRaycasts && !view.Panel.GetComponent<CanvasGroup>().interactable && view.Panel.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget) && view.Panel.GetComponent<GraphicRaycaster>() == null);
            game.BeginIntroduction(); yield return new WaitForSecondsRealtime(.4f);
            Check("Portrait fades in with actual original recording", view.IsVisible && view.Opacity > .9f && narrator.CurrentEvent == "INTRO_01" && narrator.source.isPlaying);
            Check("Original personalized introduction loads its first readable segment", narrator.CurrentEntry.subtitleVerified && narrator.CurrentEntry.subtitle.Contains("Firdaous Bakkali") && view.DialogueText.text == "Ah... you're finally awake." && view.SegmentCount == 6);
            Check("Introduction retains intentional movement and timer lock", !game.session.player.ControlsEnabled && !game.timer.Running);
            game.FinishIntroduction(); yield return new WaitForSecondsRealtime(view.completedHoldSeconds + view.fadeOutSeconds + .2f);
            Check("Skip stops voice and interface fades out", !narrator.IsSpeaking && !narrator.source.isPlaying && !view.IsVisible && !view.Panel.gameObject.activeSelf);
            string diagnostic = narrator.library.entries.Single(e => e.eventId == "WRONG_01").subtitle;
            view.Preview(diagnostic, 3); yield return new WaitForSecondsRealtime(.15f); int early = view.VisibleCharacters;
            yield return new WaitForSecondsRealtime(.9f); int middle = view.VisibleCharacters;
            Check("Reusable typewriter reveals progressively", middle > early && middle < view.DialogueText.textInfo.characterCount, new { early, middle });
            yield return new WaitForSecondsRealtime(3.4f);
            Check("Preview holds briefly then hides", !view.IsVisible);
            edited = narrator.library.entries.Single(e => e.eventId == "WRONG_01"); oldText = edited.subtitle; oldVerified = edited.subtitleVerified;
            try
            {
                edited.subtitle = diagnostic; edited.subtitleVerified = true;
                Check("Original voice event starts without overlapping narrator", narrator.Request("WRONG_01") && narrator.source.clip == edited.clip);
                yield return new WaitForSecondsRealtime(1);
                Check("Typing uses native audio clock and strips emotion tags", narrator.PlaybackSeconds > .5f && view.VisibleCharacters > 0 && view.VisibleCharacters < view.DialogueText.textInfo.characterCount && !view.DialogueText.text.Contains("[whispers]"));
                Check("Exploration stays enabled during ordinary dialogue", game.WorldInputAllowed && game.session.player.ControlsEnabled);
                game.Pause(); int count = view.VisibleCharacters, sample = narrator.source.timeSamples;
                yield return new WaitForSecondsRealtime(.4f);
                Check("Pause freezes text and actual audio samples", view.VisibleCharacters == count && Math.Abs(narrator.source.timeSamples - sample) <= 1024 && !narrator.source.isPlaying, new { beforeCharacters = count, afterCharacters = view.VisibleCharacters, sampleDifference = narrator.source.timeSamples - sample });
                game.Resume(); yield return new WaitForSecondsRealtime(.25f);
                Check("Resume continues text and same voice position", narrator.source.isPlaying && narrator.source.timeSamples > sample && view.VisibleCharacters >= count && narrator.CurrentEvent == "WRONG_01");
                var watch = Object.FindAnyObjectByType<FrozenTimePuzzle>().watch; watch.Interact(game.session); yield return Transition(); yield return null;
                Check("Puzzle switches to reserved compact dialogue layout", view.Panel.rect.height == 112 && view.ReservedTop <= 128 && game.PuzzleInputAllowed);
                var button = game.session.ui.GetComponentsInChildren<Button>().First(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Confirm the time"));
                var rect = button.GetComponent<RectTransform>(); var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
                Check("Puzzle confirmation button remains raycastable", hits.Any(h => h.gameObject.GetComponentInParent<Button>() == button));
                yield return UntilQuiet();
                Check("Completed text stays fully visible for the hold", view.IsVisible && view.VisibleCharacters == view.DialogueText.textInfo.characterCount);
                yield return new WaitForSecondsRealtime(view.completedHoldSeconds + view.fadeOutSeconds + .2f);
                Check("Panel and portrait disappear after real playback", !view.IsVisible && !view.Panel.gameObject.activeSelf);
                game.session.Close(); yield return Transition();
            }
            finally { RestoreText(); }
            string longText = string.Join(" ", Enumerable.Repeat(diagnostic, 30));
            view.Preview(longText, 4); yield return new WaitForSecondsRealtime(1);
            Check("Long dialogue uses readable sentence segments", view.SegmentCount > 1, view.SegmentCount);
            yield return new WaitForSecondsRealtime(2.2f);
            Check("Typewriter advances sentence segments without truncation", view.CurrentSegment > 1, view.CurrentSegment);
            yield return new WaitForSecondsRealtime(2);
            var writer = new AudioTimedTypewriter(); var data = new NarratorEntry { revealCues = new[] { new NarratorRevealCue { audioSeconds = 1, visibleCharacters = 3 }, new NarratorRevealCue { audioSeconds = 2, visibleCharacters = 10 } } };
            writer.Prepare(view.DialogueText, "Time is up", 3, data); writer.Seek(.9f); int beforeAnchor = writer.VisibleCharacters; writer.Seek(1);
            Check("Optional explicit audio timing anchors are respected", beforeAnchor < 3 && writer.VisibleCharacters == 3); writer.Seek(2); Check("Explicit timing reaches final configured character", writer.VisibleCharacters == 10);
            Check("Emotion-tag cleaner retains real text", AudioTimedTypewriter.Clean("[sarcastic] Time is up [chuckles]") == "Time is up");
            writer.Prepare(view.DialogueText, "A, B", 4, null); writer.Seek(1.55f); int comma = writer.VisibleCharacters; writer.Seek(2.3f);
            Check("Natural pause follows the displayed comma", comma == 2 && writer.VisibleCharacters == 2);
            Check("Hint event preserves ordinary movement", narrator.Request("HINT_01_A") && game.session.player.ControlsEnabled);
            yield return new WaitForSecondsRealtime(.2f); game.timer.Penalize(game.timer.Remaining - 9); game.CheckCountdownWarnings();
            Check("Critical warning preempts hint with same portrait interface", narrator.CurrentEvent == "TIME_10SEC" && view.IsVisible && narrator.source.clip.name == "TIME_10SEC");
            game.ReportIncorrect("final-padlock", true); yield return new WaitForSecondsRealtime(.35f);
            Check("Game Over is exclusive and uses compact portrait narration", game.State == GameState.GameOver && narrator.CurrentEvent == "GAMEOVER_01" && view.IsVisible && view.Panel.rect.height == 112 && !game.session.player.ControlsEnabled && narrator.QueuedCount == 0);
            Check("Never more than one narrator voice source", Object.FindObjectsByType<AudioSource>().Count(s => s.outputAudioMixerGroup != null && s.outputAudioMixerGroup.name == "Narrator" && s.isPlaying) <= 1);
            yield return UntilQuiet(); yield return new WaitForSecondsRealtime(view.completedHoldSeconds + view.fadeOutSeconds + .2f);
            Check("End narration also fades away cleanly", !view.IsVisible);
            Status = "Complete"; Write();
        }
    }
}
#endif
