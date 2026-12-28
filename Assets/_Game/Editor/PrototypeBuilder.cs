using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SmashyDawn.EditorTools
{
    // One-time generator for the prototype's content. It writes normal assets you then edit by hand:
    //   Materials/M_*.mat   Prefabs/Cars, Props, Fx, Pickups   Prefabs/Chunks/*.prefab (map pieces)
    //   Content.asset (what the game spawns)   Scenes/NightLot.unity (camera, lights, HUD canvas)
    // Existing assets are kept: "Generate Missing Content" only fills gaps. "Force Regenerate" overwrites everything.
    public static class PrototypeBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/NightLot.unity";
        const string ContentPath = Root + "/Content.asset";
        const float Chunk = 48f;

        static bool force;
        static Mesh cubeMesh, cylMesh, sphereMesh;
        static Material particleMat;

        [MenuItem("Smashy Dawn/Generate Missing Content")]
        public static string GenerateMissing() { force = false; return Run(); }

        [MenuItem("Smashy Dawn/Force Regenerate All Content (overwrites edits)")]
        public static string ForceRegenerate()
        {
            if (!EditorUtility.DisplayDialog("Regenerate content",
                    "Overwrite all generated prefabs, materials, chunks and the scene? Your edits to them will be lost.", "Overwrite", "Cancel"))
                return "cancelled";
            return ForceRegenerateNoPrompt();
        }

        public static string ForceRegenerateNoPrompt() { force = true; return Run(); }

        static string Run()
        {
            foreach (var d in new[] { "Materials", "Meshes", "Scenes", "Settings", "UI", "Prefabs/Cars", "Prefabs/Props", "Prefabs/Fx", "Prefabs/Pickups", "Prefabs/Chunks" })
                Directory.CreateDirectory($"{Root}/{d}");
            AssetDatabase.Refresh();
            matCache.Clear();
            cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            cylMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

            var content = AssetDatabase.LoadAssetAtPath<GameContent>(ContentPath);
            if (!content) { content = ScriptableObject.CreateInstance<GameContent>(); AssetDatabase.CreateAsset(content, ContentPath); }

            particleMat = MakeMat("M_Particle", Color.white, false, "Universal Render Pipeline/Particles/Unlit");
            content.wreckMaterial = M("Wreck", Palette.Wreck);

            // effects
            content.sparks = Fx("FxSparks", 0.12f, 0.25f, 6f, 16f, 0.2f, 0.45f, 2f, Palette.Spark, Palette.Headlight, Palette.Fire);
            content.debris = Fx("FxDebris", 0.25f, 0.6f, 6f, 16f, 0.5f, 1.0f, 3f, Palette.Concrete, Palette.ConcreteDark, Palette.Smoke);
            content.flash = Fx("FxFlash", 0.8f, 1.6f, 4f, 12f, 0.25f, 0.5f, -0.4f, Palette.Fire, Palette.Spark, Palette.Taillight);
            content.smoke = Fx("FxSmoke", 1f, 2f, 1f, 3f, 0.8f, 1.6f, -0.3f, Palette.Smoke, Palette.ConcreteDark, Palette.Asphalt);
            var fire = Fx("FxFire", 0.3f, 0.7f, 1.5f, 3.5f, 0.4f, 0.8f, -0.6f, Palette.Fire, Palette.Spark, Palette.Smoke, true);
            content.ring = Prefab("Fx/HornRing", () =>
            {
                var g = Part(null, cylMesh, Vector3.zero, new Vector3(1, 0.02f, 1), M("Horn", Palette.Horn, true), false);
                g.AddComponent<RingPulse>(); return g;
            });

            // pickups / weapons
            content.scrap = Prefab("Pickups/Scrap", () =>
            {
                var g = new GameObject("Scrap");
                Part(g.transform, cubeMesh, Vector3.zero, Vector3.one * 0.55f, M("Scrap", Palette.Scrap, true), false);
                g.AddComponent<Scrap>(); return g;
            }).GetComponent<Scrap>();
            content.mine = Prefab("Pickups/Mine", () =>
            {
                var g = new GameObject("Mine");
                var c = g.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1.6f; c.center = new Vector3(0, 0.6f, 0);
                Part(g.transform, cylMesh, new Vector3(0, 0.12f, 0), new Vector3(1.1f, 0.12f, 1.1f), M("ConcreteDark", Palette.ConcreteDark), true);
                Part(g.transform, sphereMesh, new Vector3(0, 0.3f, 0), Vector3.one * 0.35f, M("MineLight", Palette.Mine, true), false);
                g.AddComponent<Mine>(); return g;
            }).GetComponent<Mine>();
            content.oilSlick = Prefab("Pickups/OilSlick", () =>
            {
                var g = new GameObject("OilSlick");
                var c = g.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1f; c.center = new Vector3(0, 0.6f, 0);
                var disc = Part(g.transform, cylMesh, Vector3.zero, new Vector3(2f, 0.01f, 2f), M("Oil", Palette.Oil), false);
                g.AddComponent<OilSlick>().disc = disc.transform; return g;
            }).GetComponent<OilSlick>();

            // cars
            var carPhys = PhysMat();
            var starter = Car("Player", CarKind.Player, carPhys, fire).GetComponent<PlayerCar>();
            if (content.cars.Count == 0) content.cars.Add(starter);
            content.chaser = Car("Chaser", CarKind.Chaser, carPhys, fire).GetComponent<EnemyCar>();
            content.van = Car("Van", CarKind.Van, carPhys, fire).GetComponent<EnemyCar>();
            content.interceptor = Car("Interceptor", CarKind.Interceptor, carPhys, fire).GetComponent<EnemyCar>();

            // props
            var props = new Props
            {
                barrel = Prop("Barrel", BuildBarrel),
                cone = Prop("Cone", BuildCone),
                barrier = Prop("Barrier", BuildBarrier),
                parkedCar = Prop("ParkedCar", () => BuildParkedCar(M("ParkedGrey", Palette.Concrete))),
                parkedCarB = Prop("ParkedCarB", () => BuildParkedCar(M("ParkedWhite", Palette.PlayerTrim * 0.8f))),
                lamp = Prop("LampPost", BuildLamp),
                block = Prop("ConcreteBlock", BuildBlock),
            };

            // map chunks
            content.startChunk = ChunkPrefab("Chunk_Start", 1, (c, r) => Lot(c, r, props, false));
            content.chunks = new List<ChunkEntry>();
            void Add(string n, int seed, float w, System.Action<Transform, System.Random> fill) =>
                content.chunks.Add(new ChunkEntry { prefab = ChunkPrefab(n, seed, fill), weight = w });
            Add("Chunk_Lot_A", 11, 1f, (c, r) => Lot(c, r, props, true));
            Add("Chunk_Lot_B", 12, 1f, (c, r) => Lot(c, r, props, true));
            Add("Chunk_Lot_C", 13, 1f, (c, r) => Lot(c, r, props, true));
            Add("Chunk_Open_A", 14, 1f, (c, r) => Lot(c, r, props, false));
            Add("Chunk_Warehouse_A", 21, 0.8f, (c, r) => Warehouse(c, r, props));
            Add("Chunk_Warehouse_B", 22, 0.8f, (c, r) => Warehouse(c, r, props));
            Add("Chunk_Plaza_A", 31, 0.7f, (c, r) => Plaza(c, r, props));
            Add("Chunk_Plaza_B", 32, 0.7f, (c, r) => Plaza(c, r, props));
            Add("Chunk_Road_A", 41, 0.8f, (c, r) => Road(c, r, props));
            Add("Chunk_Road_B", 42, 0.8f, (c, r) => Road(c, r, props));

            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();

            if (force || !File.Exists(ScenePath)) BuildScene(content);
            AssetDatabase.SaveAssets();
            return "ok";
        }

        // ---------- generic asset helpers ----------
        static GameObject Prefab(string path, System.Func<GameObject> build)
        {
            string full = $"{Root}/Prefabs/{path}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(full);
            if (existing && !force) return existing;
            var go = build();
            go.name = Path.GetFileName(path);
            var saved = PrefabUtility.SaveAsPrefabAsset(go, full);
            Object.DestroyImmediate(go);
            return saved;
        }

        static readonly Dictionary<string, Material> matCache = new();

        static Material M(string name, Color c, bool emissive = false) => MakeMat("M_" + name, c, emissive, "Universal Render Pipeline/Lit");

        static Material MakeMat(string name, Color c, bool emissive, string shaderName)
        {
            if (matCache.TryGetValue(name, out var cached) && cached) return cached;
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m && !force) return matCache[name] = m;
            var shader = Shader.Find(shaderName);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 2.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return matCache[name] = m;
        }

        static PhysicsMaterial PhysMat()
        {
            const string path = Root + "/Settings/CarPhysics.physicMaterial";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm) return pm;
            pm = new PhysicsMaterial("Car")
            {
                bounciness = 0.35f, dynamicFriction = 0.1f, staticFriction = 0.1f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Maximum
            };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }

        static GameObject Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat, bool shadows, Vector3 euler = default)
        {
            var g = new GameObject(mesh.name);
            if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        // ---------- effects ----------
        static ParticleSystem Fx(string name, float sizeMin, float sizeMax, float speedMin, float speedMax,
            float lifeMin, float lifeMax, float gravity, Color a, Color b, Color end, bool loop = false)
        {
            return Prefab("Fx/" + name, () =>
            {
                var go = new GameObject(name);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = loop;
                main.playOnAwake = false;
                main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
                main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(a, b);
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = loop ? 64 : 1500;
                var em = ps.emission; em.rateOverTime = loop ? 14f : 0f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = loop ? 0.6f : 0.3f;
                var sol = ps.sizeOverLifetime; sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(end, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                col.color = g;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = cubeMesh;
                r.sharedMaterial = particleMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                return go;
            }).GetComponent<ParticleSystem>();
        }

        // ---------- cars ----------
        static GameObject Car(string name, CarKind kind, PhysicsMaterial phys, ParticleSystem firePrefab)
        {
            return Prefab("Cars/" + name, () =>
            {
                var go = new GameObject(name);
                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.linearDamping = 0.1f;
                rb.angularDamping = 3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                var size = CarVisual(go.transform, kind);
                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(size.x, 1f, size.z);
                col.center = new Vector3(0f, 0.65f, 0f); // floats above the ground collider: no ground friction
                col.sharedMaterial = phys;
                var body = go.AddComponent<CarBody>();

                if (kind == CarKind.Player)
                {
                    rb.mass = 1.4f;
                    body.maxSpeed = 22f; body.accel = 34f; body.turnRate = 165f; body.grip = 4.2f;
                    var p = go.AddComponent<PlayerCar>();
                    p.body = body;
                    var lgo = new GameObject("Headlight");
                    lgo.transform.SetParent(go.transform, false);
                    lgo.transform.localPosition = new Vector3(0, 2.2f, 1.2f);
                    lgo.transform.localRotation = Quaternion.Euler(28f, 0, 0);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Spot; l.color = Palette.Headlight;
                    l.range = 26f; l.spotAngle = 70f; l.intensity = 60f; l.shadows = LightShadows.None;
                    var so = new SerializedObject(p);
                    so.FindProperty("visual").objectReferenceValue = go.transform.Find("Visual");
                    so.FindProperty("headlight").objectReferenceValue = l;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    return go;
                }

                var e = go.AddComponent<EnemyCar>();
                e.kind = kind; e.body = body;
                switch (kind)
                {
                    case CarKind.Van:
                        rb.mass = 3.5f; body.maxSpeed = 12.5f; body.accel = 14f; body.turnRate = 95f; body.grip = 3.5f;
                        e.baseHp = 5; e.money = 6; e.scrap = 3; break;
                    case CarKind.Interceptor:
                        rb.mass = 1.2f; body.maxSpeed = 21f; body.accel = 24f; body.turnRate = 165f; body.grip = 2.8f;
                        e.baseHp = 2; e.money = 4; e.scrap = 2; break;
                    default:
                        rb.mass = 1.4f; body.maxSpeed = 15.5f; body.accel = 18f; body.turnRate = 140f; body.grip = 2.0f;
                        e.baseHp = 2; e.money = 2; e.scrap = 1; break;
                }
                var fire = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab.gameObject, go.transform);
                fire.transform.localPosition = new Vector3(0, 1.1f, 0.6f);
                go.AddComponent<Wreck>().fire = fire.GetComponent<ParticleSystem>();
                return go;
            });
        }

        static Vector3 CarVisual(Transform root, CarKind kind)
        {
            var v = new GameObject("Visual").transform;
            v.SetParent(root, false);
            Material body, trim;
            Vector3 bodySize, cabinSize; float cabinZ, rideH;
            switch (kind)
            {
                case CarKind.Van:
                    body = M("Van", Palette.Van); trim = M("ConcreteDark", Palette.ConcreteDark);
                    bodySize = new Vector3(2.4f, 1.5f, 5f); cabinSize = new Vector3(2.2f, 0.7f, 1.3f); cabinZ = 1.4f; rideH = 0.95f; break;
                case CarKind.Interceptor:
                    body = M("Interceptor", Palette.Interceptor); trim = M("Tire", Palette.Tire);
                    bodySize = new Vector3(1.9f, 0.5f, 4.4f); cabinSize = new Vector3(1.4f, 0.42f, 1.5f); cabinZ = -0.4f; rideH = 0.55f; break;
                case CarKind.Player:
                    body = M("Player", Palette.Player); trim = M("PlayerTrim", Palette.PlayerTrim);
                    bodySize = new Vector3(2f, 0.65f, 3.8f); cabinSize = new Vector3(1.6f, 0.55f, 1.8f); cabinZ = -0.3f; rideH = 0.6f; break;
                default:
                    body = M("Chaser", Palette.Chaser); trim = M("ConcreteDark", Palette.ConcreteDark);
                    bodySize = new Vector3(2f, 0.7f, 4f); cabinSize = new Vector3(1.6f, 0.55f, 1.9f); cabinZ = -0.2f; rideH = 0.62f; break;
            }
            var glass = M("Glass", Palette.Glass);
            Part(v, cubeMesh, new Vector3(0, rideH, 0), bodySize, body, true);
            Part(v, cubeMesh, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y * 0.5f, cabinZ), cabinSize, glass, true);
            Part(v, cubeMesh, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y + 0.04f, cabinZ), new Vector3(cabinSize.x * 0.9f, 0.08f, cabinSize.z * 0.85f), body, true);
            if (kind == CarKind.Player)
                Part(v, cubeMesh, new Vector3(0, rideH + bodySize.y * 0.5f + 0.01f, 0.2f), new Vector3(0.45f, 0.04f, bodySize.z * 0.98f), trim, false);
            if (kind == CarKind.Interceptor)
                Part(v, cubeMesh, new Vector3(0, rideH + 0.55f, -bodySize.z * 0.5f + 0.2f), new Vector3(bodySize.x, 0.08f, 0.45f), trim, true);
            if (kind == CarKind.Chaser)
                Part(v, cubeMesh, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y + 0.14f, cabinZ), new Vector3(0.9f, 0.14f, 0.3f), M("Taillight", Palette.Taillight, true), false);

            float wx = bodySize.x * 0.5f, wz = bodySize.z * 0.32f, ws = kind == CarKind.Van ? 0.95f : 0.8f;
            var tire = M("Tire", Palette.Tire);
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Part(v, cylMesh, new Vector3(sx * wx, 0.42f, sz * wz), new Vector3(ws, 0.14f, ws), tire, true, new Vector3(0, 0, 90));
            float fz = bodySize.z * 0.5f;
            foreach (var sx in new[] { -1f, 1f })
            {
                Part(v, cubeMesh, new Vector3(sx * bodySize.x * 0.33f, rideH + 0.1f, fz), new Vector3(0.45f, 0.18f, 0.06f), M("Headlight", Palette.Headlight, true), false);
                Part(v, cubeMesh, new Vector3(sx * bodySize.x * 0.36f, rideH + 0.1f, -fz), new Vector3(0.4f, 0.16f, 0.06f), M("Taillight", Palette.Taillight, true), false);
            }
            return bodySize;
        }

        // ---------- props ----------
        class Props { public GameObject barrel, cone, barrier, parkedCar, parkedCarB, lamp, block; }

        static GameObject Prop(string name, System.Func<GameObject> build) => Prefab("Props/" + name, build);

        static T Trigger<T>(GameObject g) where T : Collider { var c = g.AddComponent<T>(); c.isTrigger = true; return c; }

        static GameObject BuildBarrel()
        {
            var g = new GameObject();
            var c = Trigger<CapsuleCollider>(g); c.radius = 0.75f; c.height = 1.6f; c.center = new Vector3(0, 0.8f, 0);
            Part(g.transform, cylMesh, new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.75f, 1.3f), M("Barrel", Palette.Barrel, true), true);
            var band = M("BarrelBand", Palette.BarrelBand);
            Part(g.transform, cylMesh, new Vector3(0, 0.95f, 0), new Vector3(1.34f, 0.08f, 1.34f), band, false);
            Part(g.transform, cylMesh, new Vector3(0, 0.45f, 0), new Vector3(1.34f, 0.08f, 1.34f), band, false);
            g.AddComponent<Barrel>();
            return g;
        }

        static GameObject BuildCone()
        {
            var g = new GameObject();
            var c = Trigger<BoxCollider>(g); c.size = new Vector3(0.8f, 1f, 0.8f); c.center = new Vector3(0, 0.5f, 0);
            var cone = M("Cone", Palette.Cone);
            Part(g.transform, cubeMesh, new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.8f), cone, false);
            Part(g.transform, cylMesh, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.14f, 0.5f), cone, true);
            Part(g.transform, cylMesh, new Vector3(0, 0.62f, 0), new Vector3(0.34f, 0.14f, 0.34f), M("PlayerTrim", Palette.PlayerTrim), true);
            Part(g.transform, cylMesh, new Vector3(0, 0.85f, 0), new Vector3(0.2f, 0.14f, 0.2f), cone, true);
            var b = g.AddComponent<Breakable>(); b.slowdown = 0.97f; b.debris = 4;
            return g;
        }

        static GameObject BuildBarrier()
        {
            var g = new GameObject();
            var c = Trigger<BoxCollider>(g); c.size = new Vector3(6f, 1.1f, 1f); c.center = new Vector3(0, 0.55f, 0);
            Part(g.transform, cubeMesh, new Vector3(0, 0.55f, 0), new Vector3(6f, 1.1f, 1f), M("Concrete", Palette.Concrete), true);
            Part(g.transform, cubeMesh, new Vector3(0, 0.7f, 0), new Vector3(6.02f, 0.2f, 1.02f), M("HazardStripe", Palette.Hazard), false);
            var b = g.AddComponent<Breakable>(); b.slowdown = 0.85f; b.debris = 14;
            return g;
        }

        static GameObject BuildParkedCar(Material paint)
        {
            var g = new GameObject();
            var c = Trigger<BoxCollider>(g); c.size = new Vector3(1.9f, 1.2f, 3.9f); c.center = new Vector3(0, 0.65f, 0);
            Part(g.transform, cubeMesh, new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.7f, 3.9f), paint, true);
            Part(g.transform, cubeMesh, new Vector3(0, 1.22f, -0.2f), new Vector3(1.5f, 0.5f, 1.8f), M("Glass", Palette.Glass), true);
            var tire = M("Tire", Palette.Tire);
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Part(g.transform, cylMesh, new Vector3(sx * 0.95f, 0.42f, sz * 1.25f), new Vector3(0.8f, 0.14f, 0.8f), tire, false, new Vector3(0, 0, 90));
            var b = g.AddComponent<Breakable>(); b.slowdown = 0.75f; b.debris = 16;
            return g;
        }

        static GameObject BuildLamp()
        {
            var g = new GameObject();
            var c = Trigger<CapsuleCollider>(g); c.radius = 0.4f; c.height = 8f; c.center = new Vector3(0, 4f, 0);
            Part(g.transform, cylMesh, new Vector3(0, 4f, 0), new Vector3(0.6f, 4f, 0.6f), M("ConcreteDark", Palette.ConcreteDark), true);
            Part(g.transform, cubeMesh, new Vector3(0, 8.1f, 0), new Vector3(1.6f, 0.3f, 1.6f), M("LampHead", Palette.LampLight, true), false);
            var lgo = new GameObject("LampLight");
            lgo.transform.SetParent(g.transform, false);
            lgo.transform.localPosition = new Vector3(0, 7.5f, 0);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = Palette.LampLight; l.range = 28f; l.intensity = 14f; l.shadows = LightShadows.None;
            var b = g.AddComponent<Breakable>(); b.slowdown = 0.9f; b.debris = 8;
            return g;
        }

        // Solid: enemies crash into these.
        static GameObject BuildBlock()
        {
            var g = new GameObject();
            var col = g.AddComponent<BoxCollider>(); col.size = new Vector3(5f, 2.8f, 5f); col.center = new Vector3(0, 1.4f, 0);
            Part(g.transform, cubeMesh, new Vector3(0, 1.4f, 0), new Vector3(5f, 2.8f, 5f), M("Concrete", Palette.Concrete), true);
            Part(g.transform, cubeMesh, new Vector3(0, 2.2f, 0), new Vector3(5.06f, 0.3f, 5.06f), M("HazardStripe", Palette.Hazard), false);
            g.AddComponent<Hazard>();
            return g;
        }

        // ---------- chunks ----------
        class ChunkCtx
        {
            public Transform root;
            public readonly Dictionary<Material, List<CombineInstance>> flat = new();
            public readonly List<Bounds> taken = new();

            public void Flat(Vector3 pos, Vector3 size, float yaw, Material m)
            {
                if (!flat.TryGetValue(m, out var l)) flat[m] = l = new();
                l.Add(new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), size) });
            }

            public bool Free(Vector3 p, float r)
            {
                foreach (var b in taken) { var e = b; e.Expand(r * 2f); if (e.Contains(new Vector3(p.x, b.center.y, p.z))) return false; }
                return true;
            }

            public GameObject Put(GameObject prefab, Vector3 pos, float yaw, Vector3 footprint)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                g.transform.localPosition = pos;
                g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                taken.Add(new Bounds(pos + Vector3.up, new Vector3(Mathf.Abs(footprint.x), 2f, Mathf.Abs(footprint.z))));
                return g;
            }
        }

        static ChunkCtx current;

        static GameObject ChunkPrefab(string name, int seed, System.Action<Transform, System.Random> fill)
        {
            string full = $"{Root}/Prefabs/Chunks/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(full);
            if (existing && !force) return existing;
            var go = new GameObject(name);
            current = new ChunkCtx { root = go.transform };
            fill(go.transform, new System.Random(seed));

            // flat markings (ground tile, painted lines) are baked into one mesh per material
            var markings = new GameObject("Markings");
            markings.transform.SetParent(go.transform, false);
            int i = 0;
            foreach (var kv in current.flat)
            {
                var mesh = new Mesh { name = $"{name}_{kv.Key.name}" };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                string mp = $"{Root}/Meshes/{name}_{i++}.asset";
                AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(mesh, mp);
                var mg = new GameObject(kv.Key.name.Replace("M_", ""));
                mg.transform.SetParent(markings.transform, false);
                mg.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = mg.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(go, full);
            Object.DestroyImmediate(go);
            return saved;
        }

        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        const float H = Chunk * 0.5f;

        static void Ground(Color c, string matName) => current.Flat(new Vector3(0, 0.005f, 0), new Vector3(Chunk - 2f, 0.01f, Chunk - 2f), 0, M(matName, c));

        static void Lot(Transform root, System.Random rng, Props p, bool props)
        {
            Ground(Palette.AsphaltLot, "Lot");
            var line = M("LotLine", Palette.LotLine);
            foreach (var z in new[] { -H * 0.45f, H * 0.45f })
            {
                for (float x = -H + 4f; x <= H - 4f; x += 4.5f)
                    current.Flat(new Vector3(x, 0.02f, z), new Vector3(0.22f, 0.01f, 5f), 0, line);
                if (!props) continue;
                for (float x = -H + 6.25f; x <= H - 6f; x += 4.5f)
                    if (rng.NextDouble() < 0.15)
                        current.Put(rng.NextDouble() < 0.5 ? p.parkedCar : p.parkedCarB, new Vector3(x, 0, z), rng.NextDouble() < 0.5 ? 0 : 180, new Vector3(2, 1, 4));
            }
            current.Put(p.lamp, new Vector3(R(rng, -H + 6, H - 6), 0, R(rng, -3, 3)), 0, Vector3.one);
            if (!props) return;
            if (rng.NextDouble() < 0.35) Barriers(p, new Vector3(R(rng, -8, 8), 0, R(rng, -5, 5)), rng.NextDouble() < 0.5 ? 0 : 90, rng.Next(1, 3));
            Barrels(rng, p, rng.Next(0, 2));
        }

        static void Warehouse(Transform root, System.Random rng, Props p)
        {
            Ground(Palette.ConcreteDark, "Pavement");
            float w = R(rng, 16, 24), d = R(rng, 14, 20), ht = R(rng, 3.5f, 6f);
            var c = new Vector3(R(rng, -4, 4), 0, R(rng, -4, 4));
            var b = new GameObject("Warehouse");
            b.transform.SetParent(root, false);
            b.transform.localPosition = c;
            var col = b.AddComponent<BoxCollider>(); col.size = new Vector3(w, ht, d); col.center = new Vector3(0, ht / 2, 0);
            b.AddComponent<Hazard>();
            bool grey = rng.NextDouble() < 0.5;
            Part(b.transform, cubeMesh, new Vector3(0, ht / 2, 0), new Vector3(w, ht, d), grey ? M("WallGrey", Palette.Concrete) : M("WallViolet", Palette.Van * 0.6f + Palette.Concrete * 0.4f), true);
            Part(b.transform, cubeMesh, new Vector3(0, ht + 0.15f, 0), new Vector3(w + 0.6f, 0.3f, d + 0.6f), M("ConcreteDark", Palette.ConcreteDark), true);
            Part(b.transform, cubeMesh, new Vector3(0, ht + 0.6f, R(rng, -d / 4, d / 4)), new Vector3(3f, 1f, 2.5f), M("ConcreteDark", Palette.ConcreteDark), true);
            for (int i = 0; i < 3; i++)
                Part(b.transform, cubeMesh, new Vector3(-w / 3 + i * w / 3, 1.2f, -d / 2 - 0.05f), new Vector3(3f, 2.4f, 0.1f), M("HazardStripe", Palette.Hazard), false);
            current.taken.Add(new Bounds(c + Vector3.up, new Vector3(w, 2, d)));
            Barrels(rng, p, rng.Next(1, 3));
        }

        static void Plaza(Transform root, System.Random rng, Props p)
        {
            Ground(Palette.AsphaltLot, "Lot");
            int n = rng.Next(2, 4);
            for (int i = 0; i < n; i++)
            {
                var pos = new Vector3(R(rng, -H + 8, H - 8), 0, R(rng, -H + 8, H - 8));
                if (current.Free(pos, 4f)) current.Put(p.block, pos, (float)rng.NextDouble() * 90f, new Vector3(6, 1, 6));
            }
            current.Put(p.lamp, Vector3.zero, 0, Vector3.one);
            int cones = rng.Next(4, 8);
            for (int i = 0; i < cones; i++)
            {
                var pos = new Vector3(R(rng, -H + 4, H - 4), 0, R(rng, -H + 4, H - 4));
                if (current.Free(pos, 1f)) current.Put(p.cone, pos, 0, Vector3.one);
            }
            Barrels(rng, p, 1);
        }

        static void Road(Transform root, System.Random rng, Props p)
        {
            Ground(Palette.Asphalt, "Road");
            var line = M("LotLine", Palette.LotLine);
            for (float t = -H + 3f; t <= H - 3f; t += 6f)
                current.Flat(new Vector3(0, 0.02f, t), new Vector3(0.3f, 0.01f, 3f), 0, line);
            foreach (var x in new[] { -9f, 9f })
                if (rng.NextDouble() < 0.5) Barriers(p, new Vector3(x, 0, R(rng, -10, 10)), 90, rng.Next(1, 3));
            current.Put(p.lamp, new Vector3(-13f, 0, R(rng, -H + 6, H - 6)), 0, Vector3.one);
            Barrels(rng, p, rng.Next(0, 2));
        }

        static void Barriers(Props p, Vector3 center, float yaw, int segments)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            const float len = 6f, gap = 0.6f;
            float total = segments * len + (segments - 1) * gap;
            for (int i = 0; i < segments; i++)
            {
                var pos = center + rot * new Vector3(-total / 2 + len / 2 + i * (len + gap), 0, 0);
                current.Put(p.barrier, pos, yaw, rot * new Vector3(6, 1, 1));
            }
        }

        static void Barrels(System.Random rng, Props p, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var pos = new Vector3(R(rng, -H + 3, H - 3), 0, R(rng, -H + 3, H - 3));
                if (current.Free(pos, 2.5f)) current.Put(p.barrel, pos, 0, Vector3.one * 1.5f);
            }
        }

        // ---------- scene ----------
        static void BuildScene(GameContent content)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.NightAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 190f;
            RenderSettings.fogColor = Palette.NightSky;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.NightSky;
            cam.fieldOfView = 52f; cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            const float tilt = 46f, dist = 72f;
            var offset = new Vector3(0f, Mathf.Sin(tilt * Mathf.Deg2Rad) * dist, -Mathf.Cos(tilt * Mathf.Deg2Rad) * dist);
            var vcamGo = new GameObject("CM Chase Camera");
            vcamGo.transform.SetPositionAndRotation(offset, Quaternion.Euler(tilt, 0f, 0f));
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var lens = LensSettings.Default;
            lens.FieldOfView = 52f; lens.FarClipPlane = 500f; lens.NearClipPlane = 1f;
            vcam.Lens = lens;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = offset;
            var ts = follow.TrackerSettings;
            ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            ts.PositionDamping = new Vector3(0.35f, 0.35f, 0.35f);
            follow.TrackerSettings = ts;
            var listener = vcamGo.AddComponent<CinemachineImpulseListener>();
            listener.Gain = 1f; listener.Use2DDistance = true;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = MakeVolumeProfile();

            var gmGo = new GameObject("Game");
            var gm = gmGo.AddComponent<GameManager>();
            gm.content = content; gm.sun = sun; gm.cam = cam; gm.vcam = vcam; gm.playerStart = Vector3.zero;
            var imp = gmGo.AddComponent<CinemachineImpulseSource>();
            imp.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            imp.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            imp.ImpulseDefinition.ImpulseDuration = 0.22f;
            imp.DefaultVelocity = new Vector3(0.4f, -0.6f, 0.2f);
            gm.impulse = imp;
            gmGo.AddComponent<EnemySpawner>();

            var world = new GameObject("World").AddComponent<WorldGen>();
            var ground = Part(world.transform, cubeMesh, new Vector3(0, -0.5f, 0), new Vector3(Chunk * 11, 1f, Chunk * 11), M("Asphalt", Palette.Asphalt), false);
            ground.name = "Ground";
            ground.AddComponent<BoxCollider>();
            world.ground = ground.transform;

            BuildHud(gmGo.transform);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (a) { a.shadowDistance = 160f; EditorUtility.SetDirty(a); }
            }
        }

        static VolumeProfile MakeVolumeProfile()
        {
            const string path = Root + "/Settings/NightLotVolume.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing && !force) return existing;
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var bloom = p.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(1.1f); bloom.scatter.Override(0.6f);
            var vig = p.Add<Vignette>(true); vig.intensity.Override(0.3f); vig.smoothness.Override(0.5f);
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var ca = p.Add<ColorAdjustments>(true); ca.saturation.Override(12f); ca.contrast.Override(8f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        // ---------- HUD (authored into the scene, edit it there) ----------
        static Font font;
        static Sprite white, arrow;

        static Sprite SpriteAsset(string name, bool triangle)
        {
            string path = $"{Root}/UI/{name}.png";
            if (!File.Exists(path))
            {
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool inside = !triangle || Mathf.Abs(x + 0.5f - n / 2f) < (1f - y / (float)n) * n * 0.5f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, inside ? 1 : 0));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void BuildHud(Transform parent)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            white = SpriteAsset("White", false);
            arrow = SpriteAsset("Arrow", true);

            var cgo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(parent, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            var root = cgo.transform;
            var hud = cgo.AddComponent<Hud>();

            var arrows = new List<RectTransform>();
            for (int i = 0; i < 10; i++)
            {
                var a = Img(root, "EnemyArrow", arrow, Palette.Taillight, new Vector2(46, 46), Vector2.zero, Vector2.zero);
                a.gameObject.SetActive(false);
                arrows.Add(a.rectTransform);
            }
            hud.arrows = arrows.ToArray();
            hud.leftPad = Img(root, "LeftHint", arrow, new Color(1, 1, 1, 0.1f), new Vector2(110, 110), new Vector2(0, 0), new Vector2(140, 170));
            hud.leftPad.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            hud.rightPad = Img(root, "RightHint", arrow, new Color(1, 1, 1, 0.1f), new Vector2(110, 110), new Vector2(1, 0), new Vector2(-140, 170));
            hud.rightPad.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);

            hud.hpFill = Bar(root, "HpBar", new Vector2(40, -50), new Vector2(460, 30), Palette.Hp);
            hud.xpFill = Bar(root, "XpBar", new Vector2(40, -92), new Vector2(460, 16), Palette.Xp);
            hud.lvText = Label(root, "Level", "LV 1", 30, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -116), new Vector2(300, 40));
            hud.timerText = Label(root, "Timer", "10:00", 72, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -36), new Vector2(400, 80));
            hud.moneyText = Label(root, "Money", "$0", 36, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -118), new Vector2(400, 44));
            hud.moneyText.color = Palette.Scrap;
            hud.comboText = Label(root, "Combo", "", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(600, 100));
            hud.comboText.color = Palette.Spark;

            var start = Panel(root, "StartPanel");
            Label(start, "Title", "SMASHY DAWN", 110, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1000, 160)).color = Palette.Player;
            Label(start, "Tap", "TAP TO DRIVE", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(1000, 80)).color = Palette.Spark;
            Label(start, "Hint", "hold left / right to turn", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(1000, 50)).color = Palette.UiDim;
            hud.startPanel = start.gameObject;

            var level = Panel(root, "LevelUpPanel");
            Label(level, "Title", "LEVEL UP", 90, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.8f), Vector2.zero, new Vector2(1000, 120)).color = Palette.Scrap;
            hud.cardButtons = new Button[3]; hud.cardTitles = new Text[3]; hud.cardDescs = new Text[3]; hud.cardTags = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var btn = Btn(level, "Card" + (i + 1), new Vector2(880, 220), Palette.UiCard, new Vector2(0.5f, 0.6f), new Vector2(0, -i * 260));
                hud.cardButtons[i] = btn;
                hud.cardTitles[i] = Label(btn.transform, "Title", "", 52, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -28), new Vector2(640, 70));
                hud.cardTags[i] = Label(btn.transform, "Tag", "", 30, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -38), new Vector2(200, 40));
                hud.cardTags[i].color = Palette.Scrap;
                hud.cardDescs[i] = Label(btn.transform, "Desc", "", 34, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -105), new Vector2(800, 90));
                hud.cardDescs[i].color = Palette.UiDim;
            }
            hud.levelPanel = level.gameObject;

            var end = Panel(root, "EndPanel");
            hud.endTitle = Label(end, "Title", "WRECKED", 110, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1000, 150));
            hud.endStats = Label(end, "Stats", "", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(1000, 120));
            hud.restartButton = Btn(end, "Again", new Vector2(620, 140), Palette.Player, new Vector2(0.5f, 0.38f), Vector2.zero);
            Label(hud.restartButton.transform, "Label", "DRIVE AGAIN", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 140)).color = Palette.Asphalt;
            hud.reviveButton = Btn(end, "Revive", new Vector2(620, 110), Palette.UiCard, new Vector2(0.5f, 0.28f), Vector2.zero);
            hud.reviveLabel = Label(hud.reviveButton.transform, "Label", "REVIVE", 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 110));
            hud.endPanel = end.gameObject;
            level.gameObject.SetActive(false);
            end.gameObject.SetActive(false);
        }

        static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 size, Vector2 anchor, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size; rt.anchoredPosition = pos;
            return img;
        }

        static Transform Panel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.sprite = white; img.color = Palette.UiPanel;
            return rt;
        }

        static Image Bar(Transform parent, string name, Vector2 pos, Vector2 size, Color fill)
        {
            var bg = Img(parent, name, white, Palette.UiBarBg, size, new Vector2(0, 1), pos);
            bg.rectTransform.pivot = new Vector2(0, 1);
            var f = Img(bg.transform, "Fill", white, fill, Vector2.zero, Vector2.zero, Vector2.zero);
            var frt = f.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(3, 3); frt.offsetMax = new Vector2(-3, -3);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
            return f;
        }

        static Text Label(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = align; t.text = text; t.color = Palette.UiText;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(2, -3);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            return t;
        }

        static Button Btn(Transform parent, string name, Vector2 size, Color c, Vector2 anchor, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.sprite = white; img.color = c;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size; rt.anchoredPosition = pos;
            return go.GetComponent<Button>();
        }
    }
}
