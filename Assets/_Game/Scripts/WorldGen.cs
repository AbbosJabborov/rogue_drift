using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Endless procedural map: square chunks stream in around the player and out behind them.
    // Each chunk is one of a few block types (parking lot, warehouse, plaza, road) built from a per-run seed,
    // its visuals merged into one mesh per material so draw calls stay low on phones.
    public class WorldGen : MonoBehaviour
    {
        public static WorldGen I { get; private set; }

        public float chunkSize = 48f;
        public int loadRadius = 3;     // chunks each side kept loaded
        public int unloadRadius = 4;
        public int seed;               // 0 = random each run
        public float clearRadius = 20f; // kept empty around the start

        readonly Dictionary<Vector2Int, GameObject> chunks = new();
        readonly List<Light> lamps = new();
        Transform ground;
        float lampLevel = -1f;

        void Awake()
        {
            I = this;
            if (seed == 0) seed = Random.Range(1, 999999);
        }

        void Start()
        {
            var g = Prims.Part(transform, Prims.Cube, new Vector3(0, -0.5f, 0), new Vector3(chunkSize * (unloadRadius * 2 + 3), 1f, chunkSize * (unloadRadius * 2 + 3)), Palette.Asphalt, false, default, false);
            g.name = "Ground";
            g.AddComponent<BoxCollider>();
            ground = g.transform;
            var p = GameManager.I.playerStart;
            var c = ToChunk(p);
            for (int x = -loadRadius; x <= loadRadius; x++)
            for (int z = -loadRadius; z <= loadRadius; z++)
                Build(c + new Vector2Int(x, z));
        }

        Vector2Int ToChunk(Vector3 p) => new(Mathf.FloorToInt(p.x / chunkSize + 0.5f), Mathf.FloorToInt(p.z / chunkSize + 0.5f));

        void Update()
        {
            var player = GameManager.I.Player;
            if (!player) return;
            var pos = player.transform.position;
            var c = ToChunk(pos);
            ground.position = new Vector3(c.x * chunkSize, -0.5f, c.y * chunkSize);

            // build at most one chunk per frame, nearest first
            Vector2Int? best = null; int bestD = int.MaxValue;
            for (int x = -loadRadius; x <= loadRadius; x++)
            for (int z = -loadRadius; z <= loadRadius; z++)
            {
                var k = c + new Vector2Int(x, z);
                if (chunks.ContainsKey(k)) continue;
                int d = x * x + z * z;
                if (d < bestD) { bestD = d; best = k; }
            }
            if (best.HasValue) Build(best.Value);

            List<Vector2Int> drop = null;
            foreach (var k in chunks.Keys)
                if (Mathf.Abs(k.x - c.x) > unloadRadius || Mathf.Abs(k.y - c.y) > unloadRadius)
                    (drop ??= new()).Add(k);
            if (drop != null)
                foreach (var k in drop) { Destroy(chunks[k]); chunks.Remove(k); }
        }

        // 0 = full day, 1 = full night. Lamps fade in at dusk.
        public void SetNight(float night)
        {
            if (Mathf.Abs(night - lampLevel) < 0.02f) return;
            lampLevel = night;
            lamps.RemoveAll(l => !l);
            foreach (var l in lamps) { l.intensity = 14f * night; l.enabled = night > 0.05f; }
        }

        // ---------- chunk building ----------
        void Build(Vector2Int k)
        {
            var go = new GameObject($"Chunk {k.x},{k.y}");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(k.x * chunkSize, 0f, k.y * chunkSize);
            chunks[k] = go;
            var rng = new System.Random(seed ^ (k.x * 73856093) ^ (k.y * 19349663));
            var b = new ChunkBuilder(go.transform, rng);
            float h = chunkSize * 0.5f;

            bool start = Vector2.Distance(new Vector2(go.transform.position.x, go.transform.position.z),
                                          new Vector2(GameManager.I.playerStart.x, GameManager.I.playerStart.z)) < chunkSize * 0.75f;
            int type = start ? -1 : PickType(rng);

            // ground tint per block type
            Color tint = type == 1 ? Palette.ConcreteDark : type == 3 ? Palette.Asphalt : Palette.AsphaltLot;
            b.Box(new Vector3(0, 0.005f, 0), new Vector3(chunkSize - 2f, 0.01f, chunkSize - 2f), 0, tint, false, false, false);
            // curbs on block corners give every chunk something to crash into near the streets between blocks
            if (type >= 0)
                foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    if (rng.NextDouble() < 0.5)
                        b.Box(new Vector3(sx * (h - 2.5f), 0.4f, sz * (h - 2.5f)), new Vector3(1.6f, 0.8f, 1.6f), 0, Palette.Concrete, true, true, true);

            switch (type)
            {
                case -1: Lot(b, rng, h, false); break;
                case 0: Lot(b, rng, h, true); break;
                case 1: Warehouse(b, rng, h); break;
                case 2: Plaza(b, rng, h); break;
                default: Road(b, rng, h); break;
            }
            b.Finish();
        }

        static int PickType(System.Random rng)
        {
            double r = rng.NextDouble();
            return r < 0.38 ? 0 : r < 0.6 ? 1 : r < 0.8 ? 2 : 3;
        }

        void Lot(ChunkBuilder b, System.Random rng, float h, bool props)
        {
            foreach (var z in new[] { -h * 0.45f, h * 0.45f })
            {
                for (float x = -h + 4f; x <= h - 4f; x += 4.5f)
                    b.Box(new Vector3(x, 0.02f, z), new Vector3(0.22f, 0.01f, 5f), 0, Palette.LotLine, false, false, false);
                if (!props) continue;
                // parked cars: solid obstacles enemies smash into
                for (float x = -h + 6.25f; x <= h - 6f; x += 4.5f)
                    if (rng.NextDouble() < 0.28) ParkedCar(b, rng, new Vector3(x, 0, z));
            }
            if (!props) return;
            if (rng.NextDouble() < 0.6) BarrierLine(b, new Vector3(Rand(rng, -8, 8), 0, Rand(rng, -6, 6)), rng.NextDouble() < 0.5 ? 0 : 90, rng.Next(2, 4));
            Lamp(b, new Vector3(Rand(rng, -h + 6, h - 6), 0, Rand(rng, -3, 3)));
            Barrels(b, rng, h, rng.Next(0, 3));
        }

        void Warehouse(ChunkBuilder b, System.Random rng, float h)
        {
            float w = Rand(rng, 18, 28), d = Rand(rng, 16, 26), ht = Rand(rng, 3.5f, 6f);
            var c = new Vector3(Rand(rng, -4, 4), 0, Rand(rng, -4, 4));
            Color wall = rng.NextDouble() < 0.5 ? Palette.Concrete : Palette.Van * 0.6f + Palette.Concrete * 0.4f;
            b.Box(c + new Vector3(0, ht / 2, 0), new Vector3(w, ht, d), 0, wall, true, true, true);
            b.Box(c + new Vector3(0, ht + 0.15f, 0), new Vector3(w + 0.6f, 0.3f, d + 0.6f), 0, Palette.ConcreteDark, false, false, true);
            b.Box(c + new Vector3(0, ht + 0.6f, Rand(rng, -d / 4, d / 4)), new Vector3(3f, 1f, 2.5f), 0, Palette.ConcreteDark, false, false, true);
            // loading-dock stripes
            for (int i = 0; i < 3; i++)
                b.Box(c + new Vector3(-w / 3 + i * w / 3, 1.2f, -d / 2 - 0.05f), new Vector3(3f, 2.4f, 0.1f), 0, Palette.Hazard, false, false, false);
            Barrels(b, rng, h, rng.Next(1, 4));
        }

        void Plaza(ChunkBuilder b, System.Random rng, float h)
        {
            int n = rng.Next(3, 6);
            for (int i = 0; i < n; i++)
            {
                float s = Rand(rng, 3, 6);
                b.Box(new Vector3(Rand(rng, -h + 6, h - 6), 1.4f, Rand(rng, -h + 6, h - 6)), new Vector3(s, 2.8f, s), (float)rng.NextDouble() * 90f, Palette.Concrete, true, true, true);
            }
            Lamp(b, new Vector3(0, 0, 0));
            for (int i = 0; i < rng.Next(4, 10); i++)
                Cone(new Vector3(Rand(rng, -h + 4, h - 4), 0, Rand(rng, -h + 4, h - 4)) + b.root.position, b.root);
            Barrels(b, rng, h, rng.Next(1, 4));
        }

        void Road(ChunkBuilder b, System.Random rng, float h)
        {
            bool alongX = rng.NextDouble() < 0.5;
            float yaw = alongX ? 90f : 0f;
            var rot = Quaternion.Euler(0, yaw, 0);
            for (float t = -h + 3f; t <= h - 3f; t += 6f)
                b.Box(rot * new Vector3(0, 0.02f, t), new Vector3(0.3f, 0.01f, 3f), yaw, Palette.LotLine, false, false, false);
            BarrierLine(b, rot * new Vector3(-9f, 0, Rand(rng, -8, 8)), yaw, rng.Next(2, 5));
            BarrierLine(b, rot * new Vector3(9f, 0, Rand(rng, -8, 8)), yaw, rng.Next(2, 5));
            Lamp(b, rot * new Vector3(-13f, 0, Rand(rng, -h + 6, h - 6)));
            Barrels(b, rng, h, rng.Next(0, 3));
        }

        // ---------- props ----------
        static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        void ParkedCar(ChunkBuilder b, System.Random rng, Vector3 p)
        {
            Color[] cols = { Palette.Concrete, Palette.PlayerTrim * 0.7f, Palette.Van * 0.55f, Palette.Glass * 2f };
            var c = cols[rng.Next(cols.Length)];
            b.Box(p + new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.7f, 3.9f), 0, c, true, true, true);
            b.Box(p + new Vector3(0, 1.22f, -0.2f), new Vector3(1.5f, 0.5f, 1.8f), 0, Palette.Glass, false, false, true);
        }

        void BarrierLine(ChunkBuilder b, Vector3 center, float yaw, int segments)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            const float len = 6f, gap = 0.6f;
            float total = segments * len + (segments - 1) * gap;
            for (int i = 0; i < segments; i++)
            {
                float x = -total / 2 + len / 2 + i * (len + gap);
                var pos = center + rot * new Vector3(x, 0.55f, 0);
                b.Box(pos, new Vector3(len, 1.1f, 1f), yaw, Palette.Concrete, true, true, true);
                b.Box(pos + new Vector3(0, 0.15f, 0), new Vector3(len + 0.02f, 0.2f, 1.02f), yaw, Palette.Hazard, false, false, false);
            }
        }

        void Lamp(ChunkBuilder b, Vector3 p)
        {
            b.Cyl(p + new Vector3(0, 4f, 0), new Vector3(0.6f, 4f, 0.6f), Palette.ConcreteDark, true, true);
            b.Box(p + new Vector3(0, 8.1f, 0), new Vector3(1.6f, 0.3f, 1.6f), 0, Palette.LampLight, false, false, false, true);
            var lgo = new GameObject("LampLight");
            lgo.transform.SetParent(b.root, false);
            lgo.transform.localPosition = p + new Vector3(0, 7.5f, 0);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.LampLight;
            l.range = 28f;
            l.intensity = 14f * Mathf.Max(lampLevel, 0f);
            l.enabled = lampLevel > 0.05f;
            l.shadows = LightShadows.None;
            lamps.Add(l);
        }

        void Barrels(ChunkBuilder b, System.Random rng, float h, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = b.root.position + new Vector3(Rand(rng, -h + 3, h - 3), 0, Rand(rng, -h + 3, h - 3));
                if (Physics.CheckSphere(p + Vector3.up * 2.2f, 2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (b.Overlaps(p, 2f)) continue;
                Barrel.Spawn(p).transform.SetParent(b.root, true);
            }
        }

        static void Cone(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.7f, 1f, 0.7f); bc.center = new Vector3(0, 0.5f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.08f; rb.linearDamping = 0.6f; rb.angularDamping = 0.6f;
            Prims.Part(go.transform, Prims.Cube, new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.8f), Palette.Cone, false, default, false);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.14f, 0.5f), Palette.Cone);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.62f, 0), new Vector3(0.34f, 0.14f, 0.34f), Palette.PlayerTrim);
            Prims.Part(go.transform, Prims.Cylinder, new Vector3(0, 0.85f, 0), new Vector3(0.2f, 0.14f, 0.2f), Palette.Cone);
        }
    }

    // Collects boxes/cylinders for one chunk, then merges them into one mesh per material.
    public class ChunkBuilder
    {
        public readonly Transform root;
        readonly Dictionary<(Material, bool), List<CombineInstance>> groups = new();
        readonly List<Bounds> solids = new();

        public ChunkBuilder(Transform root, System.Random rng) { this.root = root; }

        public bool Overlaps(Vector3 worldPos, float r)
        {
            var local = worldPos - root.position;
            foreach (var s in solids)
            {
                var e = s; e.Expand(r * 2f);
                if (e.Contains(new Vector3(local.x, s.center.y, local.z))) return true;
            }
            return false;
        }

        public void Box(Vector3 pos, Vector3 size, float yaw, Color c, bool collider, bool hazard, bool shadows, bool emissive = false)
            => Add(Prims.Cube, pos, size, yaw, c, collider, hazard, shadows, emissive, false);

        public void Cyl(Vector3 pos, Vector3 scale, Color c, bool collider, bool hazard)
            => Add(Prims.Cylinder, pos, scale, 0, c, collider, hazard, true, false, true);

        void Add(Mesh mesh, Vector3 pos, Vector3 size, float yaw, Color c, bool collider, bool hazard, bool shadows, bool emissive, bool cyl)
        {
            var m = Palette.Mat(c, emissive);
            if (!groups.TryGetValue((m, shadows), out var list)) groups[(m, shadows)] = list = new();
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), size) });
            if (!collider) return;
            var go = new GameObject(hazard ? "Solid" : "Collider");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (cyl)
            {
                var cc = go.AddComponent<CapsuleCollider>();
                cc.radius = size.x * 0.5f; cc.height = size.y * 2f;
            }
            else go.AddComponent<BoxCollider>().size = size;
            if (hazard) go.AddComponent<Hazard>();
            solids.Add(new Bounds(pos, new Vector3(Mathf.Max(size.x, size.z), size.y, Mathf.Max(size.x, size.z))));
        }

        public void Finish()
        {
            foreach (var kv in groups)
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject("Mesh");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key.Item1;
                r.shadowCastingMode = kv.Key.Item2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<MeshOwner>().mesh = mesh;
            }
        }
    }

    // Frees a generated mesh when its chunk unloads.
    public class MeshOwner : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
