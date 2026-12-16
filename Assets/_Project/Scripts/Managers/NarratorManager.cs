using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class NarratorManager : MonoBehaviour
    {
        public GameManager game;
        public GameHUDController hud;
        public NarratorVoiceLibrary library;
        public AudioSource source;
        public float minimumSubtitleSeconds = 3, maximumSubtitleSeconds = 9;
        public string CurrentEvent => current?.eventId ?? "";
        public string CurrentSubtitle => current != null && current.subtitleVerified ? System.Text.RegularExpressions.Regex.Replace(current.subtitle ?? "", @"\[[^\]]*\]", "").Trim() : "";
        public bool IsSpeaking => current != null;
        public NarratorEntry CurrentEntry => current;
        public float PlaybackSeconds => current == null ? 0 : current.clip != null && source != null ? source.timeSamples / (float)current.clip.frequency : Mathf.Max(0, currentDuration - remaining);
        public float CurrentDuration => currentDuration;
        public int QueuedCount => queue.Count;
        public event Action<string> Started;
        public event Action<string> Completed;
        List<NarratorEntry> queue = new List<NarratorEntry>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, float> queuedAt = new Dictionary<string, float>();
        readonly Dictionary<string, int> resumeSamples = new Dictionary<string, int>();
        NarratorEntry current;
        float remaining;
        float currentDuration;
        float lastWrong = -1000;
        string lastWrongId;
        bool observedPlayback;
        public float wrongReactionCooldown = 25;
        void Start() { game.NarrationRequested += RequestEvent; game.StateChanged += StateChanged; GameSettings.Changed += RefreshSubtitle; if (game.State == GameState.Introduction) { Request("INTRO_01"); Request("INTRO_02"); } }
        void OnDestroy() { if (source != null) source.Stop(); queue.Clear(); lastPlayed.Clear(); queuedAt.Clear(); resumeSamples.Clear(); if (game != null) { game.NarrationRequested -= RequestEvent; game.StateChanged -= StateChanged; } GameSettings.Changed -= RefreshSubtitle; }
        void RequestEvent(string id) { if (id == "WRONG") RequestWrongReaction(); else Request(id); }
        public bool RequestWrongReaction()
        {
            if (Time.unscaledTime - lastWrong < wrongReactionCooldown) return false;
            var ids = new[] { "WRONG_01", "WRONG_02", "WRONG_03" }.Where(id => id != lastWrongId).ToArray();
            return Request(ids[UnityEngine.Random.Range(0, ids.Length)]);
        }
        void RefreshSubtitle() { if (hud != null) hud.SetSubtitle(GameSettings.Current.subtitles ? CurrentSubtitle : ""); }
        bool Has(NarratorCondition value, NarratorCondition bit) => (value & bit) != 0;
        public bool ConditionsMatch(NarratorEntry entry)
        {
            string id = entry.eventId;
            if (id == "VICTORY_01") return game.State == GameState.Escaping || game.State == GameState.Victory;
            if (id == "GAMEOVER_01") return game.State == GameState.GameOver;
            if (id.StartsWith("INTRO_")) return game.State == GameState.Introduction;
            if (!game.WorldInputAllowed && !game.PuzzleInputAllowed) return false;
            if (id == "ALL_PUZZLES_SOLVED" && !game.AllPuzzlesSolved) return false;
            if (id.StartsWith("SOLVED_")) { if (!int.TryParse(id.Substring(7), out int number) || number < 1 || number > 5 || !game.session.progress.IsSolved(GameManager.PuzzleIds[number - 1])) return false; }
            if (id == "PADLOCK_UNLOCKED") { var padlock = FindAnyObjectByType<FinalPadlockPuzzle>(); if (padlock == null || !padlock.IsUnlocked) return false; }
            if (id == "PADLOCK_WRONG") { var padlock = FindAnyObjectByType<FinalPadlockPuzzle>(); if (padlock != null && padlock.IsUnlocked) return false; }
            if (id.StartsWith("HINT_")) { var hints = GetComponent<ContextualHintDirector>(); if (hints != null && !hints.IsRelevant(id)) return false; }
            if (id.StartsWith("IDLE_")) { var hints = GetComponent<ContextualHintDirector>(); if (hints != null && !hints.IsIdleEligible) return false; }
            if (id.StartsWith("TIME_"))
            {
                float t = game.timer.Remaining;
                if (t <= 0 || (id == "TIME_05MIN" && (t > 300 || t <= 120)) || (id == "TIME_02MIN" && (t > 120 || t <= 60)) || (id == "TIME_01MIN" && (t > 60 || t <= 30)) || (id == "TIME_30SEC" && (t > 30 || t <= 10)) || (id == "TIME_10SEC" && t > 10)) return false;
            }
            var c = entry.conditions; var inventory = game.session.inventory; var frozen = FindAnyObjectByType<FrozenTimePuzzle>();
            return !(Has(c, NarratorCondition.UnsolvedPuzzle) && game.session.progress.IsSolved(entry.puzzleId)) && !(Has(c, NarratorCondition.MissingKey) && inventory.HasKey) && !(Has(c, NarratorCondition.HasKey) && !inventory.HasKey)
                && !(Has(c, NarratorCondition.MissingMagnifier) && inventory.Contains(FrozenTimePuzzle.MagnifierId)) && !(Has(c, NarratorCondition.HasMagnifier) && !inventory.Contains(FrozenTimePuzzle.MagnifierId))
                && !(Has(c, NarratorCondition.MissingFragments) && inventory.FragmentCount == 3) && !(Has(c, NarratorCondition.AllFragments) && inventory.FragmentCount != 3)
                && !(Has(c, NarratorCondition.ClueUnread) && frozen != null && frozen.ClueRead) && !(Has(c, NarratorCondition.ClueRead) && (frozen == null || !frozen.ClueRead));
        }
        public bool Request(string id)
        {
            var entry = library?.entries.FirstOrDefault(e => e.eventId == id);
            if (entry == null || !ConditionsMatch(entry) || CurrentEvent == id || queue.Any(e => e.eventId == id)) return false;
            if (lastPlayed.TryGetValue(id, out float last) && (entry.once || Time.unscaledTime - last < entry.cooldown)) return false;
            if (id.StartsWith("WRONG_") && (Time.unscaledTime - lastWrong < wrongReactionCooldown || id == lastWrongId)) return false;
            if (id.StartsWith("TIME_")) queue.RemoveAll(e => e.eventId.StartsWith("TIME_") && e.priority < entry.priority);
            bool essential = CurrentEvent.StartsWith("SOLVED_") || CurrentEvent.StartsWith("INTRO_") || CurrentEvent == "ALL_PUZZLES_SOLVED";
            bool critical = id == "TIME_01MIN" || id == "TIME_30SEC" || id == "TIME_10SEC";
            bool mechanical = id.StartsWith("PADLOCK_");
            bool unlockSupersedesRejection = id == "PADLOCK_UNLOCKED" && CurrentEvent == "PADLOCK_WRONG";
            if (id == "PADLOCK_UNLOCKED") queue.RemoveAll(e => e.eventId == "PADLOCK_WRONG");
            if (current != null && (entry.priority > current.priority || unlockSupersedesRejection) && (!essential || critical || mechanical || id == "GAMEOVER_01" || id == "VICTORY_01"))
            {
                if (essential && (critical || mechanical) && current.clip != null && source != null) { resumeSamples[current.eventId] = source.timeSamples; queue.Add(current); }
                StopCurrent();
            }
            if (queue.Count >= 20) return false;
            queuedAt[id] = Time.unscaledTime;
            queue.Add(entry); queue = queue.OrderByDescending(e => e.priority).ToList();
            Next(); return true;
        }
        void StopCurrent() { if (source != null) source.Stop(); current = null; remaining = 0; hud?.SetSubtitle(""); }
        void Next()
        {
            if (current != null || game.State == GameState.Paused) return;
            while (queue.Count > 0)
            {
                int index = queue.FindIndex(e => e.eventId != "ALL_PUZZLES_SOLVED" || !queue.Any(other => other.eventId.StartsWith("SOLVED_")));
                if (index < 0) return;
                var entry = queue[index]; queue.RemoveAt(index);
                bool continuing = resumeSamples.TryGetValue(entry.eventId, out int sample);
                if (!ConditionsMatch(entry) || !continuing && entry.maximumQueueAge > 0 && queuedAt.TryGetValue(entry.eventId, out float queued) && Time.unscaledTime - queued > entry.maximumQueueAge) { resumeSamples.Remove(entry.eventId); continue; }
                current = entry; if (!continuing) lastPlayed[entry.eventId] = Time.unscaledTime;
                if (entry.eventId.StartsWith("WRONG_")) { lastWrong = Time.unscaledTime; lastWrongId = entry.eventId; }
                observedPlayback = false;
                remaining = entry.clip != null ? entry.clip.length : Mathf.Clamp((entry.subtitle ?? "").Length / 13f, minimumSubtitleSeconds, maximumSubtitleSeconds);
                currentDuration = remaining;
                if (source != null) { source.Stop(); source.clip = entry.clip; source.loop = false; source.playOnAwake = false; source.spatialBlend = 0; if (entry.clip != null) { source.Play(); if (continuing) source.timeSamples = Mathf.Clamp(sample, 0, entry.clip.samples - 1); } }
                resumeSamples.Remove(entry.eventId);
                RefreshSubtitle(); if (!continuing) { if (entry.eventId.StartsWith("HINT_")) game.RecordHint(); Started?.Invoke(entry.eventId); } return;
            }
        }
        void Update() => Tick(Time.unscaledDeltaTime);
        public void Tick(float seconds)
        {
            if (game.State == GameState.Paused) return; if (current == null) { Next(); return; }
            if (current.clip != null && source != null)
            {
                if (source.isPlaying) { observedPlayback = true; return; }
                // Only an observed end of native audio playback can finish a recorded line.
                if (!observedPlayback) return;
            }
            else { remaining -= Mathf.Max(0, seconds); if (remaining > 0) return; }
            string ended = current.eventId; StopCurrent();
            Completed?.Invoke(ended);
            if (ended == "INTRO_02" && game.State == GameState.Introduction) game.FinishIntroduction(); Next();
        }
        void StateChanged(GameState state)
        {
            if (state == GameState.Paused) { source?.Pause(); return; } source?.UnPause();
            if (state == GameState.Playing) { queue.RemoveAll(e => e.eventId.StartsWith("INTRO_")); if (CurrentEvent.StartsWith("INTRO_")) StopCurrent(); }
            if (game.IsTerminal || state == GameState.Escaping)
            {
                string ending = state == GameState.GameOver ? "GAMEOVER_01" : "VICTORY_01";
                queue.RemoveAll(e => e.eventId != ending); if (CurrentEvent != ending) StopCurrent();
            }
        }
    }
}
