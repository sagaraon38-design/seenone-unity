using UnityEngine;

namespace SeeNone
{
    internal static class IslandMeshes
    {
        public static Mesh HorizontalSurface()
        {
            var mesh = new Mesh
            {
                name = "Yatay yüzey",
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                    new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f)
                },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static MeshRenderer CreateRenderer(string name, Transform parent, Mesh mesh, Material material)
        {
            var model = new GameObject(name);
            model.transform.SetParent(parent, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
