using UnityEngine;

namespace SmashyDawn
{
    // Builds low-poly visuals out of Unity's primitive meshes, without their colliders.
    public static class Prims
    {
        static Mesh cube, cylinder, sphere;

        public static Mesh Cube => cube ? cube : cube = Grab(PrimitiveType.Cube);
        public static Mesh Cylinder => cylinder ? cylinder : cylinder = Grab(PrimitiveType.Cylinder);
        public static Mesh Sphere => sphere ? sphere : sphere = Grab(PrimitiveType.Sphere);

        static Mesh Grab(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(g);
            return m;
        }

        public static GameObject Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Color c,
            bool emissive = false, Vector3 euler = default, bool shadows = true)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(c, emissive);
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }
}
