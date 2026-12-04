using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Player weapon: enemies that drive through oil lose grip and spin out.
    public class OilSlick : MonoBehaviour
    {
        public Transform disc;
        float life = 8f;

        public static void Drop(OilSlick prefab, Vector3 pos, float radius)
        {
            pos.y = 0.02f;
            var s = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            s.transform.localScale = new Vector3(radius, 1f, radius);
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life < 1f && disc) disc.localScale = new Vector3(2f * life, disc.localScale.y, 2f * life);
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
