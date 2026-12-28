using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace SeeNone
{
    internal sealed partial class IslandArt
    {
        private readonly Transform root;
        private Transform modelParent;
        private readonly IslandTerrain terrain;
        private readonly Random random = new Random(46191);
        private readonly Material rock, scannedRock, bark, leaf, wood, red, fabric, metal, glow;
        private readonly Mesh[] scannedStones;
        private readonly Mesh[] trees = new Mesh[4];
        private readonly Mesh[] stones = new Mesh[5];
        private readonly Mesh branch;
        private readonly Mesh fern;
        private readonly Mesh post;
        private readonly Mesh fireMark;

        public IslandArt(Transform root, IslandTerrain terrain)
        {
            this.root = root;
            modelParent = root;
            this.terrain = terrain;
            rock = Matte("Bazalt", new Color(0.84f, 0.84f, 0.79f), "Ground/Stone");
            scannedRock = Matte("Yosunlu kıyı kayası", Color.white, "Props/CoastalRockColor", "Props/CoastalRockNormal");
            scannedRock.SetFloat("_Smoothness", 0.17f);
            scannedStones = Resources.LoadAll<Mesh>("Props/CoastalRocks");
            Array.Sort(scannedStones, (a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
            bark = Matte("Kabuk", new Color(0.93f, 0.88f, 0.80f), "Props/Bark", "Props/BarkNormal");
            leaf = Matte("İğne yaprak", Color.white, "Props/Canopy");
            leaf.SetInt("_Cull", (int)CullMode.Off);
            leaf.SetFloat("_LeafLight", 0.23f);
            leaf.EnableKeyword("_SEE_WIND");
            leaf.SetFloat("_Wind", 0.008f);
            wood = Matte("Yıpranmış ahşap", new Color(0.68f, 0.56f, 0.42f), "Props/Bark");
            red = Matte("Solmuş turuncu", new Color(0.82f, 0.25f, 0.065f), "Props/Paint");
            fabric = Matte("Branda", new Color(1f, 0.41f, 0.17f), "Props/CanvasColor", "Props/CanvasNormal");
            metal = Matte("Tuzlanmış metal", new Color(0.74f, 0.79f, 0.83f), "Props/AlloyColor", "Props/AlloyNormal");
            metal.SetFloat("_Smoothness", 0.32f);
            glow = Matte("Sıcak köz", new Color(0.81f, 0.31f, 0.09f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(0.82f, 0.19f, 0.025f));
            branch = Cylinder(6, 0.7f);
            fern = Fern();
            post = Cylinder(8, 0.93f);
            PrepareCoastModels();
            LoadCoastScans();
            fireMark = Cylinder(11, 0.1f);

            for (int i = 0; i < trees.Length; i++)
                trees[i] = Pine(21 + i * 103);
            for (int i = 0; i < stones.Length; i++)
                stones[i] = Stone(431 + i * 73);
        }

        public void Populate(Vector3 start, Vector3 signal)
        {
            var treeSpots = new List<Vector2>();
            for (int i = 0; i < 960 && treeSpots.Count < 205; i++)
            {
                float x = Range(-91f, 29f);
                float z = Range(-61f, 61f);
                float y = terrain.At(x, z);
                var location = new Vector2(x, z);
                if (y < 3.5f || Near(location, start, 5.5f) || Near(location, signal, 5f)
                    || CampaignWorld.ClearArea(x, z)
                    || treeSpots.Exists(spot => Vector2.Distance(spot, location) < 3.15f))
                    continue;

                treeSpots.Add(location);
                float height = Range(5f, 10.6f);
                var tree = Model("Karaçam", trees[treeSpots.Count % trees.Length],
                    new[] { bark, leaf }, Ground(x, z, -0.16f), Vector3.one * height, Range(0f, 360f));
                var trunkCollider = tree.AddComponent<CapsuleCollider>();
                trunkCollider.radius = 0.055f;
                trunkCollider.height = 0.83f;
                trunkCollider.center = Vector3.up * 0.37f;
                trunkCollider.height = 0.65f;
                HarvestTrees.Add(trunkCollider, new HarvestTree(treeSpots.Count - 1, tree, trunkCollider));
            }

            for (int i = 0; i < 330; i++)
            {
                float x = Range(-96f, 79f);
                float z = Range(-67f, 64f);
                float y = terrain.At(x, z);
                if (y < 1.45f || Near(new Vector2(x, z), start, 3f)
                    || Near(new Vector2(x, z), signal, 3f)
                    || CampaignWorld.ClearArea(x, z) || (x > 19f && Mathf.Abs(z - 6f) < 3.1f))
                    continue;
                float size = i % 5 == 0 ? Range(0.8f, 2.05f) : Range(0.14f, 0.67f);
                GameObject stone = Rock("Kıyı kayası", Ground(x, z, -size * 0.12f), size, i);
                if (size > 0.95f)
                {
                    var collision = stone.AddComponent<SphereCollider>();
                    collision.radius = 0.73f;
                    collision.center = Vector3.up * 0.25f;
                }
            }

            for (int i = 0; i < 380; i++)
            {
                float x = Range(-64f, 36f);
                float z = Range(-45f, 45f);
                float y = terrain.At(x, z);
                if (y > 2.9f && !Near(new Vector2(x, z), start, 3f))
                {
                    int variant = i % scannedFerns.Length;
                    Mesh scan = scannedFerns[variant];
                    bool detailed = scan != null && (variant >= 2 || i % 5 == 0);
                    Model("Eğrelti", detailed ? scan : fern, detailed ? fernSkin : leaf, Ground(x, z, -0.03f),
                        Vector3.one * Range(0.6f, 1.65f), Range(0f, 360f), false);
                }
            }

            for (int i = 0; i < 22; i++)
            {
                float angle = i / 22f * Mathf.PI * 2f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 135f, -4f, Mathf.Sin(angle) * 135f);
                Rock("Açık deniz kayalığı", position, Range(7f, 17f), i);
            }

            for(int j=0;j<48;j++){
                float a=j*2.39996f;
                float x=-13+Mathf.Cos(a)*55, z=Mathf.Sin(a)*43;
                var clump=Ground(x,z,-.034f);
                if(clump.y<1.6f || clump.y>4.15f || (clump-start).sqrMagnitude<12)continue;
                var grass=TideKit.Put("DuneGrass",root,Vector3.zero);
                grass.SetPositionAndRotation(clump,Quaternion.Euler(0,j*37,0));
            }
            Beacon(signal, false);
            Beacon(Ground(67f, 7f), true);
            for (int i = 0; i < 6; i++)
            {
                float x = 25f + 7f * i;
                float z = 6f + Mathf.Sin((x - 19f) * 0.105f) * 2.2f + 2.05f;
                var position = Ground(x, z);
                TideKit.Put("MusselBar",root,Vector3.zero).position=position;
                Model("Gelgit hattı kazığı", post, wood, position, new Vector3(0.075f, 1.52f, 0.075f), 16f);
                Model("Su seviyesi işareti", post, red, position + Vector3.up * 1.28f,
                    new Vector3(0.088f, 0.15f, 0.088f), 16f);
            }

            Vector3 landing = Ground(17f, -15f);
            for (int i = 0; i < 5; i++)
            {
                var offset = new Vector3(i * 0.39f, 0f, Mathf.Sin(i) * 0.2f);
                GameObject debris = Model("Kırık kıyı sandığı", branch, wood, landing + offset,
                    new Vector3(0.085f, 2.1f + i * 0.125f, 0.078f), 24f);
                debris.transform.Rotate(78f, 0f, 6f, Space.Self);
            }
            DressCoast(start);
            ShoreProps(start);
        }

        private void DressCoast(Vector3 start)
        {
            var coastalGrass = Matte("Kıyı otları", new Color(0.34f, 0.39f, 0.23f));
            coastalGrass.SetInt("_Cull", (int)CullMode.Off);
            coastalGrass.SetFloat("_LeafLight", 0.24f);
            for (int patch = 0; patch < 9; patch++)
            {
                var blades = new MeshShape();
                float centerX = start.x - 28f + (patch % 3) * 20f;
                float centerZ = start.z - 14f + (patch / 3) * 15f;
                for (int i = 0; i < 72; i++)
                {
                    float x = centerX + Range(-10f, 10f);
                    float z = centerZ + Range(-8f, 8f);
                    Vector3 point = Ground(x, z, -0.06f);
                    if (point.y < 2.1f || (point - start).sqrMagnitude < 7f)
                        continue;

                    for (int blade = 0; blade < 8; blade++)
                    {
                        float angle = Range(0f, Mathf.PI * 2f);
                        var lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        var side = Vector3.Cross(lean, Vector3.up) * Range(0.009f, 0.034f);
                        var foot = point + lean * Range(0f, 0.21f);
                        var bend = foot + (lean * 0.17f + Vector3.up * 0.48f) * Range(0.35f, 1.05f);
                        var tip = bend + lean * Range(0.03f, 0.17f) + Vector3.up * 0.14f;
                        blades.Quad(foot - side, foot + side, bend + side * 0.38f, bend - side * 0.38f, 0);
                        blades.Triangle(bend - side * 0.38f, bend + side * 0.38f, tip, 0);
                    }
                }
                if (blades.VertexCount > 0)
                    Model("Kıyı çayırı", blades.Make("Kıyı çayırı", 1), coastalGrass,
                        Vector3.zero, Vector3.one, 0f, false);
            }

            Rock("Islak kıyı kayası", Ground(start.x + 2.6f, start.z - 0.3f, -0.16f), 1.46f, 4);
            Rock("Yosunlu kıyı kayası", Ground(start.x + 6.8f, start.z + 3.4f, -0.28f), 1.44f, 3);
            for (int i = 0; i < 13; i++)
            {
                float x = 113f + i * 2.8f + Range(-6f, 15f);
                float z = 40f + i * 4.7f + Range(-14f, 6f);
                float height = Range(10f, 19f) * (0.70f + 0.40f * Mathf.Sin(i * 0.38f));
                Mesh ridge = scannedStones.Length == 0 ? stones[i % stones.Length] : scannedStones[i % scannedStones.Length];
                Material ridgeMaterial = scannedStones.Length == 0 ? rock : scannedRock;
                Model("Açık deniz kayalık sırtı", ridge, ridgeMaterial,
                    new Vector3(x, -2.9f, z), new Vector3(height * 1.16f, height, height * 1.48f),
                    Range(0f, 360f), false);
            }
        }

        public GameObject TimberModel(Vector3 position)
        {
            return DetailedLog("Toplanabilir karaçam kütüğü", position, 25f, 1.35f, 0.17f);
        }

        public GameObject SupplyModel(Supply supply, Vector3 position, int index)
        {
            var item=TideKit.Put(supply.ToString(),root,Vector3.zero);
            item.position=position-Vector3.up*(supply==Supply.Fuse?0f:.065f);
            item.localRotation=Quaternion.Euler(0,(index*137)%360,0);
            return item.gameObject;
        }

        public Light BuildFire(Vector3 position, Transform camp)
        {
            Transform previous = modelParent;
            modelParent = camp;
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9f;
                var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.55f;
                Rock("Ocak taşı", position + offset, 0.25f, i);
            }
            for (int i = 0; i < 3; i++)
            {
                var log = Model("Ocak odunu", branch, wood, position + Vector3.up * (0.12f + i * 0.05f),
                    new Vector3(0.071f, 0.65f, 0.065f), 35f + i * 61f);
                log.transform.Rotate(85f, 0f, 0f, Space.Self);
            }
            Model("Köz", fireMark, glow, position + Vector3.up * 0.03f, new Vector3(0.3f, 0.13f, 0.3f), 0f);
            TideKit.Put("Wood",camp,Vector3.zero).position=position+Vector3.right*.97f;
            TideKit.Put("CookPot",camp,Vector3.zero).position=position;
            AddFlame(position + Vector3.up * 0.15f, camp);
            Embers(position + Vector3.up * 0.35f, false, camp);
            var source = new GameObject("Ateş ışığı");
            source.transform.SetParent(camp, false);
            source.transform.position = position + Vector3.up * 0.7f;
            var light = source.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.49f, 0.16f);
            light.range = 11f;
            light.intensity = 2.1f;
            modelParent = previous;
            return light;
        }

        public void BuildShelter(Vector3 position, float yaw, Transform camp)
        {
            DetailedShelter(position, yaw, camp);
        }

        public void Embers(Vector3 position, bool flare, Transform parent)
        {
            var go = new GameObject(flare ? "Görsel kurtarma işareti" : "Uçuşan kıvılcımlar");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var settings = particles.main;
            settings.loop = true;
            settings.startLifetime = flare ? 2.4f : 0.65f;
            settings.startSpeed = flare ? 2.2f : 0.65f;
            settings.startSize = flare ? 0.16f : 0.07f;
            settings.startColor = flare ? new Color(1f, 0.23f, 0.18f) : new Color(1f, 0.58f, 0.15f);
            settings.maxParticles = flare ? 432 : 128;
            var emit = particles.emission;
            emit.rateOverTime = flare ? 145f : 83f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = flare ? 11f : 20f;
            shape.radius = 0.17f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial =
                new Material(Resources.Load<Shader>("SoftParticle"));
            particles.Play();
        }

        private void Beacon(Vector3 position, bool buoy)
        {
            if (buoy)
            {
                var tower=TideKit.Put("Tower",root,Vector3.zero);
                tower.SetPositionAndRotation(position,Quaternion.Euler(0,68f,0));
                Model("Sürüklenmiş şamandıra gövdesi", stones[1], red, position + Vector3.right * 1.3f,
                    new Vector3(0.84f, 0.9f, 0.83f), 60f);
                Model("Şamandıra halkası", post, metal, position + Vector3.right * 1.3f + Vector3.up * 0.83f,
                    new Vector3(0.13f, 0.42f, 0.13f), 31f);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                var leg = Model("İşaret sehpası", post, wood, position,
                    new Vector3(0.08f, 3.0f, 0.08f), i * 120f);
                leg.transform.position += leg.transform.right * 0.85f;
                leg.transform.Rotate(0f, 0f, 17f, Space.Self);
            }
            Model("Rüzgâr işareti", post, red, position + Vector3.up * 2.7f,
                new Vector3(0.21f, 0.4f, 0.21f), 0f);
        }

        private GameObject Rock(string title, Vector3 position, float size, int index)
        {
            bool useScan = scannedStones.Length > 0 && size >= 0.63f && size <= 4f;
            Mesh mesh = useScan ? scannedStones[index % scannedStones.Length] : stones[index % stones.Length];
            return Model(title, mesh, useScan ? scannedRock : rock, position,
                new Vector3(1.08f, Range(0.66f, 1.19f), Range(0.62f, 1.06f)) * size, Range(0f, 360f));
        }

        private Vector3 Ground(float x, float z, float offset = 0f)
        {
            return new Vector3(x, terrain.At(x, z) + offset, z);
        }

        private static bool Near(Vector2 point, Vector3 other, float radius)
        {
            return Vector2.SqrMagnitude(point - new Vector2(other.x, other.z)) < radius * radius;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private static Material Matte(string title, Color color, string texture = null, string normals = null)
        {
            var material = new Material(Resources.Load<Shader>("IslandSurface")) { name = title, color = color };
            if (texture != null)
            {
                material.mainTexture = Resources.Load<Texture2D>(texture);
                // Only tiled materials use the UV perturbation. Scan atlases and
                // canopy alpha edges keep the original UV mapping.
                string arm = null;
                switch (texture)
                {
                    case "Ground/Stone": arm = "Ground/StoneARM"; normals ??= "Ground/StoneNormal"; break;
                    case "Props/PlankColor": arm = "Ground/PlankARM"; break;
                    case "Props/CanvasColor": arm = "Ground/CanvasARM"; break;
                    case "Props/AlloyColor": arm = "Ground/AlloyARM"; break;
                    case "Props/Bark": normals ??= "Props/BarkNormal"; break;
                }
                if (arm != null)
                {
                    Texture2D packed = Resources.Load<Texture2D>(arm);
                    if (packed != null)
                    {
                        material.SetTexture("_ARMMap", packed);
                        material.EnableKeyword("_SEE_ARM");
                    }
                }
                if (texture == "Ground/Stone" || texture == "Props/Bark" ||
                    texture == "Props/PlankColor" || texture == "Props/CanvasColor" ||
                    texture == "Props/AlloyColor")
                    material.EnableKeyword("_SEE_TILE");
            }
            if (normals != null)
            {
                Texture2D map = Resources.Load<Texture2D>(normals);
                if (map != null)
                {
                    material.SetTexture("_BumpMap", map);
                    material.EnableKeyword("_SEE_NORMALS");
                }
            }
            return material;
        }

        private GameObject Model(string title, Mesh mesh, Material material, Vector3 position, Vector3 scale, float yaw,
            bool casts = true)
        {
            return Model(title, mesh, new[] { material }, position, scale, yaw, casts);
        }

        private GameObject Model(string title, Mesh mesh, Material[] materials, Vector3 position, Vector3 scale,
            float yaw, bool casts = true)
        {
            var model = new GameObject(title);
            model.transform.SetParent(modelParent, false);
            model.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            model.transform.localScale = scale;
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return model;
        }

        private static Mesh Pine(int seed)
        {
            var random = new Random(seed);
            var mesh = new MeshShape();
            var lower = new Vector3(0.008f, 0.29f, -0.006f);
            var upper = new Vector3(-0.017f, 0.62f, 0.014f);
            mesh.RingTube(Vector3.down * 0.03f, lower, 0.044f, 0.032f, 12, 0);
            mesh.RingTube(lower, upper, 0.032f, 0.021f, 12, 0);
            mesh.RingTube(upper, Vector3.up * 0.98f, 0.021f, 0.005f, 12, 0);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.0472f + (float)random.NextDouble() * 0.33f;
                float length = 0.063f + (float)random.NextDouble() * 0.05f;
                var rootEnd = new Vector3(Mathf.Cos(angle) * length, -0.012f, Mathf.Sin(angle) * length);
                mesh.RingTube(Vector3.up * 0.036f, rootEnd, 0.018f, 0.003f, 7, 0);
            }
            for (int tier = 0; tier < 7; tier++)
            {
                float y = 0.26f + tier * 0.101f;
                float spread = Mathf.Lerp(0.27f, 0.075f, tier / 6f);
                int count = tier < 5 ? 8 : 6;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * Mathf.PI * 2f / count + tier * 0.63f + (float)random.NextDouble() * 0.42f;
                    float length = spread * (0.67f + (float)random.NextDouble() * 0.52f);
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 side = Vector3.Cross(direction, Vector3.up);
                    Vector3 stem = Vector3.up * (y + (float)random.NextDouble() * 0.044f);
                    if (tier < 5)
                        mesh.RingTube(stem, stem + direction * length * 0.8f, 0.009f, 0.002f, 4, 0);
                    mesh.Frond(stem, stem + direction * length - Vector3.up * 0.025f,
                        side, length * 0.27f, 1);
                    mesh.Frond(stem + direction * length * 0.22f,
                        stem + direction * length * 0.89f + Vector3.up * (length * 0.27f),
                        side, length * 0.27f, 1);
                    mesh.Frond(stem + direction * length * 0.41f,
                        stem + direction * length * 0.98f - Vector3.up * (length * 0.34f),
                        side, length * 0.21f, 1);
                }
            }
            return mesh.Make("Karaçam " + seed, 2);
        }

        private static Mesh Fern()
        {
            var shape = new MeshShape();
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                shape.Frond(Vector3.zero, direction * 0.39f + Vector3.up * (0.16f + i * 0.035f),
                    Vector3.Cross(direction, Vector3.up), 0.085f, 0);
            }
            return shape.Make("Kıyı eğreltisi", 1);
        }

        internal static Mesh Cylinder(int sides, float top)
        {
            var shape = new MeshShape();
            shape.RingTube(Vector3.zero, Vector3.up, 1f, top, sides, 0);
            return shape.Make("Silindir", 1);
        }

        private static Mesh Stone(int seed)
        {
            var random = new Random(seed);
            var shape = new MeshShape();
            const int sides = 9;
            var rings = new Vector3[3, sides];
            for (int band = 0; band < 3; band++)
            {
                for (int side = 0; side < sides; side++)
                {
                    float angle = (side + band * 0.3f) * Mathf.PI * 2f / sides;
                    float radius = (band == 1 ? 0.91f : band == 0 ? 0.74f : 0.48f)
                        * (0.78f + (float)random.NextDouble() * 0.41f);
                    rings[band, side] = new Vector3(Mathf.Cos(angle) * radius,
                        -0.22f + band * 0.49f + (float)random.NextDouble() * 0.23f, Mathf.Sin(angle) * radius);
                }
            }
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                for (int band = 0; band < 2; band++)
                    shape.Quad(rings[band, side], rings[band + 1, side],
                        rings[band + 1, next], rings[band, next], 0);
                shape.Triangle(rings[2, side], new Vector3(0.1f, 0.96f, -0.08f), rings[2, next], 0);
            }
            return shape.Make("Aşınmış kaya " + seed, 1);
        }

        private sealed class MeshShape
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> coordinates = new List<Vector2>();
            private readonly List<int>[] faces = { new List<int>(), new List<int>() };
            private static readonly Vector2 A = new Vector2(0f, 0f);
            private static readonly Vector2 B = new Vector2(1f, 0f);
            private static readonly Vector2 C = new Vector2(1f, 1f);
            private static readonly Vector2 D = new Vector2(0f, 1f);

            public int VertexCount => vertices.Count;

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, int layer)
                => Triangle(a, b, c, A, B, C, layer);

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, int layer)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                coordinates.Add(uvA);
                coordinates.Add(uvB);
                coordinates.Add(uvC);
                faces[layer].Add(start);
                faces[layer].Add(start + 1);
                faces[layer].Add(start + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int layer)
                => Quad(a, b, c, d, A, B, C, D, layer);

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, int layer)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                coordinates.Add(uvA);
                coordinates.Add(uvB);
                coordinates.Add(uvC);
                coordinates.Add(uvD);
                faces[layer].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            public void RingTube(Vector3 start, Vector3 end, float bottom, float top, int sides, int layer)
            {
                Vector3 axis = (end - start).normalized;
                Vector3 localX = Vector3.Cross(axis, Mathf.Abs(axis.x) > 0.8f ? Vector3.forward : Vector3.right).normalized;
                Vector3 localY = Vector3.Cross(axis, localX);
                for (int i = 0; i < sides; i++)
                {
                    float angleA = i * Mathf.PI * 2f / sides;
                    float angleB = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 a = localX * Mathf.Cos(angleA) + localY * Mathf.Sin(angleA);
                    Vector3 b = localX * Mathf.Cos(angleB) + localY * Mathf.Sin(angleB);
                    float u0 = (float)i / sides;
                    float u1 = (float)(i + 1) / sides;
                    Quad(start + a * bottom, start + b * bottom, end + b * top, end + a * top,
                        new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 1f), new Vector2(u0, 1f), layer);
                    var center = new Vector2(0.5f, 0.5f);
                    var capA = center + new Vector2(Mathf.Cos(angleA), Mathf.Sin(angleA)) * 0.5f;
                    var capB = center + new Vector2(Mathf.Cos(angleB), Mathf.Sin(angleB)) * 0.5f;
                    Triangle(end, end + a * top, end + b * top, center, capA, capB, layer);
                }
            }

            public void Frond(Vector3 start, Vector3 end, Vector3 side, float width, int layer)
            {
                Vector3 middle = Vector3.Lerp(start, end, 0.55f) + Vector3.up * (width * 0.32f);
                Vector3 left = side * width;
                Quad(start - left * 0.32f, middle - left, middle + left, start + left * 0.32f, layer);
                Quad(middle - left, end - left * 0.19f, end + left * 0.19f, middle + left, layer);
            }

            public Mesh Make(string name, int subMeshes)
            {
                var mesh = new Mesh { name = name, subMeshCount = subMeshes };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, coordinates);
                for (int i = 0; i < subMeshes; i++)
                    mesh.SetTriangles(faces[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
