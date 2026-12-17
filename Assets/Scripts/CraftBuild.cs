using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WildIsle
{
    public class Blueprint
    {
        public string id;
        public string model;
        public string kind;
        public List<Cost> cost;
        public float yawStep = 45f;

        public Blueprint(string id, string model, string kind, params Cost[] costs)
        {
            this.id = id;
            this.model = model;
            this.kind = kind;
            cost = new List<Cost>(costs);
        }

        public string CostLabel()
        {
            var parts = new List<string>();
            for (int i = 0; i < cost.Count; i++)
                parts.Add(cost[i].N + " " + Loc.Item(cost[i].Id));
            return string.Join(", ", parts.ToArray());
        }
    }

    public class Structure : MonoBehaviour, IInteractable
    {
        public string kind;
        public float fuel;
        public float grow = -1f;
        public int stored;
        public Inventory box = new Inventory();
        public float shotCd;
        public string Prompt
        {
            get
            {
                if (kind == "fire") return Loc.T("fire_prompt");
                if (kind == "tent") return Loc.T("tent_prompt");
                if (kind == "boat") return WildIsleApp.I.Player.Aboard ? Loc.T("leave_boat") : Loc.T("boat_prompt");
                if (kind == "chest") return Loc.T("storage_prompt");
                if (kind == "tower") return Loc.T("tower_prompt");
                if (kind == "farm") return grow >= 1f ? Loc.Item("berry") : Loc.T("use");
                if (kind == "catcher") return Loc.Item("water") + " " + stored;
                return Loc.T("use");
            }
        }
        public Vector3 Position { get { return transform.position; } }
        public void Interact(Survivor player) { WildIsleApp.I.Craft.Use(this, player); }

        public void Tick(float dt)
        {
            if (kind == "fire")
            {
                fuel -= dt;
                if (fuel < 0f) fuel = 0f;
                var light = GetComponentInChildren<Light>();
                if (light != null) light.intensity = fuel > 0f ? 2.4f + Mathf.Sin(Time.time * 9f) * 0.35f : 0f;
            }
            else if (kind == "catcher")
            {
                if (stored < 5)
                {
                    fuel += dt;
                    if (fuel > 40f) { fuel = 0f; stored++; }
                }
            }
            else if (kind == "farm" && grow >= 0f && grow < 1f)
            {
                grow += dt / 150f;
            }
            else if (kind == "catapult" && fuel > 0f)
            {
                shotCd -= dt;
                if (shotCd <= 0f)
                {
                    Creature target = null;
                    float best = 22f;
                    var all = WildIsleApp.I.Wildlife.All;
                    for (int i = 0; i < all.Count; i++)
                    {
                        Creature c = all[i];
                        if (c == null || c.Dead) continue;
                        if (c.species != "wolf" && c.species != "raider" && c.species != "snake") continue;
                        float d = Vector3.Distance(transform.position, c.transform.position);
                        if (d < best) { best = d; target = c; }
                    }
                    if (target != null)
                    {
                        shotCd = 2.6f;
                        fuel -= 1f;
                        Launch(target.transform.position);
                    }
                }
            }
        }

        void Launch(Vector3 target)
        {
            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col = stone.GetComponent<Collider>();
            if (col != null) Destroy(col);
            stone.transform.position = transform.position + Vector3.up * 1.6f;
            stone.transform.localScale = Vector3.one * 0.28f;
            var r = stone.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Lit(new Color(0.35f, 0.32f, 0.28f), 0.15f);
            var shot = stone.AddComponent<CatapultShot>();
            Vector3 aim = target + Vector3.up * 0.8f;
            shot.velocity = (aim - stone.transform.position).normalized * 16f + Vector3.up * 4f;
        }
    }

    public class CatapultShot : MonoBehaviour
    {
        public Vector3 velocity;
        float life = 4f;

        void Update()
        {
            velocity += Vector3.down * 12f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            life -= Time.deltaTime;
            var all = WildIsleApp.I.Wildlife.All;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c == null || c.Dead) continue;
                if (Vector3.Distance(transform.position, c.transform.position + Vector3.up) < 0.9f)
                {
                    c.Damage(34f);
                    Destroy(gameObject);
                    return;
                }
            }
            float h = IsleMath.HeightAt(transform.position.x, transform.position.z);
            if (life <= 0f || transform.position.y < h)
                Destroy(gameObject);
        }
    }

    public class CraftBuild : MonoBehaviour
    {
        public readonly Inventory Bag = new Inventory();
        public readonly List<Blueprint> Recipes = new List<Blueprint>();
        public readonly List<Blueprint> Builds = new List<Blueprint>();
        public readonly List<Structure> Placed = new List<Structure>();
        public Blueprint Ghosting;
        public GameObject Ghost;
        public float GhostYaw;
        public bool Fishing;
        public float FishT;
        public int FishHits;

        public void Boot()
        {
            Recipes.Clear();
            Builds.Clear();
            Recipes.Add(new Blueprint("axe", "Axe", "item", new Cost("wood", 3), new Cost("stone", 2), new Cost("fiber", 1)));
            Recipes.Add(new Blueprint("spear", "Rod", "item", new Cost("wood", 3), new Cost("flint", 1), new Cost("fiber", 1)));
            Recipes.Add(new Blueprint("rod", "Rod", "item", new Cost("wood", 2), new Cost("fiber", 3)));
            Recipes.Add(new Blueprint("bandage", "Bottle", "item", new Cost("fiber", 3)));
            Builds.Add(new Blueprint("fire", "Bonfire", "fire", new Cost("wood", 6), new Cost("stone", 4)));
            Builds.Add(new Blueprint("tent", "Tent", "tent", new Cost("wood", 8), new Cost("fiber", 6)));
            Builds.Add(new Blueprint("fence", "Fence", "fence", new Cost("wood", 4)));
            Builds.Add(new Blueprint("chest", "Chest", "chest", new Cost("wood", 8)));
            Builds.Add(new Blueprint("dock", "Dock", "dock", new Cost("wood", 10), new Cost("fiber", 2)));
            Builds.Add(new Blueprint("boat", "Boat", "boat", new Cost("wood", 14), new Cost("fiber", 6)));
            Builds.Add(new Blueprint("catapult", "Cannon", "catapult", new Cost("wood", 10), new Cost("stone", 8), new Cost("fiber", 4)));
            Builds.Add(new Blueprint("catcher", "Bottle", "catcher", new Cost("wood", 4), new Cost("fiber", 2)));
            Builds.Add(new Blueprint("farm", "Plant", "farm", new Cost("wood", 3), new Cost("fiber", 2)));
            Builds.Add(new Blueprint("tower", "Tower", "tower", new Cost("wood", 16), new Cost("stone", 8), new Cost("radio", 1)));
        }

        public void ClearWorld()
        {
            for (int i = 0; i < Placed.Count; i++)
                if (Placed[i] != null) Destroy(Placed[i].gameObject);
            Placed.Clear();
            CancelGhost();
            Fishing = false;
        }

        public void NewBag()
        {
            Bag.Clear();
        }

        public bool NearFire(Vector3 p, float r)
        {
            for (int i = 0; i < Placed.Count; i++)
            {
                Structure s = Placed[i];
                if (s == null || s.kind != "fire" || s.fuel <= 0f) continue;
                if (Vector3.Distance(s.transform.position, p) <= r) return true;
            }
            return false;
        }

        public Structure Nearest(Vector3 p, float r)
        {
            Structure best = null;
            float bestD = r;
            for (int i = 0; i < Placed.Count; i++)
            {
                if (Placed[i] == null) continue;
                float d = Vector3.Distance(p, Placed[i].transform.position);
                if (d < bestD) { bestD = d; best = Placed[i]; }
            }
            return best;
        }

        public void Craft(Blueprint bp)
        {
            if (bp == null || !Bag.TryPay(bp.cost))
            {
                WildIsleApp.I.Ui.Toast(Loc.T("need"));
                return;
            }
            if (bp.kind == "item")
            {
                Bag.Add(bp.id, 1);
                WildIsleApp.I.Audio.Good();
                WildIsleApp.I.Ui.Toast(Loc.Item(bp.id));
            }
        }

        public void BeginPlace(Blueprint bp)
        {
            CancelGhost();
            Ghosting = bp;
            GhostYaw = 0f;
            Ghost = WildIsleApp.I.Models.Spawn(bp.model, Vector3.zero, 0f, WildIsleApp.I.World.Root);
            if (Ghost == null) return;
            TintGhost(true);
            var cols = Ghost.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
        }

        public void RotateGhost()
        {
            GhostYaw += 45f;
        }

        public void CancelGhost()
        {
            if (Ghost != null) Destroy(Ghost);
            Ghost = null;
            Ghosting = null;
        }

        public void ConfirmGhost()
        {
            if (Ghosting == null || Ghost == null) return;
            Vector3 pos;
            bool ok = TryGhostPose(out pos);
            if (!ok || !Bag.TryPay(Ghosting.cost))
            {
                WildIsleApp.I.Ui.Toast(Loc.T("need"));
                return;
            }
            var made = Place(Ghosting.kind, Ghosting.model, pos, GhostYaw, true);
            if (made != null && made.kind == "fire")
            {
                made.fuel = 180f;
                WildIsleApp.I.GrantStory(2);
            }
            if (made != null && made.kind == "tower") WildIsleApp.I.GrantStory(64);
            WildIsleApp.I.Audio.Good();
            CancelGhost();
        }

        public Structure Place(string kind, string model, Vector3 pos, float yaw, bool fresh)
        {
            pos.y = IsleMath.HeightAt(pos.x, pos.z);
            var go = WildIsleApp.I.Models.Spawn(model, pos, yaw, WildIsleApp.I.World.Root);
            if (go == null) return null;
            IsleWorld.AddBlock(go, kind == "tower" ? 3f : 1.4f, kind == "fence" ? 0.45f : 0.7f, true);
            var s = go.AddComponent<Structure>();
            s.kind = kind;
            if (kind == "fire")
            {
                var lightGo = new GameObject("fireLight");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                var L = lightGo.AddComponent<Light>();
                L.type = LightType.Point;
                L.range = 9f;
                L.color = new Color(1f, 0.62f, 0.28f);
                L.intensity = 2.2f;
                if (fresh) s.fuel = 180f;
                EmitFire(go.transform);
            }
            else if (kind == "catapult") s.fuel = 12f;
            else if (kind == "boat") go.AddComponent<BoatMover>();
            Placed.Add(s);
            return s;
        }

        static void EmitFire(Transform parent)
        {
            var psGo = new GameObject("flames");
            psGo.transform.SetParent(parent, false);
            psGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.7f;
            main.startSpeed = 0.8f;
            main.startSize = 0.28f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.85f, 0.4f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null)
            {
                var mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.6f, 0.2f, 0.85f));
                renderer.material = mat;
            }
        }

        public void Use(Structure s, Survivor player)
        {
            if (s.kind == "fire")
            {
                if (player.Has("raw_meat")) { Bag.Add("raw_meat", -1); Bag.Add("cooked_meat", 1); WildIsleApp.I.Audio.Good(); WildIsleApp.I.Ui.Toast(Loc.Item("cooked_meat")); }
                else if (player.Has("raw_fish")) { Bag.Add("raw_fish", -1); Bag.Add("cooked_fish", 1); WildIsleApp.I.Audio.Good(); WildIsleApp.I.Ui.Toast(Loc.Item("cooked_fish")); }
                else if (player.Has("wood")) { Bag.Add("wood", -1); s.fuel += 60f; WildIsleApp.I.Ui.Toast(Loc.T("fire_prompt")); }
                else WildIsleApp.I.Ui.Toast(Loc.T("need"));
            }
            else if (s.kind == "tent")
            {
                if (ThreatNear(player.transform.position, 14f))
                {
                    WildIsleApp.I.Ui.Toast(Loc.Lang == "en" ? "Too dangerous to sleep." : "Слишком опасно спать.");
                    return;
                }
                player.Heal(18f, -8f, -6f);
                WildIsleApp.I.Clock.Time01 = 0.30f;
                if (WildIsleApp.I.Clock.IsNight) WildIsleApp.I.Clock.Day++;
                WildIsleApp.I.GrantStory(4);
                WildIsleApp.I.SaveAll(true);
                WildIsleApp.I.Ui.Toast(Loc.T("sleep"));
            }
            else if (s.kind == "boat")
            {
                if (player.Aboard)
                {
                    player.Aboard = false;
                    player.Boat = null;
                    Vector3 side = s.transform.position + s.transform.right * 1.4f;
                    side.y = Mathf.Max(IsleMath.HeightAt(side.x, side.z), IsleMath.Water);
                    player.transform.position = side + Vector3.up * 0.2f;
                    if (player.Body != null) player.Body.enabled = true;
                }
                else
                {
                    var mover = s.GetComponent<BoatMover>();
                    if (mover == null) mover = s.gameObject.AddComponent<BoatMover>();
                    player.Aboard = true;
                    player.Boat = mover;
                }
            }
            else if (s.kind == "chest")
            {
                if (Bag.Count("wood") > 0 && s.box.Count("wood") < 40 && Input.GetKey(KeyCode.LeftShift))
                {
                    Bag.Add("wood", -1);
                    s.box.Add("wood", 1);
                }
                WildIsleApp.I.Ui.OpenChest(s);
            }
            else if (s.kind == "catcher")
            {
                if (s.stored > 0) { s.stored--; Bag.Add("water", 1); WildIsleApp.I.Ui.Toast(Loc.Item("water")); }
            }
            else if (s.kind == "farm")
            {
                if (s.grow < 0f)
                {
                    if (!player.Has("berry")) { WildIsleApp.I.Ui.Toast(Loc.T("need")); return; }
                    Bag.Add("berry", -1);
                    s.grow = 0f;
                }
                else if (s.grow >= 1f)
                {
                    s.grow = -1f;
                    Bag.Add("berry", 3);
                    WildIsleApp.I.Ui.Toast("+3 " + Loc.Item("berry"));
                }
            }
            else if (s.kind == "tower")
            {
                s.fuel = 1f;
                EmitFire(s.transform);
                WildIsleApp.I.GrantStory(128);
                WildIsleApp.I.Ending();
            }
        }

        public void Tick(float dt, bool running)
        {
            if (Ghost != null) UpdateGhost();
            if (!running) return;
            for (int i = 0; i < Placed.Count; i++)
                if (Placed[i] != null) Placed[i].Tick(dt);
            if (Fishing) FishT += dt;
        }

        void UpdateGhost()
        {
            Vector3 pos;
            bool ok = TryGhostPose(out pos);
            Ghost.transform.position = pos;
            Ghost.transform.rotation = Quaternion.Euler(0f, GhostYaw, 0f);
            TintGhost(ok && BagCanPay(Ghosting));
        }

        bool BagCanPay(Blueprint bp)
        {
            if (bp == null) return false;
            for (int i = 0; i < bp.cost.Count; i++)
                if (!Bag.Has(bp.cost[i].Id, bp.cost[i].N)) return false;
            return true;
        }

        bool TryGhostPose(out Vector3 pos)
        {
            pos = WildIsleApp.I.Player.transform.position + WildIsleApp.I.Player.transform.forward * 2.4f;
            pos.y = IsleMath.HeightAt(pos.x, pos.z);
            if (pos.y < IsleMath.Water + 0.15f && Ghosting != null && Ghosting.kind != "dock" && Ghosting.kind != "boat")
                return false;
            if (IsleMath.Slope(pos.x, pos.z) > 1.6f) return false;
            for (int i = 0; i < Placed.Count; i++)
            {
                if (Placed[i] == null) continue;
                if (Vector3.Distance(Placed[i].transform.position, pos) < 1.5f) return false;
            }
            return true;
        }

        void TintGhost(bool valid)
        {
            if (Ghost == null) return;
            var rends = Ghost.GetComponentsInChildren<Renderer>();
            var mat = Mats.Ghost(valid);
            for (int i = 0; i < rends.Length; i++) rends[i].sharedMaterial = mat;
        }

        public void TryFish()
        {
            var player = WildIsleApp.I.Player;
            if (player.Aboard) return;
            bool shore = false;
            Vector3 p = player.transform.position;
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.2f;
                if (IsleMath.InWater(q.x, q.z)) shore = true;
            }
            if (!shore || !player.Has("rod"))
            {
                WildIsleApp.I.Ui.Toast(Loc.T("need") + ": " + Loc.Item("rod"));
                return;
            }
            Fishing = true;
            FishT = 0f;
            FishHits = 0;
        }

        public void FishTap()
        {
            if (!Fishing) return;
            float phase = Mathf.Repeat(FishT * 0.85f, 1f);
            bool hit = phase > 0.42f && phase < 0.62f;
            if (hit)
            {
                FishHits++;
                WildIsleApp.I.Audio.Good();
                if (FishHits >= 2)
                {
                    Fishing = false;
                    Bag.Add("raw_fish", 1);
                    var fish = WildIsleApp.I.Wildlife.NearestFish(WildIsleApp.I.Player.transform.position, 12f);
                    if (fish != null) fish.Damage(100f);
                    WildIsleApp.I.Ui.Toast(Loc.Item("raw_fish"));
                }
            }
            else
            {
                Fishing = false;
                WildIsleApp.I.Ui.Toast(Loc.Lang == "en" ? "The line went slack." : "Леска ослабла.");
            }
        }

        public float FishPhase()
        {
            return Mathf.Repeat(FishT * 0.85f, 1f);
        }

        public void UseItem(string id)
        {
            if (Bag.Count(id) <= 0) return;
            var player = WildIsleApp.I.Player;
            if (id == "berry") { Bag.Add(id, -1); player.Heal(0f, 8f, 2f); }
            else if (id == "coconut") { Bag.Add(id, -1); player.Heal(0f, 10f, 16f); }
            else if (id == "cooked_meat") { Bag.Add(id, -1); player.Heal(4f, 30f, 0f); }
            else if (id == "cooked_fish") { Bag.Add(id, -1); player.Heal(2f, 22f, 4f); }
            else if (id == "raw_meat") { Bag.Add(id, -1); player.Heal(-6f, 8f, 0f); }
            else if (id == "raw_fish") { Bag.Add(id, -1); player.Heal(-4f, 7f, 0f); }
            else if (id == "water") { Bag.Add(id, -1); player.Heal(0f, 0f, 32f); }
            else if (id == "bandage") { Bag.Add(id, -1); player.Heal(32f, 0f, 0f); }
            else return;
            WildIsleApp.I.Audio.Blip(440f, 0.08f, 0.3f);
        }

        bool ThreatNear(Vector3 p, float r)
        {
            var all = WildIsleApp.I.Wildlife.All;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c == null || c.Dead || !c.hostile) continue;
                if (Vector3.Distance(c.transform.position, p) < r) return true;
            }
            return false;
        }

        public string PackBuildings()
        {
            var parts = new List<string>();
            for (int i = 0; i < Placed.Count; i++)
            {
                Structure s = Placed[i];
                if (s == null) continue;
                Vector3 p = s.transform.position;
                string extra = s.kind == "chest" ? s.box.Pack().Replace("|", "/") : Num(s.fuel, "0.0") + "," + Num(s.grow, "0.00") + "," + s.stored.ToString(CultureInfo.InvariantCulture);
                parts.Add(s.kind + "@" + Num(p.x, "0.00") + "@" + Num(p.y, "0.00") + "@" + Num(p.z, "0.00") + "@" + Num(s.transform.eulerAngles.y, "0.0") + "@" + extra);
            }
            return string.Join("|", parts.ToArray());
        }

        public void Restore(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return;
            string[] items = packed.Split('|');
            for (int i = 0; i < items.Length; i++)
            {
                string[] f = items[i].Split('@');
                if (f.Length < 5) continue;
                float x, y, z, yaw;
                if (!TryF(f[1], out x)) continue;
                if (!TryF(f[2], out y)) continue;
                if (!TryF(f[3], out z)) continue;
                if (!TryF(f[4], out yaw)) yaw = 0f;
                string model = ModelFor(f[0]);
                var s = Place(f[0], model, new Vector3(x, y, z), yaw, false);
                if (s == null || f.Length < 6) continue;
                if (s.kind == "chest") s.box.Unpack(f[5]);
                else
                {
                    string[] ex = f[5].Split(',');
                    float fuel;
                    if (ex.Length > 0 && TryF(ex[0], out fuel)) s.fuel = fuel;
                    float grow;
                    if (ex.Length > 1 && TryF(ex[1], out grow)) s.grow = grow;
                    int st;
                    if (ex.Length > 2 && int.TryParse(ex[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out st)) s.stored = st;
                }
            }
        }

        static string ModelFor(string kind)
        {
            if (kind == "fire") return "Bonfire";
            if (kind == "tent") return "Tent";
            if (kind == "fence") return "Fence";
            if (kind == "chest") return "Chest";
            if (kind == "dock") return "Dock";
            if (kind == "boat") return "Boat";
            if (kind == "catapult") return "Cannon";
            if (kind == "catcher") return "Bottle";
            if (kind == "farm") return "Plant";
            if (kind == "tower") return "Tower";
            return "Log";
        }

        static string Num(float v, string format)
        {
            return v.ToString(format, CultureInfo.InvariantCulture);
        }

        static bool TryF(string raw, out float value)
        {
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
