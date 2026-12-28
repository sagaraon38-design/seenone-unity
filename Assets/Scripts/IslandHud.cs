using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SeeNone
{
    internal enum HudAction
    {
        NewGame, ConfirmNew, Back, Continue, Recover, Resume, Pause, Inventory, Map,
        Fire, Shelter, Wall, Platform, Collector, Garden, Axe, Rope, Bandage, Lantern,
        Eat, Drink, Heal, Interact, Torch, Crouch, Jump, ToggleSound, GraphicsMode, Main, Rotate, CancelBuild
    }

    internal sealed partial class IslandHud
    {
        private static readonly Color Ink = new Color32(234, 242, 231, 255);
        private static readonly Color Muted = new Color32(185, 204, 190, 255);
        private static readonly Color Copper = new Color32(237, 178, 116, 255);
        private static readonly Color Foam = new Color32(150, 217, 200, 255);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Middle = Vector2.one * 0.5f;

        private readonly Action<HudAction> action;
        private readonly Font font, displayFont;
        private readonly RectTransform safe;
        private readonly RectTransform game;
        private readonly RectTransform touch;
        private readonly RectTransform overlay;
        private readonly RectTransform interactButton;
        private readonly RectTransform pauseButton;
        private readonly RectTransform inventoryButton;
        private readonly RectTransform sprintButton;
        private readonly RectTransform[] otherControls;
        private readonly RectTransform knob;
        private readonly Image knobImage;
        private readonly Button interact;
        private readonly Text objective, tide, clock, direction, prompt, toast, itemText, overlayTitle, overlayBody;
        private readonly Image health, warmth, thirst, hunger, stamina, tint;
        private readonly Button continueButton, newGameButton, recoverButton, exploreButton;
        private readonly GameObject menuContent;
        private readonly GameObject titleScreen, overlayContent, pauseButtons, bagButtons, endButtons, confirmButtons;
        private readonly RectTransform mapButton;
        private Rect lastSafe;
        private string lastOverlay = "";
        private readonly Sprite ring, solid, buttonSurface, primarySurface, panelSurface;
        private static readonly string[] Axes = { "K", "KD", "D", "GD", "G", "GB", "B", "KB" };

        public bool IsOverlay => overlay.gameObject.activeSelf;

        public IslandHud(Transform root, Action<HudAction> action)
        {
            this.action = action;
            font = Resources.Load<Font>("Interface/NotoSans-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            displayFont = Resources.Load<Font>("Interface/NotoSerifDisplay-Bold") ?? font;
            buttonSurface = InterfaceSurface("Button");
            primarySurface = InterfaceSurface("Primary");
            panelSurface = InterfaceSurface("Panel");
            ring = Resources.Load<Sprite>("HudRing");
            solid = Resources.Load<Sprite>("HudSolid");
            var canvasObject = new GameObject("SeeNone arayüzü", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.transform.SetParent(root, false);
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            var eventObject = new GameObject("Giriş olayları", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(root, false);
            var eventSystem = eventObject.GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = false;
            var module = eventObject.GetComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null)
                module.AssignDefaultActions();
            titleScreen = Stretch("SeeNone başlık ekranı", (RectTransform)canvasObject.transform).gameObject;
            safe = Stretch("Güvenli ekran alanı", (RectTransform)canvasObject.transform);
            game = Stretch("Oyun arayüzü", safe);
            tint = Picture(Stretch("Su altında renk", game), new Color(0.02f, 0.19f, 0.22f, 0f));
            var vitals = At("Durum", game, TopLeft, new Vector2(157f, -97f), new Vector2(278f, 149f));
            Surface(vitals, panelSurface, Color.white);
            health = Stat(vitals, "CAN", 130f, new Color32(224, 123, 108, 255));
            warmth = Stat(vitals, "ISI", 105f, Copper);
            thirst = Stat(vitals, "SU", 80f, Foam);
            hunger = Stat(vitals, "TOKLUK", 55f, new Color32(174, 204, 130, 255));

            stamina = Stat(vitals, "ENERJİ", 30f, new Color32(130, 181, 222, 255));

            var task = At("Görev", game, TopRight, new Vector2(-241f, -85f), new Vector2(442f, 125f));
            Surface(task, panelSurface, Color.white);
            Label(At("Görev başlığı", task, TopLeft, new Vector2(221f, -23f), new Vector2(410f, 22f)),
                "GELGİT ADASI", 15, Foam, TextAnchor.MiddleLeft, true);
            objective = Label(At("Hedef", task, TopLeft, new Vector2(221f, -54f), new Vector2(410f, 43f)),
                "", 20, Ink, TextAnchor.MiddleLeft);
            tide = Label(At("Gelgit", task, TopLeft, new Vector2(221f, -101f), new Vector2(410f, 24f)),
                "", 17, Copper, TextAnchor.MiddleLeft);

            var heading = At("Yön", game, new Vector2(0.5f, 1f), new Vector2(0f, -47f), new Vector2(155f, 51f));
            Surface(heading, panelSurface, Color.white);
            direction = Label(At("Yön değeri", heading, Middle, new Vector2(0f, 10f), new Vector2(150f, 22f)),
                "", 18, Ink, TextAnchor.MiddleCenter, true);
            clock = Label(At("Saat", heading, Middle, new Vector2(0f, -11f), new Vector2(150f, 19f)),
                "", 14, Muted, TextAnchor.MiddleCenter);

            Label(At("Nişangâh", game, Middle, Vector2.zero, new Vector2(17f, 17f)),
                "·", 20, Ink, TextAnchor.MiddleCenter, true);
            prompt = Label(At("Etkileşim açıklaması", game, Middle, new Vector2(0f, -57f), new Vector2(530f, 38f)),
                "", 22, Ink, TextAnchor.MiddleCenter, true);
            toast = Label(At("Durum mesajı", game, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(620f, 39f)),
                "", 19, Copper, TextAnchor.MiddleCenter, true);
            pauseButton = MakeButton(game, BottomRight, new Vector2(-67f, 36f), new Vector2(102f, 42f),
                "Duraklat", HudAction.Pause).GetComponent<RectTransform>();
            inventoryButton = MakeButton(game, BottomRight, new Vector2(-180f, 36f), new Vector2(112f, 42f),
                "Çanta", HudAction.Inventory).GetComponent<RectTransform>();

            mapButton = MakeButton(game, BottomRight, new Vector2(-292f, 36f), new Vector2(101f, 42f),
                "Harita", HudAction.Map).GetComponent<RectTransform>();
            touch = Stretch("Dokunmatik kontroller", game);
            var stick = At("Hareket çemberi", touch, Vector2.zero, new Vector2(109f, 123f), new Vector2(126f, 126f));
            var ringImage = Picture(stick, new Color(0.77f, 0.87f, 0.82f, 0.45f));
            ringImage.sprite = ring;
            knob = At("Hareket kolu", stick, Middle, Vector2.zero, new Vector2(46f, 46f));
            knobImage = Picture(knob, new Color(0.82f, 0.93f, 0.86f, 0.58f));
            knobImage.sprite = ring;

            var run = At("Koş", touch, Vector2.zero, new Vector2(214f, 111f), new Vector2(68f, 48f));
            Surface(run, panelSurface, Color.white);
            Label(Stretch("Koş etiketi", run), "Koş", 17, Ink, TextAnchor.MiddleCenter, true);
            sprintButton = run;
            interact = MakeButton(touch, BottomRight, new Vector2(-96f, 143f), new Vector2(105f, 65f),
                "Etkileş", HudAction.Interact);
            interactButton = interact.GetComponent<RectTransform>();
            otherControls = new[]
            {
                MakeButton(touch, BottomRight, new Vector2(-207f, 143f), new Vector2(82f, 54f),
                    "Zıpla", HudAction.Jump).GetComponent<RectTransform>(),
                MakeButton(touch, BottomRight, new Vector2(-88f, 219f), new Vector2(91f, 48f),
                    "Eğil", HudAction.Crouch).GetComponent<RectTransform>(),
                MakeButton(touch, BottomRight, new Vector2(-182f, 219f), new Vector2(82f, 48f),
                    "Fener", HudAction.Torch).GetComponent<RectTransform>()
            };

            CreatePlacementControls(game);
            overlay = Stretch("Menü katmanı", safe);
            var veil = Picture(overlay, new Color(0.012f, 0.034f, 0.028f, 0.42f));
            veil.raycastTarget = true;
            overlayContent = Stretch("Oyun içi menüler", overlay).gameObject;
            var panel = At("Menü paneli", (RectTransform)overlayContent.transform, Middle, Vector2.zero, new Vector2(636f, 596f));
            Surface(panel, panelSurface, Color.white);
            Picture(At("Başlık çizgisi", panel, TopLeft, new Vector2(318f, -17f), new Vector2(552f, 1f)), new Color32(212, 179, 126, 140));
            overlayTitle = Label(At("Menü adı", panel, TopLeft, new Vector2(318f, -53f), new Vector2(552f, 62f)),
                "", 55, Ink, TextAnchor.MiddleLeft, true);
            overlayBody = Label(At("Menü açıklaması", panel, TopLeft, new Vector2(318f, -114f), new Vector2(552f, 62f)),
                "", 21, Foam, TextAnchor.UpperLeft);
            itemText = Label(At("Çanta durumu", panel, TopLeft, new Vector2(318f, -156f), new Vector2(552f, 51f)),
                "", 19, Ink, TextAnchor.MiddleLeft, true);

            var artwork = Stretch("Akşam kıyısı", (RectTransform)titleScreen.transform).gameObject.AddComponent<RawImage>();
            artwork.texture = Resources.Load<Texture2D>("Interface/MenuCoast");
            artwork.raycastTarget = false;
            var fit = artwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = artwork.texture != null ? (float)artwork.texture.width / artwork.texture.height : 16f / 9f;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var shade = Stretch("Yazı gölgesi", (RectTransform)titleScreen.transform).gameObject.AddComponent<RawImage>();
            shade.texture = Resources.Load<Texture2D>("Interface/MenuShade");
            shade.raycastTarget = false;
            var menu = Stretch("Başlangıç düğmeleri", overlay);
            var left = new Vector2(0f, 0.5f);
            var title = Label(At("Oyun adı", menu, left, new Vector2(291f, 136f), new Vector2(422f, 121f)),
                "SeeNone", 93, Ink, TextAnchor.MiddleLeft);
            title.font = displayFont;
            Label(At("Ada adı", menu, left, new Vector2(290f, 65f), new Vector2(420f, 37f)),
                "G E L G İ T   A D A S I", 20, Copper, TextAnchor.MiddleLeft, true);
            Picture(At("Bakır çizgi", menu, left, new Vector2(123f, 37f), new Vector2(86f, 2f)), Copper);
            Label(At("Başlangıç açıklaması", menu, left, new Vector2(291f, -15f), new Vector2(422f, 80f)),
                "Kıyıda kamp kur, çekilen suların açtığı rotaları keşfet ve yardım çağır.", 20, Ink, TextAnchor.MiddleLeft);
            continueButton = MakeButton(menu, left, new Vector2(245f, -110f), new Vector2(330f, 59f),
                "Devam et", HudAction.Continue, true);
            var newButton = MakeButton(menu, left, new Vector2(245f, -182f), new Vector2(330f, 59f),
                "Yeni oyun", HudAction.NewGame);
            Label(At("Sürüm", menu, Vector2.zero, new Vector2(198f, 41f), new Vector2(236f, 28f)),
                "v" + Application.version, 15, Muted, TextAnchor.MiddleLeft);
            var galleryButton = MakeButton(menu, new Vector2(1,0), new Vector2(-136,55), new Vector2(222,52),
                "Ada çizimleri", HudAction.Back);
            galleryButton.onClick.RemoveAllListeners();
            var gallery = Stretch("Ada çizimleri",menu);
            var backdrop = Picture(gallery,new Color(.025f,.05f,.065f,1));
            backdrop.raycastTarget=true;
            var frame=Stretch("Albüm",gallery);
            frame.offsetMin=new Vector2(10,80);
            frame.offsetMax=new Vector2(-10,-8);
            var plate=Stretch("Çizim",frame).gameObject.AddComponent<RawImage>();
            plate.raycastTarget=false;
            var aspect=plate.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            void ShowPlate(string id)
            {
                plate.texture=Resources.Load<Texture2D>("Interface/"+id);
                if(plate.texture) aspect.aspectRatio=(float)plate.texture.width/plate.texture.height;
                gallery.gameObject.SetActive(true);
            }
            void GalleryControl(float x,string caption,UnityEngine.Events.UnityAction clicked)
            {
                var control=MakeButton(gallery,new Vector2(.5f,0),new Vector2(x,40),new Vector2(177,53),caption,HudAction.Back);
                control.onClick.RemoveAllListeners();
                control.onClick.AddListener(clicked);
            }
            galleryButton.onClick.AddListener(()=>ShowPlate("Equipment"));
            GalleryControl(-190,"Ekipman",()=>ShowPlate("Equipment"));
            GalleryControl(0,"Sis Gözcüsü",()=>ShowPlate("Watcher"));
            GalleryControl(190,"Kapat",()=>{gallery.gameObject.SetActive(false);plate.texture=null;});
            gallery.gameObject.SetActive(false);
            menuContent = menu.gameObject;
            newGameButton = newButton;

            pauseButtons = Stretch("Duraklatıldı", panel).gameObject;
            var paused = (RectTransform)pauseButtons.transform;
            MakeButton(paused, Middle, new Vector2(0f, -13f), new Vector2(510f, 54f),
                "Oyuna dön", HudAction.Resume, true);
            MakeButton(paused, Middle, new Vector2(0f, -78f), new Vector2(510f, 49f),
                "Sesi aç / kapat", HudAction.ToggleSound);
            MakeButton(paused, Middle, new Vector2(0f, -142f), new Vector2(510f, 49f),
                "Kaydet ve ana menüye dön", HudAction.Main);

            var quality=MakeButton(paused,Middle,new Vector2(0,-205),new Vector2(510,49),
                "Grafik",HudAction.GraphicsMode);
            quality.name="Grafik profili";
            void SyncQuality()
            {
                quality.GetComponentInChildren<Text>().text=PlayerPrefs.GetInt(CoastCamera.Key,0)==1
                    ?"Grafik • Yüksek   /   Dengeliye geç":"Grafik • Dengeli   /   Yükseğe geç";
            }
            SyncQuality();
            quality.onClick.AddListener(SyncQuality);
            bagButtons = Stretch("Envanter", panel).gameObject;
            CreateBag((RectTransform)bagButtons.transform);
            CreateMap(panel);

            confirmButtons = Stretch("Yeni oyun onayı", panel).gameObject;
            var confirmation = (RectTransform)confirmButtons.transform;
            MakeButton(confirmation, Middle, new Vector2(0f, -34f),
                new Vector2(510f, 54f), "Yeni oyunu başlat", HudAction.ConfirmNew, true);
            MakeButton(confirmation, Middle, new Vector2(0f, -98f),
                new Vector2(510f, 54f), "Geri dön", HudAction.Back);

            endButtons = Stretch("Bölüm sonucu", panel).gameObject;
            var end = (RectTransform)endButtons.transform;
            recoverButton = MakeButton(end, Middle, new Vector2(0f, -20f),
                new Vector2(510f, 54f), "Kamptan devam et", HudAction.Recover, true);
            exploreButton = MakeButton(end, Middle, new Vector2(0f, -20f),
                new Vector2(510f, 54f), "Keşfe dön", HudAction.Resume, true);
            MakeButton(end, Middle, new Vector2(0f, -85f),
                new Vector2(510f, 57f), "Ana menüye dön", HudAction.Main);

            Label(At("Sürüm", panel, new Vector2(0f, 0f), new Vector2(318f, 18f), new Vector2(554f, 22f)),
                $"SEENONE   /   {Application.version}", 14, Muted, TextAnchor.MiddleRight);
            View("menu", false);
        }

        public void View(string page, bool canContinue = false)
        {
            if (lastOverlay == page && page != "menu")
                return;
            lastOverlay = page;
            overlay.gameObject.SetActive(page != "play");
            game.gameObject.SetActive(page == "play");
            bool isTitle = page == "menu";
            titleScreen.SetActive(isTitle || page == "confirm" || page == "loading");
            continueButton.gameObject.SetActive(canContinue);
            var startButton = (RectTransform)newGameButton.transform;
            startButton.anchoredPosition = new Vector2(245f, canContinue ? -182f : -110f);
            menuContent.SetActive(isTitle);
            overlayContent.SetActive(!isTitle);
            overlay.GetComponent<Image>().color = isTitle ? Color.clear : new Color(0.012f, 0.034f, 0.028f, 0.56f);
            newGameButton.targetGraphic.GetComponent<Image>().sprite = canContinue ? buttonSurface : primarySurface;
            newGameButton.GetComponentInChildren<Text>().color = canContinue ? Ink : new Color32(30, 26, 21, 255);
            pauseButtons.SetActive(page == "pause");
            confirmButtons.SetActive(page == "confirm");
            bagButtons.SetActive(page == "bag");
            mapPanel.SetActive(page == "map");
            overlayBody.gameObject.SetActive(page != "bag" && page != "map");
            recoverButton.gameObject.SetActive(page == "lost" && canContinue);
            exploreButton.gameObject.SetActive(page == "won");
            endButtons.SetActive(page == "won" || page == "lost" || page == "startupError");
            itemText.gameObject.SetActive(page == "bag");
            continueButton.interactable = canContinue;
            switch (page)
            {
                case "menu":
                    overlayTitle.text = "SeeNone";
                    overlayBody.text = "GELGİT ADASI\nKıyıda kamp kur, adanın izini sür ve yardım çağır.";
                    break;
                case "confirm":
                    overlayTitle.text = "Yeni oyun";
                    overlayBody.text = "Mevcut ada ilerlemen ve kamp kayıt noktan silinecek.";
                    break;
                case "map":
                    overlayTitle.text = "Harita";
                    break;
                case "loading":
                    overlayTitle.text = "Ada hazırlanıyor";
                    overlayBody.text = "Gelgit Adası yükleniyor…";
                    break;
                case "startupError":
                    overlayTitle.text = "Ada açılamadı";
                    overlayBody.text = "Bir sorun nedeniyle ada yüklenemedi. Hata kodu SN02.";
                    break;
                case "pause":
                    overlayTitle.text = "Duraklatıldı";
                    overlayBody.text = "Oyun burada bekliyor.";
                    break;
                case "bag":
                    overlayTitle.text = "Çanta";
                    overlayBody.text = "Topladığın malzemelerle kuru zeminde kamp kur.";
                    break;
                case "won":
                    overlayTitle.text = "İşaret görüldü";
                    overlayBody.text = "Kurtarma ekibi telsize cevap verdi.\nGelgit Adası tamamlandı.";
                    break;
                case "lost":
                    overlayTitle.text = "Geceyi atlatamadın";
                    overlayTitle.fontSize = 43;
                    overlayBody.text = canContinue ? "Son kamp kayıt noktasından dönebilirsin." : "Yeni bir seferde tekrar deneyebilirsin.";
                    return;
            }
            overlayTitle.fontSize = 55;
        }

        public void Display(SurvivalState state, IslandControls input, float yaw, float waterLevel, string task,
            string use, string message, bool submerged)
        {
            health.fillAmount = state.health * 0.01f;
            warmth.fillAmount = state.warmth * 0.01f;
            thirst.fillAmount = state.thirst * 0.01f;
            hunger.fillAmount = state.hunger * 0.01f;
            stamina.fillAmount = state.stamina * 0.01f;
            objective.text = task;
            bool opens = waterLevel < 0.94f;
            bool rising = SurvivalRules.Tide(state.time + 2f) > waterLevel;
            tide.text = state.inCave ? "BAZALT MAĞARASI" : $"Geçit {(opens ? "AÇIK" : "SU ALTINDA")}   ·   Su {(waterLevel - 0.33f):0.0} m {(rising ? "↑" : "↓")}";
            float phase = state.time % SurvivalRules.DayLength;
            int minute = phase < SurvivalRules.Dawn
                ? (int)(14 * 60 + phase * (900f / SurvivalRules.Dawn))
                : SurvivalRules.IsDawn(state.time)
                    ? (int)(5 * 60 + (phase - SurvivalRules.Dawn) * (150f / SurvivalRules.DawnWindow))
                    : (int)(7.5f * 60 + (phase - SurvivalRules.Dawn - SurvivalRules.DawnWindow)
                        * (390f / (SurvivalRules.DayLength - SurvivalRules.Dawn - SurvivalRules.DawnWindow)));
            int day = (int)((state.time + (SurvivalRules.DayLength - SurvivalRules.Dawn)) / SurvivalRules.DayLength) + 1;
            clock.text = $"GÜN {day}   {(minute / 60) % 24:00}:{minute % 60:00}";
            direction.text = $"{Axes[Mathf.RoundToInt(yaw / 45f) % Axes.Length]}  {Mathf.RoundToInt(yaw) % 360:000}°";
            prompt.text = use;
            toast.text = message;
            touch.gameObject.SetActive(input.TouchMode);
            knob.anchoredPosition = input.Stick * 34f;
            knobImage.color = new Color(0.82f, 0.93f, 0.86f, input.StickActive ? 0.93f : 0.46f);
            interact.interactable = use.Length > 0;
            tint.color = new Color(0.025f, 0.22f, 0.24f, submerged ? 0.65f : 0f);
        }

        public void RefreshSafeArea()
        {
            Rect area = Screen.safeArea;
            if (area == lastSafe && area.width > 0f)
                return;
            lastSafe = area;
            if (area.width <= 0f || area.height <= 0f)
                return;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;
        }

        public bool RunContains(Vector2 position) => Inside(sprintButton, position);
        public bool ControlContains(Vector2 position)
        {
            if (Inside(pauseButton, position) || Inside(inventoryButton, position) || Inside(interactButton, position)
                || Inside(mapButton, position)
                || placementPanel.activeSelf && (Inside(rotateButton, position) || Inside(cancelButton, position)
                    || Inside(confirmPlacementButton, position)))
                return true;
            foreach (RectTransform button in otherControls)
            {
                if (Inside(button, position))
                    return true;
            }
            return false;
        }

        private static bool Inside(RectTransform box, Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(box, position);
        }

        private Image Stat(RectTransform parent, string name, float y, Color color)
        {
            var text = At(name, parent, Vector2.zero, new Vector2(46f, y - 3f), new Vector2(61f, 21f));
            Label(text, name, 13, Ink, TextAnchor.MiddleLeft, true);
            var track = At("Çubuk", parent, Vector2.zero, new Vector2(178f, y - 3f), new Vector2(167f, 7f));
            Picture(track, new Color(0.58f, 0.69f, 0.61f, 0.23f));
            var fill = Picture(Stretch("Dolum", track), color);
            fill.sprite = solid;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            return fill;
        }

        private Button MakeButton(RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size,
            string label, HudAction next, bool primary = false)
        {
            RectTransform rect = At(label, parent, anchor, position, size);
            Image bg = Surface(rect, primary ? primarySurface : buttonSurface, Color.white);
            bg.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.91f, 1f, 0.91f);
            colors.pressedColor = new Color(0.69f, 0.84f, 0.8f);
            colors.disabledColor = new Color(0.48f, 0.55f, 0.54f, 0.72f);
            button.colors = colors;
            button.onClick.AddListener(() => action(next));
            Label(Stretch("Etiket", rect), label, size.x > 200f ? 20 : 17,
                primary ? new Color32(30, 26, 21, 255) : Ink, TextAnchor.MiddleCenter, true);
            return button;
        }

        private Text Label(RectTransform r, string value, int size, Color color, TextAnchor alignment, bool bold = false)
        {
            var text = r.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Sprite InterfaceSurface(string name)
        {
            Texture2D texture = Resources.Load<Texture2D>("Interface/" + name);
            return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Middle, 100f, 0, SpriteMeshType.FullRect, new Vector4(17f, 17f, 17f, 17f));
        }

        private static Image Surface(RectTransform r, Sprite sprite, Color color)
        {
            Image image = Picture(r, color);
            image.sprite = sprite;
            if (sprite != null)
                image.type = Image.Type.Sliced;
            return image;
        }

        private static Image Picture(RectTransform r, Color color)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform At(string title, RectTransform parent, Vector2 anchor, Vector2 p, Vector2 size)
        {
            var child = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            child.anchorMin = child.anchorMax = anchor;
            child.sizeDelta = size;
            child.anchoredPosition = p;
            return child;
        }

        private static RectTransform Stretch(string title, RectTransform parent)
        {
            RectTransform child = At(title, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            child.anchorMax = Vector2.one;
            child.offsetMin = child.offsetMax = Vector2.zero;
            return child;
        }
    }
}
