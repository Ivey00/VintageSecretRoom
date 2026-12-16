#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.Collections;
using Object = UnityEngine.Object;
namespace VintageSecretRoom.Editor
{
    public static class FrozenTimeSetup
    {
        const string Root = "Assets/_Project/";
        const string Generated = Root + "Meshes/FrozenTime/";
        static GameObject Node(string name, Transform parent) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g; }
        static Bounds BoundsOf(GameObject go) { var rr = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); return b; }
        static Material Lit(string name, Color color)
        {
            string path = Root + "Materials/FrozenTime/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("HDRP/Lit")); mat.name = name; AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", .35f); return mat;
        }
        static GameObject Model(string name, Transform parent)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/ModelLibrary/" + name + ".prefab"));
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.transform.SetParent(parent, false); g.transform.localPosition = Vector3.zero; return g;
        }
        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var g = Node(name, parent); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = material; return g;
        }
        static AudioSource Audio(GameObject g) { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; return a; }
        static void FillLight(Transform parent, float intensity, float height)
        {
            var source = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Point && l.GetComponents<Component>().Length == 3 && l.transform.childCount == 0);
            var g = Object.Instantiate(source.gameObject, parent); g.name = "WarmInspectionLight"; g.transform.localPosition = new Vector3(0, height, .025f); g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            var l = g.GetComponent<Light>(); l.lightUnit = UnityEngine.Rendering.LightUnit.Candela; l.intensity = intensity; l.range = .8f; l.color = new Color(1, .86f, .68f); l.shadows = LightShadows.None; l.enabled = true;
        }
        static void WatchMeshes(out Mesh body, out Mesh hour, out Mesh minute, out Material material, out float hourY, out float minuteY)
        {
            var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/ModelLibrary/PocketWatch.prefab"));
            source.transform.position = Vector3.zero;
            try
            {
                var f = source.GetComponent<MeshFilter>(); var mesh = f.sharedMesh; material = f.GetComponent<Renderer>().sharedMaterial;
                if (mesh.vertexCount != 41973) throw new InvalidOperationException("Watch source changed; inspect geometry before splitting.");
                Vector3[] vv, nn; Vector2[] tt; int[] indices;
                using (var d = MeshUtility.AcquireReadOnlyMeshData(mesh))
                using (var v = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
                using (var n = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
                using (var uv = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp))
                using (var ind = new NativeArray<int>(d[0].GetSubMesh(0).indexCount, Allocator.Temp))
                {
                    d[0].GetVertices(v); d[0].GetNormals(n); d[0].GetUVs(0, uv); d[0].GetIndices(ind, 0);
                    var rotation = Quaternion.Euler(0, 180, 0);
                    vv = v.Select(p => rotation * f.transform.TransformVector(p)).ToArray(); nn = n.Select(p => rotation * f.transform.TransformDirection(p)).ToArray(); tt = uv.ToArray(); indices = ind.ToArray();
                }
                var parents = Enumerable.Range(0, vv.Length).ToArray();
                Func<int, int> find = null; find = i => parents[i] == i ? i : parents[i] = find(parents[i]);
                var welded = new Dictionary<string, int>();
                for (int i = 0; i < vv.Length; i++)
                {
                    var p = vv[i]; string key = Mathf.Round(p.x * 10000000) + ":" + Mathf.Round(p.y * 10000000) + ":" + Mathf.Round(p.z * 10000000);
                    if (welded.TryGetValue(key, out int old)) parents[find(i)] = find(old); else welded[key] = i;
                }
                for (int i = 0; i < indices.Length; i += 3) { parents[find(indices[i + 1])] = find(indices[i]); parents[find(indices[i + 2])] = find(indices[i]); }
                var groups = Enumerable.Range(0, vv.Length).GroupBy(find).ToArray();
                Func<int, Bounds> bounds = id => { var pts = groups.Single(g => g.Key == id).Select(i => vv[i]).ToArray(); var b = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) b.Encapsulate(p); return b; };
                // These geometric islands were inspected on the actual imported asset; no original asset is edited.
                int h = groups.Single(g => g.Count() == 148 && bounds(g.Key).size.y < .001f).Key;
                int m = groups.Single(g => g.Count() == 158 && bounds(g.Key).size.y < .001f).Key;
                int second = groups.Single(g => g.Count() == 58 && bounds(g.Key).size.y < .001f).Key;
                int glass = groups.Single(g => g.Count() == 129 && bounds(g.Key).size.x > .06f).Key;
                hourY = bounds(h).center.y; minuteY = bounds(m).center.y;
                var hidden = new HashSet<int> { h, m, second, glass };
                Func<string, Func<int, bool>, bool, Mesh> extract = (name, include, normalize) =>
                {
                    var used = Enumerable.Range(0, vv.Length).Where(i => include(find(i))).ToArray();
                    var map = new Dictionary<int, int>(); for (int i = 0; i < used.Length; i++) map[used[i]] = i;
                    float y = normalize ? used.Average(i => vv[i].y) : 0;
                    var tip = used.OrderByDescending(i => vv[i].x * vv[i].x + vv[i].z * vv[i].z).First();
                    var q = normalize ? Quaternion.Euler(0, -Mathf.Atan2(vv[tip].x, vv[tip].z) * Mathf.Rad2Deg, 0) : Quaternion.identity;
                    var result = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    result.vertices = used.Select(i => q * (vv[i] - Vector3.up * y)).ToArray(); result.normals = used.Select(i => q * nn[i]).ToArray(); result.uv = used.Select(i => tt[i]).ToArray();
                    var triangles = new List<int>(); for (int i = 0; i < indices.Length; i += 3) if (include(find(indices[i]))) { triangles.Add(map[indices[i]]); triangles.Add(map[indices[i + 1]]); triangles.Add(map[indices[i + 2]]); }
                    result.triangles = triangles.ToArray(); result.RecalculateBounds();
                    string path = Generated + name + ".asset"; var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing == null) AssetDatabase.CreateAsset(result, path); else { Object.DestroyImmediate(result); result = existing; } return result;
                };
                body = extract("OriginalWatchBodyWithoutOpaqueGlassOrStaticHands", id => !hidden.Contains(id), false);
                hour = extract("OriginalHourHand", id => id == h, true); minute = extract("OriginalMinuteHand", id => id == m, true);
            }
            finally { Object.DestroyImmediate(source); }
        }
        static FrozenTimeInspection Inspection(string name, Transform parent, FrozenTimePuzzle puzzle, Vector3 position, bool book)
        {
            var g = Node(name, parent); g.transform.position = position;
            var inspect = g.AddComponent<FrozenTimeInspection>(); inspect.puzzle = puzzle; inspect.IsBook = book; inspect.interactionDistance = 2.6f;
            inspect.closeup = Node("CameraTarget", g.transform).transform; inspect.lookAtTarget = Node("LookAtTarget", g.transform).transform;
            inspect.closeup.localPosition = book ? new Vector3(0, .64f, -.18f) : new Vector3(0, .23f, -.012f);
            if (!book) inspect.lookAtTarget.localPosition = new Vector3(0, 0, -.012f);
            var zone = Node("InteractionZone", g.transform).AddComponent<BoxCollider>(); zone.isTrigger = true; zone.center = new Vector3(0, .025f, 0); zone.size = book ? new Vector3(.27f, .07f, .34f) : new Vector3(.145f, .065f, .145f); inspect.interactionZone = zone;
            return inspect;
        }
        [MenuItem("VintageSecretRoom/Phase 6/Install Frozen Time")]
        public static void Install() => Apply();
        public static object Apply()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != Root + "Scenes/VintageRoom_Main.unity" || !Application.dataPath.Replace('\\', '/').EndsWith("/VintageSecretRoom/Assets")) throw new InvalidOperationException("Wrong project, scene or mode.");
            if (GameObject.Find("Gameplay/FrozenTimePuzzle_Root") != null) throw new InvalidOperationException("Puzzle V already exists; inspect it instead of repeating setup.");
            Directory.CreateDirectory(Generated); Directory.CreateDirectory(Root + "Materials/FrozenTime"); Directory.CreateDirectory(Root + "Audio/FrozenTime"); AssetDatabase.Refresh();
            var session = Object.FindAnyObjectByType<GameplaySession>();
            var root = Node("FrozenTimePuzzle_Root", GameObject.Find("Gameplay").transform);
            try
            {
                var logic = Node("PuzzleLogic", root.transform); var puzzle = logic.AddComponent<FrozenTimePuzzle>(); puzzle.session = session; puzzle.audioSource = Audio(logic);
                var tap = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Chess/WoodTap.wav");
                if (tap == null) tap = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio/Piano" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).First();
                puzzle.adjustmentSound = tap; puzzle.incorrectSound = tap; puzzle.tickingSound = MakeTicks();
                float top = BoundsOf(GameObject.Find("GameObject/Assets/photo_frame_desk")).max.y;
                var watch = Inspection("AntiqueWatch_Root", root.transform, puzzle, new Vector3(4.35f, top + .018f, 3.10f), false); puzzle.watch = watch;
                WatchMeshes(out var body, out var hour, out var minute, out var watchMat, out float hy, out float my);
                var watchModel = Node("WatchModel", watch.transform); watchModel.transform.localScale = Vector3.one * 1.35f;
                MeshObject("OriginalBodyAndDial", watchModel.transform, body, watchMat);
                var h = Node("HourHandPivot", watchModel.transform).transform; h.localPosition = Vector3.up * hy; MeshObject("OriginalHourHand", h, hour, watchMat);
                var m = Node("MinuteHandPivot", watchModel.transform).transform; m.localPosition = Vector3.up * my; MeshObject("OriginalMinuteHand", m, minute, watchMat);
                var hands = watch.gameObject.AddComponent<WatchHandController>(); hands.hourPivot = h; hands.minutePivot = m; hands.SnapToSettings(); puzzle.hands = hands;
                var solid = Node("PhysicalColliders", watch.transform).AddComponent<BoxCollider>(); var wb = BoundsOf(watchModel); solid.center = watch.transform.InverseTransformPoint(wb.center); solid.size = wb.size;
                watch.transform.position += Vector3.up * (top + .001f - wb.min.y);
                var accent = Node("ActivationBrassGlow", watchModel.transform); MeshObject("Awakening rim", accent.transform, Ring(), Lit("AwakeningBrass", new Color(.85f, .65f, .25f))); accent.SetActive(false); puzzle.activationAccent = accent.transform;
                FillLight(watch.transform, .18f, .15f);
                var book = Inspection("MysteriousBook_Root", root.transform, puzzle, new Vector3(4.0f, top + .002f, 3.12f), true); puzzle.book = book;
                var bookModel = Model("mysterious_book", book.transform); bookModel.name = "OriginalBookModel"; bookModel.transform.localScale = Vector3.one * .16f;
                var bb = BoundsOf(bookModel); bookModel.transform.position += book.transform.position - new Vector3(bb.center.x, bb.min.y, bb.center.z); bb = BoundsOf(bookModel); book.lookAtTarget.localPosition = new Vector3(0, bb.max.y - book.transform.position.y, 0);
                foreach (var r in bookModel.GetComponentsInChildren<Renderer>()) { var old = r.sharedMaterial; var mat = Lit("MysteriousBookHDRP", Color.white); var tex = old.HasProperty("_BaseColorTexture") ? old.GetTexture("_BaseColorTexture") : old.mainTexture; mat.SetTexture("_BaseColorMap", tex); r.sharedMaterial = mat; }
                var bookBox = Node("PhysicalColliders", book.transform).AddComponent<BoxCollider>(); bookBox.center = book.transform.InverseTransformPoint(bb.center); bookBox.size = bb.size;
                var bookZone = (BoxCollider)book.interactionZone; bookZone.center = bookBox.center; bookZone.size = bb.size + new Vector3(.015f, .025f, .015f); FillLight(book.transform, .05f, .35f);
                var table = GameObject.Find("Gameplay/PuzzleIII/ParchmentSideTable"); var tb = BoundsOf(table);
                var loupe = Node("MagnifyingGlass_Root", root.transform); loupe.transform.position = new Vector3(tb.center.x - .22f, tb.max.y + .003f, tb.center.z + .025f);
                var loupeModel = Model("zoomGlassesFinish", loupe.transform); loupeModel.name = "OriginalMagnifyingGlassModel"; loupeModel.transform.localRotation = Quaternion.Euler(90, 0, 0) * loupeModel.transform.localRotation; loupeModel.transform.localScale *= .85f;
                foreach (var r in loupeModel.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.Contains("porrtait")) r.enabled = false;
                    if (r.name == "zoomGlasses_glas_low")
                    {
                        var glass = Lit("MagnifierGlass", new Color(.77f, .87f, .88f, .16f)); glass.SetFloat("_SurfaceType", 1); glass.SetFloat("_BlendMode", 0); glass.SetFloat("_Smoothness", .85f); UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(glass); r.sharedMaterial = glass;
                    }
                }
                var lb = BoundsOf(loupeModel); loupeModel.transform.position += loupe.transform.position - new Vector3(lb.center.x, lb.min.y, lb.center.z); lb = BoundsOf(loupeModel);
                var item = loupe.AddComponent<CollectibleItem>(); item.itemId = FrozenTimePuzzle.MagnifierId; item.inventory = session.inventory; item.customPrompt = "Press E to collect the magnifying glass"; item.collectionNotice = "Magnifying glass collected."; item.audioSource = Audio(loupe); item.pickupSound = tap; item.interactionDistance = 2.5f; puzzle.magnifier = item;
                var pickup = Node("CollectibleInteraction", loupe.transform).AddComponent<BoxCollider>(); pickup.isTrigger = true; pickup.center = loupe.transform.InverseTransformPoint(lb.center); pickup.size = Vector3.Max(lb.size + new Vector3(.01f, .02f, .01f), new Vector3(.09f, .05f, .22f));
                session.inventory.catalog = session.inventory.catalog.Concat(new[] { item }).ToArray(); EditorUtility.SetDirty(session.inventory);
                var temporary = GameObject.Find("Phase6_AssetInspection"); if (temporary != null) Object.DestroyImmediate(temporary);
                AssetDatabase.SaveAssets(); Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                return Audit();
            }
            catch { Object.DestroyImmediate(root); throw; }
        }
        static AudioClip MakeTicks()
        {
            string path = Root + "Audio/FrozenTime/MechanicalTicks.wav";
            if (!File.Exists(path))
            {
                const int rate = 22050, count = rate * 2; var random = new System.Random(62);
                using (var writer = new BinaryWriter(File.Create(path)))
                {
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                    for (int i = 0; i < count; i++) { double t = (i % (rate / 4)) / (double)rate; double envelope = Math.Exp(-t * 110); double sound = (Math.Sin(t * Math.PI * 2 * 1900) * .65 + (random.NextDouble() * 2 - 1) * .35) * envelope * .25; writer.Write((short)(sound * short.MaxValue)); }
                }
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Mesh Ring()
        {
            string path = Generated + "ActivationRing.asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (mesh != null) return mesh;
            var vertices = new Vector3[128]; var triangles = new int[64 * 6];
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2 / 64; var direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                vertices[i * 2] = direction * .0305f + Vector3.up * .0007f; vertices[i * 2 + 1] = direction * .0315f + Vector3.up * .0007f;
                int next = (i + 1) % 64; int t = i * 6;
                triangles[t] = i * 2; triangles[t + 1] = next * 2; triangles[t + 2] = i * 2 + 1; triangles[t + 3] = i * 2 + 1; triangles[t + 4] = next * 2; triangles[t + 5] = next * 2 + 1;
            }
            for (int i = 0; i < triangles.Length; i += 3) { int value = triangles[i]; triangles[i] = triangles[i + 2]; triangles[i + 2] = value; }
            mesh = new Mesh { name = "Activation ring", vertices = vertices, triangles = triangles }; mesh.RecalculateNormals(); AssetDatabase.CreateAsset(mesh, path); return mesh;
        }
        public static object Audit()
        {
            var p = Object.FindAnyObjectByType<FrozenTimePuzzle>();
            var report = new { project = Application.dataPath, scene = SceneManager.GetActiveScene().path, watch = p.watch.transform.position.ToString("F5"), book = p.book.transform.position.ToString("F5"), magnifier = p.magnifier.transform.position.ToString("F5"), inventory = p.session.inventory.catalog.Select(i => i.itemId).ToArray(), hands = new { p.hands.Hours, p.hands.Minutes, hour = p.hands.hourPivot.localEulerAngles.ToString(), minute = p.hands.minutePivot.localEulerAngles.ToString() }, materials = p.transform.parent.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Select(m => new { m.name, shader = m.shader.name, supported = m.shader.isSupported }).ToArray() };
            File.WriteAllText("Captures/Phase6/setup-audit.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented)); return report;
        }
        public static object CreateRoutes()
        {
            const float step = .08f; const int nx = 103, nz = 154;
            var cc = Object.FindAnyObjectByType<VintageFirstPersonController>().GetComponent<CharacterController>();
            Func<int, Vector3> point = i => new Vector3(-.65f + (i % nx) * step, .06f, .15f + (i / nx) * step);
            Func<Vector3, bool> clear = pos => !Physics.CheckCapsule(pos + Vector3.up * cc.radius, pos + Vector3.up * (cc.height - cc.radius), cc.radius, ~(1 << 2), QueryTriggerInteraction.Ignore);
            var free = Enumerable.Range(0, nx * nz).Select(i => clear(point(i))).ToArray();
            var puzzle = Object.FindAnyObjectByType<FrozenTimePuzzle>(); var routes = new List<object>(); var start = cc.transform.position;
            foreach (Interactable target in new Interactable[] { puzzle.book, puzzle.magnifier, puzzle.watch })
            {
                var collider = target is FrozenTimeInspection inspect ? inspect.interactionZone : target.GetComponentsInChildren<Collider>().First(c => c.isTrigger);
                var aim = collider.bounds.center;
                int sx = Mathf.RoundToInt((start.x + .65f) / step), sz = Mathf.RoundToInt((start.z - .15f) / step), first = sz * nx + sx;
                var prev = Enumerable.Repeat(-1, free.Length).ToArray(); var queue = new Queue<int>(); prev[first] = first; queue.Enqueue(first);
                while (queue.Count > 0)
                {
                    int a = queue.Dequeue(), x = a % nx, z = a / nx;
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue; int xx = x + dx, zz = z + dz;
                        if (xx < 0 || xx >= nx || zz < 0 || zz >= nz) continue; int b = zz * nx + xx;
                        if (!free[b] || prev[b] >= 0 || !clear((point(a) + point(b)) * .5f)) continue;
                        prev[b] = a; queue.Enqueue(b);
                    }
                }
                int end = Enumerable.Range(0, free.Length).Where(i => free[i] && prev[i] >= 0).Where(i =>
                {
                    var p = point(i); float horizontal = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(aim.x, aim.z));
                    if (horizontal < .65f || horizontal > 1.25f) return false;
                    var eye = p + Vector3.up * 1.62f; var direction = aim - eye;
                    return direction.magnitude <= target.interactionDistance && Physics.Raycast(eye, direction.normalized, out var hit, 3f, ~(1 << 2), QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<Interactable>() == target;
                }).OrderBy(i => Vector3.Distance(point(i), start) + Mathf.Abs(Vector3.Distance(point(i), aim) - 1) * .2f).DefaultIfEmpty(-1).First();
                if (end < 0) throw new InvalidOperationException("No reachable interaction position for " + target.name);
                var path = new List<Vector3>(); for (int i = end; i != first; i = prev[i]) path.Add(point(i)); path.Add(point(first)); path.Reverse();
                routes.Add(new { target = target.name, points = path.Select(v => new[] { v.x, v.y, v.z }).ToArray(), aim = new[] { aim.x, aim.y, aim.z }, foot = point(end).ToString("F4") }); start = point(end);
            }
            File.WriteAllText("Captures/Phase6/access-routes.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { radius = cc.radius, height = cc.height, step, routes }, Newtonsoft.Json.Formatting.Indented));
            return routes.Select(r => Newtonsoft.Json.Linq.JObject.FromObject(r)).Select(r => new { target = (string)r["target"], foot = (string)r["foot"], points = r["points"].Count() }).ToArray();
        }
    }
}
#endif
