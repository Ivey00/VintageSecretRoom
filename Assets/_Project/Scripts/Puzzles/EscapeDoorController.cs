using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class EscapeDoorController : Interactable
    {
        public GameManager game;
        public FinalPadlockPuzzle padlock;
        public Transform leftLeaf, rightLeaf;
        public Collider interactionZone;
        public AudioSource audioSource;
        public AudioClip openingSound;
        [Range(75, 110)] public float openingAngle = 100;
        public bool IsOpen { get; private set; }
        public bool IsOpening { get; private set; }
        public override string Prompt => IsOpen ? "Walk through the doorway to escape" : padlock.IsUnlocked ? "Press E to open the exit door" : "The door is locked. Examine the padlock.";
        public override void Interact(GameplaySession session)
        {
            if (!game.WorldInputAllowed || IsOpen || IsOpening) return;
            if (!padlock.IsUnlocked || !game.AllPuzzlesSolved) { session.ui.ShowNotice("The padlock still bars your escape."); return; }
            StartCoroutine(Open());
        }
        IEnumerator Open()
        {
            IsOpening = true; interactionZone.enabled = false; var left = leftLeaf.localRotation; var right = rightLeaf.localRotation;
            if (openingSound != null) audioSource.PlayOneShot(openingSound, .25f);
            for (float t = 0; t < 1.4f; t += GameplayClock.Delta)
            {
                float p = Mathf.SmoothStep(0, 1, t / 1.4f); leftLeaf.localRotation = left * Quaternion.Euler(0, -openingAngle * p, 0); rightLeaf.localRotation = right * Quaternion.Euler(0, openingAngle * p, 0); Physics.SyncTransforms(); yield return null;
            }
            leftLeaf.localRotation = left * Quaternion.Euler(0, -openingAngle, 0); rightLeaf.localRotation = right * Quaternion.Euler(0, openingAngle, 0); Physics.SyncTransforms(); IsOpen = true; IsOpening = false;
        }
    }
}
