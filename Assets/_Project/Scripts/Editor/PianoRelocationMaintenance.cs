#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace VintageSecretRoom.Editor
{
    public static class PianoRelocationMaintenance
    {
        const string Folder="Captures/PianoRelocation/";
        public static object Synchronize()
        {
            var scene=SceneManager.GetActiveScene();
            if(Application.isPlaying || !Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets") || scene.path!="Assets/_Project/Scenes/VintageRoom_Main.unity")throw new InvalidOperationException("Wrong project, scene or mode.");
            var piano=UnityEngine.Object.FindAnyObjectByType<SilentMelodyPiano>();var root=piano.transform;var model=root.Find("OriginalPiano");
            var baseline=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/SilentMelodyPiano.prefab").transform.Find("OriginalPiano");
            var position=model.position;var rotation=model.rotation;var scale=model.lossyScale;
            // Recover the root pose from the deliberately placed model and its original bind pose.
            // This moves the rig to the model, without moving the model back to the rig.
            Matrix4x4 desired=model.localToWorldMatrix*Matrix4x4.TRS(baseline.localPosition,baseline.localRotation,baseline.localScale).inverse;
            Transform parent=model.parent;model.SetParent(root.parent,true);
            Undo.RecordObject(root,"Synchronize piano rig to placed model");
            root.SetPositionAndRotation(desired.GetColumn(3),desired.rotation);
            Vector3 parentScale=root.parent==null?Vector3.one:root.parent.lossyScale;
            Vector3 desiredScale=desired.lossyScale;root.localScale=new Vector3(desiredScale.x/parentScale.x,desiredScale.y/parentScale.y,desiredScale.z/parentScale.z);
            model.SetParent(parent,true);
            if(Vector3.Distance(position,model.position)>.00001f || Quaternion.Angle(rotation,model.rotation)>.001f || Vector3.Distance(scale,model.lossyScale)>.00001f)throw new InvalidOperationException("Placed model changed unexpectedly.");
            var focus=root.Find("KeyboardFocus");if(focus==null){var g=new GameObject("KeyboardFocus");focus=g.transform;focus.SetParent(root,false);}
            var keys=piano.GetComponentsInChildren<PianoKey>();var white=keys.Where(k=>!k.note.Contains("#")).ToArray();
            focus.position=white.Aggregate(Vector3.zero,(v,k)=>v+k.transform.position)/white.Length;
            piano.lookAtTarget=focus;piano.closeup.rotation=Quaternion.LookRotation(focus.position-piano.closeup.position,root.up);
            // Keep the existing view's local offset and interface; adjust distance only if needed
            // to fit the full 88-key keyboard within the unobscured center of the screen.
            var camera=UnityEngine.Object.FindAnyObjectByType<GameplaySession>().player.view;
            var oldPosition=camera.transform.position;var oldRotation=camera.transform.rotation;float oldFov=camera.fieldOfView;
            camera.transform.SetPositionAndRotation(piano.closeup.position,piano.closeup.rotation);camera.fieldOfView=42;
            int iterations=0;
            while(iterations++<30 && keys.Any(k=>{var v=camera.WorldToViewportPoint(k.transform.position);return v.z<=0||v.x<.05f||v.x>.95f||v.y<.25f||v.y>.82f;}))
            {
                piano.closeup.position=focus.position+(piano.closeup.position-focus.position)*1.025f;
                camera.transform.SetPositionAndRotation(piano.closeup.position,piano.closeup.rotation);
            }
            camera.transform.SetPositionAndRotation(oldPosition,oldRotation);camera.fieldOfView=oldFov;
            EditorUtility.SetDirty(piano);Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            return Audit();
        }
        public static object Audit()
        {
            var p=UnityEngine.Object.FindAnyObjectByType<SilentMelodyPiano>();var m=p.transform.Find("OriginalPiano");var keys=p.GetComponentsInChildren<PianoKey>();
            var original=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Folder+"before-state.json"));
            var oldModel=original["model"];Vector3 beforePosition=oldModel["position"].ToObject<Vector3>();Quaternion beforeRotation=oldModel["rotation"].ToObject<Quaternion>();Vector3 beforeScale=oldModel["localScale"].ToObject<Vector3>();
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t.GetEntityId().ToString());
            var unrelated=original["nodes"].Where(n=>!(bool)n["piano"]).ToArray();
            var changed=unrelated.Where(n=>!all.ContainsKey((string)n["id"]) || Vector3.Distance(all[(string)n["id"]].position,n["position"].ToObject<Vector3>())>.00001f || Quaternion.Angle(all[(string)n["id"]].rotation,n["rotation"].ToObject<Quaternion>())>.001f || Vector3.Distance(all[(string)n["id"]].lossyScale,n["scale"].ToObject<Vector3>())>.00001f).Select(n=>(string)n["name"]).ToArray();
            var report=new{scene=SceneManager.GetActiveScene().path,root="Gameplay/PuzzleI/Piano",modelPosition=m.position.ToString("F6"),modelRotation=m.eulerAngles.ToString("F6"),modelScale=m.lossyScale.ToString("F6"),modelPositionPreserved=Vector3.Distance(beforePosition,m.position)<.00001f,modelRotationPreserved=Quaternion.Angle(beforeRotation,m.rotation)<.001f,modelLocalScalePreserved=Vector3.Distance(beforeScale,m.localScale)<.00001f,unrelatedChecked=unrelated.Length,unrelatedChanged=changed,keys=keys.Length,blackMeshes=keys.Count(k=>k.movingMesh!=null),samples=keys.Count(k=>k.sample!=null),camera=p.closeup.position.ToString("F6"),focus=p.lookAtTarget.position.ToString("F6"),interaction=p.transform.Find("InteractionZone").position.ToString("F6"),distance=p.interactionDistance,worldCanvases=p.GetComponentsInChildren<Canvas>(true).Length};
            File.WriteAllText(Folder+"synchronization-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
    }
}
#endif
