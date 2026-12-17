using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WildIsle
{
    public enum FitMode
    {
        Height,
        MaxAxis
    }

    public interface IInteractable
    {
        string Prompt { get; }
        Vector3 Position { get; }
        void Interact(Survivor player);
    }

    public class Inventory
    {
        readonly Dictionary<string, int> items = new Dictionary<string, int>();

        public IEnumerable<KeyValuePair<string, int>> Items
        {
            get { return items; }
        }

        public int Count(string id)
        {
            int n;
            return items.TryGetValue(id, out n) ? n : 0;
        }

        public void Add(string id, int n)
        {
            if (n == 0 || string.IsNullOrEmpty(id)) return;
            int have = Count(id) + n;
            if (have <= 0) items.Remove(id);
            else items[id] = have;
        }

        public bool Has(string id, int n)
        {
            return Count(id) >= n;
        }

        public bool TryPay(List<Cost> costs)
        {
            for (int i = 0; i < costs.Count; i++)
            {
                if (!Has(costs[i].Id, costs[i].N)) return false;
            }
            for (int i = 0; i < costs.Count; i++) Add(costs[i].Id, -costs[i].N);
            return true;
        }

        public void Clear()
        {
            items.Clear();
        }

        public string Pack()
        {
            var sb = new StringBuilder();
            foreach (var kv in items)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(kv.Key).Append(':').Append(kv.Value);
            }
            return sb.ToString();
        }

        public void Unpack(string packed)
        {
            items.Clear();
            if (string.IsNullOrEmpty(packed)) return;
            string[] parts = packed.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                int colon = parts[i].IndexOf(':');
                if (colon <= 0) continue;
                string id = parts[i].Substring(0, colon);
                int n;
                if (int.TryParse(parts[i].Substring(colon + 1), out n) && n > 0)
                    items[id] = n;
            }
        }
    }

    public struct Cost
    {
        public string Id;
        public int N;

        public Cost(string id, int n)
        {
            Id = id;
            N = n;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int version = 3;
        public float px, py, pz, yaw, camYaw;
        public float health = 100f;
        public float hunger = 78f;
        public float thirst = 70f;
        public float stamina = 100f;
        public float warmth = 70f;
        public float time01 = 0.32f;
        public int day = 1;
        public int story;
        public string inv = "";
        public string removed = "";
        public string buildings = "";
        public string chests = "";
        public int quality = 1;
    }

    public static class SaveGame
    {
        const string Key = "jack_wild_isle_save_v3";

        public static bool HasSave()
        {
            return PlayerPrefs.HasKey(Key);
        }

        public static void Write(SaveData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData Read()
        {
            if (!HasSave()) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string ReadJson()
        {
            return PlayerPrefs.GetString(Key, "");
        }

        public static void WriteJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
        }
    }

    public static class Mats
    {
        static Shader lit;
        static Shader water;
        static Shader sky;

        public static Material Lit(Color color, float smooth)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(lit != null ? lit : Shader.Find("Universal Render Pipeline/Unlit"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            mat.color = color;
            return mat;
        }

        public static Material LitTextured(Texture2D tex)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader shader = lit != null ? lit : Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            mat.color = Color.white;
            return mat;
        }

        public static Material Water()
        {
            if (water == null) water = Shader.Find("WildIsle/Water");
            if (water == null) return Lit(new Color(0.1f, 0.45f, 0.48f, 0.8f), 0.8f);
            return new Material(water);
        }

        public static Material Sky()
        {
            if (sky == null) sky = Shader.Find("WildIsle/Sky");
            if (sky == null) return null;
            return new Material(sky);
        }

        public static Material Ghost(bool valid)
        {
            var mat = Lit(valid ? new Color(0.45f, 0.9f, 0.55f, 0.45f) : new Color(0.9f, 0.35f, 0.28f, 0.45f), 0.2f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            Color c = valid ? new Color(0.45f, 0.95f, 0.55f, 0.38f) : new Color(0.95f, 0.32f, 0.28f, 0.38f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            return mat;
        }
    }

    public static class AnimUtil
    {
        public static void Cross(GameObject go, string token, float fade)
        {
            if (go == null || string.IsNullOrEmpty(token)) return;
            Animation[] anims = go.GetComponentsInChildren<Animation>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                Animation anim = anims[i];
                AnimationState best = null;
                int bestLen = int.MaxValue;
                foreach (AnimationState st in anim)
                {
                    if (st == null || st.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (st.name.Length < bestLen)
                    {
                        best = st;
                        bestLen = st.name.Length;
                    }
                }
                if (best == null) continue;
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
                anim.wrapMode = WrapMode.Loop;
                best.wrapMode = token.IndexOf("Death", StringComparison.OrdinalIgnoreCase) >= 0
                    || token.IndexOf("Attack", StringComparison.OrdinalIgnoreCase) >= 0
                    || token.IndexOf("Punch", StringComparison.OrdinalIgnoreCase) >= 0
                    ? WrapMode.Once
                    : WrapMode.Loop;
                anim.CrossFade(best.name, fade);
            }
        }
    }
}
