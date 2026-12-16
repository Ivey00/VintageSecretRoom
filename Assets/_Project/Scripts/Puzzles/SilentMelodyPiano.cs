using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace VintageSecretRoom
{
    public sealed class SilentMelodyPiano : Interactable
    {
        public const string PuzzleId = "silent-melody";
        static readonly string[] Melody = { "C", "E", "G", "D" };
        public Transform closeup;
        public Transform lookAtTarget;
        public AudioSource audioSource;
        public AudioClip completionSound;
        public LayerMask keyMask;
        public IReadOnlyList<string> EnteredNotes => entered;
        public bool Solved => session != null && session.progress.IsSolved(PuzzleId);
        public bool AcceptingInput => session != null && session.PuzzleInputAllowed && session.ActivePiano == this && !session.IsTransitioning && !feedbackPending;
        public override string Prompt => "Press E to play the piano";
        readonly List<string> entered = new List<string>();
        GameplaySession session;
        bool feedbackPending;
        public override void Interact(GameplaySession gameplay) { gameplay.OpenPiano(this); }
        public void BeginSession(GameplaySession gameplay)
        {
            session = gameplay;
            if (closeup != null && lookAtTarget != null)
                closeup.rotation = Quaternion.LookRotation(lookAtTarget.position - closeup.position, transform.up);
            entered.Clear();
            feedbackPending = false;
        }
        public void EndSession() { StopAllCoroutines(); entered.Clear(); feedbackPending = false; }
        void Update()
        {
            if (!AcceptingInput || Mouse.current == null) return;
            var ray = session.player.view.ScreenPointToRay(Mouse.current.position.ReadValue());
            PianoKey hovered = null;
            if (Physics.Raycast(ray, out var hit, 3f, keyMask, QueryTriggerInteraction.Collide)) hovered = hit.collider.GetComponent<PianoKey>();
            session.ui.SetHoveredKey(hovered == null ? "" : hovered.note + (hovered.midiNote / 12 - 1));
            if (hovered != null && Mouse.current.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())) PlayKey(hovered);
        }
        public void PlayKey(PianoKey key)
        {
            if (!AcceptingInput || key == null || key.piano != this) return;
            key.Press();
            if (key.sample != null) audioSource.PlayOneShot(key.sample, .55f);
            SubmitNote(key.note);
        }
        public void SubmitNote(string note)
        {
            if (!AcceptingInput || Solved) return;
            entered.Add(note);
            session.ui.SetPhrase(string.Join("  ·  ", entered));
            if (note != Melody[entered.Count - 1])
            {
                session.ui.SetFeedback("The melody fades. Try another phrase.", false);
                session.game?.ReportIncorrect(PuzzleId);
                feedbackPending = true;
                StartCoroutine(ResetPhrase());
            }
            else if (entered.Count == Melody.Length)
            {
                if (session.progress.Complete(PuzzleId, 7) && completionSound != null) audioSource.PlayOneShot(completionSound, .45f);
                session.ui.SetFeedback("Puzzle Solved! First digit: 7", true);
            }
        }
        IEnumerator ResetPhrase()
        {
            yield return new WaitForSecondsRealtime(.85f);
            entered.Clear(); feedbackPending = false;
            session.ui.SetPhrase("");
            session.ui.SetFeedback("Listen carefully. The letter holds the melody.", false);
        }
    }
}
