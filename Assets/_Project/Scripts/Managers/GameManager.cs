using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace VintageSecretRoom
{
    public enum GameState { MainMenu, Introduction, Playing, PuzzleInspection, Paused, Escaping, Victory, GameOver }
    [DefaultExecutionOrder(-300)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Active { get; private set; }
        public static readonly string[] PuzzleIds = { SilentMelodyPiano.PuzzleId, ColorCipherPuzzle.PuzzleId, ChessboardPuzzle.PuzzleId, LostMasterpiecePuzzle.PuzzleId, FrozenTimePuzzle.PuzzleId };
        public GameplaySession session;
        public CountdownTimer timer;
        public Transform escapeCameraTarget;
        [Min(1)] public float initialDuration = 900;
        [Min(0)] public float incorrectPadlockPenalty = 15;
        public GameState State { get; private set; } = GameState.MainMenu;
        public int IncorrectAttempts { get; private set; }
        public int HintsDelivered { get; private set; }
        public bool EscapeSuccessful => State == GameState.Victory;
        public bool IsTerminal => State == GameState.Victory || State == GameState.GameOver;
        public bool WorldInputAllowed => State == GameState.Playing;
        public bool PuzzleInputAllowed => State == GameState.PuzzleInspection;
        public bool AllPuzzlesSolved => Array.TrueForAll(PuzzleIds, id => session.progress.IsSolved(id));
        public event Action<GameState> StateChanged;
        public event Action<string> NarrationRequested;
        public event Action EscapeRequested;
        public event Action MeaningfulProgress;
        public event Action<string> Inspected;
        static bool newGameAfterReload;
        GameState resumeState;
        readonly float[] warningThresholds = { 300, 120, 60, 30, 10 };
        readonly string[] warningIds = { "TIME_05MIN", "TIME_02MIN", "TIME_01MIN", "TIME_30SEC", "TIME_10SEC" };
        readonly bool[] warningsSent = new bool[5];
        float previousRemaining;
        void Awake() { Active = this; }
        void Start()
        {
            timer.Expired += Lose; session.progress.PuzzleCompleted += Solved; session.inventory.Changed += Progress;
            if (session.ui.GetComponent<MenuController>() == null) { newGameAfterReload = false; BeginIntroduction(); FinishIntroduction(); }
            else if (newGameAfterReload) { newGameAfterReload = false; StartCoroutine(LaunchAfterStart()); } else ChangeState(GameState.MainMenu);
        }
        IEnumerator LaunchAfterStart() { yield return null; BeginIntroduction(); }
        void OnDestroy()
        {
            if (Active == this) Active = null; if (timer != null) timer.Expired -= Lose;
            if (session != null) { if (session.progress != null) session.progress.PuzzleCompleted -= Solved; if (session.inventory != null) session.inventory.Changed -= Progress; }
            Time.timeScale = 1;
        }
        void Update()
        {
            if (State == GameState.Playing || State == GameState.PuzzleInspection)
            {
                timer.Tick(Time.unscaledDeltaTime);
                CheckCountdownWarnings();
            }
        }
        public void CheckCountdownWarnings()
        {
            if (!WorldInputAllowed && !PuzzleInputAllowed) return;
            int urgent = -1;
            for (int i = 0; i < warningThresholds.Length; i++)
                if (!warningsSent[i] && previousRemaining > warningThresholds[i] && timer.Remaining <= warningThresholds[i]) { warningsSent[i] = true; urgent = i; }
            previousRemaining = timer.Remaining;
            if (urgent >= 0 && timer.Remaining > 0) Narrate(warningIds[urgent]);
        }
        public void BeginIntroduction() { if (State != GameState.MainMenu) return; ChangeState(GameState.Introduction); Narrate("INTRO_01"); Narrate("INTRO_02"); }
        public void FinishIntroduction() { if (State != GameState.Introduction) return; timer.Begin(initialDuration); previousRemaining = initialDuration; Array.Clear(warningsSent, 0, warningsSent.Length); ChangeState(GameState.Playing); Progress(); }
        public void ReportInspection(string context) => Inspected?.Invoke(context);
        public void EnterInspection(string context) { if (State != GameState.Playing) return; ChangeState(GameState.PuzzleInspection); Inspected?.Invoke(context); }
        public void LeaveInspection() { if (State == GameState.PuzzleInspection) ChangeState(GameState.Playing); }
        public void Pause() { if (State != GameState.Playing && State != GameState.PuzzleInspection) return; resumeState = State; ChangeState(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused) ChangeState(resumeState); }
        public void Back() { if (EscapeRequested != null) EscapeRequested(); else Resume(); }
        public void ApplyInputState()
        {
            bool free = WorldInputAllowed && !session.IsModal; session.player.SetControls(free);
            Cursor.lockState = free ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !free;
            Time.timeScale = State == GameState.Paused ? 0 : 1;
        }
        void ChangeState(GameState state) { if (IsTerminal && state != State) return; State = state; ApplyInputState(); StateChanged?.Invoke(state); }
        void Solved(string id, int digit) { Progress(); int index = Array.IndexOf(PuzzleIds, id); if (index >= 0) Narrate("SOLVED_0" + (index + 1)); if (AllPuzzlesSolved) Narrate("ALL_PUZZLES_SOLVED"); }
        public void Progress() => MeaningfulProgress?.Invoke();
        public void Narrate(string id) => NarrationRequested?.Invoke(id);
        public void ReportIncorrect(string id, bool padlock = false)
        {
            if (!WorldInputAllowed && !PuzzleInputAllowed) return; IncorrectAttempts++;
            if (padlock) timer.Penalize(incorrectPadlockPenalty);
            if (!IsTerminal) Narrate(padlock ? "PADLOCK_WRONG" : "WRONG");
        }
        public void RecordHint() { HintsDelivered++; Progress(); }
        public bool BeginEscape(EscapeDoorController door)
        {
            if (door == null || door.game != this || !door.IsOpen || !door.padlock.IsUnlocked || !AllPuzzlesSolved || State != GameState.Playing || timer.Remaining <= 0) return false;
            timer.Stop(); ChangeState(GameState.Escaping); Narrate("VICTORY_01"); StartCoroutine(FinishEscape()); return true;
        }
        IEnumerator FinishEscape()
        {
            var camera = session.player.view.transform; var start = camera.position; var rotation = camera.rotation;
            for (float t = 0; t < 1.2f && !IsTerminal; t += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                if (escapeCameraTarget != null) { float p = Mathf.SmoothStep(0, 1, t / 1.2f); camera.SetPositionAndRotation(Vector3.Lerp(start, escapeCameraTarget.position, p), Quaternion.Slerp(rotation, escapeCameraTarget.rotation, p)); } yield return null;
            }
            if (!IsTerminal) ChangeState(GameState.Victory);
        }
        public void Lose()
        {
            if (IsTerminal || State == GameState.Escaping || State == GameState.MainMenu || State == GameState.Introduction) return;
            StopAllCoroutines(); timer.Stop(); session.CancelAll();
            foreach (var script in FindObjectsByType<MonoBehaviour>())
                if (script is Interactable || script is WatchHandController) script.StopAllCoroutines();
            ChangeState(GameState.GameOver); Narrate("GAMEOVER_01");
        }
        public void Reload(bool startGame) { newGameAfterReload = startGame; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    }
}
