using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Minimal prefab pool: Get reuses an inactive instance of the same prefab, Release parks it.
    public static class Pool
    {
        static readonly Dictionary<GameObject, Stack<GameObject>> free = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => free.Clear();

        public static GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            if (free.TryGetValue(prefab, out var stack))
                while (stack.Count > 0)
                {
                    var go = stack.Pop();
                    if (!go) continue; // destroyed by a scene reload
                    go.transform.SetParent(parent, false);
                    go.transform.SetPositionAndRotation(pos, rot);
                    go.SetActive(true);
                    return go;
                }
            var inst = Object.Instantiate(prefab, pos, rot, parent);
            inst.AddComponent<Pooled>().prefab = prefab;
            return inst;
        }

        public static T Get<T>(T prefab, Vector3 pos, Quaternion rot, Transform parent = null) where T : Component
            => Get(prefab.gameObject, pos, rot, parent).GetComponent<T>();

        public static void Release(GameObject go)
        {
            var tag = go.GetComponent<Pooled>();
            if (!tag) { Object.Destroy(go); return; }
            go.SetActive(false);
            if (!free.TryGetValue(tag.prefab, out var stack)) free[tag.prefab] = stack = new Stack<GameObject>();
            stack.Push(go);
        }
    }

}
