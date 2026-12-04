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

namespace SmashyDawn.EditorTools
{
    // Builds the Night Lot prototype scene from scratch. Menu: Smashy Dawn > Rebuild Prototype Scene.
    public static class PrototypeBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/NightLot.unity";
        const float Half = 80f; // inner arena half size

        static Material baseLit, baseEmissive;
        static readonly Dictionary<string, Material> mats = new();

        [MenuItem("Smashy Dawn/Rebuild Prototype Scene")]
        public static string Build()
        {
            mats.Clear();
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Settings");

            baseLit = MakeMat("Lit", Shader.Find("Universal Render Pipeline/Lit"), Color.white, false);
            baseEmissive = MakeMat("LitEmissive", Shader.Find("Universal Render Pipeline/Lit"), Color.white, true);
            var particle = MakeMat("Particle", Shader.Find("Universal Render Pipeline/Particles/Unlit"), Color.white, false);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // lighting
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.NightAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 110f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = Palette.NightSky;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.color = Palette.NightSun;
            sun.intensity = 0.45f;
            sunGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            // camera + cinemachine
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.NightSky;
            cam.fieldOfView = 52f;
            cam.farClipPlane = 500f;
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
            listener.Gain = 1f;
            listener.Use2DDistance = true;

            // post-processing
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = MakeVolumeProfile();

            // game
            var gmGo = new GameObject("Game");
            var gm = gmGo.AddComponent<GameManager>();
            gm.litMaterial = baseLit;
            gm.litEmissiveMaterial = baseEmissive;
            gm.particleMaterial = particle;
            gm.sun = sun;
            gm.cam = cam;
            gm.vcam = vcam;
            gm.playerStart = new Vector3(0f, 0f, -8f);
            var imp = gmGo.AddComponent<CinemachineImpulseSource>();
            imp.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            imp.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            imp.ImpulseDefinition.ImpulseDuration = 0.22f;
            imp.DefaultVelocity = new Vector3(0.4f, -0.6f, 0.2f);
            gm.impulse = imp;
            var spawner = gmGo.AddComponent<EnemySpawner>();
            spawner.arenaHalfSize = Half - 2f;
            gmGo.AddComponent<Hud>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            BuildArena();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            RaiseShadowDistance();
            AssetDatabase.SaveAssets();
            return ScenePath;
        }

        static void RaiseShadowDistance()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (!a) continue;
                a.shadowDistance = 160f;
                EditorUtility.SetDirty(a);
            }
        }

        static VolumeProfile MakeVolumeProfile()
        {
            const string path = Root + "/Settings/NightLotVolume.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.6f);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.5f);
            var tm = p.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);
            var ca = p.Add<ColorAdjustments>(true);
            ca.saturation.Override(12f);
            ca.contrast.Override(8f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        // ---------- arena ----------
        static void BuildArena()
        {
            var arena = new GameObject("Arena").transform;

            var ground = Block(arena, "Ground", new Vector3(0, -0.5f, 0), new Vector3(700, 1, 700), Palette.Asphalt, false);
            ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lot = Block(arena, "Lot", new Vector3(0, 0.005f, 0), new Vector3(Half * 2, 0.01f, Half * 2), Palette.AsphaltLot, false);
            Object.DestroyImmediate(lot.GetComponent<Collider>());

            // parking bay lines
            var lines = new GameObject("LotLines").transform;
            lines.SetParent(arena, false);
            foreach (var z in new[] { -66f, -36f, 36f, 66f })
            {
                for (float x = -72f; x <= 72f; x += 4.5f)
                {
                    var l = Block(lines, "Line", new Vector3(x, 0.02f, z), new Vector3(0.22f, 0.01f, 5.5f), Palette.LotLine, false);
                    Object.DestroyImmediate(l.GetComponent<Collider>());
                }
                var rail = Block(lines, "Line", new Vector3(0, 0.02f, z - 2.9f * Mathf.Sign(z)), new Vector3(144f, 0.01f, 0.22f), Palette.LotLine, false);
                Object.DestroyImmediate(rail.GetComponent<Collider>());
            }

            // perimeter walls
            const float t = 3f, h = 1.8f;
            Wall(arena, new Vector3(0, h / 2, Half + t / 2), new Vector3(Half * 2 + t * 2, h, t));
            Wall(arena, new Vector3(0, h / 2, -Half - t / 2), new Vector3(Half * 2 + t * 2, h, t));
            Wall(arena, new Vector3(Half + t / 2, h / 2, 0), new Vector3(t, h, Half * 2));
            Wall(arena, new Vector3(-Half - t / 2, h / 2, 0), new Vector3(t, h, Half * 2));

            // concrete blocks
            foreach (var p in new[] { new Vector2(-40, -40), new Vector2(40, 40), new Vector2(-40, 40), new Vector2(40, -40) })
            {
                Wall(arena, new Vector3(p.x, 1.5f, p.y), new Vector3(6, 3, 6));
            }

            // jersey barrier lines (gaps between segments)
            BarrierLine(arena, new Vector3(0, 0, 22), 0f, 3);
            BarrierLine(arena, new Vector3(0, 0, -24), 0f, 3);
            BarrierLine(arena, new Vector3(24, 0, 0), 90f, 3);
            BarrierLine(arena, new Vector3(-24, 0, 0), 90f, 3);
            BarrierLine(arena, new Vector3(-62, 0, 0), 90f, 4);
            BarrierLine(arena, new Vector3(62, 0, 0), 90f, 4);
            BarrierLine(arena, new Vector3(0, 0, 54), 0f, 4);
            BarrierLine(arena, new Vector3(0, 0, -54), 0f, 4);
            BarrierLine(arena, new Vector3(-55, 0, 58), 45f, 2);
            BarrierLine(arena, new Vector3(55, 0, -58), 45f, 2);

            // lamp posts
            foreach (var p in new[] { new Vector2(-56, -56), new Vector2(56, 56), new Vector2(-56, 56), new Vector2(56, -56),
                                      new Vector2(0, 40), new Vector2(0, -40), new Vector2(40, 0), new Vector2(-40, 0) })
                Lamp(arena, new Vector3(p.x, 0, p.y));

            // cones
            var rng = new System.Random(7);
            foreach (var c in new[] { new Vector2(-14, 36), new Vector2(18, -38), new Vector2(46, 18), new Vector2(-46, -16), new Vector2(-20, -62), new Vector2(26, 64) })
                for (int i = 0; i < 5; i++)
                    Cone(arena, new Vector3(c.x + (float)rng.NextDouble() * 6 - 3, 0, c.y + (float)rng.NextDouble() * 6 - 3));

            foreach (var r in arena.GetComponentsInChildren<Renderer>())
                if (!r.GetComponentInParent<Rigidbody>())
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
        }

        static void Wall(Transform parent, Vector3 pos, Vector3 size)
        {
            var w = Block(parent, "Wall", pos, size, Palette.Concrete, true);
            w.AddComponent<Hazard>();
            var cap = Block(w.transform, "Cap", Vector3.zero, Vector3.one, Palette.Hazard, false);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.localPosition = new Vector3(0, 0.5f + 0.06f / size.y, 0);
            cap.transform.localScale = new Vector3(1.02f, 0.12f / size.y, 1.02f);
        }

        static void BarrierLine(Transform parent, Vector3 center, float yaw, int segments)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            const float len = 6f, gap = 0.6f;
            float total = segments * len + (segments - 1) * gap;
            for (int i = 0; i < segments; i++)
            {
                float x = -total / 2 + len / 2 + i * (len + gap);
                var pos = center + rot * new Vector3(x, 0.55f, 0);
                var b = Block(parent, "Barrier", pos, new Vector3(len, 1.1f, 1f), Palette.Concrete, true);
                b.transform.rotation = rot;
                b.AddComponent<Hazard>();
                var stripe = Block(b.transform, "Stripe", Vector3.zero, Vector3.one, Palette.Hazard, false);
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
                stripe.transform.localPosition = new Vector3(0, 0.15f, 0);
                stripe.transform.localScale = new Vector3(1.01f, 0.18f, 1.02f);
            }
        }

        static void Lamp(Transform parent, Vector3 pos)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "LampPost";
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos + new Vector3(0, 4f, 0);
            pole.transform.localScale = new Vector3(0.6f, 4f, 0.6f);
            pole.GetComponent<Renderer>().sharedMaterial = Mat(Palette.ConcreteDark, false);
            pole.AddComponent<Hazard>();
            var head = Block(pole.transform, "Head", Vector3.zero, Vector3.one, Palette.LampLight, false);
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<Renderer>().sharedMaterial = Mat(Palette.LampLight, true);
            head.transform.position = pos + new Vector3(0, 8.1f, 0);
            head.transform.localScale = new Vector3(1.6f / 0.6f, 0.3f / 4f, 1.6f / 0.6f) * 1f;
            var lgo = new GameObject("LampLight");
            lgo.transform.SetParent(pole.transform, false);
            lgo.transform.position = pos + new Vector3(0, 7.5f, 0);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.LampLight;
            l.range = 28f;
            l.intensity = 14f;
            l.shadows = LightShadows.None;
        }

        static void Cone(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.7f, 1f, 0.7f); bc.center = new Vector3(0, 0.5f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.08f; rb.linearDamping = 0.6f; rb.angularDamping = 0.6f;
            var b = Block(go.transform, "Base", new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.8f), Palette.Cone, false);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            foreach (var (y, s, c) in new[] { (0.35f, 0.5f, Palette.Cone), (0.62f, 0.34f, Palette.PlayerTrim), (0.85f, 0.2f, Palette.Cone) })
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(go.transform, false);
                part.transform.localPosition = new Vector3(0, y, 0);
                part.transform.localScale = new Vector3(s, 0.14f, s);
                part.GetComponent<Renderer>().sharedMaterial = Mat(c, false);
            }
        }

        static GameObject Block(Transform parent, string name, Vector3 pos, Vector3 scale, Color c, bool shadows)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c, false);
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        // ---------- materials ----------
        static Material Mat(Color c, bool emissive)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + (emissive ? "_E" : "");
            if (mats.TryGetValue(key, out var m)) return m;
            m = MakeMat("C_" + key, Shader.Find("Universal Render Pipeline/Lit"), c, emissive);
            mats[key] = m;
            return m;
        }

        static Material MakeMat(string name, Shader shader, Color c, bool emissive)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 2.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
