using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    public static class Blast
    {
        static readonly Collider[] hits = new Collider[128];
        static readonly HashSet<Object> seen = new();

        public static void Do(Vector3 pos, float radius, int enemyDamage, bool hurtsPlayer, float force)
        {
            Fx.Explosion(pos, radius);
            GameManager.I.Shake(Mathf.Clamp(radius / 6f, 0.6f, 2f));
            int n = Physics.OverlapSphereNonAlloc(pos, radius, hits, ~0, QueryTriggerInteraction.Collide);
            seen.Clear();
            var chained = new List<Breakable>();
            for (int i = 0; i < n; i++)
            {
                var col = hits[i];
                if (!col) continue;
                var br = col.GetComponent<Breakable>();
                if (br && seen.Add(br)) { chained.Add(br); continue; }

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
                }
            }
            foreach (var br in chained)
            {
                if (br is Barrel b) GameManager.I.Delay(0.12f, () => { if (b) b.Smash(null); });
                else if (br.gameObject.activeInHierarchy) br.Smash(null);
            }
        }
    }
}
