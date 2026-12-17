using System.Collections.Generic;
using UnityEngine;

namespace WildIsle
{
    public class ResourceNode : MonoBehaviour
    {
        public string id;
        public string kind;
        public int hp = 3;
        public bool gone;
    }

    public class StoryPoint : MonoBehaviour, IInteractable
    {
        public string kind;
        public string promptKey;
        public string Prompt { get { return Loc.T(promptKey); } }
        public Vector3 Position { get { return transform.position; } }

        public void Interact(Survivor player)
        {
            WildIsleApp.I.OnStoryInteract(this, player);
        }
    }

    public class IsleWorld : MonoBehaviour
    {
        public Transform Root;
        public Material WaterMat;
        public Vector3 BeachPoint;
        public Vector3 SpringPoint;
        public Vector3 ShrinePoint;
        public readonly List<ResourceNode> Nodes = new List<ResourceNode>();
        readonly HashSet<string> removed = new HashSet<string>();

        public void Rebuild(SaveData data)
        {
            if (Root != null) Destroy(Root.gameObject);
            Root = new GameObject("Lagoon").transform;
            Nodes.Clear();
            removed.Clear();
            if (data != null && !string.IsNullOrEmpty(data.removed))
            {
                string[] parts = data.removed.Split(',');
                for (int i = 0; i < parts.Length; i++)
                    if (!string.IsNullOrEmpty(parts[i])) removed.Add(parts[i]);
            }
            Rng.Seed(20261217u);
            WaterMat = Mats.Water();
            WildIsleApp.I.Clock.Water = WaterMat;
            for (int i = 0; i < IsleMath.Islands.Length; i++)
                BuildIslandMesh(IsleMath.Islands[i]);
            BuildWater();
            Scatter();
            PlaceStory();
            BeachPoint = FindBeach();
            DressShore(BeachPoint);
            ApplyQuality(WildIsleApp.I.Quality);
        }

        public void Forget(string id)
        {
            if (!string.IsNullOrEmpty(id)) removed.Add(id);
        }

        public string PackRemoved()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var id in removed) list.Add(id);
            return string.Join(",", list.ToArray());
        }

        public void MarkGone(ResourceNode node)
        {
            if (node == null || node.gone) return;
            node.gone = true;
            removed.Add(node.id);
            var models = WildIsleApp.I.Models;
            if (node.kind == "palm" || node.kind == "tree" || node.kind == "pine" || node.kind == "willow")
            {
                Vector3 p = node.transform.position;
                Destroy(node.gameObject);
                var stump = models.Spawn("Stump", p, Random.Range(0f, 360f), Root);
                AddBlock(stump, 0.7f, 0.45f, false);
            }
            else Destroy(node.gameObject);
        }

        public void ApplyQuality(int q)
        {
            QualitySettings.shadows = q == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance = q == 0 ? 28f : q == 1 ? 60f : 95f;
            QualitySettings.shadowResolution = q == 2 ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.antiAliasing = q == 0 ? 0 : 2;
            if (WildIsleApp.I.Sun != null)
                WildIsleApp.I.Sun.shadows = q == 0 ? LightShadows.Hard : LightShadows.Soft;
        }

        void BuildIslandMesh(IslandDef isl)
        {
            int res = isl.Id == "main" ? 150 : 70;
            float span = isl.Radius * 2.25f;
            int n = res + 1;
            var verts = new Vector3[n * n];
            var normals = new Vector3[n * n];
            var colors = new Color[n * n];
            var uvs = new Vector2[n * n];
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float wx = isl.X + (x / (float)res - 0.5f) * span;
                    float wz = isl.Z + (z / (float)res - 0.5f) * span;
                    float h = IsleMath.HeightAt(wx, wz);
                    int i = z * n + x;
                    verts[i] = new Vector3(wx, h, wz);
                    uvs[i] = new Vector2(x / (float)res, z / (float)res);
                    colors[i] = Paint(wx, wz, h);
                }
            }
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    Vector3 l = verts[z * n + Mathf.Max(0, x - 1)];
                    Vector3 r = verts[z * n + Mathf.Min(res, x + 1)];
                    Vector3 d = verts[Mathf.Max(0, z - 1) * n + x];
                    Vector3 u = verts[Mathf.Min(res, z + 1) * n + x];
                    normals[i] = Vector3.Cross(u - d, r - l).normalized;
                    if (normals[i].y < 0f) normals[i] = -normals[i];
                }
            }
            var tris = new int[res * res * 6];
            int t = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i = z * n + x;
                    tris[t++] = i;
                    tris[t++] = i + n;
                    tris[t++] = i + 1;
                    tris[t++] = i + 1;
                    tris[t++] = i + n;
                    tris[t++] = i + n + 1;
                }
            }
            var mesh = new Mesh();
            mesh.indexFormat = verts.Length > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            var go = new GameObject("ground_" + isl.Id);
            go.transform.SetParent(Root, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = mesh;
            mr.sharedMaterial = LandMaterial(colors, n);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
        }

        static Color Paint(float x, float z, float h)
        {
            float slope = IsleMath.Slope(x, z);
            float n = IsleMath.Fbm(x * 0.2f, z * 0.2f);
            Color sand = Color.Lerp(new Color(0.83f, 0.72f, 0.48f), new Color(0.93f, 0.84f, 0.58f), n);
            Color wet = new Color(0.62f, 0.52f, 0.34f);
            Color grass = Color.Lerp(new Color(0.16f, 0.48f, 0.18f), new Color(0.36f, 0.68f, 0.22f), n);
            Color moss = new Color(0.12f, 0.36f, 0.16f);
            Color rock = Color.Lerp(new Color(0.48f, 0.46f, 0.42f), new Color(0.68f, 0.64f, 0.58f), n);
            Color col = grass;
            if (h < IsleMath.Water + 0.25f) col = wet;
            else if (h < IsleMath.Water + 1.35f) col = Color.Lerp(sand, grass, Mathf.InverseLerp(IsleMath.Water + 0.7f, IsleMath.Water + 1.35f, h));
            else col = Color.Lerp(grass, moss, n * 0.4f);
            if (slope > 0.85f) col = Color.Lerp(col, rock, Mathf.Clamp01((slope - 0.85f) / 1.1f));
            if (h > 12f) col = Color.Lerp(col, rock, Mathf.Clamp01((h - 12f) / 6f));
            return col;
        }

        static Material LandMaterial(Color[] colors, int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(colors);
            tex.Apply(true);
            return Mats.LitTextured(tex);
        }

        void BuildWater()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Water";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(Root, false);
            go.transform.position = new Vector3(70f, IsleMath.Water, 70f);
            go.transform.localScale = new Vector3(70f, 1f, 70f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = WaterMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var waterCol = go.GetComponent<Collider>();
            if (waterCol != null)
            {
                waterCol.enabled = false;
                Destroy(waterCol);
            }
        }

        void Scatter()
        {
            IslandDef main = IsleMath.Islands[0];
            IslandDef east = IsleMath.Islands[1];
            IslandDef north = IsleMath.Islands[2];
            Sprinkle(main, "palm", new[] { "Palm_1", "Palm_2" }, 34, IsleMath.Water + 0.6f, IsleMath.Water + 4.2f, 0.9f, 3);
            Sprinkle(main, "tree", new[] { "Tree_1", "Tree_2" }, 48, IsleMath.Water + 1.4f, 11f, 1.2f, 4);
            Sprinkle(main, "pine", new[] { "Pine" }, 16, 5f, 16f, 1.5f, 4);
            Sprinkle(main, "willow", new[] { "Willow" }, 10, IsleMath.Water + 0.8f, 6f, 0.9f, 3);
            Sprinkle(main, "bush", new[] { "Bush" }, 36, IsleMath.Water + 0.5f, 10f, 1.1f, 1);
            Sprinkle(main, "berry", new[] { "Berries" }, 22, IsleMath.Water + 0.5f, 9f, 1f, 1);
            Sprinkle(main, "rock", new[] { "Rock_1", "Rock_2", "Rock_3", "RockMoss" }, 40, IsleMath.Water + 0.3f, 18f, 2.6f, 3);
            Sprinkle(main, "grass", new[] { "Grass", "Grass2", "Flowers", "Plant" }, 180, IsleMath.Water + 0.45f, 12f, 1.4f, 0);
            Sprinkle(main, "log", new[] { "Log" }, 12, IsleMath.Water + 0.4f, 9f, 1.1f, 2);
            Sprinkle(east, "palm", new[] { "Palm_1", "Palm_2" }, 6, IsleMath.Water + 0.4f, 5f, 0.9f, 3);
            Sprinkle(east, "rock", new[] { "Rock_2", "RockMoss" }, 8, IsleMath.Water + 0.3f, 8f, 2f, 3);
            Sprinkle(east, "grass", new[] { "Grass", "Plant" }, 18, IsleMath.Water + 0.4f, 6f, 1.2f, 0);
            Sprinkle(north, "rock", new[] { "Rock_1", "Rock_3", "RockMoss" }, 12, IsleMath.Water + 0.3f, 10f, 2.2f, 3);
            Sprinkle(north, "pine", new[] { "Pine" }, 4, 3f, 9f, 1.3f, 4);
            Sprinkle(north, "grass", new[] { "Grass2", "Flowers" }, 12, IsleMath.Water + 0.4f, 7f, 1.2f, 0);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                float x = 28f + Mathf.Cos(a) * Random.Range(4f, 11f);
                float z = -8f + Mathf.Sin(a) * Random.Range(3f, 9f);
                if (IsleMath.HeightAt(x, z) > IsleMath.Water - 0.05f) continue;
                var pad = WildIsleApp.I.Models.Spawn("Lilypad", new Vector3(x, IsleMath.Water + 0.02f, z), Rng.Range(0f, 360f), Root);
                if (pad != null) pad.transform.localScale *= Rng.Range(0.8f, 1.3f);
            }
        }

        void Sprinkle(IslandDef isl, string kind, string[] models, int count, float minH, float maxH, float maxSlope, int hp)
        {
            int placed = 0;
            int guard = 0;
            while (placed < count && guard < count * 50)
            {
                guard++;
                float ang = Rng.Value() * Mathf.PI * 2f;
                float rad = Mathf.Sqrt(Rng.Value()) * isl.Radius * 0.86f;
                float x = isl.X + Mathf.Cos(ang) * rad;
                float z = isl.Z + Mathf.Sin(ang) * rad;
                float h = IsleMath.HeightAt(x, z);
                if (h < minH || h > maxH || IsleMath.Slope(x, z) > maxSlope) continue;
                string id = kind + "_" + isl.Id + "_" + placed;
                placed++;
                if (removed.Contains(id)) continue;
                string model = models[Rng.Range(0, models.Length)];
                var go = WildIsleApp.I.Models.Spawn(model, new Vector3(x, h, z), Rng.Range(0f, 360f), Root);
                if (go == null) continue;
                if (kind == "grass")
                {
                    var sway = go.AddComponent<Sway>();
                    sway.phase = Rng.Value() * 10f;
                    sway.amount = 5f;
                    continue;
                }
                var node = go.AddComponent<ResourceNode>();
                node.id = id;
                node.kind = kind;
                node.hp = hp <= 0 ? 1 : hp;
                Nodes.Add(node);
                float blockH = kind == "rock" ? 1.1f : kind == "bush" || kind == "berry" || kind == "log" ? 0.8f : 2.4f;
                AddBlock(go, blockH, kind == "rock" ? 0.7f : 0.42f, true);
            }
        }

        public static void AddBlock(GameObject go, float height, float radius, bool solid)
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.height = height;
            cap.radius = radius;
            cap.center = new Vector3(0f, height * 0.5f, 0f);
            cap.isTrigger = !solid;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        void PlaceStory()
        {
            ShrinePoint = new Vector3(-24f, IsleMath.HeightAt(-24f, 22f), 22f);
            var idol = WildIsleApp.I.Models.Spawn("Castaway", ShrinePoint, 160f, Root);
            AddBlock(idol, 1.8f, 0.4f, true);
            var shrine = idol.AddComponent<StoryPoint>();
            shrine.kind = "shrine";
            shrine.promptKey = "offer_prompt";

            Vector3 notePos = new Vector3(-8f, 0f, 14f);
            notePos.y = IsleMath.HeightAt(notePos.x, notePos.z);
            if (!removed.Contains("note_grove"))
            {
                var tent = WildIsleApp.I.Models.Spawn("Tent", notePos, 30f, Root);
                AddBlock(tent, 1.6f, 0.9f, true);
                var note = tent.AddComponent<StoryPoint>();
                note.kind = "note";
                note.promptKey = "note_prompt";
            }

            if (!removed.Contains("radio_east"))
            {
                Vector3 w = new Vector3(172f, 0f, 8f);
                w.y = IsleMath.HeightAt(w.x, w.z);
                var wreck = WildIsleApp.I.Models.Spawn("Boat", w, 70f, Root);
                wreck.transform.rotation = Quaternion.Euler(12f, 70f, 8f);
                var radioPos = w + new Vector3(1.2f, 0.4f, 0.4f);
                radioPos.y = Mathf.Max(radioPos.y, IsleMath.HeightAt(radioPos.x, radioPos.z));
                var radio = WildIsleApp.I.Models.Spawn("Radio", radioPos, 10f, Root);
                var sp = radio.AddComponent<StoryPoint>();
                sp.kind = "radio";
                sp.promptKey = "radio_prompt";
            }

            SpringPoint = new Vector3(-6f, 0f, -2f);
            SpringPoint.y = IsleMath.HeightAt(SpringPoint.x, SpringPoint.z);
            var springGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            springGo.name = "Spring";
            springGo.transform.SetParent(Root, false);
            springGo.transform.position = SpringPoint + Vector3.up * 0.15f;
            springGo.transform.localScale = new Vector3(0.9f, 0.08f, 0.9f);
            var sc = springGo.GetComponent<Collider>();
            if (sc != null) Destroy(sc);
            var sr = springGo.GetComponent<Renderer>();
            sr.sharedMaterial = Mats.Lit(new Color(0.35f, 0.75f, 0.82f, 0.85f), 0.7f);
            var spring = springGo.AddComponent<StoryPoint>();
            spring.kind = "spring";
            spring.promptKey = "spring_prompt";

            if (!removed.Contains("chest_north"))
            {
                Vector3 c = new Vector3(-24f, 0f, 184f);
                c.y = IsleMath.HeightAt(c.x, c.z);
                var chest = WildIsleApp.I.Models.Spawn("Chest", c, 15f, Root);
                AddBlock(chest, 0.7f, 0.45f, true);
                var sp = chest.AddComponent<StoryPoint>();
                sp.kind = "chest_north";
                sp.promptKey = "chest_prompt";
            }
        }

        static Vector3 FindBeach()
        {
            Vector3 best = new Vector3(0f, 6f, -18f);
            float bestScore = -999f;
            bool found = false;
            for (float z = -40f; z <= -6f; z += 2f)
            {
                for (float x = -28f; x <= 28f; x += 2f)
                {
                    float h = IsleMath.HeightAt(x, z);
                    float slope = IsleMath.Slope(x, z);
                    if (h < IsleMath.Water + 2.6f || h > IsleMath.Water + 7.5f || slope > 0.75f) continue;
                    float score = 4f - slope * 3f - Mathf.Abs(x) * 0.03f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = new Vector3(x, h + 0.12f, z);
                        found = true;
                    }
                }
            }
            if (!found)
            {
                float h = IsleMath.HeightAt(0f, -18f);
                best = new Vector3(0f, h + 0.2f, -18f);
            }
            return best;
        }

        void DressShore(Vector3 beach)
        {
            string[] arc = { "Palm_1", "Palm_2", "Tree_1", "Palm_1", "Tree_2", "Palm_2", "Willow", "Pine" };
            float[] ang = { -70f, -42f, -18f, 8f, 28f, 52f, 74f, -96f };
            float[] dist = { 7.5f, 11f, 9f, 13.5f, 10.5f, 14.5f, 8.5f, 12f };
            for (int i = 0; i < arc.Length; i++)
            {
                float rad = ang[i] * Mathf.Deg2Rad;
                Vector3 p = beach + new Vector3(Mathf.Sin(rad) * dist[i], 0f, Mathf.Cos(rad) * dist[i]);
                float h = IsleMath.HeightAt(p.x, p.z);
                if (h < IsleMath.Water + 0.15f) p += (beach - p).normalized * 3.5f;
                p.y = Mathf.Max(IsleMath.HeightAt(p.x, p.z), IsleMath.Water + 0.2f);
                var go = WildIsleApp.I.Models.Spawn(arc[i], p, ang[i] + 180f, Root);
                if (go == null) continue;
                var node = go.AddComponent<ResourceNode>();
                node.id = "shore_" + i;
                node.kind = arc[i].StartsWith("Palm") ? "palm" : "tree";
                node.hp = 3;
                Nodes.Add(node);
                AddBlock(go, 2.6f, 0.35f, true);
            }
            for (int i = 0; i < 22; i++)
            {
                float a = (i / 22f) * Mathf.PI * 2f;
                float rad = 2.2f + (i % 5) * 1.15f;
                Vector3 p = beach + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad * 0.85f);
                p.y = IsleMath.HeightAt(p.x, p.z);
                if (p.y < IsleMath.Water + 0.05f) continue;
                string model = i % 4 == 0 ? "Flowers" : i % 3 == 0 ? "Grass2" : "Grass";
                var tuft = WildIsleApp.I.Models.Spawn(model, p, i * 47f, Root);
                if (tuft == null) continue;
                tuft.transform.localScale *= 0.85f + (i % 4) * 0.12f;
                var sway = tuft.AddComponent<Sway>();
                sway.phase = i * 0.7f;
                sway.amount = 6f;
            }
            PlaceProp("Rock_2", beach + new Vector3(-3.2f, 0f, 2.4f), 20f, "rock", 1.2f, 0.7f);
            PlaceProp("Rock_1", beach + new Vector3(2.6f, 0f, 3.1f), 140f, "rock", 0.9f, 0.55f);
            PlaceProp("RockMoss", beach + new Vector3(4.4f, 0f, -1.2f), 60f, "rock", 1f, 0.6f);
            PlaceProp("Log", beach + new Vector3(-1.4f, 0f, 4.2f), 80f, "log", 0.7f, 0.4f);
            PlaceProp("Bush", beach + new Vector3(1.2f, 0f, 6.4f), 10f, "bush", 0.9f, 0.45f);
            PlaceProp("Berries", beach + new Vector3(-4.6f, 0f, 5.2f), 200f, "berry", 0.8f, 0.4f);
            Vector3 boat = beach + new Vector3(6.5f, 0f, -2.5f);
            float bw = IsleMath.HeightAt(boat.x, boat.z);
            boat.y = Mathf.Min(bw, IsleMath.Water + 0.05f);
            if (bw > IsleMath.Water + 0.4f) boat.y = IsleMath.Water + 0.02f;
            var hull = WildIsleApp.I.Models.Spawn("Boat", boat, 25f, Root);
            if (hull != null)
            {
                hull.transform.rotation = Quaternion.Euler(-4f, 25f, 3f);
                AddBlock(hull, 1.1f, 1.3f, true);
            }
            Vector3 fire = beach + new Vector3(-2.2f, 0f, 1.6f);
            fire.y = IsleMath.HeightAt(fire.x, fire.z);
            WildIsleApp.I.Models.Spawn("Bonfire", fire, 15f, Root);
        }

        void PlaceProp(string model, Vector3 p, float yaw, string kind, float height, float radius)
        {
            p.y = IsleMath.HeightAt(p.x, p.z);
            if (p.y < IsleMath.Water) return;
            var go = WildIsleApp.I.Models.Spawn(model, p, yaw, Root);
            if (go == null) return;
            var node = go.AddComponent<ResourceNode>();
            node.id = "shore_" + model + "_" + Mathf.RoundToInt(p.x + p.z);
            node.kind = kind;
            node.hp = kind == "rock" ? 3 : 1;
            Nodes.Add(node);
            AddBlock(go, height, radius, true);
        }
    }

    public class Sway : MonoBehaviour
    {
        public float phase;
        public float amount = 4f;
        Quaternion baseRot;

        void Awake()
        {
            baseRot = transform.localRotation;
        }

        void Update()
        {
            var player = WildIsleApp.I != null ? WildIsleApp.I.Player : null;
            if (player != null && Vector3.SqrMagnitude(player.transform.position - transform.position) > 55f * 55f)
                return;
            float w = Mathf.Sin(Time.time * 1.4f + phase) * amount;
            transform.localRotation = baseRot * Quaternion.Euler(w, 0f, Mathf.Cos(Time.time * 1.1f + phase) * amount * 0.6f);
        }
    }
}
