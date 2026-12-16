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
    // Temporary Play-mode validation. This component is never saved into the scene or a build.
    public sealed class ColorCipherPlayChecks : MonoBehaviour
    {
        readonly List<object> checks = new List<object>();
        GameplaySession session;
        ColorCipherPuzzle puzzle;
        Keyboard keyboard;
        Mouse mouse;
        bool restoreBackground;
        public static string Status = "Not started";
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            if (Object.FindAnyObjectByType<ColorCipherPlayChecks>() != null) throw new InvalidOperationException("Checks already exist in this Play session.");
            bool original = UnityEditor.PlayerSettings.runInBackground;
            UnityEditor.PlayerSettings.runInBackground = true; Application.runInBackground = true;
            new GameObject("Temporary Color Cipher validation").AddComponent<ColorCipherPlayChecks>().restoreBackground = original;
        }
        IEnumerator Start()
        {
            session = Object.FindAnyObjectByType<GameplaySession>(); puzzle = Object.FindAnyObjectByType<ColorCipherPuzzle>();
            var oldFocus = InputSystem.settings.backgroundBehavior;
            var oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("ColorCipherValidationKeyboard"); mouse = InputSystem.AddDevice<Mouse>("ColorCipherValidationMouse"); keyboard.MakeCurrent(); mouse.MakeCurrent();
            var spawn = session.player.transform.position; float yaw = session.player.transform.eulerAngles.y;
            bool complete = false;
            Directory.CreateDirectory("Captures/Phase3");
            try
            {
                Check("One gameplay camera", Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1);
                Check("One AudioListener", Object.FindObjectsByType<AudioListener>().Count(a => a.enabled) == 1);
                Check("One EventSystem", Object.FindObjectsByType<EventSystem>().Length == 1);
                Check("Original model has supported HDRP materials", puzzle.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterials.All(m => m != null && m.shader.isSupported)));
                // Play the existing piano through its existing API; the separate Phase2 suite tests its physical clicks too.
                var piano = Object.FindAnyObjectByType<SilentMelodyPiano>();
                if (!session.progress.IsSolved(SilentMelodyPiano.PuzzleId))
                {
                    piano.Interact(session); yield return new WaitForSecondsRealtime(.9f);
                    foreach (int midi in new[] { 60, 64, 67, 62 }) { piano.PlayKey(piano.GetComponentsInChildren<PianoKey>().First(k => k.midiNote == midi)); yield return new WaitForSecondsRealtime(.12f); }
                    session.Close(); yield return new WaitForSecondsRealtime(.9f);
                }
                Check("Puzzle I still awards digit 7", session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId, out var first) && first == 7);
                var target = puzzle.transform.Find("ExamineSketchbook").position;
                Teleport(new Vector3(target.x, .06f, target.z - 1.02f), 0, 0); LookAt(target);
                var interactor = session.player.GetComponent<PlayerInteractor>();
                Check("Sketchbook reachable from clear floor", interactor.Scan() && interactor.Focused == puzzle);
                Check("Exact contextual prompt", session.ui.CurrentPrompt == "Press E to examine the sketchbook");
                var originalPosition = session.player.view.transform.position; var originalRotation = session.player.view.transform.rotation; float fov = session.player.view.fieldOfView;
                PressKey(Key.E); yield return null; KeyUp();
                Check("E opens shared inspection", session.ActiveColorCipher == puzzle && session.IsModal);
                Check("Player controls disabled", !session.player.ControlsEnabled);
                if (session.ActiveColorCipher != puzzle) yield break;
                puzzle.SelectColor("Blue");
                Check("Answers ignored during camera transition", !session.progress.IsSolved(ColorCipherPuzzle.PuzzleId));
                bool cameraClear = true; int movingFrames = 0;
                while (session.IsTransitioning)
                {
                    cameraClear &= !Physics.CheckSphere(session.player.view.transform.position, .035f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                    movingFrames++; yield return null;
                }
                Check("Camera transition spans frames", movingFrames > 1);
                Check("Inspection camera avoids solid geometry", cameraClear);
                Check("Camera reaches sketchbook view", Vector3.Distance(session.player.view.transform.position, puzzle.closeup.position) < .005f);
                Check("Inspection unlocks cursor", Cursor.lockState == CursorLockMode.None && Cursor.visible);
                Check("Readable exact riddle", Object.FindObjectsByType<Text>().Any(t => t.text == "The color that speaks the loudest holds the secret."));
                Check("High resolution study is displayed", Object.FindObjectsByType<Image>().Any(i => i.name == "Botanical illustration" && i.sprite == puzzle.botanicalStudy));
                foreach (var label in new[] { "Red = 2", "Blue = 4", "Yellow = 6", "Green = 8" }) Check("Labeled legend: " + label, Object.FindObjectsByType<Text>().Any(t => t.text == label));
                foreach (var name in new[] { "Red", "Yellow", "Green" })
                {
                    yield return ClickButton("Color " + name);
                    Check(name + " gives exact retry feedback", session.ui.CurrentFeedback == "Not quite. Look closer at the painting.");
                    Check(name + " gives no reward", !session.progress.IsSolved(ColorCipherPuzzle.PuzzleId));
                }
                int events = 0; Action<string, int> onSolved = (id, digit) => { if (id == ColorCipherPuzzle.PuzzleId) events++; };
                session.progress.PuzzleCompleted += onSolved;
                yield return ClickButton("Color Blue");
                Check("Blue awards digit 4", session.progress.TryGetDigit(ColorCipherPuzzle.PuzzleId, out var second) && second == 4);
                Check("Exact completion feedback", session.ui.CurrentFeedback == "Puzzle Solved! Second digit: 4");
                Check("Piano digit 7 is preserved", session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId, out first) && first == 7);
                Check("Completion audio starts", puzzle.audioSource.isPlaying);
                puzzle.SelectColor("Blue"); puzzle.SelectColor("Red");
                Check("No duplicate completion event", events == 1 && session.progress.SolvedCount == 2);
                Check("Solved swatches are disabled", Object.FindObjectsByType<Button>().Where(b => b.name.StartsWith("Color ")).All(b => !b.interactable));
                PressKey(Key.Escape); yield return null; KeyUp(); yield return new WaitForSecondsRealtime(.9f);
                Check("Escape restores shared session", !session.IsModal && session.ActiveColorCipher == null && session.player.ControlsEnabled);
                Check("Camera returns to original pose and FOV", Vector3.Distance(originalPosition, session.player.view.transform.position) < .01f && Quaternion.Angle(originalRotation, session.player.view.transform.rotation) < .1f && Mathf.Abs(fov - session.player.view.fieldOfView) < .01f);
                Check("Gameplay cursor is locked again", Cursor.lockState == CursorLockMode.Locked && !Cursor.visible);
                Check("HUD shows both collected digits", Object.FindObjectsByType<Text>().Any(t => t.name == "Collected digits" && t.text.Contains("I · 7") && t.text.Contains("II · 4")));
                puzzle.Interact(session); yield return new WaitForSecondsRealtime(.9f);
                Check("Reopening preserves completed state", session.ui.CurrentFeedback == "Puzzle Solved! Second digit: 4" && puzzle.Solved);
                yield return ClickButton("Color Blue"); Check("Reopening cannot duplicate reward", events == 1);
                yield return ClickButton("Close button"); yield return new WaitForSecondsRealtime(.9f);
                Check("Close button restores movement", !session.IsModal && session.player.ControlsEnabled);
                session.progress.PuzzleCompleted -= onSolved;
                var obstruction = new GameObject("Temporary sight blocker"); obstruction.transform.position = Vector3.Lerp(session.player.view.transform.position, target, .5f); obstruction.AddComponent<BoxCollider>().size = Vector3.one * .32f;
                Physics.SyncTransforms(); Check("Solid geometry blocks interaction", !interactor.Scan()); Object.Destroy(obstruction); yield return null;
                session.OpenLetter(); yield return new WaitForSecondsRealtime(.35f);
                Check("Original letter still opens", session.IsModal && Object.FindObjectsByType<Text>().Any(t => t.text.Contains("C — E — G — D")));
                session.Close(); yield return null;
                Check("Original letter still closes", !session.IsModal && session.player.ControlsEnabled);
                complete = true; Status = "Finished";
            }
            finally
            {
                KeyUp(); if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (mouse != null) InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = oldFocus; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput;
                UnityEditor.PlayerSettings.runInBackground = restoreBackground; Application.runInBackground = restoreBackground;
                if (!session.IsModal) Teleport(spawn, yaw, 0);
                File.WriteAllText("Captures/Phase3/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { complete, checks }, Newtonsoft.Json.Formatting.Indented));
            }
        }
        IEnumerator ClickButton(string name)
        {
            var button = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == name);
            Check("Button exists: " + name, button != null); if (button == null) yield break;
            var point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null;
            yield return new WaitForSecondsRealtime(.12f);
        }
        void Teleport(Vector3 position, float yaw, float pitch)
        {
            var player = session.player; var cc = player.GetComponent<CharacterController>(); cc.enabled = false;
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); cc.enabled = true;
            player.view.transform.localPosition = new Vector3(0, 1.62f, 0); player.view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            typeof(VintageFirstPersonController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, pitch); Physics.SyncTransforms();
        }
        void LookAt(Vector3 point)
        {
            var d = point - session.player.view.transform.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            session.player.transform.rotation = Quaternion.Euler(0, yaw, 0); session.player.view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            typeof(VintageFirstPersonController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(session.player, pitch);
        }
        void PressKey(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); }
        void KeyUp() { if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, new KeyboardState()); }
        void Check(string name, bool pass)
        {
            checks.Add(new { name, pass }); Status = name + ": " + pass;
            File.WriteAllText("Captures/Phase3/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { complete = false, checks }, Newtonsoft.Json.Formatting.Indented));
            if (!pass) Debug.LogWarning("Color Cipher validation failed: " + name);
        }
    }
}
#endif
