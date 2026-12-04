using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Player weapon: mines explode when an enemy drives over them. They never hurt the player.
    public class Mine : MonoBehaviour
    {
        static int count;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => count = 0;

        public float radius = 6.5f;
        float life = 25f, arm = 0.4f;
        bool done;

        public static void Drop(Mine prefab, Vector3 pos)
        {
            if (count >= 10) return;
            pos.y = 0f;
            Instantiate(prefab, pos, Quaternion.identity);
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
            Blast.Do(transform.position, radius, 3, false, 22f);
            Destroy(gameObject);
        }
    }
}
