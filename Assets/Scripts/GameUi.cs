using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WildIsle
{
    public class GameUi : MonoBehaviour
    {
        public Vector2 Move;
        public bool JumpHeld;
        bool attackPulse;
        bool jumpPulse;
        Font font;
        Sprite panelSprite;
        Sprite knobSprite;
        Canvas canvas;
        GameObject menu;
        GameObject hud;
        GameObject bagPanel;
        GameObject buildPanel;
        GameObject journalPanel;
        GameObject pausePanel;
        GameObject settingsPanel;
        GameObject creditsPanel;
        GameObject deadPanel;
        GameObject endPanel;
        GameObject fishPanel;
        GameObject chestPanel;
        Image fishMark;
        Text toast;
        float toastT;
        Text clockText;
        Image[] bars;
        Text prompt;
        Text googleLabel;
        Structure openChest;
        bool bagOpen, buildOpen, journalOpen, pauseOpen, settingsOpen, creditsOpen;

        public bool BlocksWorld
        {
            get
            {
                return bagOpen || buildOpen || journalOpen || pauseOpen || settingsOpen || creditsOpen
                    || openChest != null || WildIsleApp.I.Mode != PlayMode.Play || WildIsleApp.I.Craft.Fishing;
            }
        }

        public void Boot()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            panelSprite = Round(64, 64, 18, Color.white);
            knobSprite = Round(48, 48, 24, Color.white);
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
            var canvasGo = new GameObject("Canvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            BuildMenu();
            BuildHud();
            BuildBag();
            BuildBuild();
            BuildJournal();
            BuildPause();
            BuildSettings();
            BuildCredits();
            BuildDead();
            BuildEnd();
            BuildFish();
            BuildChest();
            var toastGo = Label(canvas.transform, "", 28, TextAnchor.MiddleCenter, Palette.Foam);
            var tr = toastGo.rectTransform;
            tr.anchorMin = new Vector2(0.5f, 0.62f);
            tr.anchorMax = new Vector2(0.5f, 0.62f);
            tr.sizeDelta = new Vector2(900, 80);
            toast = toastGo;
            ShowMenu();
        }

        public void ShowMenu()
        {
            Set(menu, true);
            Set(hud, false);
            ClosePanels();
            Set(deadPanel, false);
            Set(endPanel, false);
            if (googleLabel != null)
            {
                string who = WildIsleApp.I.Cloud != null && WildIsleApp.I.Cloud.SignedIn
                    ? WildIsleApp.I.Cloud.DisplayName
                    : Loc.T("local");
                googleLabel.text = Loc.T("google") + " · " + who;
            }
        }

        public void ShowPlay()
        {
            Set(menu, false);
            Set(hud, true);
            ClosePanels();
            Set(deadPanel, false);
            Set(endPanel, false);
        }

        public void ShowDead()
        {
            Set(hud, false);
            Set(deadPanel, true);
        }

        public void ShowEnding()
        {
            Set(hud, false);
            Set(endPanel, true);
        }

        public void Toast(string msg)
        {
            if (toast == null) return;
            toast.text = msg;
            toastT = 2.6f;
        }

        public bool ConsumeAttack()
        {
            bool mouse = Input.GetMouseButtonDown(0) && !PointerOver() && !BlocksWorld;
            bool b = attackPulse;
            attackPulse = false;
            return (mouse || b) && !BlocksWorld;
        }

        public bool ConsumeJump()
        {
            bool b = jumpPulse;
            jumpPulse = false;
            return b && !BlocksWorld;
        }

        public bool OverWidget(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(fingerId);
        }

        public void OpenChest(Structure s)
        {
            openChest = s;
            Set(chestPanel, true);
            bagOpen = false;
            Set(bagPanel, false);
            RefreshChest();
        }

        public void Tick()
        {
            if (toast != null)
            {
                toastT -= Time.deltaTime;
                var c = toast.color;
                c.a = toastT > 0f ? 1f : 0f;
                toast.color = c;
            }
            if (WildIsleApp.I.Mode == PlayMode.Play && clockText != null)
                clockText.text = WildIsleApp.I.Clock.ClockLabel();
            if (WildIsleApp.I.Mode == PlayMode.Play && bars != null && WildIsleApp.I.Player != null)
            {
                var p = WildIsleApp.I.Player;
                SetBar(0, p.Health / 100f);
                SetBar(1, p.Hunger / 100f);
                SetBar(2, p.Thirst / 100f);
                SetBar(3, p.Stamina / 100f);
                SetBar(4, p.Warmth / 100f);
            }
            if (prompt != null && WildIsleApp.I.Mode == PlayMode.Play && WildIsleApp.I.Player != null)
                prompt.text = CurrentPrompt();
            if (WildIsleApp.I.Craft.Fishing)
            {
                Set(fishPanel, true);
                if (fishMark != null)
                {
                    var rt = fishMark.rectTransform;
                    rt.anchorMin = new Vector2(WildIsleApp.I.Craft.FishPhase(), 0.5f);
                    rt.anchorMax = new Vector2(WildIsleApp.I.Craft.FishPhase(), 0.5f);
                }
            }
            else Set(fishPanel, false);
        }

        void SetBar(int i, float v)
        {
            if (bars == null || i >= bars.Length || bars[i] == null) return;
            bars[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
        }

        string CurrentPrompt()
        {
            var player = WildIsleApp.I.Player;
            if (player.Aboard) return Loc.T("leave_boat") + "  [E]";
            IInteractable best = null;
            float bestD = 2.8f;
            var structures = WildIsleApp.I.Craft.Placed;
            for (int i = 0; i < structures.Count; i++)
            {
                if (structures[i] == null) continue;
                float d = Vector3.Distance(player.transform.position, structures[i].Position);
                if (d < bestD) { bestD = d; best = structures[i]; }
            }
            var points = WildIsleApp.I.World.Root.GetComponentsInChildren<StoryPoint>();
            for (int i = 0; i < points.Length; i++)
            {
                float d = Vector3.Distance(player.transform.position, points[i].Position);
                if (d < bestD) { bestD = d; best = points[i]; }
            }
            if (best == null) return "";
            return best.Prompt + "  [E]";
        }

        public void TryInteract()
        {
            if (BlocksWorld && !WildIsleApp.I.Player.Aboard) return;
            var player = WildIsleApp.I.Player;
            if (player.Aboard)
            {
                var boat = WildIsleApp.I.Craft.Nearest(player.transform.position, 4f);
                if (boat != null) boat.Interact(player);
                return;
            }
            IInteractable best = null;
            float bestD = 2.8f;
            var structures = WildIsleApp.I.Craft.Placed;
            for (int i = 0; i < structures.Count; i++)
            {
                if (structures[i] == null) continue;
                float d = Vector3.Distance(player.transform.position, structures[i].Position);
                if (d < bestD) { bestD = d; best = structures[i]; }
            }
            var points = WildIsleApp.I.World.Root.GetComponentsInChildren<StoryPoint>();
            for (int i = 0; i < points.Length; i++)
            {
                float d = Vector3.Distance(player.transform.position, points[i].Position);
                if (d < bestD) { bestD = d; best = points[i]; }
            }
            if (best != null) best.Interact(player);
        }

        public void TogglePause()
        {
            if (WildIsleApp.I == null || WildIsleApp.I.Mode != PlayMode.Play) return;
            if (bagOpen || buildOpen || journalOpen || settingsOpen || creditsOpen || openChest != null || WildIsleApp.I.Craft.Fishing)
            {
                if (WildIsleApp.I.Craft.Fishing) WildIsleApp.I.Craft.Fishing = false;
                ClosePanels();
                JumpHeld = false;
                return;
            }
            pauseOpen = !pauseOpen;
            Set(pausePanel, pauseOpen);
        }

        void ClosePanels()
        {
            bagOpen = buildOpen = journalOpen = pauseOpen = settingsOpen = creditsOpen = false;
            openChest = null;
            Set(bagPanel, false);
            Set(buildPanel, false);
            Set(journalPanel, false);
            Set(pausePanel, false);
            Set(settingsPanel, false);
            Set(creditsPanel, false);
            Set(chestPanel, false);
            Set(fishPanel, false);
        }

        void BuildMenu()
        {
            menu = Full(canvas.transform, new Color(0.02f, 0.05f, 0.06f, 0.62f));
            var card = NewPanel(menu.transform, "card", new Color(0.05f, 0.11f, 0.1f, 0.94f));
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.48f);
            crt.sizeDelta = new Vector2(680, 820);
            var title = Label(card.transform, Loc.T("title"), 68, TextAnchor.MiddleCenter, Palette.Foam);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(600, 90));
            var sub = Label(card.transform, Loc.T("sub"), 26, TextAnchor.MiddleCenter, Palette.Amber);
            Anchor(sub.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(560, 40));
            float y = 0.64f;
            MenuButton(card.transform, Loc.T("new"), y, () => WildIsleApp.I.NewGame()); y -= 0.1f;
            MenuButton(card.transform, Loc.T("continue"), y, () => WildIsleApp.I.Continue()); y -= 0.1f;
            googleLabel = MenuButton(card.transform, Loc.T("google"), y, () => WildIsleApp.I.Cloud.SignIn()); y -= 0.1f;
            MenuButton(card.transform, Loc.T("settings"), y, () => { Set(settingsPanel, true); settingsOpen = true; }); y -= 0.1f;
            MenuButton(card.transform, Loc.T("credits"), y, () => { Set(creditsPanel, true); creditsOpen = true; });
            var ver = Label(menu.transform, "v1.0.0", 18, TextAnchor.MiddleCenter, new Color(0.95f, 0.93f, 0.86f, 0.55f));
            Anchor(ver.rectTransform, new Vector2(0.5f, 0.04f), new Vector2(400, 28));
        }

        Text MenuButton(Transform parent, string text, float y, UnityEngine.Events.UnityAction act)
        {
            var b = Button(parent, text, act, 460, 68);
            Anchor(b.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(500, 72));
            return b.GetComponentInChildren<Text>();
        }

        void BuildHud()
        {
            hud = NewPanel(canvas.transform, "hud", new Color(0, 0, 0, 0));
            Stretch(hud.GetComponent<RectTransform>());
            var card = NewPanel(hud.transform, "vitals", new Color(0.04f, 0.09f, 0.08f, 0.72f));
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.018f, 0.96f);
            crt.pivot = new Vector2(0f, 1f);
            crt.sizeDelta = new Vector2(380, 214);
            bars = new Image[5];
            string[] names = { "health", "hunger", "thirst", "stamina", "warmth" };
            Color[] cols = { Palette.Clay, Palette.Amber, new Color(0.32f, 0.70f, 0.78f), new Color(0.86f, 0.84f, 0.7f), new Color(0.86f, 0.42f, 0.24f) };
            for (int i = 0; i < 5; i++)
            {
                var row = NewPanel(card.transform, names[i], new Color(1f, 1f, 1f, 0.06f));
                var rt = row.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.06f, 0.86f - i * 0.18f);
                rt.anchorMax = new Vector2(0.94f, 0.98f - i * 0.18f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var fill = NewPanel(row.transform, "fill", cols[i]);
                var fr = fill.GetComponent<RectTransform>();
                fr.anchorMin = Vector2.zero;
                fr.anchorMax = Vector2.one;
                fr.offsetMin = Vector2.zero;
                fr.offsetMax = Vector2.zero;
                bars[i] = fill.GetComponent<Image>();
                var lab = Label(row.transform, Loc.T(names[i]), 15, TextAnchor.MiddleLeft, Palette.Ink);
                Stretch(lab.rectTransform);
                lab.rectTransform.offsetMin = new Vector2(10, 0);
                lab.fontStyle = FontStyle.Bold;
            }
            var clockBg = NewPanel(hud.transform, "clockbg", new Color(0.04f, 0.09f, 0.08f, 0.72f));
            Anchor(clockBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0.95f), new Vector2(280, 48));
            clockText = Label(clockBg.transform, "", 24, TextAnchor.MiddleCenter, Palette.Foam);
            Stretch(clockText.rectTransform);
            prompt = Label(hud.transform, "", 26, TextAnchor.MiddleCenter, Palette.Foam);
            Anchor(prompt.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(860, 44));
            var stick = CreateStick(hud.transform);
            var stickRt = stick.GetComponent<RectTransform>();
            stickRt.anchorMin = new Vector2(0.07f, 0.14f);
            stickRt.anchorMax = new Vector2(0.07f, 0.14f);
            stickRt.sizeDelta = new Vector2(220, 220);
            HudButton(Loc.T("attack"), 0.93f, 0.16f, () => attackPulse = true, 150, 150);
            HudButton(Loc.T("jump"), 0.84f, 0.30f, () => jumpPulse = true, 120, 76);
            HudButton("E", 0.93f, 0.30f, () => TryInteract(), 110, 76);
            HudButton("F", 0.84f, 0.16f, () => { if (WildIsleApp.I.Craft.Fishing) WildIsleApp.I.Craft.FishTap(); else WildIsleApp.I.Craft.TryFish(); }, 110, 76);
            HudButton("II", 0.74f, 0.95f, () => { pauseOpen = true; Set(pausePanel, true); }, 84, 52);
            HudButton(Loc.T("bag"), 0.81f, 0.95f, () => ToggleBag(), 120, 52);
            HudButton(Loc.T("build"), 0.89f, 0.95f, () => ToggleBuild(), 130, 52);
            HudButton(Loc.T("journal"), 0.97f, 0.95f, () => ToggleJournal(), 140, 52);
        }

        void HudButton(string text, float x, float y, UnityEngine.Events.UnityAction act, float w, float h)
        {
            var b = Button(hud.transform, text, act, w, h);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        GameObject CreateStick(Transform parent)
        {
            var go = NewPanel(parent, "stick", new Color(0.95f, 0.93f, 0.86f, 0.18f));
            var img = go.GetComponent<Image>();
            img.sprite = knobSprite;
            var stick = go.AddComponent<Stick>();
            var knob = NewPanel(go.transform, "knob", new Color(0.95f, 0.93f, 0.86f, 0.85f));
            knob.GetComponent<Image>().sprite = knobSprite;
            var krt = knob.GetComponent<RectTransform>();
            krt.sizeDelta = new Vector2(90, 90);
            stick.knob = krt;
            stick.owner = this;
            return go;
        }

        void BuildBag()
        {
            bagPanel = Modal("bag");
            var title = Label(bagPanel.transform, Loc.T("bag"), 32, TextAnchor.UpperLeft, Palette.Foam);
            Anchor(title.rectTransform, new Vector2(0.08f, 0.86f), new Vector2(400, 50));
            var close = Button(bagPanel.transform, Loc.T("close"), () => { bagOpen = false; Set(bagPanel, false); }, 200, 56);
            Anchor(close.GetComponent<RectTransform>(), new Vector2(0.82f, 0.86f), new Vector2(220, 60));
            var list = NewPanel(bagPanel.transform, "list", new Color(0, 0, 0, 0));
            Stretch(list.GetComponent<RectTransform>());
            list.GetComponent<RectTransform>().offsetMin = new Vector2(60, 80);
            list.GetComponent<RectTransform>().offsetMax = new Vector2(-60, -140);
            bagPanel.AddComponent<BagView>().root = list.transform;
        }

        void BuildBuild()
        {
            buildPanel = Modal("build");
            Label(buildPanel.transform, Loc.T("build"), 32, TextAnchor.UpperLeft, Palette.Foam);
            var close = Button(buildPanel.transform, Loc.T("close"), () => { buildOpen = false; Set(buildPanel, false); WildIsleApp.I.Craft.CancelGhost(); }, 200, 56);
            Anchor(close.GetComponent<RectTransform>(), new Vector2(0.82f, 0.88f), new Vector2(220, 60));
            var place = Button(buildPanel.transform, Loc.T("place"), () => WildIsleApp.I.Craft.ConfirmGhost(), 200, 56);
            Anchor(place.GetComponent<RectTransform>(), new Vector2(0.62f, 0.12f), new Vector2(220, 60));
            var rot = Button(buildPanel.transform, Loc.T("rotate"), () => WildIsleApp.I.Craft.RotateGhost(), 200, 56);
            Anchor(rot.GetComponent<RectTransform>(), new Vector2(0.38f, 0.12f), new Vector2(220, 60));
            float y = 0.76f;
            for (int col = 0; col < 2; col++)
            {
                for (int row = 0; row < 5; row++)
                {
                    int idx = col * 5 + row;
                    var b = Button(buildPanel.transform, "...", () => PickBuild(idx), 460, 44);
                    b.name = "bp" + idx;
                    var rt = b.GetComponent<RectTransform>();
                    rt.anchorMin = rt.anchorMax = new Vector2(col == 0 ? 0.27f : 0.73f, y - row * 0.11f);
                    rt.sizeDelta = new Vector2(520, 48);
                }
            }
            buildPanel.AddComponent<BuildView>();
        }

        void PickBuild(int index)
        {
            var list = WildIsleApp.I.Craft.Builds;
            if (index < 0 || index >= list.Count) return;
            buildOpen = false;
            Set(buildPanel, false);
            WildIsleApp.I.Craft.BeginPlace(list[index]);
        }

        void BuildJournal()
        {
            journalPanel = Modal("journal");
            var body = Label(journalPanel.transform, "", 24, TextAnchor.UpperLeft, Palette.Foam);
            Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(70, 120);
            body.rectTransform.offsetMax = new Vector2(-70, -80);
            journalPanel.AddComponent<JournalView>().body = body;
            var close = Button(journalPanel.transform, Loc.T("close"), () => { journalOpen = false; Set(journalPanel, false); }, 220, 56);
            Anchor(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0.08f), new Vector2(240, 60));
        }

        void BuildPause()
        {
            pausePanel = Modal("pause");
            Button(pausePanel.transform, Loc.T("resume"), () => { pauseOpen = false; Set(pausePanel, false); }, 360, 64);
            var a = pausePanel.GetComponentsInChildren<RectTransform>();
            var resume = pausePanel.transform.GetChild(pausePanel.transform.childCount - 1).GetComponent<RectTransform>();
            Anchor(resume, new Vector2(0.5f, 0.58f), new Vector2(400, 68));
            var menuB = Button(pausePanel.transform, Loc.T("menu"), () => WildIsleApp.I.ToMenu(), 360, 64);
            Anchor(menuB.GetComponent<RectTransform>(), new Vector2(0.5f, 0.46f), new Vector2(400, 68));
        }

        void BuildSettings()
        {
            settingsPanel = Modal("settings");
            float y = 0.7f;
            LangButton("ru", "Русский", y); y -= 0.09f;
            LangButton("en", "English", y); y -= 0.09f;
            LangButton("uk", "Українська", y); y -= 0.09f;
            LangButton("ja", "日本語", y); y -= 0.12f;
            var q = Button(settingsPanel.transform, Loc.T("quality"), () =>
            {
                WildIsleApp.I.Quality = (WildIsleApp.I.Quality + 1) % 3;
                PlayerPrefs.SetInt("wild_q", WildIsleApp.I.Quality);
                WildIsleApp.I.World.ApplyQuality(WildIsleApp.I.Quality);
                Toast(Loc.T("q" + WildIsleApp.I.Quality));
            }, 360, 60);
            Anchor(q.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(400, 64));
            var back = Button(settingsPanel.transform, Loc.T("back"), () => { settingsOpen = false; Set(settingsPanel, false); RefreshStatic(); }, 300, 56);
            Anchor(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(320, 60));
        }

        void LangButton(string code, string label, float y)
        {
            var b = Button(settingsPanel.transform, label, () => { Loc.SetLang(code); Toast(label); }, 320, 56);
            Anchor(b.GetComponent<RectTransform>(), new Vector2(0.5f, y), new Vector2(360, 60));
        }

        void BuildCredits()
        {
            creditsPanel = Modal("credits");
            var body = Label(creditsPanel.transform, Loc.T("cred_body"), 24, TextAnchor.UpperLeft, Palette.Foam);
            Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(80, 140);
            body.rectTransform.offsetMax = new Vector2(-80, -100);
            var back = Button(creditsPanel.transform, Loc.T("back"), () => { creditsOpen = false; Set(creditsPanel, false); }, 280, 56);
            Anchor(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(300, 60));
        }

        void BuildDead()
        {
            deadPanel = Modal("dead");
            var t = Label(deadPanel.transform, Loc.T("dead"), 42, TextAnchor.MiddleCenter, Palette.Foam);
            Anchor(t.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(900, 80));
            var b = Button(deadPanel.transform, Loc.T("respawn"), () => WildIsleApp.I.Respawn(), 420, 70);
            Anchor(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0.4f), new Vector2(460, 74));
            Set(deadPanel, false);
        }

        void BuildEnd()
        {
            endPanel = Modal("end");
            var t = Label(endPanel.transform, Loc.T("j6"), 28, TextAnchor.MiddleCenter, Palette.Foam);
            Anchor(t.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(1000, 160));
            var ship = Button(endPanel.transform, Loc.T("end_ship"), () => ShowEndText(true), 460, 64);
            Anchor(ship.GetComponent<RectTransform>(), new Vector2(0.5f, 0.42f), new Vector2(520, 68));
            var stay = Button(endPanel.transform, Loc.T("end_stay"), () => ShowEndText(false), 460, 64);
            Anchor(stay.GetComponent<RectTransform>(), new Vector2(0.5f, 0.30f), new Vector2(520, 68));
            var back = Button(endPanel.transform, Loc.T("menu"), () => WildIsleApp.I.ToMenu(), 300, 56);
            Anchor(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(340, 60));
            Set(endPanel, false);
        }

        void ShowEndText(bool ship)
        {
            Toast(ship ? Loc.T("end_ship_body") : Loc.T("end_stay_body"));
        }

        void BuildFish()
        {
            fishPanel = NewPanel(canvas.transform, "fish", new Color(0.05f, 0.12f, 0.12f, 0.8f));
            var rt = fishPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.25f, 0.08f);
            rt.anchorMax = new Vector2(0.75f, 0.16f);
            var zone = NewPanel(fishPanel.transform, "zone", new Color(0.88f, 0.63f, 0.29f, 0.9f));
            var zrt = zone.GetComponent<RectTransform>();
            zrt.anchorMin = new Vector2(0.42f, 0.15f);
            zrt.anchorMax = new Vector2(0.62f, 0.85f);
            var mark = NewPanel(fishPanel.transform, "mark", Palette.Foam);
            fishMark = mark.GetComponent<Image>();
            fishMark.rectTransform.sizeDelta = new Vector2(10, 48);
            var tap = Button(fishPanel.transform, Loc.T("hook"), () => WildIsleApp.I.Craft.FishTap(), 160, 48);
            Anchor(tap.GetComponent<RectTransform>(), new Vector2(0.86f, 0.5f), new Vector2(170, 52));
            Set(fishPanel, false);
        }

        void BuildChest()
        {
            chestPanel = Modal("chest");
            var body = Label(chestPanel.transform, "", 22, TextAnchor.UpperLeft, Palette.Foam);
            Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(80, 160);
            body.rectTransform.offsetMax = new Vector2(-80, -80);
            chestPanel.AddComponent<ChestView>().body = body;
            var put = Button(chestPanel.transform, "→", () => MoveChest(true), 120, 60);
            Anchor(put.GetComponent<RectTransform>(), new Vector2(0.4f, 0.12f), new Vector2(140, 64));
            var take = Button(chestPanel.transform, "←", () => MoveChest(false), 120, 60);
            Anchor(take.GetComponent<RectTransform>(), new Vector2(0.55f, 0.12f), new Vector2(140, 64));
            var close = Button(chestPanel.transform, Loc.T("close"), () => { openChest = null; Set(chestPanel, false); }, 200, 56);
            Anchor(close.GetComponent<RectTransform>(), new Vector2(0.78f, 0.12f), new Vector2(220, 60));
            Set(chestPanel, false);
        }

        string chestItem = "wood";

        void MoveChest(bool into)
        {
            if (openChest == null) return;
            if (into && WildIsleApp.I.Craft.Bag.Count(chestItem) > 0)
            {
                WildIsleApp.I.Craft.Bag.Add(chestItem, -1);
                openChest.box.Add(chestItem, 1);
            }
            else if (!into && openChest.box.Count(chestItem) > 0)
            {
                openChest.box.Add(chestItem, -1);
                WildIsleApp.I.Craft.Bag.Add(chestItem, 1);
            }
            RefreshChest();
        }

        void RefreshChest()
        {
            var view = chestPanel.GetComponent<ChestView>();
            if (view == null || openChest == null) return;
            view.body.text = Dump(WildIsleApp.I.Craft.Bag) + "\n\n" + Dump(openChest.box);
        }

        void ToggleBag()
        {
            bagOpen = !bagOpen;
            Set(bagPanel, bagOpen);
            if (bagOpen) bagPanel.GetComponent<BagView>().Rebuild();
        }

        void ToggleBuild()
        {
            buildOpen = !buildOpen;
            Set(buildPanel, buildOpen);
            if (buildOpen) buildPanel.GetComponent<BuildView>().Rebuild();
        }

        void ToggleJournal()
        {
            journalOpen = !journalOpen;
            Set(journalPanel, journalOpen);
            if (journalOpen) journalPanel.GetComponent<JournalView>().Rebuild();
        }

        public void RefreshStatic()
        {
            if (menu != null && menu.activeSelf) ShowMenu();
        }

        static string Dump(Inventory inv)
        {
            var lines = new List<string>();
            foreach (var kv in inv.Items)
                lines.Add(Loc.Item(kv.Key) + "  ×" + kv.Value);
            if (lines.Count == 0) return "—";
            return string.Join("\n", lines.ToArray());
        }

        bool PointerOver()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        GameObject Modal(string name)
        {
            var go = Full(canvas.transform, new Color(0.07f, 0.14f, 0.13f, 0.92f));
            go.name = name;
            Set(go, false);
            return go;
        }

        GameObject Full(Transform parent, Color color)
        {
            var go = NewPanel(parent, "full", color);
            Stretch(go.GetComponent<RectTransform>());
            return go;
        }

        GameObject NewPanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            return go;
        }

        Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            var tx = go.AddComponent<Text>();
            tx.font = font;
            tx.text = text;
            tx.fontSize = size;
            tx.alignment = anchor;
            tx.color = color;
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            tx.verticalOverflow = VerticalWrapMode.Overflow;
            return tx;
        }

        GameObject Button(Transform parent, string text, UnityEngine.Events.UnityAction act, float w, float h)
        {
            var go = NewPanel(parent, "btn", new Color(0.09f, 0.22f, 0.18f, 0.96f));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(act);
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 0.95f, 0.78f);
            colors.pressedColor = new Color(0.95f, 0.78f, 0.45f);
            colors.selectedColor = Color.white;
            btn.colors = colors;
            var tx = Label(go.transform, text, h > 90f ? 28 : 22, TextAnchor.MiddleCenter, Palette.Foam);
            Stretch(tx.rectTransform);
            tx.fontStyle = FontStyle.Bold;
            return go;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }

        static void Set(GameObject go, bool on)
        {
            if (go != null) go.SetActive(on);
        }

        static Sprite Round(int w, int h, int radius, Color color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = radius;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = 0f;
                    float dy = 0f;
                    if (x < r) dx = r - x;
                    else if (x > w - 1 - r) dx = x - (w - 1 - r);
                    if (y < r) dy = r - y;
                    else if (y > h - 1 - r) dy = y - (h - 1 - r);
                    float a = 1f;
                    if (dx > 0f || dy > 0f)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        a = Mathf.Clamp01(r - dist + 0.6f);
                    }
                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }

    public class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public GameUi owner;
        Vector2 origin;
        bool down;

        public void OnPointerDown(PointerEventData eventData)
        {
            down = true;
            origin = eventData.position;
            Drag(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Drag(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            down = false;
            if (owner != null) owner.Move = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        void Drag(Vector2 pos)
        {
            Vector2 delta = pos - origin;
            Vector2 clamped = Vector2.ClampMagnitude(delta, 80f);
            if (owner != null) owner.Move = clamped / 80f;
            if (knob != null) knob.anchoredPosition = clamped;
        }
    }

    public class BagView : MonoBehaviour
    {
        public Transform root;
        public void Rebuild()
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            var inv = WildIsleApp.I.Craft.Bag;
            float y = 0f;
            foreach (var kv in inv.Items)
            {
                string id = kv.Key;
                var b = Make(root, Loc.Item(id) + "  ×" + kv.Value, () =>
                {
                    WildIsleApp.I.Craft.UseItem(id);
                    Rebuild();
                });
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(420, 52);
                y -= 58f;
            }
            y = 0f;
            var recipes = WildIsleApp.I.Craft.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                Blueprint bp = recipes[i];
                var b = Make(root, Loc.Item(bp.id) + "   " + bp.CostLabel(), () =>
                {
                    WildIsleApp.I.Craft.Craft(bp);
                    Rebuild();
                });
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(640, 52);
                y -= 58f;
            }
        }

        GameObject Make(Transform parent, string text, UnityEngine.Events.UnityAction act)
        {
            var go = new GameObject("row");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.12f, 0.24f, 0.22f, 0.95f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(act);
            var tgo = new GameObject("t");
            tgo.transform.SetParent(go.transform, false);
            var tx = tgo.AddComponent<Text>();
            tx.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tx.text = text;
            tx.fontSize = 22;
            tx.alignment = TextAnchor.MiddleLeft;
            tx.color = Palette.Foam;
            var rt = tx.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12, 0);
            rt.offsetMax = new Vector2(-8, 0);
            return go;
        }
    }

    public class BuildView : MonoBehaviour
    {
        public void Rebuild()
        {
            var buttons = GetComponentsInChildren<Button>(true);
            var list = WildIsleApp.I.Craft.Builds;
            int n = 0;
            for (int i = 0; i < buttons.Length && n < list.Count; i++)
            {
                var tx = buttons[i].GetComponentInChildren<Text>();
                if (tx == null) continue;
                if (!buttons[i].name.StartsWith("bp")) continue;
                tx.text = Loc.T(list[n].kind == "fire" ? "fire_prompt" : list[n].id) ;
                if (list[n].kind != "fire") tx.text = list[n].kind + "  ·  " + list[n].CostLabel();
                else tx.text = Loc.T("fire_prompt") + "  ·  " + list[n].CostLabel();
                n++;
            }
        }
    }

    public class JournalView : MonoBehaviour
    {
        public Text body;
        public void Rebuild()
        {
            int mask = WildIsleApp.I.Story;
            var lines = new List<string>();
            if ((mask & 1) != 0) lines.Add(Loc.T("j1"));
            if ((mask & 8) != 0) lines.Add(Loc.T("j2"));
            if ((mask & 4) != 0) lines.Add(Loc.T("j3"));
            if ((mask & 16) != 0) lines.Add(Loc.T("j4"));
            if ((mask & 32) != 0) lines.Add(Loc.T("j5"));
            if ((mask & 128) != 0) lines.Add(Loc.T("j6"));
            if (lines.Count == 0) lines.Add(Loc.T("j1"));
            body.text = string.Join("\n\n", lines.ToArray());
        }
    }

    public class ChestView : MonoBehaviour
    {
        public Text body;
    }

    public static class Palette
    {
        public static readonly Color Ink = new Color(0.07f, 0.14f, 0.12f);
        public static readonly Color Foam = new Color(0.953f, 0.925f, 0.863f);
        public static readonly Color Leaf = new Color(0.24f, 0.48f, 0.29f);
        public static readonly Color Amber = new Color(0.878f, 0.627f, 0.29f);
        public static readonly Color Clay = new Color(0.769f, 0.361f, 0.282f);
    }
}
