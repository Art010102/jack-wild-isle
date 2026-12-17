using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;

namespace WildIsle
{
    public class ModelBank
    {
        public int Loaded { get; private set; }
        public int Total { get; private set; }
        public string Last { get; private set; }
        public bool Ready { get; private set; }

        readonly Dictionary<string, GameObject> prototypes = new Dictionary<string, GameObject>();
        readonly List<GltfImport> alive = new List<GltfImport>();
        Transform root;

        static readonly Dictionary<string, Vector2> spec = BuildSpec();

        static Dictionary<string, Vector2> BuildSpec()
        {
            var d = new Dictionary<string, Vector2>();
            void H(string k, float v) { d[k] = new Vector2(v, 0f); }
            void M(string k, float v) { d[k] = new Vector2(v, 1f); }
            H("Hero", 1.72f); H("Castaway", 1.8f); H("Raider", 1.86f);
            H("Wolf", 1.05f); H("Deer", 1.48f); H("Fox", 0.74f);
            M("Crab", 0.62f); M("Snake", 1.45f); M("Fish", 0.85f); M("Tuna", 1.15f);
            H("Palm_1", 8.4f); H("Palm_2", 7.2f); H("Tree_1", 7.4f); H("Tree_2", 6.2f);
            H("Pine", 8.8f); H("Willow", 6.6f); H("Bush", 1.15f); H("Berries", 1.05f);
            H("Grass", 0.52f); H("Grass2", 0.48f); H("Flowers", 0.42f); H("Plant", 0.7f);
            M("Rock_1", 1.1f); M("Rock_2", 1.6f); M("Rock_3", 0.85f); M("RockMoss", 1.35f);
            M("Log", 1.7f); H("Stump", 0.62f); M("Lilypad", 1.15f);
            H("Bonfire", 1.05f); H("Tent", 2.35f); M("Raft", 3.4f); M("Axe", 0.72f);
            H("Torch", 0.85f); M("Radio", 0.32f); H("Bottle", 0.32f);
            M("Boat", 5.2f); M("Dock", 7.5f); M("Rod", 1.55f);
            M("Cannon", 2.3f); H("Chest", 0.82f); H("Fence", 1.65f); H("FenceMid", 1.65f);
            H("Tower", 7.8f);
            return d;
        }

        static readonly string[] files =
        {
            "Palm_1","Palm_2","Tree_1","Tree_2","Pine","Willow","Bush","Berries","Grass","Grass2",
            "Flowers","Plant","Rock_1","Rock_2","Rock_3","RockMoss","Log","Stump","Lilypad",
            "Bonfire","Tent","Raft","Axe","Torch","Radio","Bottle","Wolf","Deer","Fox","Boat",
            "Fish","Tuna","Dock","Rod","Castaway","Hero","Crab","Cannon","Chest","Fence","FenceMid",
            "Tower","Snake","Raider"
        };

        public async Task LoadAll()
        {
            var holder = new GameObject("ModelPrototypes");
            holder.transform.position = new Vector3(0f, -800f, 0f);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            root = holder.transform;
            Total = files.Length;
            var settings = new ImportSettings();
            settings.AnimationMethod = AnimationMethod.Legacy;
            for (int i = 0; i < files.Length; i++)
            {
                string key = files[i];
                Last = key;
                try
                {
                    byte[] bytes = await Read("Models/" + key + ".glb");
                    var gltf = new GltfImport();
                    bool ok = await gltf.Load(bytes, null, settings);
                    if (!ok)
                    {
                        Debug.LogWarning("Wild Isle: failed to parse " + key);
                    }
                    else
                    {
                        var loaded = new GameObject(key);
                        loaded.transform.SetParent(root, false);
                        await gltf.InstantiateMainSceneAsync(loaded.transform);
                        alive.Add(gltf);
                        Vector2 s;
                        if (!spec.TryGetValue(key, out s)) s = new Vector2(1f, 0f);
                        GameObject pivot = Fit(loaded, s.x, s.y > 0.5f ? FitMode.MaxAxis : FitMode.Height);
                        pivot.name = key;
                        pivot.transform.SetParent(root, false);
                        pivot.SetActive(false);
                        prototypes[key] = pivot;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Wild Isle: model " + key + " — " + e.Message);
                }
                Loaded = i + 1;
                await Task.Yield();
            }
            Ready = true;
        }

        static async Task<byte[]> Read(string relative)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relative);
#if UNITY_ANDROID && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<byte[]>();
            UnityWebRequest req = UnityWebRequest.Get(path);
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            op.completed += _ =>
            {
                if (req.result == UnityWebRequest.Result.Success) tcs.TrySetResult(req.downloadHandler.data);
                else tcs.TrySetException(new Exception(req.error));
                req.Dispose();
            };
            return await tcs.Task;
#else
            return await Task.FromResult(File.ReadAllBytes(path));
#endif
        }

        static GameObject Fit(GameObject loaded, float target, FitMode fit)
        {
            loaded.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            loaded.transform.localScale = Vector3.one;
            Renderer[] rs = loaded.GetComponentsInChildren<Renderer>(true);
            var pivot = new GameObject(loaded.name + "_pivot");
            if (rs.Length == 0)
            {
                loaded.transform.SetParent(pivot.transform, false);
                return pivot;
            }
            Bounds b = MeasuredBounds(rs);
            float dim = fit == FitMode.Height ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (dim < 0.0001f) dim = 1f;
            loaded.transform.localScale = Vector3.one * (target / dim);
            b = MeasuredBounds(rs);
            loaded.transform.SetParent(pivot.transform, true);
            loaded.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            Animation[] anims = pivot.GetComponentsInChildren<Animation>(true);
            for (int i = 0; i < anims.Length; i++) anims[i].cullingType = AnimationCullingType.BasedOnRenderers;
            return pivot;
        }

        static Bounds MeasuredBounds(Renderer[] rs)
        {
            bool any = false;
            Bounds b = new Bounds(Vector3.zero, Vector3.one);
            for (int i = 0; i < rs.Length; i++)
            {
                Bounds piece;
                if (!PieceBounds(rs[i], out piece)) continue;
                if (!any)
                {
                    b = piece;
                    any = true;
                }
                else b.Encapsulate(piece);
            }
            if (!any)
            {
                b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            }
            return b;
        }

        static bool PieceBounds(Renderer r, out Bounds world)
        {
            world = r.bounds;
            var skin = r as SkinnedMeshRenderer;
            if (skin != null)
            {
                if (world.size.y > 0.05f && world.size.y < 80f) return true;
            }
            Mesh mesh = null;
            var filter = r.GetComponent<MeshFilter>();
            if (filter != null) mesh = filter.sharedMesh;
            if (mesh == null && skin != null) mesh = skin.sharedMesh;
            if (mesh == null) return world.size.sqrMagnitude > 0f;
            Bounds local = mesh.bounds;
            Vector3 c = local.center;
            Vector3 e = local.extents;
            if (e.sqrMagnitude < 1e-12f) return false;
            Matrix4x4 m = r.transform.localToWorldMatrix;
            bool started = false;
            Bounds acc = new Bounds(m.MultiplyPoint3x4(c), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                Vector3 w = m.MultiplyPoint3x4(corner);
                if (!started)
                {
                    acc = new Bounds(w, Vector3.zero);
                    started = true;
                }
                else acc.Encapsulate(w);
            }
            world = acc;
            return true;
        }

        public bool Has(string key)
        {
            return prototypes.ContainsKey(key);
        }

        public GameObject Spawn(string key, Vector3 pos, float yaw, Transform parent)
        {
            GameObject proto;
            if (!prototypes.TryGetValue(key, out proto) || proto == null)
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                fallback.name = key + "_missing";
                var col = fallback.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
                var rend = fallback.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = Mats.Lit(new Color(0.75f, 0.45f, 0.3f), 0.2f);
                fallback.transform.SetParent(parent, false);
                fallback.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                fallback.transform.localScale = new Vector3(0.4f, 0.8f, 0.4f);
                return fallback;
            }
            GameObject go = UnityEngine.Object.Instantiate(proto, pos, Quaternion.Euler(0f, yaw, 0f), parent);
            go.SetActive(true);
            go.name = key;
            Tint(go);
            return go;
        }

        static void Tint(GameObject go)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null) return;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Material[] mats = rs[i].materials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null) continue;
                    string n = src.name.ToLower();
                    Color named;
                    bool known = ColorFor(n, out named);
                    bool broken = src.shader == null || !src.shader.isSupported || src.shader.name.IndexOf("Error") >= 0;
                    if (!known && !broken) continue;
                    Color c = known ? named : (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color);
                    var repl = new Material(lit);
                    repl.name = src.name;
                    repl.SetColor("_BaseColor", c);
                    repl.color = c;
                    if (repl.HasProperty("_Smoothness")) repl.SetFloat("_Smoothness", 0.18f);
                    mats[m] = repl;
                    changed = true;
                }
                if (changed) rs[i].materials = mats;
            }
        }

        static bool ColorFor(string n, out Color c)
        {
            c = Color.white;
            if (n.IndexOf("darkgreen") >= 0) { c = new Color(0.10f, 0.34f, 0.12f); return true; }
            if (n.IndexOf("green") >= 0 || n.IndexOf("leaf") >= 0 || n.IndexOf("moss") >= 0) { c = new Color(0.24f, 0.58f, 0.18f); return true; }
            if (n.IndexOf("wood") >= 0 || n.IndexOf("brown") >= 0 || n.IndexOf("trunk") >= 0) { c = new Color(0.52f, 0.34f, 0.16f); return true; }
            if (n.IndexOf("rock") >= 0 || n.IndexOf("stone") >= 0) { c = new Color(0.52f, 0.50f, 0.46f); return true; }
            if (n.IndexOf("sand") >= 0) { c = new Color(0.82f, 0.72f, 0.48f); return true; }
            if (n.IndexOf("red") >= 0) { c = new Color(0.62f, 0.16f, 0.12f); return true; }
            return false;
        }
    }
}
