#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace VintageSecretRoom.Editor
{
    // Editor-only validation, attached temporarily in Play mode; never saved in the scene.
    public sealed class Phase2PlayChecks : MonoBehaviour
    {
        readonly List<object> checks = new List<object>();
        GameplaySession session;
        VintageFirstPersonController player;
        CharacterController controller;
        Keyboard keyboard;
        Mouse mouse;
        bool finished;
        Vector3 spawn;
        Quaternion spawnRotation;
        public static string Status = "Not started";
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            if (Object.FindFirstObjectByType<Phase2PlayChecks>() != null) throw new InvalidOperationException("Checks already running.");
            new GameObject("Phase2 temporary validation").AddComponent<Phase2PlayChecks>();
        }
        IEnumerator Start()
        {
            session = Object.FindFirstObjectByType<GameplaySession>(); player = session.player; controller = player.GetComponent<CharacterController>();
            spawn = player.transform.position; spawnRotation = player.transform.rotation;
            bool oldBackground = UnityEditor.PlayerSettings.runInBackground;
            var oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var oldFocus = InputSystem.settings.backgroundBehavior;
            UnityEditor.PlayerSettings.runInBackground = true;
            Application.runInBackground = true;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("Phase2ValidationKeyboard"); mouse = InputSystem.AddDevice<Mouse>("Phase2ValidationMouse");
            keyboard.MakeCurrent(); mouse.MakeCurrent();
            Directory.CreateDirectory("Captures/Phase2");
            try
            {
                Check("One active camera", Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1);
                Check("One active AudioListener", Object.FindObjectsByType<AudioListener>().Count(l => l.enabled) == 1);
                Check("One EventSystem", Object.FindObjectsByType<EventSystem>().Length == 1);
                yield return new WaitForSecondsRealtime(.4f);
                Check("Player stands on floor", controller.isGrounded && player.transform.position.y > .025f && player.transform.position.y < .12f);
                var start = player.transform.position;
                KeyDown(Key.W); yield return new WaitForSecondsRealtime(.22f); KeyUp(); yield return new WaitForSecondsRealtime(.12f);
                Check("W movement via Input System", Vector3.Distance(start, player.transform.position) > .15f);
                Teleport(spawn, spawnRotation.eulerAngles.y, 0);
                start = player.transform.position;
                KeyDown(Key.Z); yield return new WaitForSecondsRealtime(.22f); KeyUp(); yield return new WaitForSecondsRealtime(.12f);
                Check("Z movement via Input System", Vector3.Distance(start, player.transform.position) > .15f);
                player.SetControls(false);
                Teleport(new Vector3(1.8f, .06f, 5.25f), 0, 0);
                for (int i = 0; i < 55; i++) controller.Move(new Vector3(-.08f, -.005f, 0));
                Check("West wall blocks movement", player.transform.position.x > -.75f && player.transform.position.x < .5f);
                Teleport(new Vector3(2.4f, .06f, 1.1f), 180, 0);
                for (int i = 0; i < 35; i++) controller.Move(new Vector3(0, -.005f, -.08f));
                Check("Closed front door blocks movement", player.transform.position.z > .05f && player.transform.position.z < .6f);
                Teleport(new Vector3(2.7f, .06f, 9f), 90, 0);
                for (int i = 0; i < 35; i++) controller.Move(new Vector3(.08f, -.005f, 0));
                Check("Sofa collision blocks movement", player.transform.position.x < 3.5f);
                Teleport(new Vector3(1.25f, .06f, 3.65f), -90, 0);
                LookAt(GameObject.Find("Gameplay/PuzzleI/Piano/InteractionZone").transform.position);
                var interactor = player.GetComponent<PlayerInteractor>();
                Check("Piano reachable from clear floor", interactor.Scan() && interactor.Focused is SilentMelodyPiano);
                var returnPosition = player.view.transform.position; var returnRotation = player.view.transform.rotation;
                player.SetControls(true); KeyDown(Key.E); yield return null; KeyUp(); yield return new WaitForSecondsRealtime(.9f);
                var piano = Object.FindFirstObjectByType<SilentMelodyPiano>();
                Check("E opens piano and locks movement", session.ActivePiano == piano && !player.ControlsEnabled && session.IsModal && !session.IsTransitioning);
                if (session.ActivePiano != piano) yield break;
                Check("Piano transition reaches closeup", Vector3.Distance(player.view.transform.position, piano.closeup.position) < .005f);
                Check("Piano cursor unlocked", Cursor.lockState == CursorLockMode.None && Cursor.visible);
                ScreenCapture.CaptureScreenshot("Captures/Phase2/03-piano-interface.png");
                var keys = piano.GetComponentsInChildren<PianoKey>();
                Check("All 88 keys have note samples", keys.Length == 88 && keys.All(k => k.sample != null));
                Check("All 36 independent black keys are mapped", keys.Count(k => k.movingMesh != null) == 36 && keys.Where(k => k.movingMesh != null).Select(k => k.movingMesh).Distinct().Count() == 36);
                var black = keys.First(k => k.midiNote == 61); var original = black.movingMesh.localPosition;
                yield return Click(black);
                Check("Piano audio starts on key click", piano.audioSource.isPlaying);
                Check("Black key mesh moves", Vector3.Distance(original, black.movingMesh.localPosition) > .000001f);
                yield return new WaitForSecondsRealtime(.95f);
                Check("Black key returns to its pivot", Vector3.Distance(original, black.movingMesh.localPosition) < .000001f);
                Check("Wrong melody resets", piano.EnteredNotes.Count == 0 && !session.progress.IsSolved(SilentMelodyPiano.PuzzleId));
                int events = 0; Action<string, int> completed = (id, digit) => events++; session.progress.PuzzleCompleted += completed;
                foreach (int note in new[] { 60, 64, 67, 62 }) { yield return Click(keys.First(k => k.midiNote == note)); yield return new WaitForSecondsRealtime(.1f); }
                Check("C E G D solves the puzzle", session.progress.IsSolved(SilentMelodyPiano.PuzzleId));
                Check("Reward digit is 7", session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId, out var digit) && digit == 7);
                Check("Completion feedback is correct", session.ui.CurrentFeedback == "Puzzle Solved! First digit: 7");
                foreach (int note in new[] { 60, 64, 67, 62 }) yield return Click(keys.First(k => k.midiNote == note));
                Check("No duplicate reward", events == 1 && session.progress.SolvedCount == 1);
                session.progress.PuzzleCompleted -= completed;
                yield return new WaitForSecondsRealtime(.25f);
                ScreenCapture.CaptureScreenshot("Captures/Phase2/04-puzzle-solved.png");
                KeyDown(Key.Escape); yield return null; KeyUp(); yield return new WaitForSecondsRealtime(.9f);
                Check("Escape restores player controls", !session.IsModal && player.ControlsEnabled && session.ActivePiano == null);
                Check("Camera returns smoothly to entry pose", Vector3.Distance(returnPosition, player.view.transform.position) < .01f && Quaternion.Angle(returnRotation, player.view.transform.rotation) < .1f);
                Check("Gameplay cursor re-locked", Cursor.lockState == CursorLockMode.Locked);
                Teleport(new Vector3(3.15f, .06f, 3.16f), 90, 0); LookAt(GameObject.Find("Gameplay/PuzzleI/SecretLetter/ExamineLetter").transform.position);
                Check("Letter reachable over desk edge", interactor.Scan() && interactor.Focused is SecretLetter);
                KeyDown(Key.E); yield return null; KeyUp(); yield return new WaitForSecondsRealtime(.4f);
                Check("Letter opens and freezes movement", session.IsModal && session.ActivePiano == null && !player.ControlsEnabled);
                Check("Letter contains exact melody clue", Object.FindObjectsByType<Text>().Any(t => t.text.Contains("C — E — G — D") && t.text.Contains("Only the right melody")));
                ScreenCapture.CaptureScreenshot("Captures/Phase2/05-secret-letter.png");
                var close = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == "Close button");
                if (close != null) close.onClick.Invoke(); yield return null;
                Check("Close button restores movement", !session.IsModal && player.ControlsEnabled);
                Teleport(new Vector3(-1.4f, .06f, 3.65f), 90, 0); LookAt(GameObject.Find("Gameplay/PuzzleI/Piano/InteractionZone").transform.position);
                Check("Cannot interact through wall", !interactor.Scan());
                Check("Solved state survives closing interface", session.progress.IsSolved(SilentMelodyPiano.PuzzleId) && session.progress.SolvedCount == 1);
                finished = true; Status = "Finished";
            }
            finally
            {
                KeyUp();
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                UnityEditor.PlayerSettings.runInBackground = oldBackground;
                Application.runInBackground = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
                InputSystem.settings.backgroundBehavior = oldFocus;
                if (session.IsModal && !session.IsTransitioning) session.Close();
                if (!session.IsTransitioning) { player.SetControls(true); Teleport(spawn, spawnRotation.eulerAngles.y, 0); }
                File.WriteAllText("Captures/Phase2/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { complete = finished, checks }, Newtonsoft.Json.Formatting.Indented));
                if (!finished) Status = "Stopped before completion; inspect console and report";
            }
        }
        IEnumerator Click(PianoKey key)
        {
            var screen = session.player.view.WorldToScreenPoint(key.transform.position);
            var ray = session.player.view.ScreenPointToRay(screen);
            bool hitKey = Physics.Raycast(ray, out var hit, 3, session.ActivePiano.keyMask, QueryTriggerInteraction.Collide) && hit.collider.GetComponent<PianoKey>() == key;
            Check("Ray reaches " + key.name, hitKey);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen, buttons = 1 }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }); yield return null;
        }
        void Teleport(Vector3 position, float yaw, float pitch)
        {
            controller.enabled = false; player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); controller.enabled = true;
            typeof(VintageFirstPersonController).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, pitch);
            player.view.transform.localPosition = new Vector3(0, 1.62f, 0); player.view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Physics.SyncTransforms();
        }
        void LookAt(Vector3 target)
        {
            var direction = target - player.view.transform.position;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            player.transform.rotation = Quaternion.Euler(0, yaw, 0); player.view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            typeof(VintageFirstPersonController).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, pitch);
        }
        void KeyDown(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); }
        void KeyUp() { if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, new KeyboardState()); }
        void Check(string name, bool pass)
        {
            checks.Add(new { name, pass }); Status = name + ": " + pass;
            File.WriteAllText("Captures/Phase2/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { complete = false, checks }, Newtonsoft.Json.Formatting.Indented));
            if (!pass) Debug.LogWarning("Phase2 validation failed: " + name);
        }
    }
}
#endif
