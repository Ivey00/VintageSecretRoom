using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace VintageSecretRoom
{
    public sealed class ChessboardPuzzle : Interactable
    {
        public const string PuzzleId = "chessboard-secret";
        public ChessboardGrid grid;
        public ChessPiece knight;
        public Transform closeup;
        public GameObject threat;
        public AudioSource audioSource;
        public AudioClip movementSound, completionSound;
        public bool IsMoving { get; private set; }
        public bool Selected { get; private set; }
        public bool Solved => session != null && session.progress.IsSolved(PuzzleId);
        public bool AcceptingInput => session != null && session.PuzzleInputAllowed && session.ActiveChessboard == this && !session.IsTransitioning && !IsMoving && !Solved;
        public override string Prompt => "Press E to examine the chessboard";
        GameplaySession session;
        Vector3 home;
        static readonly Vector2Int StartSquare = new Vector2Int(2, 2);
        void Awake() { home = knight.transform.position; }
        public override void Interact(GameplaySession gameplay) { gameplay.OpenChessboard(this); }
        public void BeginSession(GameplaySession gameplay)
        {
            session = gameplay; Selected = false; grid.Highlight(false, knight.square);
            threat.SetActive(!Solved);
        }
        public void EndSession() { Selected = false; grid.Highlight(false, knight.square); }
        void Update()
        {
            if (!AcceptingInput || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            TryClick(session.player.view.ScreenPointToRay(Mouse.current.position.ReadValue()));
        }
        public bool TryClick(Ray ray)
        {
            if (!AcceptingInput) return false;
            // First solid hit only: furniture and unrelated props block clicks.
            if (!Physics.Raycast(ray, out var hit, 4, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
            var piece = hit.collider.GetComponentInParent<ChessPiece>();
            if (piece != null)
            {
                if (piece != knight) { Feedback("Only the white knight can move."); return false; }
                Selected = true; grid.Highlight(true, StartSquare);
                Feedback("Knight selected. Choose a brass-marked square."); return true;
            }
            var square = hit.collider.GetComponent<ChessSquare>();
            if (square == null || square.grid != grid) return false;
            return TryMove(square.coordinate);
        }
        public bool TryMove(Vector2Int target)
        {
            if (!AcceptingInput) return false;
            if (!Selected) { Feedback("Select the white knight first."); return false; }
            if (!ChessMoveValidator.IsKnightMove(StartSquare, target)) { Feedback("A knight moves in an L: two squares, then one to the side."); return false; }
            IsMoving = true; Selected = false; grid.Highlight(false, StartSquare);
            StartCoroutine(Attempt(target)); return true;
        }
        IEnumerator Attempt(Vector2Int target)
        {
            Vector3 end = home + grid.Position(target) - grid.Position(StartSquare);
            yield return knight.MoveTo(end);
            if (movementSound != null) audioSource.PlayOneShot(movementSound, .32f);
            if (ChessMoveValidator.IsSolution(StartSquare, target))
            {
                knight.square = target; threat.SetActive(false);
                if (session.progress.Complete(PuzzleId, 2) && completionSound != null) audioSource.PlayOneShot(completionSound, .28f);
                Feedback("The king is safe.\nPuzzle Solved! Third digit: 2");
            }
            else
            {
                // In this particular trial the shield must also be adjacent to E1.
                Feedback("The king is still in danger. Try again.");
                session.game?.ReportIncorrect(PuzzleId);
                yield return new WaitForSecondsRealtime(.65f);
                yield return knight.MoveTo(home);
                if (movementSound != null) audioSource.PlayOneShot(movementSound, .24f);
                knight.square = StartSquare;
            }
            IsMoving = false;
        }
        void Feedback(string value)
        {
            if (session != null && session.PuzzleInputAllowed && session.ActiveChessboard == this) session.ui.SetFeedback(value, Solved);
        }
    }
}
