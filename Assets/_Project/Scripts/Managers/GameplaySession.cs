using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VintageSecretRoom
{
    public sealed class GameplaySession : MonoBehaviour
    {
        public VintageFirstPersonController player;
        public VintageUI ui;
        public PuzzleProgressManager progress;
        public InventoryManager inventory;
        public GameManager game;
        public bool PuzzleInputAllowed => game == null || game.PuzzleInputAllowed;
        bool CanStartModal => game == null || game.WorldInputAllowed;
        public bool IsModal { get; private set; }
        public bool IsTransitioning { get; private set; }
        public SilentMelodyPiano ActivePiano { get; private set; }
        public ColorCipherPuzzle ActiveColorCipher { get; private set; }
        public ChessboardPuzzle ActiveChessboard { get; private set; }
        public LostMasterpiecePuzzle ActiveMasterpiece { get; private set; }
        public FrozenTimeInspection ActiveFrozenTime { get; private set; }
        public FinalPadlockPuzzle ActivePadlock { get; private set; }
        public bool InventoryOpen { get; private set; }
        Vector3 returnPosition;
        Quaternion returnRotation;
        float returnFov;
        const float TransitionSeconds = .65f;

        void Start() { if (game == null) LockCursor(true); else game.ApplyInputState(); }
        void Update()
        {
            if (Keyboard.current == null) return;
            if (game != null && game.State == GameState.Paused) { if (Keyboard.current.escapeKey.wasPressedThisFrame) game.Back(); return; }
            if (game != null && !game.WorldInputAllowed && !game.PuzzleInputAllowed) return;
            if (Keyboard.current.tabKey.wasPressedThisFrame && !IsTransitioning)
            {
                if (InventoryOpen) Close();
                else if (!IsModal) OpenInventory();
                return;
            }
            if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (IsTransitioning && ActiveMasterpiece == null && ActiveFrozenTime == null && ActivePadlock == null) return;
            if (IsModal) Close();
            else OpenPause();
        }
        public void OpenPiano(SilentMelodyPiano piano)
        {
            if (IsModal || !CanStartModal) return;
            BeginModal();
            ActivePiano = piano;
            piano.BeginSession(this);
            StartCoroutine(MoveCamera(piano.closeup.position, piano.closeup.rotation, 42f, false));
            ui.ShowPiano(piano);
        }
        public void OpenLetter()
        {
            if (IsModal || !CanStartModal) return;
            BeginModal();
            ui.ShowLetter();
            game?.ReportInspection("melody-letter");
        }
        public void OpenColorCipher(ColorCipherPuzzle puzzle)
        {
            if (IsModal || !CanStartModal) return;
            BeginModal();
            ActiveColorCipher = puzzle;
            puzzle.BeginSession(this);
            StartCoroutine(MoveCamera(puzzle.closeup.position, puzzle.closeup.rotation, 46f, false));
            ui.ShowColorCipher(puzzle);
            game?.ReportInspection("artist-notebook");
        }
        public void OpenChessboard(ChessboardPuzzle puzzle)
        {
            if (IsModal || !CanStartModal) return;
            BeginModal(); ActiveChessboard = puzzle; puzzle.BeginSession(this);
            StartCoroutine(MoveCamera(puzzle.closeup.position, puzzle.closeup.rotation, 46f, false));
            ui.ShowChessboard(puzzle);
        }
        public void OpenChessClue()
        {
            if (IsModal || !CanStartModal) return;
            BeginModal(); ui.ShowChessClue();
            game?.ReportInspection("chess-clue");
        }
        public void OpenMasterpiece(LostMasterpiecePuzzle puzzle)
        {
            if (IsModal || !CanStartModal) return;
            BeginModal(); ActiveMasterpiece = puzzle; puzzle.BeginSession();
            StartCoroutine(MoveCamera(puzzle.closeup.position, puzzle.closeup.rotation, 56f, false));
            ui.ShowMasterpiece(puzzle);
            game?.ReportInspection("painting-frame");
        }
        public void OpenInventory()
        {
            if (IsModal || inventory == null || !CanStartModal) return;
            BeginModal(); InventoryOpen = true; ui.ShowInventory(inventory);
        }
        public void OpenFrozenTime(FrozenTimeInspection inspection)
        {
            if (IsModal || IsTransitioning || !CanStartModal) return;
            BeginModal(); ActiveFrozenTime = inspection; inspection.BeginSession(this);
            StartCoroutine(MoveCamera(inspection.closeup.position, inspection.closeup.rotation, inspection.IsBook ? 46f : 40f, false));
            if (inspection.IsBook) ui.ShowFrozenBook(inspection.puzzle);
            else ui.ShowFrozenWatch(inspection.puzzle);
        }
        public void OpenMasterpieceClue()
        {
            if (IsModal || !CanStartModal) return;
            BeginModal(); ui.ShowMasterpieceClue();
            game?.ReportInspection("painting-clue");
        }
        public void OpenPause()
        {
            if (game != null) { game.Pause(); return; }
            if (IsModal || !CanStartModal) return;
            BeginModal();
            ui.ShowPause();
        }
        public void OpenPadlock(FinalPadlockPuzzle padlock)
        {
            if (IsModal || !CanStartModal) return;
            BeginModal(); ActivePadlock = padlock; padlock.BeginSession();
            StartCoroutine(MoveCamera(padlock.closeup.position, padlock.closeup.rotation, 44, false));
            ui.ShowPadlock(padlock);
        }
        void BeginModal()
        {
            IsModal = true;
            game?.EnterInspection("");
            player.SetControls(false);
            returnPosition = player.view.transform.position;
            returnRotation = player.view.transform.rotation;
            returnFov = player.view.fieldOfView;
            LockCursor(false);
            ui.SetPrompt("");
        }
        public void Close()
        {
            if (!IsModal) return;
            if (IsTransitioning)
            {
                if (ActiveMasterpiece == null && ActiveFrozenTime == null && ActivePadlock == null) return;
                StopAllCoroutines(); IsTransitioning = false;
            }
            InventoryOpen = false;
            ui.HideModal();
            if (ActivePadlock != null) { ActivePadlock.EndSession(); ActivePadlock = null; StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true)); return; }
            if (ActiveFrozenTime != null)
            {
                ActiveFrozenTime.EndSession(); ActiveFrozenTime = null;
                StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true));
                return;
            }
            if (ActiveMasterpiece != null)
            {
                ActiveMasterpiece.EndSession(); ActiveMasterpiece = null;
                StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true));
                return;
            }
            if (ActiveChessboard != null)
            {
                ActiveChessboard.EndSession(); ActiveChessboard = null;
                StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true));
                return;
            }
            if (ActiveColorCipher != null)
            {
                ActiveColorCipher.EndSession();
                ActiveColorCipher = null;
                StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true));
                return;
            }
            if (ActivePiano != null)
            {
                ActivePiano.EndSession();
                ActivePiano = null;
                StartCoroutine(MoveCamera(returnPosition, returnRotation, returnFov, true));
            }
            else RestoreControls();
        }
        IEnumerator MoveCamera(Vector3 end, Quaternion rotation, float fov, bool exiting)
        {
            IsTransitioning = true;
            var cam = player.view;
            var start = cam.transform.position;
            var startRotation = cam.transform.rotation;
            float startFov = cam.fieldOfView;
            float elapsed = 0;
            while (elapsed < TransitionSeconds)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / TransitionSeconds));
                cam.transform.SetPositionAndRotation(Vector3.Lerp(start, end, t), Quaternion.Slerp(startRotation, rotation, t));
                cam.fieldOfView = Mathf.Lerp(startFov, fov, t);
                yield return null;
            }
            cam.transform.SetPositionAndRotation(end, rotation);
            cam.fieldOfView = fov;
            IsTransitioning = false;
            if (exiting) RestoreControls();
        }
        void RestoreControls() { IsModal = false; if (game != null) { game.LeaveInspection(); game.ApplyInputState(); } else { player.SetControls(true); LockCursor(true); } }
        static void LockCursor(bool locked) { Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked; }
        public void CancelAll()
        {
            StopAllCoroutines(); IsTransitioning = false;
            ActivePadlock?.EndSession(); ActivePadlock = null;
            ActivePiano?.EndSession(); ActiveColorCipher?.EndSession(); ActiveChessboard?.EndSession(); ActiveMasterpiece?.EndSession(); ActiveFrozenTime?.EndSession();
            ActivePiano = null; ActiveColorCipher = null; ActiveChessboard = null; ActiveMasterpiece = null; ActiveFrozenTime = null;
            if (IsModal) { player.view.transform.SetPositionAndRotation(returnPosition, returnRotation); player.view.fieldOfView = returnFov; }
            IsModal = false; InventoryOpen = false; ui.HideModal(); ui.SetPrompt(""); player.SetControls(false);
        }
        void OnDisable() { StopAllCoroutines(); IsTransitioning = false; if (player != null) player.SetControls(true); LockCursor(false); }
    }
}
