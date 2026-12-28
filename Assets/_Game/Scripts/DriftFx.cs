using UnityEngine;

namespace SmashyDawn
{
    // Tire marks and smoke from the rear wheels while the player's car slides sideways. Looks only.
    public class DriftFx : MonoBehaviour
    {
        public CarBody body;
        public PlayerCar player;
        public TrailRenderer[] marks;
        public ParticleSystem smoke;
        public float startSlip = 5f;    // sideways m/s that starts a mark
        public float stopSlip = 3f;     // and ends it, lower so marks don't flicker
        public float fullSlip = 13f;    // smoke is thickest here
        public float smokeRate = 55f;

        bool drifting;

        void Update()
        {
            float slip = body.Slip;
            bool live = GameManager.I.State == RunState.Running && !player.Dead;
            drifting = live && slip > (drifting ? stopSlip : startSlip);
            foreach (var m in marks) m.emitting = drifting;
            var em = smoke.emission;
            em.rateOverTime = drifting ? smokeRate * Mathf.Clamp(slip / fullSlip, 0.3f, 1f) : 0f;
        }
    }
}
