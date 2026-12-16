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
    public static class AntiqueChestLidFix
    {
        const string Root="Assets/_Project/";
        static GameObject Node(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g;}
        static Mesh WoodMesh()
        {
            string path=Root+"Meshes/Masterpiece/HingedChestWoodBox.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null)return existing;
            var temporary=GameObject.CreatePrimitive(PrimitiveType.Cube);var mesh=Object.Instantiate(temporary.GetComponent<MeshFilter>().sharedMesh);Object.DestroyImmediate(temporary);
            mesh.name="Chest panels - original wood atlas region";mesh.uv=mesh.uv.Select(uv=>new Vector2(.30f+uv.x*.13f,.30f+uv.y*.18f)).ToArray();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Material Wood()
        {
            string path=Root+"Materials/Masterpiece/HingedChestWood.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/ModelLibrary/JapaneseChest.prefab").GetComponent<Renderer>().sharedMaterial;
            material=new Material(source);material.name="HingedChestWood";material.SetColor("_BaseColor",new Color(.75f,.68f,.58f));material.SetFloat("_Smoothness",.18f);AssetDatabase.CreateAsset(material,path);return material;
        }
        static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material,bool solid=true)
        {
            var g=Node(name,parent);g.transform.localPosition=position;g.transform.localScale=size;g.AddComponent<MeshFilter>().sharedMesh=WoodMesh();g.AddComponent<MeshRenderer>().sharedMaterial=material;if(solid)g.AddComponent<BoxCollider>();return g;
        }
        public static object Apply()
        {
            if(Application.isPlaying||!Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets"))throw new InvalidOperationException("Use VintageSecretRoom in Edit mode.");
            var chest=Object.FindAnyObjectByType<AntiqueChestInteraction>();if(chest==null)throw new InvalidOperationException("Chest not found.");
            if(chest.lidPivot!=null){EnsureReadability(chest);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Audit();}
            var root=chest.transform;var originalPosition=root.position;var originalRotation=root.rotation;var originalScale=root.localScale;
            var fragment=chest.hiddenFragment;
            var preserved=Node("OriginalCabinet_Preserved",root);
            var oldModel=root.Find("ChestModel");var oldColliders=root.Find("PhysicalColliders");
            oldModel.SetParent(preserved.transform,true);if(oldColliders!=null)oldColliders.SetParent(preserved.transform,true);
            var wood=Wood();var brass=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Masterpiece/OldBrass.mat");
            const float w=.8092f,d=.55633f,h=.52f,t=.025f;
            var body=Node("HingedChestBody",root);
            Box("Floor",body.transform,new Vector3(0,.016f,0),new Vector3(w,.032f,d),wood);
            Box("FrontWall",body.transform,new Vector3(0,h/2,d/2-t/2),new Vector3(w-2*t,h,t),wood);
            Box("RearWall",body.transform,new Vector3(0,h/2,-d/2+t/2),new Vector3(w-2*t,h,t),wood);
            Box("LeftWall",body.transform,new Vector3(-w/2+t/2,h/2,0),new Vector3(t,h,d),wood);
            Box("RightWall",body.transform,new Vector3(w/2-t/2,h/2,0),new Vector3(t,h,d),wood);
            foreach(int sign in new[]{-1,1})
            {
                Box("Front brass band",body.transform,new Vector3(sign*.27f,h/2,d/2+.002f),new Vector3(.016f,h-.025f,.006f),brass,false);
                Box("Side brass corner",body.transform,new Vector3(sign*(w/2+.001f),h/2,d/2-.018f),new Vector3(.005f,h,.032f),brass,false);
            }
            Box("Lock plate",body.transform,new Vector3(0,.45f,d/2+.005f),new Vector3(.055f,.07f,.008f),brass,false);
            var dark=new Material(Shader.Find("HDRP/Lit"));dark.name="ChestKeyhole";dark.SetColor("_BaseColor",new Color(.018f,.012f,.006f));string darkPath=Root+"Materials/Masterpiece/ChestKeyhole.mat";var oldDark=AssetDatabase.LoadAssetAtPath<Material>(darkPath);if(oldDark==null)AssetDatabase.CreateAsset(dark,darkPath);else{Object.DestroyImmediate(dark);dark=oldDark;}
            Box("Keyhole",body.transform,new Vector3(0,.452f,d/2+.010f),new Vector3(.009f,.021f,.002f),dark,false);
            var inside=Node("Interior",root);Box("Raised canvas tray",inside.transform,new Vector3(0,.301f,0),new Vector3(w-.064f,.016f,d-.068f),wood);
            var pivot=Node("LidPivot",root);pivot.transform.localPosition=new Vector3(0,h,-d/2);
            Box("Solid wooden lid",pivot.transform,new Vector3(0,.0225f,d/2),new Vector3(w,.045f,d),wood);
            foreach(int sign in new[]{-1,1})
            {
                Box("Lid brass band",pivot.transform,new Vector3(sign*.27f,.046f,d/2),new Vector3(.016f,.004f,d),brass,false);
                Box("Lid underside batten",pivot.transform,new Vector3(sign*.26f,-.008f,d/2),new Vector3(.025f,.016f,d-.03f),wood,false);
                var hinge=GameObject.CreatePrimitive(PrimitiveType.Cylinder);hinge.name="Rear hinge";hinge.transform.SetParent(body.transform,false);hinge.transform.localPosition=new Vector3(sign*.25f,h,-d/2);hinge.transform.localRotation=Quaternion.Euler(0,0,90);hinge.transform.localScale=new Vector3(.023f,.045f,.023f);hinge.GetComponent<Renderer>().sharedMaterial=brass;Object.DestroyImmediate(hinge.GetComponent<Collider>());
            }
            Box("Lid latch",pivot.transform,new Vector3(0,-.018f,d+.004f),new Vector3(.035f,.055f,.009f),brass,false);
            fragment.transform.SetParent(inside.transform,false);fragment.transform.localScale=Vector3.one;fragment.transform.localPosition=new Vector3(0,.3131f,.015f);fragment.transform.localRotation=Quaternion.Euler(90,90,0);fragment.gameObject.SetActive(false);
            var outline=Node("Pickup brass outline",fragment.transform);float fw=fragment.transform.Find("ThinOriginalCanvas/OriginalArtwork").GetComponent<MeshFilter>().sharedMesh.bounds.size.x;const float fh=.70f;
            var accent=new Material(Shader.Find("HDRP/Unlit"));accent.name="ChestFragmentAccent";accent.SetColor("_UnlitColor",new Color(.38f,.25f,.09f));string accentPath=Root+"Materials/Masterpiece/ChestFragmentAccent.mat";var oldAccent=AssetDatabase.LoadAssetAtPath<Material>(accentPath);if(oldAccent==null)AssetDatabase.CreateAsset(accent,accentPath);else{Object.DestroyImmediate(accent);accent=oldAccent;}
            for(int side=0;side<4;side++)
            {
                bool horizontal=side<2;Box("Fragment identification edge",outline.transform,horizontal?new Vector3(0,(side==0?1:-1)*(fh/2+.005f),-.005f):new Vector3((side==2?1:-1)*(fw/2+.005f),0,-.005f),horizontal?new Vector3(fw+.012f,.002f,.001f):new Vector3(.002f,fh+.012f,.001f),accent,false);
            }
            preserved.SetActive(false);EnsureReadability(chest);chest.lidPivot=pivot.transform;chest.openingAngle=100;chest.openingSeconds=.95f;
            if(Vector3.Distance(root.position,originalPosition)>.000001f||Quaternion.Angle(root.rotation,originalRotation)>.001f||Vector3.Distance(root.localScale,originalScale)>.000001f)throw new InvalidOperationException("Root placement changed.");
            EditorUtility.SetDirty(chest);Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Audit();
        }
        static void EnsureReadability(AntiqueChestInteraction chest)
        {
            var fragment=chest.hiddenFragment.transform;
            if(fragment.Find("FragmentReadabilityLight")!=null)return;
            var source=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Point&&l.transform.childCount==0&&l.GetComponents<Component>().Length==3);
            var copy=Object.Instantiate(source.gameObject,fragment);copy.name="FragmentReadabilityLight";
            copy.transform.position=fragment.position+Vector3.up*.14f;copy.transform.localScale=Vector3.one;
            var light=copy.GetComponent<Light>();light.lightUnit=UnityEngine.Rendering.LightUnit.Candela;light.intensity=.25f;light.range=.65f;light.color=new Color(1,.83f,.64f);light.shadows=LightShadows.None;light.enabled=true;
        }
        public static object Audit()
        {
            var c=Object.FindAnyObjectByType<AntiqueChestInteraction>();var report=new{root=c.transform.position.ToString("F6"),rotation=c.transform.eulerAngles.ToString("F4"),scale=c.transform.lossyScale.ToString(),hinge=c.lidPivot.localPosition.ToString("F6"),angle=c.openingAngle,fragment=c.hiddenFragment.transform.position.ToString("F6"),oldCabinetInactive=!c.transform.Find("OriginalCabinet_Preserved").gameObject.activeSelf,activeSolids=c.GetComponentsInChildren<Collider>().Where(x=>!x.isTrigger).Select(x=>new{x.name,bounds=x.bounds.ToString()}).ToArray()};Directory.CreateDirectory("Captures/ChestFix");File.WriteAllText("Captures/ChestFix/fix-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
    }
}
#endif
