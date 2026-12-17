using System.Collections.Generic;
using UnityEngine;

namespace WildIsle
{
    public class Creature : MonoBehaviour
    {
        public string species;
        public float hp = 20f;
        public float speed = 3f;
        public float aggro = 8f;
        public float damage = 8f;
        public bool hostile;
        public bool flees;
        public bool Dead;
        public string drop = "raw_meat";
        public int dropN = 1;
        float attackCd;
        float think;
        Vector3 heading = Vector3.forward;
        string shown = "";

        public void Setup(string kind)
        {
            species = kind;
            if (kind == "wolf") { hp = 46f; speed = 4.6f; aggro = 14f; damage = 13f; hostile = true; dropN = 2; }
            else if (kind == "deer") { hp = 28f; speed = 5.2f; flees = true; dropN = 2; }
            else if (kind == "fox") { hp = 16f; speed = 4.8f; flees = true; dropN = 1; }
            else if (kind == "crab") { hp = 12f; speed = 2.2f; aggro = 5.5f; damage = 6f; hostile = true; dropN = 1; }
            else if (kind == "snake") { hp = 18f; speed = 2.6f; aggro = 6.5f; damage = 14f; hostile = true; drop = "raw_meat"; dropN = 1; }
            else if (kind == "raider") { hp = 70f; speed = 3.6f; aggro = 16f; damage = 16f; hostile = true; dropN = 2; }
            else if (kind == "fish") { hp = 8f; speed = 1.6f; drop = "raw_fish"; dropN = 1; }
        }

        public void Damage(float amount)
        {
            if (Dead) return;
            hp -= amount;
            hostile = true;
            flees = false;
            if (hp <= 0f)
            {
                Dead = true;
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                Show("Death", true);
                WildIsleApp.I.OnKill(this);
                Destroy(gameObject, 5.5f);
            }
        }

        public void Tick(float dt)
        {
            if (Dead) return;
            var player = WildIsleApp.I.Player;
            if (player == null) return;
            attackCd -= dt;
            if (species == "fish")
            {
                SwimFish(dt);
                return;
            }
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            bool night = WildIsleApp.I.Clock.IsNight;
            bool fearFire = species == "wolf" && WildIsleApp.I.Craft.NearFire(transform.position, 9f);
            if (flees && dist < 12f)
            {
                Move(-to.normalized, speed * 1.25f, dt, species == "deer" ? "Gallop" : "Walk");
                return;
            }
            float reach = night && species == "wolf" ? aggro + 8f : aggro;
            if (fearFire) reach = 3.2f;
            if (hostile && dist < reach)
            {
                if (dist < (species == "snake" ? 1.5f : 1.85f))
                {
                    Show(species == "deer" ? "Attack" : species == "crab" ? "Bite" : species == "raider" ? "Attack" : "Attack", true);
                    if (attackCd <= 0f)
                    {
                        attackCd = species == "wolf" ? 1.15f : 1.35f;
                        player.Hurt(damage);
                    }
                }
                else Move(to.normalized, speed, dt, species == "wolf" || species == "deer" ? "Gallop" : species == "raider" ? "Run" : "Walk");
                return;
            }
            think -= dt;
            if (think <= 0f)
            {
                think = Random.Range(2.2f, 5.5f);
                heading = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
            }
            Move(heading, speed * 0.38f, dt, "Idle");
        }

        void SwimFish(float dt)
        {
            heading = Quaternion.Euler(0f, 28f * dt, 0f) * heading;
            if (heading.sqrMagnitude < 0.1f) heading = Vector3.forward;
            Vector3 next = transform.position + heading.normalized * speed * dt;
            if (IsleMath.HeightAt(next.x, next.z) > IsleMath.Water - 0.3f)
                heading = -heading;
            else
            {
                transform.position = new Vector3(next.x, IsleMath.Water - 0.25f, next.z);
                transform.rotation = Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.z));
            }
            Show("Swim", false);
        }

        void Move(Vector3 dir, float spd, float dt, string anim)
        {
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
            Vector3 next = transform.position + dir * spd * dt;
            float h = IsleMath.HeightAt(next.x, next.z);
            if (h < IsleMath.Water + 0.05f && species != "crab")
            {
                dir = Quaternion.Euler(0f, 70f, 0f) * dir;
                next = transform.position + dir * spd * dt;
                h = IsleMath.HeightAt(next.x, next.z);
            }
            if (Mathf.Abs(h - transform.position.y) > 2.4f)
            {
                heading = Quaternion.Euler(0f, 90f, 0f) * heading;
                Show("Idle", false);
                return;
            }
            transform.position = new Vector3(next.x, h, next.z);
            if (spd > 0.4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-8f * dt));
            Show(anim == "Idle" && spd > 1.2f ? "Walk" : anim, false);
        }

        void Show(string token, bool force)
        {
            if (!force && shown == token) return;
            shown = token;
            string clip = token;
            if (token == "Walk" && (species == "wolf" || species == "deer" || species == "fox")) clip = "Gallop";
            if (token == "Swim") clip = "Swim";
            if (token == "Bite") clip = "Bite";
            if (token == "Run" && species == "raider") clip = "Run";
            AnimUtil.Cross(gameObject, clip, 0.12f);
        }
    }

    public class Wildlife : MonoBehaviour
    {
        public readonly List<Creature> All = new List<Creature>();
        float wolfTimer = 25f;

        public void SpawnInitial()
        {
            Clear();
            Herd("deer", "Deer", 4, new Vector3(-10f, 0f, 8f), 14f);
            Herd("fox", "Fox", 2, new Vector3(12f, 0f, 18f), 10f);
            Herd("crab", "Crab", 5, new Vector3(4f, 0f, -36f), 16f);
            Herd("snake", "Snake", 3, new Vector3(-16f, 0f, 6f), 12f);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                Vector3 p = new Vector3(28f + Mathf.Cos(a) * 8f, IsleMath.Water - 0.2f, -8f + Mathf.Sin(a) * 6f);
                if (IsleMath.HeightAt(p.x, p.z) > IsleMath.Water - 0.2f) continue;
                Spawn("fish", i % 2 == 0 ? "Fish" : "Tuna", p, Random.Range(0f, 360f));
            }
            Vector3 raider = new Vector3(168f, IsleMath.HeightAt(168f, 30f), 30f);
            Spawn("raider", "Raider", raider, 200f);
        }

        public void Clear()
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] != null) Destroy(All[i].gameObject);
            All.Clear();
        }

        void Herd(string kind, string model, int n, Vector3 center, float radius)
        {
            int made = 0;
            int guard = 0;
            while (made < n && guard < 40)
            {
                guard++;
                Vector3 p = center + new Vector3(Random.Range(-radius, radius), 0f, Random.Range(-radius, radius));
                float h = IsleMath.HeightAt(p.x, p.z);
                if (h < IsleMath.Water + 0.4f) continue;
                p.y = h;
                Spawn(kind, model, p, Random.Range(0f, 360f));
                made++;
            }
        }

        public Creature Spawn(string kind, string model, Vector3 pos, float yaw)
        {
            var go = WildIsleApp.I.Models.Spawn(model, pos, yaw, WildIsleApp.I.World.Root);
            if (go == null) return null;
            float h = kind == "wolf" ? 1.05f : kind == "raider" ? 1.8f : kind == "deer" ? 1.3f : 0.8f;
            float r = kind == "snake" ? 0.35f : 0.4f;
            IsleWorld.AddBlock(go, h, r, true);
            var c = go.AddComponent<Creature>();
            c.Setup(kind);
            All.Add(c);
            return c;
        }

        public void Tick(float dt, bool running)
        {
            if (!running) return;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i] == null) { All.RemoveAt(i); continue; }
                All[i].Tick(dt);
            }
            var clock = WildIsleApp.I.Clock;
            var player = WildIsleApp.I.Player;
            if (clock.IsNight)
            {
                wolfTimer -= dt;
                int wolves = Count("wolf");
                int cap = 1 + Mathf.Min(3, clock.Day);
                if (wolfTimer <= 0f && wolves < cap && player != null)
                {
                    wolfTimer = Random.Range(28f, 48f);
                    Vector3 origin = player.transform.position;
                    Vector3 dir = Random.insideUnitSphere;
                    dir.y = 0f;
                    dir.Normalize();
                    Vector3 p = origin + dir * Random.Range(16f, 24f);
                    float h = IsleMath.HeightAt(p.x, p.z);
                    if (h > IsleMath.Water + 0.3f)
                    {
                        p.y = h;
                        Spawn("wolf", "Wolf", p, 0f);
                        WildIsleApp.I.Ui.Toast(Loc.Lang == "en" ? "A wolf is on the sand." : "Волк вышел на песок.");
                    }
                }
            }
            else if (clock.Time01 > 0.28f && clock.Time01 < 0.7f)
            {
                for (int i = All.Count - 1; i >= 0; i--)
                {
                    Creature c = All[i];
                    if (c != null && c.species == "wolf" && !c.Dead && player != null
                        && Vector3.Distance(c.transform.position, player.transform.position) > 40f)
                    {
                        Destroy(c.gameObject);
                        All.RemoveAt(i);
                    }
                }
            }
        }

        int Count(string species)
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
                if (All[i] != null && !All[i].Dead && All[i].species == species) n++;
            return n;
        }

        public Creature NearestFish(Vector3 p, float r)
        {
            Creature best = null;
            float bestD = r;
            for (int i = 0; i < All.Count; i++)
            {
                Creature c = All[i];
                if (c == null || c.Dead || c.species != "fish") continue;
                float d = Vector3.Distance(p, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }
    }
}
