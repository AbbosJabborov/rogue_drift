using UnityEngine;

namespace SmashyDawn
{
    public enum CarKind { Player, Chaser, Van, Interceptor }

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

        static PhysicsMaterial carMaterial;

        public void Setup(float mass, Vector3 size)
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = false;
            rb.linearDamping = 0.1f;
            rb.angularDamping = 3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            if (!carMaterial)
                carMaterial = new PhysicsMaterial("Car")
                {
                    bounciness = 0.35f, dynamicFriction = 0.1f, staticFriction = 0.1f,
                    frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Maximum
                };
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, 1f, size.z);
            col.center = new Vector3(0f, 0.65f, 0f); // floats above the ground collider, so no ground friction
            col.sharedMaterial = carMaterial;
        }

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

    public static class CarVisual
    {
        // Returns the footprint (x = width, z = length) for the collider.
        public static Vector3 Build(Transform root, CarKind kind)
        {
            var v = new GameObject("Visual").transform;
            v.SetParent(root, false);
            var cube = Prims.Cube;
            var cyl = Prims.Cylinder;

            Color body, trim;
            Vector3 bodySize, cabinSize; float cabinZ, rideH;
            switch (kind)
            {
                case CarKind.Van:
                    body = Palette.Van; trim = Palette.ConcreteDark;
                    bodySize = new Vector3(2.4f, 1.5f, 5f); cabinSize = new Vector3(2.2f, 0.7f, 1.3f); cabinZ = 1.4f; rideH = 0.95f;
                    break;
                case CarKind.Interceptor:
                    body = Palette.Interceptor; trim = Palette.Tire;
                    bodySize = new Vector3(1.9f, 0.5f, 4.4f); cabinSize = new Vector3(1.4f, 0.42f, 1.5f); cabinZ = -0.4f; rideH = 0.55f;
                    break;
                case CarKind.Player:
                    body = Palette.Player; trim = Palette.PlayerTrim;
                    bodySize = new Vector3(2f, 0.65f, 3.8f); cabinSize = new Vector3(1.6f, 0.55f, 1.8f); cabinZ = -0.3f; rideH = 0.6f;
                    break;
                default:
                    body = Palette.Chaser; trim = Palette.ConcreteDark;
                    bodySize = new Vector3(2f, 0.7f, 4f); cabinSize = new Vector3(1.6f, 0.55f, 1.9f); cabinZ = -0.2f; rideH = 0.62f;
                    break;
            }

            Prims.Part(v, cube, new Vector3(0, rideH, 0), bodySize, body);
            Prims.Part(v, cube, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y * 0.5f, cabinZ), cabinSize, Palette.Glass);
            Prims.Part(v, cube, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y + 0.04f, cabinZ), new Vector3(cabinSize.x * 0.9f, 0.08f, cabinSize.z * 0.85f), body);

            // stripe / roof trim so silhouettes differ
            if (kind == CarKind.Player)
                Prims.Part(v, cube, new Vector3(0, rideH + bodySize.y * 0.5f + 0.01f, 0.2f), new Vector3(0.45f, 0.04f, bodySize.z * 0.98f), trim);
            if (kind == CarKind.Interceptor)
                Prims.Part(v, cube, new Vector3(0, rideH + 0.55f, -bodySize.z * 0.5f + 0.2f), new Vector3(bodySize.x, 0.08f, 0.45f), trim);
            if (kind == CarKind.Chaser)
                Prims.Part(v, cube, new Vector3(0, rideH + bodySize.y * 0.5f + cabinSize.y + 0.14f, cabinZ), new Vector3(0.9f, 0.14f, 0.3f), Palette.Taillight, true, default, false);

            float wy = 0.42f, wx = bodySize.x * 0.5f, wz = bodySize.z * 0.32f;
            float ws = kind == CarKind.Van ? 0.95f : 0.8f;
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Prims.Part(v, cyl, new Vector3(sx * wx, wy, sz * wz), new Vector3(ws, 0.14f, ws), Palette.Tire, false, new Vector3(0, 0, 90));

            float fz = bodySize.z * 0.5f;
            foreach (var sx in new[] { -1f, 1f })
            {
                Prims.Part(v, cube, new Vector3(sx * bodySize.x * 0.33f, rideH + 0.1f, fz), new Vector3(0.45f, 0.18f, 0.06f), Palette.Headlight, true, default, false);
                Prims.Part(v, cube, new Vector3(sx * bodySize.x * 0.36f, rideH + 0.1f, -fz), new Vector3(0.4f, 0.16f, 0.06f), Palette.Taillight, true, default, false);
            }
            return bodySize;
        }
    }
}
