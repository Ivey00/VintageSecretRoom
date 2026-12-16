#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class Phase7PlayChecks : MonoBehaviour
    {
        public static string Status = "Not started";
        public static bool Continue;
        readonly List<object> checks = new List<object>();
        GameManager game; GameplaySession session; NarratorManager narrator;
        string mode;
        public static void Run(string mode = "Main")
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play mode required.");
            if (Object.FindAnyObjectByType<MenuController>() == null || Object.FindAnyObjectByType<NarratorManager>() == null) throw new InvalidOperationException("Complete Phase 7 presentation and audio installation before integration tests.");
            var fixture = new GameObject("Phase7PlayChecks_TEMP").AddComponent<Phase7PlayChecks>(); fixture.mode = mode; fixture.StartCoroutine("Sequence");
        }
        void Check(string name, bool passed, object details = null) { checks.Add(new { name, passed, details }); Write(); }
        void Write() => File.WriteAllText("Captures/Phase7/play-checks-" + mode + ".json", Newtonsoft.Json.JsonConvert.SerializeObject(new { status = Status, checks }, Newtonsoft.Json.Formatting.Indented));
        IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }
        IEnumerator Transition() { for (int i = 0; i < 300 && session.IsTransitioning; i++) yield return null; yield return null; }
        IEnumerator Capture(string name) { Continue = false; Status = name; Write(); while (!Continue) yield return null; }
        IEnumerator Turn(FinalPadlockPuzzle padlock, int index, int direction) { Check("Wheel accepts independent adjustment", padlock.Adjust(index, direction)); for (int i = 0; i < 120 && padlock.IsMoving; i++) yield return null; }
        IEnumerator Sequence()
        {
            Status = "Running"; game = Object.FindAnyObjectByType<GameManager>(); session = game.session; narrator = Object.FindAnyObjectByType<NarratorManager>(); yield return Frames(3);
            if (mode == "Defeat") { yield return Defeat(); yield break; }
            Check("Initial main menu holds timer and movement", game.State == GameState.MainMenu && !game.timer.Running && !session.player.ControlsEnabled);
            Check("One game inventory camera and EventSystem", Object.FindObjectsByType<GameManager>().Length == 1 && Object.FindObjectsByType<InventoryManager>().Length == 1 && Object.FindObjectsByType<Camera>().Length == 1 && Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1);
            Check("TMP reference resolution", session.ui.GetComponent<UnityEngine.UI.CanvasScaler>().referenceResolution == new Vector2(1920, 1080));
            Check("All required voice entries available without speech placeholders", narrator.library.entries.Length >= 32 && narrator.library.entries.All(e => !string.IsNullOrEmpty(e.subtitle)));
            yield return Capture("Main menu");
            game.BeginIntroduction(); yield return Frames(2); Check("Introduction does not start timer", game.State == GameState.Introduction && !game.timer.Running);
            narrator.Tick(100); narrator.Tick(100); yield return Frames(2); Check("Missing-clip introduction finishes into gameplay", game.State == GameState.Playing && game.timer.Running);
            float before = game.timer.Remaining; yield return Frames(12); Check("Exploration consumes countdown", game.timer.Remaining < before);
            yield return Capture("Playing HUD"); session.OpenInventory(); yield return Frames(5); before = game.timer.Remaining; yield return Frames(12); Check("Inventory consumes countdown", game.State == GameState.PuzzleInspection && game.timer.Remaining < before);
            game.Pause(); before = game.timer.Remaining; yield return Frames(15); Check("True pause holds timer and puzzle input", game.State == GameState.Paused && Mathf.Abs(before - game.timer.Remaining) < .001f && !session.PuzzleInputAllowed);
            yield return Capture("Pause menu"); var menus = session.ui.GetComponent<MenuController>(); menus.Settings(); yield return Frames(4); yield return Capture("Settings");
            string settings = JsonUtility.ToJson(GameSettings.Current); var audio = Object.FindAnyObjectByType<AudioDirector>();
            GameSettings.Current.master = 0; GameSettings.Save(); audio.Apply(); Check("Master volume mutes narrator and SFX", narrator.source.volume == 0 && Object.FindAnyObjectByType<SilentMelodyPiano>().audioSource.volume == 0);
            GameSettings.Current.sensitivity = .12f; GameSettings.Save(); GameSettings.Load(); Check("Settings round-trip through local preferences", Mathf.Abs(GameSettings.Current.sensitivity - .12f) < .001f && Mathf.Abs(session.player.mouseSensitivity - .12f) < .001f);
            JsonUtility.FromJsonOverwrite(settings, GameSettings.Current); GameSettings.Save(); game.Resume(); session.Close(); yield return Transition();
            for (int i = 0; i < 20 && narrator.IsSpeaking; i++) narrator.Tick(100);
            Check("Missing clip can play subtitle event", narrator.Request("IDLE_01") && narrator.CurrentEvent == "IDLE_01"); Check("Critical warning preempts ordinary narration", narrator.Request("TIME_01MIN") && narrator.CurrentEvent == "TIME_01MIN"); Check("Narrator duplicate and cooldown guard", !narrator.Request("TIME_01MIN")); narrator.Tick(100);
            var hints = Object.FindAnyObjectByType<ContextualHintDirector>(); Check("Painting hint reflects missing key", hints.EventFor(LostMasterpiecePuzzle.PuzzleId) == "HINT_04_A"); Check("Watch hint reflects missing loupe", hints.EventFor(FrozenTimePuzzle.PuzzleId) == "HINT_05_A");
            var padlock = Object.FindAnyObjectByType<FinalPadlockPuzzle>(); var door = Object.FindAnyObjectByType<EscapeDoorController>(); var threshold = Object.FindAnyObjectByType<EscapeThreshold>(); var cc = session.player.GetComponent<CharacterController>();
            Check("Closed locked threshold refuses escape", !threshold.TryCross(cc) && !game.BeginEscape(door));
            padlock.Interact(session); yield return Transition(); Check("Padlock uses shared inspection", session.ActivePadlock == padlock && game.State == GameState.PuzzleInspection);
            before = game.timer.Remaining; yield return Frames(10); Check("Padlock inspection consumes countdown", game.timer.Remaining < before);
            int[] code = { 7, 4, 2, 9, 6 }; var rootPosition = padlock.transform.position; var wheelRotation = padlock.wheels[0].localRotation;
            for (int digit = 0; digit < 5; digit++) for (int turn = 0; turn < code[digit]; turn++) yield return Turn(padlock, digit, 1);
            Check("Wheel animation leaves padlock root stationary", Quaternion.Angle(wheelRotation, padlock.wheels[0].localRotation) > 20 && Vector3.Distance(rootPosition, padlock.transform.position) < .001f);
            before = game.timer.Remaining; int attempts = game.IncorrectAttempts; Check("Correct code alone cannot bypass unsolved puzzles", !padlock.Confirm() && !padlock.IsUnlocked); Check("Incomplete confirmation has configured penalty", before - game.timer.Remaining >= game.incorrectPadlockPenalty && game.IncorrectAttempts == attempts + 1);
            session.Close(); yield return Transition();
            FrozenTimePlayChecks.Run(); int frames = 0;
            while (FrozenTimePlayChecks.Status != "Complete" && frames++ < 12000) { FrozenTimePlayChecks.Continue = true; yield return null; }
            Check("Original five-puzzle production regression completes", FrozenTimePlayChecks.Status == "Complete");
            if (File.Exists("Captures/Phase6/play-checks.json"))
            {
                var original = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Captures/Phase6/play-checks.json")); Check("All original regression assertions pass", original["checks"].All(c => (bool)c["passed"])); File.Copy("Captures/Phase6/play-checks.json", "Captures/Phase7/post-change-original-puzzles.json", true);
                if (File.Exists("Captures/Phase7/phase6-previous-play-checks.json")) File.Copy("Captures/Phase7/phase6-previous-play-checks.json", "Captures/Phase6/play-checks.json", true);
            }
            Check("Five expected puzzle digits registered", Enumerable.Range(0, 5).All(i => session.progress.TryGetDigit(GameManager.PuzzleIds[i], out int d) && d == code[i]));
            Check("Completed puzzles receive no more puzzle hints", hints.ChoosePuzzle() == null);
            padlock.Interact(session); yield return Transition(); yield return Turn(padlock, 4, 1); before = game.timer.Remaining; attempts = game.IncorrectAttempts;
            Check("Wrong padlock code stays locked", !padlock.Confirm() && !padlock.IsUnlocked); Check("Wrong code costs fifteen default seconds", before - game.timer.Remaining >= 15 && game.IncorrectAttempts == attempts + 1);
            yield return Turn(padlock, 4, -1); var shackle = padlock.shackle.position; Check("Five solved puzzles and correct code unlock", padlock.Confirm()); while (padlock.IsMoving) yield return null;
            Check("Actual shackle translates while root stays fixed", Vector3.Distance(shackle, padlock.shackle.position) > .025f && Vector3.Distance(rootPosition, padlock.transform.position) < .001f);
            yield return Capture("Unlocked padlock"); session.Close(); yield return Transition(); door.Interact(session); while (door.IsOpening) yield return null;
            Check("Door leaves physically open about their hinge", door.IsOpen && Mathf.Abs(Mathf.DeltaAngle(door.leftLeaf.localEulerAngles.y, -100)) < .1f && Mathf.Abs(Mathf.DeltaAngle(door.rightLeaf.localEulerAngles.y, 100)) < .1f);
            cc.enabled = false; session.player.transform.position = new Vector3(1.585f, .06f, .85f); cc.enabled = true; session.player.SetControls(false);
            for (int i = 0; i < 180 && game.State == GameState.Playing; i++) { cc.Move(new Vector3(0, -.012f, -.025f)); yield return null; }
            Check("Actual controller crosses reachable exit trigger", game.State == GameState.Escaping || game.State == GameState.Victory, cc.transform.position.ToString());
            for (int i = 0; i < 400 && game.State == GameState.Escaping; i++) yield return null;
            Check("Exit cinematic reaches victory", game.State == GameState.Victory && !game.timer.Running && !session.player.ControlsEnabled); game.Lose(); Check("Victory cannot become defeat", game.State == GameState.Victory);
            before = game.timer.Remaining; yield return Frames(15); Check("Victory stops countdown", Mathf.Abs(before - game.timer.Remaining) < .001f);
            yield return Capture("Victory"); Status = "Complete"; Write();
        }
        IEnumerator Defeat()
        {
            var chest = Object.FindAnyObjectByType<AntiqueChestInteraction>(); var frozen = Object.FindAnyObjectByType<FrozenTimePuzzle>(); var lockPuzzle = Object.FindAnyObjectByType<FinalPadlockPuzzle>(); var door = Object.FindAnyObjectByType<EscapeDoorController>();
            Check("Scene reload clears all puzzle rewards and inventory", session.progress.SolvedCount == 0 && session.inventory.FragmentCount == 0 && !session.inventory.HasKey && !frozen.HasMagnifier);
            Check("Reload closes chest door and padlock and resets watch", !chest.IsOpen && !door.IsOpen && !lockPuzzle.IsUnlocked && Enumerable.Range(0, 5).All(i => lockPuzzle.Digit(i) == 0) && frozen.hands.Hours == 10 && frozen.hands.Minutes == 40);
            if (game.State == GameState.MainMenu) game.BeginIntroduction(); game.FinishIntroduction(); yield return Frames(2);
            session.inventory.Find(InventoryManager.KeyId).Interact(session); frozen.magnifier.Interact(session); yield return Frames(30);
            frozen.watch.Interact(session); yield return Transition(); game.timer.Begin(.15f); for (int i = 0; i < 100 && !game.IsTerminal; i++) yield return null;
            Check("Expiration safely cancels inspection", game.State == GameState.GameOver && session.ActiveFrozenTime == null && !session.IsModal && !session.player.ControlsEnabled && !session.PuzzleInputAllowed);
            Check("Timer never goes negative or expires twice", game.timer.Remaining == 0 && !game.timer.Running); int count = session.inventory.FragmentCount; session.inventory.catalog.First(i => i.fragment != null).Interact(session); Check("Defeat prevents further collection", session.inventory.FragmentCount == count);
            Check("Defeat refuses completion and victory", !session.progress.Complete(SilentMelodyPiano.PuzzleId, 7) && !game.BeginEscape(door));
            yield return Capture("Game Over"); Status = "Complete"; Write();
        }
    }
}
#endif
