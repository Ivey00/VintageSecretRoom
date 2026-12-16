using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class FrozenTimePuzzle : MonoBehaviour
    {
        public const string PuzzleId = "frozen-time";
        public const string MagnifierId = "frozen-time-magnifying-glass";
        public const string Inscription = "When the sun begins to rise,\n\nThe little hand rests upon the sixth mark.\n\nThe longer hand points to the quarter past.\n\nRestore the forgotten hour,\nand time shall reveal its final secret.";
        public GameplaySession session;
        public WatchHandController hands;
        public FrozenTimeInspection watch, book;
        public CollectibleItem magnifier;
        public AudioSource audioSource;
        public AudioClip adjustmentSound, incorrectSound, tickingSound;
        public Transform activationAccent;
        public bool Solved => session.progress.IsSolved(PuzzleId);
        public bool HasMagnifier => session.inventory.Contains(MagnifierId);
        public bool ClueRead { get; private set; }
        public void MarkClueRead() { if (!HasMagnifier || ClueRead) return; ClueRead = true; session.game?.Progress(); }
        public bool AcceptingInput => session.PuzzleInputAllowed && session.ActiveFrozenTime == watch && !session.IsTransitioning && !hands.IsMoving && !Solved;
        public bool AdjustHour(int direction) => Adjust(hands.Hours + (direction > 0 ? 1 : -1), hands.Minutes);
        public bool AdjustMinute(int direction) => Adjust(hands.Hours, hands.Minutes + (direction > 0 ? 5 : -5));
        bool Adjust(int h, int m)
        {
            if (!AcceptingInput || !hands.SetTime(h, m)) return false;
            if (adjustmentSound != null) audioSource.PlayOneShot(adjustmentSound, .12f);
            session.ui.SetFeedback("The mechanism yields beneath your touch.", false); return true;
        }
        public bool Confirm()
        {
            if (!AcceptingInput) return false;
            if (!WatchTimeValidator.IsCorrect(hands.Hours, hands.Minutes))
            {
                session.ui.SetFeedback("Time remains frozen. Look closer at the clue.", false);
                session.game?.ReportIncorrect(PuzzleId);
                if (incorrectSound != null) audioSource.PlayOneShot(incorrectSound, .15f);
                return false;
            }
            if (!session.progress.Complete(PuzzleId, 6)) return false;
            session.ui.SetFeedback("Puzzle Solved! Fifth digit: 6", true);
            if (tickingSound != null) audioSource.PlayOneShot(tickingSound, .20f);
            StartCoroutine(Activate()); return true;
        }
        IEnumerator Activate()
        {
            // A brass pulse awakens the mechanism without changing validated hand values.
            if (activationAccent == null) yield break;
            activationAccent.gameObject.SetActive(true);
            for (float t = 0; t < 1.2f; t += GameplayClock.Delta)
            {
                activationAccent.localScale = Vector3.one * (1 + .06f * Mathf.Sin(t * 18) * (1 - t / 1.2f)); yield return null;
            }
            activationAccent.localScale = Vector3.one; activationAccent.gameObject.SetActive(false);
        }
    }
}
