using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Small props (parked cars, barriers, cones, lamp posts): any moving car smashes straight through them,
    // losing a little speed. They never stop a car and never hurt it. Restored when their map chunk is reused.
    public class Breakable : MonoBehaviour
    {
        [Range(0.3f, 1f)] public float slowdown = 0.85f;
        public int debris = 10;

        Vector3 homePos;
        Quaternion homeRot;
        bool homeSet;

        protected virtual void Awake() => SaveHome();

        void SaveHome()
        {
            if (homeSet) return;
            homeSet = true;
            homePos = transform.localPosition;
            homeRot = transform.localRotation;
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            var car = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<CarBody>() : null;
            if (!car || car.Speed < 2f) return;
            var e = car.GetComponent<EnemyCar>();
            if (e && e.Dead) return; // drifting wrecks don't break things
            Smash(car);
        }

        public virtual void Smash(CarBody by)
        {
            if (by) by.rb.linearVelocity *= slowdown;
            Fx.Debris(transform.position + Vector3.up, debris);
            gameObject.SetActive(false);
        }

        public void Restore()
        {
            SaveHome();
            transform.localPosition = homePos;
            transform.localRotation = homeRot;
            gameObject.SetActive(true);
        }
    }
}
