using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // A dead car that stays on the road burning. Enemies crash into it and take burn damage while touching it.
    public class Wreck : MonoBehaviour
    {
        static readonly List<Wreck> all = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        public float burnDps = 1f;
        public bool Burning => life > 0f;
        float life;
        bool sinking;
        ParticleSystem fire;

        public void Init(float lifetime, float dps)
        {
            life = lifetime; burnDps = dps;
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Palette.Mat(Palette.Wreck);
            var rb = GetComponent<Rigidbody>();
            rb.mass *= 1.5f;
            rb.linearDamping = 1.4f;
            rb.angularDamping = 2f;
            fire = Fx.AttachFire(transform);
            all.Add(this);
            if (all.Count > 40) all[0].life = Mathf.Min(all[0].life, 0.01f);
        }

        void Update()
        {
            if (sinking)
            {
                transform.position += Vector3.down * 1.2f * Time.deltaTime;
                if (transform.position.y < -2f) Destroy(gameObject);
                return;
            }
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                sinking = true;
                all.Remove(this);
                if (fire) fire.Stop();
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
                var rb = GetComponent<Rigidbody>();
                rb.isKinematic = true;
            }
        }

        void OnDestroy() => all.Remove(this);
    }

    // Explosive barrel: any solid hit sets it off; the blast hurts enemies and the player and chains to other barrels.
    public class Barrel : MonoBehaviour
    {
        public static int Count;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Count = 0;

        bool exploded;

        void OnEnable() => Count++;
        void OnDisable() => Count--;

        void OnCollisionEnter(Collision c)
        {
            if (!c.rigidbody) return;
            float closing = c.relativeVelocity.magnitude;
            if (closing > 4f) Explode();
        }

        public void Explode()
        {
            if (exploded) return;
            exploded = true;
            gameObject.SetActive(false);
            Blast.Do(transform.position, 8.5f, 3, true, 26f);
            Destroy(gameObject);
        }

        public static GameObject Spawn(Vector3 pos)
        {
            var go = new GameObject("Barrel");
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.7f; col.height = 1.6f; col.center = new Vector3(0, 0.8f, 0);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.75f, 1.3f), Palette.Barrel, true);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.95f, 0), new Vector3(1.34f, 0.08f, 1.34f), Palette.BarrelBand);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.45f, 0), new Vector3(1.34f, 0.08f, 1.34f), Palette.BarrelBand);
            go.AddComponent<Barrel>();
            return go;
        }
    }

    public static class Blast
    {
        static readonly Collider[] hits = new Collider[128];
        static readonly HashSet<Object> seen = new();

        public static void Do(Vector3 pos, float radius, int enemyDamage, bool hurtsPlayer, float force)
        {
            Fx.Explosion(pos, radius);
            GameManager.I.Shake(Mathf.Clamp(radius / 6f, 0.6f, 2f));
            int n = Physics.OverlapSphereNonAlloc(pos, radius, hits);
            seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = hits[i];
                if (!col) continue;
                var barrel = col.GetComponentInParent<Barrel>();
                if (barrel && seen.Add(barrel)) { GameManager.I.Delay(0.12f, barrel.Explode); continue; }

                var player = col.GetComponentInParent<PlayerCar>();
                if (player && seen.Add(player))
                {
                    if (hurtsPlayer && Vector3.Distance(player.transform.position, pos) < radius * 0.8f) player.TakeHit(1f);
                    continue;
                }
                var e = col.GetComponentInParent<EnemyCar>();
                if (e && seen.Add(e))
                {
                    e.Damage(enemyDamage, true);
                    e.body.Stun(1f);
                    e.body.rb.AddExplosionForce(force, pos, radius, 0f, ForceMode.VelocityChange);
                    continue;
                }
                var rb = col.attachedRigidbody;
                if (rb && seen.Add(rb)) rb.AddExplosionForce(force * 0.5f, pos, radius, 0.5f, ForceMode.VelocityChange);
            }
        }
    }

    // Player weapon: mines explode when an enemy drives over them. They never hurt the player.
    public class Mine : MonoBehaviour
    {
        static int count;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => count = 0;
        float life = 25f, arm = 0.4f;
        bool done;

        public static void Drop(Vector3 pos)
        {
            if (count >= 10) return;
            pos.y = 0f;
            var go = new GameObject("Mine");
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 1.6f; col.center = new Vector3(0, 0.6f, 0);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(1.1f, 0.12f, 1.1f), Palette.ConcreteDark);
            Prims.Part(go.transform, Prims.Sphere, new Vector3(0, 0.3f, 0), new Vector3(0.35f, 0.35f, 0.35f), Palette.Mine, true, default, false);
            go.AddComponent<Mine>();
        }

        void OnEnable() => count++;
        void OnDisable() => count--;

        void Update()
        {
            arm -= Time.deltaTime;
            if ((life -= Time.deltaTime) <= 0f) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            if (done || arm > 0f) return;
            var e = other.GetComponentInParent<EnemyCar>();
            if (!e || e.Dead) return;
            done = true;
            Blast.Do(transform.position, 6.5f, 3, false, 22f);
            Destroy(gameObject);
        }
    }

    // Player weapon: enemies that drive through oil lose grip and spin out.
    public class OilSlick : MonoBehaviour
    {
        float life = 8f, size;
        Transform disc;

        public static void Drop(Vector3 pos, float radius)
        {
            pos.y = 0.02f;
            var go = new GameObject("OilSlick");
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = radius; col.center = new Vector3(0, 0.6f, 0);
            var s = go.AddComponent<OilSlick>();
            s.size = radius * 2f;
            s.disc = Prims.Part(go.transform, Prims.Cylinder, Vector3.zero, new Vector3(radius * 2f, 0.01f, radius * 2f), Palette.Oil, false, default, false).transform;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life < 1f) disc.localScale = new Vector3(size * life, 0.01f, size * life);
            if (life <= 0f) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var e = other.GetComponentInParent<EnemyCar>();
            if (!e || e.Dead) return;
            e.body.Stun(1.3f);
            e.body.rb.AddTorque(Vector3.up * Random.Range(-1f, 1f) * 9f, ForceMode.VelocityChange);
        }
    }
}
