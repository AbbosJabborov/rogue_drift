using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SmashyDawn
{
    // Drives the HUD canvas authored in the scene (Game > HUD). Layout lives in the scene; this only updates values.
    public class Hud : MonoBehaviour
    {
        public GameObject runHud;   // bars, timer and money, hidden in the garage

        [Header("Bars")]
        public Image hpFill;
        public Image xpFill;
        public Text lvText;

        [Header("Top right")]
        public Text timerText;
        public Text moneyText;
        public Text comboText;

        [Header("Screens")]
        public GameObject startPanel;
        public GameObject levelPanel;
        public GameObject endPanel;

        [Header("Garage")]
        public Text carName;
        public Text carPerk;
        public Image[] statFills;    // speed, handling, armor, weight
        public Image[] carPips;
        public Button prevCar;
        public Button nextCar;
        public Button driveButton;

        [Header("Level-up cards")]
        public Button[] cardButtons;
        public Text[] cardTitles;
        public Text[] cardDescs;
        public Text[] cardTags;
        public Image[] cardIcons;
        public Sprite[] upgradeIcons;   // named after upgrade ids

        [Header("End screen")]
        public Text endTitle;
        public Text endStats;
        public Button restartButton;
        public Button reviveButton;
        public Text reviveLabel;

        [Header("Touch hints and arrows")]
        public Image leftPad;
        public Image rightPad;
        public RectTransform[] arrows;

        RectTransform root;
        float comboFlash;
        float cardsIn;

        void Start()
        {
            root = (RectTransform)GetComponentInParent<Canvas>().transform;
            var gm = GameManager.I;
            gm.StateChanged += OnState;
            gm.ComboHit += c => comboFlash = 1f;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                int idx = i;
                cardButtons[i].onClick.AddListener(() => GameManager.I.ChooseUpgrade(idx));
            }
            prevCar.onClick.AddListener(() => SelectCar(-1));
            nextCar.onClick.AddListener(() => SelectCar(1));
            driveButton.onClick.AddListener(() => GameManager.I.StartRun());
            restartButton.onClick.AddListener(() => GameManager.I.Restart());
            reviveButton.onClick.AddListener(() => GameManager.I.Revive());
            OnState(gm.State);
        }

        void OnDestroy()
        {
            if (GameManager.I) GameManager.I.StateChanged -= OnState;
        }

        void SelectCar(int step)
        {
            GameManager.I.SelectCar(step);
            ShowCar();
        }

        void ShowCar()
        {
            var gm = GameManager.I;
            var p = gm.content.cars[gm.CarIndex];
            carName.text = p.displayName.ToUpper();
            carPerk.text = p.perk.ToUpper();
            var stars = new[] { p.speedStars, p.handlingStars, p.armorStars, p.weightStars };
            for (int i = 0; i < statFills.Length; i++) statFills[i].fillAmount = stars[i] / 5f;
            for (int i = 0; i < carPips.Length; i++) carPips[i].color = i == gm.CarIndex ? Palette.UiAccent : Palette.UiBarBg;
        }

        void OnState(RunState s)
        {
            var gm = GameManager.I;
            runHud.SetActive(s != RunState.Ready);
            if (s == RunState.Ready) ShowCar();
            startPanel.SetActive(s == RunState.Ready);
            levelPanel.SetActive(s == RunState.LevelUp);
            endPanel.SetActive(s == RunState.Won || s == RunState.Lost);

            cardsIn = 0f;
            if (s == RunState.LevelUp)
                for (int i = 0; i < cardButtons.Length; i++)
                {
                    bool on = i < gm.Offer.Count;
                    cardButtons[i].gameObject.SetActive(on);
                    if (!on) continue;
                    var u = gm.Offer[i];
                    cardTitles[i].text = u.title.ToUpper();
                    cardIcons[i].sprite = System.Array.Find(upgradeIcons, x => x.name == u.id);
                    cardDescs[i].text = u.desc;
                    cardTags[i].text = Upgrades.LevelLabel(gm.Player, u);
                }

            if (s == RunState.Won || s == RunState.Lost)
            {
                bool won = s == RunState.Won;
                endTitle.text = won ? "DAWN" : "WRECKED";
                endTitle.color = won ? Palette.DawnSky : Palette.Hp;
                endStats.text = $"{Clock(gm.RunTime)}   ·   {gm.Kills} wrecked\n" +
                                (won ? $"+${gm.Payout}" : "no payout") + $"   ·   bank ${gm.Bank}";
                reviveButton.gameObject.SetActive(!won);
                reviveButton.interactable = gm.CanRevive;
                reviveLabel.text = $"REVIVE ${gm.ReviveCost}";
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            var p = gm.Player;
            if (!p) return;

            if (gm.State == RunState.Ready) GarageKeys(gm);
            if (gm.State == RunState.LevelUp) SlideCards();
            if ((gm.State == RunState.Won || gm.State == RunState.Lost) && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) gm.Restart();

            hpFill.fillAmount = p.hp / p.maxHp;
            xpFill.fillAmount = gm.Xp / gm.XpToNext;
            lvText.text = gm.Level.ToString();
            timerText.text = Clock(Mathf.Max(0f, gm.dawnTime - gm.RunTime));
            moneyText.text = "$" + Mathf.RoundToInt(gm.KillMoney);

            bool live = gm.State == RunState.Running;
            if (gm.Combo >= 2 && gm.ComboTimer > 0f && live)
            {
                comboText.text = "x" + gm.Combo;
                comboFlash = Mathf.MoveTowards(comboFlash, 0f, Time.unscaledDeltaTime * 3f);
                comboText.rectTransform.localScale = Vector3.one * (1f + comboFlash * 0.4f);
                var c = comboText.color; c.a = Mathf.Clamp01(gm.ComboTimer / 0.6f); comboText.color = c;
            }
            else comboText.text = "";

            leftPad.gameObject.SetActive(live);
            rightPad.gameObject.SetActive(live);
            leftPad.color = new Color(1, 1, 1, p.HoldLeft ? 0.5f : 0.1f);
            rightPad.color = new Color(1, 1, 1, p.HoldRight ? 0.5f : 0.1f);
            UpdateArrows(gm, live);
        }

        void UpdateArrows(GameManager gm, bool live)
        {
            int used = 0;
            var cam = gm.cam;
            if (cam && live)
            {
                float s = root.rect.height / Screen.height;
                var size = new Vector2(Screen.width, Screen.height);
                var c = size * 0.5f;
                var playerPos = gm.Player.transform.position;
                var list = EnemyCar.Alive;
                for (int i = 0; i < list.Count && used < arrows.Length; i++)
                {
                    var e = list[i];
                    if ((e.transform.position - playerPos).sqrMagnitude > 110f * 110f) continue;
                    Vector3 sp = cam.WorldToScreenPoint(e.transform.position);
                    if (sp.z > 0 && sp.x > 0 && sp.x < size.x && sp.y > 0 && sp.y < size.y) continue;
                    Vector2 d = (Vector2)sp - c;
                    if (sp.z < 0) d = -d;
                    float k = Mathf.Min((c.x - 40f) / Mathf.Max(Mathf.Abs(d.x), 0.01f), (c.y - 40f) / Mathf.Max(Mathf.Abs(d.y), 0.01f));
                    var a = arrows[used++];
                    a.gameObject.SetActive(true);
                    a.anchoredPosition = (c + d * k) * s;
                    a.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                }
            }
            for (int i = used; i < arrows.Length; i++) arrows[i].gameObject.SetActive(false);
        }

        void GarageKeys(GameManager gm)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) SelectCar(-1);
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) SelectCar(1);
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) gm.StartRun();
        }

        // Cards slide in one after another (unscaled: the game is paused).
        void SlideCards()
        {
            cardsIn += Time.unscaledDeltaTime;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                float k = 1f - Mathf.Clamp01((cardsIn - i * 0.07f) / 0.22f);
                var rt = (RectTransform)cardButtons[i].transform;
                rt.anchoredPosition = new Vector2(-1100f * k * k * k, rt.anchoredPosition.y);
            }
        }

        static string Clock(float s)
        {
            int t = Mathf.CeilToInt(s);
            return $"{t / 60}:{t % 60:00}";
        }
    }
}
