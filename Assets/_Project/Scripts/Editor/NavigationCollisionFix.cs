#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class NavigationCollisionFix
    {
        static readonly string[] Furniture={"sofa_big","sofa_small","sofa_small (1)","sofa_small (2)","tv_desk","tv"};
        static Transform CollisionRoot=>GameObject.Find("Gameplay/EnvironmentCollision").transform;
        static GameObject Source(string name)=>GameObject.Find("GameObject/Assets/"+name);
        static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        static List<Vector2> Hull(GameObject source)
        {
            var points=source.GetComponentsInChildren<MeshFilter>().SelectMany(m=>m.sharedMesh.vertices.Select(v=>m.transform.TransformPoint(v))).Where(p=>p.y>.08f).Select(p=>new Vector2(p.x,p.z)).Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
            var hull=new List<Vector2>();foreach(var p in points){while(hull.Count>=2&&Cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}int lower=hull.Count;
            for(int i=points.Length-2;i>=0;i--){var p=points[i];while(hull.Count>lower&&Cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}hull.RemoveAt(hull.Count-1);return hull;
        }
        static float PointSegment(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
        static float Separation(List<Vector2> a,List<Vector2> b)
        {
            float distance=float.MaxValue;for(int i=0;i<a.Count;i++)for(int j=0;j<b.Count;j++){var aa=a[i];var ab=a[(i+1)%a.Count];var ba=b[j];var bb=b[(j+1)%b.Count];if(Cross(aa,ab,ba)*Cross(aa,ab,bb)<0&&Cross(ba,bb,aa)*Cross(ba,bb,ab)<0)return 0;distance=Mathf.Min(distance,PointSegment(aa,ba,bb),PointSegment(ab,ba,bb),PointSegment(ba,aa,ab),PointSegment(bb,aa,ab));}return distance;
        }
        static string XY(Vector2 point)=>((point.x+.9f)*90).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+","+((12.5f-point.y)*90).ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
        public static object Audit(string phase)
        {
            var cc=Object.FindAnyObjectByType<VintageFirstPersonController>().GetComponent<CharacterController>();var sofa=Hull(Source("sofa_big"));var north=Hull(Source("sofa_small"));var south=Hull(Source("sofa_small (1)"));
            var proxy=CollisionRoot.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("Furniture_sofa")).ToArray();var sb=new StringBuilder();sb.Append("<svg xmlns='http://www.w3.org/2000/svg' width='800' height='630' viewBox='0 0 800 630'><rect width='800' height='630' fill='#f4ead6'/><text x='20' y='25' font-size='18'>Furniture collision — "+phase+"</text><text x='20' y='49' font-size='12'>Blue: visible geometry footprint. Red dashed: broad box proxy. Green: exact collision mesh installed.</text>");
            foreach(string name in Furniture)
            {
                var hull=Hull(Source(name));sb.Append("<polygon points='"+string.Join(" ",hull.Select(XY))+"' fill='#718a94' fill-opacity='.38' stroke='#314e5c' stroke-width='1.5'/>");var center=hull.Aggregate(Vector2.zero,(a,p)=>a+p)/hull.Count;var xy=XY(center).Split(',');sb.Append("<text x='"+xy[0]+"' y='"+xy[1]+"' font-size='11'>"+name+"</text>");
            }
            foreach(var box in proxy)
            {
                var b=box.bounds;if(b.size.sqrMagnitude==0){var center=box.transform.TransformPoint(box.center);var size=Vector3.Scale(box.size,box.transform.lossyScale);b=new Bounds(center,size);}string point=XY(new Vector2(b.min.x,b.max.z));var split=point.Split(',');sb.Append("<rect x='"+split[0]+"' y='"+split[1]+"' width='"+(b.size.x*90).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"' height='"+(b.size.z*90).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"' fill='none' stroke='"+(box.enabled?"#b14335":"#4a7850")+"' stroke-width='2' stroke-dasharray='5 3'/>");
            }
            sb.Append("<circle cx='572' cy='297' r='"+(cc.radius*90).ToString(System.Globalization.CultureInfo.InvariantCulture)+"' fill='none' stroke='#96702d' stroke-width='2'/><text x='20' y='607' font-size='13'>Player capsule diameter: "+(cc.radius*2).ToString("F2")+" m. Mesh footprint includes rounded and rotated corners.</text></svg>");File.WriteAllText("Captures/NavigationFix/collider-map-"+phase+".svg",sb.ToString());
            var report=new{phase,player=new{cc.radius,cc.height,cc.skinWidth,cc.stepOffset,cc.slopeLimit,cc.minMoveDistance},projectedHullSeparation=new{north=Separation(sofa,north),south=Separation(sofa,south)},broadBoxGap=new{north=.29f,south=.14f},exactMeshes=CollisionRoot.GetComponentsInChildren<MeshCollider>().Count(c=>c.transform.parent!=CollisionRoot),paintingDistance=Object.FindAnyObjectByType<LostMasterpiecePuzzle>().interactionDistance};
            File.WriteAllText("Captures/NavigationFix/audit-"+phase+".json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
        static void Fit(BoxCollider box,GameObject source)
        {
            if(box.transform.Find("AccurateCollisionMeshes")!=null)return;
            var root=new GameObject("AccurateCollisionMeshes");root.transform.SetParent(box.transform,false);
            foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
            {
                var renderer=filter.GetComponent<Renderer>();if(renderer==null||!renderer.enabled||!filter.gameObject.activeInHierarchy)continue;
                var g=new GameObject("Solid_"+filter.name);g.transform.SetParent(root.transform,false);g.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);g.transform.localScale=filter.transform.lossyScale;
                var collider=g.AddComponent<MeshCollider>();collider.convex=false;collider.sharedMesh=filter.sharedMesh;
            }
            box.enabled=false;
        }
        public static object Apply()
        {
            if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/_Project/Scenes/VintageRoom_Main.unity"||!Application.dataPath.Replace('\\','/').EndsWith("/VintageSecretRoom/Assets"))throw new InvalidOperationException("Wrong scene, project or mode.");
            foreach(string name in Furniture){var box=CollisionRoot.Find("Furniture_"+name).GetComponent<BoxCollider>();Fit(box,Source(name));}
            foreach(string name in new[]{"light_tall (3)","light_tall (4)","light_tall (5)"})
            {
                var source=GameObject.Find("GameObject/Indoor Lighting/"+name);if(source==null)throw new InvalidOperationException("Missing floor lamp: "+name);
                Fit(CollisionRoot.Find("Furniture_"+name).GetComponent<BoxCollider>(),source);
            }
            var puzzle=Object.FindAnyObjectByType<LostMasterpiecePuzzle>();puzzle.interactionDistance=2.85f;var zone=(BoxCollider)puzzle.interactionZone;zone.center=new Vector3(0,0,-.05f);zone.size=new Vector3(1.40f,.86f,.06f);EditorUtility.SetDirty(puzzle);EditorUtility.SetDirty(zone);
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Audit("after");
        }
        public static object Paths(string phase,float radius=.23f)
        {
            const float step=.075f;const int nx=109,nz=82;var free=new bool[nx*nz];
            Func<int,int,Vector3> pos=(x,z)=>new Vector3(-.65f+x*step,.06f,6.05f+z*step);
            Func<Vector3,bool> clear=p=>!Physics.CheckCapsule(p+Vector3.up*radius,p+Vector3.up*(1.75f-radius),radius,~(1<<2),QueryTriggerInteraction.Ignore);
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)free[z*nx+x]=clear(pos(x,z));
            var routes=new List<object>();
            foreach(var pair in new[]{new[]{new Vector3(2.65f,0,9.9f),new Vector3(5.45f,0,9.2f)},new[]{new Vector3(2.65f,0,7.7f),new Vector3(5.45f,0,9.2f)}})
            {
                int startX=Mathf.RoundToInt((pair[0].x+.65f)/step),startZ=Mathf.RoundToInt((pair[0].z-6.05f)/step),endX=Mathf.RoundToInt((pair[1].x+.65f)/step),endZ=Mathf.RoundToInt((pair[1].z-6.05f)/step);int start=startZ*nx+startX,end=endZ*nx+endX;var prev=Enumerable.Repeat(-1,free.Length).ToArray();var q=new Queue<int>();if(free[start]){q.Enqueue(start);prev[start]=start;}
                while(q.Count>0&&prev[end]<0)
                {
                    int a=q.Dequeue(),x=a%nx,z=a/nx;for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){if(dx==0&&dz==0)continue;int xx=x+dx,zz=z+dz;if(xx<0||xx>=nx||zz<0||zz>=nz)continue;int b=zz*nx+xx;if(!free[b]||prev[b]>=0)continue;if(!clear((pos(x,z)+pos(xx,zz))*.5f))continue;prev[b]=a;q.Enqueue(b);}
                }
                var path=new List<Vector3>();if(prev[end]>=0){for(int i=end;i!=start;i=prev[i])path.Add(pos(i%nx,i/nx));path.Add(pos(startX,startZ));path.Reverse();}
                routes.Add(new{from=pair[0].ToString(),to=pair[1].ToString(),found=path.Count>0,points=path.Select(p=>new[]{p.x,p.y,p.z}).ToArray()});
            }
            File.WriteAllText("Captures/NavigationFix/paths-"+phase+".json",Newtonsoft.Json.JsonConvert.SerializeObject(new{radius,step,routes},Newtonsoft.Json.Formatting.Indented));return new{radius,routes=routes.Select(r=>r).ToArray()};
        }
    }
}
#endif
