using System.IO;
using UnityEngine;

namespace SeeNone
{
    internal sealed partial class IslandArt
    {
        private Mesh drum, seaCliff;
        private readonly Mesh[] scannedFerns = new Mesh[4];
        private readonly Mesh[] driftwood = new Mesh[3];
        private Material drumSkin, cliffSkin, fernSkin, driftwoodSkin;

        private void LoadCoastScans()
        {
            drum = ReadScan("Drum");
            seaCliff = ReadScan("SeaCliff");
            for (int i = 0; i < scannedFerns.Length; i++)
                scannedFerns[i] = ReadScan("CoastFern" + i);
            for (int i = 0; i < driftwood.Length; i++)
                driftwood[i] = ReadScan("Driftwood" + i);

            drumSkin = ScanSkin("Yıpranmış bidon", "Drum");
            cliffSkin = ScanSkin("Kıyı uçurumu", "SeaCliff");
            fernSkin = ScanSkin("Kıyı eğreltisi", "CoastFern");
            fernSkin.SetFloat("_LeafLight", 0.28f);
            fernSkin.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            driftwoodSkin = ScanSkin("Güneşte ağarmış dal", "Driftwood");
        }

        private static Material ScanSkin(string name, string asset)
            => Matte(name, Color.white, "Props/" + asset + "Color", "Props/" + asset + "Normal");

        private static Mesh ReadScan(string name)
        {
            var data = Resources.Load<TextAsset>("Props/" + name);
            if (data == null)
                return null;

            using var input = new BinaryReader(new MemoryStream(data.bytes, false));
            int vertexCount = input.ReadInt32();
            int indexCount = input.ReadInt32();
            if (vertexCount < 3 || vertexCount > 65535 || indexCount < 3 || indexCount % 3 != 0
                || 8L + vertexCount * 32L + indexCount * 4L != input.BaseStream.Length)
                throw new InvalidDataException(name);

            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uv = new Vector2[vertexCount];
            var indices = new int[indexCount];
            for (int i = 0; i < vertexCount; i++)
                vertices[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
            for (int i = 0; i < vertexCount; i++)
                normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
            for (int i = 0; i < vertexCount; i++)
                uv[i] = new Vector2(input.ReadSingle(), input.ReadSingle());
            for (int i = 0; i < indexCount; i++)
                indices[i] = input.ReadInt32();

            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uv, triangles = indices };
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void ShoreProps(Vector3 start)
        {
            if (drum != null)
            {
                Vector3 spot = Ground(start.x + 4.5f, start.z + 2.1f, 0.16f);
                GameObject stranded = Model("Karaya vurmuş varil", drum, drumSkin, spot, Vector3.one, 43f);
                stranded.transform.Rotate(74f, 0f, 12f, Space.Self);
            }

            for (int i = 0; i < 18; i++)
            {
                Mesh mesh = driftwood[i % driftwood.Length];
                if (mesh == null)
                    continue;
                float x = 15f + i * 1.38f;
                float z = -9f + Mathf.Cos(i * 1.17f) * 7.8f;
                Vector3 spot = Ground(x, z);
                if (spot.y > 0.35f && spot.y < 3.4f && !CampaignWorld.ClearArea(x, z))
                    Model("Dalgaların sürüklediği kuru dal", mesh, driftwoodSkin, spot, Vector3.one * (0.8f + (i % 4) * 0.24f),
                        i * 38f, false);
            }

            if (seaCliff == null)
                return;
            for (int i = 0; i < 7; i++)
            {
                Vector3 ornament = new Vector3(90f + i * 8.1f, -2.3f, 31f + i * 4.3f);
                float scale = 1.7f + (i % 3) * 0.29f;
                Model("Katmanlı kayalık", seaCliff, cliffSkin, ornament,
                    new Vector3(scale * 1.4f, scale, scale * 1.07f), 198f + i * 21f, false);
            }
        }

        private void ScanAt(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale, float yaw)
        {
            var renderer = IslandMeshes.CreateRenderer(name, parent, mesh, material);
            renderer.transform.localPosition = position;
            renderer.transform.localScale = scale;
            renderer.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
