using UnityEngine;

namespace SmashyDawn
{
    public enum CarKind { Player, Chaser, Van, Interceptor }

    // Rigidbody and collider are set up on the car prefab.
    // Arcade car physics on a flat plane: drives toward a heading, sheds sideways speed by grip, so it slides.
    [RequireComponent(typeof(Rigidbody))]
    public class CarBody : MonoBehaviour
    {
        public float maxSpeed = 20f;
        public float accel = 30f;
        public float turnRate = 200f;   // degrees per second
        public float grip = 5f;         // how fast sideways speed dies, per second
        public float speedMul = 1f;

        [System.NonSerialized] public Rigidbody rb;
        float stun;

        public bool Stunned => stun > 0f;
        public Vector3 Velocity => rb.linearVelocity;
        public float Speed => rb.linearVelocity.magnitude;

        void Awake() => rb = GetComponent<Rigidbody>();

        public void Stun(float seconds) => stun = Mathf.Max(stun, seconds);

        // Call from FixedUpdate. desiredDir is a world direction on the XZ plane (zero = keep heading).
        public void Drive(Vector3 desiredDir, float throttle)
        {
            float yaw = 0f;
            if (desiredDir.sqrMagnitude > 0.01f)
            {
                float ang = Vector3.SignedAngle(transform.forward, desiredDir, Vector3.up);
                yaw = Mathf.Clamp(ang / 25f, -1f, 1f) * turnRate * Mathf.Deg2Rad;
            }
            Move(yaw, throttle);
        }

        // Car-relative steering: -1 = full left, 1 = full right. Turning gets a little tighter at low speed.
        public void DriveSteer(float steer, float throttle)
        {
            float speedK = Mathf.Lerp(1.25f, 1f, Mathf.Clamp01(Speed / (maxSpeed * speedMul)));
            Move(steer * turnRate * speedK * Mathf.Deg2Rad, throttle);
        }

        void Move(float yaw, float throttle)
        {
            float dt = Time.fixedDeltaTime;
            if (stun > 0f) stun -= dt;
            float ctl = stun > 0f ? 0.12f : 1f;

            Vector3 fwd = transform.forward;
            var av = rb.angularVelocity;
            av.y = Mathf.Lerp(av.y, yaw, Mathf.Clamp01(ctl * 12f * dt));
            rb.angularVelocity = new Vector3(0f, av.y, 0f);

            Vector3 v = rb.linearVelocity; v.y = 0f;
            float vf = Vector3.Dot(v, fwd);
            Vector3 lat = v - fwd * vf;
            lat *= Mathf.Clamp01(1f - grip * Mathf.Max(ctl, 0.08f) * dt);
            vf = Mathf.MoveTowards(vf, maxSpeed * speedMul * throttle, accel * ctl * dt);
            rb.linearVelocity = fwd * vf + lat;
        }

        public float Slip
        {
            get
            {
                var v = rb.linearVelocity;
                return Mathf.Abs(Vector3.Dot(v, transform.right));
            }
        }
    }
}
