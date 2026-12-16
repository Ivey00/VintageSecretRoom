#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class MasterpieceAssets
    {
        public const string Root="Assets/_Project/";
        public const float PaintingHeight=.70f;
        public static readonly int[] PixelWidths={545,574,553};
        public static float Width(int i)=>PaintingHeight*PixelWidths[i]/941f;
        public static float PaintingWidth=>PaintingHeight*1672/941f;
        public static GameObject Node(string name,Transform parent){var o=new GameObject(name);o.transform.SetParent(parent,false);return o;}
        public static Material Lit(string name,Color color)
        {
            string path=Root+"Materials/Masterpiece/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m!=null)return m;
            m=new Material(Shader.Find("HDRP/Lit"));m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(m,path);return m;
        }
        public static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material,bool collision=false)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision)Object.DestroyImmediate(o.GetComponent<Collider>());return o;
        }
        public static Bounds BoundsOf(GameObject obj)
        {
            var renderers=obj.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;
        }
        public static void Prepare()
        {
            foreach(var folder in new[]{"Materials/Masterpiece","Textures/Masterpiece","Meshes/Masterpiece","Prefabs/Masterpiece"})Directory.CreateDirectory(Root+folder);
            AssetDatabase.Refresh();
            for(int i=0;i<3;i++)
            {
                string source=Root+"Models/masterpiece-fragments/masterpiece_fragment_"+(i+1)+".png";string copy=Root+"Textures/Masterpiece/Fragment0"+(i+1)+".png";
                if(!File.Exists(copy))File.Copy(source,copy);AssetDatabase.ImportAsset(copy);
                var importer=(TextureImporter)AssetImporter.GetAtPath(copy);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.alphaIsTransparency=false;importer.sRGBTexture=true;importer.SaveAndReimport();
                var material=Lit("Fragment0"+(i+1),Color.white);material.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(copy));EditorUtility.SetDirty(material);
                string meshPath=Root+"Meshes/Masterpiece/Canvas0"+(i+1)+".asset";
                if(AssetDatabase.LoadAssetAtPath<Mesh>(meshPath)==null)
                {
                    float w=Width(i),h=PaintingHeight;var mesh=new Mesh();mesh.name="Precise original artwork canvas 0"+(i+1);
                    mesh.vertices=new[]{new Vector3(-w/2,-h/2,0),new Vector3(w/2,-h/2,0),new Vector3(-w/2,h/2,0),new Vector3(w/2,h/2,0)};
                    mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,2,3,1};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,meshPath);
                }
            }
            MakeChestMeshes();AssetDatabase.SaveAssets();
        }
        public static GameObject Canvas(int index,Transform parent,string name)
        {
            var root=Node(name,parent);var backing=Lit("CanvasLinen",new Color(.30f,.24f,.15f));
            Box("CanvasEdges",root.transform,Vector3.zero,new Vector3(Width(index),PaintingHeight,.008f),backing);
            var face=Node("OriginalArtwork",root.transform);face.transform.localPosition=new Vector3(0,0,-.0041f);face.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Meshes/Masterpiece/Canvas0"+(index+1)+".asset");face.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Masterpiece/Fragment0"+(index+1)+".mat");return root;
        }
        public static GameObject Frame(Transform parent)
        {
            var root=Node("PaintingAssembly_Root",parent);var wood=Lit("AgedDarkWood",new Color(.08f,.038f,.016f));var brass=Lit("OldBrass",new Color(.50f,.33f,.11f));var linen=Lit("RecessedLinen",new Color(.055f,.042f,.025f));float w=PaintingWidth,h=PaintingHeight;
            var frame=Node("PaintingFrame",root.transform);
            Box("TopRail",frame.transform,new Vector3(0,h/2+.028f,-.015f),new Vector3(w+.112f,.056f,.055f),wood,true);
            Box("BottomRail",frame.transform,new Vector3(0,-h/2-.028f,-.015f),new Vector3(w+.112f,.056f,.055f),wood,true);
            Box("LeftRail",frame.transform,new Vector3(-w/2-.028f,0,-.015f),new Vector3(.056f,h,.055f),wood,true);
            Box("RightRail",frame.transform,new Vector3(w/2+.028f,0,-.015f),new Vector3(.056f,h,.055f),wood,true);
            for(int side=0;side<4;side++)
            {
                bool horizontal=side<2;var at=horizontal?new Vector3(0,(side==0?1:-1)*(h/2+.004f),-.046f):new Vector3((side==2?1:-1)*(w/2+.004f),0,-.046f);
                Box("Brass inner molding",frame.transform,at,horizontal?new Vector3(w+.02f,.008f,.006f):new Vector3(.008f,h,.006f),brass);
            }
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)Box("Brass corner",frame.transform,new Vector3(x*(w/2+.029f),y*(h/2+.029f),-.044f),new Vector3(.022f,.022f,.009f),brass);
            Box("CanvasBacking",root.transform,new Vector3(0,0,.006f),new Vector3(w,h,.012f),linen,true);
            var targets=Node("PlacementTargets",root.transform);var fragments=Node("PlacedFragments",root.transform);float edge=-w/2;
            string[] names={"Slot_Left","Slot_Center","Slot_Right"};
            for(int i=0;i<3;i++)
            {
                var slot=Node(names[i],targets.transform);slot.transform.localPosition=new Vector3(edge+Width(i)/2,0,-.009f);
                var fragment=Canvas(i,fragments.transform,"Assembled_Fragment_0"+(i+1));fragment.transform.localPosition=slot.transform.localPosition;
                edge+=Width(i);
            }
            var focus=Node("LookAtTarget",root.transform);focus.transform.localPosition=new Vector3(0,0,-.013f);
            var view=Node("CameraTarget",root.transform);view.transform.localPosition=new Vector3(0,0,-1.68f);view.transform.localRotation=Quaternion.LookRotation(focus.transform.localPosition-view.transform.localPosition,Vector3.up);
            return root;
        }
        public static void MakeChestMeshes()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Models/antique-chest/source/JapaneseChest.fbx").GetComponent<MeshFilter>().sharedMesh;
            var vertices=source.vertices;var triangles=source.triangles;int[] parents=Enumerable.Range(0,vertices.Length).ToArray();Func<int,int> find=i=>{while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}return i;};var weld=new Dictionary<string,int>();
            for(int i=0;i<vertices.Length;i++){var v=vertices[i];string key=Mathf.RoundToInt(v.x*1000)+","+Mathf.RoundToInt(v.y*1000)+","+Mathf.RoundToInt(v.z*1000);if(weld.TryGetValue(key,out int other))parents[find(i)]=find(other);else weld[key]=i;}
            for(int i=0;i<triangles.Length;i+=3){parents[find(triangles[i])]=find(triangles[i+1]);parents[find(triangles[i+2])]=find(triangles[i+1]);}
            var componentBounds=Enumerable.Range(0,vertices.Length).GroupBy(find).ToDictionary(g=>g.Key,g=>{var b=new Bounds(vertices[g.First()],Vector3.zero);foreach(int i in g)b.Encapsulate(vertices[i]);return b;});
            var buckets=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<triangles.Length;i+=3)
            {
                var b=componentBounds[find(triangles[i])];
                bool lower=b.max.y<7 && (b.max.z>10 || b.size.x>24 && b.max.z>13);
                bool upper=b.min.y>20 && b.max.x<0 && b.max.z>7;
                int bucket=lower?1:upper?2:0;buckets[bucket].AddRange(new[]{triangles[i],triangles[i+1],triangles[i+2]});
            }
            string[] names={"ChestBody","LowerDrawer","UpperLeftDrawer"};
            for(int i=0;i<3;i++)
            {
                string path=Root+"Meshes/Masterpiece/"+names[i]+".asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(path)!=null)continue;
                var used=buckets[i].Distinct().ToArray();var map=used.Select((old,index)=>new{old,index}).ToDictionary(p=>p.old,p=>p.index);
                var mesh=new Mesh();mesh.name="Original JapaneseChest - "+names[i];mesh.vertices=used.Select(n=>vertices[n]).ToArray();mesh.normals=used.Select(n=>source.normals[n]).ToArray();mesh.uv=used.Select(n=>source.uv[n]).ToArray();if(source.tangents.Length==vertices.Length)mesh.tangents=used.Select(n=>source.tangents[n]).ToArray();mesh.triangles=buckets[i].Select(n=>map[n]).ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
            }
            Directory.CreateDirectory("Captures/Phase5");File.WriteAllText("Captures/Phase5/chest-extraction.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{originalTriangles=triangles.Length/3,parts=names.Select((name,i)=>new{name,triangles=buckets[i].Count/3}).ToArray(),policy="Original triangles, normals and UVs copied by welded connected components; no source mesh edited. Initially open lower and upper-left drawers closed via derived local translations; lower drawer will slide out to unlock."},Newtonsoft.Json.Formatting.Indented));
        }
        public static GameObject Chest(Transform parent)
        {
            var root=Node("AntiqueChest_Root",parent);var model=Node("ChestModel",root.transform);model.transform.localScale=Vector3.one*(.82f/27.563f);
            var material=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/ModelLibrary/JapaneseChest.prefab").GetComponent<Renderer>().sharedMaterial;
            string[] names={"ChestBody","LowerDrawer","UpperLeftDrawer"};
            foreach(string name in names)
            {
                var part=Node(name,model.transform);part.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Meshes/Masterpiece/"+name+".asset");part.AddComponent<MeshRenderer>().sharedMaterial=material;
                if(name=="LowerDrawer")part.transform.localPosition=new Vector3(0,0,-10.614f);if(name=="UpperLeftDrawer")part.transform.localPosition=new Vector3(0,0,-4.296f);
            }
            var b=BoundsOf(model);model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);return root;
        }
        public static object Preview()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode.");Prepare();
            var root=GameObject.Find("LostMasterpiece_AssemblyVerification");if(root==null)root=new GameObject("LostMasterpiece_AssemblyVerification");
            if(root.transform.childCount==0)
            {
                var frame=Frame(root.transform);frame.transform.SetPositionAndRotation(new Vector3(7.42f,1.72f,10.65f),Quaternion.Euler(0,90,0));
                var chest=Chest(root.transform);chest.transform.SetPositionAndRotation(new Vector3(6.15f,.045f,11.48f),Quaternion.Euler(0,180,0));
            }
            AssetDatabase.SaveAssets();return new{paintingWidth=PaintingWidth,paintingHeight=PaintingHeight,fragmentWidths=Enumerable.Range(0,3).Select(Width).ToArray(),source="Assets/_Project/Models/masterpiece-fragments",previewRoot=root.name};
        }
    }
}
#endif
