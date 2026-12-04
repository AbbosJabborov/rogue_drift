using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    public class EnemyCar : MonoBehaviour
    {
        public static readonly List<EnemyCar> Alive = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Alive.Clear();

        // Crash thresholds: closing speed in m/s for 1 and 2 damage.
        public const float CrashLow = 7f;
        public const float CrashHigh = 18f;

        public CarKind kind;
        public CarBody body;
        public int hp;
        public int money;
        public int scrap;
        public bool Dead { get; private set; }

        float burnAcc;
        float aimSide;

        public static EnemyCar Spawn(CarKind kind, Vector3 pos, float speedMul, int bonusHp)
        {
            var go = new GameObject(kind.ToString());
            go.transform.position = pos;
            var player = GameManager.I.Player;
            if (player)
            {
                var to = player.transform.position - pos; to.y = 0;
                if (to.sqrMagnitude > 0.1f) go.transform.rotation = Quaternion.LookRotation(to);
            }
            go.AddComponent<Rigidbody>();
            var body = go.AddComponent<CarBody>();
            var size = CarVisual.Build(go.transform, kind);
            var e = go.AddComponent<EnemyCar>();
            e.kind = kind; e.body = body;
            switch (kind)
            {
                case CarKind.Van:
                    body.Setup(3.5f, size);
                    body.maxSpeed = 12.5f; body.accel = 14f; body.turnRate = 95f; body.grip = 3.5f;
                    e.hp = 5; e.money = 6; e.scrap = 3;
                    break;
                case CarKind.Interceptor:
                    body.Setup(1.2f, size);
                    body.maxSpeed = 21f; body.accel = 24f; body.turnRate = 165f; body.grip = 2.8f;
                    e.hp = 2; e.money = 4; e.scrap = 2;
                    break;
                default:
                    body.Setup(1.4f, size);
                    body.maxSpeed = 15.5f; body.accel = 18f; body.turnRate = 140f; body.grip = 2.0f;
                    e.hp = 2; e.money = 2; e.scrap = 1;
                    break;
            }
            body.speedMul = speedMul * Random.Range(0.92f, 1.06f);
            e.hp += bonusHp;
            e.aimSide = Random.Range(-1f, 1f);
            body.rb.linearVelocity = go.transform.forward * body.maxSpeed * 0.6f;
            Alive.Add(e);
            return e;
        }

        void OnDestroy() => Alive.Remove(this);

        void FixedUpdate()
        {
            if (Dead) return;
            var gm = GameManager.I;
            var p = gm.Player;
            if (!p) { body.Drive(transform.forward, 0.3f); return; }

            Vector3 target = p.transform.position;
            if (kind == CarKind.Interceptor)
            {
                float t = Mathf.Clamp(Vector3.Distance(target, transform.position) / (body.maxSpeed * body.speedMul), 0f, 1.4f);
                target += p.body.Velocity * t;
            }
            Vector3 to = target - transform.position; to.y = 0f;
            float dist = to.magnitude;
            // spread the pack a little at range, converge when close
            Vector3 side = Vector3.Cross(Vector3.up, to.normalized);
            to += side * aimSide * Mathf.Clamp(dist - 10f, 0f, 30f) * 0.35f;

            bool chase = gm.State == RunState.Running || gm.State == RunState.Ready;
            body.Drive(to.normalized, chase && !p.Dead ? 1f : 0.35f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Dead) return;
            float closing = c.contactCount > 0
                ? Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal))
                : c.relativeVelocity.magnitude;
            Vector3 at = c.contactCount > 0 ? c.GetContact(0).point : transform.position;

            var player = c.collider.GetComponentInParent<PlayerCar>();
            if (player)
            {
                body.Stun(0.8f);
                var push = transform.position - player.transform.position; push.y = 0f;
                body.rb.AddForce(push.normalized * 8f, ForceMode.VelocityChange);
                if (closing > 5f)
                {
                    Fx.Sparks(at, 10);
                    Damage(player.ramDamage, false);
                }
                return;
            }

            bool hazard = c.collider.GetComponentInParent<EnemyCar>() || c.collider.GetComponentInParent<Hazard>();
            if (hazard && closing > CrashLow)
            {
                Fx.Sparks(at, closing > CrashHigh ? 22 : 10);
                body.Stun(closing > CrashHigh ? 0.9f : 0.5f);
                Damage(closing > CrashHigh ? 2 : 1, true);
            }
        }

        void OnCollisionStay(Collision c)
        {
            if (Dead) return;
            var w = c.collider.GetComponentInParent<Wreck>();
            if (w && w.Burning)
            {
                burnAcc += Time.fixedDeltaTime * w.burnDps;
                if (burnAcc >= 1f) { burnAcc -= 1f; Damage(1, true); }
            }
        }

        public void Damage(int amount, bool crash)
        {
            if (Dead || amount <= 0) return;
            hp -= amount;
            if (hp <= 0) Die(crash);
        }

        void Die(bool crash)
        {
            Dead = true;
            Alive.Remove(this);
            var gm = GameManager.I;
            gm.OnEnemyKilled(this, crash);
            var p = gm.Player;
            float life = 20f + (p ? p.wreckLifeBonus : 0f);
            float dps = 1f + (p ? p.wreckBurnBonus : 0f);
            gameObject.AddComponent<Wreck>().Init(life, dps);
        }
    }

    // Marker for things enemies crash into: walls, barriers, poles.
    public class Hazard : MonoBehaviour { }
}
