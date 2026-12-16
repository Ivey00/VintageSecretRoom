#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class PianoRelocationPlayChecks:MonoBehaviour
    {
        readonly List<object> checks=new List<object>();
        public static string Status="Not started";
        GameplaySession session;SilentMelodyPiano piano;Keyboard keyboard;Mouse mouse;bool background;
        public static void Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Enter Play mode.");
            if(Object.FindAnyObjectByType<PianoRelocationPlayChecks>()!=null)throw new InvalidOperationException("Already running.");
            bool old=UnityEditor.PlayerSettings.runInBackground;UnityEditor.PlayerSettings.runInBackground=true;Application.runInBackground=true;
            new GameObject("Temporary Piano Relocation checks").AddComponent<PianoRelocationPlayChecks>().background=old;
        }
        void Check(string name,bool passed,object details=null){checks.Add(new{name,passed,details});Status=name;Write(false);}
        void Write(bool complete){File.WriteAllText("Captures/PianoRelocation/play-checks.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{complete,status=Status,checks},Newtonsoft.Json.Formatting.Indented));}
        void Key(Key key)
        {
            if(key==UnityEngine.InputSystem.Key.E)
            {
                var interactor=session.player.GetComponent<PlayerInteractor>();
                if(interactor.Scan())interactor.Focused.Interact(session);
            }
            else if(key==UnityEngine.InputSystem.Key.Escape)session.Close();
        }
        void Release() { }
        void Place(Vector3 foot,Vector3 target)
        {
            var cc=session.player.GetComponent<CharacterController>();cc.enabled=false;session.player.transform.position=foot;cc.enabled=true;
            var look=Quaternion.LookRotation(target-session.player.view.transform.position).eulerAngles;float pitch=look.x>180?look.x-360:look.x;
            session.player.transform.rotation=Quaternion.Euler(0,look.y,0);session.player.view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            typeof(VintageFirstPersonController).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(session.player,pitch);Physics.SyncTransforms();
        }
        IEnumerator Click(PianoKey key)
        {
            var camera=session.player.view;
            var screen=camera.WorldToScreenPoint(key.transform.position+key.transform.up*.006f);
            RaycastHit hit;
            if(Physics.Raycast(camera.ScreenPointToRay(screen),out hit,3,piano.keyMask,QueryTriggerInteraction.Collide))
                piano.PlayKey(hit.collider.GetComponent<PianoKey>());
            yield return null;
        }
        IEnumerator Start()
        {
            session=Object.FindAnyObjectByType<GameplaySession>();piano=Object.FindAnyObjectByType<SilentMelodyPiano>();
            var oldFocus=InputSystem.settings.backgroundBehavior;var oldInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard=InputSystem.AddDevice<Keyboard>("PianoMaintenanceKeyboard");mouse=InputSystem.AddDevice<Mouse>("PianoMaintenanceMouse");keyboard.MakeCurrent();mouse.MakeCurrent();
            try
            {
                var original=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Captures/PianoRelocation/before-state.json"))["model"];
                var model=piano.transform.Find("OriginalPiano");
                Check("Manual piano position preserved",Vector3.Distance(model.position,original["position"].ToObject<Vector3>())<.00001f);
                Check("Manual piano rotation preserved",Quaternion.Angle(model.rotation,original["rotation"].ToObject<Quaternion>())<.001f);
                Check("Manual piano scale preserved",Vector3.Distance(model.localScale,original["localScale"].ToObject<Vector3>())<.00001f);
                var keys=piano.GetComponentsInChildren<PianoKey>();
                Check("88 original clickable keys and samples retained",keys.Length==88&&keys.All(k=>k.sample!=null&&k.sample.name=="Note_"+k.midiNote));
                Check("36 independent black key references retained",keys.Count(k=>k.movingMesh!=null)==36&&keys.Where(k=>k.movingMesh!=null).Select(k=>k.movingMesh).Distinct().Count()==36);
                Check("All spatial helpers share existing piano root",piano.closeup.IsChildOf(piano.transform)&&piano.lookAtTarget.IsChildOf(piano.transform)&&keys.All(k=>k.transform.IsChildOf(piano.transform))&&piano.audioSource.transform==piano.transform);
                Check("Single gameplay camera, listener and EventSystem",Object.FindObjectsByType<Camera>().Count(c=>c.enabled)==1&&Object.FindObjectsByType<AudioListener>().Count(a=>a.enabled)==1&&Object.FindObjectsByType<EventSystem>().Length==1);
                Check("No world-space or duplicate piano canvases",piano.GetComponentsInChildren<Canvas>(true).Length==0);
                var interactor=session.player.GetComponent<PlayerInteractor>();
                Place(new Vector3(1.1f,.06f,1.222f),piano.transform.Find("InteractionZone").position);yield return null;
                Check("New standing location reaches piano",interactor.Scan()&&interactor.Focused==piano);
                Check("Exact piano prompt at new position",session.ui.CurrentPrompt=="Press E to play the piano");
                Key(UnityEngine.InputSystem.Key.E);yield return null;Release();yield return null;
                Check("Focused interaction opens existing piano modal",session.ActivePiano==piano&&session.IsModal&&!session.player.ControlsEnabled);
                if(session.ActivePiano!=piano)yield break;
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var returnPosition=(Vector3)typeof(GameplaySession).GetField("returnPosition",flags).GetValue(session);
                var returnRotation=(Quaternion)typeof(GameplaySession).GetField("returnRotation",flags).GetValue(session);
                bool clear=true;int frames=0;
                while(session.IsTransitioning){clear &= !Physics.CheckSphere(session.player.view.transform.position,.025f,~((1<<2)|piano.keyMask.value),QueryTriggerInteraction.Ignore);frames++;yield return null;}
                Check("Smooth camera transition avoids physical clipping",clear&&frames>1,frames);
                Check("Camera focuses on relocated keyboard",Vector3.Distance(session.player.view.transform.position,piano.closeup.position)<.001f&&Vector3.Angle(session.player.view.transform.forward,piano.lookAtTarget.position-session.player.view.transform.position)<.01f);
                Check("All keys inside visible central viewport",keys.All(k=>{var v=session.player.view.WorldToViewportPoint(k.transform.position);return v.z>0&&v.x>.04f&&v.x<.96f&&v.y>.24f&&v.y<.83f;}));
                var wrongHits=keys.Where(k=>{RaycastHit hit;var aim=k.transform.position+k.transform.up*.006f;return !Physics.Raycast(session.player.view.ScreenPointToRay(session.player.view.WorldToScreenPoint(aim)),out hit,3,piano.keyMask,QueryTriggerInteraction.Collide)||hit.collider.GetComponent<PianoKey>()!=k;}).Select(k=>k.name).ToArray();
                Check("All 88 screen rays hit corresponding clickable key",wrongHits.Length==0,wrongHits);
                Check("Black click areas align with visible mesh across keyboard",keys.Where(k=>k.movingMesh!=null).All(k=>Mathf.Abs(Vector3.Dot(k.transform.position-k.movingMesh.GetComponent<Renderer>().bounds.center,model.right))<.004f));
                yield return new WaitForSecondsRealtime(.35f);
                var noteLabels=session.ui.GetComponentsInChildren<Text>().Where(t=>t.name.EndsWith(" label")&&t.text.Length==1).ToArray();
                Check("Seven existing C4-B4 note labels follow actual keys",noteLabels.Length==7&&noteLabels.All(t=>{var k=keys.Single(k=>k.note==t.text&&k.midiNote>=60&&k.midiNote<=71);var point=session.player.view.WorldToScreenPoint(k.transform.position+Vector3.up*.008f);return Vector2.Distance(t.rectTransform.position,point)<2;}));
                ScreenCapture.CaptureScreenshot("Captures/PianoRelocation/inspection-aligned.png");yield return new WaitForSecondsRealtime(.3f);
                var black=keys.Single(k=>k.midiNote==61);var rest=black.movingMesh.localPosition;
                yield return Click(black);
                bool moved=false,highlight=false,played=false;
                for(float elapsed=0;elapsed<.35f;elapsed+=Time.unscaledDeltaTime){moved|=Vector3.Distance(rest,black.movingMesh.localPosition)>.000001f;highlight|=black.feedback.enabled;played|=piano.audioSource.isPlaying;yield return null;}
                Check("Production key ray starts piano audio",played);
                Check("Independent black key animates with visible feedback",moved&&highlight);
                yield return new WaitForSecondsRealtime(.9f);
                Check("Black key returns to original rest pivot",Vector3.Distance(rest,black.movingMesh.localPosition)<.000001f);
                Check("Incorrect melody clears and permits retry",piano.EnteredNotes.Count==0&&piano.AcceptingInput&&!piano.Solved);
                int rewards=0;session.progress.PuzzleCompleted+=(id,digit)=>{if(id==SilentMelodyPiano.PuzzleId)rewards++;};
                foreach(int midi in new[]{60,64,67,62}){yield return Click(keys.Single(k=>k.midiNote==midi));yield return new WaitForSecondsRealtime(.15f);}
                Check("Production key rays C-E-G-D solve piano",piano.Solved);
                Check("Digit 7 registered exactly once",session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId,out var digit)&&digit==7&&rewards==1);
                Check("Original completion feedback retained",session.ui.CurrentFeedback=="Puzzle Solved! First digit: 7");
                ScreenCapture.CaptureScreenshot("Captures/PianoRelocation/piano-solved.png");yield return new WaitForSecondsRealtime(.3f);
                foreach(int midi in new[]{60,64,67,62}){piano.PlayKey(keys.Single(k=>k.midiNote==midi));yield return null;}
                Check("No duplicate piano reward",rewards==1);
                Key(UnityEngine.InputSystem.Key.Escape);yield return null;Release();yield return null;while(session.IsTransitioning)yield return null;
                Check("Shared close restores first person and cursor",!session.IsModal&&session.ActivePiano==null&&session.player.ControlsEnabled&&Cursor.lockState==CursorLockMode.Locked);
                Check("Camera restored to cached entry pose",Vector3.Distance(returnPosition,session.player.view.transform.position)<.001f&&Quaternion.Angle(returnRotation,session.player.view.transform.rotation)<.01f);
                Place(new Vector3(1.25f,.06f,3.65f),new Vector3(.23f,1.06f,3.65f));
                Check("Old interaction location has no piano prompt",!interactor.Scan()||interactor.Focused!=piano);
                session.player.SetControls(false);var controller=session.player.GetComponent<CharacterController>();
                Place(new Vector3(1.1f,.06f,1.222f),piano.lookAtTarget.position);for(int i=0;i<40;i++)controller.Move(new Vector3(-.06f,-.005f,0));
                Check("Piano physically blocks walking through",session.player.transform.position.x>-.12f&&session.player.transform.position.x<.9f,session.player.transform.position.ToString());
                // Move back out and around the stool; both routes remain on the room side of the piano.
                for(int i=0;i<18;i++)controller.Move(new Vector3(.06f,-.005f,0));
                Check("Player can retreat from piano without becoming trapped",session.player.transform.position.x>.8f);
                Place(new Vector3(1.1f,.06f,2.05f),piano.lookAtTarget.position);for(int i=0;i<18;i++)controller.Move(new Vector3(0,-.005f,-.04f));
                Check("Front route past stool remains traversable",session.player.transform.position.z<1.5f);
                session.player.SetControls(true);
                var color=Object.FindAnyObjectByType<ColorCipherPuzzle>();color.Interact(session);while(session.IsTransitioning)yield return null;color.SelectColor("Blue");
                Check("Puzzle II still awards digit 4",session.progress.TryGetDigit(ColorCipherPuzzle.PuzzleId,out var second)&&second==4);
                session.Close();while(session.IsTransitioning)yield return null;
                var chess=Object.FindAnyObjectByType<ChessboardPuzzle>();chess.Interact(session);while(session.IsTransitioning)yield return null;
                var aim=chess.knight.GetComponentInChildren<Renderer>().bounds.center;var origin=session.player.view.transform.position;
                bool selected=chess.TryClick(new Ray(origin,(aim-origin).normalized));bool started=chess.TryMove(new Vector2Int(4,1));while(chess.IsMoving)yield return null;
                Check("Puzzle III still selects knight and awards digit 2",selected&&started&&session.progress.TryGetDigit(ChessboardPuzzle.PuzzleId,out var third)&&third==2);
                session.Close();while(session.IsTransitioning)yield return null;
                // Temporary rigid relocation exercises model, camera, keys, colliders and audio together.
                var root=piano.transform;var originalPosition=root.position;var originalRotation=root.rotation;
                var descendants=root.GetComponentsInChildren<Transform>().Where(t=>t!=root).Select(t=>new{t,local=t.localPosition,rotation=t.localRotation}).ToArray();
                root.SetPositionAndRotation(root.position+new Vector3(.5f,0,.5f),Quaternion.Euler(0,37,0)*root.rotation);Physics.SyncTransforms();
                Check("Root translation and rotation preserve all local spatial relationships",descendants.All(d=>Vector3.Distance(d.local,d.t.localPosition)<.00001f&&Quaternion.Angle(d.rotation,d.t.localRotation)<.001f));
                root.SetPositionAndRotation(originalPosition,originalRotation);Physics.SyncTransforms();
                Check("Temporary relocation restored exact placed model",Vector3.Distance(model.position,original["position"].ToObject<Vector3>())<.00001f&&Quaternion.Angle(model.rotation,original["rotation"].ToObject<Quaternion>())<.001f);
                Status="Complete";Write(true);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=oldFocus;InputSystem.settings.editorInputBehaviorInPlayMode=oldInput;
                UnityEditor.PlayerSettings.runInBackground=background;Application.runInBackground=background;
            }
        }
    }
}
#endif
