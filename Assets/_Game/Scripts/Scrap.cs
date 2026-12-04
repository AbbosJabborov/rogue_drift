using UnityEngine;

namespace SmashyDawn
{
    // Scrap drops: fill the XP bar. Pulled in by the player's magnet radius. Pooled.
    public class Scrap : MonoBehaviour
    {
        public int value = 1;
        Vector3 vel;
        float life;
        bool pulled;

        public static void Drop(Vector3 pos, int count, int valueEach)
        {
            var prefab = GameManager.I.content.scrap;
            for (int i = 0; i < count; i++)
            {
                var s = Pool.Get(prefab, new Vector3(pos.x, 0.6f, pos.z), Quaternion.Euler(45, Random.Range(0f, 360f), 0));
                s.value = valueEach;
                s.life = 45f;
                s.pulled = false;
                var d = Random.insideUnitCircle.normalized * Random.Range(3f, 8f);
                s.vel = new Vector3(d.x, 0f, d.y);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            transform.Rotate(0f, 180f * dt, 0f, Space.World);
            var p = GameManager.I.Player;
            if (p && !p.Dead)
            {
                var to = p.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d < 1.8f) { GameManager.I.AddXp(value); Pool.Release(gameObject); return; }
                if (pulled || d < p.magnetRadius)
                {
                    pulled = true;
                    vel = Vector3.Lerp(vel, to.normalized * (28f + p.body.Speed), 1f - Mathf.Exp(-10f * dt));
                }
            }
            if (!pulled) vel *= Mathf.Exp(-4f * dt);
            transform.position += vel * dt;
            if ((life -= dt) <= 0f) Pool.Release(gameObject);
        }
    }
}
