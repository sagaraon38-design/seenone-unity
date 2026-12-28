using System.Collections.Generic;
using UnityEngine;

namespace SeeNone
{
    internal sealed partial class IslandArt
    {
        public readonly Dictionary<Collider, HarvestTree> HarvestTrees = new Dictionary<Collider, HarvestTree>();
        private Mesh cube;
        private Material caveStone, amberPaint, guideMaterial;
        private GameObject guide;

        public void CreateLandmarks(Transform caveRoot)
        {
            caveStone = Matte("Islak mağara taşı", new Color(0.57f, 0.59f, 0.56f), "Ground/Stone");
            amberPaint = Matte("Solgun sarı boya", new Color(0.94f, 0.68f, 0.25f), "Props/Paint");
            foreach (HarvestTree tree in HarvestTrees.Values)
            {
                float width = tree.Model.transform.localScale.x * 0.052f;
                tree.Stump = Model("Karaçam kütüğü", post, bark, tree.Model.transform.position + Vector3.up * 0.09f,
                    new Vector3(width, 0.62f, width), 0f);
                tree.Stump.SetActive(false);
            }

            Vector3 entrance = Ground(CampaignWorld.Mouth.x, CampaignWorld.Mouth.y);
            var arch = WorldRoot("Bazalt mağarası", root, entrance, 0f);
            TideKit.Put("BasaltGate",arch,Vector3.zero);
            TideKit.Put("Lantern",arch,new Vector3(-1.03f,1.29f,-1.26f));
            Box("Kaya eşiği", arch, new Vector3(0f, 0.02f, 0.25f), new Vector3(4.3f, 0.19f, 2.2f), caveStone, true);
            if (seaCliff != null)
            {
                ScanAt("Sol bazalt yüzü", arch, seaCliff, cliffSkin, new Vector3(-1.79f, -0.24f, 0f),
                    new Vector3(0.47f, 0.96f, 0.46f), 188f);
                ScanAt("Sağ bazalt yüzü", arch, seaCliff, cliffSkin, new Vector3(1.95f, -0.19f, 0.16f),
                    new Vector3(0.48f, 0.93f, 0.44f), 5f);
                ScanAt("Kırıklı bazalt saçağı", arch, seaCliff, cliffSkin, new Vector3(0f, 2.34f, 0.35f),
                    new Vector3(0.88f, 0.28f, 0.54f), 180f);
            }
            else
            {
                Box("Sol bazalt sütunu", arch, new Vector3(-1.5f, 1.28f, 0f), new Vector3(1.45f, 2.7f, 1.75f), caveStone);
                Box("Sağ bazalt sütunu", arch, new Vector3(1.5f, 1.28f, 0f), new Vector3(1.45f, 2.7f, 1.75f), caveStone);
                Box("Mağara saçağı", arch, new Vector3(0f, 2.7f, 0f), new Vector3(4.6f, 0.89f, 2.3f), caveStone);
            }
            Box("Karanlık ağız", arch, new Vector3(0f, 1.28f, 0.61f), new Vector3(1.72f, 2.4f, 0.12f),
                Matte("Mağara gölgesi", new Color(0.041f, 0.038f, 0.03f)));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                var offset = new Vector3(Mathf.Cos(angle) * 2.6f, -0.25f, Mathf.Sin(angle) * 2.1f);
                Rock("Bazalt blokları", entrance + offset, 1.15f + (i % 3) * 0.6f, i);
            }
            Box("Sarı geçit işareti", arch, new Vector3(-1.45f, 1.43f, -0.95f), new Vector3(0.37f, 0.25f, 0.06f), amberPaint);

            Vector3 north = Ground(CampaignWorld.Outpost.x, CampaignWorld.Outpost.y);
            var outpost = WorldRoot("Kuzey gözetleme istasyonu", root, north, 0f);
            Box("İstasyon zemini", outpost, new Vector3(0f, 0.08f, 0f), new Vector3(5.4f, 0.22f, 4.7f), wood, true);
            Box("Arka duvar", outpost, new Vector3(0f, 1.37f, 2.23f), new Vector3(5.45f, 2.6f, 0.25f), metal, true);
            Box("Batı duvarı", outpost, new Vector3(-2.6f, 1.35f, 0.5f), new Vector3(0.22f, 2.65f, 3.55f), metal, true);
            Box("Çatı", outpost, new Vector3(0f, 2.75f, 0f), new Vector3(5.72f, 0.24f, 4.9f), metal, true)
                .transform.localRotation = Quaternion.Euler(6f, 0f, 1f);
            Box("Ön direk", outpost, new Vector3(2.4f, 1.37f, -2.15f), new Vector3(0.18f, 2.7f, 0.18f), wood, true);
            Vector3 chestCenter = new Vector3(0f, 0.53f, 0.78f);
            var chest = TideKit.Put("Chest", outpost, new Vector3(0,.2f,.78f));
            lid = TideKit.Put("Lid",chest,new Vector3(0,.47f,.35f));
            treasure = TideKit.Put("Key",chest,new Vector3(0,.39f,0));
            var bounds = outpost.gameObject.AddComponent<BoxCollider>();
            bounds.center = chestCenter;
            bounds.size = new Vector3(1.3f,.65f,.68f);
            DressOutpost(outpost);
            Box("Ölçüm anteni", outpost, new Vector3(1.8f, 4.1f, 1.65f), new Vector3(0.11f, 3.2f, 0.11f), metal);
            Box("Ölçüm anteni kolu", outpost, new Vector3(1.8f, 5.28f, 1.65f), new Vector3(2f, 0.09f, 0.09f), metal);
            Box("İstasyon işareti", outpost, new Vector3(0f, 2.33f, -2.32f), new Vector3(2.2f, 0.36f, 0.06f), amberPaint);

            Vector3 springPosition = Ground(CampaignWorld.Spring.x, CampaignWorld.Spring.y);
            var spring = WorldRoot("Sarnıç pınarı", root, springPosition, 0f);
            Box("Su havuzu", spring, new Vector3(0f, 0.12f, 0f), new Vector3(2.05f, 0.24f, 2.05f), metal);
            Box("Berrak su", spring, new Vector3(0f, 0.25f, 0f), new Vector3(1.5f, 0.04f, 1.5f),
                Matte("Pınar suyu", new Color(0.10f, 0.38f, 0.4f)));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                Rock("Pınar çevresi", springPosition + new Vector3(Mathf.Cos(angle), 0.08f, Mathf.Sin(angle)) * 1.12f, 0.53f, i);
            }

            var relay = WorldRoot("Zirve aktarıcısı", root, Ground(CampaignWorld.Relay.x, CampaignWorld.Relay.y), 0f);
            TideKit.Put("Radio",relay,Vector3.zero);
            Box("Aktarıcı kabini", relay, Vector3.up * 0.62f, new Vector3(0.95f, 1.22f, 0.7f), metal, true);
            Box("Aktarıcı paneli", relay, new Vector3(0f, 0.95f, -0.39f), new Vector3(0.42f, 0.25f, 0.085f), amberPaint);
            Box("Aktarıcı direği", relay, new Vector3(0f, 2.43f, 0.33f), new Vector3(0.12f, 3.44f, 0.12f), metal);
            Box("Aktarıcı anteni", relay, new Vector3(0f, 3.9f, 0.33f), new Vector3(1.65f, 0.12f, 0.26f), red);

            CreateCave(caveRoot);
        }

        private void CreateCave(Transform caveRoot)
        {
            foreach (Vector2Int cell in CampaignWorld.Walkable())
            {
                Vector3 center = CampaignWorld.Cell(cell.x, cell.y);
                Box("Mağara zemini", caveRoot, center - Vector3.up * 0.22f, new Vector3(4f, 0.44f, 4f), caveStone, true);
                Box("Mağara tavanı", caveRoot, center + Vector3.up * 3.41f, new Vector3(4f, 0.45f, 4f), caveStone, true);
                for (int edge = 0; edge < 4; edge++)
                {
                    bool alongX = edge < 2;
                    int direction = edge % 2 == 0 ? -1 : 1;
                    int x = cell.x + (alongX ? direction : 0);
                    int z = cell.y + (alongX ? 0 : direction);
                    if (CampaignWorld.Open(x, z))
                        continue;
                    Vector3 offset = alongX ? Vector3.right * (direction * 1.88f) : Vector3.back * (direction * 1.88f);
                    Vector3 size = alongX ? new Vector3(0.28f, 3.3f, 4f) : new Vector3(4f, 3.3f, 0.28f);
                    Box("Bazalt tünel duvarı", caveRoot, center + offset + Vector3.up * 1.61f, size, caveStone, true);
                }

                if ((cell.x * 3 + cell.y) % 4 == 0)
                {
                    Vector3 formation = center + new Vector3(1.1f, 2.5f, 1.2f);
                    var spike = Model("Sarkıt", post, caveStone, formation, new Vector3(0.31f, 0.94f, 0.34f), 0f);
                    spike.transform.SetParent(caveRoot, true);
                    spike.transform.Rotate(0f, 0f, 172f);
                }
            }
            CaveLamp(caveRoot, CampaignWorld.CaveSpawn + new Vector3(0f, 1.8f, -0.7f));
            CaveLamp(caveRoot, CampaignWorld.CaveFuse + new Vector3(0.6f, 1.8f, 0.65f));
            Box("Mağara çıkış levhası", caveRoot, CampaignWorld.CaveSpawn + new Vector3(0f, 1.25f, -2.08f),
                new Vector3(0.9f, 0.47f, 0.08f), amberPaint);
            Box("Sigorta tablası", caveRoot, CampaignWorld.CaveFuse + new Vector3(0f, 0.24f, 0f),
                new Vector3(0.94f, 0.48f, 0.69f), metal);
            Box("Bakım günlüğü", caveRoot, CampaignWorld.CaveRecord + new Vector3(0f, 0.50f, 0f),
                new Vector3(0.58f, 0.08f, 0.46f), amberPaint);
            Box("Günlük sehpası", caveRoot, CampaignWorld.CaveRecord + new Vector3(0f, 0.23f, 0f),
                new Vector3(0.62f, 0.45f, 0.52f), wood);
        }

        private static void CaveLamp(Transform parent, Vector3 position)
        {
            Transform lamp = WorldRoot("Mağara bakım lambası", parent, position, 0f);
            TideKit.Put("Lantern",lamp,new Vector3(0,-.17f,0));
            var light = lamp.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 1.25f;
            light.range = 5f;
            light.color = new Color(1f, 0.72f, 0.43f);
        }

        public void BuildPiece(CampPiece piece, Vector3 position, Transform camp)
        {
            Transform anchor = WorldRoot(piece.kind.ToString(), camp, position, piece.yaw);
            if(piece.kind==BuildKind.Platform)
                TideKit.Put("Rope",anchor,new Vector3(.8f,.38f,.8f)).localScale=Vector3.one*.75f;
            switch (piece.kind)
            {
                case BuildKind.Wall:
                    TideKit.Put("SeaWall",anchor,Vector3.zero);
                    var fence=anchor.gameObject.AddComponent<BoxCollider>();
                    fence.center=Vector3.up*.89f;
                    fence.size=new Vector3(2.3f,1.78f,.24f);
                    break;
                case BuildKind.Platform:
                    TideKit.Put("DeckFrame",anchor,Vector3.zero);
                    Box("Ahşap platform", anchor, Vector3.up * 0.23f, new Vector3(2.3f, 0.23f, 2.3f), wood, true);
                    for (int n = -3; n <= 3; n++)
                        Box("Platform tahtası", anchor, new Vector3(n * 0.31f, 0.347f, 0f), new Vector3(0.28f, 0.053f, 2.31f), plank);
                    break;
                case BuildKind.Collector:
                    TideKit.Put("RainFunnel",anchor,Vector3.zero);
                    var bucket=anchor.gameObject.AddComponent<BoxCollider>();
                    bucket.center=Vector3.up*.25f;
                    bucket.size=new Vector3(1.22f,.48f,.82f);
                    break;
                case BuildKind.Garden:
                    TideKit.Put("GardenFrame",anchor,Vector3.zero);
                    Box("Toprak yatağı", anchor, Vector3.up * 0.10f, new Vector3(1.5f, 0.2f, 1.3f), bark);
                    for (int n = -2; n <= 2; n++)
                    {
                        bool hasScan = scannedFerns[3] != null;
                        ScanAt("Fide", anchor, hasScan ? scannedFerns[3] : fern, hasScan ? fernSkin : leaf,
                            new Vector3(n * 0.24f, 0.21f, Mathf.Cos(n) * 0.15f), Vector3.one * 0.49f, n * 28f);
                        ScanAt("Kıyı meyvesi", anchor, stones[1], red, new Vector3(n * 0.24f, 0.26f, 0.11f),
                            new Vector3(0.052f, 0.069f, 0.051f), n * 39f);
                    }
                    break;
            }
        }

        public void ShowGuide(Vector3 position, Vector3 size, float yaw, bool valid)
        {
            if (guide == null)
            {
                guideMaterial = new Material(Resources.Load<Shader>("BuildGuide"));
                guide = Box("Yapı önizlemesi", root, Vector3.zero, Vector3.one, guideMaterial, false);
                var renderer = guide.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            guide.transform.position = position;
            guide.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            guide.transform.localScale = size;
            guideMaterial.color = valid ? new Color(0.4f, 0.94f, 0.74f, 0.40f) : new Color(0.98f, 0.3f, 0.22f, 0.5f);
            guide.SetActive(true);
        }

        public void HideGuide()
        {
            if (guide != null)
                guide.SetActive(false);
        }

        private GameObject Box(string title, Transform parent, Vector3 position, Vector3 size, Material material, bool collision = false)
        {
            if (cube == null)
            {
                GameObject prototype = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = prototype.GetComponent<MeshFilter>().sharedMesh;
                prototype.SetActive(false);
                Object.Destroy(prototype);
            }
            var renderer = IslandMeshes.CreateRenderer(title, parent, cube, material);
            renderer.transform.localPosition = position;
            renderer.transform.localScale = size;
            if (collision)
                renderer.gameObject.AddComponent<BoxCollider>();
            return renderer.gameObject;
        }

        private static Transform WorldRoot(string title, Transform parent, Vector3 position, float yaw)
        {
            Transform anchor = new GameObject(title).transform;
            anchor.SetParent(parent, false);
            anchor.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return anchor;
        }

        public Transform CreateAxe(Transform parent)
        {
            return TideKit.Put("Axe",parent,Vector3.zero,true);
        }

        public Transform MakeWatcher(Transform parent)
        {
            beast=TideKit.Put("Watcher",parent,Vector3.zero);
            for(int i=0;i<4;i++)
            {
                int side=(i%2==0)?-1:1;
                legs[i]=TideKit.Put("Leg",beast,new Vector3(side*.19f,1.35f,i<2?.45f:-.46f));
                legs[i].localScale=new Vector3(side,1,i<2?1:-1);
            }
            return beast;
        }
    }
}
