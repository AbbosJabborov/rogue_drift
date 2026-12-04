using UnityEngine;

namespace SmashyDawn
{
    // Particle effects: one shared instance of each effect prefab (GameContent), emitted on demand.
    public static class Fx
    {
        static ParticleSystem sparks, debris, flash, smoke;

        static void Ensure()
        {
            if (sparks) return;
            var c = GameManager.I.content;
            sparks = Object.Instantiate(c.sparks);
            debris = Object.Instantiate(c.debris);
            flash = Object.Instantiate(c.flash);
            smoke = Object.Instantiate(c.smoke);
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int n, float radius)
        {
            ps.transform.position = pos;
            var sh = ps.shape; sh.radius = radius;
            ps.Emit(n);
        }

        public static void Sparks(Vector3 pos, int n) { Ensure(); Emit(sparks, pos, n, 0.3f); }

        public static void Debris(Vector3 pos, int n) { Ensure(); Emit(debris, pos, n, 0.6f); Emit(sparks, pos, n / 2, 0.4f); }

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

        public static void Ring(Vector3 pos, float radius)
        {
            var go = Pool.Get(GameManager.I.content.ring, new Vector3(pos.x, 0.1f, pos.z), Quaternion.identity);
            if (!go.TryGetComponent<RingPulse>(out var r)) r = go.AddComponent<RingPulse>();
            r.Play(radius * 2f);
        }
    }

}
