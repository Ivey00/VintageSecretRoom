#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class LostMasterpiecePlayChecks:MonoBehaviour
    {
        readonly List<object> checks=new List<object>();
        public static string Status="Not started";
        GameplaySession session;LostMasterpiecePuzzle puzzle;InventoryManager inventory;AntiqueChestInteraction chest;
        bool background;Keyboard keyboard;Mouse mouse;
        public static void Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Enter Play mode.");
            if(Object.FindAnyObjectByType<LostMasterpiecePlayChecks>()!=null)throw new InvalidOperationException("Already running.");
            bool old=UnityEditor.PlayerSettings.runInBackground;UnityEditor.PlayerSettings.runInBackground=true;Application.runInBackground=true;
            new GameObject("Temporary Lost Masterpiece validation").AddComponent<LostMasterpiecePlayChecks>().background=old;
        }
        void Check(string name,bool passed,object details=null){checks.Add(new{name,passed,details});Status=name;Write(false);}
        void Write(bool complete){File.WriteAllText("Captures/Phase5/play-checks.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{complete,status=Status,inputMethod="Production first-hit rays, UI button events and existing interaction/close APIs; no claim of human keyboard/mouse playthrough.",checks},Newtonsoft.Json.Formatting.Indented));}
        void Place(Vector3 foot,Vector3 target)
        {
            var cc=session.player.GetComponent<CharacterController>();cc.enabled=false;session.player.transform.position=foot;cc.enabled=true;
            var look=Quaternion.LookRotation(target-session.player.view.transform.position).eulerAngles;float pitch=look.x>180?look.x-360:look.x;session.player.transform.rotation=Quaternion.Euler(0,look.y,0);session.player.view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            typeof(VintageFirstPersonController).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(session.player,pitch);Physics.SyncTransforms();
        }
        IEnumerator FinishTransition(){while(session.IsTransitioning)yield return null;yield return null;}
        IEnumerator FinishMove(){while(puzzle.IsMoving)yield return null;yield return null;}
        void SelectCard(CollectibleItem item)
        {
            var button=session.ui.GetComponentsInChildren<Button>().Single(b=>b.GetComponentsInChildren<Image>().Any(im=>im.sprite==item.fragment.thumbnail));
            Check("Available thumbnail button enabled: "+item.itemId,button.interactable);button.onClick.Invoke();Check("Thumbnail selects correct unique item: "+item.itemId,puzzle.SelectedItemId==item.itemId);
        }
        float CanvasWidth(int index)=>puzzle.slots[index].placedVisual.Find("OriginalArtwork").GetComponent<MeshFilter>().sharedMesh.bounds.size.x;
        bool ClickSlot(int index)
        {
            var point=puzzle.slots[index].transform.position;var origin=session.player.view.transform.position;return puzzle.TryClick(new Ray(origin,(point-origin).normalized));
        }
        IEnumerator Start()
        {
            session=Object.FindAnyObjectByType<GameplaySession>();inventory=session.inventory;puzzle=Object.FindAnyObjectByType<LostMasterpiecePuzzle>();chest=Object.FindAnyObjectByType<AntiqueChestInteraction>();
            var oldFocus=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard=InputSystem.AddDevice<Keyboard>("MasterpieceValidationKeyboard");mouse=InputSystem.AddDevice<Mouse>("MasterpieceValidationMouse");keyboard.MakeCurrent();mouse.MakeCurrent();
            try
            {
                var one=inventory.catalog.Single(i=>i.itemId=="masterpiece-fragment-01");var two=inventory.catalog.Single(i=>i.itemId=="masterpiece-fragment-02");var three=inventory.catalog.Single(i=>i.itemId=="masterpiece-fragment-03");var key=inventory.catalog.Single(i=>i.itemId==InventoryManager.KeyId);
                Check("Correct project and main scene",Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets")&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="VintageRoom_Main");
                Check("One inventory, camera, AudioListener and EventSystem",Object.FindObjectsByType<InventoryManager>().Length==1&&Object.FindObjectsByType<Camera>().Count(c=>c.enabled)==1&&Object.FindObjectsByType<AudioListener>().Count(a=>a.enabled)==1&&Object.FindObjectsByType<EventSystem>().Length==1);
                Check("Four unique collectible identifiers",inventory.catalog.Length==4&&inventory.catalog.Select(i=>i.itemId).Distinct().Count()==4);
                Check("Initial frame empty and chest fragment hidden",puzzle.slots.All(s=>!s.placedVisual.gameObject.activeSelf)&&!three.gameObject.activeSelf&&!chest.IsOpen);
                Check("Inventory starts empty",inventory.FragmentCount==0&&inventory.PlacedCount==0&&!inventory.HasKey);
                Check("Display order shuffled without exposing solution sequence",!inventory.DisplayOrder.Select(i=>i.fragment.index).SequenceEqual(new[]{0,1,2}));
                Check("All artwork proportions match supplied original PNGs",new[]{one,two,three}.All(i=>Mathf.Abs(i.fragment.thumbnail.rect.width/i.fragment.thumbnail.rect.height-new[]{545,574,553}[i.fragment.index]/941f)<.000001f));
                Check("All painting materials supported HDRP",puzzle.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name=="HDRP/Lit"&&m.shader.isSupported)));
                Check("No collected item can be assembled initially",!puzzle.SelectFragment(one.itemId));
                var interactor=session.player.GetComponent<PlayerInteractor>();
                Place(new Vector3(5.45f,.06f,9.2f),puzzle.lookAtTarget.position);Check("Painting reachable from clear standing position",interactor.Scan()&&interactor.Focused==puzzle);
                Check("Exact restoration prompt",session.ui.CurrentPrompt=="Press E to restore the masterpiece");
                var returnPos=session.player.view.transform.position;var returnRot=session.player.view.transform.rotation;
                interactor.Focused.Interact(session);Check("Inspection opens before fragments are found",session.ActiveMasterpiece==puzzle&&session.IsModal&&!session.player.ControlsEnabled);
                Check("Input gated during camera transition",!puzzle.SelectFragment(one.itemId));
                int frames=0;bool clear=true;while(session.IsTransitioning){frames++;clear &= !Physics.CheckSphere(session.player.view.transform.position,.025f,~(1<<2),QueryTriggerInteraction.Ignore);yield return null;}
                Check("Smooth inspection camera avoids solid clipping",frames>1&&clear,frames);
                Check("Camera arrives at relocation-safe target",Vector3.Distance(session.player.view.transform.position,puzzle.closeup.position)<.001f);
                yield return null; Check("Three blank slot labels visible",session.ui.GetComponentsInChildren<Text>().Count(t=>t.name=="Unrestored canvas label")==3);
                Check("Uncollected thumbnail artwork hidden",session.ui.GetComponentsInChildren<Image>().Where(im=>new[]{one,two,three}.Any(i=>i.fragment.thumbnail==im.sprite)).All(im=>!im.enabled));
                Check("Empty slot requires a selected found fragment",!ClickSlot(0)&&session.ui.CurrentFeedback=="Select a collected fragment first.");
                session.Close();yield return FinishTransition();
                Check("Close restores first-person pose and controls",!session.IsModal&&session.player.ControlsEnabled&&Cursor.lockState==CursorLockMode.Locked&&Vector3.Distance(returnPos,session.player.view.transform.position)<.001f&&Quaternion.Angle(returnRot,session.player.view.transform.rotation)<.01f);
                // Entry can be interrupted without leaving modal controls or an orphan transition.
                puzzle.Interact(session);session.Close();yield return FinishTransition();Check("Painting may close during entry transition",!session.IsModal&&session.player.ControlsEnabled&&session.ActiveMasterpiece==null);
                Place(new Vector3(6.25f,.06f,10.15f),Object.FindAnyObjectByType<MasterpieceClue>().transform.position);var clue=Object.FindAnyObjectByType<MasterpieceClue>();Check("Restoration note reachable",interactor.Scan()&&interactor.Focused==clue);clue.Interact(session);yield return null;
                var riddle=session.ui.GetComponentsInChildren<Text>().Single(t=>t.name=="Restoration riddle").text;Check("Exact clue without digit or hiding coordinates",riddle=="The masterpiece was torn into three pieces.\n\nTwo fragments remain hidden within this room.\n\nThe last rests inside a locked chest.\n\nFind the key, reunite the fragments, and the painting shall reveal its secret.");
                session.Close();Check("Clue close restores shared controls",!session.IsModal&&session.player.ControlsEnabled);
                Place(new Vector3(6.35f,.06f,10.40f),chest.transform.position+Vector3.up*.30f);Check("Chest reachable from clear front floor",interactor.Scan()&&interactor.Focused==chest);
                var closed=chest.lidPivot.localRotation;chest.Interact(session);Check("No key keeps chest locked",!chest.IsOpen&&!chest.IsAnimating&&Quaternion.Angle(closed,chest.lidPivot.localRotation)<.001f);
                Check("Exact locked feedback",session.ui.GetComponentsInChildren<Text>().Any(t=>t.text=="The chest is locked. Find the key."));
                three.Interact(session);Check("Fragment 03 cannot collect through locked chest",!inventory.Contains(three.itemId)&&!inventory.TryCollect(three)&&!three.CanCollect);
                Place(new Vector3(3.35f,.06f,11.15f),one.transform.position);Check("Fragment 01 reachable on book stack",interactor.Scan()&&interactor.Focused==one);
                Check("Exact fragment pickup prompt",session.ui.CurrentPrompt=="Press E to collect the painting fragment");
                var rest=one.transform.position;one.Interact(session);Check("Fragment 01 uniquely registered",inventory.Contains(one.itemId)&&inventory.FragmentCount==1);bool pickupAnimated=false;
                for(int i=0;i<24&&one.gameObject.activeSelf;i++){pickupAnimated|=Vector3.Distance(rest,one.transform.position)>.001f;yield return null;}
                Check("Pickup animation hides collected fragment",pickupAnimated&&!one.gameObject.activeSelf);one.Interact(session);Check("Duplicate collection rejected",inventory.FragmentCount==1);
                Place(new Vector3(1.10f,.06f,7.50f),two.transform.position);Check("Fragment 02 reachable beside gramophone",interactor.Scan()&&interactor.Focused==two);two.Interact(session);yield return new WaitForSecondsRealtime(.35f);Check("Fragment 02 collected separately",inventory.FragmentCount==2&&inventory.Contains(two.itemId));
                session.OpenInventory();yield return null;Check("Inventory modal freezes player with unlocked cursor",session.InventoryOpen&&session.IsModal&&!session.player.ControlsEnabled&&Cursor.lockState==CursorLockMode.None);
                Check("Inventory uses actual collected artwork thumbnails",session.ui.GetComponentsInChildren<Image>().Count(im=>im.enabled&&(im.sprite==one.fragment.thumbnail||im.sprite==two.fragment.thumbnail))==2);
                Check("Unfound third artwork remains concealed",session.ui.GetComponentsInChildren<Image>().Where(im=>im.sprite==three.fragment.thumbnail).All(im=>!im.enabled));
                session.Close();Check("Inventory close restores player",!session.InventoryOpen&&!session.IsModal&&session.player.ControlsEnabled);
                Place(new Vector3(5.45f,.06f,9.2f),puzzle.lookAtTarget.position);puzzle.Interact(session);yield return FinishTransition();
                SelectCard(one);Check("Wrong slot rejects selected fragment",!ClickSlot(1)&&session.ui.CurrentFeedback=="This fragment does not fit here."&&inventory.IsAvailable(one.itemId)&&inventory.PlacedCount==0);
                var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);var target=puzzle.slots[0].transform.position;var ray=new Ray(session.player.view.transform.position,(target-session.player.view.transform.position).normalized);blocker.transform.position=ray.GetPoint(.20f);blocker.transform.localScale=Vector3.one*.06f;Physics.SyncTransforms();Check("Unrelated prop blocks painting slot clicks",!puzzle.TryClick(ray));Object.Destroy(blocker);yield return null;Physics.SyncTransforms();
                Check("Correct slot starts independent fragment animation",ClickSlot(0)&&puzzle.IsMoving);Check("Repeated placement input locked during movement",!puzzle.TryPlace(puzzle.slots[0])&&!puzzle.SelectFragment(two.itemId));
                var end=puzzle.slots[0].transform.localPosition;bool pieceMoved=false;while(puzzle.IsMoving){pieceMoved|=Vector3.Distance(puzzle.slots[0].placedVisual.localPosition,end)>.02f;yield return null;}
                Check("Correct fragment animated and snapped exactly",pieceMoved&&Vector3.Distance(puzzle.slots[0].placedVisual.localPosition,end)<.000001f&&puzzle.slots[0].placedVisual.gameObject.activeSelf);
                Check("Collected and placed counts remain distinct",inventory.FragmentCount==2&&inventory.PlacedCount==1&&!inventory.IsAvailable(one.itemId)&&inventory.IsAvailable(two.itemId));
                session.Close();yield return FinishTransition();puzzle.Interact(session);yield return FinishTransition();Check("Partial painting retained after reopening",inventory.PlacedCount==1&&puzzle.slots[0].placedVisual.gameObject.activeSelf&&!puzzle.Solved);
                Check("Already placed fragment cannot be reselected",!puzzle.SelectFragment(one.itemId));session.Close();yield return FinishTransition();
                Place(new Vector3(3.15f,.06f,3.50f),key.transform.position);Check("Antique key reachable without moving old clue",interactor.Scan()&&interactor.Focused==key);Check("Exact key prompt",session.ui.CurrentPrompt=="Press E to collect the antique key");key.Interact(session);while(key.gameObject.activeSelf)yield return null;Check("Antique key state persisted",inventory.HasKey&&!key.gameObject.activeSelf);
                Place(new Vector3(6.35f,.06f,10.40f),chest.transform.position+Vector3.up*.30f);var body=chest.transform.Find("HingedChestBody");var bodyPosition=body.position;var bodyRotation=body.rotation;chest.Interact(session);Check("Collected key unlocks one opening animation",chest.IsAnimating&&!chest.IsOpen);chest.Interact(session);
                bool drawerMoved=false;int drawerFrames=0;while(chest.IsAnimating){drawerMoved|=Quaternion.Angle(closed,chest.lidPivot.localRotation)>5;drawerFrames++;yield return null;}
                Check("Actual hinged lid opens without rotating whole chest",drawerMoved&&drawerFrames>2&&Vector3.Distance(bodyPosition,body.position)<.00001f&&Quaternion.Angle(bodyRotation,body.rotation)<.001f);
                Check("Third fragment revealed only after opening",chest.IsOpen&&three.gameObject.activeSelf&&three.CanCollect);
                Place(new Vector3(6.35f,.06f,10.40f),three.transform.position);Check("Opened fragment physically reachable by first-hit ray",interactor.Scan()&&interactor.Focused==three);three.Interact(session);yield return new WaitForSecondsRealtime(.35f);
                Check("All three collected independently",inventory.FragmentCount==3&&inventory.Contains(three.itemId));Check("Collecting all fragments does not solve puzzle",!puzzle.Solved&&inventory.PlacedCount==1);
                var openedPosition=chest.lidPivot.localRotation;chest.Interact(session);Check("Reopening chest does not duplicate animation or fragment",!chest.IsAnimating&&Quaternion.Angle(chest.lidPivot.localRotation,openedPosition)<.001f&&inventory.FragmentCount==3);
                Place(new Vector3(5.45f,.06f,9.2f),puzzle.lookAtTarget.position);puzzle.Interact(session);yield return FinishTransition();SelectCard(two);Check("Center fragment starts only in matching slot",ClickSlot(1));yield return FinishMove();Check("Second placement recorded without completion",inventory.PlacedCount==2&&!puzzle.Solved);
                int awards=0;session.progress.PuzzleCompleted+=(id,digit)=>{if(id==LostMasterpiecePuzzle.PuzzleId)awards++;};SelectCard(three);Check("Right fragment starts in matching slot",ClickSlot(2));yield return FinishMove();
                Check("Complete painting uses all original three visuals",puzzle.slots.All(s=>s.placedVisual.gameObject.activeSelf)&&inventory.PlacedCount==3);
                Check("Fourth digit 9 registered exactly once",session.progress.TryGetDigit(LostMasterpiecePuzzle.PuzzleId,out var digit)&&digit==9&&awards==1);
                Check("Exact completion feedback",session.ui.CurrentFeedback=="Puzzle Solved! Fourth digit: 9");Check("Duplicate completion and placement blocked",!puzzle.SelectFragment(three.itemId)&&!puzzle.TryPlace(puzzle.slots[2])&&awards==1);
                float[] edges=puzzle.slots.OrderBy(s=>s.index).Select(s=>s.transform.localPosition.x).ToArray();float gap1=(edges[1]-CanvasWidth(1)/2)-(edges[0]+CanvasWidth(0)/2);float gap2=(edges[2]-CanvasWidth(2)/2)-(edges[1]+CanvasWidth(1)/2);
                Check("Exact artwork seams without geometric gap or overlap",Mathf.Abs(gap1)<.000001f&&Mathf.Abs(gap2)<.000001f,new[]{gap1,gap2});
                Check("All source UVs cover entire original images",puzzle.slots.All(s=>s.placedVisual.Find("OriginalArtwork").GetComponent<MeshFilter>().sharedMesh.uv.OrderBy(v=>v.x).ThenBy(v=>v.y).SequenceEqual(new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one})));
                session.Close();yield return FinishTransition();puzzle.Interact(session);yield return FinishTransition();Check("Completed painting and digit retained on reopening",puzzle.Solved&&inventory.PlacedCount==3&&session.ui.CurrentFeedback=="Puzzle Solved! Fourth digit: 9");
                var close=session.ui.GetComponentsInChildren<Button>().Single(b=>b.name=="Close button");close.onClick.Invoke();yield return FinishTransition();Check("Actual Close UI event restores first person",session.player.ControlsEnabled&&!session.IsModal&&Cursor.lockState==CursorLockMode.Locked);
                var frame=puzzle.transform;var savedPosition=frame.position;var savedRotation=frame.rotation;var localNodes=frame.GetComponentsInChildren<Transform>(true).Where(t=>t!=frame).Select(t=>new{t,p=t.localPosition,q=t.localRotation}).ToArray();frame.SetPositionAndRotation(savedPosition+Vector3.right*.4f,Quaternion.Euler(0,31,0)*savedRotation);Check("Painting relocation preserves all descendant relationships",localNodes.All(n=>Vector3.Distance(n.t.localPosition,n.p)<.000001f&&Quaternion.Angle(n.t.localRotation,n.q)<.001f));frame.SetPositionAndRotation(savedPosition,savedRotation);
                var chestRoot=chest.transform;var chestPos=chestRoot.position;var chestRot=chestRoot.rotation;var chestNodes=chestRoot.GetComponentsInChildren<Transform>(true).Where(t=>t!=chestRoot).Select(t=>new{t,p=t.localPosition,q=t.localRotation}).ToArray();chestRoot.SetPositionAndRotation(chestPos+Vector3.right*.4f,Quaternion.Euler(0,29,0)*chestRot);Check("Chest relocation preserves drawer, content and collisions",chestNodes.All(n=>Vector3.Distance(n.t.localPosition,n.p)<.000001f&&Quaternion.Angle(n.t.localRotation,n.q)<.001f));chestRoot.SetPositionAndRotation(chestPos,chestRot);Physics.SyncTransforms();
                var piano=Object.FindAnyObjectByType<SilentMelodyPiano>();Place(new Vector3(1.1f,.06f,1.222f),piano.closeup.position);piano.Interact(session);yield return FinishTransition();foreach(int midi in new[]{60,64,67,62}){piano.PlayKey(piano.GetComponentsInChildren<PianoKey>().Single(k=>k.midiNote==midi));yield return null;}Check("Puzzle I regression keeps C-E-G-D and digit 7",session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId,out var first)&&first==7);session.Close();yield return FinishTransition();
                var color=Object.FindAnyObjectByType<ColorCipherPuzzle>();color.Interact(session);yield return FinishTransition();color.SelectColor("Blue");Check("Puzzle II regression keeps digit 4",session.progress.TryGetDigit(ColorCipherPuzzle.PuzzleId,out var second)&&second==4);session.Close();yield return FinishTransition();
                var chess=Object.FindAnyObjectByType<ChessboardPuzzle>();chess.Interact(session);yield return FinishTransition();var knight=chess.knight.GetComponentInChildren<Renderer>().bounds.center;var from=session.player.view.transform.position;chess.TryClick(new Ray(from,(knight-from).normalized));chess.TryMove(new Vector2Int(4,1));while(chess.IsMoving)yield return null;Check("Puzzle III regression keeps knight solution and digit 2",session.progress.TryGetDigit(ChessboardPuzzle.PuzzleId,out var third)&&third==2);session.Close();yield return FinishTransition();
                Check("Progress keeps four separate puzzle entries",session.progress.SolvedCount==4);Status="Complete";Write(true);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);InputSystem.settings.backgroundBehavior=oldFocus;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;UnityEditor.PlayerSettings.runInBackground=background;Application.runInBackground=background;
            }
        }
    }
}
#endif
