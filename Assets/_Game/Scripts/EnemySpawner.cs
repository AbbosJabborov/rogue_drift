using UnityEngine;

namespace SmashyDawn
{
    // Escalation over the run (design doc, Enemies section): spawn gap 1.5s -> 0.4s, +30% speed by dawn,
    // +1 HP every 2:30, a pack of 6 from one side every 45s, tiers unlock on schedule.
    public class EnemySpawner : MonoBehaviour
    {
        public float arenaHalfSize = 78f;
        public int maxEnemies = 60;
        public float spawnRadius = 40f;
        public float vanAt = 120f;
        public float interceptorAt = 180f;
        public float packEvery = 45f;
        public int packSize = 6;
        public int barrelTarget = 14;

        float spawnT = 1f, packT, barrelT;

        void Start()
        {
            packT = packEvery;
            for (int i = 0; i < barrelTarget * 3 && Barrel.Count < barrelTarget; i++) TrySpawnBarrel(Vector3.zero);
        }

        void TrySpawnBarrel(Vector3 avoid)
        {
            float h = arenaHalfSize * 0.85f;
            var p = new Vector3(Random.Range(-h, h), 0, Random.Range(-h, h));
            if (Vector3.Distance(p, avoid) > 18f && !Physics.CheckSphere(p + Vector3.up * 2.2f, 2f, ~0, QueryTriggerInteraction.Ignore))
                Barrel.Spawn(p);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm.State != RunState.Running || !gm.Player) return;
            float t = gm.RunTime, f = Mathf.Clamp01(t / gm.dawnTime);

            if ((spawnT -= Time.deltaTime) <= 0f)
            {
                spawnT = Mathf.Lerp(1.5f, 0.4f, f);
                if (EnemyCar.Alive.Count < maxEnemies) SpawnOne(PickKind(t), RandomEdgePoint(gm.Player.transform.position, Random.insideUnitCircle.normalized), f, t);
            }

            if ((packT -= Time.deltaTime) <= 0f)
            {
                packT = packEvery;
                var dir = Random.insideUnitCircle.normalized;
                var c = RandomEdgePoint(gm.Player.transform.position, dir);
                var side = new Vector3(-dir.y, 0, dir.x);
                for (int i = 0; i < packSize && EnemyCar.Alive.Count < maxEnemies; i++)
                    SpawnOne(CarKind.Chaser, Clamp(c + side * (i - packSize * 0.5f) * 4.5f), f, t);
            }

            if ((barrelT -= Time.deltaTime) <= 0f)
            {
                barrelT = 5f;
                if (Barrel.Count < barrelTarget) TrySpawnBarrel(gm.Player.transform.position);
            }
        }

        CarKind PickKind(float t)
        {
            float r = Random.value;
            if (t >= interceptorAt && r < 0.22f) return CarKind.Interceptor;
            if (t >= vanAt && r > 0.8f) return CarKind.Van;
            return CarKind.Chaser;
        }

        void SpawnOne(CarKind kind, Vector3 pos, float f, float t)
        {
            EnemyCar.Spawn(kind, pos, 1f + 0.3f * f, Mathf.FloorToInt(t / 150f));
        }

        Vector3 RandomEdgePoint(Vector3 center, Vector2 dir)
        {
            for (int i = 0; i < 8; i++)
            {
                var p = Clamp(center + new Vector3(dir.x, 0, dir.y) * spawnRadius);
                if (Vector3.Distance(p, center) > spawnRadius * 0.6f && !Physics.CheckSphere(p + Vector3.up * 2.2f, 2f)) return p;
                dir = Random.insideUnitCircle.normalized;
            }
            return Clamp(center + new Vector3(dir.x, 0, dir.y) * spawnRadius);
        }

        Vector3 Clamp(Vector3 p)
        {
            float h = arenaHalfSize - 4f;
            return new Vector3(Mathf.Clamp(p.x, -h, h), 0f, Mathf.Clamp(p.z, -h, h));
        }
    }
}
