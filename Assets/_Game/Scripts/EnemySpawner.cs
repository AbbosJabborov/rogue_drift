using UnityEngine;

namespace SmashyDawn
{
    // Escalation over the run (design doc, Enemies section): spawn gap 1.5s -> 0.4s, +30% speed by dawn,
    // +1 HP every 2:30, a pack of 6 from one side every 45s, tiers unlock on schedule.
    // Enemies appear just outside camera view and are culled when they fall far behind.
    public class EnemySpawner : MonoBehaviour
    {
        public int maxEnemies = 60;
        public float spawnRadius = 78f;     // beyond what the camera shows
        public float despawnRadius = 150f;
        public float vanAt = 120f;
        public float interceptorAt = 180f;
        public float packEvery = 45f;
        public int packSize = 6;

        float spawnT = 1f, packT, cullT;

        void Start() => packT = packEvery;

        void Update()
        {
            var gm = GameManager.I;
            if (gm.State != RunState.Running || !gm.Player) return;
            float t = gm.RunTime, f = Mathf.Clamp01(t / gm.dawnTime);
            var center = gm.Player.transform.position;

            if ((spawnT -= Time.deltaTime) <= 0f)
            {
                spawnT = Mathf.Lerp(1.5f, 0.4f, f);
                if (EnemyCar.Alive.Count < maxEnemies && FindSpot(center, Random.insideUnitCircle.normalized, out var p))
                    SpawnOne(PickKind(t), p, f, t);
            }

            if ((packT -= Time.deltaTime) <= 0f)
            {
                packT = packEvery;
                var dir = Random.insideUnitCircle.normalized;
                var c = center + new Vector3(dir.x, 0, dir.y) * spawnRadius;
                var side = new Vector3(-dir.y, 0, dir.x);
                for (int i = 0; i < packSize && EnemyCar.Alive.Count < maxEnemies; i++)
                {
                    var p = c + side * (i - packSize * 0.5f) * 4.5f;
                    if (Free(p)) SpawnOne(CarKind.Chaser, p, f, t);
                }
            }

            if ((cullT -= Time.deltaTime) <= 0f)
            {
                cullT = 1f;
                foreach (var e in EnemyCar.Alive.ToArray())
                    if ((e.transform.position - center).sqrMagnitude > despawnRadius * despawnRadius) Destroy(e.gameObject);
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
            EnemyCar.Spawn(GameManager.I.content.Enemy(kind), pos, 1f + 0.3f * f, Mathf.FloorToInt(t / 150f));
        }

        bool FindSpot(Vector3 center, Vector2 dir, out Vector3 p)
        {
            for (int i = 0; i < 8; i++)
            {
                p = center + new Vector3(dir.x, 0, dir.y) * spawnRadius * Random.Range(1f, 1.15f);
                p.y = 0f;
                if (Free(p)) return true;
                dir = Random.insideUnitCircle.normalized;
            }
            p = default;
            return false;
        }

        static bool Free(Vector3 p) => !Physics.CheckSphere(p + Vector3.up * 2.2f, 2f, ~0, QueryTriggerInteraction.Ignore);
    }
}
