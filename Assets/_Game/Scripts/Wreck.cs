using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // A dead car: drifts to a stop burning, then sinks. Cars smash through it.
    // With the Wrecker upgrade, smashing a burning wreck sets off a small blast.
    public class Wreck : MonoBehaviour
    {
        static readonly List<Wreck> all = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        public ParticleSystem fire;
        public float maxWrecks = 40;

        float life;
        bool active, sinking;

        public void Begin(float lifetime)
        {
            active = true;
            life = lifetime;
            var mat = GameManager.I.content.wreckMaterial;
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            var rb = GetComponent<Rigidbody>();
            rb.linearDamping = 2.5f;
            rb.angularDamping = 3f;
            foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
            if (fire) fire.Play();
            all.Add(this);
            if (all.Count > maxWrecks) all[0].life = 0f;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!active || sinking) return;
            var car = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<CarBody>() : null;
            if (!car || car.Speed < 3f) return;
            var e = car.GetComponent<EnemyCar>();
            if (e && e.Dead) return;
            car.rb.linearVelocity *= 0.8f;
            Fx.Debris(transform.position + Vector3.up, 14);
            var p = GameManager.I.Player;
            if (p && p.Level("wrecker") > 0) Blast.Do(transform.position, 4f + p.Level("wrecker"), 1, false, 14f);
            Destroy(gameObject);
        }

        void Update()
        {
            if (!active) return;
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
                GetComponent<Rigidbody>().isKinematic = true;
            }
        }

        void OnDestroy() => all.Remove(this);
    }
}
