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
    // Builds the prototype scene (camera, lighting, game systems; the map itself is generated at runtime by WorldGen). Menu: Smashy Dawn > Rebuild Prototype Scene.
    public static class PrototypeBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/NightLot.unity";

        static Material baseLit, baseEmissive;

        [MenuItem("Smashy Dawn/Rebuild Prototype Scene")]
        public static string Build()
        {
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
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 190f;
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
            gm.playerStart = Vector3.zero;
            var imp = gmGo.AddComponent<CinemachineImpulseSource>();
            imp.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            imp.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            imp.ImpulseDefinition.ImpulseDuration = 0.22f;
            imp.DefaultVelocity = new Vector3(0.4f, -0.6f, 0.2f);
            gm.impulse = imp;
            gmGo.AddComponent<EnemySpawner>();
            new GameObject("World").AddComponent<WorldGen>();
            gmGo.AddComponent<Hud>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();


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

        // ---------- materials ----------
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
