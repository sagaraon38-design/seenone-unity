using System;
using UnityEngine;
using UnityEngine.UI;

namespace SeeNone
{
    internal sealed partial class IslandHud
    {
        private GameObject placementPanel, mapPanel;
        private RectTransform rotateButton, cancelButton, confirmPlacementButton;
        private RawImage mapImage;
        private Text mapStatus;
        private RectTransform mapPlayer, mapCamp;
        private Texture2D surfaceMap, caveMap;
        private Button eat, drink, heal;
        private readonly Button[] buildButtons = new Button[6];
        private readonly Button[] craftButtons = new Button[4];
        private readonly GameObject[] mapLandmarks = new GameObject[5];
        private const float MapLeft = -104f;
        private const float MapRight = 82f;
        private const float MapBottom = -58f;
        private const float MapTop = 64f;
        private static readonly Color32 DeepWater = new Color32(23, 57, 62, 255);
        private static readonly Color32 Shoal = new Color32(66, 124, 116, 255);
        private static readonly Color32 SandColor = new Color32(161, 143, 98, 255);
        private static readonly Color32 Lowland = new Color32(82, 113, 76, 255);
        private static readonly Color32 Highland = new Color32(150, 162, 107, 255);

        private void CreatePlacementControls(RectTransform parent)
        {
            var bar = At("Yapı yerleştirme", parent, new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(333f, 49f));
            placementPanel = bar.gameObject;
            rotateButton = MakeButton(bar, Middle, new Vector2(-110f, 0f), new Vector2(106f, 43f),
                "Döndür", HudAction.Rotate).GetComponent<RectTransform>();
            confirmPlacementButton = MakeButton(bar, Middle, Vector2.zero, new Vector2(106f, 43f),
                "Yerleştir", HudAction.Interact, true).GetComponent<RectTransform>();
            cancelButton = MakeButton(bar, Middle, new Vector2(110f, 0f), new Vector2(106f, 43f),
                "İptal", HudAction.CancelBuild).GetComponent<RectTransform>();
            SetBuilding(false);
        }

        public void SetBuilding(bool building) => placementPanel.SetActive(building);

        private void CreateBag(RectTransform bag)
        {
            var left = At("Üretim", bag, TopLeft, new Vector2(173f, -187f), new Vector2(264f, 30f));
            var right = At("İnşaat", bag, TopLeft, new Vector2(463f, -187f), new Vector2(264f, 30f));
            Label(left, "ÜRETİM VE MALZEME", 17, Foam, TextAnchor.MiddleLeft, true);
            Label(right, "KAMP YAPILARI", 17, Foam, TextAnchor.MiddleLeft, true);
            HudAction[] buildActions = { HudAction.Fire, HudAction.Shelter, HudAction.Wall, HudAction.Platform, HudAction.Collector, HudAction.Garden };
            string[] costs = { "3 odun · 2 taş", "5 odun · 3 lif", "4 odun", "5 odun · 1 ip", "3 odun · 1 ip · 1 hurda", "3 odun · 2 taş · 1 meyve" };
            for (int i = 0; i < buildButtons.Length; i++)
                buildButtons[i] = BagRow(bag, 462f, -225f - i * 47f, BuildName((BuildKind)i) + "\n" + costs[i], buildActions[i]);

            craftButtons[0] = BagRow(bag, 173f, -225f, "Taş balta\n2 odun · 2 taş · 1 lif", HudAction.Axe);
            craftButtons[1] = BagRow(bag, 173f, -272f, "İp\n3 lif", HudAction.Rope);
            craftButtons[2] = BagRow(bag, 173f, -319f, "Sargı\n2 lif", HudAction.Bandage);
            craftButtons[3] = BagRow(bag, 173f, -366f, "Geniş açılı fener\n2 hurda · 1 ip", HudAction.Lantern);
            heal = BagRow(bag, 173f, -413f, "Sargı kullan", HudAction.Heal);
            eat = MakeButton(bag, TopLeft, new Vector2(107f, -460f), new Vector2(128f, 42f), "Meyve ye", HudAction.Eat);
            drink = MakeButton(bag, TopLeft, new Vector2(239f, -460f), new Vector2(128f, 42f), "Su iç", HudAction.Drink);
            MakeButton(bag, TopLeft, new Vector2(173f, -520f), new Vector2(264f, 44f), "Harita", HudAction.Map);
            MakeButton(bag, TopLeft, new Vector2(462f, -520f), new Vector2(264f, 44f), "Oyuna dön", HudAction.Resume, true);
        }

        private Button BagRow(RectTransform bag, float x, float y, string text, HudAction button)
        {
            Button row = MakeButton(bag, TopLeft, new Vector2(x, y), new Vector2(264f, 43f), text, button);
            var label = row.GetComponentInChildren<Text>();
            label.fontSize = 16;
            label.lineSpacing = 0.91f;
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(52f, 0f);
            string iconName = button == HudAction.Heal ? "Bandage" : button.ToString();
            var icon = At("Tarif simgesi", (RectTransform)row.transform, new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(35f, 35f)).gameObject.AddComponent<RawImage>();
            icon.texture = Resources.Load<Texture2D>("Interface/" + iconName);
            icon.raycastTarget = false;
            return row;
        }

        public void RefreshBag(SurvivalState state)
        {
            itemText.text = $"Odun {state.wood}   Taş {state.stone}   Lif {state.fiber}   İp {state.rope}   Hurda {state.scrap}\n"
                + $"Meyve {state.fruit}   Su {state.water}   Sargı {state.bandage}"
                + (state.axe ? "   Balta ✓" : "") + (state.lantern ? "   Fener ✓" : "");
            for (int i = 0; i < buildButtons.Length; i++)
                buildButtons[i].interactable = !state.inCave && state.CanBuild((BuildKind)i);
            for (int i = 0; i < craftButtons.Length; i++)
                craftButtons[i].interactable = state.CanCraft((CraftKind)i);
            eat.interactable = state.fruit > 0 && state.hunger < 99f;
            drink.interactable = state.water > 0 && state.thirst < 99f;
            heal.interactable = state.bandage > 0 && state.health < 99f;
        }

        public static string BuildName(BuildKind kind)
        {
            switch (kind)
            {
                case BuildKind.Fire: return "Kamp ateşi";
                case BuildKind.Shelter: return "Barınak";
                case BuildKind.Wall: return "Ahşap çit";
                case BuildKind.Platform: return "Platform";
                case BuildKind.Collector: return "Yağmur toplayıcı";
                default: return "Meyve yatağı";
            }
        }

        private void CreateMap(RectTransform panel)
        {
            var container = Stretch("Harita", panel);
            mapPanel = container.gameObject;
            var frame = At("Arazi", container, TopLeft, new Vector2(318f, -280f), new Vector2(552f, 356f));
            mapImage = frame.gameObject.AddComponent<RawImage>();
            mapImage.raycastTarget = false;
            mapLandmarks[0] = Landmark(frame, CampaignWorld.Mouth, "Bazalt mağarası", 48f, -15f);
            mapLandmarks[1] = Landmark(frame, CampaignWorld.Outpost, "Kuzey istasyonu", 36f, 14f);
            mapLandmarks[2] = Landmark(frame, CampaignWorld.Spring, "Pınar", -8f, 15f);
            mapLandmarks[3] = Landmark(frame, CampaignWorld.Relay + new Vector2(2f, 1f), "Batı zirvesi", 42f, 12f);
            mapLandmarks[4] = Landmark(frame, new Vector2(67f, 7f), "Şamandıra", -22f, -15f);
            mapCamp = Dot("Kamp", frame, Copper, 11f);
            mapPlayer = Dot("Konum", frame, Ink, 14f);
            mapPlayer.GetComponent<Image>().sprite = ring;
            mapStatus = Label(At("Harita görevi", container, TopLeft, new Vector2(319f, -478f), new Vector2(549f, 43f)),
                "", 18, Foam, TextAnchor.MiddleLeft);
            MakeButton(container, TopLeft, new Vector2(318f, -531f), new Vector2(550f, 47f),
                "Oyuna dön", HudAction.Resume, true);
        }

        private GameObject Landmark(RectTransform frame, Vector2 point, string title, float labelX, float labelY)
        {
            var marker = Dot(title, frame, Copper, 8f);
            PlaceOnMap(marker, point, false);
            Label(At(title, marker, Middle, new Vector2(labelX, labelY), new Vector2(130f, 19f)),
                title, 14, Ink, TextAnchor.MiddleCenter, true);
            return marker.gameObject;
        }

        private RectTransform Dot(string title, RectTransform frame, Color color, float width)
        {
            var dot = At(title, frame, Middle, Vector2.zero, Vector2.one * width);
            Picture(dot, color);
            return dot;
        }

        private static void PlaceOnMap(RectTransform marker, Vector2 world, bool cave)
        {
            Vector2 point = cave
                ? new Vector2(Mathf.InverseLerp(-18f, 18f, world.x), Mathf.InverseLerp(-5f, 27f, world.y))
                : new Vector2(Mathf.InverseLerp(MapLeft, MapRight, world.x), Mathf.InverseLerp(MapBottom, MapTop, world.y));
            marker.anchorMin = point;
            marker.anchorMax = point;
            marker.anchoredPosition = Vector2.zero;
        }

        public void MapPosition(SurvivalState state, Vector3 world, float yaw, string goal)
        {
            mapImage.texture = state.inCave ? caveMap : surfaceMap;
            foreach (GameObject marker in mapLandmarks)
                marker.SetActive(!state.inCave);
            mapCamp.gameObject.SetActive(!state.inCave && (state.fireBuilt || state.shelterBuilt));
            PlaceOnMap(mapCamp, state.shelterBuilt ? new Vector2(state.shelterX, state.shelterZ)
                : new Vector2(state.fireX, state.fireZ), false);
            PlaceOnMap(mapPlayer, new Vector2(world.x, world.z), state.inCave);
            mapPlayer.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            mapStatus.text = goal;
        }

        public void SetMap(IslandTerrain terrain)
        {
            surfaceMap = DrawMap("Gelgit Adası haritası", (u, v) =>
            {
                float height = terrain.At(Mathf.Lerp(MapLeft, MapRight, u), Mathf.Lerp(MapBottom, MapTop, v));
                if (height < 0.5f)
                    return Color32.Lerp(DeepWater, Shoal, Mathf.InverseLerp(-4.2f, 0.5f, height));
                if (height < 2.65f)
                    return Color32.Lerp(Shoal, SandColor, Mathf.InverseLerp(0.5f, 2.65f, height));
                if (height < 3.8f)
                    return Color32.Lerp(SandColor, Lowland, Mathf.InverseLerp(2.65f, 3.8f, height));
                var color = (Color)Color32.Lerp(Lowland, Highland, Mathf.InverseLerp(3.8f, 18f, height));
                return color * (Mathf.Repeat(height, 1.8f) < 0.21f ? 0.87f : 1f);
            });
            caveMap = DrawMap("Bazalt mağarası planı", (u, v) =>
            {
                float x = Mathf.Lerp(-18f, 18f, u);
                float z = Mathf.Lerp(-5f, 27f, v);
                if (Vector2.Distance(new Vector2(x, z), new Vector2(CampaignWorld.CaveSpawn.x, CampaignWorld.CaveSpawn.z)) < 0.68f)
                    return Copper;
                return CampaignWorld.InCave(x, z) ? new Color32(122, 121, 94, 255) : new Color32(34, 41, 39, 255);
            });
        }

        private static Texture2D DrawMap(string title, Func<float, float, Color32> color)
        {
            const int width = 230, height = 148;
            var pixels = new Color32[width * height];
            for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                {
                    Color32 pixel = color(col / (float)(width - 1), row / (float)(height - 1));
                    if (col % 29 == 0 || row % 29 == 0)
                        pixel = Color32.Lerp(pixel, new Color32(186, 202, 181, 255), 0.16f);
                    pixel.a = 255;
                    pixels[row * width + col] = pixel;
                }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = title,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
