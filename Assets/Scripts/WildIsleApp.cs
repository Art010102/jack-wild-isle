using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WildIsle
{
    public enum PlayMode
    {
        Boot,
        Menu,
        Play,
        Dead,
        Ending
    }

    [DefaultExecutionOrder(-50)]
    public class WildIsleApp : MonoBehaviour
    {
        public static WildIsleApp I { get; private set; }

        public PlayMode Mode = PlayMode.Boot;
        public ModelBank Models;
        public IsleWorld World;
        public Survivor Player;
        public Wildlife Wildlife;
        public CraftBuild Craft;
        public GameUi Ui;
        public ClockWeather Clock;
        public Ambience Audio;
        public PlayCloud Cloud;
        public Light Sun;
        public int Quality = 1;
        public int Story;
        public Camera View;

        float saveTimer = 20f;
        bool bootStarted;

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            Loc.Boot();
            Quality = PlayerPrefs.GetInt("wild_q", 1);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            View = Camera.main;
            if (View == null)
            {
                var camGo = new GameObject("Main Camera");
                View = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }
            View.nearClipPlane = 0.08f;
            View.farClipPlane = 420f;
            View.fieldOfView = 58f;
            View.clearFlags = CameraClearFlags.Skybox;
            var extra = View.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true;
            extra.renderShadows = true;
            extra.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            Sun = null;
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { Sun = lights[i]; break; }
            }
            if (Sun == null)
            {
                var lgo = new GameObject("Sun");
                Sun = lgo.AddComponent<Light>();
                Sun.type = LightType.Directional;
            }
            Sun.shadows = LightShadows.Soft;
            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.None;
            Clock = new ClockWeather();
            Clock.Sun = Sun;
            Clock.Moon = moon;
            Clock.Sky = Mats.Sky();
            if (Clock.Sky != null) RenderSettings.skybox = Clock.Sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Post();
        }

        void Post()
        {
            var go = new GameObject("Post");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.38f);
            bloom.scatter.Override(0.72f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.18f);
            color.contrast.Override(12f);
            color.saturation.Override(10f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));
            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var vig = profile.Add<Vignette>();
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.4f);
            var wb = profile.Add<WhiteBalance>();
            wb.temperature.Override(8f);
        }

        async void Start()
        {
            if (bootStarted) return;
            bootStarted = true;
            Models = new ModelBank();
            Audio = gameObject.AddComponent<Ambience>();
            Audio.Boot();
            Cloud = gameObject.AddComponent<PlayCloud>();
            var worldGo = new GameObject("World");
            World = worldGo.AddComponent<IsleWorld>();
            var wildGo = new GameObject("Wildlife");
            Wildlife = wildGo.AddComponent<Wildlife>();
            var craftGo = new GameObject("Craft");
            Craft = craftGo.AddComponent<CraftBuild>();
            Craft.Boot();
            var uiGo = new GameObject("UI");
            Ui = uiGo.AddComponent<GameUi>();
            var playerGo = new GameObject("Jack");
            Player = playerGo.AddComponent<Survivor>();
            try
            {
                await Models.LoadAll();
                World.Rebuild(null);
                Player.Boot(View);
                Player.ResetNew(World.BeachPoint);
                Wildlife.SpawnInitial();
                Cloud.Boot();
                Ui.Boot();
                Mode = PlayMode.Menu;
                Ui.ShowMenu();
                World.ApplyQuality(Quality);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Wild Isle boot failed: " + e);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Clock != null) Clock.Tick(dt, Mode == PlayMode.Play);
            if (Audio != null && Clock != null) Audio.Tick(Clock.Rain, Clock.IsNight);
            if (Mode == PlayMode.Boot) return;
            if (Mode == PlayMode.Menu)
            {
                if (Player != null) Player.OrbitMenu(dt);
                return;
            }
            if (Craft != null) Craft.Tick(dt, Mode == PlayMode.Play);
            if (Wildlife != null) Wildlife.Tick(dt, Mode == PlayMode.Play);
            if (Ui != null) Ui.Tick();
            if (Mode != PlayMode.Play || Player == null) return;
            Player.Tick(dt);
            Keys();
            if (Clock.Day >= 2 && (Story & 4) == 0) GrantStory(4);
            saveTimer -= dt;
            if (saveTimer <= 0f)
            {
                saveTimer = 30f;
                SaveAll(true);
            }
        }

        void Keys()
        {
            if (Ui != null && Input.GetKeyDown(KeyCode.E)) Ui.TryInteract();
            if (Input.GetKeyDown(KeyCode.F)) Craft.TryFish();
            if (Input.GetKeyDown(KeyCode.C) && Craft.NearFire(Player.transform.position, 4.2f))
            {
                var fire = Craft.Nearest(Player.transform.position, 4.2f);
                if (fire != null && fire.kind == "fire") fire.Interact(Player);
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Ui != null) Ui.TogglePause();
            }
            if (Input.GetKeyDown(KeyCode.R)) Craft.RotateGhost();
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Craft.ConfirmGhost();
            if (Craft.Fishing && Input.GetKeyDown(KeyCode.Space)) Craft.FishTap();
        }

        void OnGUI()
        {
            if (Mode != PlayMode.Boot) return;
            int loaded = Models != null ? Models.Loaded : 0;
            int total = Models != null ? Models.Total : 44;
            string last = Models != null ? Models.Last : "";
            GUI.color = new Color(0.95f, 0.93f, 0.86f);
            GUI.Label(new Rect(48, 48, 900, 40), "JACK: WILD ISLE");
            GUI.Label(new Rect(48, 88, 900, 30), Loc.T("loading") + "   " + loaded + " / " + total + "   " + last);
        }

        public bool StoryHas(int bit) { return (Story & bit) != 0; }

        public void GrantStory(int bit)
        {
            if ((Story & bit) != 0) return;
            Story |= bit;
            string key = bit == 1 ? "j1" : bit == 8 ? "j2" : bit == 4 ? "j3" : bit == 16 ? "j4" : bit == 32 ? "j5" : bit == 128 ? "j6" : "";
            if (!string.IsNullOrEmpty(key) && Ui != null) Ui.Toast(Loc.T(key));
            if (Audio != null) Audio.Good();
        }

        public void OnStoryInteract(StoryPoint point, Survivor player)
        {
            if (point.kind == "spring")
            {
                player.Heal(0f, 0f, 28f);
                Craft.Bag.Add("water", 1);
                Ui.Toast(Loc.Item("water"));
                Audio.Blip(620f, 0.1f, 0.3f);
            }
            else if (point.kind == "note")
            {
                GrantStory(8);
                World.Forget("note_grove");
                Craft.Bag.Add("bandage", 1);
                Destroy(point.gameObject);
            }
            else if (point.kind == "shrine")
            {
                if (Craft.Bag.Count("cooked_fish") <= 0)
                {
                    Ui.Toast(Loc.T("need") + ": " + Loc.Item("cooked_fish"));
                    return;
                }
                Craft.Bag.Add("cooked_fish", -1);
                GrantStory(16);
                Audio.Good();
            }
            else if (point.kind == "radio")
            {
                Craft.Bag.Add("radio", 1);
                GrantStory(32);
                World.Forget("radio_east");
                Destroy(point.gameObject);
            }
            else if (point.kind == "chest_north")
            {
                Craft.Bag.Add("bandage", 2);
                Craft.Bag.Add("flint", 2);
                Craft.Bag.Add("fiber", 4);
                World.Forget("chest_north");
                Ui.Toast(Loc.T("chest_prompt"));
                Destroy(point.gameObject);
            }
        }

        public void OnKill(Creature creature)
        {
            if (creature.dropN > 0 && !string.IsNullOrEmpty(creature.drop))
            {
                Craft.Bag.Add(creature.drop, creature.dropN);
                Ui.Toast("+ " + Loc.Item(creature.drop));
            }
            Audio.Hit();
        }

        public void NewGame()
        {
            Story = 0;
            Craft.ClearWorld();
            Craft.NewBag();
            Wildlife.Clear();
            World.Rebuild(null);
            Wildlife.SpawnInitial();
            Player.gameObject.SetActive(true);
            Player.ResetNew(World.BeachPoint);
            Player.Dress();
            Clock.ResetMorning();
            GrantStory(1);
            Mode = PlayMode.Play;
            Ui.ShowPlay();
            saveTimer = 20f;
        }

        public void Continue()
        {
            SaveData data = SaveGame.Read();
            if (data == null)
            {
                Ui.Toast(Loc.T("nosave"));
                return;
            }
            Story = data.story;
            Quality = data.quality;
            Craft.ClearWorld();
            Craft.NewBag();
            Wildlife.Clear();
            World.Rebuild(data);
            Craft.Bag.Unpack(data.inv);
            Craft.Restore(data.buildings);
            Wildlife.SpawnInitial();
            Player.gameObject.SetActive(true);
            Player.ResetNew(World.BeachPoint);
            Player.ApplySave(data);
            Player.Dress();
            Clock.Apply(data);
            Mode = PlayMode.Play;
            Ui.ShowPlay();
        }

        public void ToMenu()
        {
            if (Mode == PlayMode.Play) SaveAll(true);
            Mode = PlayMode.Menu;
            Ui.ShowMenu();
        }

        public void Die()
        {
            if (Mode != PlayMode.Play) return;
            Mode = PlayMode.Dead;
            Ui.ShowDead();
        }

        public void Respawn()
        {
            Vector3 pos = World.BeachPoint;
            var tent = Craft.Nearest(Player.transform.position, 500f);
            for (int i = 0; i < Craft.Placed.Count; i++)
            {
                if (Craft.Placed[i] != null && Craft.Placed[i].kind == "tent")
                {
                    pos = Craft.Placed[i].transform.position + Vector3.up * 0.2f;
                    break;
                }
            }
            Player.Health = 62f;
            Player.Hunger = 48f;
            Player.Thirst = 48f;
            Player.Warmth = 60f;
            Player.Aboard = false;
            Player.Boat = null;
            if (Player.Body != null) Player.Body.enabled = false;
            Player.transform.position = pos;
            if (Player.Body != null) Player.Body.enabled = true;
            Mode = PlayMode.Play;
            Ui.ShowPlay();
        }

        public void Ending()
        {
            Mode = PlayMode.Ending;
            SaveAll(true);
            Ui.ShowEnding();
        }

        public void SaveAll(bool cloud)
        {
            if (Player == null || World == null || Craft == null || Clock == null) return;
            var data = new SaveData();
            Player.Fill(data);
            data.time01 = Clock.Time01;
            data.day = Clock.Day;
            data.story = Story;
            data.inv = Craft.Bag.Pack();
            data.removed = World.PackRemoved();
            data.buildings = Craft.PackBuildings();
            data.quality = Quality;
            SaveGame.Write(data);
            if (cloud && Cloud != null) Cloud.Upload(SaveGame.ReadJson());
        }
    }
}
