using UnityEngine;

namespace WildIsle
{
    public class Ambience : MonoBehaviour
    {
        AudioSource bed;
        AudioSource one;
        AudioClip ocean;
        AudioClip rain;
        float birdTimer;
        float musicVol = 0.45f;
        float sfxVol = 0.8f;

        public void Boot()
        {
            musicVol = PlayerPrefs.GetFloat("wild_music", 0.45f);
            sfxVol = PlayerPrefs.GetFloat("wild_sfx", 0.8f);
            bed = gameObject.AddComponent<AudioSource>();
            bed.loop = true;
            bed.spatialBlend = 0f;
            bed.volume = musicVol;
            one = gameObject.AddComponent<AudioSource>();
            one.spatialBlend = 0f;
            one.volume = sfxVol;
            ocean = Noise(2.4f, 180f, 900f, 0.35f);
            rain = Noise(1.6f, 400f, 2200f, 0.22f);
            bed.clip = ocean;
            bed.Play();
        }

        public void SetMusic(float v)
        {
            musicVol = v;
            PlayerPrefs.SetFloat("wild_music", v);
            if (bed != null && bed.clip == ocean) bed.volume = v;
        }

        public void SetSfx(float v)
        {
            sfxVol = v;
            PlayerPrefs.SetFloat("wild_sfx", v);
            if (one != null) one.volume = v;
        }

        public float Music { get { return musicVol; } }
        public float Sfx { get { return sfxVol; } }

        public void Tick(bool rainOn, bool night)
        {
            if (bed == null) return;
            if (rainOn)
            {
                if (bed.clip != rain)
                {
                    bed.clip = rain;
                    bed.Play();
                }
                bed.volume = musicVol * 0.9f;
            }
            else
            {
                if (bed.clip != ocean)
                {
                    bed.clip = ocean;
                    bed.Play();
                }
                bed.volume = musicVol * (night ? 0.55f : 1f);
                birdTimer -= Time.deltaTime;
                if (!night && birdTimer <= 0f)
                {
                    birdTimer = Random.Range(4f, 11f);
                    Chirp();
                }
            }
        }

        public void Blip(float freq, float dur, float vol)
        {
            if (one == null) return;
            one.PlayOneShot(Tone(freq, dur), vol * sfxVol);
        }

        public void Chop() { Blip(180f, 0.08f, 0.5f); }
        public void Hit() { Blip(90f, 0.09f, 0.55f); }
        public void Good() { Blip(520f, 0.12f, 0.4f); Blip(780f, 0.14f, 0.25f); }

        void Chirp()
        {
            Blip(Random.Range(900f, 1600f), 0.09f, 0.18f);
        }

        static AudioClip Tone(float freq, float dur)
        {
            int rate = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(rate * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((dur - t) / 0.04f);
                data[i] = Mathf.Sin(t * freq * Mathf.PI * 2f) * env * 0.6f;
            }
            var clip = AudioClip.Create("t", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(float seconds, float low, float high, float amp)
        {
            int rate = 22050;
            int n = Mathf.RoundToInt(rate * seconds);
            float[] data = new float[n];
            float y = 0f;
            float alpha = Mathf.Clamp01((high - low) / 8000f);
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                y = y * (1f - alpha) + white * alpha;
                float env = 0.85f + 0.15f * Mathf.Sin(i * 0.0017f);
                data[i] = y * amp * env;
            }
            var clip = AudioClip.Create("bed", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
