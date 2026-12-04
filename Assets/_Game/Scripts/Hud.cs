using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SmashyDawn
{
    // uGUI HUD built in code: health/XP top-left, dawn timer top-right, combo, off-screen arrows,
    // floating stick, start / level-up / end screens.
    public class Hud : MonoBehaviour
    {
        Font font;
        Sprite white, circle, arrowSprite;
        RectTransform root;

        Image hpFill, xpFill;
        Text lvText, hpText, timerText, moneyText, killsText, comboText;
        GameObject startPanel, levelPanel, endPanel;
        readonly List<(Button btn, Text title, Text desc, Text tag)> cards = new();
        Text endTitle, endStats, reviveLabel;
        Button reviveBtn;
        Image leftPad, rightPad;
        readonly List<RectTransform> arrows = new();
        float comboFlash;

        void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            white = MakeSprite(false);
            circle = MakeSprite(true);
            arrowSprite = MakeArrow();
            Build();
            var gm = GameManager.I;
            gm.StateChanged += OnState;
            gm.ComboHit += c => { comboFlash = 1f; };
            OnState(gm.State);
        }

        void OnDestroy()
        {
            if (GameManager.I) GameManager.I.StateChanged -= OnState;
        }

        // ---------- build ----------
        void Build()
        {
            var cgo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)cgo.transform;

            // arrows + stick under everything else
            for (int i = 0; i < 10; i++)
            {
                var a = Img(root, arrowSprite, Palette.Taillight, new Vector2(46, 46));
                a.raycastTarget = false;
                a.gameObject.SetActive(false);
                arrows.Add(a.rectTransform);
            }
            // left / right touch-zone hints, bottom corners
            leftPad = Img(root, arrowSprite, Color.white, new Vector2(110, 110));
            leftPad.rectTransform.anchorMin = leftPad.rectTransform.anchorMax = new Vector2(0f, 0f);
            leftPad.rectTransform.anchoredPosition = new Vector2(140, 170);
            leftPad.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            rightPad = Img(root, arrowSprite, Color.white, new Vector2(110, 110));
            rightPad.rectTransform.anchorMin = rightPad.rectTransform.anchorMax = new Vector2(1f, 0f);
            rightPad.rectTransform.anchoredPosition = new Vector2(-140, 170);
            rightPad.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            leftPad.raycastTarget = rightPad.raycastTarget = false;

            // top-left: HP + XP
            var tl = Box(root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -50), new Vector2(480, 120), Color.clear);
            hpFill = Bar(tl, new Vector2(0, 0), new Vector2(480, 36), Palette.Hp, out hpText);
            xpFill = Bar(tl, new Vector2(0, -50), new Vector2(480, 22), Palette.Xp, out _);
            lvText = Label(tl, "LV 1", 30, TextAnchor.UpperLeft, new Vector2(0, -80), new Vector2(480, 40));

            // top-right: timer, money, kills
            var tr = Box(root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(420, 200), Color.clear);
            ((RectTransform)tr).pivot = new Vector2(1, 1);
            timerText = Label(tr, "10:00", 72, TextAnchor.UpperRight, new Vector2(0, 0), new Vector2(420, 80));
            var dawn = Label(tr, "UNTIL DAWN", 24, TextAnchor.UpperRight, new Vector2(0, -78), new Vector2(420, 30));
            dawn.color = Palette.UiDim;
            moneyText = Label(tr, "$0", 36, TextAnchor.UpperRight, new Vector2(0, -112), new Vector2(420, 44));
            moneyText.color = Palette.Scrap;
            killsText = Label(tr, "0 wrecked", 28, TextAnchor.UpperRight, new Vector2(0, -156), new Vector2(420, 36));

            comboText = Label(root, "", 64, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 90));
            Anchor(comboText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -300));
            comboText.color = Palette.Spark;

            // start
            startPanel = Panel(root, Palette.UiPanel).gameObject;
            var t1 = Label(startPanel.transform, "SMASHY DAWN", 110, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 160));
            Anchor(t1.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero);
            t1.color = Palette.Player;
            var t2 = Label(startPanel.transform, "Your car never stops.\nHold LEFT or RIGHT side of the screen to turn.\nMake them crash into each other. Survive until dawn.", 40,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 220));
            Anchor(t2.rectTransform, new Vector2(0.5f, 0.47f), Vector2.zero);
            var t3 = Label(startPanel.transform, "TAP TO DRIVE", 48, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 80));
            Anchor(t3.rectTransform, new Vector2(0.5f, 0.3f), Vector2.zero);
            t3.color = Palette.Spark;
            var t4 = Label(startPanel.transform, "", 30, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 50));
            Anchor(t4.rectTransform, new Vector2(0.5f, 0.22f), Vector2.zero);
            t4.color = Palette.UiDim;
            t4.text = "Bank: $" + GameManager.I.Bank + "   ·   A / D or arrow keys on desktop";

            // level up
            levelPanel = Panel(root, Palette.UiPanel).gameObject;
            var lt = Label(levelPanel.transform, "LEVEL UP", 90, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 120));
            Anchor(lt.rectTransform, new Vector2(0.5f, 0.8f), Vector2.zero);
            lt.color = Palette.Scrap;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = Button(levelPanel.transform, new Vector2(880, 250), Palette.UiCard, () => GameManager.I.ChooseUpgrade(idx));
                Anchor((RectTransform)btn.transform, new Vector2(0.5f, 0.6f), new Vector2(0, -i * 290));
                var title = Label(btn.transform, "", 52, TextAnchor.UpperLeft, new Vector2(40, -30), new Vector2(700, 70), true);
                var tag = Label(btn.transform, "", 30, TextAnchor.UpperRight, new Vector2(-40, -40), new Vector2(200, 40), true);
                ((RectTransform)tag.transform).anchorMin = ((RectTransform)tag.transform).anchorMax = ((RectTransform)tag.transform).pivot = new Vector2(1, 1);
                tag.color = Palette.Scrap;
                var desc = Label(btn.transform, "", 36, TextAnchor.UpperLeft, new Vector2(40, -110), new Vector2(800, 120), true);
                desc.color = Palette.UiDim;
                cards.Add((btn, title, desc, tag));
            }

            // end
            endPanel = Panel(root, Palette.UiPanel).gameObject;
            endTitle = Label(endPanel.transform, "", 96, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 140));
            Anchor(endTitle.rectTransform, new Vector2(0.5f, 0.78f), Vector2.zero);
            endStats = Label(endPanel.transform, "", 36, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 460));
            Anchor(endStats.rectTransform, new Vector2(0.5f, 0.56f), Vector2.zero);
            var again = Button(endPanel.transform, new Vector2(620, 140), Palette.Player, () => GameManager.I.Restart());
            Anchor((RectTransform)again.transform, new Vector2(0.5f, 0.28f), Vector2.zero);
            var al = Label(again.transform, "DRIVE AGAIN", 52, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(620, 140));
            al.color = Palette.Asphalt;
            reviveBtn = Button(endPanel.transform, new Vector2(620, 110), Palette.UiCard, () => GameManager.I.Revive());
            Anchor((RectTransform)reviveBtn.transform, new Vector2(0.5f, 0.17f), Vector2.zero);
            reviveLabel = Label(reviveBtn.transform, "", 38, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(620, 110));
        }

        // ---------- state ----------
        void OnState(RunState s)
        {
            var gm = GameManager.I;
            startPanel.SetActive(s == RunState.Ready);
            levelPanel.SetActive(s == RunState.LevelUp);
            endPanel.SetActive(s == RunState.Won || s == RunState.Lost);

            if (s == RunState.LevelUp)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    bool on = i < gm.Offer.Count;
                    cards[i].btn.gameObject.SetActive(on);
                    if (!on) continue;
                    var u = gm.Offer[i];
                    cards[i].title.text = u.title;
                    cards[i].desc.text = u.desc;
                    cards[i].tag.text = Upgrades.LevelLabel(gm.Player, u);
                }
            }
            if (s == RunState.Won || s == RunState.Lost)
            {
                bool won = s == RunState.Won;
                endTitle.text = won ? "DAWN BROKE" : "WRECKED";
                endTitle.color = won ? Palette.DawnSky : Palette.Hp;
                endStats.text =
                    $"Survived  {Clock(gm.RunTime)}\n" +
                    $"Wrecked  {gm.Kills}   ·   Crash kills  {gm.CrashKills}\n" +
                    $"Best combo  x{gm.BestCombo}   ·   Level  {gm.Level}\n\n" +
                    (won ? $"Kills ${Mathf.RoundToInt(gm.KillMoney)} + dawn bounty ${gm.completionBounty}\nPAYOUT  ${gm.Payout}"
                         : $"Died before dawn: no payout\n(kill money this run was ${Mathf.RoundToInt(gm.KillMoney)})") +
                    $"\n\nBank  ${gm.Bank}";
                reviveBtn.gameObject.SetActive(!won);
                reviveBtn.interactable = gm.CanRevive;
                reviveLabel.text = $"REVIVE  ${gm.ReviveCost}";
                reviveLabel.color = gm.CanRevive ? Palette.UiText : Palette.UiDim;
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            var p = gm.Player;
            if (!p) return;

            if (gm.State == RunState.Ready && PressedThisFrame()) gm.StartRun();
            if ((gm.State == RunState.Won || gm.State == RunState.Lost) && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) gm.Restart();

            hpFill.fillAmount = p.hp / p.maxHp;
            hpText.text = $"{Mathf.CeilToInt(p.hp)} / {Mathf.CeilToInt(p.maxHp)}";
            xpFill.fillAmount = gm.Xp / gm.XpToNext;
            lvText.text = "LV " + gm.Level;
            timerText.text = Clock(Mathf.Max(0f, gm.dawnTime - gm.RunTime));
            moneyText.text = "$" + Mathf.RoundToInt(gm.KillMoney);
            killsText.text = gm.Kills + " wrecked";

            if (gm.Combo >= 2 && gm.ComboTimer > 0f && (gm.State == RunState.Running || gm.State == RunState.LevelUp))
            {
                comboText.text = gm.Combo % 4 == 0 ? $"TAKEDOWN x{gm.Combo}!" : $"CRASH COMBO x{gm.Combo}";
                comboFlash = Mathf.MoveTowards(comboFlash, 0f, Time.unscaledDeltaTime * 3f);
                comboText.rectTransform.localScale = Vector3.one * (1f + comboFlash * 0.35f);
                var c = comboText.color; c.a = Mathf.Clamp01(gm.ComboTimer / 0.6f); comboText.color = c;
            }
            else comboText.text = "";

            bool live = gm.State == RunState.Running;
            leftPad.gameObject.SetActive(live);
            rightPad.gameObject.SetActive(live);
            leftPad.color = new Color(1, 1, 1, p.HoldLeft ? 0.6f : 0.12f);
            rightPad.color = new Color(1, 1, 1, p.HoldRight ? 0.6f : 0.12f);
            leftPad.rectTransform.localScale = Vector3.one * (p.HoldLeft ? 1.15f : 1f);
            rightPad.rectTransform.localScale = Vector3.one * (p.HoldRight ? 1.15f : 1f);
            UpdateArrows(gm);
        }

        void UpdateArrows(GameManager gm)
        {
            int used = 0;
            var cam = gm.cam;
            if (cam && gm.State == RunState.Running)
            {
                float s = root.rect.height / Screen.height;
                Vector2 size = new Vector2(Screen.width, Screen.height);
                Vector2 c = size * 0.5f;
                var playerPos = gm.Player.transform.position;
                // nearest off-screen enemies first
                var list = EnemyCar.Alive;
                for (int i = 0; i < list.Count && used < arrows.Count; i++)
                {
                    var e = list[i];
                    if ((e.transform.position - playerPos).sqrMagnitude > 110f * 110f) continue;
                    Vector3 sp = cam.WorldToScreenPoint(e.transform.position);
                    if (sp.z > 0 && sp.x > 0 && sp.x < size.x && sp.y > 0 && sp.y < size.y) continue;
                    Vector2 d = (Vector2)sp - c;
                    if (sp.z < 0) d = -d;
                    float k = Mathf.Min((c.x - 40f) / Mathf.Max(Mathf.Abs(d.x), 0.01f), (c.y - 40f) / Mathf.Max(Mathf.Abs(d.y), 0.01f));
                    Vector2 edge = c + d * k;
                    var a = arrows[used++];
                    a.gameObject.SetActive(true);
                    a.anchorMin = a.anchorMax = Vector2.zero;
                    a.anchoredPosition = edge * s;
                    a.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                }
            }
            for (int i = used; i < arrows.Count; i++) arrows[i].gameObject.SetActive(false);
        }

        static bool PressedThisFrame()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            var kb = Keyboard.current;
            return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                                  kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
        }

        static string Clock(float s)
        {
            int t = Mathf.CeilToInt(s);
            return $"{t / 60}:{t % 60:00}";
        }

        // ---------- helpers ----------
        static Sprite MakeSprite(bool round)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = 1f;
                if (round)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    a = Mathf.Clamp01(n / 2f - d);
                }
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeArrow()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float half = (1f - y / (float)n) * n * 0.5f; // triangle pointing up
                bool inside = Mathf.Abs(x + 0.5f - n / 2f) < half;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(inside ? 255 : 0));
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        Image Img(Transform parent, Sprite s, Color c, Vector2 size)
        {
            var go = new GameObject("Img", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c;
            img.rectTransform.sizeDelta = size;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            return img;
        }

        Transform Box(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject("Box", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        RectTransform Panel(Transform parent, Color c)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.sprite = white; img.color = c;
            return rt;
        }

        Image Bar(Transform parent, Vector2 pos, Vector2 size, Color fill, out Text label)
        {
            var bg = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(parent, false);
            var rt = (RectTransform)bg.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var bi = bg.GetComponent<Image>(); bi.sprite = white; bi.color = Palette.UiBarBg;
            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(bg.transform, false);
            var frt = (RectTransform)f.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(3, 3); frt.offsetMax = new Vector2(-3, -3);
            var fi = f.GetComponent<Image>(); fi.sprite = white; fi.color = fill;
            fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal;
            label = Label(bg.transform, "", (int)(size.y * 0.7f), TextAnchor.MiddleCenter, Vector2.zero, size, true);
            ((RectTransform)label.transform).anchorMin = ((RectTransform)label.transform).anchorMax = ((RectTransform)label.transform).pivot = new Vector2(0.5f, 0.5f);
            return fi;
        }

        Text Label(Transform parent, string text, int size, TextAnchor align, Vector2 pos, Vector2 box, bool topLeft = true)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = align; t.text = text; t.color = Palette.UiText;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            go.GetComponent<Shadow>().effectDistance = new Vector2(2, -3);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            return t;
        }

        Button Button(Transform parent, Vector2 size, Color c, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.sprite = white; img.color = c;
            ((RectTransform)go.transform).sizeDelta = size;
            var b = go.GetComponent<Button>();
            b.onClick.AddListener(onClick);
            return b;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 offset)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
        }
    }
}
