#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class LostMasterpieceSetup
    {
        const string Root=MasterpieceAssets.Root;
        static AudioSource Audio(GameObject node)
        {
            var source=node.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=.35f;source.minDistance=.25f;source.maxDistance=8;return source;
        }
        static AudioClip Tap=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Chess/WoodTap.wav");
        static CollectibleItem Fragment(int index,Transform parent,InventoryManager inventory)
        {
            var item=MasterpieceAssets.Node("Masterpiece_Fragment_0"+(index+1),parent);var visual=MasterpieceAssets.Canvas(index,item.transform,"ThinOriginalCanvas");visual.transform.localScale=Vector3.one;
            var metadata=item.AddComponent<PaintingFragment>();metadata.index=index;metadata.thumbnail=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Textures/Masterpiece/Fragment0"+(index+1)+".png");
            var collectible=item.AddComponent<CollectibleItem>();collectible.itemId="masterpiece-fragment-0"+(index+1);collectible.fragment=metadata;collectible.inventory=inventory;collectible.interactionDistance=2.4f;collectible.audioSource=Audio(item);collectible.pickupSound=Tap;
            var collider=item.AddComponent<BoxCollider>();collider.isTrigger=true;collider.size=new Vector3(MasterpieceAssets.Width(index),.70f,.022f);LocalBox("CanvasPhysicalCollider",item.transform,Vector3.zero,new Vector3(MasterpieceAssets.Width(index),.70f,.008f));return collectible;
        }
        static void LocalBox(string name,Transform parent,Vector3 center,Vector3 size,bool trigger=false)
        {
            var node=MasterpieceAssets.Node(name,parent);var box=node.AddComponent<BoxCollider>();box.center=center;box.size=size;box.isTrigger=trigger;
        }
        public static object Build()
        {
            if(Application.isPlaying||!Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets")||SceneManager.GetActiveScene().path!=Root+"Scenes/VintageRoom_Main.unity")throw new InvalidOperationException("Wrong project, scene or mode.");
            if(Object.FindAnyObjectByType<LostMasterpiecePuzzle>()!=null){if(Object.FindAnyObjectByType<AntiqueChestInteraction>().lidPivot==null)AntiqueChestLidFix.Apply();return Audit();}
            var preview=GameObject.Find("LostMasterpiece_AssemblyVerification");if(preview==null)throw new InvalidOperationException("Verify the original three-fragment HDRP assembly before gameplay setup.");
            var root=MasterpieceAssets.Node("LostMasterpiecePuzzle_Root",GameObject.Find("Gameplay").transform);
            var frame=preview.transform.Find("PaintingAssembly_Root");var chestRoot=preview.transform.Find("AntiqueChest_Root");frame.SetParent(root.transform,true);chestRoot.SetParent(root.transform,true);Object.DestroyImmediate(preview);
            frame.SetPositionAndRotation(new Vector3(7.436f,2.08f,9.2f),Quaternion.Euler(0,90,0));frame.localScale=Vector3.one; chestRoot.SetPositionAndRotation(new Vector3(6.15f,.045f,11.48f),Quaternion.Euler(0,180,0));
            var session=Object.FindAnyObjectByType<GameplaySession>();var inventory=session.GetComponent<InventoryManager>();if(inventory==null)inventory=session.gameObject.AddComponent<InventoryManager>();inventory.session=session;session.inventory=inventory;
            var puzzle=frame.gameObject.AddComponent<LostMasterpiecePuzzle>();puzzle.inventory=inventory;puzzle.interactionDistance=2.5f;puzzle.closeup=frame.Find("CameraTarget");puzzle.lookAtTarget=frame.Find("LookAtTarget");puzzle.closeup.localPosition=new Vector3(-.28f,0,-1.90f);
            puzzle.audioSource=Audio(frame.gameObject);puzzle.audioSource.spatialBlend=0;puzzle.placementSound=Tap;puzzle.completionSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Piano/Completion.wav");
            var zone=MasterpieceAssets.Node("InteractionZone",frame);var examine=zone.AddComponent<BoxCollider>();examine.center=new Vector3(0,0,-.04f);examine.size=new Vector3(MasterpieceAssets.PaintingWidth+.10f,.80f,.04f);examine.isTrigger=true;puzzle.interactionZone=examine;
            var brass=MasterpieceAssets.Lit("OldBrass",new Color(.50f,.33f,.11f));var slots=new PaintingSlot[3];
            for(int i=0;i<3;i++)
            {
                var target=frame.Find("PlacementTargets").GetChild(i);var slot=target.gameObject.AddComponent<PaintingSlot>();slot.puzzle=puzzle;slot.index=i;slot.expectedItemId="masterpiece-fragment-0"+(i+1);slot.placedVisual=frame.Find("PlacedFragments").GetChild(i);slot.placedVisual.gameObject.SetActive(false);
                var box=target.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,0,-.012f);box.size=new Vector3(MasterpieceAssets.Width(i),.70f,.012f);box.isTrigger=true;slots[i]=slot;
                if(i>0)MasterpieceAssets.Box("Empty canvas division",frame,new Vector3(target.localPosition.x-MasterpieceAssets.Width(i)/2,0,-.003f),new Vector3(.0014f,.70f,.001f),brass);
            }
            puzzle.slots=slots;
            var glow=MasterpieceAssets.Node("RestorationGleam",frame);MasterpieceAssets.Box("Restored brass line",glow.transform,new Vector3(0,.357f,-.047f),new Vector3(MasterpieceAssets.PaintingWidth,.002f,.001f),brass);glow.SetActive(false);puzzle.restorationGlow=glow.transform;
            var collectibles=MasterpieceAssets.Node("Collectibles",root.transform);
            var one=Fragment(0,collectibles.transform,inventory);one.transform.SetPositionAndRotation(new Vector3(3.35f,MasterpieceAssets.BoundsOf(GameObject.Find("GameObject/Assets/book_8 (1)")).max.y+.0041f,12.34f),Quaternion.Euler(90,90,0));
            // The original bookshelf has a conservative full-box collision proxy. This
            // item's narrow front access zone makes the visible book-top canvas reachable.
            one.GetComponent<BoxCollider>().enabled=false;var access=MasterpieceAssets.Node("ShelfPickupAccess",one.transform);access.transform.SetPositionAndRotation(new Vector3(3.35f,1.43f,12.10f),Quaternion.identity);var accessBox=access.AddComponent<BoxCollider>();accessBox.isTrigger=true;accessBox.size=new Vector3(.74f,.24f,.43f);
            var two=Fragment(1,collectibles.transform,inventory);float tableTop=MasterpieceAssets.BoundsOf(GameObject.Find("GameObject/Assets/tea_table")).max.y;two.transform.SetPositionAndRotation(new Vector3(.5006f,.38255f,7.65f),Quaternion.Euler(0,270,0)*Quaternion.Euler(16f,0,0));
            var key=MasterpieceAssets.Node("AntiqueKey",collectibles.transform);var keyModel=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/ModelLibrary/Key2.prefab"));PrefabUtility.UnpackPrefabInstance(keyModel,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);keyModel.name="OriginalAntiqueKey";keyModel.transform.SetParent(key.transform,false);keyModel.transform.localPosition=Vector3.zero;keyModel.transform.localRotation=Quaternion.Euler(90,0,0);keyModel.transform.localScale=Vector3.one;
            var kb=MasterpieceAssets.BoundsOf(keyModel);keyModel.transform.localScale*=.14f/Mathf.Max(kb.size.x,kb.size.y,kb.size.z);kb=MasterpieceAssets.BoundsOf(keyModel);keyModel.transform.position-=new Vector3(kb.center.x,kb.min.y,kb.center.z);
            float deskTop=MasterpieceAssets.BoundsOf(GameObject.Find("GameObject/Assets/photo_frame_desk")).max.y;key.transform.position=new Vector3(3.93f,deskTop+.003f,3.59f);kb=MasterpieceAssets.BoundsOf(keyModel);
            var keyItem=key.AddComponent<CollectibleItem>();keyItem.itemId=InventoryManager.KeyId;keyItem.inventory=inventory;keyItem.interactionDistance=2.4f;keyItem.audioSource=Audio(key);keyItem.pickupSound=Tap;var keyZone=MasterpieceAssets.Node("KeyPickupZone",key.transform);keyZone.transform.position=kb.center;keyZone.transform.rotation=Quaternion.identity;var keyBox=keyZone.AddComponent<BoxCollider>();keyBox.isTrigger=true;keyBox.size=Vector3.Max(kb.size,new Vector3(.09f,.045f,.18f));
            var chest=chestRoot.gameObject.AddComponent<AntiqueChestInteraction>();chest.inventory=inventory;chest.drawer=chestRoot.Find("ChestModel/LowerDrawer");chest.audioSource=Audio(chestRoot.gameObject);chest.unlockSound=Tap;chest.interactionDistance=2.5f;
            var model=chestRoot.Find("ChestModel");var bounds=MasterpieceAssets.BoundsOf(model.gameObject);var physical=MasterpieceAssets.Node("PhysicalColliders",chestRoot);var body=physical.AddComponent<BoxCollider>();physical.transform.position=bounds.center;physical.transform.rotation=chestRoot.rotation;body.size=new Vector3(bounds.size.x,bounds.size.y,bounds.size.z);
            LocalBox("DrawerFloorCollision",chest.drawer,new Vector3(0,1.25f,5.59f),new Vector3(25,.4f,17));
            LocalBox("DrawerFrontCollision",chest.drawer,new Vector3(0,3.35f,13.93f),new Vector3(25.3f,6.5f,.49f));
            LocalBox("DrawerLeftCollision",chest.drawer,new Vector3(-12.5f,3.35f,5.59f),new Vector3(.35f,6.5f,16.9f));LocalBox("DrawerRightCollision",chest.drawer,new Vector3(12.5f,3.35f,5.59f),new Vector3(.35f,6.5f,16.9f));
            var hidden=MasterpieceAssets.Node("HiddenFragment03",chest.drawer);var three=Fragment(2,hidden.transform,inventory);three.transform.localPosition=new Vector3(0,1.60f,6.40f);three.transform.localRotation=Quaternion.Euler(90,90,0);three.transform.localScale=Vector3.one/model.lossyScale.x;three.requiredChest=chest;three.gameObject.SetActive(false);chest.hiddenFragment=three;
            inventory.catalog=new[]{one,two,three,keyItem};
            var clue=MasterpieceAssets.Node("ParchmentClue",root.transform);var letter=Object.Instantiate(GameObject.Find("Gameplay/PuzzleI/SecretLetter/OriginalLetter"),clue.transform);letter.name="ReusedLetterModel";letter.transform.position=Vector3.zero;
            var lb=MasterpieceAssets.BoundsOf(letter);if(lb.size.y<lb.size.x&&lb.size.y<lb.size.z)letter.transform.Rotate(-90,0,0,Space.World);lb=MasterpieceAssets.BoundsOf(letter);letter.transform.localScale*=.28f/lb.size.x;lb=MasterpieceAssets.BoundsOf(letter);letter.transform.position-=lb.center;
            var paper=MasterpieceAssets.Lit("RestorationParchment",Color.white);paper.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"UI/AgedPaper.png"));foreach(var renderer in letter.GetComponentsInChildren<Renderer>())if(renderer.name=="Plane001")renderer.sharedMaterial=paper;
            lb=MasterpieceAssets.BoundsOf(letter);var inscription=MasterpieceAssets.Node("Restoration note inscription",clue.transform);inscription.transform.localPosition=new Vector3(0,0,lb.min.z-.001f);var text=inscription.AddComponent<TextMesh>();text.text="THE LOST MASTERPIECE\n\nFind the missing pieces.\n\nExamine this note";text.fontSize=64;text.characterSize=.0015f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color(.18f,.10f,.04f);
            var clueBox=clue.AddComponent<BoxCollider>();clueBox.isTrigger=true;clueBox.size=lb.size+new Vector3(.02f,.02f,.025f);clue.AddComponent<MasterpieceClue>();clue.transform.SetPositionAndRotation(new Vector3(7.425f,1.20f,10.02f),Quaternion.Euler(0,90,0));
            AntiqueChestLidFix.Apply();EditorUtility.SetDirty(inventory);EditorUtility.SetDirty(session);Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Audit();
        }
        public static object Audit()
        {
            var puzzle=Object.FindAnyObjectByType<LostMasterpiecePuzzle>();var inventory=Object.FindAnyObjectByType<InventoryManager>();var chest=Object.FindAnyObjectByType<AntiqueChestInteraction>();
            var report=new{project=Application.dataPath,scene=SceneManager.GetActiveScene().path,root="Gameplay/LostMasterpiecePuzzle_Root",painting="Gameplay/LostMasterpiecePuzzle_Root/PaintingAssembly_Root",chest="Gameplay/LostMasterpiecePuzzle_Root/AntiqueChest_Root",clue="Gameplay/LostMasterpiecePuzzle_Root/ParchmentClue",paintingDimensions=new{width=MasterpieceAssets.PaintingWidth,height=.70f,thickness=.008f,frameOuterWidth=MasterpieceAssets.PaintingWidth+.112f,frameOuterHeight=.812f},sources=Enumerable.Range(1,3).Select(i=>Root+"Models/masterpiece-fragments/masterpiece_fragment_"+i+".png").ToArray(),items=inventory.catalog.Select(item=>new{item.name,item.itemId,position=item.transform.position.ToString("F5"),visible=item.gameObject.activeSelf,parent=item.transform.parent.name,thumbnail=item.fragment==null?null:AssetDatabase.GetAssetPath(item.fragment.thumbnail)}).ToArray(),camera=puzzle.closeup.position.ToString("F5"),chestDrawer=chest.drawer.localPosition.ToString(),materials=puzzle.GetComponentsInChildren<Renderer>(true).Where(r=>r is MeshRenderer).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().Select(m=>new{m.name,shader=m.shader.name,supported=m.shader.isSupported}).ToArray(),notes=new[]{"The supplied PNGs have widths 545, 574 and 553 at common height 941; all copies preserve original pixels and exact aspect ratios.","JapaneseChest is a single-mesh drawer cabinet, not a hinged-lid trunk. Original connected triangle groups were extracted non-destructively; its lower drawer slides open, upper-left drawer stays closed.","Parchment source folder contains a rose. The established original letter mesh and aged-paper UI are reused for the restoration note; no supplied painting was regenerated."}};
            Directory.CreateDirectory("Captures/Phase5");File.WriteAllText("Captures/Phase5/setup-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
    }
}
#endif
