using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class FinalPadlockPuzzle : Interactable
    {
        public GameplaySession session;
        public Transform closeup, lookAtTarget, shackle;
        public Transform[] wheels;
        public Collider interactionZone;
        public AudioSource audioSource;
        public AudioClip clickSound, unlockSound, incorrectSound;
        [SerializeField] int[] digits = new int[5];
        Quaternion[] zero;
        Vector3[] axes;
        public bool IsUnlocked { get; private set; }
        public bool IsMoving { get; private set; }
        public int Digit(int index) => digits[index];
        public bool AcceptingInput => session.ActivePadlock == this && session.PuzzleInputAllowed && !session.IsTransitioning && !IsMoving && !IsUnlocked;
        public override string Prompt => IsUnlocked ? "The padlock is unlocked. Open the door." : "Press E to examine the padlock";
        void Awake()
        {
            zero = new Quaternion[wheels.Length]; axes = new Vector3[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) { zero[i] = wheels[i].localRotation; axes[i] = wheels[i].InverseTransformDirection(transform.right).normalized; }
        }
        public override void Interact(GameplaySession gameplay) { if (!IsUnlocked) gameplay.OpenPadlock(this); else gameplay.ui.ShowNotice("The lock has yielded. Open the door."); }
        public void BeginSession() { interactionZone.enabled = false; closeup.rotation = Quaternion.LookRotation(lookAtTarget.position - closeup.position, transform.up); }
        public void EndSession() => interactionZone.enabled = true;
        void LateUpdate() { if (session.ActivePadlock == this && !session.IsTransitioning) { closeup.rotation = Quaternion.LookRotation(lookAtTarget.position - closeup.position, transform.up); session.player.view.transform.SetPositionAndRotation(closeup.position, closeup.rotation); } }
        public bool Adjust(int index, int direction)
        {
            if (!AcceptingInput || index < 0 || index >= 5) return false;
            digits[index] = (digits[index] + (direction > 0 ? 1 : 9)) % 10;
            StartCoroutine(Turn(index)); if (clickSound != null) audioSource.PlayOneShot(clickSound, .18f); session.ui.RefreshPadlock(this); return true;
        }
        IEnumerator Turn(int index)
        {
            IsMoving = true; var start = wheels[index].localRotation; var end = zero[index] * Quaternion.AngleAxis(digits[index] * 36, axes[index]);
            for (float t = 0; t < .18f; t += GameplayClock.Delta) { wheels[index].localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0, 1, t / .18f)); yield return null; }
            wheels[index].localRotation = end; IsMoving = false;
        }
        public bool Confirm()
        {
            if (!AcceptingInput) return false;
            bool correct = digits[0] == 7 && digits[1] == 4 && digits[2] == 2 && digits[3] == 9 && digits[4] == 6;
            if (!correct || !session.game.AllPuzzlesSolved)
            {
                session.game.ReportIncorrect("final-padlock", true);
                if (!session.game.IsTerminal) session.ui.SetFeedback(correct ? "The room still holds unfinished secrets." : "The mechanism refuses. " + session.game.incorrectPadlockPenalty.ToString("0") + " seconds slip away.", false);
                if (incorrectSound != null) audioSource.PlayOneShot(incorrectSound, .22f); return false;
            }
            IsUnlocked = true; session.game.Progress(); session.game.Narrate("PADLOCK_UNLOCKED");
            session.ui.SetFeedback("The padlock opens. The door awaits.", true); StartCoroutine(OpenShackle()); return true;
        }
        IEnumerator OpenShackle()
        {
            IsMoving = true; if (unlockSound != null) audioSource.PlayOneShot(unlockSound, .3f);
            var start = shackle.localPosition; var delta = shackle.parent.InverseTransformVector(transform.up * .032f);
            for (float t = 0; t < .75f; t += GameplayClock.Delta) { shackle.localPosition = start + delta * Mathf.SmoothStep(0, 1, t / .75f); yield return null; }
            shackle.localPosition = start + delta; IsMoving = false;
        }
    }
}
