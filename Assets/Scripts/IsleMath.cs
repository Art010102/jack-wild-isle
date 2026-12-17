using UnityEngine;

namespace WildIsle
{
    public struct IslandDef
    {
        public string Id;
        public float X;
        public float Z;
        public float Radius;
        public float Amp;

        public IslandDef(string id, float x, float z, float radius, float amp)
        {
            Id = id;
            X = x;
            Z = z;
            Radius = radius;
            Amp = amp;
        }
    }

    public static class IsleMath
    {
        public const float Water = 2.15f;
        public static readonly IslandDef[] Islands =
        {
            new IslandDef("main", 0f, 0f, 82f, 18f),
            new IslandDef("east", 172f, 22f, 36f, 9f),
            new IslandDef("north", -24f, 184f, 28f, 8f)
        };

        public static float HeightAt(float x, float z)
        {
            float best = 0f;
            for (int i = 0; i < Islands.Length; i++)
            {
                IslandDef isl = Islands[i];
                float dx = x - isl.X;
                float dz = z - isl.Z;
                float r = Mathf.Sqrt(dx * dx + dz * dz);
                if (r >= isl.Radius) continue;
                float mask = Mathf.SmoothStep(isl.Radius, isl.Radius * 0.36f, r);
                float n = Fbm(x * 0.046f + 2.2f, z * 0.046f - 1.4f);
                float ridge = 1f - Mathf.Abs(Fbm(x * 0.09f + 8f, z * 0.09f) * 2f - 1f);
                float h = (0.22f + n * 0.95f) * isl.Amp * mask;
                h += ridge * ridge * 2.4f * mask;
                if (isl.Id == "main")
                {
                    float lagoon = Vector2.Distance(new Vector2(x, z), new Vector2(28f, -8f));
                    float bite = Mathf.SmoothStep(20f, 6.5f, lagoon);
                    h *= 1f - bite * 0.94f;
                    float peak = Vector2.Distance(new Vector2(x, z), new Vector2(-24f, 22f));
                    h += Mathf.Exp(-peak * peak / 240f) * 10.5f * mask;
                }
                if (h > best) best = h;
            }
            return best;
        }

        public static float Slope(float x, float z)
        {
            float h = HeightAt(x, z);
            float hx = HeightAt(x + 0.8f, z);
            float hz = HeightAt(x, z + 0.8f);
            return Mathf.Abs(hx - h) + Mathf.Abs(hz - h);
        }

        public static bool InWater(float x, float z)
        {
            return HeightAt(x, z) < Water - 0.15f;
        }

        static float Hash(float x, float z)
        {
            return Frac(Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.5453f);
        }

        static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }

        static float Noise(float x, float z)
        {
            float xi = Mathf.Floor(x);
            float zi = Mathf.Floor(z);
            float xf = x - xi;
            float zf = z - zi;
            float u = xf * xf * (3f - 2f * xf);
            float v = zf * zf * (3f - 2f * zf);
            float a = Hash(xi, zi);
            float b = Hash(xi + 1f, zi);
            float c = Hash(xi, zi + 1f);
            float d = Hash(xi + 1f, zi + 1f);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float Fbm(float x, float z)
        {
            float a = 0f;
            float w = 0.5f;
            float f = 1f;
            for (int i = 0; i < 5; i++)
            {
                a += Noise(x * f, z * f) * w;
                f *= 2.03f;
                w *= 0.5f;
            }
            return a;
        }
    }

    public static class Rng
    {
        static uint state = 1u;

        public static void Seed(uint seed)
        {
            state = seed == 0u ? 1u : seed;
        }

        public static float Value()
        {
            state = state * 1664525u + 1013904223u;
            return (state & 0x00FFFFFFu) / 16777215f;
        }

        public static float Range(float a, float b)
        {
            return a + (b - a) * Value();
        }

        public static int Range(int a, int b)
        {
            return a + Mathf.FloorToInt(Value() * (b - a));
        }
    }
}
