using UnityEngine;
using UnityEngine.Rendering;

namespace SeeNone
{
    internal sealed partial class IslandArt
    {
        private Material canvasTrim, rope, cutWood, plank, rubber;
        private Mesh canvasRoof, canvasSeams;

        private void PrepareCoastModels()
        {
            canvasTrim = Matte("Branda kenarı", new Color(0.47f, 0.45f, 0.31f), "Props/CanvasColor", "Props/CanvasNormal");
            rope = Matte("Keten bağ", new Color(0.77f, 0.64f, 0.45f), "Props/CanvasColor", "Props/CanvasNormal");
            cutWood = Matte("Kesilmiş odun", new Color(0.84f, 0.74f, 0.53f), "Props/EndGrain");
            plank = Matte("Deniz aşındırmış tahta", new Color(0.87f, 0.83f, 0.72f), "Props/PlankColor", "Props/PlankNormal");
            rubber = Matte("Karbon kauçuk", new Color(0.12f, 0.13f, 0.12f), "Props/Paint");
            fabric.SetInt("_Cull", (int)CullMode.Off);
            fabric.mainTextureScale = new Vector2(3f, 4f);
            fabric.SetTextureScale("_BumpMap", fabric.mainTextureScale);

            var cover = new MeshShape();
            var seams = new MeshShape();
            for (int side = -1; side <= 1; side += 2)
            {
                const int strips = 12;
                const int rows = 24;
                for (int i = 0; i < strips; i++)
                {
                    float u0 = (float)i / strips;
                    float u1 = (float)(i + 1) / strips;
                    for (int j = 0; j < rows; j++)
                    {
                        float v0 = (float)j / rows;
                        float v1 = (float)(j + 1) / rows;
                        Vector3 a = CanvasPoint(side, u0, v0);
                        Vector3 b = CanvasPoint(side, u0, v1);
                        Vector3 c = CanvasPoint(side, u1, v1);
                        Vector3 d = CanvasPoint(side, u1, v0);
                        Vector2 uvA = new Vector2(u0, v0);
                        Vector2 uvB = new Vector2(u0, v1);
                        Vector2 uvC = new Vector2(u1, v1);
                        Vector2 uvD = new Vector2(u1, v0);
                        if (side > 0)
                            cover.Quad(a, b, c, d, uvA, uvB, uvC, uvD, 0);
                        else
                            cover.Quad(d, c, b, a, uvD, uvC, uvB, uvA, 0);
                    }
                }
                foreach (float u in new[] { 0f, 0.47f, 1f })
                    for (int step = 0; step < 16; step++)
                        seams.RingTube(CanvasPoint(side, u, step / 16f),
                            CanvasPoint(side, u, (step + 1) / 16f), 0.015f, 0.015f, 6, 0);
                foreach (float v in new[] { 0f, 0.5f, 1f })
                    for (int step = 0; step < 8; step++)
                        seams.RingTube(CanvasPoint(side, step / 8f, v),
                            CanvasPoint(side, (step + 1) / 8f, v), 0.018f, 0.018f, 6, 0);
            }
            canvasRoof = cover.Make("Kavisli, kırışık branda", 1);
            canvasSeams = seams.Make("Dikiş ve kanvas fitili", 1);
        }

        private static Vector3 CanvasPoint(int side, float u, float v)
        {
            float slack = Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v);
            float ripple = Mathf.Sin(v * 41f + u * 7f) * 0.018f + Mathf.Sin(v * 74f - u * 9f) * 0.009f;
            return new Vector3(side * (1.35f * u - 0.09f * slack),
                Mathf.Lerp(1.70f, 0.21f, u) - slack * (0.19f + ripple) - 0.09f * Mathf.Sin(v * Mathf.PI),
                Mathf.Lerp(-1.33f, 1.33f, v));
        }

        private void DetailedShelter(Vector3 position, float yaw, Transform camp)
        {
            Transform anchor = WorldRoot("İp gergili branda barınak", camp, position, yaw);
            IslandMeshes.CreateRenderer("Kavisli branda", anchor, canvasRoof, fabric);
            IslandMeshes.CreateRenderer("Güçlendirilmiş dikişler", anchor, canvasSeams, canvasTrim);

            Rod("Mahya", anchor, new Vector3(0f, 1.61f, -1.48f), new Vector3(0f, 1.61f, 1.48f), 0.044f, bark);
            for (int end = -1; end <= 1; end += 2)
            {
                var top = new Vector3(0f, 1.61f, end * 1.25f);
                Rod("Ağaç direği", anchor, new Vector3(0.06f, -0.05f, end * 1.2f), top, 0.058f, bark);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 1.67f;
                    float z = end * 1.63f;
                    Vector3 world = anchor.TransformPoint(new Vector3(x, 0f, z));
                    float y = terrain.At(world.x, world.z) - position.y;
                    var peg = new Vector3(x, y + 0.13f, z);
                    var eyelet = CanvasPoint(side, 0.99f, end > 0 ? 0.98f : 0.02f);
                    Rod("Gergi ipi", anchor, eyelet, Vector3.Lerp(eyelet, peg, 0.49f) - Vector3.up * 0.032f, 0.012f, rope);
                    Rod("Gergi ipi", anchor, Vector3.Lerp(eyelet, peg, 0.49f) - Vector3.up * 0.032f, peg, 0.012f, rope);
                    Rod("Dikilmiş kazık", anchor, peg - Vector3.up * 0.24f, peg + new Vector3(side * 0.05f, 0.12f, 0f), 0.028f, plank);
                }
                for (int wrap = 0; wrap < 5; wrap++)
                    Rod("Direk bağı", anchor, top - Vector3.up * (0.025f * wrap),
                        top - Vector3.up * (0.025f * wrap + 0.017f), 0.065f, rope);
            }

            for (int board = -4; board <= 4; board++)
                Box("Yatak tabanı", anchor, new Vector3(board * 0.131f, 0.08f, 0.12f),
                    new Vector3(0.12f, 0.11f + 0.014f * Mathf.Cos(board), 2.08f), plank);
            TideKit.Put("Bed",anchor,Vector3.zero);
            TideKit.Put("Lantern",anchor,new Vector3(.52f,.155f,-.84f));
            TideKit.Put("Rope",anchor,new Vector3(-.68f,.055f,-.93f));
            TideKit.Put("Bandage",anchor,new Vector3(-.46f,.153f,-.82f));
        }

        private MeshRenderer Rod(string name, Transform parent, Vector3 start, Vector3 end, float radius, Material mat)
        {
            MeshRenderer renderer = IslandMeshes.CreateRenderer(name, parent, post, mat);
            renderer.transform.localPosition = start;
            Vector3 axis = end - start;
            renderer.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            renderer.transform.localScale = new Vector3(radius, axis.magnitude, radius);
            return renderer;
        }

        private GameObject DetailedLog(string name, Vector3 position, float yaw, float length, float width)
        {
            Transform anchor = WorldRoot(name, modelParent, position + Vector3.up * width * 0.8f, yaw);
            Vector3 a = Vector3.back * length * 0.5f;
            Vector3 b = Vector3.forward * length * 0.5f + Vector3.up * 0.018f;
            Rod("Yarılmış kabuk", anchor, a, b, width, bark);
            Rod("Kesik yüzey", anchor, a, a - Vector3.forward * 0.009f, width * 0.98f, cutWood);
            Rod("Kesik yüzey", anchor, b, b + Vector3.forward * 0.009f, width * 0.92f, cutWood);
            Rod("Dal boğumu", anchor, Vector3.back * 0.15f, new Vector3(width * 0.54f, width * 0.93f, 0.07f), width * 0.27f, bark);
            return anchor.gameObject;
        }

        private GameObject DetailedFlask(Vector3 position, float yaw)
        {
            Transform flask = WorldRoot("Yıpranmış saha matarası", modelParent, position, yaw);
            ScanAt("Matara gövdesi", flask, stones[3], metal, new Vector3(0f, 0.05f, 0f),
                new Vector3(0.172f, 0.36f, 0.112f), 0f);
            Rod("Dişli kapak", flask, Vector3.up * 0.355f, Vector3.up * 0.452f, 0.086f, rubber);
            Rod("Kapak yakası", flask, Vector3.up * 0.337f, Vector3.up * 0.368f, 0.093f, metal);
            Box("Solmuş saha etiketi", flask, new Vector3(0f, 0.235f, -0.081f),
                new Vector3(0.172f, 0.118f, 0.022f), canvasTrim);
            return flask.gameObject;
        }

        private void DressOutpost(Transform station)
        {
            for (int i = -7; i <= 7; i++)
            {
                var strip = Box("Oluklu çatı sacı", station, new Vector3(i * 0.37f, 2.88f + i * 0.006f, 0f),
                    new Vector3(0.27f, 0.067f, 4.98f), metal);
                strip.transform.localRotation = Quaternion.Euler(6f, 0f, 1f);
                Box("Yıpranmış döşeme tahtası", station, new Vector3(i * 0.344f, 0.203f, 0f),
                    new Vector3(0.326f, 0.032f, 4.72f), plank);
                Box("Arka duvar dikişi", station, new Vector3(i * 0.344f, 1.46f, 2.079f),
                    new Vector3(0.045f, 2.43f, 0.045f), metal);
            }
            Rod("Anten gergisi", station, new Vector3(1.8f, 4.65f, 1.65f), new Vector3(-2.2f, 2.74f, 1.92f), 0.016f, metal);
            Rod("Anten gergisi", station, new Vector3(1.8f, 4.65f, 1.65f), new Vector3(2.22f, 2.76f, -1.89f), 0.016f, metal);
            Rod("Ön çapraz bağ", station, new Vector3(2.38f, 1.91f, -2.16f), new Vector3(1.52f, 2.63f, -2.16f), 0.067f, bark);
            if (drum != null)
                ScanAt("Paslı bakım varili", station, drum, drumSkin, new Vector3(-1.88f, 0.22f, 1.30f), Vector3.one, -25f);
        }

        private void AddFlame(Vector3 position, Transform parent)
        {
            Transform hearth = WorldRoot("Ocak alevi", parent, position, 0f);
            var shader = Resources.Load<Shader>("HearthFlame");
            if (shader == null)
                return;

            var material = new Material(shader);
            var flame = new MeshShape();
            for (int i = 0; i < 3; i++)
            {
                Vector3 side = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.right * (0.27f - i * 0.021f);
                Vector3 tip = Vector3.up * (0.79f - i * 0.07f);
                flame.Quad(-side, side, tip + side, tip - side, 0);
            }
            MeshRenderer renderer = IslandMeshes.CreateRenderer("Alev dili", hearth, flame.Make("Alev", 1), material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void DetailChest(Transform parent, Vector3 center, float width, float height, float depth)
        {
            Box("Basamaklı metal kenar", parent, center + Vector3.up * (height * 0.39f),
                new Vector3(width * 1.04f, 0.048f, depth * 1.07f), metal);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * width * 0.36f;
                Box("Köşe zırhı", parent, center + new Vector3(x, 0f, -depth * 0.52f),
                    new Vector3(0.14f, height * 0.96f, 0.063f), metal);
                Box("Menteşe", parent, center + new Vector3(x, height * 0.34f, depth * 0.52f),
                    new Vector3(0.16f, 0.17f, 0.06f), metal);
                Box("Kilit tabanı", parent, center + new Vector3(x, height * 0.23f, -depth * 0.57f),
                    new Vector3(0.15f, 0.14f, 0.055f), rubber);
                Box("Kilit tırnağı", parent, center + new Vector3(x, height * 0.23f, -depth * 0.61f),
                    new Vector3(0.08f, 0.10f, 0.036f), metal);
                for (int pin = -1; pin <= 1; pin += 2)
                    Rod("Perçin", parent, center + new Vector3(x + pin * 0.044f, height * -0.26f, -depth * 0.557f),
                        center + new Vector3(x + pin * 0.044f, height * -0.26f, -depth * 0.60f), 0.015f, metal);
            }
            Box("Envanter etiketi", parent, center + new Vector3(0f, 0.035f, -depth * 0.52f),
                new Vector3(width * 0.28f, height * 0.25f, 0.033f), canvasTrim);
        }
    }
}
