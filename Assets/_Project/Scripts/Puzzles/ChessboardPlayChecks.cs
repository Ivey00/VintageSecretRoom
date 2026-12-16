#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public sealed class ChessboardPlayChecks : MonoBehaviour
    {
        readonly List<object> checks=new List<object>();
        public static string Status="Not started";
        GameplaySession session;ChessboardPuzzle puzzle;bool background;
        public static void Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play mode required.");
            if(Object.FindAnyObjectByType<ChessboardPlayChecks>()!=null)throw new InvalidOperationException("Already running.");
            bool old=UnityEditor.PlayerSettings.runInBackground;UnityEditor.PlayerSettings.runInBackground=true;Application.runInBackground=true;
            new GameObject("Temporary Chess validation").AddComponent<ChessboardPlayChecks>().background=old;
        }
        void Check(string name,bool result,object details=null)
        {
            checks.Add(new{name,passed=result,details});Status=name;Write(false);
        }
        void Write(bool complete)
        {
            Directory.CreateDirectory("Captures/Phase4");File.WriteAllText("Captures/Phase4/play-checks.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{complete,status=Status,checks},Newtonsoft.Json.Formatting.Indented));
        }
        Ray RayAt(Vector3 p) => new Ray(session.player.view.transform.position,(p-session.player.view.transform.position).normalized);
        Vector3 KnightCenter()=>puzzle.knight.GetComponentInChildren<Renderer>().bounds.center;
        void SelectKnight(){Physics.SyncTransforms();Check("Select actual knight through first-hit ray",puzzle.TryClick(RayAt(KnightCenter())) && puzzle.Selected);}
        void Capture(string name) {ScreenCapture.CaptureScreenshot("Captures/Phase4/"+name+".png");}
        void PlacePlayer(Vector3 foot,Vector3 target)
        {
            var cc=session.player.GetComponent<CharacterController>();cc.enabled=false;session.player.transform.position=foot;cc.enabled=true;
            session.player.view.transform.rotation=Quaternion.LookRotation(target-session.player.view.transform.position);
            Physics.SyncTransforms();
        }
        IEnumerator Start()
        {
            session=Object.FindAnyObjectByType<GameplaySession>();puzzle=Object.FindAnyObjectByType<ChessboardPuzzle>();
            var spawn=session.player.transform.position;var rotation=session.player.view.transform.rotation;
            try
            {
                Check("Connected scene and project",Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets") && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="VintageRoom_Main");
                Check("One active camera, listener and EventSystem",Object.FindObjectsByType<Camera>().Count(c=>c.enabled)==1 && Object.FindObjectsByType<AudioListener>().Count(c=>c.enabled)==1 && Object.FindObjectsByType<EventSystem>().Length==1);
                var pieces=puzzle.GetComponentsInChildren<ChessPiece>();
                Check("Exactly four independent active pieces",pieces.Length==4 && pieces.All(p=>p.GetComponentInChildren<MeshFilter>()!=null));
                Check("Initial position",pieces.Single(p=>p.name=="WhiteKing_E1").square==new Vector2Int(4,0)&&puzzle.knight.square==new Vector2Int(2,2)&&pieces.Single(p=>p.name=="BlackRook_E8").square==new Vector2Int(4,7)&&pieces.Single(p=>p.name=="BlackKing_H8").square==new Vector2Int(7,7));
                Check("64 accurate coordinate cells",puzzle.grid.squares.Length==64 && puzzle.grid.squares.Select(s=>s.coordinate).Distinct().Count()==64);
                var legal=puzzle.grid.squares.Where(s=>ChessMoveValidator.IsKnightMove(new Vector2Int(2,2),s.coordinate)).Select(s=>ChessMoveValidator.Coordinate(s.coordinate)).OrderBy(s=>s).ToArray();
                Check("Exact eight legal knight moves",string.Join(",",legal)=="A2,A4,B1,B5,D1,D5,E2,E4",legal);
                Check("Outside-board and zero moves rejected",!ChessMoveValidator.IsKnightMove(new Vector2Int(2,2),new Vector2Int(-1,1))&&!ChessMoveValidator.IsKnightMove(new Vector2Int(2,2),new Vector2Int(2,2)));
                Check("Only E2 solves authored adjacent-shield rule",legal.Count(c=>c=="E2")==1 && !ChessMoveValidator.IsSolution(new Vector2Int(2,2),new Vector2Int(4,3)));
                Check("Supported materials and valid piece textures",pieces.All(p=>p.GetComponentInChildren<Renderer>().sharedMaterials.All(m=>m!=null&&m.shader.name=="HDRP/Lit"&&m.shader.isSupported&&m.GetTexture("_BaseColorMap")!=null)));
                var boardBounds=puzzle.transform.Find("OriginalChessboard/Board").GetComponent<Renderer>().bounds;
                Check("Realistic 60cm board",Mathf.Abs(boardBounds.size.x-.60f)<.01f && Mathf.Abs(boardBounds.size.z-.60f)<.01f,boardBounds.size.ToString());
                var target=KnightCenter();PlacePlayer(new Vector3(1.95f,.06f,3.9f),target);
                var interactor=session.player.GetComponent<PlayerInteractor>();
                Check("Board reachable from standing floor",interactor.Scan()&&interactor.Focused==puzzle);
                Check("Exact board prompt",session.ui.CurrentPrompt=="Press E to examine the chessboard");
                var returnPos=session.player.view.transform.position;var returnRot=session.player.view.transform.rotation;var returnFov=session.player.view.fieldOfView;
                puzzle.Interact(session);Check("Shared modal freezes player and unlocks cursor",session.ActiveChessboard==puzzle&&session.IsModal&&!session.player.ControlsEnabled&&Cursor.lockState==CursorLockMode.None);
                Check("Input rejected during camera transition",!puzzle.TryClick(RayAt(KnightCenter())));
                int frames=0;bool clear=true;
                while(session.IsTransitioning){frames++;clear &= !Physics.CheckSphere(session.player.view.transform.position,.025f,~(1<<2),QueryTriggerInteraction.Ignore);yield return null;}
                Check("Camera transitions through multiple frames without solid clipping",frames>1&&clear,frames);
                Check("Camera arrives at authored closeup",Vector3.Distance(session.player.view.transform.position,puzzle.closeup.position)<.001f);
                yield return new WaitForSecondsRealtime(.3f);Capture("inspection-initial");yield return new WaitForSecondsRealtime(.3f);
                Check("Destination ignored without selecting knight",!puzzle.TryMove(new Vector2Int(4,1)));
                var king=pieces.Single(p=>p.name=="WhiteKing_E1");
                Check("King cannot be selected",!puzzle.TryClick(RayAt(king.GetComponentInChildren<Renderer>().bounds.center))&&!puzzle.Selected);
                SelectKnight();Check("Selected cell and eight legal cells highlighted",puzzle.grid.squares.Count(s=>s.indicator.activeSelf)==9);
                Capture("inspection-selected");yield return new WaitForSecondsRealtime(.35f);
                Check("Illegal move has clear feedback",!puzzle.TryMove(new Vector2Int(2,3))&&session.ui.CurrentFeedback.Contains("L:"));
                // Confirm unrelated solid objects stop the same production ray used by mouse clicks.
                var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Temporary occlusion test";var ray=RayAt(KnightCenter());blocker.transform.position=ray.GetPoint(.20f);blocker.transform.localScale=Vector3.one*.06f;Physics.SyncTransforms();
                Check("Unrelated solid object blocks knight clicks",!puzzle.TryClick(ray));Object.Destroy(blocker);yield return null;Physics.SyncTransforms();
                var home=puzzle.knight.transform.position;var originalOther=pieces.Where(p=>p!=puzzle.knight).ToDictionary(p=>p,p=>p.transform.position);
                var a2=puzzle.grid.squares.Single(s=>s.coordinate==new Vector2Int(0,1));
                Check("Actual square ray initiates wrong legal move",puzzle.TryClick(RayAt(a2.transform.position))&&puzzle.IsMoving);
                Check("Repeated input blocked while moving",!puzzle.TryMove(new Vector2Int(4,1))&&!puzzle.TryClick(RayAt(KnightCenter())));
                bool lifted=false,translated=false,sawWrong=false;int moveFrames=0;
                while(puzzle.IsMoving)
                {
                    lifted |= puzzle.knight.transform.position.y>home.y+.012f;
                    translated |= Vector2.Distance(new Vector2(home.x,home.z),new Vector2(puzzle.knight.transform.position.x,puzzle.knight.transform.position.z))>.02f;
                    sawWrong |= session.ui.CurrentFeedback=="The king is still in danger. Try again.";
                    if(moveFrames++==8)Capture("knight-in-motion");yield return null;
                }
                Check("Actual knight lifts and translates across frames",lifted&&translated&&moveFrames>2);
                Check("Wrong feedback and animated reset to C3",sawWrong&&Vector3.Distance(puzzle.knight.transform.position,home)<.0001f&&puzzle.knight.square==new Vector2Int(2,2));
                Check("Wrong move grants no reward",!session.progress.IsSolved(ChessboardPuzzle.PuzzleId)&&puzzle.threat.activeSelf);
                Check("Other pieces stay still",originalOther.All(p=>Vector3.Distance(p.Key.transform.position,p.Value)<.0001f));
                // E4 is legal but does not satisfy the explicitly stated adjacent-shield rule.
                SelectKnight();Check("E4 follows prescribed wrong-move path",puzzle.TryMove(new Vector2Int(4,3)));while(puzzle.IsMoving)yield return null;
                Check("E4 returns to C3 without reward",puzzle.knight.square==new Vector2Int(2,2)&&!puzzle.Solved);
                int awards=0;session.progress.PuzzleCompleted+=(id,digit)=>{if(id==ChessboardPuzzle.PuzzleId)awards++;};
                SelectKnight();var e2=puzzle.grid.squares.Single(s=>s.coordinate==new Vector2Int(4,1));
                Check("C3 to E2 initiated by square ray",puzzle.TryClick(RayAt(e2.transform.position)));
                while(puzzle.IsMoving)yield return null;
                Check("Correct independent piece position",puzzle.knight.square==new Vector2Int(4,1)&&Vector3.Distance(puzzle.knight.transform.position,home+puzzle.grid.Position(new Vector2Int(4,1))-puzzle.grid.Position(new Vector2Int(2,2)))<.0001f);
                Check("Digit 2 registered once",session.progress.TryGetDigit(ChessboardPuzzle.PuzzleId,out var digit)&&digit==2&&awards==1);
                Check("Solved feedback and threat removed",session.ui.CurrentFeedback=="The king is safe.\nPuzzle Solved! Third digit: 2"&&!puzzle.threat.activeSelf);
                Check("Solved input cannot award twice",!puzzle.TryMove(new Vector2Int(4,1))&&awards==1);
                Capture("inspection-solved");yield return new WaitForSecondsRealtime(.35f);
                var close=session.ui.GetComponentsInChildren<Button>().Single(b=>b.gameObject.name=="Close button");close.onClick.Invoke();while(session.IsTransitioning)yield return null;
                Check("Close restores exact camera pose and field of view",Vector3.Distance(session.player.view.transform.position,returnPos)<.001f&&Quaternion.Angle(session.player.view.transform.rotation,returnRot)<.01f&&Mathf.Abs(session.player.view.fieldOfView-returnFov)<.001f);
                Check("Close restores controls and cursor",session.player.ControlsEnabled&&!session.IsModal&&Cursor.lockState==CursorLockMode.Locked);
                puzzle.Interact(session);while(session.IsTransitioning)yield return null;
                Check("Reopening preserves E2, reward and solved UI",puzzle.Solved&&puzzle.knight.square==new Vector2Int(4,1)&&awards==1&&session.ui.CurrentFeedback.Contains("Third digit: 2"));
                session.Close();while(session.IsTransitioning)yield return null;
                var clue=Object.FindAnyObjectByType<ChessClue>();var clueTarget=clue.GetComponentInChildren<Collider>().bounds.center;
                PlacePlayer(new Vector3(3.12f,.06f,3.40f),clueTarget);
                Check("Parchment reachable from standing floor",interactor.Scan()&&interactor.Focused==clue);
                clue.Interact(session);yield return new WaitForSecondsRealtime(.4f);
                var text=session.ui.GetComponentsInChildren<Text>().Select(t=>t.text).ToArray();
                Check("Original riddle and explicit adjacent rule readable in UI",text.Any(t=>t.Contains("The king stands in danger.")&&t.Contains("Only one move will silence the threat."))&&text.Any(t=>t.Contains("square next to the king")));
                Check("Generic L diagram without solution coordinate",session.ui.GetComponentsInChildren<RectTransform>().Any(t=>t.name=="Knight L illustration")&&!text.Any(t=>t.Contains("E2")));
                Capture("parchment-clue-ui");yield return new WaitForSecondsRealtime(.4f);
                session.Close();Check("Clue close restores shared controls",!session.IsModal&&session.player.ControlsEnabled);
                var piano=Object.FindAnyObjectByType<SilentMelodyPiano>();piano.Interact(session);while(session.IsTransitioning)yield return null;
                foreach(int midi in new[]{60,64,67,62}){piano.PlayKey(piano.GetComponentsInChildren<PianoKey>().First(k=>k.midiNote==midi));yield return null;}
                Check("Puzzle I regression: original melody awards 7",session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId,out var first)&&first==7);
                session.Close();while(session.IsTransitioning)yield return null;
                var color=Object.FindAnyObjectByType<ColorCipherPuzzle>();color.Interact(session);while(session.IsTransitioning)yield return null;
                color.SelectColor("Red");Check("Puzzle II regression: wrong answer feedback",!color.Solved&&session.ui.CurrentFeedback=="Not quite. Look closer at the painting.");
                color.SelectColor("Blue");Check("Puzzle II regression: Blue awards 4",session.progress.TryGetDigit(ColorCipherPuzzle.PuzzleId,out var second)&&second==4);
                session.Close();while(session.IsTransitioning)yield return null;
                Check("All three separate progress entries retained",session.progress.SolvedCount==3);
                Status="Complete";Write(true);
            }
            finally
            {
                UnityEditor.PlayerSettings.runInBackground=background;Application.runInBackground=background;
                if(session!=null&&!session.IsTransitioning&&session.IsModal)session.Close();
                if(session!=null){var cc=session.player.GetComponent<CharacterController>();cc.enabled=false;session.player.transform.position=spawn;cc.enabled=true;session.player.view.transform.rotation=rotation;}
            }
        }
    }
}
#endif
