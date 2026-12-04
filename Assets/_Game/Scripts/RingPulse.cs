using UnityEngine;

namespace SmashyDawn
{
    public class RingPulse : MonoBehaviour
    {
        float target, t;

        public void Play(float diameter) { target = diameter; t = 0f; transform.localScale = new Vector3(1f, 0.02f, 1f); }

        void Update()
        {
            t += Time.deltaTime / 0.3f;
            float s = Mathf.Lerp(1f, target, t);
            transform.localScale = new Vector3(s, 0.02f, s);
            if (t >= 1f) Pool.Release(gameObject);
        }
    }
}
