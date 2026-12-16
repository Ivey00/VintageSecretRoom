#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Newtonsoft.Json.Linq;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class FrozenTimePlayChecks : MonoBehaviour
    {
        public static string Status = "Not started";
        public static bool Continue;
        readonly List<object> checks = new List<object>();
        GameplaySession session; FrozenTimePuzzle puzzle; CharacterController cc; PlayerInteractor interactor;
        void Check(string name, bool passed, object detail = null) { checks.Add(new { name, passed, detail }); Write(); }
        void Write() => File.WriteAllText("Captures/Phase6/play-checks.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { status = Status, checks }, Newtonsoft.Json.Formatting.Indented));
        public static void Run() { if (!Application.isPlaying) throw new InvalidOperationException("Play mode required."); new GameObject("FrozenTimePlayChecks_TEMP").AddComponent<FrozenTimePlayChecks>().StartCoroutine("Sequence"); }
        IEnumerator Transition() { for (int i = 0; i < 300 && session.IsTransitioning; i++) yield return null; yield return null; }
        IEnumerator Capture(string status) { Continue = false; Status = status; Write(); while (!Continue) yield return null; }
        void Aim(Vector3 target)
        {
            var view = session.player.view.transform; var direction = target - view.position;
            session.player.transform.rotation = Quaternion.Euler(0, Quaternion.LookRotation(direction).eulerAngles.y, 0);
            float pitch = Quaternion.LookRotation(direction).eulerAngles.x; if (pitch > 180) pitch -= 360; pitch = Mathf.Clamp(pitch, -78, 78);
            typeof(VintageFirstPersonController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(session.player, pitch);
            view.localRotation = Quaternion.Euler(pitch, 0, 0); Physics.SyncTransforms();
        }
        void Place(Vector3 foot, Vector3 target) { cc.enabled = false; session.player.transform.position = foot; cc.enabled = true; session.player.view.transform.localPosition = new Vector3(0, 1.62f, 0); Aim(target); }
        IEnumerator Walk(JToken route)
        {
            session.player.SetControls(false); bool reached = true; float distance = 0; var previous = cc.transform.position;
            foreach (var value in route["points"])
            {
                var point = new Vector3((float)value[0], (float)value[1], (float)value[2]);
                for (int frame = 0; frame < 80; frame++)
                {
                    var delta = point - cc.transform.position; delta.y = 0; if (delta.magnitude < .025f) break;
                    cc.Move(Vector3.ClampMagnitude(delta, .028f) + Vector3.down * .012f); distance += Vector3.Distance(previous, cc.transform.position); previous = cc.transform.position;
                    if (frame == 79) reached = false; yield return null;
                }
                if (!reached) break;
            }
            Check("Actual CharacterController.Move route " + route["target"], reached, new { distance, end = cc.transform.position.ToString("F4") }); session.player.SetControls(true);
        }
        IEnumerator Sequence()
        {
            var oldBackground = UnityEditor.PlayerSettings.runInBackground; UnityEditor.PlayerSettings.runInBackground = true; Application.runInBackground = true;
            var oldFocus = InputSystem.settings.backgroundBehavior; var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>(); keyboard.MakeCurrent(); mouse.MakeCurrent();
            try
            {
                Status = "Running"; session = Object.FindAnyObjectByType<GameplaySession>(); puzzle = Object.FindAnyObjectByType<FrozenTimePuzzle>(); cc = session.player.GetComponent<CharacterController>(); interactor = Object.FindAnyObjectByType<PlayerInteractor>();
                var routes = JObject.Parse(File.ReadAllText("Captures/Phase6/access-routes.json"))["routes"].ToArray();
                Check("One shared inventory camera and EventSystem", Object.FindObjectsByType<InventoryManager>().Length == 1 && Object.FindObjectsByType<Camera>().Length == 1 && Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1);
                Check("Unchanged realistic capsule", Mathf.Approximately(cc.radius, .23f) && Mathf.Approximately(cc.height, 1.75f) && Mathf.Approximately(cc.skinWidth, .025f));
                Check("Incorrect initial time and actual angles", puzzle.hands.Hours == 10 && puzzle.hands.Minutes == 40 && Mathf.Abs(Mathf.DeltaAngle(puzzle.hands.hourPivot.localEulerAngles.y, 320)) < .01f && Mathf.Abs(Mathf.DeltaAngle(puzzle.hands.minutePivot.localEulerAngles.y, 240)) < .01f);
                Check("Original independent hand geometry", puzzle.hands.hourPivot.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount == 148 && puzzle.hands.minutePivot.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount == 158);
                yield return Walk(routes[0]); Aim(puzzle.book.interactionZone.bounds.center);
                Check("Reachable book exact prompt", interactor.Scan() && interactor.Focused == puzzle.book && session.ui.CurrentPrompt == "Press E to examine the mysterious book");
                var returnPosition = session.player.view.transform.position; var returnRotation = session.player.view.transform.rotation;
                puzzle.book.Interact(session); yield return Transition();
                Check("Book shared modal freezes controls", session.ActiveFrozenTime == puzzle.book && session.IsModal && !session.player.ControlsEnabled);
                var lens = Object.FindAnyObjectByType<MagnifyingGlassInspection>(); lens.Activate(); Check("Readable layer unavailable without loupe", !lens.LensActive && !lens.lens.gameObject.activeSelf);
                yield return Capture("Book without loupe"); session.Close(); yield return Transition();
                Check("Book close restores camera and movement", !session.IsModal && session.player.ControlsEnabled && Vector3.Distance(session.player.view.transform.position, returnPosition) < .001f && Quaternion.Angle(session.player.view.transform.rotation, returnRotation) < .1f);
                yield return Walk(routes[1]); Aim(puzzle.magnifier.GetComponentInChildren<Collider>().bounds.center);
                Check("Reachable loupe exact prompt", interactor.Scan() && interactor.Focused == puzzle.magnifier && session.ui.CurrentPrompt == "Press E to collect the magnifying glass");
                int fragments = session.inventory.FragmentCount; bool key = session.inventory.HasKey;
                puzzle.magnifier.Interact(session); for (int i = 0; i < 60 && puzzle.magnifier.gameObject.activeSelf; i++) yield return null;
                Check("Shared inventory collects loupe and hides world object", puzzle.HasMagnifier && !puzzle.magnifier.gameObject.activeSelf);
                Check("Existing key and fragment state preserved", fragments == session.inventory.FragmentCount && key == session.inventory.HasKey);
                Check("Duplicate loupe rejected", !session.inventory.TryCollect(puzzle.magnifier));
                session.OpenInventory(); yield return null; Check("Existing inventory has loupe icon", session.ui.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.name == "Loupe inventory state" && t.text.Contains("Found"))); session.Close(); yield return null;
                puzzle.book.Interact(session); yield return Transition(); lens = Object.FindAnyObjectByType<MagnifyingGlassInspection>(); lens.Activate(); lens.MoveLens(new Vector2(-150, 90));
                Check("Collected loupe reveals exact clue through circular mask", lens.LensActive && lens.readableText.GetComponent<TMPro.TextMeshProUGUI>().text == FrozenTimePuzzle.Inscription && lens.readableText.GetComponentInParent<UnityEngine.UI.Mask>() != null);
                var oldLens = lens.lens.anchoredPosition; lens.MoveLens(new Vector2(130, -50)); Check("Lens moves with page-registered text", Vector2.Distance(oldLens, lens.lens.anchoredPosition) > 100 && Vector2.Distance(lens.readableText.anchoredPosition, lens.inscriptionAnchor - lens.lens.anchoredPosition) < .01f);
                lens.MoveLens(new Vector2(0, 90)); yield return Capture("Book with lens"); session.Close(); yield return Transition();
                yield return Walk(routes[2]); Aim(puzzle.watch.interactionZone.bounds.center); Check("Reachable watch exact prompt", interactor.Scan() && interactor.Focused == puzzle.watch && session.ui.CurrentPrompt == "Press E to examine the antique watch");
                puzzle.watch.Interact(session); yield return Transition(); Check("Watch inspection camera aligned", session.ActiveFrozenTime == puzzle.watch && !session.player.ControlsEnabled && Vector3.Distance(session.player.view.transform.position, puzzle.watch.closeup.position) < .001f);
                Check("Incorrect answer allows retry without reward", !puzzle.Confirm() && !puzzle.Solved && session.ui.CurrentFeedback == "Time remains frozen. Look closer at the clue."); session.OpenInventory(); Check("Modal rejects conflicting inventory", !session.InventoryOpen && session.ActiveFrozenTime == puzzle.watch);
                for (int i = 0; i < 4; i++) { Check("Hour adjustment " + i, puzzle.AdjustHour(-1)); while (puzzle.hands.IsMoving) yield return null; }
                for (int i = 0; i < 5; i++) { Check("Minute adjustment " + i, puzzle.AdjustMinute(-1)); while (puzzle.hands.IsMoving) yield return null; }
                Check("Correct hour includes minute offset", puzzle.hands.Hours == 6 && puzzle.hands.Minutes == 15 && Mathf.Abs(Mathf.DeltaAngle(puzzle.hands.hourPivot.localEulerAngles.y, 187.5f)) < .01f && Mathf.Abs(Mathf.DeltaAngle(puzzle.hands.minutePivot.localEulerAngles.y, 90)) < .01f);
                Check("Confirmation registers fifth digit", puzzle.Confirm() && session.progress.TryGetDigit(FrozenTimePuzzle.PuzzleId, out int digit) && digit == 6);
                int solved = session.progress.SolvedCount; Check("Duplicate reward prevented", !puzzle.Confirm() && session.progress.SolvedCount == solved); for (int i = 0; i < 110; i++) yield return null;
                Check("Activation keeps validated hand settings", puzzle.hands.Hours == 6 && puzzle.hands.Minutes == 15 && Mathf.Abs(Mathf.DeltaAngle(puzzle.hands.hourPivot.localEulerAngles.y, 187.5f)) < .01f);
                yield return Capture("Watch solved"); session.Close(); yield return Transition(); puzzle.watch.Interact(session); yield return Transition(); Check("Solved watch reopens unchanged and rejects editing", puzzle.Solved && !puzzle.AdjustHour(1) && !puzzle.AdjustMinute(1) && puzzle.hands.Hours == 6 && puzzle.hands.Minutes == 15); session.Close(); yield return Transition();
                puzzle.book.Interact(session); yield return null; session.Close(); yield return Transition(); Check("Close during entry restores movement", !session.IsModal && session.player.ControlsEnabled);
                var root = puzzle.watch.transform; var localCamera = puzzle.watch.closeup.localPosition; var oldPosition = root.position; var oldRotation = root.rotation; root.SetPositionAndRotation(oldPosition + new Vector3(.2f, 0, .1f), Quaternion.Euler(0, 27, 0)); Physics.SyncTransforms(); Check("Watch spatial rig follows relocated root", Vector3.Distance(puzzle.watch.closeup.position, root.TransformPoint(localCamera)) < .001f && puzzle.hands.hourPivot.IsChildOf(root) && puzzle.hands.minutePivot.IsChildOf(root)); root.SetPositionAndRotation(oldPosition, oldRotation); Physics.SyncTransforms();
                Place(new Vector3(3.4f, .06f, 3.12f), puzzle.book.lookAtTarget.position); session.player.SetControls(false); for (int i = 0; i < 70; i++) { cc.Move(new Vector3(.025f, -.01f, 0)); yield return null; } Check("Solid desk blocks actual controller movement", cc.transform.position.x < 3.85f, cc.transform.position.ToString()); session.player.SetControls(true);
                var piano = Object.FindAnyObjectByType<SilentMelodyPiano>(); piano.Interact(session); yield return Transition(); foreach (int midi in new[] { 60, 64, 67, 62 }) piano.PlayKey(piano.GetComponentsInChildren<PianoKey>().Single(k => k.midiNote == midi)); Check("Puzzle I original melody", session.progress.IsSolved(SilentMelodyPiano.PuzzleId)); session.Close(); yield return Transition();
                var color = Object.FindAnyObjectByType<ColorCipherPuzzle>(); color.Interact(session); yield return Transition(); color.SelectColor("Blue"); Check("Puzzle II original solution", color.Solved); session.Close(); yield return Transition();
                var chess = Object.FindAnyObjectByType<ChessboardPuzzle>(); chess.Interact(session); yield return Transition(); var from = session.player.view.transform.position; var target = chess.knight.GetComponentInChildren<Renderer>().bounds.center; chess.TryClick(new Ray(from, (target - from).normalized)); chess.TryMove(new Vector2Int(4, 1)); while (chess.IsMoving) yield return null; Check("Puzzle III original knight solution", chess.Solved); session.Close(); yield return Transition();
                var chest = Object.FindAnyObjectByType<AntiqueChestInteraction>(); session.inventory.Find(InventoryManager.KeyId).Interact(session); yield return null; chest.Interact(session); while (chest.IsAnimating) yield return null; Check("Existing hinged chest opens", chest.IsOpen && chest.hiddenFragment.gameObject.activeSelf);
                foreach (var fragment in session.inventory.catalog.Where(i => i.fragment != null)) fragment.Interact(session); for (int i = 0; i < 40; i++) yield return null;
                var painting = Object.FindAnyObjectByType<LostMasterpiecePuzzle>(); painting.Interact(session); yield return Transition(); foreach (var slot in painting.slots.OrderBy(s => s.index)) { painting.SelectFragment(slot.expectedItemId); var origin = session.player.view.transform.position; painting.TryClick(new Ray(origin, (slot.transform.position - origin).normalized)); while (painting.IsMoving) yield return null; }
                Check("Puzzle IV original assembly", painting.Solved && session.inventory.PlacedCount == 3 && session.inventory.FragmentCount == 3); session.Close(); yield return Transition();
                Check("Loupe retained with key fragments and all five puzzle rewards", puzzle.HasMagnifier && session.inventory.HasKey && session.progress.SolvedCount == 5);
                Check("Furniture collision correction preserved", GameObject.Find("Gameplay/EnvironmentCollision/Furniture_sofa_big/AccurateCollisionMeshes") != null && !GameObject.Find("Gameplay/EnvironmentCollision/Furniture_sofa_big").GetComponent<BoxCollider>().enabled);
                Status = "Complete"; Write();
            }
            finally { InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse); InputSystem.settings.backgroundBehavior = oldFocus; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor; UnityEditor.PlayerSettings.runInBackground = oldBackground; Application.runInBackground = oldBackground; }
        }
    }
}
#endif
