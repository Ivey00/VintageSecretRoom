#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class ChessboardSetup
    {
        const string Root = "Assets/_Project/";
        public static Bounds BoundsOf(GameObject obj)
        {
            var rs = obj.GetComponentsInChildren<Renderer>();
            var bounds = rs[0].bounds; foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        static GameObject Node(string name, Transform parent) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g; }
        static GameObject Table(string name, Transform parent, Vector3 foot, float scale)
        {
            var source = GameObject.Find("GameObject/Assets/tea_table");
            if (source == null) throw new InvalidOperationException("Original tea table not found.");
            var g = Object.Instantiate(source, parent); g.name = name; g.transform.localScale *= scale;
            var b = BoundsOf(g); g.transform.position += foot - new Vector3(b.center.x,b.min.y,b.center.z); b = BoundsOf(g);
            var collision = Node("FurnitureCollision",g.transform); collision.transform.position=b.center; collision.transform.rotation=Quaternion.identity;
            collision.AddComponent<BoxCollider>().size=b.size; return g;
        }
        static Material Material(string name, Color color)
        {
            string path=Root+"Materials/Chess/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path); if(mat!=null)return mat;
            mat=new Material(Shader.Find("HDRP/Lit")); mat.name=name;mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.35f);
            AssetDatabase.CreateAsset(mat,path);return mat;
        }
        static GameObject Strip(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.position=position;g.transform.localScale=size;
            Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=material;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return g;
        }
        static void Coordinate(Transform parent,string text,Vector3 position,Material material)
        {
            var g=Node("Coordinate "+text,parent);g.transform.position=position;g.transform.rotation=Quaternion.Euler(90,0,0);
            var label=g.AddComponent<TextMesh>();label.text=text;label.fontSize=64;label.characterSize=.003f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=new Color(.9f,.76f,.48f);
            g.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static ChessPiece Piece(GameObject model, string sourceName, string name, Vector2Int square, ChessboardPuzzle puzzle, bool movable)
        {
            var mesh=model.transform.Find(sourceName);if(mesh==null)throw new InvalidOperationException("Piece missing: "+sourceName);
            mesh.gameObject.SetActive(true);
            var pivot=Node(name,puzzle.transform);pivot.transform.position=puzzle.grid.Position(square)+Vector3.up*.001f;
            mesh.SetParent(pivot.transform,true);
            var bounds=BoundsOf(mesh.gameObject);
            mesh.position+=pivot.transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            bounds=BoundsOf(mesh.gameObject);
            var piece=pivot.AddComponent<ChessPiece>();piece.puzzle=puzzle;piece.square=square;piece.movable=movable;piece.pieceName=name;
            var zone=Node("PieceHitbox",pivot.transform);zone.transform.position=bounds.center;zone.AddComponent<BoxCollider>().size=bounds.size+new Vector3(.003f,0,.003f);
            return piece;
        }
        static void MakeWoodSound()
        {
            string path=Root+"Audio/Chess/WoodTap.wav";if(File.Exists(path))return;
            int rate=44100,count=(int)(rate*.17f);var rng=new System.Random(41);
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
                for(int i=0;i<count;i++) {float t=i/(float)rate;double sample=(Math.Sin(2*Math.PI*420*t)*.32+Math.Sin(2*Math.PI*735*t)*.18)*Math.Exp(-43*t)+(rng.NextDouble()*2-1)*.18*Math.Exp(-150*t);writer.Write((short)(Mathf.Clamp((float)sample,-1,1)*20000));}
            }
            AssetDatabase.ImportAsset(path);
        }
        public static object Build()
        {
            if(Application.isPlaying || !Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets") || SceneManager.GetActiveScene().path!=Root+"Scenes/VintageRoom_Main.unity")throw new InvalidOperationException("Wrong project, scene or mode.");
            if(Object.FindAnyObjectByType<ChessboardPuzzle>()!=null)return Audit();
            foreach(string temp in new[]{"Phase4_ModelInspection","Phase4_PreviewLight"}) {var g=GameObject.Find(temp);if(g!=null)Object.DestroyImmediate(g);}
            Directory.CreateDirectory(Root+"Materials/Chess");Directory.CreateDirectory(Root+"Audio/Chess");AssetDatabase.Refresh();MakeWoodSound();
            var gameplay=GameObject.Find("Gameplay");var root=Node("PuzzleIII",gameplay.transform);
            var table=Table("ChessCoffeeTable",root.transform,new Vector3(1.95f,.045f,4.85f),1);
            var tabletop=BoundsOf(table).max.y;
            var board=Node("Chessboard",root.transform);var puzzle=board.AddComponent<ChessboardPuzzle>();puzzle.interactionDistance=2.4f;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/ModelLibrary/Chess3.prefab"));
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            model.name="OriginalChessboard";model.transform.SetParent(board.transform,false);model.transform.localScale=Vector3.one*.25f;
            foreach(Transform t in model.transform) t.gameObject.SetActive(t.name=="Board");
            var boardMesh=model.transform.Find("Board");var bounds=boardMesh.GetComponent<Renderer>().bounds;
            model.transform.position+=new Vector3(1.95f,tabletop+.002f,4.85f)-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            bounds=boardMesh.GetComponent<Renderer>().bounds;
            // Exact source back-rank centers are spaced 0.264 m apart, scaled to 0.066 m.
            var meshCollider=boardMesh.gameObject.AddComponent<MeshCollider>();meshCollider.sharedMesh=boardMesh.GetComponent<MeshFilter>().sharedMesh;
            RaycastHit hit; float surface=bounds.max.y;
            if(meshCollider.Raycast(new Ray(new Vector3(bounds.center.x,bounds.max.y+1,bounds.center.z),Vector3.down),out hit,2))surface=hit.point.y;
            var grid=Node("CoordinateGrid",board.transform).AddComponent<ChessboardGrid>();puzzle.grid=grid;grid.squareSize=.0658f;
            grid.transform.position=new Vector3(bounds.center.x-3.5f*grid.squareSize,surface+.0007f,bounds.center.z-3.5f*grid.squareSize);
            var brass=Material("BrassIndicators",new Color(.77f,.55f,.19f));var danger=Material("RookThreat",new Color(.48f,.15f,.09f));
            var squares=new System.Collections.Generic.List<ChessSquare>();
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)
            {
                var square=Node(ChessMoveValidator.Coordinate(new Vector2Int(x,y)),grid.transform).AddComponent<ChessSquare>();square.grid=grid;square.coordinate=new Vector2Int(x,y);square.transform.position=grid.Position(square.coordinate);
                var box=square.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.0006f,0);box.size=new Vector3(grid.squareSize,.0012f,grid.squareSize);
                var indicator=Node("Brass destination outline",square.transform);square.indicator=indicator;float edge=grid.squareSize*.43f;
                for(int side=0;side<4;side++)
                {
                    bool alongX=side<2;Vector3 offset=alongX?new Vector3(0,.002f,(side==0?-1:1)*edge):new Vector3((side==2?-1:1)*edge,.002f,0);
                    Strip("Inlay",indicator.transform,square.transform.position+offset,alongX?new Vector3(edge*2,.0007f,.0013f):new Vector3(.0013f,.0007f,edge*2),brass);
                }
                indicator.SetActive(false);squares.Add(square);
            }
            grid.squares=squares.ToArray();
            for(int i=0;i<8;i++)
            {
                Coordinate(grid.transform,((char)('A'+i)).ToString(),grid.Position(new Vector2Int(i,0))+new Vector3(0,.001f,-grid.squareSize*.66f),brass);
                Coordinate(grid.transform,(i+1).ToString(),grid.Position(new Vector2Int(0,i))+new Vector3(-grid.squareSize*.66f,.001f,0),brass);
            }
            Piece(model,"Plane.001","WhiteKing_E1",new Vector2Int(4,0),puzzle,false);
            puzzle.knight=Piece(model,"WhiteHorsePiece","WhiteKnight",new Vector2Int(2,2),puzzle,true);
            Piece(model,"WhitePawnPiece4.013","BlackRook_E8",new Vector2Int(4,7),puzzle,false);
            Piece(model,"Plane.005","BlackKing_H8",new Vector2Int(7,7),puzzle,false);
            puzzle.threat=Node("RookThreatIndicator",board.transform);
            for(int i=0;i<18;i++)Strip("Threat dash",puzzle.threat.transform,Vector3.Lerp(grid.Position(new Vector2Int(4,0)),grid.Position(new Vector2Int(4,7)),(i+.5f)/18)+Vector3.up*.002f,new Vector3(.0014f,.0008f,.012f),danger);
            var view=Node("InspectionView",board.transform);view.transform.position=new Vector3(bounds.center.x,surface+.98f,bounds.center.z-.35f);view.transform.rotation=Quaternion.LookRotation(new Vector3(bounds.center.x,surface+.015f,bounds.center.z)-view.transform.position);puzzle.closeup=view.transform;
            puzzle.audioSource=board.AddComponent<AudioSource>();puzzle.audioSource.playOnAwake=false;puzzle.audioSource.spatialBlend=0;
            puzzle.movementSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Chess/WoodTap.wav");puzzle.completionSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Piano/Completion.wav");
            var sideTable=Table("ParchmentSideTable",root.transform,new Vector3(3.12f,.045f,4.12f),.66f);var sb=BoundsOf(sideTable);
            var clue=Node("ChessParchment",root.transform);clue.AddComponent<ChessClue>();
            var parchment=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/ModelLibrary/Roses.prefab"));parchment.name="OriginalParchment";parchment.transform.SetParent(clue.transform,false);
            var pb=BoundsOf(parchment);parchment.transform.Rotate(90,0,0,Space.World);pb=BoundsOf(parchment);parchment.transform.localScale*=.28f/Mathf.Max(pb.size.x,pb.size.z);pb=BoundsOf(parchment);
            parchment.transform.position+=new Vector3(sb.center.x,sb.max.y+.003f,sb.center.z)-new Vector3(pb.center.x,pb.min.y,pb.center.z);pb=BoundsOf(parchment);
            var examine=Node("ExamineParchment",clue.transform);examine.transform.position=pb.center;var cluebox=examine.AddComponent<BoxCollider>();cluebox.isTrigger=true;cluebox.size=Vector3.Max(pb.size,new Vector3(.20f,.045f,.20f));
            // A small warm reading pool, within the established room lighting scale.
            var light=Node("ChessReadingLight",root.transform);light.transform.position=new Vector3(1.8f,1.65f,4.40f);var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=2.2f;lamp.color=new Color(1,.83f,.63f);lamp.lightUnit=UnityEngine.Rendering.LightUnit.Candela;lamp.intensity=18;lamp.shadows=LightShadows.Soft;
            Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Audit();
        }
        public static object FinishClue()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode.");
            var clue=GameObject.Find("Gameplay/PuzzleIII/ChessParchment");
            var table=GameObject.Find("Gameplay/PuzzleIII/ParchmentSideTable");var tb=BoundsOf(table);
            var rose=clue.transform.Find("OriginalParchment");if(rose==null)rose=clue.transform.Find("OriginalRose");
            rose.name="OriginalRose";var rb=BoundsOf(rose.gameObject);rose.localScale*=.18f/Mathf.Max(rb.size.x,rb.size.z);rb=BoundsOf(rose.gameObject);
            rose.position+=new Vector3(tb.center.x+.08f,tb.max.y+.004f,tb.center.z+.11f)-new Vector3(rb.center.x,rb.min.y,rb.center.z);
            var letter=clue.transform.Find("ClueLetter");
            if(letter==null)
            {
                var source=GameObject.Find("Gameplay/PuzzleI/SecretLetter/OriginalLetter");
                var copy=Object.Instantiate(source.gameObject,clue.transform);copy.name="ClueLetter";letter=copy.transform;
                var lb=BoundsOf(copy);letter.localScale*=.27f/Mathf.Max(lb.size.x,lb.size.z);lb=BoundsOf(copy);
                letter.position+=new Vector3(tb.center.x-.035f,tb.max.y+.003f,tb.center.z-.05f)-new Vector3(lb.center.x,lb.min.y,lb.center.z);
                var paperMat=Material("ChessLetterPaper",Color.white);paperMat.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"UI/AgedPaper.png"));
                var sheet=letter.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Plane001");sheet.sharedMaterial=paperMat;
                var sheetBounds=sheet.bounds;
                var writing=Node("Chess clue inscription",letter);writing.transform.position=new Vector3(sheetBounds.center.x,sheetBounds.max.y+.0008f,sheetBounds.center.z);writing.transform.rotation=Quaternion.Euler(90,0,0);
                // Keep original font geometry size independent of the imported letter scaling.
                writing.transform.SetParent(clue.transform,true);writing.transform.localScale=Vector3.one;
                var text=writing.AddComponent<TextMesh>();text.text="THE CHESSBOARD SECRET\n\nProtect the king.\nMove the knight.\n\nExamine this letter";text.fontSize=64;text.characterSize=.0015f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color(.17f,.10f,.05f);
            }
            var bounds=BoundsOf(letter.gameObject);var trigger=clue.transform.Find("ExamineParchment").GetComponent<BoxCollider>();trigger.transform.position=bounds.center;trigger.size=Vector3.Max(bounds.size,new Vector3(.18f,.045f,.18f));
            Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return new {letter=bounds.ToString(),rose=BoundsOf(rose.gameObject).ToString(),sourceLimitation="The Parchment folder contains only Roses.fbx, an actual rose. The original rose is preserved beside a copy of the existing letter mesh with a separate aged-paper material and chess inscription."};
        }
        public static object Audit()
        {
            var p=Object.FindAnyObjectByType<ChessboardPuzzle>();var b=BoundsOf(p.transform.Find("OriginalChessboard/Board").gameObject);
            var report=new {scene=SceneManager.GetActiveScene().path,project=Application.dataPath,board="Gameplay/PuzzleIII/Chessboard",parchment="Gameplay/PuzzleIII/ChessParchment",boardBounds=b.ToString(),surface=p.grid.transform.position.y,squareSize=p.grid.squareSize,pieces=p.GetComponentsInChildren<ChessPiece>().Select(c=>new{c.name,square=ChessMoveValidator.Coordinate(c.square),c.movable,position=c.transform.position.ToString()}).ToArray(),camera=p.closeup.position.ToString(),materials=p.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().Select(m=>new{m.name,shader=m.shader.name,supported=m.shader.isSupported}).ToArray(),puzzleII=Object.FindAnyObjectByType<ColorCipherPuzzle>()!=null,puzzleI=Object.FindAnyObjectByType<SilentMelodyPiano>()!=null,modelLimitation="Pawn rows are combined; four required pieces are independent original meshes. Original pivots are normalized by scene-only parent wrappers. E4 also blocks the rook under ordinary chess rules; an explicit adjacent-to-king rule makes E2 unique in this authored puzzle."};
            Directory.CreateDirectory("Captures/Phase4");File.WriteAllText("Captures/Phase4/setup-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
    }
}
#endif
