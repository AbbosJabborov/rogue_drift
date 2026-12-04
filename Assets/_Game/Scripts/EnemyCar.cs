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
        [Header("Stats")]
        public int baseHp = 2;
        public int money = 2;
        public int scrap = 1;

        [System.NonSerialized] public int hp;
        public bool Dead { get; private set; }

        float aimSide;

        public static EnemyCar Spawn(EnemyCar prefab, Vector3 pos, float speedMul, int bonusHp)
        {
            var rot = Quaternion.identity;
            var player = GameManager.I.Player;
            if (player)
            {
                var to = player.transform.position - pos; to.y = 0;
                if (to.sqrMagnitude > 0.1f) rot = Quaternion.LookRotation(to);
            }
            var e = Instantiate(prefab, pos, rot);
            e.body.speedMul = speedMul * Random.Range(0.92f, 1.06f);
            e.hp = e.baseHp + bonusHp;
            e.aimSide = Random.Range(-1f, 1f);
            e.body.rb.linearVelocity = e.transform.forward * e.body.maxSpeed * 0.6f;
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

            // only live cars and solid structures (buildings, walls) cause crash damage; small props just break
            var other = c.collider.GetComponentInParent<EnemyCar>();
            bool hazard = (other && !other.Dead) || c.collider.GetComponentInParent<Hazard>();
            if (hazard && closing > CrashLow)
            {
                Fx.Sparks(at, closing > CrashHigh ? 22 : 10);
                body.Stun(closing > CrashHigh ? 0.9f : 0.5f);
                Damage(closing > CrashHigh ? 2 : 1, true);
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
            float life = 12f + (p ? p.wreckLifeBonus : 0f);
            GetComponent<Wreck>().Begin(life);
        }
    }

}
