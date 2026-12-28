using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;

namespace SeeNone
{
    public sealed partial class IslandSession : MonoBehaviour
    {
        private const string SaveKey = "SeeNone.GelgitAdasi.v1";
        private const string SoundKey = "SeeNone.Sound";
        private const float StartHeading = 68f;
        private static readonly Vector2 StartPoint = new Vector2(14f, -10f);
        private static readonly Vector2 SummitPoint = new Vector2(-31f, 16f);
        private static readonly string[] ItemNames = { "Odun", "Taş", "Lif", "Meyve", "Su", "İşaret fişeği", "Hurda", "Sigorta", "Aktarıcı anahtarı", "İp", "Sargı" };

        private readonly List<Pickup> pickups = new List<Pickup>();
        private readonly IslandInput input = new IslandInput();
        private readonly HashSet<int> collected = new HashSet<int>();
        private IslandTerrain terrain;
        private IslandArt art;
        private IslandPlayer player;
        private TidePresence presence;
        private IslandHud hud;
        private Transform islandRoot, surfaceRoot, islandObjects, ocean, campObjects;
        private Camera menuCamera;
        private bool worldReady;
        private string menuError;
        private Material water, sky;
        private Light sun, fire;
        private AudioSource sea, wind, feedback;
        private AudioClip chopSound;
        private CoastCamera coast;
        private SurvivalState state;
        private string screen = "menu";
        private string toast = "";
        private float toastUntil, saveAt, worldDrawAt, hudDrawAt;
        private HudAction? moveAction;
        private Pickup selected;
        private bool signalSelected;
        private bool activeSession;
        private bool hasSave;
        private bool muted;

        private void Awake()
        {
            Application.targetFrameRate = 45;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;
            QualitySettings.shadowDistance = 47f;
            QualitySettings.pixelLightCount = 3;
            menuCamera = Child("Menü arka planı").gameObject.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(0.045f, 0.11f, 0.13f);
            menuCamera.cullingMask = 0;

            try
            {
                EnhancedTouchSupport.Enable();
                hud = new IslandHud(transform, Handle);
                muted = PlayerPrefs.GetInt(SoundKey, 0) == 1;
                AudioListener.volume = muted ? 0f : 1f;
                hasSave = Load() != null;
                hud.View("menu", hasSave);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                menuError = "SeeNone ana menüsü açılamadı. Hata kodu SN01.";
            }
        }

        private void OpenGame(SurvivalState next, bool fresh = false)
        {
            if (screen != "menu")
                return;
            ChangeScreen("loading");
            StartCoroutine(LoadGame(next, fresh));
        }

        private IEnumerator LoadGame(SurvivalState next, bool fresh)
        {
            yield return null;
            try
            {
                if (!worldReady)
                {
                    InitializeWorld();
                    worldReady = true;
                }
                StartGame(next);
                if (fresh)
                {
                    PlayerPrefs.DeleteKey(CheckpointKey);
                    PlayerPrefs.Save();
                }
                menuCamera.enabled = false;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                if (islandRoot != null)
                {
                    islandRoot.gameObject.SetActive(false);
                    Destroy(islandRoot.gameObject);
                    islandRoot = null;
                }
                worldReady = false;
                activeSession = false;
                menuCamera.enabled = true;
                pickups.Clear();
                ChangeScreen("startupError");
            }
        }

        private void InitializeWorld()
        {
            islandRoot = Child("Ada");
            surfaceRoot = Child("Ada yüzeyi", islandRoot);
            islandObjects = Child("Ada nesneleri", surfaceRoot);
            terrain = new IslandTerrain(surfaceRoot);
            art = new IslandArt(islandObjects, terrain);
            art.Populate(OnGround(StartPoint.x, StartPoint.y), OnGround(SummitPoint.x, SummitPoint.y));
            var surface = IslandMeshes.HorizontalSurface();
            CreateWater(surface);
            CreateLighting();
            CreateAudio();
            presence = new TidePresence(surfaceRoot, surface);
            player = new IslandPlayer(islandRoot);
            coast=player.View.gameObject.AddComponent<CoastCamera>();
            coast.Bind(water,ocean,sun);
            PlaceSupplies();
            InitializeCampaign();
            fixedPickupCount = pickups.Count;
        }

        private void OnGUI()
        {
            if (menuError == null)
                return;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.height / 23, 16, 34),
                wordWrap = true
            };
            GUI.Label(new Rect(Screen.width * 0.08f, Screen.height * 0.2f,
                Screen.width * 0.84f, Screen.height * 0.6f), menuError, style);
        }

        private void Update()
        {
            if (hud == null || menuError != null)
                return;
            hud.RefreshSafeArea();
            bool playing = screen == "play";
            IslandControls controls = input.Read(hud, playing);
            if (controls.Menu)
            {
                if (screen == "play" && pendingBuild.HasValue)
                    CancelBuild();
                else if (screen == "play")
                    ChangeScreen("pause");
                else if (screen == "pause" || screen == "bag" || screen == "map")
                    ChangeScreen("play");
                else if (screen == "confirm")
                    ChangeScreen("menu");
                return;
            }
            if (controls.Map && (playing || screen == "map" || screen == "bag"))
            {
                OpenMap();
                return;
            }
            if (controls.Inventory)
            {
                if (screen == "play")
                    ChangeScreen("bag");
                else if (screen == "bag" || screen == "map")
                    ChangeScreen("play");
                return;
            }

            if (!playing)
                return;

            switch (moveAction)
            {
                case HudAction.Interact: controls.Interact = true; break;
                case HudAction.Torch: controls.Torch = true; break;
                case HudAction.Crouch: controls.Crouch = true; break;
                case HudAction.Jump: controls.Jump = true; break;
            }
            moveAction = null;
            if (controls.Rotate && pendingBuild.HasValue)
                buildRotation += 45f;
            controls.Sprint &= !state.exhausted && state.stamina > 6f;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.075f);
            float tide = SurvivalRules.Tide(state.time);
            player.Tick(controls, dt, state.inCave ? -100f : tide);
            float warmthRadius = DistanceXZ(player.Position, state.fireX, state.fireZ);
            bool nearFire = !state.inCave && state.fireBuilt && warmthRadius < 5.5f;
            bool sheltered = state.inCave || state.shelterBuilt && DistanceXZ(player.Position, state.shelterX, state.shelterZ) < 2.1f;
            SurvivalRules.Advance(state, dt, player.Swimming, nearFire, sheltered, player.Sprinting, player.Submerged);
            if (!state.inCave && (Mathf.Abs(player.Position.x) > Edge || Mathf.Abs(player.Position.z) > Edge))
            {
                state.health = Mathf.Max(0f, state.health - 18f);
                player.Spawn(OnGround(StartPoint.x, StartPoint.y) + Vector3.up * 0.06f, StartHeading);
                Say("Akıntı seni kıyıya sürükledi.");
            }
            if (state.inCave && player.Position.y < CampaignWorld.CaveFloor - 1.3f)
                player.Spawn(CampaignWorld.CaveSpawn + Vector3.up * 0.07f, 0f);

            if (!state.inCave)
            {
                float chill = presence.Tick(player.Position, player.Swimming, player.Sprinting, nearFire,
                    state.time, SurvivalRules.Night(state.time), tide, dt, terrain, out bool wakeWarning);
                state.warmth = Mathf.Max(0f, state.warmth - chill);
                if (wakeWarning)
                    Say("Suda bir iz var. Sığlıktan çıkıp kuru zemine yönel.");
            }
            TickCampaign(dt, nearFire, sheltered);
            DrawPlacement();

            if (state.health <= 0f)
            {
                Finish("lost");
                return;
            }

            FindTarget();
            if (controls.Interact)
            {
                Interact();
                if (screen != "play")
                    return;
            }

            if (Time.unscaledTime >= worldDrawAt)
            {
                DrawWorld(state.time, SurvivalRules.Night(state.time));
                worldDrawAt = Time.unscaledTime + 0.07f;
            }
            if (Time.unscaledTime >= hudDrawAt)
            {
                DrawHud(controls);
                hudDrawAt = Time.unscaledTime + 0.10f;
            }

            if (state.time >= saveAt)
                Save();
        }

        private void Handle(HudAction action)
        {
            switch (action)
            {
                case HudAction.NewGame:
                    if (hasSave)
                        ChangeScreen("confirm");
                    else
                        StartNew();
                    break;
                case HudAction.ConfirmNew:
                    StartNew();
                    break;
                case HudAction.Back:
                    ChangeScreen("menu");
                    break;
                case HudAction.Continue:
                    SurvivalState saved = Load();
                    if (saved != null)
                        OpenGame(saved);
                    break;
                case HudAction.Pause: ChangeScreen("pause"); break;
                case HudAction.Inventory: ChangeScreen("bag"); break;
                case HudAction.Resume: ChangeScreen("play"); break;
                case HudAction.Map: OpenMap(); break;
                case HudAction.CancelBuild: CancelBuild(); break;
                case HudAction.Rotate: if (pendingBuild.HasValue) buildRotation += 45f; break;
                case HudAction.Fire: BeginBuild(BuildKind.Fire); break;
                case HudAction.Shelter: BeginBuild(BuildKind.Shelter); break;
                case HudAction.Wall: BeginBuild(BuildKind.Wall); break;
                case HudAction.Platform: BeginBuild(BuildKind.Platform); break;
                case HudAction.Collector: BeginBuild(BuildKind.Collector); break;
                case HudAction.Garden: BeginBuild(BuildKind.Garden); break;
                case HudAction.Axe: Craft(CraftKind.Axe); break;
                case HudAction.Rope: Craft(CraftKind.Rope); break;
                case HudAction.Bandage: Craft(CraftKind.Bandage); break;
                case HudAction.Lantern: Craft(CraftKind.Lantern); break;
                case HudAction.Heal:
                    if (state.Heal())
                    {
                        hud.RefreshBag(state);
                        PlayFeedback();
                        Save();
                    }
                    break;
                case HudAction.Recover:
                    SurvivalState camp = Load();
                    ChangeScreen("menu");
                    if (camp != null)
                        OpenGame(camp);
                    break;
                case HudAction.Drink: Consume(Supply.Water); break;
                case HudAction.Eat: Consume(Supply.Fruit); break;
                case HudAction.Main:
                    if (activeSession)
                        Save();
                    activeSession = false;
                    if (worldReady)
                        presence.Reset();
                    ChangeScreen("menu");
                    break;
                case HudAction.GraphicsMode:
                    if(coast) coast.Toggle();
                    break;
                case HudAction.ToggleSound:
                    muted = !muted;
                    AudioListener.volume = muted ? 0f : 1f;
                    PlayerPrefs.SetInt(SoundKey, muted ? 1 : 0);
                    PlayerPrefs.Save();
                    break;
                default:
                    moveAction = action;
                    break;
            }
        }

        private void StartGame(SurvivalState next)
        {
            if (campObjects != null)
            {
                campObjects.gameObject.SetActive(false);
                Destroy(campObjects.gameObject);
            }
            pickups.RemoveRange(fixedPickupCount, pickups.Count - fixedPickupCount);
            campObjects = Child("Kamp ve işaret", surfaceRoot);
            state = next;
            state.Migrate();
            collected.Clear();
            foreach (int id in state.collected ?? Array.Empty<int>())
                collected.Add(id);
            PrepareCampaign();
            presence.Reset();
            foreach (Pickup item in pickups)
                item.Model.SetActive(!collected.Contains(item.Id));

            fire = null;
            if (state.fireBuilt)
                SpawnFire(OnGround(state.fireX, state.fireZ));
            if (state.shelterBuilt)
                SpawnShelter(OnGround(state.shelterX, state.shelterZ), state.shelterYaw);
            var position = OnGround(state.playerX, state.playerZ, 0.08f);
            if (state.savedHeight && state.surfaceY < position.y + 2.2f)
                position.y = Mathf.Max(position.y, state.surfaceY);
            if (state.inCave)
            {
                position = CampaignWorld.InCave(state.caveX, state.caveZ)
                    ? new Vector3(state.caveX, CampaignWorld.CaveFloor + 0.08f, state.caveZ)
                    : CampaignWorld.CaveSpawn + Vector3.up * 0.08f;
            }
            else
                position.y = Mathf.Max(position.y, SurvivalRules.Tide(state.time) - 0.66f);
            player.Spawn(position, state.inCave ? state.caveYaw : state.playerYaw);
            DrawWorld(state.time, SurvivalRules.Night(state.time));
            activeSession = true;
            ChangeScreen("play");
            Say(state.inCave ? "Bazalt mağarası" : "Malzemeye yaklaş, üzerine bak ve Etkileş'e dokun.");
            Save();
        }

        private void ChangeScreen(string next)
        {
            if (next != "play" && pendingBuild.HasValue)
                CancelBuild();
            screen = next;
            input.Release();
            moveAction = null;
            hud.View(next, hasSave);
            if (next == "bag")
                hud.RefreshBag(state);
            if (next == "pause" && activeSession)
                Save();
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = next == "play" ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = next != "play";
            }
        }

        private void FindTarget()
        {
            selected = null;
            signalSelected = false;
            var camera = player.View.transform;
            var ray = new Ray(camera.position, camera.forward);
            bool hitWorld = Physics.Raycast(ray, out RaycastHit hit, 4.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            foreach (Pickup item in pickups)
            {
                if (item.InCave != state.inCave || collected.Contains(item.Id)
                    || (item.Target - ray.origin).sqrMagnitude > 21f)
                    continue;
                float score = AimScore(ray, item.Target, 4.55f, 0.84f, 0.14f);
                if (score < closest)
                {
                    selected = item;
                    closest = score;
                }
            }

            if (FindCampaignTarget(ray, hitWorld, hit, ref closest))
                selected = null;
            if (!state.inCave && !pendingBuild.HasValue && !state.completed)
            {
                Vector3 target = OnGround(SummitPoint.x, SummitPoint.y, 1.1f);
                float score = AimScore(ray, target, 4.45f, 0.79f, 0.26f);
                signalSelected = score < closest && chosenStation == null && !watcherSelected && chosenTree == null;
                if (signalSelected)
                    selected = null;
            }
        }

        private void Interact()
        {
            if (InteractCampaign())
                return;
            if (selected != null)
            {
                Pickup item = selected;
                if (!collected.Add(item.Id))
                    return;
                state.Collect(item.Kind, item.Count);
                item.Model.SetActive(false);
                if(item.Kind==Supply.Fuse) art.Inspect(player.View.transform,"Fuse");
                selected = null;
                Say(item.Kind == Supply.Flare ? "Şamandıradan işaret fişeğini aldın."
                    : $"+{item.Count} {ItemNames[(int)item.Kind]}");
                PlayFeedback();
                Save();
            }
            else if (signalSelected)
            {
                if (!state.Complete())
                {
                    Say(Goal());
                    return;
                }

                art.Embers(OnGround(SummitPoint.x, SummitPoint.y, 1.1f), true, campObjects);
                PlayFeedback();
                Finish("won");
            }
        }

        private void SpawnFire(Vector3 location)
        {
            fire = art.BuildFire(location, campObjects);
        }

        private void SpawnShelter(Vector3 location, float yaw)
        {
            art.BuildShelter(location, yaw, campObjects);
            campStations.Add(new IslandStation(StationKind.Shelter, location + Vector3.up * 0.64f));
        }

        private void Consume(Supply supply)
        {
            if (screen != "bag" || !state.Use(supply))
                return;
            hud.RefreshBag(state);
            PlayFeedback();
            Save();
        }

        private void PlaceSupplies()
        {
            Add(Supply.Wood, 3, 12f, -8.3f);
            Add(Supply.Wood, 3, 16.8f, -12.1f);
            Add(Supply.Wood, 2, 13.6f, -15.9f);
            Add(Supply.Wood, 2, 4.5f, -7.0f);
            Add(Supply.Stone, 2, 14.2f, -5.8f);
            Add(Supply.Stone, 2, 18.8f, -10.2f);
            Add(Supply.Fiber, 2, 9.9f, -11.0f);
            Add(Supply.Fiber, 2, 12.4f, -13.8f);
            Add(Supply.Fiber, 2, 9f, -3.1f);
            Add(Supply.Fruit, 2, 8.4f, -6f);
            Add(Supply.Fruit, 2, 4.4f, -15f);
            Add(Supply.Water, 2, 16.4f, -6.9f);
            Add(Supply.Water, 1, -17f, 12f);
            Add(Supply.Flare, 1, 66.95f, 7.16f);
        }

        private void Add(Supply type, int count, float x, float z)
        {
            AddPickup(type, count, OnGround(x, z, 0.08f));
        }

        private void AddPickup(Supply type, int count, Vector3 place, Transform parent = null, int? savedId = null)
        {
            int id = savedId ?? pickups.Count;
            GameObject model = savedId.HasValue ? art.TimberModel(place) : art.SupplyModel(type, place, id);
            if (parent != null)
                model.transform.SetParent(parent, true);
            float height = type == Supply.Flare || type == Supply.Water ? 0.30f : 0.18f;
            pickups.Add(new Pickup(id, type, count, place + Vector3.up * height, model, parent != null && parent == caveRoot));
        }

        private void CreateLighting()
        {
            var sunSource = Child("Gün ve ay ışığı", islandRoot);
            sun = sunSource.gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sunSource.rotation = Quaternion.Euler(36f, -38f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            sky = new Material(Resources.Load<Shader>("IslandSky"));
            sky.SetTexture("_DaySky", Resources.Load<Texture2D>("OceanSky"));
            RenderSettings.skybox = sky;
        }

        private void CreateWater(Mesh surface)
        {
            water = new Material(Resources.Load<Shader>("TideWater"));
            water.SetTexture("_Sky", Resources.Load<Texture2D>("OceanSky"));
            var renderer = IslandMeshes.CreateRenderer("Gelgit su yüzeyi", surfaceRoot, surface, water);
            ocean = renderer.transform;
            ocean.gameObject.layer=4;
            ocean.localScale = new Vector3(620f, 1f, 620f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void DrawWorld(float time, float night)
        {
            float tide = SurvivalRules.Tide(time);
            ocean.position = Vector3.up * tide;
            Shader.SetGlobalFloat("_SeeNoneTide", tide);
            Color daySky = new Color(0.32f, 0.53f, 0.67f);
            Color nightSky = new Color(0.025f, 0.063f, 0.105f);
            Color skyColor = Color.Lerp(daySky, nightSky, night);
            Color horizon = Color.Lerp(new Color(0.56f, 0.65f, 0.69f), new Color(0.10f, 0.18f, 0.235f), night);
            float storm = state.inCave ? 0f : Storm(time);
            rain.transform.rotation = Quaternion.identity;
            var rainEmission = rain.emission;
            rainEmission.rateOverTime = storm * 360f;
            RenderSettings.fog = !state.inCave;
            RenderSettings.fogColor = Color.Lerp(horizon, new Color(0.24f, 0.31f, 0.31f), storm * 0.52f);
            RenderSettings.fogDensity = Mathf.Lerp(0.0070f, 0.0118f, night) + storm * 0.009f;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.31f, 0.40f, 0.49f), new Color(0.11f, 0.17f, 0.23f), night);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.18f, 0.22f, 0.20f), new Color(0.042f, 0.072f, 0.093f), night);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.18f, 0.19f, 0.16f), new Color(0.025f, 0.035f, 0.05f), night);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(25f, 34f, night), Mathf.Lerp(-164f, -97f, night), 0f);
            sun.intensity = state.inCave ? 0f : Mathf.Lerp(0.89f, 0.51f, night) * (1f - storm * 0.55f);
            if (state.inCave)
            {
                RenderSettings.ambientSkyColor = new Color(0.14f, 0.14f, 0.13f);
                RenderSettings.ambientEquatorColor = new Color(0.082f, 0.08f, 0.074f);
                RenderSettings.ambientGroundColor = new Color(0.04f, 0.045f, 0.04f);
            }
            sun.color = Color.Lerp(new Color(1f, 0.88f, 0.70f), new Color(0.47f, 0.62f, 0.86f), night);
            Vector3 lightDirection = -sun.transform.forward;
            sky.SetColor("_Top", skyColor);
            sky.SetColor("_Horizon", horizon);
            sky.SetColor("_Disc", Color.Lerp(new Color(1f, 0.93f, 0.74f), new Color(0.61f, 0.78f, 0.93f), night));
            sky.SetVector("_SunDir", lightDirection);
            sky.SetFloat("_Night", night);
            sky.SetFloat("_Storm",storm);
            coast.Climate(state.inCave,night,storm);
            water.SetVector("_SunDir", lightDirection);
            water.SetColor("_Near", Color.Lerp(new Color(0.028f, 0.18f, 0.21f), new Color(0.025f, 0.105f, 0.15f), night));
            water.SetColor("_Horizon", horizon);
            water.SetFloat("_Glint", Mathf.Lerp(0.7f, 0.28f, night));
            water.SetFloat("_Night", night);
            water.SetFloat("_Storm", storm);
            if (fire != null)
                fire.intensity = 2.0f + Mathf.Sin(time * 13.7f) * 0.19f + Mathf.Sin(time * 9.3f) * 0.13f;
            sea.volume = state.inCave ? 0.07f : Mathf.Lerp(0.24f, 0.53f, Mathf.InverseLerp(18f, 2f, player.Position.y - tide));
            wind.volume = state.inCave ? 0.04f : Mathf.Lerp(0.14f, 0.38f, night) + storm * 0.22f;
        }

        private void DrawHud(IslandControls controls)
        {
            string prompt = CampaignPrompt();
            if (prompt.Length == 0)
                prompt = selected != null ? $"Al · {ItemNames[(int)selected.Kind]}"
                    : signalSelected ? "İşaret sehpasını kullan" : "";
            if (!controls.TouchMode && prompt.Length > 0)
                prompt = "[E] " + prompt;
            hud.SetBuilding(pendingBuild.HasValue);
            hud.Display(state, controls, player.Yaw, SurvivalRules.Tide(state.time), Goal(), prompt,
                Time.unscaledTime < toastUntil ? toast : "", player.Submerged);
        }

        private string Goal()
        {
            if (state.completed)
                return "Kurtarma çağrısı alındı. Adayı keşfetmeye devam et.";
            if (state.inCave)
                return state.fuse > 0 || state.relayReady
                    ? "Sarı çıkış levhasını bul ve kıyıya dön."
                    : "Kuzey galerisinden yedek sigortayı al.";
            if (!state.fireBuilt || !state.shelterBuilt)
                return "Kuru zeminde ateş yak ve barınak kur.";
            if (state.key == 0)
                return "Kuzey istasyonundaki aktarıcı anahtarını bul.";
            if (!state.relayReady && state.fuse <= 0)
                return "Güneybatıdaki mağaradan yedek sigortayı al.";
            if (!state.crossed)
                return "Doğu geçidini aş. Şamandıradan fişeği al.";
            if (!state.relayReady)
                return "Batı zirvesindeki aktarıcıyı onar.";
            if (!SurvivalRules.IsDawn(state.time))
                return "Şafakta zirvedeki işaret sehpasına ulaş.";
            return "İşaret sehpasını kullan ve kurtarma çağrısı yap.";
        }

        private void OpenMap()
        {
            if (screen == "map")
                ChangeScreen("play");
            else if (screen == "play" || screen == "bag")
            {
                hud.MapPosition(state, player.Position, player.Yaw, Goal());
                ChangeScreen("map");
            }
        }

        private void StartNew()
        {
            ChangeScreen("menu");
            OpenGame(new SurvivalState { playerX = StartPoint.x, playerZ = StartPoint.y, playerYaw = StartHeading }, true);
        }

        private void Say(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 4.8f;
        }

        private void CreateAudio()
        {
            sea = Loop("Deniz");
            wind = Loop("Ruzgar");
            feedback = islandRoot.gameObject.AddComponent<AudioSource>();
            feedback.playOnAwake = false;
            feedback.clip = Resources.Load<AudioClip>("Audio/Pickup");
            chopSound = Resources.Load<AudioClip>("Audio/Chop");
        }

        private AudioSource Loop(string name)
        {
            var source = islandRoot.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = true;
            source.clip = Resources.Load<AudioClip>("Audio/" + name);
            if (source.clip != null)
                source.Play();
            return source;
        }

        private void PlayFeedback()
        {
            if (feedback.clip != null)
                feedback.PlayOneShot(feedback.clip, 0.37f);
        }

        private void Finish(string page)
        {
            watcher.Reset();
            presence.Reset();
            if (page == "won")
            {
                Save();
                SaveEndingCheckpoint();
                ChangeScreen(page);
                return;
            }

            activeSession = false;
            SurvivalState checkpoint = Load(CheckpointKey);
            hasSave = checkpoint != null;
            if (hasSave)
                PlayerPrefs.SetString(SaveKey, PlayerPrefs.GetString(CheckpointKey));
            else
                PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            ChangeScreen(page);
        }

        private void Save()
        {
            if (!activeSession)
                return;
            if (state.inCave)
            {
                state.caveX = player.Position.x;
                state.caveZ = player.Position.z;
                state.caveYaw = player.Yaw;
            }
            else
            {
                state.playerX = player.Position.x;
                state.playerZ = player.Position.z;
                state.playerYaw = player.Yaw;
                state.surfaceY = player.Position.y;
                state.savedHeight = true;
            }
            state.collected = new int[collected.Count];
            collected.CopyTo(state.collected);
            Array.Sort(state.collected);
            state.felled = new int[felled.Count];
            felled.CopyTo(state.felled);
            Array.Sort(state.felled);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
            hasSave = true;
            saveAt = state.time + 14f;
        }

        private static SurvivalState Load(string key = SaveKey)
        {
            if (!PlayerPrefs.HasKey(key))
                return null;
            try
            {
                var saved = JsonUtility.FromJson<SurvivalState>(PlayerPrefs.GetString(key));
                if (saved == null || saved.version < 1 || saved.version > SurvivalState.CurrentVersion || saved.health <= 0f
                    || !float.IsFinite(saved.time) || saved.time < 0f
                    || !float.IsFinite(saved.playerX) || Mathf.Abs(saved.playerX) > Edge
                    || !float.IsFinite(saved.playerZ) || Mathf.Abs(saved.playerZ) > Edge)
                    return null;
                saved.Migrate();
                return saved;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || !activeSession)
                return;
            if (screen == "play")
                ChangeScreen("pause");
            else
                Save();
        }

        private void OnApplicationQuit() => Save();
        private void OnDestroy() => EnhancedTouchSupport.Disable();

        private Transform Child(string name, Transform parent = null)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent != null ? parent : transform, false);
            return child;
        }

        private Vector3 OnGround(float x, float z, float height = 0f)
        {
            return new Vector3(x, terrain.At(x, z) + height, z);
        }

        private static float DistanceXZ(Vector3 origin, float x, float z)
        {
            return Vector2.Distance(new Vector2(origin.x, origin.z), new Vector2(x, z));
        }

        private sealed class Pickup
        {
            public readonly int Id, Count;
            public readonly Supply Kind;
            public readonly Vector3 Target;
            public readonly GameObject Model;
            public readonly bool InCave;

            public Pickup(int id, Supply kind, int count, Vector3 target, GameObject model, bool inCave)
            {
                Id = id;
                Kind = kind;
                Count = count;
                Target = target;
                Model = model;
                InCave = inCave;
            }
        }
    }
}
