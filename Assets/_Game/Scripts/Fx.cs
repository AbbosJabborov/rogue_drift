using UnityEngine;

namespace SmashyDawn
{
    // Low-poly particle effects: one pooled system per effect, cube particles, emitted on demand.
    public static class Fx
    {
        static ParticleSystem sparks, debris, flash, smoke;

        static ParticleSystem Make(string name, float sizeMin, float sizeMax, float speedMin, float speedMax,
            float lifeMin, float lifeMax, float gravity, Color a, Color b, Color end, bool loop = false, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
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
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.3f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Prims.Cube;
            r.sharedMaterial = GameManager.I.particleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static void Ensure()
        {
            if (sparks) return;
            sparks = Make("FxSparks", 0.12f, 0.25f, 6f, 16f, 0.2f, 0.45f, 2f, Palette.Spark, Palette.Headlight, Palette.Fire);
            debris = Make("FxDebris", 0.25f, 0.6f, 6f, 18f, 0.5f, 1.1f, 3f, Palette.Wreck, Palette.ConcreteDark, Palette.Smoke);
            flash = Make("FxFlash", 0.8f, 1.6f, 4f, 12f, 0.25f, 0.5f, -0.4f, Palette.Fire, Palette.Spark, Palette.Taillight);
            smoke = Make("FxSmoke", 1f, 2f, 1f, 3f, 0.8f, 1.6f, -0.3f, Palette.Smoke, Palette.ConcreteDark, Palette.Asphalt);
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int n, float radius)
        {
            ps.transform.position = pos;
            var sh = ps.shape; sh.radius = radius;
            ps.Emit(n);
        }

        public static void Sparks(Vector3 pos, int n) { Ensure(); Emit(sparks, pos, n, 0.3f); }

        public static void Explosion(Vector3 pos, float radius)
        {
            Ensure();
            pos.y = Mathf.Max(pos.y, 0.8f);
            float k = Mathf.Clamp(radius / 6f, 0.5f, 2f);
            Emit(flash, pos, (int)(30 * k), radius * 0.25f);
            Emit(debris, pos, (int)(16 * k), 0.6f);
            Emit(smoke, pos, (int)(10 * k), radius * 0.3f);
            Emit(sparks, pos, (int)(20 * k), 0.4f);
        }

        public static ParticleSystem AttachFire(Transform parent)
        {
            var ps = Make("Fire", 0.3f, 0.7f, 1.5f, 3.5f, 0.4f, 0.8f, -0.6f, Palette.Fire, Palette.Spark, Palette.Smoke, true, parent);
            ps.transform.localPosition = new Vector3(0, 1.1f, 0.6f);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = ps.shape; sh.radius = 0.6f;
            var em = ps.emission; em.rateOverTime = 14f;
            ps.Play();
            return ps;
        }

        public static void Ring(Vector3 pos, float radius, Color c)
        {
            var go = Prims.Part(null, Prims.Cylinder, new Vector3(pos.x, 0.1f, pos.z), new Vector3(1f, 0.02f, 1f), c, true, default, false);
            go.AddComponent<RingPulse>().target = radius * 2f;
        }

        public class RingPulse : MonoBehaviour
        {
            public float target;
            float t;
            void Update()
            {
                t += Time.deltaTime / 0.3f;
                float s = Mathf.Lerp(1f, target, t);
                transform.localScale = new Vector3(s, 0.02f, s);
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }

    // Scrap drops: fill the XP bar. Pulled in by the player's magnet radius.
    public class Scrap : MonoBehaviour
    {
        public int value = 1;
        Vector3 vel;
        float life = 45f;
        bool pulled;

        public static void Drop(Vector3 pos, int count, int valueEach)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Scrap");
                go.transform.position = new Vector3(pos.x, 0.6f, pos.z);
                Prims.Part(go.transform, Prims.Cube, Vector3.zero, Vector3.one * 0.55f, Palette.Scrap, true, new Vector3(45, 45, 0), false);
                var s = go.AddComponent<Scrap>();
                s.value = valueEach;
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
                if (d < 1.8f) { GameManager.I.AddXp(value); Destroy(gameObject); return; }
                if (pulled || d < p.magnetRadius)
                {
                    pulled = true;
                    vel = Vector3.Lerp(vel, to.normalized * (28f + p.body.Speed), 1f - Mathf.Exp(-10f * dt));
                }
            }
            if (!pulled) vel *= Mathf.Exp(-4f * dt);
            transform.position += vel * dt;
            if ((life -= dt) <= 0f) Destroy(gameObject);
        }
    }
}
