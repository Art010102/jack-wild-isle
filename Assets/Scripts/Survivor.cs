using UnityEngine;

namespace WildIsle
{
    public class Survivor : MonoBehaviour
    {
        public float Health = 100f;
        public float Hunger = 78f;
        public float Thirst = 70f;
        public float Stamina = 100f;
        public float Warmth = 72f;
        public CharacterController Body;
        public GameObject Avatar;
        public bool Aboard;
        public BoatMover Boat;
        public float IFrame;
        public string AnimState = "";

        Camera cam;
        float vy;
        float camYaw = 20f;
        float camPitch = 16f;
        float attackCd;
        Vector2 lookDrag;
        bool lookHeld;
        int lookFinger = -1;

        public void Boot(Camera camera)
        {
            cam = camera;
            Body = gameObject.AddComponent<CharacterController>();
            Body.height = 1.72f;
            Body.radius = 0.32f;
            Body.center = new Vector3(0f, 0.9f, 0f);
            Body.stepOffset = 0.35f;
            Body.slopeLimit = 52f;
            Dress();
        }

        public void Dress()
        {
            if (Avatar != null) Destroy(Avatar);
            Avatar = WildIsleApp.I.Models.Spawn("Hero", transform.position, 0f, transform);
            if (Avatar != null)
            {
                Avatar.transform.localPosition = Vector3.zero;
                Avatar.transform.localRotation = Quaternion.identity;
            }
        }

        public void ResetNew(Vector3 pos)
        {
            Health = 100f;
            Hunger = 78f;
            Thirst = 68f;
            Stamina = 100f;
            Warmth = 74f;
            Aboard = false;
            Boat = null;
            if (Body != null) Body.enabled = true;
            transform.position = pos;
            camYaw = 0f;
            Play("Idle", true);
        }

        public void ApplySave(SaveData data)
        {
            Health = data.health;
            Hunger = data.hunger;
            Thirst = data.thirst;
            Stamina = data.stamina;
            Warmth = data.warmth;
            camYaw = data.camYaw;
            Aboard = false;
            Boat = null;
            if (Body != null) Body.enabled = false;
            transform.position = new Vector3(data.px, data.py, data.pz);
            transform.rotation = Quaternion.Euler(0f, data.yaw, 0f);
            if (Body != null) Body.enabled = true;
        }

        public void Fill(SaveData data)
        {
            data.health = Health;
            data.hunger = Hunger;
            data.thirst = Thirst;
            data.stamina = Stamina;
            data.warmth = Warmth;
            data.px = transform.position.x;
            data.py = transform.position.y;
            data.pz = transform.position.z;
            data.yaw = transform.eulerAngles.y;
            data.camYaw = camYaw;
        }

        public void Hurt(float amount)
        {
            if (IFrame > 0f || Health <= 0f || WildIsleApp.I.Mode != PlayMode.Play) return;
            Health -= amount;
            IFrame = 0.65f;
            Warmth -= 4f;
            WildIsleApp.I.Audio.Hit();
            AnimUtil.Cross(Avatar != null ? Avatar : gameObject, "Hit", 0.05f);
            if (Health <= 0f)
            {
                Health = 0f;
                AnimUtil.Cross(Avatar != null ? Avatar : gameObject, "Death", 0.05f);
                WildIsleApp.I.Die();
            }
        }

        public void Heal(float hp, float hunger, float thirst)
        {
            Health = Mathf.Clamp(Health + hp, 0f, 100f);
            Hunger = Mathf.Clamp(Hunger + hunger, 0f, 100f);
            Thirst = Mathf.Clamp(Thirst + thirst, 0f, 100f);
        }

        public bool Near(Vector3 p, float r)
        {
            Vector3 d = transform.position - p;
            d.y = 0f;
            return d.sqrMagnitude <= r * r;
        }

        public void Tick(float dt)
        {
            if (Health <= 0f) return;
            IFrame -= dt;
            attackCd -= dt;
            Needs(dt);
            Look(dt);
            if (Aboard && Boat != null) Sail(dt);
            else Walk(dt);
            FollowCam();
            if (WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.ConsumeAttack()) Strike();
        }

        void Needs(float dt)
        {
            bool night = WildIsleApp.I.Clock.IsNight;
            bool fire = WildIsleApp.I.Craft.NearFire(transform.position, 4.2f);
            bool wet = InWaterColumn();
            Hunger = Mathf.Max(0f, Hunger - dt * 0.085f);
            Thirst = Mathf.Max(0f, Thirst - dt * (wet ? 0.04f : 0.13f));
            float targetWarm = night ? 28f : 72f;
            if (fire) targetWarm = 100f;
            if (wet) targetWarm = 34f;
            if (WildIsleApp.I.Clock.Rain && !fire) targetWarm -= 12f;
            Warmth = Mathf.MoveTowards(Warmth, targetWarm, dt * 7f);
            if (Hunger <= 0f || Thirst <= 0f) Health -= dt * 2.2f;
            else if (Warmth < 22f && night && !fire) Health -= dt * 1.15f;
            else if (Hunger > 55f && Thirst > 50f && Health < 100f && !night) Health += dt * 0.35f;
            Health = Mathf.Clamp(Health, 0f, 100f);
            if (Health <= 0f && WildIsleApp.I.Mode == PlayMode.Play)
                WildIsleApp.I.Die();
            if (!WildIsleApp.I.StoryHas(1)) WildIsleApp.I.GrantStory(1);
        }

        void Look(float dt)
        {
            float mx = 0f;
            float my = 0f;
            if (Input.GetMouseButton(1))
            {
                mx += Input.GetAxis("Mouse X") * 3.4f;
                my += Input.GetAxis("Mouse Y") * 2.2f;
            }
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    bool right = t.position.x > Screen.width * 0.42f;
                    if (!right) continue;
                    if (WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.OverWidget(t.fingerId)) continue;
                    if (t.phase == TouchPhase.Began && lookFinger < 0) lookFinger = t.fingerId;
                    if (t.fingerId == lookFinger && (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary))
                    {
                        mx += t.deltaPosition.x * 0.12f;
                        my += t.deltaPosition.y * 0.08f;
                    }
                    if (t.fingerId == lookFinger && (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled))
                        lookFinger = -1;
                }
            }
            camYaw += mx;
            camPitch = Mathf.Clamp(camPitch - my, 6f, 58f);
        }

        void Walk(float dt)
        {
            if (Body != null && !Body.enabled) Body.enabled = true;
            Vector2 stick = WildIsleApp.I.Ui != null ? WildIsleApp.I.Ui.Move : Vector2.zero;
            float h = Mathf.Clamp(stick.x + Input.GetAxisRaw("Horizontal"), -1f, 1f);
            float v = Mathf.Clamp(stick.y + Input.GetAxisRaw("Vertical"), -1f, 1f);
            bool blocked = WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.BlocksWorld;
            if (blocked) { h = 0f; v = 0f; }
            Transform tcam = cam.transform;
            Vector3 forward = tcam.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = tcam.right;
            right.y = 0f;
            right.Normalize();
            Vector3 wish = forward * v + right * h;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            bool swim = InWaterColumn() && IsleMath.HeightAt(transform.position.x, transform.position.z) < IsleMath.Water - 0.25f;
            bool sprint = !swim && wish.sqrMagnitude > 0.7f && Stamina > 1f && (Input.GetKey(KeyCode.LeftShift) || stick.magnitude > 0.82f);
            float speed = swim ? 2.5f : sprint ? 5.7f : 3.15f;
            if (sprint) Stamina = Mathf.Max(0f, Stamina - dt * 16f);
            else Stamina = Mathf.Min(100f, Stamina + dt * 10f);
            if (wish.sqrMagnitude > 0.04f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish), 1f - Mathf.Exp(-12f * dt));
            if (swim)
            {
                vy = 0f;
                Vector3 swimMove = wish * speed;
                if (Input.GetKey(KeyCode.Space) || (WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.JumpHeld))
                    swimMove += Vector3.up * 2.2f;
                else swimMove += Vector3.down * 0.4f;
                Body.Move(swimMove * dt);
                float floor = IsleMath.Water - 0.15f;
                if (transform.position.y < floor)
                    transform.position = new Vector3(transform.position.x, floor, transform.position.z);
                Play(wish.sqrMagnitude > 0.05f ? "Run" : "Idle", false);
            }
            else
            {
                if (Body.isGrounded && vy < 0f) vy = -2.2f;
                bool jump = !blocked && Body.isGrounded && (Input.GetKeyDown(KeyCode.Space) || (WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.ConsumeJump()));
                if (jump && Stamina > 8f)
                {
                    vy = 6.2f;
                    Stamina -= 8f;
                    Play("Jump", true);
                }
                vy += Physics.gravity.y * dt;
                Vector3 velocity = wish * speed + Vector3.up * vy;
                Body.Move(velocity * dt);
                Vector3 p = transform.position;
                float ground = IsleMath.HeightAt(p.x, p.z);
                if (ground > IsleMath.Water - 0.05f && p.y < ground - 0.35f)
                {
                    vy = 0f;
                    transform.position = new Vector3(p.x, ground + 0.08f, p.z);
                }
                if (!(jump))
                {
                    if (wish.sqrMagnitude > 0.08f) Play(sprint ? "Run" : "Walk", false);
                    else Play("Idle", false);
                }
            }
            Vector3 fallen = transform.position;
            if (fallen.y < -4f) transform.position = WildIsleApp.I.World.BeachPoint + Vector3.up;
        }

        void Sail(float dt)
        {
            if (Body != null) Body.enabled = false;
            Vector2 stick = WildIsleApp.I.Ui != null ? WildIsleApp.I.Ui.Move : Vector2.zero;
            bool blocked = WildIsleApp.I.Ui != null && WildIsleApp.I.Ui.BlocksWorld;
            float h = blocked ? 0f : Mathf.Clamp(stick.x + Input.GetAxisRaw("Horizontal"), -1f, 1f);
            float v = blocked ? 0f : Mathf.Clamp(stick.y + Input.GetAxisRaw("Vertical"), -1f, 1f);
            Boat.Drive(h, v, dt);
            Vector3 seat = Boat.transform.position + Vector3.up * 0.55f;
            transform.position = seat;
            transform.rotation = Quaternion.Euler(0f, Boat.transform.eulerAngles.y, 0f);
            Play("Idle", false);
        }

        public bool InWaterColumn()
        {
            return transform.position.y < IsleMath.Water + 0.35f;
        }

        void FollowCam()
        {
            if (cam == null) return;
            Vector3 pivot = transform.position + Vector3.up * 1.45f;
            Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
            float dist = 5.4f;
            Vector3 desired = pivot + rot * new Vector3(0f, 0f, -dist);
            RaycastHit hit;
            Vector3 dir = desired - pivot;
            if (Physics.SphereCast(pivot, 0.2f, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.GetComponentInParent<Survivor>() == null)
                    desired = pivot + dir.normalized * Mathf.Max(0.8f, hit.distance - 0.15f);
            }
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired, 1f - Mathf.Exp(-10f * Time.deltaTime));
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(pivot - cam.transform.position), 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        public void OrbitMenu(float dt)
        {
            camYaw += dt * 8f;
            camPitch = 18f;
            Vector3 pivot = new Vector3(0f, 7f, 6f);
            Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
            Vector3 desired = pivot + rot * new Vector3(0f, 4f, -28f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired, 1f - Mathf.Exp(-2f * dt));
            cam.transform.LookAt(pivot);
        }

        void Strike()
        {
            if (attackCd > 0f || Aboard) return;
            attackCd = Has("spear") ? 0.48f : 0.58f;
            Play(Has("spear") || Has("axe") ? "Punch" : "Punch", true);
            WildIsleApp.I.Audio.Chop();
            float range = Has("spear") ? 2.7f : 2.15f;
            float dmg = Has("spear") ? 26f : Has("axe") ? 18f : 9f;
            Creature bestC = null;
            float bestCd = range;
            var creatures = WildIsleApp.I.Wildlife.All;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                if (c == null || c.Dead) continue;
                float d = Flat(c.transform.position);
                if (d < bestCd && Facing(c.transform.position)) { bestCd = d; bestC = c; }
            }
            ResourceNode bestN = null;
            float bestNd = range;
            var nodes = WildIsleApp.I.World.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                ResourceNode n = nodes[i];
                if (n == null || n.gone) continue;
                float d = Flat(n.transform.position);
                if (d < bestNd && Facing(n.transform.position)) { bestNd = d; bestN = n; }
            }
            if (bestC != null && (bestN == null || bestCd <= bestNd + 0.2f))
            {
                bestC.Damage(dmg);
                return;
            }
            if (bestN != null) Chop(bestN);
        }

        void Chop(ResourceNode node)
        {
            int power = 1;
            if (node.kind == "tree" || node.kind == "palm" || node.kind == "pine" || node.kind == "willow" || node.kind == "log")
                power = Has("axe") ? 2 : 1;
            else if (node.kind == "rock")
                power = Has("axe") ? 2 : 1;
            node.hp -= power;
            if (node.hp > 0) return;
            Grant(node);
            WildIsleApp.I.World.MarkGone(node);
            WildIsleApp.I.Audio.Good();
        }

        void Grant(ResourceNode node)
        {
            var inv = WildIsleApp.I.Craft.Bag;
            if (node.kind == "palm") { inv.Add("wood", 3); if (Random.value > 0.4f) inv.Add("coconut", 1); Toast("+", "wood"); }
            else if (node.kind == "tree" || node.kind == "pine" || node.kind == "willow") { inv.Add("wood", 4); Toast("+", "wood"); }
            else if (node.kind == "log") { inv.Add("wood", 2); Toast("+", "wood"); }
            else if (node.kind == "rock")
            {
                inv.Add("stone", 3);
                if (Random.value > 0.78f) inv.Add("flint", 1);
                Toast("+", "stone");
            }
            else if (node.kind == "bush") { inv.Add("fiber", 2); Toast("+", "fiber"); }
            else if (node.kind == "berry") { inv.Add("berry", 2); inv.Add("fiber", 1); Toast("+", "berry"); }
        }

        void Toast(string prefix, string id)
        {
            WildIsleApp.I.Ui.Toast(prefix + " " + Loc.Item(id));
        }

        public bool Has(string id)
        {
            return WildIsleApp.I.Craft.Bag.Count(id) > 0;
        }

        float Flat(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        bool Facing(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.2f) return true;
            return Vector3.Dot(transform.forward, d.normalized) > 0.25f;
        }

        void Play(string token, bool force)
        {
            if (!force && AnimState == token) return;
            AnimState = token;
            AnimUtil.Cross(Avatar != null ? Avatar : gameObject, token, 0.12f);
        }
    }

    public class BoatMover : MonoBehaviour
    {
        public float Yaw;
        public float Speed;

        void Awake()
        {
            Yaw = transform.eulerAngles.y;
        }

        public void Drive(float steer, float throttle, float dt)
        {
            Yaw += steer * 48f * dt;
            float target = throttle * 7.2f;
            Speed = Mathf.MoveTowards(Speed, target, dt * 4.5f);
            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector3 next = transform.position + fwd * Speed * dt;
            float h = IsleMath.HeightAt(next.x, next.z);
            if (h > IsleMath.Water + 0.45f)
            {
                Speed *= 0.35f;
                next = transform.position + fwd * Speed * dt;
            }
            float bob = Mathf.Sin(Time.time * 1.5f + Yaw * 0.01f) * 0.06f;
            transform.position = new Vector3(next.x, IsleMath.Water + 0.12f + bob, next.z);
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.2f) * 2.5f * Mathf.Clamp01(Mathf.Abs(Speed) / 6f), Yaw, -steer * 6f);
        }
    }
}
