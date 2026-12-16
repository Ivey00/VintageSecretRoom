using UnityEngine;

namespace VintageSecretRoom
{
    public sealed class ColorCipherPuzzle : Interactable
    {
        public const string PuzzleId = "color-cipher";
        public Transform closeup;
        public Sprite botanicalStudy;
        public Sprite paintedSwatch;
        public AudioSource audioSource;
        public AudioClip completionSound;
        public bool Solved => session != null && session.progress.IsSolved(PuzzleId);
        public bool AcceptingInput => session != null && session.PuzzleInputAllowed && session.ActiveColorCipher == this && !session.IsTransitioning;
        public override string Prompt => "Press E to examine the sketchbook";
        GameplaySession session;

        public override void Interact(GameplaySession gameplay) { gameplay.OpenColorCipher(this); }
        public void BeginSession(GameplaySession gameplay) { session = gameplay; }
        public void EndSession() { }
        public void SelectColor(string color)
        {
            if (!AcceptingInput || Solved) return;
            if (color != "Red" && color != "Blue" && color != "Yellow" && color != "Green") return;
            bool correct = color == "Blue";
            if (!correct)
            {
                session.ui.SetColorCipherSelection(color, false);
                session.ui.SetFeedback("Not quite. Look closer at the painting.", false);
                session.game?.ReportIncorrect(PuzzleId);
                return;
            }
            if (session.progress.Complete(PuzzleId, 4) && audioSource != null && completionSound != null)
                audioSource.PlayOneShot(completionSound, .30f);
            session.ui.SetColorCipherSelection(color, true);
            session.ui.SetFeedback("Puzzle Solved! Second digit: 4", true);
        }
    }
}
