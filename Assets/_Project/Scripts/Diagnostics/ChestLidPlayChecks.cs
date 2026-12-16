#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class ChestLidPlayChecks:MonoBehaviour
    {
        readonly List<object> checks=new List<object>();
        public static string Status="Not started";
        public static bool ContinueAfterOpenCapture;
        GameplaySession session;AntiqueChestInteraction chest;InventoryManager inventory;
        Keyboard keyboard;Mouse mouse;bool oldBackground;
        public static void Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play mode required.");
            bool old=UnityEditor.PlayerSettings.runInBackground;UnityEditor.PlayerSettings.runInBackground=true;Application.runInBackground=true;
            ContinueAfterOpenCapture=false;new GameObject("Temporary chest lid validation").AddComponent<ChestLidPlayChecks>().oldBackground=old;
        }
        void Check(string name,bool result,object details=null){checks.Add(new{name,passed=result,details});Status=name;Write(false);}
        void Write(bool complete){File.WriteAllText("Captures/ChestFix/play-checks.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{complete,status=Status,inputMethod="Production first-hit interactor and existing interaction methods; view pitch clamped to the actual controller limit of 78 degrees.",checks},Newtonsoft.Json.Formatting.Indented));}
        float Place(Vector3 foot,Vector3 target)
        {
            var player=session.player;var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=foot;cc.enabled=true;player.view.transform.localPosition=new Vector3(0,1.62f,0);
            var angles=Quaternion.LookRotation(target-player.view.transform.position).eulerAngles;float desired=angles.x>180?angles.x-360:angles.x;float pitch=Mathf.Clamp(desired,-78,78);
            player.transform.rotation=Quaternion.Euler(0,angles.y,0);player.view.transform.localRotation=Quaternion.Euler(pitch,0,0);typeof(VintageFirstPersonController).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(player,pitch);Physics.SyncTransforms();return desired;
        }
        IEnumerator Transition(){while(session.IsTransitioning)yield return null;yield return null;}
        IEnumerator Start()
        {
            session=Object.FindAnyObjectByType<GameplaySession>();inventory=session.inventory;chest=Object.FindAnyObjectByType<AntiqueChestInteraction>();
            var oldFocus=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard=InputSystem.AddDevice<Keyboard>("ChestFixKeyboard");mouse=InputSystem.AddDevice<Mouse>("ChestFixMouse");keyboard.MakeCurrent();mouse.MakeCurrent();
            try
            {
                var rootPos=chest.transform.position;var rootRot=chest.transform.rotation;var body=chest.transform.Find("HingedChestBody");var bodyPos=body.position;var bodyRot=body.rotation;var hingePosition=chest.lidPivot.position;var closed=chest.lidPivot.localRotation;
                var fragment=chest.hiddenFragment;
                Check("Correct project and main scene",Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets")&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="VintageRoom_Main");
                Check("Original cabinet and volume colliders inactive",!chest.transform.Find("OriginalCabinet_Preserved").gameObject.activeInHierarchy);
                Check("Independent rear hinge and solid lid",chest.lidPivot.GetComponentInChildren<BoxCollider>()!=null&&Mathf.Abs(chest.lidPivot.localPosition.z+.278165f)<.00001f);
                Check("Closed chest conceals fragment",!chest.IsOpen&&!fragment.gameObject.activeSelf&&!fragment.CanCollect);
                foreach(var item in inventory.catalog.Where(i=>i.fragment!=null&&i.requiredChest==null)){inventory.TryCollect(item);item.gameObject.SetActive(false);}
                Check("Reproduced two-fragment inventory with no key",inventory.FragmentCount==2&&!inventory.HasKey);
                Place(new Vector3(6.15f,.06f,10.50f),chest.transform.position+Vector3.up*.35f);var interactor=session.player.GetComponent<PlayerInteractor>();Check("Closed chest reachable via actual interactor",interactor.Scan()&&interactor.Focused==chest);chest.Interact(session);
                Check("Without key remains physically and logically locked",!chest.IsAnimating&&!chest.IsOpen&&Quaternion.Angle(closed,chest.lidPivot.localRotation)<.001f);
                Check("Exact locked feedback",session.ui.GetComponentsInChildren<Text>().Any(t=>t.text=="The chest is locked. Find the key."));
                fragment.Interact(session);Check("Closed chest rejects third-fragment collection",!inventory.Contains(fragment.itemId)&&!inventory.TryCollect(fragment));
                var key=inventory.Find(InventoryManager.KeyId);Place(new Vector3(3.15f,.06f,3.50f),key.transform.position);Check("Existing key still has reachable pickup ray",interactor.Scan()&&interactor.Focused==key);interactor.Focused.Interact(session);while(key.gameObject.activeSelf)yield return null;
                Check("Key collection preserved and count still 2/3",inventory.HasKey&&inventory.FragmentCount==2);
                Place(new Vector3(6.15f,.06f,10.50f),chest.transform.position+Vector3.up*.40f);chest.Interact(session);Check("Key initiates one physical opening coroutine",chest.IsAnimating&&!chest.IsOpen);chest.Interact(session);
                bool moved=false,hiddenUntilEnd=true,stationary=true;int frames=0;
                while(chest.IsAnimating){frames++;moved|=Quaternion.Angle(closed,chest.lidPivot.localRotation)>8;hiddenUntilEnd &= !fragment.gameObject.activeSelf;stationary &= Vector3.Distance(body.position,bodyPos)<.00001f&&Quaternion.Angle(body.rotation,bodyRot)<.001f;yield return null;}
                Check("Lid visibly rotates smoothly over multiple frames",moved&&frames>4,frames);
                Check("Lid reaches and retains 100-degree open angle",Mathf.Abs(Quaternion.Angle(closed,chest.lidPivot.localRotation)-100)<.01f);
                Check("Rear hinge point stays fixed",Vector3.Distance(hingePosition,chest.lidPivot.position)<.00001f);
                Check("Chest root and body never rotate or move",stationary&&Vector3.Distance(rootPos,chest.transform.position)<.00001f&&Quaternion.Angle(rootRot,chest.transform.rotation)<.001f);
                Check("Fragment stays hidden until physical opening ends",hiddenUntilEnd&&chest.IsOpen&&fragment.gameObject.activeSelf&&fragment.CanCollect);
                Check("Fragment is raised into the visible interior",fragment.transform.position.y>.35f&&fragment.transform.position.y<.38f);
                var lidCollider=chest.lidPivot.GetComponentInChildren<BoxCollider>();var bounds=lidCollider.bounds;
                var blocking=Physics.OverlapBox(bounds.center,bounds.extents,Quaternion.identity,~(1<<2),QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(chest.transform)).Where(c=>{Vector3 dir;float distance;return Physics.ComputePenetration(lidCollider,lidCollider.transform.position,lidCollider.transform.rotation,c,c.transform.position,c.transform.rotation,out dir,out distance)&&distance>.001f;}).Select(c=>c.name).ToArray();
                Check("Open lid clears nearby window and furniture",blocking.Length==0,blocking);
                foreach(var foot in new[]{new Vector3(6.15f,.06f,10.94f),new Vector3(5.90f,.06f,10.80f),new Vector3(6.40f,.06f,10.80f)})
                {
                    float pitch=Place(foot,fragment.transform.position);bool focused=interactor.Scan()&&interactor.Focused==fragment;
                    Check("Fragment reachable within real look limit from "+foot.ToString(),pitch<=78&&focused,new{requiredPitch=pitch,prompt=session.ui.CurrentPrompt});
                }
                Place(new Vector3(6.15f,.06f,10.94f),fragment.transform.position);interactor.Scan();Check("Exact fragment prompt at natural close position",session.ui.CurrentPrompt=="Press E to collect the painting fragment");
                Check("No unlock alone grants third fragment",inventory.FragmentCount==2);
                Status="Open capture ready";Write(false);while(!ContinueAfterOpenCapture)yield return null;
                Check("Open state survives idle and repeated chest interaction",chest.IsOpen&&!chest.IsAnimating&&Mathf.Abs(Quaternion.Angle(closed,chest.lidPivot.localRotation)-100)<.01f);chest.Interact(session);Check("Repeated unlock does not restart animation",!chest.IsAnimating);
                Place(new Vector3(6.15f,.06f,10.94f),fragment.transform.position);Check("Production scan still selects actual fragment",interactor.Scan()&&interactor.Focused==fragment);interactor.Focused.Interact(session);while(fragment.gameObject.activeSelf)yield return null;
                Check("Separate fragment collection changes 2/3 to 3/3",inventory.FragmentCount==3&&inventory.Contains(fragment.itemId));fragment.Interact(session);Check("Duplicate collection blocked",inventory.FragmentCount==3);
                var puzzle=Object.FindAnyObjectByType<LostMasterpiecePuzzle>();Place(new Vector3(5.45f,.06f,9.2f),puzzle.lookAtTarget.position);puzzle.Interact(session);yield return Transition();
                foreach(var slot in puzzle.slots.OrderBy(s=>s.index)){Check("Original fragment selectable for slot "+slot.index,puzzle.SelectFragment(slot.expectedItemId));var origin=session.player.view.transform.position;Check("Original assembly ray accepts slot "+slot.index,puzzle.TryClick(new Ray(origin,(slot.transform.position-origin).normalized)));while(puzzle.IsMoving)yield return null;yield return null;}
                Check("Original painting completes with digit 9",inventory.PlacedCount==3&&session.progress.TryGetDigit(LostMasterpiecePuzzle.PuzzleId,out var digit)&&digit==9);session.Close();yield return Transition();
                var piano=Object.FindAnyObjectByType<SilentMelodyPiano>();piano.Interact(session);yield return Transition();foreach(int midi in new[]{60,64,67,62})piano.PlayKey(piano.GetComponentsInChildren<PianoKey>().Single(k=>k.midiNote==midi));Check("Puzzle I keeps melody reward",session.progress.IsSolved(SilentMelodyPiano.PuzzleId));session.Close();yield return Transition();
                var color=Object.FindAnyObjectByType<ColorCipherPuzzle>();color.Interact(session);yield return Transition();color.SelectColor("Blue");Check("Puzzle II keeps original solution",color.Solved);session.Close();yield return Transition();
                var chess=Object.FindAnyObjectByType<ChessboardPuzzle>();chess.Interact(session);yield return Transition();var from=session.player.view.transform.position;var target=chess.knight.GetComponentInChildren<Renderer>().bounds.center;chess.TryClick(new Ray(from,(target-from).normalized));chess.TryMove(new Vector2Int(4,1));while(chess.IsMoving)yield return null;Check("Puzzle III keeps original knight solution",chess.Solved);session.Close();yield return Transition();
                Check("Four puzzle progress entries retained",session.progress.SolvedCount==4);Status="Complete";Write(true);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);InputSystem.settings.backgroundBehavior=oldFocus;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;UnityEditor.PlayerSettings.runInBackground=oldBackground;Application.runInBackground=oldBackground;
            }
        }
    }
}
#endif
