using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Endless map: chunk prefabs (Assets/_Game/Prefabs/Chunks, listed in GameContent) are placed on a grid
    // around the player, picked by a per-run seed, and pooled when they fall behind.
    public class WorldGen : MonoBehaviour
    {
        public static WorldGen I { get; private set; }

        public float chunkSize = 48f;
        public int loadRadius = 3;
        public int unloadRadius = 4;
        public int seed;                 // 0 = random each run
        public Transform ground;         // big collider plane that follows the player

        readonly Dictionary<Vector2Int, GameObject> chunks = new();
        readonly List<Light> lamps = new();
        float lampLevel = 1f;
        GameContent content;
        float totalWeight;

        void Awake()
        {
            I = this;
            if (seed == 0) seed = Random.Range(1, 999999);
        }

        void Start()
        {
            content = GameManager.I.content;
            foreach (var c in content.chunks) if (c.prefab) totalWeight += c.weight;
            var start = ToChunk(GameManager.I.playerStart);
            for (int x = -loadRadius; x <= loadRadius; x++)
            for (int z = -loadRadius; z <= loadRadius; z++)
                Place(start + new Vector2Int(x, z));
        }

        Vector2Int ToChunk(Vector3 p) => new(Mathf.FloorToInt(p.x / chunkSize + 0.5f), Mathf.FloorToInt(p.z / chunkSize + 0.5f));

        void Update()
        {
            var player = GameManager.I.Player;
            if (!player) return;
            var c = ToChunk(player.transform.position);
            if (ground) ground.position = new Vector3(c.x * chunkSize, ground.position.y, c.y * chunkSize);

            // place at most one chunk per frame, nearest first
            Vector2Int? best = null; int bestD = int.MaxValue;
            for (int x = -loadRadius; x <= loadRadius; x++)
            for (int z = -loadRadius; z <= loadRadius; z++)
            {
                var k = c + new Vector2Int(x, z);
                if (chunks.ContainsKey(k)) continue;
                int d = x * x + z * z;
                if (d < bestD) { bestD = d; best = k; }
            }
            if (best.HasValue) Place(best.Value);

            List<Vector2Int> drop = null;
            foreach (var k in chunks.Keys)
                if (Mathf.Abs(k.x - c.x) > unloadRadius || Mathf.Abs(k.y - c.y) > unloadRadius)
                    (drop ??= new()).Add(k);
            if (drop == null) return;
            foreach (var k in drop)
            {
                var go = chunks[k];
                chunks.Remove(k);
                foreach (var l in go.GetComponentsInChildren<Light>(true)) lamps.Remove(l);
                Pool.Release(go);
            }
        }

        // 0 = full day, 1 = full night. Lamps fade in at dusk.
        public void SetNight(float night)
        {
            if (Mathf.Abs(night - lampLevel) < 0.02f) return;
            lampLevel = night;
            foreach (var l in lamps) ApplyLamp(l);
        }

        void ApplyLamp(Light l)
        {
            if (!l) return;
            l.enabled = lampLevel > 0.05f;
            l.intensity = 14f * lampLevel;
        }

        void Place(Vector2Int k)
        {
            var prefab = Pick(k);
            if (!prefab) return;
            var rot = Quaternion.Euler(0f, (Hash(k, 7) % 4) * 90f, 0f); // rotate for variety
            var go = Pool.Get(prefab, new Vector3(k.x * chunkSize, 0f, k.y * chunkSize), rot, transform);
            foreach (var b in go.GetComponentsInChildren<Breakable>(true)) b.Restore();
            foreach (var l in go.GetComponentsInChildren<Light>(true)) { lamps.Add(l); ApplyLamp(l); }
            chunks[k] = go;
        }

        uint Hash(Vector2Int k, uint salt)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u ^ (uint)k.x * 0x85EBCA77u ^ (uint)k.y * 0xC2B2AE3Du ^ salt * 0x27D4EB2Fu;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return h;
            }
        }

        GameObject Pick(Vector2Int k)
        {
            if (k == ToChunk(GameManager.I.playerStart) && content.startChunk) return content.startChunk;
            double r = (Hash(k, 1) / (double)uint.MaxValue) * totalWeight;
            foreach (var c in content.chunks)
            {
                if (!c.prefab) continue;
                r -= c.weight;
                if (r <= 0) return c.prefab;
            }
            return content.chunks.Count > 0 ? content.chunks[^1].prefab : null;
        }
    }
}
