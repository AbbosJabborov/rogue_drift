using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SmashyDawn
{
    public enum RunState { Ready, Running, LevelUp, Won, Lost }

    // Single owner of run state: timer to dawn, XP and levels, combo, money, win/lose/restart, time scale.
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Run")]
        public float dawnTime = 600f;
        public float xpBase = 5f;
        public float xpGrowth = 1.4f;
        public int completionBounty = 300;
        public int reviveBaseCost = 500;
        public float comboWindow = 2.5f;

        [Header("Day / night")]
        public float dayLength = 300f;
        [Range(0f, 1f)] public float startPhase = 0.25f;

        [Header("Scene refs")]
        public GameContent content;
        public Light sun;
        public Camera cam;
        public CinemachineCamera vcam;
        public CinemachineCamera garageCam;   // live until the run starts, then blends to vcam
        public CinemachineImpulseSource impulse;
        public Vector3 playerStart = Vector3.zero;

        public RunState State { get; private set; } = RunState.Ready;
        public PlayerCar Player { get; private set; }
        public float RunTime { get; private set; }
        public int Level { get; private set; } = 1;
        public float Xp { get; private set; }
        public float XpToNext { get; private set; }
        public int Kills { get; private set; }
        public int CrashKills { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public float KillMoney { get; private set; }
        public int Payout { get; private set; }
        public int Revives { get; private set; }
        public float ComboTimer => comboTimer;
        public List<UpgradeDef> Offer { get; private set; } = new();

        public int Bank
        {
            get => PlayerPrefs.GetInt("bank", 0);
            private set { PlayerPrefs.SetInt("bank", value); PlayerPrefs.Save(); }
        }
        public int ReviveCost => reviveBaseCost * (1 << Revives);

        public event Action<RunState> StateChanged;
        public event Action<int> ComboHit;

        float comboTimer;
        float slowmo;
        int pendingLevels;

        void Awake()
        {
            I = this;
            XpToNext = xpBase;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        void Start()
        {
            SpawnCar();
            UpdateAtmosphere();
        }

        public int CarIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("car", 0), 0, content.cars.Count - 1);
            private set => PlayerPrefs.SetInt("car", value);
        }

        // Garage: step through the line-up.
        public void SelectCar(int step)
        {
            if (State != RunState.Ready) return;
            CarIndex = (CarIndex + step + content.cars.Count) % content.cars.Count;
            Destroy(Player.lookAhead.gameObject);
            Destroy(Player.gameObject);
            SpawnCar();
        }

        void SpawnCar()
        {
            Player = PlayerCar.Spawn(content.cars[CarIndex], playerStart);
            if (vcam) vcam.Follow = Player.lookAhead;
        }

        void Update()
        {
            if (State == RunState.Running)
            {
                RunTime += Time.deltaTime;
                if (comboTimer > 0f && (comboTimer -= Time.deltaTime) <= 0f) Combo = 0;
                if (RunTime >= dawnTime) Win();
            }
            if (slowmo > 0f) slowmo -= Time.unscaledDeltaTime;
            UpdateAtmosphere();
            ApplyTimeScale();
        }

        void ApplyTimeScale()
        {
            float ts = State == RunState.LevelUp ? 0f : (State == RunState.Running && slowmo > 0f ? 0.3f : 1f);
            Time.timeScale = ts;
            Time.fixedDeltaTime = 0.02f * Mathf.Max(ts, 0.1f);
        }

        // Day/night cycle. Phase 0 = midnight, 0.25 = sunrise, 0.5 = noon, 0.75 = sunset.
        // Defaults: a 300s day starting at sunrise, so a 10:00 run gets two full day/night cycles and ends at dawn.
        public float Phase => Mathf.Repeat(startPhase + RunTime / dayLength, 1f);
        public float Daylight { get; private set; }

        void UpdateAtmosphere()
        {
            float h = Mathf.Sin((Phase - 0.25f) * Mathf.PI * 2f);   // sun height, -1..1
            float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.3f, h));
            float twilight = Mathf.Clamp01(1f - Mathf.Abs(h) / 0.3f);
            Daylight = day;

            var sky = Color.Lerp(Color.Lerp(Palette.NightSky, Palette.DaySky, day), Palette.DawnSky, twilight * 0.75f);
            if (cam) cam.backgroundColor = sky;
            RenderSettings.fogColor = sky;
            RenderSettings.ambientLight = Color.Lerp(Color.Lerp(Palette.NightAmbient, Palette.DayAmbient, day), Palette.DawnAmbient, twilight * 0.5f);
            if (sun)
            {
                sun.color = Color.Lerp(Color.Lerp(Palette.NightSun, Palette.DaySun, day), Palette.DawnSun, twilight * 0.8f);
                sun.intensity = Mathf.Lerp(0.7f, 1.5f, day);
                var moon = Quaternion.Euler(55f, -30f, 0f);
                var sunRot = Quaternion.Euler(Mathf.Lerp(12f, 75f, Mathf.Clamp01(h)), Phase * 360f - 90f, 0f);
                sun.transform.rotation = Quaternion.Slerp(moon, sunRot, day);
            }
            if (Player) Player.SetHeadlights(1f - day);
            if (WorldGen.I) WorldGen.I.SetNight(1f - day);
        }

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            if (garageCam) garageCam.gameObject.SetActive(false);
            Set(RunState.Running);
        }

        public void Win()
        {
            if (State != RunState.Running) return;
            RunTime = dawnTime;
            Payout = Mathf.RoundToInt(KillMoney) + completionBounty;
            Bank += Payout;
            Set(RunState.Won);
        }

        // Timed mode: dying forfeits the run's money (design answer 2).
        public void Lose()
        {
            if (State != RunState.Running) return;
            Payout = 0;
            Set(RunState.Lost);
        }

        public bool CanRevive => State == RunState.Lost && Bank >= ReviveCost;

        public void Revive()
        {
            if (!CanRevive) return;
            Bank -= ReviveCost;
            Revives++;
            Set(RunState.Running);
            Player.Revive();
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        void Set(RunState s)
        {
            State = s;
            ApplyTimeScale();
            StateChanged?.Invoke(s);
        }

        public void AddXp(float amount)
        {
            if (State != RunState.Running && State != RunState.LevelUp) return;
            Xp += amount;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                XpToNext *= xpGrowth;
                Level++;
                pendingLevels++;
            }
            if (pendingLevels > 0 && State == RunState.Running) OfferLevelUp();
        }

        void OfferLevelUp()
        {
            Offer = Upgrades.Roll(Player, 3);
            if (Offer.Count == 0) { pendingLevels = 0; return; }
            Set(RunState.LevelUp);
        }

        public void ChooseUpgrade(int index)
        {
            if (State != RunState.LevelUp || index < 0 || index >= Offer.Count) return;
            Upgrades.Apply(Player, Offer[index]);
            pendingLevels--;
            Set(RunState.Running);
            if (pendingLevels > 0) OfferLevelUp();
        }

        public void OnEnemyKilled(EnemyCar e, bool crash)
        {
            Kills++;
            float mult = 1f;
            if (crash)
            {
                CrashKills++;
                Combo = comboTimer > 0f ? Combo + 1 : 1;
                comboTimer = comboWindow;
                BestCombo = Mathf.Max(BestCombo, Combo);
                mult = Mathf.Min(1.5f + 0.25f * (Combo - 1), 2.5f);
                if (Combo >= 4 && Combo % 4 == 0) slowmo = 0.9f;
                ComboHit?.Invoke(Combo);
            }
            if (State == RunState.Running) KillMoney += e.money * mult;
            Scrap.Drop(e.transform.position, crash ? 2 : 1, e.scrap);
            Fx.Explosion(e.transform.position, 4f);
            Shake(crash ? 0.8f : 0.5f);
        }

        public void Shake(float force)
        {
            if (impulse) impulse.GenerateImpulseWithForce(force);
        }

        public void Delay(float seconds, Action a) => StartCoroutine(DelayRoutine(seconds, a));

        IEnumerator DelayRoutine(float s, Action a)
        {
            yield return new WaitForSeconds(s);
            a();
        }
    }
}
