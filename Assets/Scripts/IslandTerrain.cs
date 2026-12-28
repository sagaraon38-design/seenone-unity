using UnityEngine;

namespace SeeNone
{
    internal sealed class IslandTerrain
    {
        public const int Size = 248;
        public const int Origin = -124;
        private const int Resolution = 257;
        private const int ChunkCells = 64;
        private const float BaseHeight = -5f;
        private const float HeightSpan = 28f;
        private readonly IslandHeight shape = new IslandHeight();
        private readonly TerrainData data;

        public IslandTerrain(Transform world)
        {
            data = new TerrainData
            {
                heightmapResolution = Resolution,
                size = new Vector3(Size, HeightSpan, Size)
            };
            var heights = new float[Resolution, Resolution];
            for (int z = 0; z < Resolution; z++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    float wx = Origin + x * (float)Size / (Resolution - 1);
                    float wz = Origin + z * (float)Size / (Resolution - 1);
                    heights[z, x] = Mathf.Clamp01((shape.Sample(wx, wz) - BaseHeight) / HeightSpan);
                }
            }
            data.SetHeights(0, 0, heights);

            var ground = new GameObject("Gelgit Adası");
            ground.transform.SetParent(world, false);
            ground.transform.position = new Vector3(Origin, BaseHeight, Origin);
            var terrain = ground.AddComponent<Terrain>();
            terrain.terrainData = data;
            ground.AddComponent<TerrainCollider>().terrainData = data;
            terrain.drawHeightmap = false;
            CreateSurface(ground.transform, heights);
        }

        public float At(float x, float z)
        {
            return data.GetInterpolatedHeight((x - Origin) / Size, (z - Origin) / Size) + BaseHeight;
        }

        private void CreateSurface(Transform ground, float[,] heights)
        {
            var shader = Resources.Load<Shader>("CoastGround");
            if (shader == null || !shader.isSupported)
                throw new System.InvalidOperationException("SeeNone coast shader is unavailable.");

            var material = new Material(shader) { name = "Gelgit Adası kıyı zemini" };
            foreach (string layer in new[] { "Sand", "Moss", "Stone", "Soil" })
                material.SetTexture("_" + layer, Resources.Load<Texture2D>("Ground/" + layer));

            foreach(string layer in new[]{"Sand","Stone","Moss","Soil"})
                material.SetTexture("_"+layer+"ARM",Resources.Load<Texture2D>("Ground/"+layer+"ARM"));
            material.SetTexture("_SoilNormal",Resources.Load<Texture2D>("Ground/SoilNormal"));
            material.SetTexture("_MossNormal",Resources.Load<Texture2D>("Ground/MossNormal"));
            material.SetTexture("_SandNormal", Resources.Load<Texture2D>("Ground/SandNormal"));
            material.SetTexture("_StoneNormal", Resources.Load<Texture2D>("Ground/StoneNormal"));

            var colors = new Color32[Resolution, Resolution];
            var normals = new Vector3[Resolution, Resolution];
            for (int z = 0; z < Resolution; z++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    float u = x / (float)(Resolution - 1);
                    float v = z / (float)(Resolution - 1);
                    float y = heights[z, x] * HeightSpan + BaseHeight;
                    Vector3 normal = data.GetInterpolatedNormal(u, v);
                    normals[z, x] = normal;
                    float slope = Vector3.Angle(Vector3.up, normal);
                    float noise = shape.ColorVariation(Origin + u * Size, Origin + v * Size);
                    float stone = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(12f, 32f, slope + noise * 16f));
                    float sand = 1f - Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(0.6f, 3.6f, y + noise * 3f));
                    float soil = Mathf.Clamp01(0.25f + noise * 1.1f);
                    float inland = (1f - stone) * (1f - sand);
                    colors[z, x] = new Color((1f - stone) * sand, inland * (1f - soil), stone, inland * soil);
                }
            }

            int[] triangles = ChunkTriangles();
            for (int z = 0; z < Resolution - 1; z += ChunkCells)
                for (int x = 0; x < Resolution - 1; x += ChunkCells)
                    CreateChunk(ground, material, heights, normals, colors, triangles, x, z);
        }

        private static int[] ChunkTriangles()
        {
            const int row = ChunkCells + 1;
            var triangles = new int[ChunkCells * ChunkCells * 6];
            int i = 0;
            for (int z = 0; z < ChunkCells; z++)
            {
                for (int x = 0; x < ChunkCells; x++)
                {
                    int a = z * row + x;
                    triangles[i++] = a;
                    triangles[i++] = a + row;
                    triangles[i++] = a + 1;
                    triangles[i++] = a + 1;
                    triangles[i++] = a + row;
                    triangles[i++] = a + row + 1;
                }
            }
            return triangles;
        }

        private static void CreateChunk(Transform ground, Material material, float[,] heights,
            Vector3[,] normals, Color32[,] colors, int[] triangles, int offsetX, int offsetZ)
        {
            const int row = ChunkCells + 1;
            const float spacing = (float)Size / (Resolution - 1);
            var positions = new Vector3[row * row];
            var vertexNormals = new Vector3[positions.Length];
            var vertexColors = new Color32[positions.Length];
            var tangents = new Vector4[positions.Length];
            for (int z = 0; z < row; z++)
            {
                for (int x = 0; x < row; x++)
                {
                    int i = z * row + x;
                    int gx = offsetX + x;
                    int gz = offsetZ + z;
                    positions[i] = new Vector3(gx * spacing, heights[gz, gx] * HeightSpan, gz * spacing);
                    vertexNormals[i] = normals[gz, gx];
                    vertexColors[i] = colors[gz, gx];
                    Vector3 tangent = Vector3.ProjectOnPlane(Vector3.right, vertexNormals[i]).normalized;
                    tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, -1f);
                }
            }

            var mesh = new Mesh
            {
                name = "Kıyı zemin parçası",
                vertices = positions,
                normals = vertexNormals,
                colors32 = vertexColors,
                tangents = tangents,
                triangles = triangles
            };
            mesh.UploadMeshData(true);
            IslandMeshes.CreateRenderer("Kıyı zemin parçası", ground, mesh, material);
        }
    }
}
