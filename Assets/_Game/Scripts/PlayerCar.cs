using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashyDawn
{
    // The player's car: always drives forward. Hold the left or right half of the screen (or A/D, arrows) to turn.
    public class PlayerCar : MonoBehaviour
    {
        public CarBody body;
        public float maxHp = 100f;
        public float hp = 100f;
        public float hitDamage = 34f;
        public float invulnTime = 1f;
        public int ramDamage = 1;
        public float magnetRadius = 8f;
        public float wreckLifeBonus;
        public float wreckBurnBonus;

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
        float steerInput;
        float oilT, hornT, mineT;
        Transform visual;
        Light headlight;
        readonly List<(MeshRenderer, Material)> liveMats = new();

        public int Level(string id) => upgrades.TryGetValue(id, out var l) ? l : 0;

        public static PlayerCar Spawn(Vector3 pos)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            go.AddComponent<Rigidbody>();
            var body = go.AddComponent<CarBody>();
            var size = CarVisual.Build(go.transform, CarKind.Player);
            body.Setup(1.4f, size);
            body.maxSpeed = 22f; body.accel = 34f; body.turnRate = 165f; body.grip = 4.2f;
            var p = go.AddComponent<PlayerCar>();
            p.body = body;
            p.visual = go.transform.Find("Visual");
            p.lookAhead = new GameObject("CameraTarget").transform;
            p.lookAhead.position = pos;

            var lgo = new GameObject("Headlight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0, 2.2f, 1.2f);
            lgo.transform.localRotation = Quaternion.Euler(28f, 0, 0);
            p.headlight = lgo.AddComponent<Light>();
            p.headlight.type = LightType.Spot;
            p.headlight.color = Palette.Headlight;
            p.headlight.range = 26f; p.headlight.spotAngle = 70f; p.headlight.intensity = 60f;
            p.headlight.shadows = LightShadows.None;
            return p;
        }

        void Update()
        {
            var gm = GameManager.I;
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
                visual.localRotation = Quaternion.Euler(0f, Steer * 4f, -Steer * leanDegrees * Mathf.Clamp01(body.Speed / 15f));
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
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>()) { liveMats.Add((r, r.sharedMaterial)); r.sharedMaterial = Palette.Mat(Palette.Wreck); }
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
                OilSlick.Drop(transform.position - transform.forward * 3.5f, 2.6f + 0.5f * oil);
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
                Mine.Drop(transform.position - transform.forward * 3.5f);
            }
        }

        void HornBlast(float radius)
        {
            Fx.Ring(transform.position, radius, Palette.Horn);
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
