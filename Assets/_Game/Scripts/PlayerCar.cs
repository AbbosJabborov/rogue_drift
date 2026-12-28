using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashyDawn
{
    // The player's car: always drives forward. Hold the left or right half of the screen (or A/D, arrows) to turn.
    public class PlayerCar : MonoBehaviour
    {
        [Header("Garage card")]
        public string displayName = "Pocket Rocket";
        public string perk = "All-rounder";
        [Range(1, 5)] public int speedStars = 3, handlingStars = 3, armorStars = 3, weightStars = 3;
        public string startUpgrade;   // upgrade id the car starts a run with, empty for none

        [Header("Car")]
        public CarBody body;
        public float maxHp = 100f;
        public float hp = 100f;
        public float hitDamage = 25f;
        public float invulnTime = 1.5f;
        public int ramDamage = 1;
        public float magnetRadius = 8f;
        public float wreckLifeBonus;

        public Transform lookAhead;
        public readonly Dictionary<string, int> upgrades = new();

        [Header("Steering feel")]
        public float steerRise = 7f;   // how fast steering ramps in (per second)
        public float steerFall = 10f;  // how fast it recentres
        public float leanDegrees = 7f;

        // Input state, read by the HUD.
        public bool HoldLeft { get; private set; }
        public bool HoldRight { get; private set; }
        public float Steer { get; private set; }

        public bool Dead { get; private set; }
        float invuln;
        float showYaw = 205f;   // garage turntable angle, unwinds to 0 when the run starts
        float steerInput;
        float oilT = 2f, hornT, mineT;   // first slick waits until the car has left the garage
        [SerializeField] Transform visual;
        [SerializeField] Light headlight;
        readonly List<(MeshRenderer, Material)> liveMats = new();

        public int Level(string id) => upgrades.TryGetValue(id, out var l) ? l : 0;

        public static PlayerCar Spawn(PlayerCar prefab, Vector3 pos)
        {
            var p = Instantiate(prefab, pos, Quaternion.identity);
            p.name = "Player";
            p.lookAhead = new GameObject("CameraTarget").transform;
            p.lookAhead.position = pos;
            return p;
        }

        void Awake()
        {
            if (!body) body = GetComponent<CarBody>();
            hp = maxHp;
            if (!string.IsNullOrEmpty(startUpgrade)) upgrades[startUpgrade] = 1;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.State == RunState.Ready)
            {
                showYaw += 32f * Time.deltaTime;
                visual.localRotation = Quaternion.Euler(0f, showYaw, 0f);
                return;
            }
            showYaw = Mathf.MoveTowardsAngle(showYaw, 0f, 540f * Time.deltaTime);
            ReadInput();

            Vector3 ahead = transform.position + body.Velocity * 0.35f;
            lookAhead.position = Vector3.Lerp(lookAhead.position, ahead, 1f - Mathf.Exp(-6f * Time.deltaTime));

            if (invuln > 0f)
            {
                invuln -= Time.deltaTime;
                visual.gameObject.SetActive(Dead || invuln <= 0f || Mathf.Repeat(invuln, 0.16f) > 0.06f);
            }

            if (gm.State == RunState.Running && !Dead) TickWeapons(Time.deltaTime);
        }

        void ReadInput()
        {
            bool left = false, right = false;
            float half = Screen.width * 0.5f;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (t.position.ReadValue().x < half) left = true; else right = true;
                }
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                if (Mouse.current.position.ReadValue().x < half) left = true; else right = true;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) left = true;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) right = true;
            }
            HoldLeft = left; HoldRight = right;
            steerInput = (right ? 1f : 0f) - (left ? 1f : 0f);

            float rate = steerInput == 0f ? steerFall : steerRise;
            Steer = Mathf.MoveTowards(Steer, steerInput, rate * Time.deltaTime);
            if (visual && !Dead)
                visual.localRotation = Quaternion.Euler(0f, showYaw + Steer * 4f, -Steer * leanDegrees * Mathf.Clamp01(body.Speed / 15f));
        }

        void FixedUpdate()
        {
            bool live = GameManager.I.State == RunState.Running && !Dead;
            body.DriveSteer(live ? Steer : 0f, live ? 1f : 0f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Dead) return;
            var e = c.collider.GetComponentInParent<EnemyCar>();
            if (!e || e.Dead) return;
            float closing = c.contactCount > 0 ? Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal)) : c.relativeVelocity.magnitude;
            if (closing > 4f) TakeHit(1f); // light scrapes don't count
        }

        public void TakeHit(float mul)
        {
            if (Dead || invuln > 0f || GameManager.I.State != RunState.Running) return;
            hp -= hitDamage * mul;
            invuln = invulnTime;
            GameManager.I.Shake(1.2f);
            Fx.Sparks(transform.position + Vector3.up, 24);
            if (hp <= 0f)
            {
                hp = 0f;
                Die();
            }
        }

        void Die()
        {
            Dead = true;
            visual.gameObject.SetActive(true);
            liveMats.Clear();
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>()) { liveMats.Add((r, r.sharedMaterial)); r.sharedMaterial = GameManager.I.content.wreckMaterial; }
            headlight.enabled = false;
            Fx.Explosion(transform.position, 6f);
            GameManager.I.Shake(2.5f);
            GameManager.I.Lose();
        }

        public void Revive()
        {
            Dead = false;
            hp = maxHp;
            invuln = 2.5f;
            foreach (var (r, m) in liveMats) r.sharedMaterial = m;
            headlight.enabled = true;
            Blast.Do(transform.position, 14f, 0, false, 30f);
        }

        public void SetHeadlights(float night)
        {
            if (!headlight || Dead) return;
            headlight.intensity = 60f * night;
            headlight.enabled = night > 0.05f;
        }

        public void Heal(float amount) => hp = Mathf.Min(maxHp, hp + amount);

        void TickWeapons(float dt)
        {
            int oil = Level("oil");
            if (oil > 0 && (oilT -= dt) <= 0f)
            {
                oilT = Mathf.Max(1.5f, 4.5f - 0.7f * (oil - 1));
                OilSlick.Drop(GameManager.I.content.oilSlick, transform.position - transform.forward * 3.5f, 2.6f + 0.5f * oil);
            }
            int horn = Level("horn");
            if (horn > 0 && (hornT -= dt) <= 0f)
            {
                hornT = Mathf.Max(2.5f, 6f - 0.8f * (horn - 1));
                HornBlast(9f + 1.5f * horn);
            }
            int mines = Level("mines");
            if (mines > 0 && (mineT -= dt) <= 0f)
            {
                mineT = Mathf.Max(1.6f, 5f - 0.8f * (mines - 1));
                Mine.Drop(GameManager.I.content.mine, transform.position - transform.forward * 3.5f);
            }
        }

        void HornBlast(float radius)
        {
            Fx.Ring(transform.position, radius);
            foreach (var e in EnemyCar.Alive.ToArray())
            {
                var d = e.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > radius) continue;
                float k = 1f - d.magnitude / radius;
                e.body.rb.AddForce(d.normalized * (14f + 18f * k), ForceMode.VelocityChange);
                e.body.Stun(0.7f);
            }
        }
    }
}
