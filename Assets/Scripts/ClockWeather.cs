using UnityEngine;

namespace WildIsle
{
    public class ClockWeather
    {
        public float Time01 = 0.32f;
        public int Day = 1;
        public float DayLength = 480f;
        public bool Rain;

        public Light Sun;
        public Light Moon;
        public Material Sky;
        public Material Water;
        float rainClock;

        public bool IsNight
        {
            get { return Time01 < 0.23f || Time01 > 0.79f; }
        }

        public bool IsDusk
        {
            get { return Time01 > 0.72f && Time01 < 0.84f; }
        }

        public string ClockLabel()
        {
            float hours = Time01 * 24f;
            int h = Mathf.FloorToInt(hours) % 24;
            int m = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f);
            return Loc.T("day") + " " + Day + "  " + h.ToString("00") + ":" + m.ToString("00");
        }

        public void ResetMorning()
        {
            Time01 = 0.30f;
            Day = 1;
            Rain = false;
        }

        public void Apply(SaveData data)
        {
            Time01 = data.time01;
            Day = Mathf.Max(1, data.day);
        }

        public void Tick(float dt, bool running)
        {
            if (running)
            {
                Time01 += dt / DayLength;
                if (Time01 >= 1f)
                {
                    Time01 -= 1f;
                    Day++;
                }
                rainClock -= dt;
                if (rainClock <= 0f)
                {
                    Rain = IsNight && Random.value > 0.55f;
                    rainClock = Rain ? Random.Range(40f, 90f) : Random.Range(70f, 140f);
                }
            }
            Paint();
        }

        public Vector3 SunDirection()
        {
            float a = (Time01 - 0.25f) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.28f).normalized;
        }

        void Paint()
        {
            Vector3 dir = SunDirection();
            float up = dir.y;
            if (Sun != null)
            {
                Sun.transform.rotation = Quaternion.LookRotation(-dir);
                float elev = Mathf.Clamp01(up);
                Sun.intensity = Mathf.Lerp(0.02f, 1.25f, elev);
                Sun.color = Color.Lerp(new Color(1f, 0.48f, 0.28f), new Color(1f, 0.97f, 0.92f), Mathf.Clamp01(elev * 1.6f));
                Sun.shadowStrength = Mathf.Lerp(0.35f, 0.82f, elev);
            }
            if (Moon != null)
            {
                Moon.transform.rotation = Quaternion.LookRotation(dir);
                Moon.intensity = Mathf.Clamp01(-up) * 0.38f;
                Moon.color = new Color(0.62f, 0.74f, 1f);
            }

            Color nightTop = new Color(0.03f, 0.06f, 0.12f);
            Color dayTop = new Color(0.34f, 0.62f, 0.86f);
            Color dawnTop = new Color(0.45f, 0.38f, 0.55f);
            Color horizonDay = new Color(0.78f, 0.88f, 0.9f);
            Color horizonDawn = new Color(0.96f, 0.62f, 0.38f);
            Color bottom = new Color(0.05f, 0.16f, 0.17f);
            float dawn = Band(Time01, 0.18f, 0.30f);
            float dusk = Band(Time01, 0.72f, 0.86f);
            float dayness = Mathf.Clamp01(up);
            Color top = Color.Lerp(nightTop, dayTop, dayness);
            top = Color.Lerp(top, dawnTop, Mathf.Max(dawn, dusk) * 0.8f);
            Color horizon = Color.Lerp(new Color(0.15f, 0.2f, 0.28f), horizonDay, dayness);
            horizon = Color.Lerp(horizon, horizonDawn, Mathf.Max(dawn, dusk));
            if (Sky != null)
            {
                Sky.SetColor("_Top", top);
                Sky.SetColor("_Horizon", horizon);
                Sky.SetColor("_Bottom", bottom);
                Sky.SetColor("_SunColor", Sun != null ? Sun.color : Color.white);
                Sky.SetFloat("_Star", Mathf.Clamp01(-up * 1.4f));
            }
            Shader.SetGlobalVector("_WildSunDir", new Vector4(dir.x, dir.y, dir.z, 0f));

            Color deep = Color.Lerp(new Color(0.02f, 0.08f, 0.12f, 0.94f), new Color(0.04f, 0.24f, 0.28f, 0.9f), dayness);
            Color shallow = Color.Lerp(new Color(0.05f, 0.22f, 0.28f, 0.75f), new Color(0.18f, 0.72f, 0.66f, 0.62f), dayness);
            if (Rain)
            {
                deep = Color.Lerp(deep, new Color(0.05f, 0.1f, 0.12f, 0.94f), 0.45f);
                shallow = Color.Lerp(shallow, new Color(0.2f, 0.32f, 0.34f, 0.7f), 0.45f);
            }
            if (Water != null)
            {
                Water.SetColor("_Deep", deep);
                Water.SetColor("_Shallow", shallow);
                Water.SetColor("_Foam", new Color(0.95f, 0.93f, 0.86f, 1f));
                Water.SetColor("_SunColor", Sun != null ? Sun.color : Color.white);
            }

            Color fogC = Color.Lerp(new Color(0.04f, 0.08f, 0.1f), horizon, 0.75f);
            RenderSettings.fogColor = fogC;
            RenderSettings.fogDensity = Rain ? 0.0045f : (IsNight ? 0.0032f : 0.0011f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(top, horizon, 0.35f);
            RenderSettings.ambientEquatorColor = horizon * 0.85f;
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.1f, 0.08f);
            if (Camera.main != null) Camera.main.backgroundColor = bottom;
        }

        static float Band(float t, float a, float b)
        {
            float mid = (a + b) * 0.5f;
            float half = (b - a) * 0.5f;
            return Mathf.Clamp01(1f - Mathf.Abs(t - mid) / Mathf.Max(0.0001f, half));
        }
    }
}
