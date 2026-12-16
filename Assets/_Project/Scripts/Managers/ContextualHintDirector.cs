using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class ContextualHintDirector : MonoBehaviour
    {
        public GameManager game;
        public NarratorManager narrator;
        [Min(45)] public float inactivityDelay = 90;
        [Min(60)] public float secondHintDelay = 75;
        [Min(45)] public float globalHintCooldown = 45;
        [Min(120)] public float idleDelay = 180, idleCooldown = 120;
        readonly HashSet<string> delivered = new HashSet<string>();
        readonly HashSet<string> inspected = new HashSet<string>();
        readonly HashSet<string> encountered = new HashSet<string>();
        float clock, lastProgress, lastHint = -1000, lastActivity, lastIdle = -1000;
        Vector3 position;
        Quaternion rotation;
        PlayerInteractor interactor;
        string lastContext;
        public bool IsIdleEligible => game.WorldInputAllowed && !game.session.IsModal && !narrator.IsSpeaking && clock - lastProgress >= idleDelay && clock - lastActivity >= idleDelay && clock - lastIdle >= idleCooldown;
        void Start()
        {
            interactor = FindAnyObjectByType<PlayerInteractor>(); position = game.session.player.transform.position; rotation = game.session.player.view.transform.rotation;
            game.MeaningfulProgress += Progress; game.Inspected += Inspected; narrator.Started += Started;
        }
        void OnDestroy() { if (game != null) { game.MeaningfulProgress -= Progress; game.Inspected -= Inspected; } if (narrator != null) narrator.Started -= Started; }
        void Progress() { lastProgress = clock; lastActivity = clock; }
        void Inspected(string context) { if (!string.IsNullOrEmpty(context)) inspected.Add(context); Progress(); }
        void Started(string id)
        {
            if (id.StartsWith("HINT_")) { delivered.Add(id); lastHint = clock; }
            if (id.StartsWith("IDLE_")) lastIdle = clock;
        }
        string ActivePuzzle()
        {
            var s = game.session;
            return s.ActivePiano != null ? SilentMelodyPiano.PuzzleId : s.ActiveColorCipher != null ? ColorCipherPuzzle.PuzzleId : s.ActiveChessboard != null ? ChessboardPuzzle.PuzzleId : s.ActiveMasterpiece != null ? LostMasterpiecePuzzle.PuzzleId : s.ActiveFrozenTime != null ? FrozenTimePuzzle.PuzzleId : null;
        }
        void Update()
        {
            if (!game.WorldInputAllowed && !game.PuzzleInputAllowed) return;
            clock += Time.unscaledDeltaTime;
            var p = game.session.player.transform.position; var r = game.session.player.view.transform.rotation;
            if ((p - position).sqrMagnitude > .0004f || Quaternion.Angle(rotation, r) > .2f || game.session.IsModal) lastActivity = clock;
            position = p; rotation = r;
            string active = ActivePuzzle();
            if (active != null) { encountered.Add(active); lastContext = active; }
            if (interactor != null && interactor.Focused != null)
            {
                string seen = interactor.Focused is SilentMelodyPiano || interactor.Focused is SecretLetter ? SilentMelodyPiano.PuzzleId : interactor.Focused is ColorCipherPuzzle ? ColorCipherPuzzle.PuzzleId : interactor.Focused is ChessboardPuzzle || interactor.Focused is ChessClue ? ChessboardPuzzle.PuzzleId : interactor.Focused is LostMasterpiecePuzzle || interactor.Focused is MasterpieceClue ? LostMasterpiecePuzzle.PuzzleId : interactor.Focused is FrozenTimeInspection ? FrozenTimePuzzle.PuzzleId : null;
                if (seen != null) { encountered.Add(seen); lastContext = seen; }
            }
            if (IsIdleEligible) { narrator.Request(Random.value < .5f ? "IDLE_01" : "IDLE_02"); return; }
            if (!narrator.IsSpeaking && clock - lastHint >= globalHintCooldown) TryOfferHint();
        }
        public string ChoosePuzzle()
        {
            string active = ActivePuzzle();
            if (active != null && !game.session.progress.IsSolved(active)) return active;
            return lastContext != null && encountered.Contains(lastContext) && !game.session.progress.IsSolved(lastContext) ? lastContext : null;
        }
        public bool IsRelevant(string id)
        {
            if (!id.StartsWith("HINT_") || id.Length != 9 || !int.TryParse(id.Substring(5, 2), out int n) || n < 1 || n > 5) return false;
            string puzzle = GameManager.PuzzleIds[n - 1];
            if (game.session.progress.IsSolved(puzzle) || delivered.Contains(id)) return false;
            bool explicitHint = id.EndsWith("_B");
            if (explicitHint && !delivered.Contains("HINT_0" + n + "_A")) return false;
            var inventory = game.session.inventory;
            if (n == 1 && explicitHint && inspected.Contains("melody-letter")) return false;
            if (n == 2 && explicitHint && inspected.Contains("artist-notebook")) return false;
            if (n == 4 && (!explicitHint && inventory.FragmentCount >= 3 || explicitHint && inspected.Contains("painting-frame") && inspected.Contains("painting-clue"))) return false;
            if (n == 5)
            {
                var frozen = FindAnyObjectByType<FrozenTimePuzzle>();
                if (frozen != null && frozen.ClueRead) return false;
                if (explicitHint && inventory.Contains(FrozenTimePuzzle.MagnifierId)) return false;
            }
            return true;
        }
        public string EventFor(string puzzle)
        {
            int n = System.Array.IndexOf(GameManager.PuzzleIds, puzzle) + 1;
            if (n < 1) return null;
            string a = "HINT_0" + n + "_A", b = "HINT_0" + n + "_B";
            if (IsRelevant(a)) return a;
            return delivered.Contains(a) && clock - lastHint >= secondHintDelay && IsRelevant(b) ? b : null;
        }
        public bool TryOfferHint()
        {
            if ((!game.WorldInputAllowed && !game.PuzzleInputAllowed) || narrator.IsSpeaking || clock - lastHint < globalHintCooldown) return false;
            string puzzle = ChoosePuzzle(), id = puzzle == null ? null : EventFor(puzzle);
            int n = System.Array.IndexOf(GameManager.PuzzleIds, puzzle) + 1;
            float delay = n > 0 && delivered.Contains("HINT_0" + n + "_A") ? secondHintDelay : inactivityDelay;
            if (clock - lastProgress < delay) return false;
            return id != null && narrator.Request(id);
        }
    }
}
